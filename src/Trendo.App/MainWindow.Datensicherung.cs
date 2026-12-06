using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Shell;
using Trendo.Core.Sys.Sichern;

namespace Trendo.App;

/// <summary>T-0821c (Etappe 0.9.139 „System“): Studio „Sicherung &amp; Wiederherstellen“ (STUDIO-BACKUP-01) als Programm der Hülle – Bedienung wie Duplicati:
/// Aufträge (was, wohin, wie lange aufheben), „Jetzt sichern“, Liste der Stände mit Prüfen und Öffnen, im geöffneten Stand suchen und einzelne Dateien
/// oder alles zurückspielen – immer erst als Plan mit „Ja, zurückspielen“, vorhandene Dateien werden nie ohne Rückfrage ersetzt. Abgegrenzt gegen
/// „Daten schützen“ (CORE-11, restic): hier entstehen Stände als Ordner oder ZIP mit Prüfsummen-Liste, die auch ohne Trendo lesbar sind.
/// Kein Systemabbild, keine Bare-Metal-Wiederherstellung. Verschlüsselung nur mit .NET AES-GCM; das Passwort wird nie gespeichert. Kern: <see cref="Sicherung"/>.</summary>
public partial class MainWindow
{
    public const string SicherungKey = "datensicherung-programm";
    public const string SicherungStudio = "STUDIO-BACKUP-01";
    const int DsMaxDateien = 300;
    /// <summary>Name des Menüband-Knopfs „Jetzt sichern“ (Hülle: „prog-cmd-“ + Befehl). Er steht in <c>ClaudeActions.PlattenKnoepfe</c> – klickt Claude ihn, fragt Trendo vorher.</summary>
    public const string DsJetztKnopf = "prog-cmd-ds-jetzt";

    string _dsPw = ""; // nur im Arbeitsspeicher, nie im Dokument, nie auf der Platte
    CancellationTokenSource? _dsCts; string _dsLaeuft = "";
    /// <summary>Tests: der laufende Hintergrundschritt (Sichern, Prüfen, Öffnen, Zurückspielen).</summary>
    public Task? DsLauf { get; private set; }
    /// <summary>Tests: weniger PBKDF2-Wiederholungen (nur im Testmodus wirksam).</summary>
    public static int? TresorWiederholungenOverride { get; set; }
    int DsWdh => _opt.Isolated && TresorWiederholungenOverride is { } w ? w : Tresor.Wiederholungen;

    readonly Dictionary<string, PruefBericht> _dsBericht = new(StringComparer.OrdinalIgnoreCase);
    SicherStand? _dsOffen; SicherManifest? _dsInhalt; int _dsUngueltig; string _dsOffenAuftrag = "";
    readonly HashSet<string> _dsWahl = [];
    string _dsSuche = "";
    RueckPlan? _dsRueck; bool _dsErsetzen;
    List<SicherStand>? _dsWeg; bool _dsEndgueltig;

    public SicherStand? DsOffen => _dsOffen;
    public SicherManifest? DsInhalt => _dsInhalt;
    public RueckPlan? DsRueckPlan => _dsRueck;
    public IReadOnlyList<SicherStand>? DsWegPlan => _dsWeg;
    public PruefBericht? DsBericht(SicherStand s) => _dsBericht.GetValueOrDefault(s.Pfad);

    private void InitDatensicherung() => RegisterProgram(FachTabs, DsSpec(), "sicherung", "sichern", "backup", "datensicherung", "wiederherstellen", "zurückspielen", "zurueckspielen", "versionen", "duplicati", "sicherungsstand", "dateien sichern", "aufbewahrung");

    public static SicherBuch DsBuch(ProgramDocument d) => Sicherung.Lesen(d.Data);
    public static SicherAuftrag? DsAktiv(ProgramDocument d) => Sicherung.Aktiver(DsBuch(d));

    void DsZuruecksetzen() { _dsOffen = null; _dsInhalt = null; _dsUngueltig = 0; _dsWahl.Clear(); _dsRueck = null; _dsWeg = null; _dsEndgueltig = false; _dsErsetzen = false; _dsSuche = ""; }

    void DsAendern(ProgramDocument d, string label, Action<SicherBuch, SicherAuftrag> change)
    {
        if (_dsLaeuft.Length > 0) throw new InvalidOperationException("Gerade läuft eine Sicherung oder Prüfung – bitte warten oder abbrechen.");
        var b = DsBuch(d); var a = Sicherung.Aktiver(b) ?? throw new InvalidOperationException("Leg zuerst einen Auftrag an („Neuer Auftrag“).");
        change(b, a); GeldSetzen(d, label, Sicherung.Json(b)); _dsRueck = null; _dsWeg = null;
    }

    public void DsNeuerAuftrag(ProgramDocument d)
    {
        var b = DsBuch(d); var a = Sicherung.NeuerAuftrag(b);
        GeldSetzen(d, "Neuer Auftrag", Sicherung.Json(b)); DsZuruecksetzen();
        _progMsg[SicherungKey] = $"„{a.Name}“ angelegt – jetzt Ordner zum Sichern und ein Ziel wählen.";
    }

    public void DsWaehleAuftrag(ProgramDocument d, string id)
    {
        var b = DsBuch(d); if (b.Aktiv == id || b.Auftraege.All(a => a.Id != id)) return;
        b.Aktiv = id; GeldSetzen(d, "Auftrag gewählt", Sicherung.Json(b)); DsZuruecksetzen();
    }

    public void DsAuftragLoeschen(ProgramDocument d)
    {
        var b = DsBuch(d); var a = Sicherung.Aktiver(b) ?? throw new InvalidOperationException("Es ist kein Auftrag gewählt.");
        b.Auftraege.Remove(a); b.Aktiv = b.Auftraege.FirstOrDefault()?.Id ?? "";
        GeldSetzen(d, "Auftrag entfernt", Sicherung.Json(b)); DsZuruecksetzen();
        _progMsg[SicherungKey] = $"„{a.Name}“ aus der Liste genommen – vorhandene Stände auf dem Ziel bleiben unberührt. Strg+Z holt den Auftrag zurück.";
    }

