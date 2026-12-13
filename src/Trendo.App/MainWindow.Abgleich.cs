using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Shell;
using Trendo.Core.Sys.Sichern;

namespace Trendo.App;

/// <summary>Echter Papierkorb von Windows für die Studios der Etappe System (nur lesende Prüfung der Einstellungen, dann <see cref="RecycleBin.Move"/>).</summary>
public sealed class WindowsPapierkorb(Principal wer, AuditLog protokoll) : IPapierkorb
{
    public string? Problem(string pfad) => FileBrowser.WindowsTrashProblem(pfad);
    public void Wegwerfen(string pfad)
    {
        if (Problem(pfad) is { } p) throw new IOException($"„{Path.GetFileName(pfad)}“ kann nicht in den Papierkorb: {p}. Es wurde nichts gelöscht.");
        RecycleBin.Move(pfad, wer, protokoll);
    }
}

/// <summary>T-0821c (Etappe 0.9.139 „System“): Studio „Dateien synchronisieren“ (STUDIO-FILESYNC-01) als Programm der Hülle – Bedienung wie FreeFileSync:
/// oben das Ordnerpaar (links ⇄ rechts mit Art), „Vergleichen“, darunter die Vergleichsliste mit links | Aktion | rechts und Filtern nach Kategorie,
/// je Zeile die Richtung änderbar (Klick oder Rechtsklick). „Synchronisieren …“ zeigt den Plan mit genauer Liste; erst „Ja, synchronisieren“ ändert Dateien –
/// nur im Erwachsenen-Profil. Gelöschtes und Überschriebenes kommt in den Papierkorb oder den Versionsordner. Wiederholung nur als Erinnerung in Trendo.
/// Kern: <see cref="Abgleich"/>.</summary>
public partial class MainWindow
{
    public const string AbgleichKey = "abgleich-programm";
    public const string AbgleichStudio = "STUDIO-FILESYNC-01";

    /// <summary>Tests: Papierkorb-Ersatz (nie der echte Papierkorb im Test).</summary>
    public static IPapierkorb? PapierkorbOverride { get; set; }
    IPapierkorb Papierkorb => PapierkorbOverride ?? (_opt.Isolated ? throw new InvalidOperationException("Testmodus: ohne Papierkorb-Ersatz wird nichts gelöscht.") : new WindowsPapierkorb(CurrentPrincipal, _core.Audit));
    /// <summary>Tests: Ordnerwahl ersetzen (Seite, Titel → Pfad oder null).</summary>
    public static Func<string, string?>? OrdnerWahlOverride { get; set; }
    /// <summary>T-0821k K4 – Tests: Dateisystem eines Pfads ersetzen („NTFS“, „FAT32“ …); sonst fragt Trendo Windows (DriveInfo).</summary>
    public static Func<string, string?>? LaufwerksFormatOverride { get; set; }
    /// <summary>T-0821k W2 – Tests: Einlesen einer Seite ersetzen (z. B. „Ordner nicht lesbar“ simulieren); sonst liest Trendo das Dateisystem.</summary>
    public static Func<string, Trendo.Core.Sys.Sichern.DateiFilter, List<string>, CancellationToken, AbgleichEinlesung>? AbgleichLeserOverride { get; set; }

    readonly Dictionary<string, AbgleichPlan> _fsPlan = [];
    readonly HashSet<string> _fsFrage = [];
    readonly HashSet<AbgleichKategorie> _fsAus = [AbgleichKategorie.Gleich];
    CancellationTokenSource? _fsCts; string _fsLaeuft = "";
    /// <summary>T-0825k: Höchstens dreimal je Sekunde neu zeichnen. Bei vielen kleinen Dateien kam das Fenster sonst nicht hinterher.</summary>
    Action<int, int, string> FsFortschritt(CancellationTokenSource cts) { long zuletzt = -1000; return (i, n, f) => { if (Environment.TickCount64 - zuletzt < 330) return; zuletzt = Environment.TickCount64; UiThread.Post(() => { if (_fsCts != cts) return; _fsLaeuft = $"{i} von {n}: {f}"; if (IsShowing(AbgleichKey)) Show(AbgleichKey); }); }; }
    /// <summary>Tests: der laufende Vergleich bzw. Abgleich.</summary>
    public Task? FsLauf { get; private set; }
    public AbgleichPlan? FsPlan(ProgramDocument d) => _fsPlan.GetValueOrDefault(d.Id);
    const int FsMaxZeilen = 400;

    private void InitAbgleich() => RegisterProgram(FachTabs, FsSpec(), "synchronisieren", "abgleichen", "abgleich", "sync", "spiegeln", "ordner vergleichen", "ordnerpaar", "freefilesync", "synctoy", "zweiseitig", "usb-stick abgleichen");

    // ---------------- Zustand ----------------

    public static AbgleichBuch FsBuch(ProgramDocument d) => Abgleich.Lesen(d.Data);
    public static AbgleichPaar? FsAktiv(ProgramDocument d) => Abgleich.Aktives(FsBuch(d));
    /// <summary>T-0821i Nachtrag (Befund 1): Datei des letzten Stands eines Ordnerpaars. Der Name kommt aus dem SHA-256 der (geprüften) Kennung,
    /// der volle Pfad muss in <c>DataRoot\abgleich</c> bleiben – eine Kennung aus dem Dokument führt nie aus dem Ordner heraus.</summary>
    internal string FsStandDatei(AbgleichPaar p) => Trendo.Core.Sys.DokumentIds.Unter(Path.Combine(_core.DataRoot, "abgleich"), Trendo.Core.Sys.DokumentIds.DateiName(p.Id) + ".json");

    /// <summary>T-0825d: Datei mit den Verschiebungen des letzten Laufs (neben dem Stand, gleicher Schutz des Namens).</summary>
    internal string FsUmzugDatei(AbgleichPaar p) => Trendo.Core.Sys.DokumentIds.Unter(Path.Combine(_core.DataRoot, "abgleich"), Trendo.Core.Sys.DokumentIds.DateiName(p.Id) + ".verschoben.json");
    /// <summary>T-0825d: gezeigte Rückfrage „Verschieben zurücknehmen“ (genau diese Liste wird nach dem Ja zurückgenommen).</summary>
    (string Paar, AbgleichUmzuege Liste)? _fsUmFrage;

    /// <summary>„Verschieben zurücknehmen …“: zeigt nur, was zurückkäme (keine Wirkung).</summary>
    public void FsUmzugFragen(ProgramDocument d)
    {
        if (NurPersonSperre(AbgleichKey, "Verschieben zurücknehmen")) return;
        var p = FsAktiv(d) ?? throw new InvalidOperationException("Es ist kein Ordnerpaar gewählt.");
        _fsUmFrage = (p.Id, Abgleich.UmzuegeLaden(FsUmzugDatei(p), p) ?? throw new InvalidOperationException("Beim letzten Abgleich wurde nichts verschoben."));
        _progMsg[AbgleichKey] = "Bitte prüfen und bestätigen.";
    }