    /// <summary>Ordner zum Sichern hinzufügen (Ordnerwahl; öffentlich für Tests). Jeder Pfad wird wie ein Pfad aus einem Dokument geprüft.</summary>
    public void DsQuelleDazu(ProgramDocument d, string pfad)
    {
        KindOrdner(pfad, "Sicherung: Ordner zum Sichern");
        if (SicherPfade.OrdnerProblem(pfad, false, out var voll) is { } g) throw new ArgumentException(g);
        if (!Directory.Exists(voll)) throw new ArgumentException($"Den Ordner „{voll}“ gibt es nicht.");
        DsAendern(d, "Ordner zum Sichern", (_, a) =>
        {
            if (a.Quellen.Contains(voll, StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Dieser Ordner wird schon gesichert.");
            if (a.Quellen.Count >= 20) throw new InvalidOperationException("Höchstens 20 Ordner je Auftrag.");
            a.Quellen.Add(voll);
        });
        _progMsg[SicherungKey] = "Wird gesichert: " + voll;
    }

    public void DsQuelleWeg(ProgramDocument d, int i) => DsAendern(d, "Ordner entfernt", (_, a) => { if (i < 0 || i >= a.Quellen.Count) throw new InvalidOperationException("Diesen Ordner gibt es nicht mehr."); a.Quellen.RemoveAt(i); });

    public void DsSetzeZiel(ProgramDocument d, string pfad)
    {
        KindOrdner(pfad, "Sicherung: Ziel");
        if (SicherPfade.OrdnerProblem(pfad, true, out var voll) is { } g) throw new ArgumentException("Ziel: " + g);
        DsAendern(d, "Sicherungsziel", (_, a) => a.Ziel = voll);
        _progMsg[SicherungKey] = "Ziel: " + voll;
    }

    async Task DsWaehleOrdner(ProgramDocument d, string wozu)
    {
        var titel = wozu switch { "quelle" => "Ordner zum Sichern wählen", "ziel" => "Sicherungsziel wählen (z. B. USB-Platte)", _ => "Ordner für die wiederhergestellten Dateien" };
        string? pfad;
        if (OrdnerWahlOverride is { } o) pfad = o(titel);
        else pfad = (await PickFolders(new FolderPickerOpenOptions { Title = titel, AllowMultiple = false })).Select(x => x.TryGetLocalPath()).OfType<string>().FirstOrDefault();
        if (pfad is null) return;
        if (wozu == "quelle") ProgramRun(SicherungKey, () => DsQuelleDazu(d, pfad));
        else if (wozu == "ziel") ProgramRun(SicherungKey, () => DsSetzeZiel(d, pfad));
        else ProgramRun(SicherungKey, () => DsPlanen(d, _dsWahl.Count == 0, pfad));
        Show(SicherungKey);
    }

    public void DsFeld(ProgramDocument d, string feld, string wert)
    {
        var w = (wert ?? "").Trim();
        static int Zahl(string s, int min, int max, string was) => int.TryParse(s.Length == 0 ? "0" : s, out var n) && n >= min && n <= max ? n : throw new ArgumentException($"{was}: {min} bis {max}.");
        DsAendern(d, "Einstellung", (_, a) =>
        {
            switch (feld)
            {
                case "name": if (w.Length is 0 or > 80) throw new ArgumentException("Name: 1 bis 80 Zeichen."); a.Name = w; break;
                case "format": a.Format = Enum.Parse<SicherFormat>(w); if (a.Format == SicherFormat.Ordner) a.Verschluesselt = false; break;
                case "verschluesselt": a.Verschluesselt = w == "1"; if (a.Verschluesselt) a.Format = SicherFormat.Zip; break;
                case "letzte": a.BehaltenLetzte = Zahl(w, 1, 999, "Letzte Stände behalten"); break;
                case "tage": a.BehaltenTage = Zahl(w, 0, 365, "Je Tag behalten"); break;
                case "monate": a.BehaltenMonate = Zahl(w, 0, 120, "Je Monat behalten"); break;
                case "erinnern": a.ErinnernTage = Zahl(w, 0, 365, "Erinnern"); break;
                case "aus":
                    var muster = w.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    if (muster.Count > DateiFilter.MaxMuster) throw new ArgumentException($"Höchstens {DateiFilter.MaxMuster} Muster.");
                    foreach (var m in muster) if (DateiFilter.MusterProblem(m) is { } mp) throw new ArgumentException(mp);
                    a.Ausschliessen = muster; break;
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
        });
    }

    /// <summary>Passwort für verschlüsselte Stände – nur im Arbeitsspeicher dieser Sitzung (öffentlich für Tests).</summary>
    public void DsPasswort(string pw) => _dsPw = pw ?? "";

    static string DsFehlerText(Exception e) => e switch
    {
        CryptographicException c => c.Message.StartsWith("Dieser Stand", StringComparison.Ordinal) ? c.Message : Tresor.FalschOderVeraendert,
        _ => e.Message,
    };

    /// <summary>Hintergrundschritt mit einheitlicher Fehlermeldung; Ergebnis auf dem UI-Faden anwenden.</summary>
    void DsHintergrund(string was, Func<CancellationToken, Action> arbeit)
    {
        if (_dsLaeuft.Length > 0) throw new InvalidOperationException("Gerade läuft schon etwas – bitte warten oder abbrechen.");
        var cts = _dsCts = new CancellationTokenSource(); _dsLaeuft = was; _progMsg[SicherungKey] = was;
        var erledigt = new TaskCompletionSource(); DsLauf = erledigt.Task;
        _ = Task.Run(() =>
        {
            Action fertig;
            try { fertig = arbeit(cts.Token); }
            catch (OperationCanceledException) { fertig = () => _progMsg[SicherungKey] = "Abgebrochen – Begonnenes wurde aufgeräumt, nichts Halbes bleibt liegen."; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException or CryptographicException or ArgumentException)
            { var m = DsFehlerText(e); fertig = () => _progMsg[SicherungKey] = "Ging nicht: " + m; }
            UiThread.Post(() =>
            {
                try
                {
                    _dsLaeuft = ""; fertig();
                    if (IsShowing(SicherungKey)) Show(SicherungKey); else NotifyFileResult(_progMsg.GetValueOrDefault(SicherungKey) ?? "");
                }
                finally { erledigt.TrySetResult(); } // Tests und Aufrufer sehen „fertig“ erst, wenn das Ergebnis auf der Seite steht
            });
        });
        Show(SicherungKey);
    }

    Action<int, int, string> DsFortschritt(string was) => (i, n, f) => UiThread.Post(() => { if (_dsLaeuft.Length == 0) return; _dsLaeuft = $"{was} {i} von {n}: {f}"; if (IsShowing(SicherungKey)) Show(SicherungKey); });

    /// <summary>„Jetzt sichern“ – nur Erwachsene (Rechte-Kern prüft zusätzlich im Kern). Schreibt einen neuen Stand ins Ziel; ändert nichts an den Quellen.</summary>
    public void DsSichern(ProgramDocument d)
    {
        NichtDurchKi("Sicherung (Seite)");
        var a = DsAktiv(d) ?? throw new InvalidOperationException("Leg zuerst einen Auftrag an.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "Sicherung (Seite)"); throw new UnauthorizedAccessException(Sicherung.NurErwachsene); }
        if (Sicherung.Pruefen(a) is { Count: > 0 } fehler) throw new InvalidOperationException(string.Join(" ", fehler));
        if (a.Verschluesselt && Tresor.PasswortProblem(_dsPw) is { } pp) throw new InvalidOperationException(pp);
        var wer = CurrentPrincipal; var pw = a.Verschluesselt ? _dsPw : null; var wdh = DsWdh;
        DsHintergrund("Sichere …", ct =>
        {
            var e = Sicherung.Sichern(wer, a, pw, DateTimeOffset.UtcNow, _core.Audit, DsFortschritt("Sichere"), ct, wdh);
            return () =>
            {
                var satz = $"Gesichert: {e.Dateien} Dateien ({Zeit.Groesse(e.Bytes)}) als „{e.Stand.Name}“." + (e.Vollstaendig ? "" : $" {e.NichtGesichert.Count} Datei(en) waren belegt oder nicht lesbar – siehe Protokoll.");
                d.Edit("Sicherung protokolliert", x =>
                {
                    var b = Sicherung.Lesen(x); var jetzt = DateTimeOffset.UtcNow;
                    if (b.Auftraege.FirstOrDefault(q => q.Id == a.Id) is { } q2)
                    {
                        Sicherung.Protokollieren(b, q2, "Sichern", satz + (e.Vollstaendig ? "" : " Nicht gesichert: " + string.Join(", ", e.NichtGesichert.Take(10))), jetzt); DsEigen(b);
                        if (e.Vollstaendig) q2.LetzterLauf = Zeit.Iso(jetzt);
                    }
                    foreach (var (k, v) in Sicherung.Json(b).ToList()) x[k] = v?.DeepClone();
                });
                _progMsg[SicherungKey] = satz + (Sicherung.Aussortieren(a, Sicherung.Staende(a)).Count is > 0 and var n ? $" {n} alte(r) Stand/Stände könnten nach deinen Regeln weg – „Alte Stände aufräumen …“." : "");
            };
        });
    }

    /// <summary>Stand prüfen: jede Datei gegen die SHA-256 der Inhaltsliste. Nur lesend – darf jedes Profil.</summary>
    public void DsPruefen(ProgramDocument d, SicherStand s)
    {
        KindOrdner(s.Pfad, "Sicherung prüfen");
        var pw = _dsPw;
        DsHintergrund("Prüfe …", ct =>
        {
            var r = Sicherung.Pruefen(s, pw, DsFortschritt("Prüfe"), ct);
            return () =>
            {
                _dsBericht[s.Pfad] = r; _progMsg[SicherungKey] = $"„{s.Name}“: " + r.Satz;
                if (DsAktiv(d) is { } a)
                    d.Edit("Prüfung protokolliert", x => { var b = Sicherung.Lesen(x); if (b.Auftraege.FirstOrDefault(q => q.Id == a.Id) is { } q2) { Sicherung.Protokollieren(b, q2, "Prüfen " + s.Name, r.Satz, DateTimeOffset.UtcNow); DsEigen(b); } foreach (var (k, v) in Sicherung.Json(b).ToList()) x[k] = v?.DeepClone(); });
            };
        });
    }

    /// <summary>Stand öffnen und Inhalt anzeigen (nur lesend).</summary>
    public void DsOeffnen(ProgramDocument d, SicherStand s)
    {
        KindOrdner(s.Pfad, "Sicherung öffnen");
        var pw = _dsPw; var auftrag = DsAktiv(d)?.Id ?? "";
        DsHintergrund("Öffne …", _ =>
        {
            using var l = new Sicherung.Leser(s, pw);
            var m = l.Manifest; var ung = l.Ungueltig.Count;
            return () =>
            {
                DsZuruecksetzen(); _dsOffen = s; _dsInhalt = m; _dsUngueltig = ung; _dsOffenAuftrag = auftrag;
                _progMsg[SicherungKey] = $"„{s.Name}“ geöffnet: {m.Dateien.Count} Dateien" + (m.Vollstaendig ? "" : ", unvollständig gesichert") + (ung > 0 ? $", {ung} ungültige Einträge werden nie zurückgespielt" : "") + ".";
            };
        });
    }

    /// <summary>Einen Stand von irgendwo öffnen (z. B. von einer anderen USB-Platte). Zurückspielen geht dann nur in einen gewählten Ordner, außer der Originalort gehört zum Auftrag.</summary>
    public void DsStandAus(ProgramDocument d, string pfad)
    {
        KindOrdner(pfad, "Sicherung von anderem Ort öffnen");
        var s = Sicherung.StandAus(pfad) ?? throw new InvalidOperationException("Das ist kein Sicherungsstand von Trendo (Ordner oder Datei „stand-JJJJMMTT-hhmmssZ…“).");
        DsOeffnen(d, s);
    }

    async Task DsStandWaehlen(ProgramDocument d)
    {
        string? pfad;
        if (OrdnerWahlOverride is { } o) pfad = o("Stand öffnen");
        else pfad = (await PickOpenFiles(new FilePickerOpenOptions { Title = "Sicherungsstand öffnen (ZIP oder verschlüsselt)", AllowMultiple = false, FileTypeFilter = [new FilePickerFileType("Sicherungsstand") { Patterns = ["stand-*.zip", "stand-*.zip.tsich"] }] })).Select(x => x.TryGetLocalPath()).OfType<string>().FirstOrDefault();
        if (pfad is null) return;
        ProgramRun(SicherungKey, () => DsStandAus(d, pfad));
    }

    static string DsSchluessel(SicherDatei f) => f.Q + "|" + f.Pfad;

    public void DsWahl(SicherDatei f, bool an) { if (an) _dsWahl.Add(DsSchluessel(f)); else _dsWahl.Remove(DsSchluessel(f)); _dsRueck = null; }

    /// <summary>Plan zum Zurückspielen (keine Wirkung). <paramref name="alles"/>: ganzer Stand, sonst die gewählten Dateien. <paramref name="ordner"/> null = Originalort.</summary>
    public void DsPlanen(ProgramDocument d, bool alles, string? ordner)
    {
        if (_dsOffen is not { } s || _dsInhalt is not { } m) throw new InvalidOperationException("Erst einen Stand öffnen.");
        if (!alles && _dsWahl.Count == 0) throw new InvalidOperationException("Erst Dateien ankreuzen – oder „Ganzen Stand zurückspielen …“.");
        if (ordner is not null) KindOrdner(ordner, "Zurückspielen: Zielordner");
        var erlaubt = (DsBuch(d).Auftraege.FirstOrDefault(a => a.Id == _dsOffenAuftrag)?.Quellen ?? []).ToList();
        var wahl = alles ? null : _dsWahl.ToHashSet();
        var pw = _dsPw;
        DsHintergrund("Plane …", _ =>
        {
            using var l = new Sicherung.Leser(s, pw);
            var plan = Sicherung.Planen(l, wahl is null ? null : l.Manifest.Dateien.Where(f => wahl.Contains(DsSchluessel(f))), ordner, erlaubt);
            if (plan.Zeilen.Count == 0) throw new InvalidOperationException("Im Plan ist keine Datei – nichts zu tun.");
            return () =>
            {
                _dsRueck = plan; _dsErsetzen = false; _dsWeg = null;
                _progMsg[SicherungKey] = $"Plan: {plan.Zahl(RueckAktion.Anlegen)} Datei(en) neu anlegen, {plan.Zeilen.Count(z => z.Vorhanden)} schon vorhanden (bleiben, außer du wählst „ersetzen“). Bitte prüfen und mit „Ja, zurückspielen“ bestätigen.";
            };
        });
    }

    /// <summary>Vorhandene Dateien ersetzen (heutige Fassung in den Papierkorb) – nur nach ausdrücklicher Wahl.</summary>
    public void DsErsetzen(bool an)
    {
        if (_dsRueck is not { } p) return;
        _dsErsetzen = an;
        foreach (var z in p.Zeilen.Where(z => z.Vorhanden)) z.Aktion = an ? RueckAktion.Ersetzen : RueckAktion.Ueberspringen;
    }

    /// <summary>„Ja, zurückspielen“ – nur Erwachsene.</summary>
    public void DsRueckJa(ProgramDocument d)
    {
        NichtDurchKi("Zurückspielen (Seite)");
        if (_dsRueck is not { } plan) throw new InvalidOperationException("Erst einen Plan anlegen.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "Zurückspielen (Seite)"); throw new UnauthorizedAccessException(Sicherung.NurErwachsene); }
        var wer = CurrentPrincipal; var korb = Papierkorb; var pw = _dsPw; var a = DsAktiv(d);
        _dsRueck = null;
        DsHintergrund("Spiele zurück …", ct =>
        {
            using var l = new Sicherung.Leser(plan.Stand, pw);
            var r = Sicherung.Zurueckspielen(wer, l, plan, korb, DateTimeOffset.UtcNow, _core.Audit, DsFortschritt("Spiele zurück"), ct);
            return () =>
            {
                var satz = $"Zurückgespielt {plan.Wohin}: {r.Angelegt} angelegt, {r.Ersetzt} ersetzt (alte Fassung im Papierkorb), {r.Uebersprungen} übersprungen" + (r.Fehler > 0 ? $", {r.Fehler} mit Fehler" : "") + ".";
                if (a is not null)
                    d.Edit("Wiederherstellung protokolliert", x => { var b = Sicherung.Lesen(x); if (b.Auftraege.FirstOrDefault(q => q.Id == a.Id) is { } q2) { Sicherung.Protokollieren(b, q2, "Zurückspielen " + plan.Stand.Name, satz + (r.Meldungen.Count > 0 ? " " + string.Join(" · ", r.Meldungen.Take(10)) : ""), DateTimeOffset.UtcNow); DsEigen(b); } foreach (var (k, v) in Sicherung.Json(b).ToList()) x[k] = v?.DeepClone(); });
                _progMsg[SicherungKey] = satz + (r.Meldungen.Count > 0 ? " " + string.Join(" · ", r.Meldungen.Take(3)) : "");
            };
        });
    }

    /// <summary>„Alte Stände aufräumen …“: zeigt, was nach den Regeln wegkann (Trockenlauf, keine Wirkung).</summary>
    public void DsAufraeumenFragen(ProgramDocument d)
    {
        var a = DsAktiv(d) ?? throw new InvalidOperationException("Kein Auftrag gewählt.");
        if (a.Ziel.Length == 0) throw new InvalidOperationException("Der Auftrag hat noch kein Ziel.");
        var weg = Sicherung.Aussortieren(a, Sicherung.Staende(a));
        if (weg.Count == 0) throw new InvalidOperationException("Nach deinen Regeln muss nichts weg – alle Stände bleiben.");
        _dsWeg = weg; _dsEndgueltig = false; _dsRueck = null;
        _progMsg[SicherungKey] = $"{weg.Count} alte(r) Stand/Stände könnten weg. Bitte prüfen und mit „Ja, aufräumen“ bestätigen.";
    }

    public void DsEndgueltig(bool an) => _dsEndgueltig = an;

    public void DsAufraeumenJa(ProgramDocument d)
    {
        NichtDurchKi("Aufräumen (Seite)");
        if (_dsWeg is not { } weg) throw new InvalidOperationException("Erst „Alte Stände aufräumen …“.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "Aufräumen (Seite)"); throw new UnauthorizedAccessException(Sicherung.NurErwachsene); }
        var a = DsAktiv(d)!; var (n, meld) = Sicherung.Aufraeumen(CurrentPrincipal, a, weg, Papierkorb, _dsEndgueltig, _core.Audit);
        _dsWeg = null; foreach (var s in weg) _dsBericht.Remove(s.Pfad);
        if (_dsOffen is { } o && weg.Any(w => w.Pfad == o.Pfad)) DsZuruecksetzen();
        var b = DsBuch(d); if (b.Auftraege.FirstOrDefault(q => q.Id == a.Id) is { } q2) { Sicherung.Protokollieren(b, q2, "Aufräumen", $"{n} alte Stände entfernt" + (meld.Count > 0 ? ": " + string.Join(" · ", meld.Take(5)) : ""), DateTimeOffset.UtcNow); DsEigen(b); }
        GeldSetzen(d, "Aufräumen protokolliert", Sicherung.Json(b));
        _progMsg[SicherungKey] = $"{n} alte(r) Stand/Stände entfernt." + (meld.Count > 0 ? " " + string.Join(" · ", meld.Take(3)) : "");
    }

    public void DsAbbrechen() { _dsCts?.Cancel(); _progMsg[SicherungKey] = "Wird abgebrochen …"; }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Auftrag anlegen“: Die KI legt aus einem Wunsch („Fotos jeden Monat, 12 Stände“) einen Auftrag an – Quellen nur aus den bekannten Ordnern
    /// (Dokumente, Bilder …), das Ziel wählt immer die Person, Verschlüsseln stellt nur die Person ein (Passwort). Vorschau → „Ja, behalten“ → Rückgängig.</summary>
    ProgramKiAction DsKiAuftrag => new(new AssistAction("auftrag.anlegen", "Sicherungsauftrag anlegen",
        ["sicherung anlegen", "auftrag", "sichern", "backup", "jede woche", "jeden monat", "fotos sichern", "dokumente sichern", "aufheben", "versionen"],
        [new AssistParam("name", "Kurzer Name des Auftrags"), new AssistParam("quellen", "Ordner mit Komma: " + string.Join(", ", Sicherung.BekannteNamen), Multiline: true), // Echtlauf qwen3:14b: Ordner kamen als Liste
         new AssistParam("format", "zip oder ordner", Required: false, Default: "zip"), new AssistParam("behalten", "Wie viele letzte Stände behalten (1–99)", Required: false, Default: "5"),
         new AssistParam("erinnern", "Erinnern alle … Tage (0 = aus)", Required: false, Default: "7")]),
        (d, a) =>
        {
            var name = (a.GetValueOrDefault("name") ?? "").Trim();
            if (name.Length is 0 or > 80) throw new InvalidOperationException("Die KI hat keinen brauchbaren Namen geliefert. Nichts angelegt.");
            var quellen = new List<string>();
            foreach (var q in (a.GetValueOrDefault("quellen") ?? "").Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var p = Sicherung.BekannterOrdner(q) ?? throw new InvalidOperationException($"„{q}“ ist kein bekannter Ordner ({string.Join(", ", Sicherung.BekannteNamen)}). Nichts angelegt.");
                if (!quellen.Contains(p, StringComparer.OrdinalIgnoreCase)) quellen.Add(p);
            }
            if (quellen.Count == 0) throw new InvalidOperationException("Die KI hat keinen Ordner zum Sichern genannt. Nichts angelegt.");
            var format = (a.GetValueOrDefault("format") ?? "zip").Trim().ToLowerInvariant() switch { "ordner" or "folder" or "0" => SicherFormat.Ordner, "zip" or "" or "1" => SicherFormat.Zip, /* 0/1: so steht das Format im Dokument (Echtlauf qwen3:14b) */ var f => throw new InvalidOperationException($"Format „{f}“ gibt es nicht (zip oder ordner). Nichts angelegt.") };
            if (!int.TryParse(a.GetValueOrDefault("behalten") ?? "5", out var beh) || beh is < 1 or > 99) throw new InvalidOperationException("Behalten: 1 bis 99. Nichts angelegt.");
            if (!int.TryParse(a.GetValueOrDefault("erinnern") ?? "7", out var er) || er is < 0 or > 365) throw new InvalidOperationException("Erinnern: 0 bis 365 Tage. Nichts angelegt.");
            var b = DsBuch(d); var auf = Sicherung.NeuerAuftrag(b, name);
            auf.Quellen = quellen; auf.Format = format; auf.BehaltenLetzte = beh; auf.ErinnernTage = er;
            GeldSetzen(d, "Auftrag von der KI", Sicherung.Json(b)); DsZuruecksetzen();
            _progMsg[SicherungKey] = $"KI: Auftrag „{name}“ – sichert {string.Join(", ", quellen.Select(Path.GetFileName))}, behält {beh} Stände. Das Ziel wählst du selbst („Ziel …“).";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Auftrag in die Liste – ein Rückgängig-Schritt nimmt ihn wieder heraus. Gesichert wird erst, wenn du ein Ziel wählst und „Jetzt sichern“ drückst." };

    /// <summary>Nach jeder KI-Änderung: höchstens ein neuer Auftrag, bestehende Aufträge und das Protokoll unverändert; der neue Auftrag hat kein Ziel,
    /// keine Verschlüsselung und nur Quellen aus den bekannten Ordnern.</summary>
    public static string? DsKiCheck(JsonObject vorher, JsonObject nachher) => DsKiCheck(vorher, nachher, null);

    /// <summary>Protokollzeilen, die Trendo selbst nach einer bestätigten Aktion (Sichern, Prüfen, Zurückspielen, Aufräumen) geschrieben hat – nur im Arbeitsspeicher.</summary>
    readonly HashSet<string> _dsEigene = new(StringComparer.Ordinal);
    void DsEigen(SicherBuch b) { if (b.Protokoll.Count > 0) _dsEigene.Add(BizJson.To(b.Protokoll[0]).ToJsonString()); }

    /// <summary>Wie <see cref="DsKiCheck(JsonObject, JsonObject)"/>; <paramref name="eigene"/> = von Trendo geschriebene Protokollzeilen, die in einem Claude-Schritt
    /// dazukommen dürfen (dann darf sich bei bestehenden Aufträgen auch „zuletzt gesichert“ ändern – sonst nichts).</summary>
    public static string? DsKiCheck(JsonObject vorher, JsonObject nachher, IReadOnlySet<string>? eigene)
    {
        var a = Sicherung.Lesen(vorher); var b = Sicherung.Lesen(nachher);
        if (Protokollzeilen.NeuVonTrendo(a.Protokoll.Select(z => BizJson.To(z).ToJsonString()).ToList(), b.Protokoll.Select(z => BizJson.To(z).ToJsonString()).ToList(), eigene, Sicherung.MaxProtokoll) is not { } neuDurchTrendo)
            return "Das Protokoll schreibt nur Trendo selbst.";
        foreach (var x in a.Auftraege)
            if (b.Auftraege.FirstOrDefault(q => q.Id == x.Id) is not { } y || OhneLauf(y, neuDurchTrendo > 0 ? "" : null) != OhneLauf(x, neuDurchTrendo > 0 ? "" : null))
                return "Die KI darf bestehende Aufträge nicht ändern oder entfernen – nur einen neuen vorschlagen.";
        var neu = b.Auftraege.Where(q => a.Auftraege.All(x => x.Id != q.Id)).ToList();
        if (neu.Count > 1) return "Die KI legt höchstens einen Auftrag auf einmal an.";
        foreach (var n in neu)
        {
            if (n.Ziel.Length > 0) return "Das Sicherungsziel wählt nur die Person.";
            if (n.Verschluesselt) return "Verschlüsseln stellt nur die Person ein (sie braucht dafür ein eigenes Passwort).";
            if (n.LetzterLauf.Length > 0) return "Ein neuer Auftrag hat noch keinen Lauf.";
            var bekannt = Sicherung.BekannteNamen.Select(Sicherung.BekannterOrdner).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (n.Quellen.Any(q => !bekannt.Contains(q))) return "Die KI darf nur die bekannten Ordner (" + string.Join(", ", Sicherung.BekannteNamen) + ") zum Sichern vorschlagen.";
            foreach (var m in n.Ausschliessen) if (DateiFilter.MusterProblem(m) is { } mp) return mp;
        }
        return null;
    }

    /// <summary>Auftrag als JSON; mit <paramref name="lauf"/> ≠ null wird „zuletzt gesichert“ ersetzt (darf sich nach einem bestätigten Lauf ändern).</summary>
    static string OhneLauf(SicherAuftrag a, string? lauf)
    {
        var j = BizJson.To(a);
        if (lauf is not null) foreach (var k in j.Select(p => p.Key).Where(k => k.Equals("letzterLauf", StringComparison.OrdinalIgnoreCase)).ToList()) j[k] = lauf;
        return j.ToJsonString();
    }

    // ---------------- Programm ----------------

    ProgramSpec DsSpec() => new(SicherungKey, SicherungStudio, "Sicherung & Wiederherstellen")
    {
        Sentence = "Ordner als Stände sichern – als ZIP oder Ordner mit Prüfsummen, auf Wunsch verschlüsselt. Stände prüfen, durchsuchen und einzelne Dateien oder alles zurückspielen – erst nach deinem Ja.",
        Folder = "Sicherung",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Sichern"] = 0, ["Stände"] = 0, ["Aufträge"] = 0 },
        Templates =
        [
            new("leer", "Neuer Sicherungsauftrag", "Ein leerer Auftrag – Ordner und Ziel wählst du selbst", () => { var b = new SicherBuch(); Sicherung.NeuerAuftrag(b); return Sicherung.Json(b); }),
            new("beispiel", "Beispiel: Dokumente und Fotos", "Zwei Aufträge (wöchentlich als ZIP, Fotos verschlüsselt) – Ordner und Ziel wählst du selbst", Sicherung.Beispiel),
        ],
        Ribbon =
        [
            ("Sichern", [
                new ProgramCmd("ds-jetzt", "Jetzt sichern", d => DsSichern(d), Primary: true, Tip: "Neuen Stand ins Ziel schreiben – die Quellen bleiben unverändert") { NoKi = true },
                new ProgramCmd("ds-pruefen", "Neuesten Stand prüfen", d => DsPruefen(d, DsAktiv(d) is { } a && Sicherung.Staende(a) is { Count: > 0 } st ? st[0] : throw new InvalidOperationException("Es gibt noch keinen Stand.")), Tip: "Jede Datei gegen ihre Prüfsumme (SHA-256) – nur lesend") { NoKi = true },
            ]),
            ("Stände", [
                new ProgramCmd("ds-oeffnen", "Stand öffnen …", d => _ = DsStandWaehlen(d), Tip: "Einen Stand von irgendwo öffnen (z. B. andere USB-Platte) – nur lesend") { NoKi = true },
                new ProgramCmd("ds-aufraeumen", "Alte Stände aufräumen …", d => DsAufraeumenFragen(d), Level: 1, Tip: "Zeigt, was nach deinen Aufbewahrungsregeln wegkann – erst „Ja, aufräumen“ entfernt") { NoKi = true },
            ]),
            ("Aufträge", [
                new ProgramCmd("ds-neu", "Neuer Auftrag", d => DsNeuerAuftrag(d), Tip: "Weiterer Sicherungsauftrag (Strg+Umschalt+N)") { NoKi = true },
                new ProgramCmd("ds-del", "Auftrag aus der Liste", d => DsAuftragLoeschen(d), Level: 1, Tip: "Nur aus der Liste – die Stände auf dem Ziel bleiben") { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("protokoll", "Protokoll (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Sicherung.ProtokollCsv(DsBuch(d)), new System.Text.UTF8Encoding(true)))),
            new("inhalt", "Inhaltsliste des geöffneten Stands (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Sicherung.InhaltCsv(_dsInhalt ?? throw new InvalidOperationException("Erst einen Stand öffnen.")), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 1,
        KiActions = [DsKiAuftrag],
        KiCheck = (v, n) => DsKiCheck(v, n, _dsEigene), // Protokoll: nur Zeilen aus bestätigten Läufen (DsKiCheck)
        KiHint = "In „Sicherung & Wiederherstellen“ legst du mit „auftrag.anlegen“ nur einen neuen Auftrag an: name, quellen (nur " + string.Join(", ", Sicherung.BekannteNamen) + "), format (zip|ordner), behalten (1–99), erinnern (Tage). "
               + "Das Ziel, das Verschlüsseln und das Sichern selbst macht nur die Person.",
        Menus = d =>
        [
            new("Sicherung",
            [
                new("ds-key-neu", "Neuer Auftrag", () => ProgramRun(SicherungKey, () => DsNeuerAuftrag(d)), "Strg+Umschalt+N"),
            ]),
        ],
        FirstStep = new("Ordner zum Sichern wählen", "Wähl die Ordner, die gesichert werden sollen, und danach ein Ziel (am besten eine USB-Platte). Dann „Jetzt sichern“.",
            d => { if (DsAktiv(d) is null) DsNeuerAuftrag(d); _ = DsWaehleOrdner(d, "quelle"); }, d => DsAktiv(d) is not { Quellen.Count: > 0 }),
        Workspace = DsWorkspace, DataCheck = d => DsBuch(d),
        Properties = DsProperties,
        Status = d =>
        {
            var a = DsAktiv(d); if (a is null) return "Kein Auftrag";
            return $"„{a.Name}“ · " + (a.Ziel.Length > 0 ? Sicherung.Staende(a).Count + " Stände" : "kein Ziel") + " · " + (Zeit.Lesen(a.LetzterLauf) is { } t ? "zuletzt " + Zeit.Text(t) : "noch nie gesichert");
        },
        Help = "Ein Auftrag sagt, welche Ordner gesichert werden, wohin (Ziel, am besten eine USB-Platte oder ein anderes Laufwerk) und wie lange alte Stände bleiben. "
             + "„Jetzt sichern“ legt einen Stand an – als ZIP oder als Ordner, mit einer Inhaltsliste (manifest.json) und der Prüfsumme (SHA-256) jeder Datei; ein ZIP öffnet auch der Explorer. "
             + "Verschlüsselt (AES-256-GCM) wird nur auf Wunsch; das Passwort speichert Trendo nie – ohne Passwort lässt sich der Stand nie wieder öffnen. "
             + "„Prüfen“ vergleicht jede Datei mit ihrer Prüfsumme. „Öffnen“ zeigt den Inhalt; daraus kannst du einzelne Dateien oder den ganzen Stand zurückspielen – an den Originalort oder in einen anderen Ordner. "
             + "Vorhandene Dateien bleiben, außer du wählst „ersetzen“; dann kommt die heutige Fassung in den Papierkorb. Sichern, Zurückspielen und Aufräumen darf nur ein Erwachsenen-Profil. "
             + "Aufbewahrung: die letzten N Stände, je Tag und je Monat der neueste; der neueste bleibt immer. Erinnerung nur in Trendo, keine Windows-Aufgabe. "
             + Sicherung.Grenze + " " + Sicherung.Abgrenzung,
    };

    // ---------------- Arbeitsfläche ----------------

    Control DsWorkspace(ProgramDocument d)
    {
        var b = DsBuch(d); var a = Sicherung.Aktiver(b);
        var root = new StackPanel { Name = "ds-work", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) };
        var bar = new WrapPanel { Name = "ds-auftraege" };
        for (var i = 0; i < b.Auftraege.Count; i++)
        {
            var x = b.Auftraege[i]; var xid = x.Id; var on = x.Id == a?.Id;
            var btn = new Button { Name = "ds-auftrag-" + i, Content = x.Name + (Sicherung.Faellig(x, DateTimeOffset.UtcNow) ? " · fällig" : ""), Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 6),
                Background = on ? GeldWahl : Brushes.Transparent, BorderBrush = on ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(btn, "Auftrag " + x.Name + (on ? " (gewählt)" : ""));
            btn.Click += (_, _) => ProgramRun(SicherungKey, () => DsWaehleAuftrag(d, xid));
            bar.Children.Add(btn);
        }
        root.Children.Add(bar);
        if (a is null) { root.Children.Add(P("Kein Auftrag – oben „Neuer Auftrag“.", Muted)); return root; }

        if (Sicherung.Faellig(a, DateTimeOffset.UtcNow))
            root.Children.Add(new Border { Name = "ds-faellig", BorderBrush = K4Warn, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8),
                Child = P(Zeit.Lesen(a.LetzterLauf) is { } t ? $"Erinnerung: „{a.Name}“ wurde zuletzt am {Zeit.Text(t)} gesichert – du wolltest alle {a.ErinnernTage} Tage." : $"Erinnerung: „{a.Name}“ wurde noch nie gesichert.", Text, Schrift.Text) });

        // Was wird wohin gesichert
        var was = new StackPanel { Spacing = 6 };
        was.Children.Add(new TextBlock { Text = "Was wird gesichert", Foreground = Muted, FontSize = Schrift.Hilfe });
        for (var i = 0; i < a.Quellen.Count; i++)
        {
            var ii = i; var q = a.Quellen[i];
            var weg = GeldKnopf("ds-quelle-weg-" + i, "Entfernen", () => ProgramRun(SicherungKey, () => DsQuelleWeg(d, ii)), "Diesen Ordner nicht mehr sichern (der Ordner selbst bleibt)");
            AutomationProperties.SetName(weg, "Ordner " + Path.GetFileName(q) + " nicht mehr sichern");
            var t = new TextBlock { Name = "ds-quelle-" + i, Text = q, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTip.SetTip(t, q);
            was.Children.Add(new DockPanel { Children = { weg.Also(x => { DockPanel.SetDock(x, Avalonia.Controls.Dock.Right); x.Margin = new Thickness(6, 0, 0, 0); }), t } });
        }
        was.Children.Add(GeldKnopf("ds-quelle-dazu", "Ordner hinzufügen …", () => _ = DsWaehleOrdner(d, "quelle"), "Weiteren Ordner zum Sichern wählen"));
        var ziel = new TextBox { Name = "ds-ziel", Text = a.Ziel, IsReadOnly = true, PlaceholderText = "Wohin: noch nichts gewählt (z. B. USB-Platte)" };
        AutomationProperties.SetName(ziel, "Sicherungsziel"); ToolTip.SetTip(ziel, a.Ziel.Length > 0 ? a.Ziel : "Noch kein Ziel gewählt");
        var zielWahl = GeldKnopf("ds-ziel-wahl", "Ziel …", () => _ = DsWaehleOrdner(d, "ziel"), "Sicherungsziel wählen");
        was.Children.Add(new TextBlock { Text = "Wohin", Foreground = Muted, FontSize = Schrift.Hilfe, Margin = new Thickness(0, 6, 0, 0) });
        was.Children.Add(new DockPanel { Children = { zielWahl.Also(x => { DockPanel.SetDock(x, Avalonia.Controls.Dock.Right); x.Margin = new Thickness(6, 0, 0, 0); }), ziel } });
        var format = new ComboBox { Name = "ds-format", ItemsSource = new[] { "Als Ordner (einfach durchsuchbar)", "Als ZIP (eine Datei, kleiner)" }, SelectedIndex = (int)a.Format, MinWidth = 260 };
        AutomationProperties.SetName(format, "Format des Stands");
        format.SelectionChanged += (_, _) => { if (format.SelectedIndex >= 0 && format.SelectedIndex != (int)a.Format) ProgramRun(SicherungKey, () => DsFeld(d, "format", ((SicherFormat)format.SelectedIndex).ToString())); };
        var vers = new CheckBox { Name = "ds-verschl", Content = "Verschlüsseln (Passwort nötig, nur ZIP)", IsChecked = a.Verschluesselt, Foreground = Text };
        AutomationProperties.SetName(vers, "Verschlüsseln");
        vers.IsCheckedChanged += (_, _) => { if ((vers.IsChecked == true) != a.Verschluesselt) ProgramRun(SicherungKey, () => DsFeld(d, "verschluesselt", vers.IsChecked == true ? "1" : "0")); };
        was.Children.Add(new WrapPanel { Margin = new Thickness(0, 6, 0, 0), Children = { format, vers.Also(x => x.Margin = new Thickness(12, 0, 0, 0)) } });
        if (a.Verschluesselt || _dsOffen?.Art == StandArt.Tresor || Sicherung.Staende(a).Any(s => s.Art == StandArt.Tresor))
        {
            var pw = new TextBox { Name = "ds-pw", PasswordChar = '•', Text = _dsPw, PlaceholderText = $"Passwort (mindestens {Tresor.MinPasswort} Zeichen)", Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(pw, "Passwort für verschlüsselte Stände");
            pw.TextChanged += (_, _) => _dsPw = pw.Text ?? "";
            was.Children.Add(pw);
            was.Children.Add(P("Trendo speichert das Passwort nicht – ohne Passwort lässt sich ein verschlüsselter Stand nie wieder öffnen. Bitte sicher aufschreiben.", K4Warn));
        }
        root.Children.Add(GeldKarte(was, "ds-was-karte"));

        var fehler = Sicherung.Pruefen(a);
        if (fehler.Count > 0 && (a.Quellen.Count > 0 || a.Ziel.Length > 0))
            root.Children.Add(new TextBlock { Name = "ds-fehler", Text = string.Join(" ", fehler), Foreground = K4Warn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });

        if (_dsLaeuft.Length > 0)
        {
            var ab = GeldKnopf("ds-cancel", "Abbrechen", () => { DsAbbrechen(); Show(SicherungKey); }, "Bricht ab – ein halber Stand wird wieder entfernt");
            root.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { new ProgressBar { IsIndeterminate = true, Width = 160, VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Name = "ds-fortschritt", Text = _dsLaeuft, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 700 }, ab } });
        }

        if (_dsRueck is { } plan) root.Children.Add(DsRueckKarte(d, plan));
        if (_dsWeg is { } weg2) root.Children.Add(DsAufraeumKarte(d, a, weg2));

        // Stände
        var staende = a.Ziel.Length > 0 && SicherPfade.OrdnerProblem(a.Ziel, true, out _) is null ? Sicherung.Staende(a) : [];
        var sp = new StackPanel { Name = "ds-staende", Spacing = 4 };
        sp.Children.Add(H("Stände", Schrift.Zwischentitel));
        // Das letzte Ergebnis steht sichtbar auf der Seite (die Kopfzeile ist für kurze Hinweise oft zu schmal)
        if (DsBuch(d).Protokoll.FirstOrDefault(x => x.Auftrag == a.Name) is { } letzt)
            sp.Children.Add(new TextBlock { Name = "ds-letztes", Text = $"Zuletzt ({(Zeit.Lesen(letzt.Zeit) is { } lt ? Zeit.Text(lt) : letzt.Zeit)}): {letzt.Was} – {letzt.Ergebnis}", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        if (staende.Count == 0) sp.Children.Add(P(a.Ziel.Length == 0 ? "Noch kein Ziel gewählt." : "Noch kein Stand – „Jetzt sichern“ legt den ersten an.", Muted, Schrift.Text));
        for (var i = 0; i < Math.Min(staende.Count, 50); i++)
        {
            var s = staende[i];
            var art = s.Art switch { StandArt.Ordner => "Ordner", StandArt.Zip => "ZIP", _ => "ZIP, verschlüsselt" };
            var info = $"{Zeit.Text(s.Zeit)} · {art}" + (s.Groesse > 0 ? " · " + Zeit.Groesse(s.Groesse) : "");
            var ber = _dsBericht.GetValueOrDefault(s.Pfad);
            var zeile = new DockPanel { Name = "ds-stand-" + i, Margin = new Thickness(0, 2) };
            var knoepfe = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            knoepfe.Children.Add(GeldKnopf("ds-stand-pruefen-" + i, "Prüfen", () => ProgramRun(SicherungKey, () => DsPruefen(d, s)), "Jede Datei gegen ihre Prüfsumme – nur lesend").Also(x => AutomationProperties.SetName(x, "Stand vom " + Zeit.Text(s.Zeit) + " prüfen")));
            knoepfe.Children.Add(GeldKnopf("ds-stand-oeffnen-" + i, "Öffnen", () => ProgramRun(SicherungKey, () => DsOeffnen(d, s)), "Inhalt ansehen und Dateien zurückspielen").Also(x => AutomationProperties.SetName(x, "Stand vom " + Zeit.Text(s.Zeit) + " öffnen")));
            DockPanel.SetDock(knoepfe, Avalonia.Controls.Dock.Right);
            zeile.Children.Add(knoepfe);
            var txt = new StackPanel { Spacing = 0 };
            txt.Children.Add(new TextBlock { Text = info, Foreground = _dsOffen?.Pfad == s.Pfad ? Accent : Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center });
            if (ber is not null) txt.Children.Add(new TextBlock { Name = "ds-stand-bericht-" + i, Text = ber.Satz, Foreground = ber.Gut ? K4Good : K4Bad, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            zeile.Children.Add(txt);
            sp.Children.Add(zeile);
        }
        if (staende.Count > 50) sp.Children.Add(P($"… und {staende.Count - 50} ältere Stände.", Muted));
        root.Children.Add(GeldKarte(sp, "ds-staende-karte"));

        if (_dsOffen is { } offen && _dsInhalt is { } inhalt) root.Children.Add(DsInhaltKarte(d, offen, inhalt));
        root.Children.Add(P(Sicherung.Grenze, Muted));
        return root;
    }

    Control DsInhaltKarte(ProgramDocument d, SicherStand s, SicherManifest m)
    {
        var sp = new StackPanel { Name = "ds-inhalt", Spacing = 6 };
        sp.Children.Add(H("Inhalt von „" + s.Name + "“", Schrift.Zwischentitel));
        sp.Children.Add(P($"Gesichert am {(Zeit.Lesen(m.Erstellt) is { } t ? Zeit.Text(t) : m.Erstellt)} · {m.Dateien.Count} Dateien · {Zeit.Groesse(m.Dateien.Sum(f => f.Groesse))}" + (m.Vollstaendig ? "" : $" · {m.NichtGesichert.Count} Datei(en) fehlten beim Sichern") + (_dsUngueltig > 0 ? $" · {_dsUngueltig} ungültige Einträge (werden nie zurückgespielt)" : ""), _dsUngueltig > 0 || !m.Vollstaendig ? K4Warn : Muted));
        var suche = new TextBox { Name = "ds-suche", Text = _dsSuche, PlaceholderText = "Dateien suchen (Name oder Ordner)", Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(suche, "Im Stand suchen");
        OnEnter(suche, () => { _dsSuche = (suche.Text ?? "").Trim(); Show(SicherungKey); });
        sp.Children.Add(suche);
        var quelle = m.Quellen.ToDictionary(q => q.Nr, q => q.Name);
        var treffer = m.Dateien.Where(f => _dsSuche.Length == 0 || f.Pfad.Contains(_dsSuche, StringComparison.OrdinalIgnoreCase)).ToList();
        var liste = new StackPanel { Name = "ds-dateien", Spacing = 0 };
        for (var i = 0; i < Math.Min(treffer.Count, DsMaxDateien); i++)
        {
            var f = treffer[i];
            var c = new CheckBox { Name = "ds-datei-" + i, IsChecked = _dsWahl.Contains(DsSchluessel(f)), Foreground = Text, FontSize = Schrift.Text,
                Content = $"{quelle.GetValueOrDefault(f.Q, "?")}\\{f.Pfad.Replace('/', '\\')}  ·  {Zeit.Groesse(f.Groesse)}  ·  {(Zeit.Lesen(f.Geaendert) is { } g ? Zeit.Kurz(g) : "")}" };
            AutomationProperties.SetName(c, "Zurückspielen: " + f.Pfad);
            c.IsCheckedChanged += (_, _) => { DsWahl(f, c.IsChecked == true); Show(SicherungKey); };
            liste.Children.Add(c);
        }
        sp.Children.Add(liste);
        if (treffer.Count > DsMaxDateien) sp.Children.Add(P($"… und {treffer.Count - DsMaxDateien} weitere – bitte die Suche nutzen. Die ganze Liste steht in „Inhaltsliste des geöffneten Stands (CSV)“.", Muted));
        if (treffer.Count == 0) sp.Children.Add(P("Keine Datei passt zur Suche.", Muted));
        var knoepfe = new WrapPanel();
        knoepfe.Children.Add(GeldKnopf("ds-rueck-wahl", $"Gewählte zurückspielen ({_dsWahl.Count}) …", () => { ProgramRun(SicherungKey, () => DsPlanen(d, false, null)); Show(SicherungKey); }, "An den Originalort – erst als Plan, dann „Ja“"));
        knoepfe.Children.Add(GeldKnopf("ds-rueck-alles", "Ganzen Stand zurückspielen …", () => { ProgramRun(SicherungKey, () => DsPlanen(d, true, null)); Show(SicherungKey); }, "Alle Dateien an den Originalort – erst als Plan, dann „Ja“"));
        knoepfe.Children.Add(GeldKnopf("ds-rueck-ordner", "In einen anderen Ordner …", () => _ = DsWaehleOrdner(d, "rueck"), "Gewählte (oder alle) in einen Ordner deiner Wahl – nichts am Originalort wird berührt"));
        sp.Children.Add(knoepfe);
        return GeldKarte(sp, "ds-inhalt-karte");
    }

    Control DsRueckKarte(ProgramDocument d, RueckPlan plan)
    {
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Plan prüfen: zurückspielen", Schrift.Zwischentitel));
        var vorhanden = plan.Zeilen.Count(z => z.Vorhanden);
        sp.Children.Add(P($"Aus „{plan.Stand.Name}“ {plan.Wohin}: {plan.Zahl(RueckAktion.Anlegen)} Datei(en) neu anlegen, {plan.Zahl(RueckAktion.Ersetzen)} ersetzen, {plan.Zahl(RueckAktion.Ueberspringen)} überspringen.", Text, Schrift.Text));
        var zeilen = plan.Zeilen.Take(10).Select(z => $"• {(z.Aktion switch { RueckAktion.Anlegen => "neu", RueckAktion.Ersetzen => "ersetzen", _ => "bleibt" })}: {z.Ziel}").ToList();
        if (plan.Zeilen.Count > 10) zeilen.Add($"• … und {plan.Zeilen.Count - 10} weitere");
        sp.Children.Add(new TextBlock { Name = "ds-rueck-liste", Text = string.Join("\n", zeilen), Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (vorhanden > 0)
        {
            var ers = new CheckBox { Name = "ds-rueck-ersetzen", Content = $"{vorhanden} vorhandene Datei(en) ersetzen – die heutige Fassung kommt in den Papierkorb", IsChecked = _dsErsetzen, Foreground = Text };
            AutomationProperties.SetName(ers, "Vorhandene Dateien ersetzen");
            ers.IsCheckedChanged += (_, _) => { DsErsetzen(ers.IsChecked == true); Show(SicherungKey); };
            sp.Children.Add(ers);
        }
        var ja = PlatteZiel(GeldKnopf("ds-rueck-yes", "Ja, zurückspielen", () => ProgramRun(SicherungKey, () => DsRueckJa(d)), "Führt genau diesen Plan aus"), () => $"„{plan.Stand.Name}“ {plan.Wohin}");
        if (!CanManageSoftware) { ja.IsEnabled = false; ToolTip.SetTip(ja, Sicherung.NurErwachsene); sp.Children.Add(P(Sicherung.NurErwachsene, K4Warn)); }
        var nein = GeldKnopf("ds-rueck-no", "Abbrechen", () => { _dsRueck = null; _progMsg[SicherungKey] = "Nicht zurückgespielt – nichts geändert."; Show(SicherungKey); });
        sp.Children.Add(new WrapPanel { Children = { ja, nein } });
        return new Border { Name = "ds-rueck-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Child = sp };
    }

    Control DsAufraeumKarte(ProgramDocument d, SicherAuftrag a, List<SicherStand> weg)
    {
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Plan prüfen: alte Stände entfernen", Schrift.Zwischentitel));
        sp.Children.Add(P($"Regeln: die letzten {a.BehaltenLetzte}, je Tag der letzten {a.BehaltenTage} und je Monat der letzten {a.BehaltenMonate} Monate bleiben. Der neueste Stand bleibt immer.", Muted));
        sp.Children.Add(new TextBlock { Name = "ds-weg-liste", Text = string.Join("\n", weg.Take(12).Select(s => "• " + Zeit.Text(s.Zeit) + " (" + s.Name + ")")) + (weg.Count > 12 ? $"\n• … und {weg.Count - 12} weitere" : ""), Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        var ohneKorb = weg.Any(s => Papierkorb.Problem(s.Pfad) is not null);
        if (ohneKorb)
        {
            var end = new CheckBox { Name = "ds-weg-endgueltig", Content = "Dieses Laufwerk hat keinen Papierkorb – endgültig löschen erlauben", IsChecked = _dsEndgueltig, Foreground = K4Warn };
            AutomationProperties.SetName(end, "Endgültig löschen erlauben");
            end.IsCheckedChanged += (_, _) => DsEndgueltig(end.IsChecked == true);
            sp.Children.Add(end);
        }
        else sp.Children.Add(P("Die Stände kommen in den Papierkorb.", Muted));
        var ja = PlatteZiel(GeldKnopf("ds-weg-yes", "Ja, aufräumen", () => ProgramRun(SicherungKey, () => DsAufraeumenJa(d)), "Entfernt genau diese Stände"), () => $"{weg.Count} alte Stände von „{a.Name}“");
        if (!CanManageSoftware) { ja.IsEnabled = false; ToolTip.SetTip(ja, Sicherung.NurErwachsene); sp.Children.Add(P(Sicherung.NurErwachsene, K4Warn)); }
        var nein = GeldKnopf("ds-weg-no", "Abbrechen", () => { _dsWeg = null; _progMsg[SicherungKey] = "Nicht aufgeräumt – alle Stände bleiben."; Show(SicherungKey); });
        sp.Children.Add(new WrapPanel { Children = { ja, nein } });
        return new Border { Name = "ds-weg-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Child = sp };
    }

    Control DsProperties(ProgramDocument d)
    {
        var a = DsAktiv(d); var sp = new StackPanel { Spacing = 6 };
        if (a is null) { sp.Children.Add(P("Kein Auftrag.", Muted)); return sp; }
        sp.Children.Add(H("Auftrag", Schrift.Zwischentitel));
        sp.Children.Add(GeldBeschriftet("Name", GeldFeld(SicherungKey, "ds-f-name", a.Name, "Name des Auftrags", x => DsFeld(d, "name", x), 240)));
        sp.Children.Add(H("Aufbewahren", Schrift.Text));
        sp.Children.Add(GeldBeschriftet("Letzte Stände behalten", GeldFeld(SicherungKey, "ds-f-letzte", a.BehaltenLetzte.ToString(), "Letzte Stände behalten", x => DsFeld(d, "letzte", x), 80)));
        sp.Children.Add(GeldBeschriftet("Je Tag behalten (Tage)", GeldFeld(SicherungKey, "ds-f-tage", a.BehaltenTage.ToString(), "Je Tag behalten", x => DsFeld(d, "tage", x), 80)));
        sp.Children.Add(GeldBeschriftet("Je Monat behalten (Monate)", GeldFeld(SicherungKey, "ds-f-monate", a.BehaltenMonate.ToString(), "Je Monat behalten", x => DsFeld(d, "monate", x), 80)));
        sp.Children.Add(H("Filter", Schrift.Text));
        sp.Children.Add(GeldBeschriftet("Nicht sichern (ein Muster je Zeile)", GeldFeld(SicherungKey, "ds-f-aus", string.Join("\n", a.Ausschliessen), "Ausschlussmuster – Ordner mit \\ am Ende", x => DsFeld(d, "aus", x), 260, multi: true)));
        sp.Children.Add(H("Erinnerung", Schrift.Text));
        sp.Children.Add(GeldBeschriftet("Erinnern alle … Tage (0 = aus)", GeldFeld(SicherungKey, "ds-f-erinnern", a.ErinnernTage.ToString(), "Erinnern alle Tage", x => DsFeld(d, "erinnern", x), 80)));
        sp.Children.Add(P("Trendo erinnert nur, wenn du das Programm öffnest – es legt keine geplante Aufgabe in Windows an.", Muted));
        sp.Children.Add(P(Sicherung.Abgrenzung, Muted));
        var prot = DsBuch(d).Protokoll;
        if (prot.Count > 0)
        {
            sp.Children.Add(H("Protokoll", Schrift.Text));
            foreach (var e in prot.Take(6)) sp.Children.Add(P($"{(Zeit.Lesen(e.Zeit) is { } t ? Zeit.Kurz(t) : e.Zeit)} · {e.Was}: {e.Ergebnis}", e.Ergebnis.Contains("Fehler") || e.Ergebnis.Contains("nicht") ? K4Warn : Muted));
        }
        return sp;
    }
}