    /// <summary>„Ja, zurücknehmen“: jede Datei an ihren alten Ort, wenn sie unverändert und der Ort frei ist – nur Erwachsene, nie durch die KI.</summary>
    public void FsUmzugJa(ProgramDocument d)
    {
        NichtDurchKi("Verschieben zurücknehmen (Seite)");
        if (_fsLaeuft.Length > 0) throw new InvalidOperationException("Gerade läuft ein Vergleich oder Abgleich – bitte warten oder abbrechen.");
        var p = FsAktiv(d); if (p is null || _fsUmFrage is not { } f || f.Paar != p.Id) throw new InvalidOperationException("Bitte zuerst „Verschieben zurücknehmen …“.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "Verschieben zurücknehmen (Seite)"); throw new UnauthorizedAccessException(Abgleich.NurErwachsene); }
        var wer = CurrentPrincipal; var datei = FsUmzugDatei(p); var cts = _fsCts = new CancellationTokenSource(); var fertig = new TaskCompletionSource(); FsLauf = fertig.Task;
        _fsUmFrage = null; _fsPlan.Remove(d.Id); _fsFrage.Remove(d.Id); _progMsg[AbgleichKey] = _fsLaeuft = "Nehme das Verschieben zurück …";
        _ = Task.Run(() => // T-0825k B14: viele Dateien oder ein langsames Laufwerk halten das Fenster nicht auf
        {
            string meldung;
            try
            {
                var (n, meld, rest) = Abgleich.VerschiebenZuruecknehmen(wer, p, f.Liste, _core.Audit, FsFortschritt(cts), cts.Token);
                Abgleich.UmzuegeSpeichern(datei, new AbgleichUmzuege { Links = f.Liste.Links, Rechts = f.Liste.Rechts, Zeit = f.Liste.Zeit, Liste = rest });
                meldung = (rest.Count > 0 ? "Abgebrochen. " : "") + (n == 1 ? "1 Datei ist" : $"{n} Dateien sind") + " wieder am alten Ort." + (meld.Count > 0 ? $" {meld.Count} blieben, wo sie sind: " + string.Join(" · ", meld.Take(3)) : "") + (rest.Count > 0 ? $" {rest.Count} kannst du noch zurücknehmen." : "")
                    + (n == 0 ? "" : p.Art == AbgleichArt.Zweiseitig ? " Achtung: Der nächste Abgleich überträgt den alten Ort auch auf die andere Seite." : " Achtung: Der nächste Abgleich verschiebt sie wieder. Soll es so bleiben, verschieb sie auch links zurück.");
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidOperationException) { meldung = "Zurücknehmen ging nicht: " + x.Message; }
            UiThread.Post(() => { try { _fsCts = null; _fsLaeuft = ""; _progMsg[AbgleichKey] = meldung; if (IsShowing(AbgleichKey)) Show(AbgleichKey); else NotifyFileResult(meldung); } finally { fertig.TrySetResult(); } });
        });
    }

    void FsAendern(ProgramDocument d, string label, Action<AbgleichBuch, AbgleichPaar> change)
    {
        if (_fsLaeuft.Length > 0) throw new InvalidOperationException("Gerade läuft ein Vergleich oder Abgleich – bitte warten oder abbrechen.");
        var b = FsBuch(d); var p = Abgleich.Aktives(b) ?? throw new InvalidOperationException("Leg zuerst ein Ordnerpaar an („Neues Ordnerpaar“).");
        change(b, p); GeldSetzen(d, label, Abgleich.Json(b));
        _fsPlan.Remove(d.Id); _fsFrage.Remove(d.Id); // geänderte Einstellungen → neu vergleichen
    }

    public void FsNeuesPaar(ProgramDocument d)
    {
        if (NurPersonSperre(AbgleichKey, "Neues Ordnerpaar")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = FsBuch(d); var p = Abgleich.NeuesPaar(b);
        GeldSetzen(d, "Neues Ordnerpaar", Abgleich.Json(b)); _fsPlan.Remove(d.Id); _fsFrage.Remove(d.Id);
        _progMsg[AbgleichKey] = $"„{p.Name}“ angelegt – jetzt links und rechts einen Ordner wählen.";
    }

    public void FsWaehlePaar(ProgramDocument d, string id)
    {
        var b = FsBuch(d); if (b.Aktiv == id || b.Paare.All(p => p.Id != id)) return;
        b.Aktiv = id; GeldSetzen(d, "Ordnerpaar gewählt", Abgleich.Json(b)); _fsPlan.Remove(d.Id); _fsFrage.Remove(d.Id);
    }

    public void FsPaarLoeschen(ProgramDocument d)
    {
        if (NurPersonSperre(AbgleichKey, "Ordnerpaar aus der Liste")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = FsBuch(d); var p = Abgleich.Aktives(b) ?? throw new InvalidOperationException("Es ist kein Ordnerpaar gewählt.");
        b.Paare.Remove(p); b.Aktiv = b.Paare.FirstOrDefault()?.Id ?? "";
        GeldSetzen(d, "Ordnerpaar entfernt", Abgleich.Json(b)); _fsPlan.Remove(d.Id); _fsFrage.Remove(d.Id);
        _progMsg[AbgleichKey] = $"„{p.Name}“ aus der Liste genommen – die Ordner selbst bleiben unberührt. Strg+Z holt es zurück.";
    }

    /// <summary>Ordner für links oder rechts setzen (Ordnerwahl der Person; öffentlich für Tests). Der Pfad wird wie jeder Pfad aus einem Dokument geprüft.</summary>
    /// <summary>T-0821c (Lehre Paket a): Text, wenn Claude oder die KI-Bedienung einen Knopf mit Plattenwirkung auslösen will – das tut nur die Person selbst.</summary>
    public const string NurPersonSelbst = "Das macht nur die Person selbst: Abgleichen, Sichern, Zurückspielen und alte Stände entfernen löst die KI nie aus – nichts geändert.";

    /// <summary>T-0821c (Lehre Paket a): Knöpfe mit Plattenwirkung lehnen ab, solange ein KI-Schritt läuft (auch nach einer Zustimmungskarte). Eintrag „ki.denied“ im Protokoll.</summary>
    void NichtDurchKi(string was)
    {
        if (!KiActing) return;
        _core.Audit.Append(CurrentPrincipal.Name, "ki.denied", was);
        throw new InvalidOperationException(NurPersonSelbst);
    }

    /// <summary>T-0821c (Lehre Paket a): Kinderprofil (<c>!CanManageSoftware</c>) – nur Ordner der Freigabeliste (<see cref="KidPickAllowed"/>), sonst abgelehnt mit „rbac.denied“.</summary>
    void KindOrdner(string? pfad, string was)
    {
        if (CanManageSoftware || pfad is { Length: > 0 } p && KidPickAllowed(p)) return;
        _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", was);
        throw new UnauthorizedAccessException(Rbac.NurErwachseneOrt);
    }

    public void FsSetzeOrdner(ProgramDocument d, bool links, string pfad)
    {
        KindOrdner(pfad, links ? "Abgleich: Ordner links" : "Abgleich: Ordner rechts");
        if (SicherPfade.OrdnerProblem(pfad, !links, out var voll) is { } g) throw new ArgumentException((links ? "Links: " : "Rechts: ") + g);
        var fat = false;
        FsAendern(d, links ? "Ordner links" : "Ordner rechts", (_, p) => { if (links) p.Links = voll; else p.Rechts = voll; p.StundeIgnorieren = fat = Abgleich.FatSeite(p, LaufwerksFormatOverride); }); // T-0821k K4: nur bei FAT/exFAT an
        _progMsg[AbgleichKey] = (links ? "Links: " : "Rechts: ") + voll
            + (fat ? " · Eine Seite liegt auf FAT/exFAT (z. B. USB-Stick): „1 Stunde ignorieren“ ist an, weil diese Laufwerke die Zeit bei der Zeitumstellung um genau eine Stunde verschieben." : "");
    }

    async Task FsWaehleOrdner(ProgramDocument d, bool links)
    {
        var titel = links ? "Ordner für links wählen" : "Ordner für rechts wählen";
        string? pfad;
        if (OrdnerWahlOverride is { } o) pfad = o(titel);
        else pfad = (await PickFolders(new FolderPickerOpenOptions { Title = titel, AllowMultiple = false })).Select(x => x.TryGetLocalPath()).OfType<string>().FirstOrDefault();
        if (pfad is null) return;
        ProgramRun(AbgleichKey, () => FsSetzeOrdner(d, links, pfad));
    }

    public void FsFeld(ProgramDocument d, string feld, string wert)
    {
        var w = (wert ?? "").Trim();
        FsAendern(d, "Einstellung", (_, p) =>
        {
            switch (feld)
            {
                case "name": if (w.Length is 0 or > 80) throw new ArgumentException("Name: 1 bis 80 Zeichen."); p.Name = w; break;
                case "art": p.Art = Enum.Parse<AbgleichArt>(w); break;
                case "inhalt": p.NachInhalt = w == "1"; break;
                case "stunde": p.StundeIgnorieren = w == "1"; break;
                case "verschieben": p.VerschiebenErkennen = w == "1"; break;
                case "ablage": p.Ablage = Enum.Parse<AbgleichAblage>(w); break;
                case "erinnern":
                    if (!int.TryParse(w.Length == 0 ? "0" : w, out var t) || t is < 0 or > 365) throw new ArgumentException("Erinnern: 0 (aus) bis 365 Tage.");
                    p.ErinnernTage = t; break;
                case "aus" or "nur":
                    var muster = w.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    if (muster.Count > DateiFilter.MaxMuster) throw new ArgumentException($"Höchstens {DateiFilter.MaxMuster} Muster.");
                    foreach (var m in muster) if (DateiFilter.MusterProblem(m) is { } mp) throw new ArgumentException(mp);
                    if (feld == "aus") p.Ausschliessen = muster; else p.NurDiese = muster;
                    break;
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
        });
    }

    // ---------------- Vergleichen, Plan, Ausführen ----------------

    /// <summary>Vergleich im Hintergrund – ändert nichts auf der Platte.</summary>
    public void FsVergleichen(ProgramDocument d)
    {
        if (_fsLaeuft.Length > 0) { _progMsg[AbgleichKey] = "Läuft schon – bitte warten."; return; }
        var p = FsAktiv(d) ?? throw new InvalidOperationException("Leg zuerst ein Ordnerpaar an.");
        if (Abgleich.Pruefen(p) is { Count: > 0 } fehler) throw new InvalidOperationException(string.Join(" ", fehler));
        KindOrdner(p.Links, "Abgleich vergleichen: links"); KindOrdner(p.Rechts, "Abgleich vergleichen: rechts");
        AbgleichStand? stand = null; string? standHinweis = null;
        if (p.Art == AbgleichArt.Zweiseitig)
        {
            try { stand = Abgleich.StandLaden(FsStandDatei(p), p); }
            catch (InvalidDataException e) { standHinweis = e.Message; }
        }
        var korb = Papierkorb; var cts = _fsCts = new CancellationTokenSource(); _fsLaeuft = "Vergleiche …"; _fsFrage.Remove(d.Id);
        _progMsg[AbgleichKey] = "Vergleiche „" + p.Name + "“ …";
        var fertig = new TaskCompletionSource(); FsLauf = fertig.Task;
        _ = Task.Run(() =>
        {
            AbgleichPlan? plan = null; string meldung;
            try
            {
                plan = Abgleich.Vergleichen(p, stand, korb, DateTimeOffset.UtcNow, cts.Token, AbgleichLeserOverride);
                meldung = $"Verglichen: {plan.Zeilen.Count(z => !z.Ordner)} Dateien. " + Abgleich.Zusammenfassung(plan) + (stand is null && p.Art == AbgleichArt.Zweiseitig ? " (Erster zweiseitiger Lauf: Trendo löscht dabei nichts.)" : "") + (standHinweis is null ? "" : " " + standHinweis);
            }
            catch (OperationCanceledException) { meldung = "Vergleich abgebrochen – nichts geändert."; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { meldung = "Vergleich ging nicht: " + e.Message; }
            UiThread.Post(() =>
            {
                try
                {
                    _fsLaeuft = ""; if (plan is not null) _fsPlan[d.Id] = plan; _progMsg[AbgleichKey] = meldung;
                    if (IsShowing(AbgleichKey)) Show(AbgleichKey);
                }
                finally { fertig.TrySetResult(); }
            });
        });
        Show(AbgleichKey);
    }

    /// <summary>„Synchronisieren …“: zeigt nur den Plan mit Ja-Knopf (keine Wirkung).</summary>
    public void FsFragen(ProgramDocument d)
    {
        if (NurPersonSperre(AbgleichKey, "Synchronisieren")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (!_fsPlan.TryGetValue(d.Id, out var plan)) throw new InvalidOperationException("Erst „Vergleichen“ – dann siehst du genau, was passiert.");
        if (!plan.Arbeit.Any()) throw new InvalidOperationException("Nichts zu tun – beide Seiten sind gleich (oder alle Zeilen stehen auf „nichts tun“).");
        _fsFrage.Add(d.Id);
        _progMsg[AbgleichKey] = "Plan prüfen und bestätigen.";
    }

    public void FsAbbrechenFrage(ProgramDocument d) { _fsFrage.Remove(d.Id); _progMsg[AbgleichKey] = "Nicht synchronisiert – nichts geändert."; }

    /// <summary>Richtung einer Zeile ändern (Person entscheidet, z. B. bei Konflikten).</summary>
    public void FsSetzeAktion(ProgramDocument d, string pfad, AbgleichAktion a)
    {
        if (!_fsPlan.TryGetValue(d.Id, out var plan) || plan.Zeilen.FirstOrDefault(z => z.Pfad == pfad) is not { } z) throw new InvalidOperationException("Diese Zeile gibt es nicht mehr – bitte neu vergleichen.");
        if (!Abgleich.Wahl(z).Contains(a)) throw new InvalidOperationException("Diese Aktion passt nicht zu dieser Zeile.");
        z.Aktion = a; _fsFrage.Remove(d.Id);
        _progMsg[AbgleichKey] = $"„{pfad}“: {Abgleich.AktionText(a)}.";
    }

    /// <summary>„Ja, synchronisieren“ – erst hier werden Dateien geändert (nur Erwachsene, Rechte-Kern prüft zusätzlich im Kern).</summary>
    public void FsJa(ProgramDocument d)
    {
        NichtDurchKi("Abgleich ausführen (Seite)");
        if (!_fsFrage.Contains(d.Id) || !_fsPlan.TryGetValue(d.Id, out var plan)) throw new InvalidOperationException("Bitte zuerst „Synchronisieren …“ und den Plan ansehen.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "Abgleich ausführen (Seite)"); throw new UnauthorizedAccessException(Abgleich.NurErwachsene); }
        if (_fsLaeuft.Length > 0) throw new InvalidOperationException("Läuft schon.");
        var p = FsAktiv(d)!; var korb = Papierkorb; var wer = CurrentPrincipal; var cts = _fsCts = new CancellationTokenSource();
        _fsFrage.Remove(d.Id); _fsLaeuft = "Synchronisiere …"; _progMsg[AbgleichKey] = "Synchronisiere „" + p.Name + "“ …";
        var fertig = new TaskCompletionSource(); FsLauf = fertig.Task;
        _ = Task.Run(() =>
        {
            AbgleichErgebnis? e = null; string meldung; AbgleichStand? stand = null;
            try
            {
                e = Abgleich.Ausfuehren(wer, plan, korb, _core.Audit, FsFortschritt(cts), cts.Token);
                var umDatei = FsUmzugDatei(p); // T-0825d: auch nach einem Abbruch – Erledigtes lässt sich zurücknehmen
                if (e.Verschoben.Count > 0 || File.Exists(umDatei)) Abgleich.UmzuegeSpeichern(umDatei, Abgleich.Umzuege(plan, e, DateTimeOffset.UtcNow));
                if (p.Art == AbgleichArt.Zweiseitig && !e.Abgebrochen)
                {
                    // T-0821k W1: nicht entschiedene Konflikte und Zeilen mit Fehler behalten ihren alten Stand-Eintrag (sonst überschriebe der nächste Lauf still)
                    AbgleichStand? alt = null;
                    try { alt = Abgleich.StandLaden(FsStandDatei(p), p); }
                    catch (InvalidDataException x) { System.Diagnostics.Trace.WriteLine("Abgleich: alter Stand unlesbar, offene Zeilen bekommen keinen Eintrag – " + x.Message); }
                    stand = Abgleich.StandNachLauf(p, plan, e, alt, default, AbgleichLeserOverride); Abgleich.StandSpeichern(FsStandDatei(p), stand);
                }
                meldung = $"Fertig: {e.Kopiert} kopiert ({Zeit.Groesse(e.Bytes)}), " + (e.Verschoben.Count > 0 ? $"{e.Verschoben.Count} verschoben, " : "") + $"{e.Geloescht} entfernt" + (e.Uebersprungen > 0 ? $", {e.Uebersprungen} übersprungen" : "") + (e.Fehler > 0 ? $", {e.Fehler} mit Fehler (siehe Protokoll)" : "") + ".";
                if (e.Abgebrochen) meldung = "Abgebrochen: " + meldung["Fertig: ".Length..];
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidOperationException) { meldung = "Abgleich ging nicht: " + x.Message; }
            UiThread.Post(() =>
            {
                try
                {
                    _fsLaeuft = ""; _fsPlan.Remove(d.Id); _progMsg[AbgleichKey] = meldung;
                    if (e is not null)
                        d.Edit("Abgleich protokolliert", x =>
                        {
                            var b = Abgleich.Lesen(x); var jetzt = DateTimeOffset.UtcNow;
                            Abgleich.Protokollieren(b, Abgleich.Eintrag(p, e, jetzt)); _fsEigene.Add(BizJson.To(b.Protokoll[0]).ToJsonString());
                            if (b.Paare.FirstOrDefault(q => q.Id == p.Id) is { } q2 && e.Fehler == 0 && !e.Abgebrochen) q2.LetzterLauf = Zeit.Iso(jetzt);
                            foreach (var (k, v) in Abgleich.Json(b).ToList()) x[k] = v?.DeepClone();
                        });
                    if (IsShowing(AbgleichKey)) Show(AbgleichKey); else NotifyFileResult(meldung);
                }
                finally { fertig.TrySetResult(); } // Aufrufer und Tests sehen „fertig“ erst, wenn Protokoll und Seite stehen
            });
        });
    }

    public void FsAbbrechen() { _fsCts?.Cancel(); _progMsg[AbgleichKey] = "Wird abgebrochen …"; }

    async Task FsProfileEinlesen(ProgramDocument d)
    {
        if (NurPersonSperre(AbgleichKey, "Profile einlesen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        string? datei;
        if (OrdnerWahlOverride is { } o) datei = o("Profile einlesen");
        else datei = (await PickOpenFiles(new FilePickerOpenOptions { Title = "Profile einlesen", AllowMultiple = false, FileTypeFilter = [new FilePickerFileType("Abgleich-Profile") { Patterns = ["*.json"] }] })).Select(x => x.TryGetLocalPath()).OfType<string>().FirstOrDefault();
        if (datei is null) return;
        ProgramRun(AbgleichKey, () => FsProfileAus(d, datei));
    }

    /// <summary>Profile aus einer JSON-Datei übernehmen (öffentlich für Tests). Jede Angabe wird geprüft.</summary>
    public void FsProfileAus(ProgramDocument d, string datei)
    {
        if (SichererPfad.Grund(datei, [".json"], out var voll) is { } g) throw new ArgumentException(g);
        if (new FileInfo(voll).Length > 2_000_000) throw new InvalidDataException("Die Datei ist zu groß für eine Profildatei.");
        var (neu, ab) = Abgleich.ProfileEinlesen(File.ReadAllText(voll));
        if (neu.Count > 0)
        {
            var b = FsBuch(d);
            if (b.Paare.Count + neu.Count > Abgleich.MaxPaare) throw new InvalidOperationException($"Höchstens {Abgleich.MaxPaare} Ordnerpaare je Dokument.");
            b.Paare.AddRange(neu); b.Aktiv = neu[0].Id; GeldSetzen(d, "Profile eingelesen", Abgleich.Json(b)); _fsPlan.Remove(d.Id);
        }
        _progMsg[AbgleichKey] = $"{neu.Count} Ordnerpaar(e) übernommen." + (ab.Count > 0 ? " Nicht übernommen: " + string.Join(" · ", ab) : "");
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Filter vorschlagen“: Die KI schlägt Ausschlussmuster für das aktive Ordnerpaar vor (z. B. Zwischendateien eines Programms).
    /// Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt. Trendo prüft jedes Muster; Pfade, Laufwerke und „..“ lehnt es ab.</summary>
    ProgramKiAction FsKiFilter => new(new AssistAction("filter.vorschlagen", "Filter vorschlagen",
        ["filter", "ausschließen", "ausschliessen", "ignorieren", "muster", "nicht abgleichen", "nicht synchronisieren", "temporär", "zwischendateien", "überspringen"],
        [new AssistParam("muster", "Muster mit Komma getrennt, z. B. *.tmp, *.bak, node_modules\\", Multiline: true), new AssistParam("grund", "Warum, in einem kurzen Satz", Required: false, Default: "")]),
        (d, a) =>
        {
            var roh = (a.GetValueOrDefault("muster") ?? "").Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => x.Trim('"', '\'', '`')).Where(x => x.Length > 0).ToList();
            if (roh.Count == 0) throw new InvalidOperationException("Die KI hat kein Muster geliefert. Nichts übernommen.");
            foreach (var m in roh) if (DateiFilter.MusterProblem(m) is { } mp) throw new InvalidOperationException("Ein Vorschlag der KI geht nicht: " + mp + " Nichts übernommen.");
            var b = FsBuch(d); var p = Abgleich.Aktives(b) ?? throw new InvalidOperationException("Es gibt kein Ordnerpaar. Nichts übernommen.");
            var neu = roh.Where(m => !p.Ausschliessen.Contains(m, StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (neu.Count == 0) throw new InvalidOperationException("Diese Muster stehen schon in der Liste. Nichts geändert.");
            if (p.Ausschliessen.Count + neu.Count > DateiFilter.MaxMuster) throw new InvalidOperationException($"Höchstens {DateiFilter.MaxMuster} Muster je Ordnerpaar. Nichts übernommen.");
            p.Ausschliessen.AddRange(neu); GeldSetzen(d, "Filter von der KI", Abgleich.Json(b)); _fsPlan.Remove(d.Id); _fsFrage.Remove(d.Id);
            _progMsg[AbgleichKey] = $"KI: {neu.Count} Ausschluss-Muster für „{p.Name}“: {string.Join(", ", neu)}" + (a.GetValueOrDefault("grund") is { Length: > 0 } gr ? $" – {gr}" : "") + ". Bitte neu vergleichen.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Muster in die Ausschlussliste – ein Rückgängig-Schritt nimmt sie wieder heraus. Dateien werden dabei nicht angefasst." };

    /// <summary>Nach jeder KI-Änderung: nur neue Ausschlussmuster sind erlaubt – Ordner, Art, Ablage, Erinnerung, Einschlüsse und Protokoll stellt nur die Person ein.</summary>
    public static string? FsKiCheck(JsonObject vorher, JsonObject nachher) => FsKiCheck(vorher, nachher, null);

    /// <summary>Protokollzeilen, die Trendo selbst nach einem bestätigten Abgleich geschrieben hat (nur im Arbeitsspeicher). Nur sie dürfen in einem Claude-Schritt
    /// dazukommen – ein „Ja, synchronisieren“ über die Platte schreibt Protokoll und „zuletzt“, die KI selbst kann keine Zeile und keinen Zeitpunkt erfinden.</summary>
    readonly HashSet<string> _fsEigene = new(StringComparer.Ordinal);

    /// <summary>Wie <see cref="FsKiCheck(JsonObject, JsonObject)"/>; <paramref name="eigene"/> = von Trendo geschriebene Protokollzeilen, die dazukommen dürfen
    /// (dann darf sich auch „zuletzt abgeglichen“ ändern).</summary>
    public static string? FsKiCheck(JsonObject vorher, JsonObject nachher, IReadOnlySet<string>? eigene)
    {
        var a = Abgleich.Lesen(vorher); var b = Abgleich.Lesen(nachher);
        if (Protokollzeilen.NeuVonTrendo(a.Protokoll.Select(z => BizJson.To(z).ToJsonString()).ToList(), b.Protokoll.Select(z => BizJson.To(z).ToJsonString()).ToList(), eigene, Abgleich.MaxProtokoll) is not { } neuDurchTrendo)
            return "Das Protokoll schreibt nur Trendo selbst.";
        if (a.Paare.Count != b.Paare.Count) return "Die KI darf in „Dateien synchronisieren“ nur Ausschlussmuster vorschlagen – keine Ordnerpaare anlegen oder entfernen.";
        foreach (var x in a.Paare)
        {
            var y = b.Paare.FirstOrDefault(q => q.Id == x.Id);
            if (y is null) return "Die KI darf keine Ordnerpaare entfernen.";
            if (y.Links != x.Links || y.Rechts != x.Rechts || y.Art != x.Art || y.Ablage != x.Ablage || y.NachInhalt != x.NachInhalt || y.StundeIgnorieren != x.StundeIgnorieren || y.VerschiebenErkennen != x.VerschiebenErkennen || y.ErinnernTage != x.ErinnernTage || y.Name != x.Name
                || (y.LetzterLauf != x.LetzterLauf && neuDurchTrendo == 0) || !y.NurDiese.SequenceEqual(x.NurDiese)) return "Ordner, Art und Ablage stellt nur die Person ein – die KI schlägt nur Filter vor.";
            if (!x.Ausschliessen.All(m => y.Ausschliessen.Contains(m))) return "Die KI darf keine Ausschlussmuster entfernen.";
            foreach (var m in y.Ausschliessen.Except(x.Ausschliessen)) if (DateiFilter.MusterProblem(m) is { } mp) return mp;
            if (y.Ausschliessen.Count > DateiFilter.MaxMuster) return $"Höchstens {DateiFilter.MaxMuster} Muster.";
        }
        return null;
    }

    // ---------------- Programm ----------------

    ProgramSpec FsSpec() => new(AbgleichKey, AbgleichStudio, "Dateien synchronisieren")
    {
        Sentence = "Zwei Ordner vergleichen und abgleichen – spiegeln, aktualisieren oder zweiseitig, mit Vorschau jeder Aktion. Erst dein Ja ändert Dateien; Gelöschtes kommt in den Papierkorb oder einen Versionsordner.",
        Folder = "Abgleich",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Ordnerpaare"] = 0, ["Abgleich"] = 0, ["Profile"] = 1 },
        Templates =
        [
            new("leer", "Neues Ordnerpaar", "Ein leeres Paar mit üblichen Ausschlüssen", () => { var b = new AbgleichBuch(); Abgleich.NeuesPaar(b); return Abgleich.Json(b); }),
            new("beispiel", "Beispiel: Dokumente auf USB-Stick", "Zwei Paare (Spiegeln und Zweiseitig) – Ordner wählst du selbst", Abgleich.Beispiel),
        ],
        Ribbon =
        [
            ("Abgleich", [
                new ProgramCmd("fs-vergleichen", "Vergleichen", d => FsVergleichen(d), Primary: true, Tip: "Beide Seiten einlesen und jede Abweichung zeigen – ändert nichts (F5)"),
                new ProgramCmd("fs-sync", "Synchronisieren …", d => FsFragen(d), Tip: "Zeigt den Plan – erst „Ja, synchronisieren“ ändert Dateien") { NurPerson = true },
            ]),
            ("Ordnerpaare", [
                new ProgramCmd("fs-neu", "Neues Ordnerpaar", d => FsNeuesPaar(d), Tip: "Weiteres Paar links ⇄ rechts (Strg+Umschalt+N)") { NurPerson = true },
                new ProgramCmd("fs-del", "Ordnerpaar aus der Liste", d => FsPaarLoeschen(d), Level: 1, Tip: "Nur aus der Liste – die Ordner bleiben unberührt") { NurPerson = true },
            ]),
            ("Profile", [
                new ProgramCmd("fs-import", "Profile einlesen …", d => _ = FsProfileEinlesen(d), Tip: "Ordnerpaare aus einer Profildatei (JSON) übernehmen – jede Angabe wird geprüft") { NurPerson = true },
            ]),
        ],
        Exports =
        [
            new("vorschau", "Vorschau als Tabelle (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Abgleich.PlanCsv(FsPlan(d) ?? throw new InvalidOperationException("Erst „Vergleichen“ – dann gibt es eine Vorschau.")), new System.Text.UTF8Encoding(true)))),
            new("protokoll", "Protokoll (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Abgleich.ProtokollCsv(FsBuch(d)), new System.Text.UTF8Encoding(true)))),
            new("profile", "Ordnerpaare als Profildatei (JSON)", ".json", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Abgleich.ProfileJson(FsBuch(d)), new System.Text.UTF8Encoding(false)))),
        ],
        SimpleExports = 1,
        KiActions = [FsKiFilter],
        KiCheck = (v, n) => FsKiCheck(v, n, _fsEigene),
        KiView = d => Abgleich.Json(Abgleich.KiSicht(Abgleich.Lesen(d))), // T-0821k W3: Ordnerpfade und Protokoll geschwärzt
        KiNurSicht = true, KiSichtExporte = ["protokoll"],
        KiLocked = ["aktiv"], // Ordnerpaare und Protokoll prüft FsKiCheck feiner: die KI ergänzt nur Ausschlussmuster, Protokollzeilen kommen nur aus bestätigten Läufen
        KiHint = "In „Dateien synchronisieren“ schlägst du mit „filter.vorschlagen“ nur Ausschlussmuster vor: muster (Komma-Liste wie *.tmp, *.bak, node_modules\\), grund. "
               + "Keine Pfade mit Laufwerk, kein „..“. Ordner, Art und das Abgleichen selbst bestimmt nur die Person.",
        Menus = d =>
        [
            new("Abgleich",
            [
                new("fs-key-vergleichen", "Vergleichen", () => ProgramRun(AbgleichKey, () => FsVergleichen(d)), "F5"),
                new("fs-key-neu", "Neues Ordnerpaar", () => ProgramRun(AbgleichKey, () => FsNeuesPaar(d)), "Strg+Umschalt+N"),
            ]),
        ],
        FirstStepStreifen = true, FirstStep = new("Ordner links wählen", "Wähl links den Ordner, von dem aus abgeglichen wird, und rechts das Ziel (z. B. den USB-Stick). Dann „Vergleichen“ – geändert wird erst nach deinem Ja.",
            d => { if (FsAktiv(d) is null) FsNeuesPaar(d); _ = FsWaehleOrdner(d, true); }, d => FsAktiv(d) is not { Links.Length: > 0 }),
        Workspace = FsWorkspace, DataCheck = d => FsBuch(d),
        Properties = FsProperties,
        Status = d =>
        {
            var p = FsAktiv(d); if (p is null) return "Kein Ordnerpaar";
            var s = $"„{p.Name}“ · {Abgleich.ArtName(p.Art)} · " + (Zeit.Lesen(p.LetzterLauf) is { } t ? "zuletzt " + Zeit.Text(t) : "noch nie abgeglichen");
            return _fsPlan.TryGetValue(d.Id, out var plan) ? s + " · " + Abgleich.Zusammenfassung(plan) : s;
        },
        Help = "Links steht der Ausgangsordner, rechts das Ziel. „Spiegeln“ macht rechts genau wie links (auch Löschen), „Aktualisieren“ kopiert nur Neues und Geändertes nach rechts, "
             + "„Zweiseitig“ übernimmt Änderungen von beiden Seiten und merkt sich den letzten Stand – so erkennt es Löschen und Konflikte. Gleich ist eine Datei bei gleicher Größe und Änderungszeit "
             + "(± 2 Sekunden; genau 1 Stunde Unterschied nach der Zeitumstellung zählt auf Wunsch auch als gleich) oder – mit „Inhalt vergleichen“ – bei gleichem Inhalt. "
             + "Hast du eine Datei nur verschoben oder umbenannt, zieht Trendo sie auf der anderen Seite nach, statt sie zu entfernen und neu zu kopieren – bei „Spiegeln“ und „Zweiseitig“, und nur bei genau einem Gegenstück mit gleichem Inhalt. "
             + "„Verschieben zurücknehmen …“ bringt die Dateien des letzten Laufs an ihren alten Ort. "
             + "„Vergleichen“ ändert nichts. Die Liste zeigt je Datei, was geschehen soll; ein Klick auf die Aktion oder ein Rechtsklick ändert sie. „Synchronisieren …“ zeigt den Plan, erst „Ja, synchronisieren“ ändert Dateien – "
             + "nur in einem Erwachsenen-Profil. Gelöschtes und Überschriebenes kommt in den Papierkorb; wo es keinen gibt (USB-Stick), in den Versionsordner „.trendo-versionen“. "
             + "Verknüpfungen (Junctions) verfolgt Trendo nicht. Netzwerkpfade (\\\\server\\…) gehen hier nicht. Wiederholen: Trendo erinnert dich nach der eingestellten Zahl an Tagen – eine Windows-Aufgabe legt es nicht an.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control FsWorkspace(ProgramDocument d)
    {
        var b = FsBuch(d); var p = Abgleich.Aktives(b);
        var root = new StackPanel { Name = "fs-work", [WorkSurface.KindProperty] = "Ordnerpaar mit Vergleichsliste links – Aktion – rechts (wie FreeFileSync)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) };
        var bar = new WrapPanel { Name = "fs-paare" };
        for (var i = 0; i < b.Paare.Count; i++)
        {
            var x = b.Paare[i]; var xid = x.Id; var on = x.Id == p?.Id;
            var btn = new Button { Name = "fs-paar-" + i, Content = x.Name + (Abgleich.Faellig(x, DateTimeOffset.UtcNow) ? " · fällig" : ""), Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 6),
                Background = on ? GeldWahl : Brushes.Transparent, BorderBrush = on ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(btn, "Ordnerpaar " + x.Name + (on ? " (gewählt)" : ""));
            btn.Click += (_, _) => ProgramRun(AbgleichKey, () => FsWaehlePaar(d, xid));
            bar.Children.Add(btn);
        }
        root.Children.Add(bar);
        if (p is null) { root.Children.Add(P("Kein Ordnerpaar – oben „Neues Ordnerpaar“.", Muted)); return root; }

        if (Abgleich.Faellig(p, DateTimeOffset.UtcNow))
            root.Children.Add(new Border { Name = "fs-faellig", BorderBrush = K4Warn, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8),
                Child = P(Zeit.Lesen(p.LetzterLauf) is { } t ? $"Erinnerung: „{p.Name}“ wurde zuletzt am {Zeit.Text(t)} abgeglichen – du wolltest alle {p.ErinnernTage} Tage." : $"Erinnerung: „{p.Name}“ wurde noch nie abgeglichen.", Text, Schrift.Text) });

        // Ordnerpaar: links ⇄ Art ⇄ rechts
        var kopf = new Grid { Name = "fs-kopf", ColumnDefinitions = new ColumnDefinitions("*,12,Auto,12,*") };
        Control Seite(bool links)
        {
            var pfad = links ? p.Links : p.Rechts;
            var t = new TextBox { Name = links ? "fs-links" : "fs-rechts", Text = pfad, IsReadOnly = true, PlaceholderText = links ? "Links: noch nichts gewählt (Ausgang)" : "Rechts: noch nichts gewählt (z. B. USB-Stick)", TextWrapping = TextWrapping.NoWrap };
            AutomationProperties.SetName(t, links ? "Ordner links" : "Ordner rechts"); ToolTip.SetTip(t, pfad.Length > 0 ? pfad : "Noch kein Ordner gewählt");
            var w = GeldKnopf(links ? "fs-links-wahl" : "fs-rechts-wahl", "Ordner …", () => _ = FsWaehleOrdner(d, links), links ? "Ordner für links wählen" : "Ordner für rechts wählen");
            return new StackPanel { Spacing = 2, Children = { new TextBlock { Text = links ? "Links" : "Rechts", Foreground = Muted, FontSize = Schrift.Hilfe }, new DockPanel { Children = { w.Also(x => { DockPanel.SetDock(x, Avalonia.Controls.Dock.Right); x.Margin = new Thickness(6, 0, 0, 0); }), t } } } };
        }
        var art = new ComboBox { Name = "fs-art", ItemsSource = Abgleich.Arten.Select(a => a.Name).ToList(), SelectedIndex = Array.FindIndex(Abgleich.Arten, a => a.Art == p.Art), MinWidth = 150, VerticalAlignment = VerticalAlignment.Bottom };
        AutomationProperties.SetName(art, "Art des Abgleichs"); ToolTip.SetTip(art, Abgleich.Arten.First(a => a.Art == p.Art).Satz);
        art.SelectionChanged += (_, _) => { if (art.SelectedIndex >= 0 && Abgleich.Arten[art.SelectedIndex].Art != p.Art) ProgramRun(AbgleichKey, () => FsFeld(d, "art", Abgleich.Arten[art.SelectedIndex].Art.ToString())); };
        var l = Seite(true); var r = Seite(false); Grid.SetColumn(art, 2); Grid.SetColumn(r, 4);
        kopf.Children.Add(l); kopf.Children.Add(art); kopf.Children.Add(r);
        var paarKarte = new StackPanel { Spacing = 6, Children = { kopf, P(Abgleich.Arten.First(a => a.Art == p.Art).Satz, Muted) } };
        // Das letzte Ergebnis steht sichtbar auf der Seite (die Kopfzeile ist für kurze Hinweise oft zu schmal)
        if (FsBuch(d).Protokoll.FirstOrDefault(x => x.Paar == p.Name) is { } letzt)
            paarKarte.Children.Add(new TextBlock { Name = "fs-letztes", Text = $"Zuletzt ({(Zeit.Lesen(letzt.Zeit) is { } lt ? Zeit.Text(lt) : letzt.Zeit)}): {letzt.Kopiert} kopiert, " + (letzt.Verschoben > 0 ? $"{letzt.Verschoben} verschoben, " : "") + $"{letzt.Geloescht} entfernt" + (letzt.Uebersprungen > 0 ? $", {letzt.Uebersprungen} übersprungen" : "") + (letzt.Fehler > 0 ? $", {letzt.Fehler} mit Fehler (siehe Protokoll)" : "") + ".", Foreground = letzt.Fehler > 0 ? K4Warn : Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        var um = _fsLaeuft.Length == 0 ? Abgleich.UmzuegeLaden(FsUmzugDatei(p), p) : null; // T-0825d
        if (um is not null && (_fsUmFrage is not { } uf || uf.Paar != p.Id))
            paarKarte.Children.Add(GeldKnopf("fs-um-zurueck", "Verschieben zurücknehmen …", () => ProgramRun(AbgleichKey, () => FsUmzugFragen(d)), $"{um.Liste.Count} beim letzten Abgleich verschobene Datei(en) an den alten Ort bringen – erst nach deinem Ja"));
        root.Children.Add(GeldKarte(paarKarte, "fs-paar-karte"));
        if (um is not null && _fsUmFrage is { } frage && frage.Paar == p.Id) root.Children.Add(FsUmzugKarte(d, p, frage.Liste));

        var fehler = Abgleich.Pruefen(p);
        if (fehler.Count > 0 && (p.Links.Length > 0 || p.Rechts.Length > 0))
            root.Children.Add(new TextBlock { Name = "fs-fehler", Text = string.Join(" ", fehler), Foreground = K4Warn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });

        if (_fsLaeuft.Length > 0)
        {
            var ab = GeldKnopf("fs-cancel", "Abbrechen", () => { FsAbbrechen(); Show(AbgleichKey); }, "Bricht nach der aktuellen Datei ab – Erledigtes bleibt");
            root.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { new ProgressBar { IsIndeterminate = true, Width = 160, VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Name = "fs-fortschritt", Text = _fsLaeuft, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 700 }, ab } });
        }

        if (_fsPlan.TryGetValue(d.Id, out var plan))
        {
            if (_fsFrage.Contains(d.Id)) root.Children.Add(FsFrageKarte(d, plan));
            root.Children.Add(FsListe(d, plan));
        }
        else if (fehler.Count == 0)
            root.Children.Add(P("Bereit. „Vergleichen“ liest beide Seiten ein und zeigt jede Abweichung – geändert wird dabei nichts.", Muted, Schrift.Text));
        return root;
    }

    Control FsUmzugKarte(ProgramDocument d, AbgleichPaar p, AbgleichUmzuege u)
    {
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Verschieben zurücknehmen", Schrift.Zwischentitel));
        sp.Children.Add(new TextBlock { Name = "fs-um-liste", Text = string.Join("\n", u.Liste.Take(12).Select(x => $"• {(x.Rechts ? "rechts" : "links")}: von „{x.Nach}“ zurück nach „{x.Von}“")) + (u.Liste.Count > 12 ? $"\n• … und {u.Liste.Count - 12} weitere" : ""), Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(P("Überschrieben wird nichts: Eine Datei, die seitdem geändert wurde oder deren alter Ort belegt ist, bleibt, wo sie ist.", Muted));
        var ja = PlatteZiel(GeldKnopf("fs-um-yes", "Ja, zurücknehmen", () => ProgramRun(AbgleichKey, () => FsUmzugJa(d)), "Bringt genau diese Dateien an ihren alten Ort"), () => $"„{p.Name}“: {u.Liste.Count} Datei(en)");
        if (!CanManageSoftware) { ja.IsEnabled = false; ToolTip.SetTip(ja, Abgleich.NurErwachsene); sp.Children.Add(P(Abgleich.NurErwachsene, K4Warn)); }
        sp.Children.Add(new WrapPanel { Children = { ja, GeldKnopf("fs-um-no", "Abbrechen", () => { _fsUmFrage = null; _progMsg[AbgleichKey] = "Nichts zurückgenommen."; Show(AbgleichKey); }) } });
        return new Border { Name = "fs-um-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Child = sp };
    }

    static string FsPfeil(AbgleichAktion a) => a switch
    {
        AbgleichAktion.VerschiebenRechts => "umziehen →",
        AbgleichAktion.VerschiebenLinks => "← umziehen",
        AbgleichAktion.NachRechts or AbgleichAktion.OrdnerRechts => "→",
        AbgleichAktion.NachLinks or AbgleichAktion.OrdnerLinks => "←",
        AbgleichAktion.LoeschenRechts or AbgleichAktion.OrdnerWegRechts => "– rechts",
        AbgleichAktion.LoeschenLinks or AbgleichAktion.OrdnerWegLinks => "links –",
        _ => "=",
    };

    IBrush FsFarbe(AbgleichZeile z) => z.Kategorie switch
    {
        AbgleichKategorie.Konflikt => K4Warn,
        AbgleichKategorie.Gleich => Muted,
        _ => z.Aktion is AbgleichAktion.LoeschenLinks or AbgleichAktion.LoeschenRechts ? K4Bad : Text,
    };

    Control FsListe(ProgramDocument d, AbgleichPlan plan)
    {
        var sp = new StackPanel { Name = "fs-liste", Spacing = 6 };
        // Kategorien als Schalter mit Anzahl (wie die Ansichtsfilter im Vorbild)
        var filter = new WrapPanel { Name = "fs-kategorien" };
        foreach (var k in Enum.GetValues<AbgleichKategorie>())
        {
            var n = plan.Zeilen.Count(z => z.Kategorie == k); if (n == 0) continue;
            var kk = k;
            var t = new CheckBox { Name = "fs-zeige-" + k.ToString().ToLowerInvariant(), Content = $"{Abgleich.KategorieText(k)} ({n})", IsChecked = !_fsAus.Contains(k), Foreground = Text, Margin = new Thickness(0, 0, 14, 6) }; // Schalter als Haken: Gold bleibt der Hauptaktion vorbehalten
            AutomationProperties.SetName(t, $"{Abgleich.KategorieText(k)} anzeigen, {n} Einträge");
            t.IsCheckedChanged += (_, _) => { if (t.IsChecked == true) _fsAus.Remove(kk); else _fsAus.Add(kk); Show(AbgleichKey); };
            filter.Children.Add(t);
        }
        sp.Children.Add(filter);
        if (plan.Hinweise.Count > 0) sp.Children.Add(new TextBlock { Name = "fs-hinweise", Text = string.Join(" · ", plan.Hinweise.Take(6)) + (plan.Hinweise.Count > 6 ? $" · … {plan.Hinweise.Count - 6} weitere" : ""), Foreground = K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });

        var zeigen = plan.Zeilen.Where(z => !_fsAus.Contains(z.Kategorie)).ToList();
        var tab = new Grid { Name = "fs-tabelle", ColumnDefinitions = new ColumnDefinitions("3*,90,130,170,90,130,2*") };
        var row = 0;
        void Zelle(Control c, int col) { Grid.SetRow(c, row); Grid.SetColumn(c, col); tab.Children.Add(c); }
        TextBlock T(string s, IBrush f, HorizontalAlignment h = HorizontalAlignment.Left, bool kopfzeile = false) => new() { Text = s, Foreground = f, FontSize = kopfzeile ? Schrift.Hilfe : Schrift.Text, HorizontalAlignment = h, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 8, 2) };
        tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        foreach (var (s, c, h) in new[] { ("Datei", 0, HorizontalAlignment.Left), ("Größe links", 1, HorizontalAlignment.Right), ("Geändert links", 2, HorizontalAlignment.Left), ("Aktion", 3, HorizontalAlignment.Center), ("Größe rechts", 4, HorizontalAlignment.Right), ("Geändert rechts", 5, HorizontalAlignment.Left), ("Warum", 6, HorizontalAlignment.Left) })
            Zelle(T(s, Muted, h, true), c);
        row++;
        for (var i = 0; i < Math.Min(zeigen.Count, FsMaxZeilen); i++)
        {
            var z = zeigen[i]; var pfad = z.Pfad;
            tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Zelle(T((z.Ordner ? "Ordner: " : "") + z.Pfad, FsFarbe(z)).Also(x => ToolTip.SetTip(x, z.Pfad)), 0);
            Zelle(T(z.L is { } a ? Zeit.Groesse(a.Groesse) : "", Muted, HorizontalAlignment.Right), 1);
            Zelle(T(z.L is { } a2 ? Zeit.Kurz(a2.GeaendertUtc) : "", Muted), 2);
            var wahl = Abgleich.Wahl(z);
            var knopf = new Button { Name = "fs-z-" + i, Content = FsPfeil(z.Aktion), HorizontalAlignment = HorizontalAlignment.Center, Padding = new Thickness(10, 1), MinWidth = 70,
                BorderBrush = z.Aktion != z.Vorschlag ? Accent : GeldLinie, BorderThickness = new Thickness(1), Background = Brushes.Transparent, Foreground = FsFarbe(z) };
            AutomationProperties.SetName(knopf, $"{z.Pfad}: {Abgleich.AktionText(z.Aktion)} – klicken zum Ändern");
            ToolTip.SetTip(knopf, $"{Abgleich.AktionText(z.Aktion)} · Klick wechselt: {string.Join(" / ", wahl.Select(Abgleich.AktionText))}");
            knopf.Click += (_, _) => ProgramRun(AbgleichKey, () => FsSetzeAktion(d, pfad, wahl[(Math.Max(0, wahl.ToList().IndexOf(z.Aktion)) + 1) % wahl.Count]));
            knopf.ContextMenu = BueroMenu(AbgleichKey, "fs-z-menu-" + i, null, [.. wahl.Select((a, j) => ("fs-z-" + i + "-w" + j, Abgleich.AktionText(a), (Action)(() => FsSetzeAktion(d, pfad, a)), a != z.Aktion))]);
            Zelle(knopf, 3);
            Zelle(T(z.R is { } b ? Zeit.Groesse(b.Groesse) : "", Muted, HorizontalAlignment.Right), 4);
            Zelle(T(z.R is { } b2 ? Zeit.Kurz(b2.GeaendertUtc) : "", Muted), 5);
            Zelle(T(z.Grund, Muted).Also(x => { ToolTip.SetTip(x, z.Grund); x.TextWrapping = TextWrapping.Wrap; x.TextTrimming = TextTrimming.None; }), 6); // T-0821k2: „Warum“ ganz lesbar (Umbruch statt „…“)
            row++;
        }
        sp.Children.Add(GeldKarte(zeigen.Count == 0 ? P("Nichts in den gewählten Kategorien.", Muted, Schrift.Text) : tab, "fs-tabelle-karte"));
        if (zeigen.Count > FsMaxZeilen) sp.Children.Add(P($"… und {zeigen.Count - FsMaxZeilen} weitere Zeilen. Alle stehen in „Vorschau als Tabelle (CSV)“; ihre Aktion gilt auch ohne Anzeige.", Muted));
        sp.Children.Add(new TextBlock { Name = "fs-summe", Text = Abgleich.Zusammenfassung(plan), Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        return sp;
    }

    Control FsFrageKarte(ProgramDocument d, AbgleichPlan plan)
    {
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Plan prüfen", Schrift.Zwischentitel));
        sp.Children.Add(P($"„{plan.Paar.Name}“ ({Abgleich.ArtName(plan.Paar.Art)}): {Abgleich.Zusammenfassung(plan)}", Text, Schrift.Text));
        sp.Children.Add(P($"Links: {plan.Links} · Rechts: {plan.Rechts}", Muted));
        var liste = plan.Arbeit.Take(12).Select(z => $"• {Abgleich.AktionText(z.Aktion)}: " + (z.Aktion is AbgleichAktion.VerschiebenRechts or AbgleichAktion.VerschiebenLinks ? $"von „{z.Von}“ nach „{z.Pfad}“" : z.Pfad)).ToList();
        if (plan.Arbeit.Count() > 12) liste.Add($"• … und {plan.Arbeit.Count() - 12} weitere (siehe Liste unten)");
        sp.Children.Add(new TextBlock { Name = "fs-plan-liste", Text = string.Join("\n", liste), Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(P(plan.Paar.Ablage == AbgleichAblage.Papierkorb ? "Überschriebenes und Gelöschtes kommt in den Papierkorb (wo es keinen gibt: in den Versionsordner „.trendo-versionen“). Nichts wird endgültig gelöscht."
            : "Überschriebenes und Gelöschtes kommt in den Versionsordner „.trendo-versionen“ der jeweiligen Seite. Nichts wird endgültig gelöscht.", Muted));
        var ja = PlatteZiel(GeldKnopf("fs-run-yes", "Ja, synchronisieren", () => ProgramRun(AbgleichKey, () => FsJa(d)), "Führt genau diesen Plan aus"), () => $"„{plan.Paar.Name}“: {Abgleich.Zusammenfassung(plan)}");
        if (!CanManageSoftware) { ja.IsEnabled = false; ToolTip.SetTip(ja, Abgleich.NurErwachsene); sp.Children.Add(P(Abgleich.NurErwachsene, K4Warn)); }
        var nein = GeldKnopf("fs-run-no", "Abbrechen", () => { FsAbbrechenFrage(d); Show(AbgleichKey); });
        sp.Children.Add(new WrapPanel { Children = { ja, nein } });
        return new Border { Name = "fs-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Child = sp };
    }

    Control FsProperties(ProgramDocument d)
    {
        var p = FsAktiv(d); var sp = new StackPanel { Spacing = 6 };
        if (p is null) { sp.Children.Add(P("Kein Ordnerpaar.", Muted)); return sp; }
        sp.Children.Add(H("Ordnerpaar", Schrift.Zwischentitel));
        sp.Children.Add(GeldBeschriftet("Name", GeldFeld(AbgleichKey, "fs-f-name", p.Name, "Name, z. B. Arbeit → USB-Stick", x => FsFeld(d, "name", x), 240)));
        CheckBox Haken(string name, string text, bool an, string feld, string tip)
        {
            var c = new CheckBox { Name = name, Content = text, IsChecked = an, Foreground = Text };
            AutomationProperties.SetName(c, text); ToolTip.SetTip(c, tip);
            c.IsCheckedChanged += (_, _) => ProgramRun(AbgleichKey, () => FsFeld(d, feld, c.IsChecked == true ? "1" : "0"));
            return c;
        }
        sp.Children.Add(H("Vergleich", Schrift.Text));
        sp.Children.Add(Haken("fs-f-inhalt", "Inhalt vergleichen (langsamer, genauer)", p.NachInhalt, "inhalt", "Gleich ist nur, was denselben Inhalt hat (SHA-256) – sinnvoll, wenn Zeitstempel unzuverlässig sind"));
        sp.Children.Add(Haken("fs-f-stunde", "1 Stunde Unterschied ignorieren (Zeitumstellung, USB-Sticks)", p.StundeIgnorieren, "stunde", "FAT-Laufwerke speichern Ortszeit – nach der Zeitumstellung liegen Zeiten genau 1 Stunde auseinander"));
        sp.Children.Add(Haken("fs-f-verschieben", "Verschobene Dateien erkennen", p.VerschiebenErkennen, "verschieben", "Verschobenes und Umbenanntes (auch nur groß oder klein geschrieben) wird auf der anderen Seite nur verschoben statt entfernt und neu kopiert – bei „Spiegeln“ und „Zweiseitig“, nur bei genau einem Gegenstück mit gleichem Inhalt"));
        sp.Children.Add(H("Gelöschtes und Überschriebenes", Schrift.Text));
        var ablage = new ComboBox { Name = "fs-f-ablage", ItemsSource = new[] { "In den Papierkorb", "In den Versionsordner" }, SelectedIndex = (int)p.Ablage, MinWidth = 200 };
        AutomationProperties.SetName(ablage, "Ablage für Gelöschtes und Überschriebenes");
        ablage.SelectionChanged += (_, _) => { if (ablage.SelectedIndex >= 0 && ablage.SelectedIndex != (int)p.Ablage) ProgramRun(AbgleichKey, () => FsFeld(d, "ablage", ((AbgleichAblage)ablage.SelectedIndex).ToString())); };
        sp.Children.Add(ablage);
        sp.Children.Add(H("Filter", Schrift.Text));
        sp.Children.Add(GeldBeschriftet("Ausschließen (ein Muster je Zeile)", GeldFeld(AbgleichKey, "fs-f-aus", string.Join("\n", p.Ausschliessen), "Ausschlussmuster – Ordner mit \\ am Ende", x => FsFeld(d, "aus", x), 260, multi: true)));
        sp.Children.Add(GeldBeschriftet("Nur diese Dateien (leer = alle)", GeldFeld(AbgleichKey, "fs-f-nur", string.Join("\n", p.NurDiese), "Einschlussmuster", x => FsFeld(d, "nur", x), 260, multi: true)));
        sp.Children.Add(H("Erinnerung", Schrift.Text));
        sp.Children.Add(GeldBeschriftet("Erinnern alle … Tage (0 = aus)", GeldFeld(AbgleichKey, "fs-f-erinnern", p.ErinnernTage.ToString(), "Erinnern alle Tage", x => FsFeld(d, "erinnern", x), 80)));
        sp.Children.Add(P("Trendo erinnert nur, wenn du das Programm öffnest – es legt keine geplante Aufgabe in Windows an.", Muted));
        var prot = FsBuch(d).Protokoll;
        if (prot.Count > 0)
        {
            sp.Children.Add(H("Protokoll", Schrift.Text));
            foreach (var e in prot.Take(5))
                sp.Children.Add(P($"{(Zeit.Lesen(e.Zeit) is { } t ? Zeit.Kurz(t) : e.Zeit)} · {e.Paar}: {e.Kopiert} kopiert, {e.Geloescht} entfernt" + (e.Fehler > 0 ? $", {e.Fehler} Fehler" : ""), e.Fehler > 0 ? K4Warn : Muted));
        }
        return sp;
    }
}
