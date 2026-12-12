using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820a (Etappe 0.9.138 „Business &amp; Geld“): Studio „Mahnungen“ (STUDIO-DUNNING-01) als Programm der Hülle.
/// Mahnbuch je Dokument: Kopf mit Kennzahlen, links die Posten (zuerst „jetzt mahnen“), rechts der gewählte Posten mit Forderung (Zinsen je Basiszins-Halbjahr),
/// Briefvorschau und Verlauf; Einstellungen (Absender, Stufen, Basiszins mit Stand und Quelle) in der Eigenschaften-Spalte.
/// Kern: <see cref="Mahnwesen"/>. Rechnungen kommen aus „Geld“ (überfällig) oder als Offene-Posten-Liste (CSV). Versand nur als Entwurf im Postfach – nach „Ja“ hier
/// und mit eigener Bestätigung beim Senden dort. Vorbilder (nur Arbeitsweise): sevdesk, lexware office, WISO MeinBüro.</summary>
public partial class MainWindow
{
    public const string MahnKey = "mahnungen-programm";
    public const string MahnStudio = "STUDIO-DUNNING-01";
    readonly Dictionary<string, string> _mnSel = [];
    /// <summary>Dokumente, in denen gerade die Frage „E-Mail-Entwurf öffnen?“ offen ist.</summary>
    readonly HashSet<string> _mnMailFrage = [];
    /// <summary>Zuletzt an das Postfach übergebener Entwurf (für die Anzeige und Tests). Gesendet ist damit nichts.</summary>
    public MailDraft? MnEntwurf { get; private set; }

    private void InitMahnungen() => RegisterProgram(FachTabs, MnSpec(), "mahnung", "mahnungen", "mahnen", "zahlungserinnerung", "mahnlauf", "mahnstufe", "verzug", "verzugszinsen", "überfällig", "offene posten", "inkasso", "sevdesk mahnung");

    // ---------------- Zustand ----------------

    public static MahnBuch MnBuch(ProgramDocument d) => Mahnwesen.Lesen(d.Data);
    static void MnSpeichern(ProgramDocument d, MahnBuch b, string label) => GeldSetzen(d, label, Mahnwesen.Json(b));
    public MahnFall? MnAktuell(ProgramDocument d)
    {
        var b = MnBuch(d);
        return _mnSel.TryGetValue(d.Id, out var id) && b.Faelle.FirstOrDefault(f => f.Id == id) is { } f ? f : Mahnwesen.Sortiert(b, GeldTag).FirstOrDefault();
    }
    public void MnWaehle(ProgramDocument d, string id) { _mnSel[d.Id] = id; _mnMailFrage.Remove(d.Id); }

    /// <summary>Änderung am gewählten Fall (im frisch gelesenen Buch) – ein Rückgängig-Schritt.</summary>
    void MnAendern(ProgramDocument d, string label, Action<MahnBuch, MahnFall> change)
    {
        var b = MnBuch(d);
        var id = MnAktuell(d)?.Id ?? throw new InvalidOperationException("Wähle zuerst links einen Posten – oder hol die überfälligen Rechnungen aus „Geld“.");
        var f = b.Faelle.First(x => x.Id == id);
        change(b, f); MnSpeichern(d, b, label);
    }

    // ---------------- Befehle ----------------

    /// <summary>Überfällige, festgeschriebene Rechnungen aus „Geld“ übernehmen und den Stand dort abgleichen (Zahlung → Lauf endet).</summary>
    public (int Neu, int Beendet, int Teil) MnAusGeld(ProgramDocument d)
    {
        var b = MnBuch(d);
        var rb = GeldStore.Laden();
        var r = Mahnwesen.AusGeld(b, rb, GeldKreis.Abgelegt(), GeldTag);
        MnSpeichern(d, b, "Aus „Geld“ übernommen");
        _progMsg[MahnKey] = r == (0, 0, 0)
            ? (rb.Vorgaenge.Count == 0 ? "In „Geld“ gibt es noch keine Rechnungen. Posten lassen sich links auch von Hand anlegen oder als Liste (CSV) hierher ziehen." : "Aus „Geld“ ist nichts Neues dazugekommen – keine weitere Rechnung ist überfällig.")
            : $"Aus „Geld“: {r.Neu} überfällige Rechnung(en) übernommen" + (r.Beendet > 0 ? $", {r.Beendet} inzwischen bezahlt – Lauf beendet" : "") + (r.Teil > 0 ? $", {r.Teil} Teilzahlung(en)" : "") + ".";
        _core.Audit.Append(Principal.LocalOwner.Name, "mahnungen.ausgeld", $"{r.Neu}/{r.Beendet}/{r.Teil}");
        return r;
    }

    /// <summary>Mahnlauf: für jeden fälligen Posten das nächste Schreiben (gesperrte, wartende und bezahlte bleiben außen vor).</summary>
    public int MnLauf(ProgramDocument d)
    {
        var b = MnBuch(d);
        var lauf = Mahnwesen.Mahnlauf(b, GeldTag);
        if (lauf.Count == 0) { _progMsg[MahnKey] = "Mahnlauf: Heute ist kein Posten dran – Fristen laufen noch oder alles ist bezahlt."; return 0; }
        MnSpeichern(d, b, $"Mahnlauf ({lauf.Count})");
        _mnSel[d.Id] = lauf[0].Fall.Id;
        _progMsg[MahnKey] = $"Mahnlauf: {lauf.Count} Schreiben angelegt (" + string.Join(", ", lauf.GroupBy(x => b.Einstellungen.Stufen[x.Eintrag.Stufe].Name).Select(g => $"{g.Count()}× {g.Key}")) + "). Als PDF oder E-Mail-Entwurf ausgeben – Strg+Z nimmt den Lauf zurück.";
        return lauf.Count;
    }

    public MahnEintrag MnMahnen(ProgramDocument d)
    {
        MahnEintrag? e = null; string stufe = "";
        MnAendern(d, "Nächste Stufe", (b, f) => { e = Mahnwesen.Mahnen(b, f, GeldTag); stufe = b.Einstellungen.Stufen[e.Stufe].Name; });
        _progMsg[MahnKey] = $"{stufe} angelegt, neue Frist bis {BizJson.TextOf(e!.FristBis)}" + (e.Hinweis.Length > 0 ? " – " + e.Hinweis : "") + ".";
        return e;
    }

    public void MnZahlung(ProgramDocument d, string betrag)
    {
        var v = GeldBetrag(betrag, "Zahlung");
        MnAendern(d, "Zahlung", (_, f) => Mahnwesen.Zahlung(f, v, GeldTag));
        var f = MnAktuell(d)!;
        _progMsg[MahnKey] = f.Erledigt ? $"Zahlung gebucht – {f.Rechnung} ist bezahlt, der Mahnlauf für diesen Posten ist beendet." : $"Teilzahlung über {BizJson.Euro(v)} gebucht – offen bleiben {BizJson.Euro(f.Offen)}.";
    }

    public void MnBezahlt(ProgramDocument d)
    {
        var f = MnAktuell(d) ?? throw new InvalidOperationException("Wähle zuerst links einen Posten.");
        if (f.Erledigt) { _progMsg[MahnKey] = "Dieser Posten ist schon bezahlt."; return; }
        MnZahlung(d, f.Offen.ToString("0.00", GeldDe));
    }

    public void MnSperre(ProgramDocument d)
    {
        var an = false;
        MnAendern(d, "Mahnsperre", (_, f) => { f.Gesperrt = !f.Gesperrt; an = f.Gesperrt; });
        _progMsg[MahnKey] = an ? "Mahnsperre an – der Mahnlauf überspringt diesen Posten (z. B. bei Ratenzahlung oder Rückfrage)." : "Mahnsperre aus – der Posten ist wieder im Mahnlauf.";
    }

    public MahnFall MnNeu(ProgramDocument d, string rechnung, string kunde, string betrag, string faellig, bool unternehmer, string email = "")
    {
        var b = MnBuch(d);
        var f = Mahnwesen.Anlegen(b, rechnung, kunde, GeldBetrag(betrag, "Offener Betrag"), GeldDatum(faellig, "Fällig am"), unternehmer, "", email);
        MnSpeichern(d, b, "Posten angelegt"); MnWaehle(d, f.Id);
        _progMsg[MahnKey] = $"Posten {f.Rechnung} angelegt – Anschrift und E-Mail rechts ergänzen.";
        return f;
    }

    public void MnLoeschen(ProgramDocument d, string id)
    {
        var b = MnBuch(d); var f = b.Faelle.FirstOrDefault(x => x.Id == id); if (f is null) return;
        b.Faelle.Remove(f); MnSpeichern(d, b, "Posten gelöscht"); _mnSel.Remove(d.Id);
        _progMsg[MahnKey] = $"Posten {f.Rechnung} gelöscht – Strg+Z holt ihn zurück.";
    }

    /// <summary>Feld des gewählten Postens ändern.</summary>
    public void MnFeld(ProgramDocument d, string feld, string wert)
    {
        var v = (wert ?? "").Trim();
        MnAendern(d, "Angabe geändert", (b, f) =>
        {
            switch (feld)
            {
                case "rechnung": if (v.Length == 0) throw new ArgumentException("Die Rechnungsnummer darf nicht leer sein."); f.Rechnung = v; break;
                case "kunde": if (v.Length == 0) throw new ArgumentException("Der Kunde darf nicht leer sein."); f.Kunde = v; break;
                case "anschrift": f.Anschrift = v; break;
                case "email": if (v.Length > 0 && !v.Contains('@')) throw new ArgumentException("Das ist keine E-Mail-Adresse."); f.Email = v; break;
                case "betrag": var n = GeldBetrag(v, "Betrag"); if (n <= 0) throw new ArgumentException("Der Betrag muss größer als 0 sein."); f.Betrag = n; break;
                case "faellig": f.Faellig = BizJson.Iso(GeldDatum(v, "Fällig am")); break;
                case "rechnungdatum": f.RechnungDatum = v.Length == 0 ? "" : BizJson.Iso(GeldDatum(v, "Rechnungsdatum")); break;
                case "notiz": f.Notiz = v.Length > 1000 ? v[..1000] : v; break;
                case "unternehmer": f.Unternehmer = v == "1"; break;
                case "hinweis": f.HinweisVerzug = v == "1"; break;
                case "eigenertext": f.EigenerText = v; break;
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
        });
    }

    /// <summary>Einstellungen des Mahnbuchs (Absender, Basiszins, Schalter).</summary>
    public void MnEinstellung(ProgramDocument d, string feld, string wert)
    {
        var b = MnBuch(d); var v = (wert ?? "").Trim(); var e = b.Einstellungen; var a = b.Absender;
        switch (feld)
        {
            case "name": a.Name = v; break;
            case "strasse": a.Strasse = v; break;
            case "plzort": a.PlzOrt = v; break;
            case "email": a.Email = v; break;
            case "iban": a.Iban = v.Replace(" ", "").ToUpperInvariant(); break;
            case "bank": a.Bank = v; break;
            case "basiszins": e.Basiszins = Mahnwesen.BasiszinsLesen(v); break;
            case "stand": e.BasiszinsStand = v.Length > 0 ? v : Mahnwesen.BasiszinsStandVorgabe; break;
            case "zinsen": e.ZinsenBerechnen = v == "1"; break;
            case "pauschale": e.Pauschale40 = v == "1"; break;
            default: throw new ArgumentException("Unbekannte Einstellung.");
        }
        MnSpeichern(d, b, "Einstellung geändert");
    }

    public void MnStufe(ProgramDocument d, int index, string feld, string wert)
    {
        var b = MnBuch(d); var st = b.Einstellungen.Stufen;
        if (index < 0 || index >= st.Count) throw new InvalidOperationException("Diese Stufe gibt es nicht.");
        var v = (wert ?? "").Trim(); var s = st[index];
        switch (feld)
        {
            case "name": if (v.Length == 0) throw new ArgumentException("Die Stufe braucht einen Namen."); s.Name = v; break;
            case "tage": s.Tage = int.TryParse(v, out var t) && t is >= 1 and <= 90 ? t : throw new ArgumentException("Frist: 1 bis 90 Tage."); break;
            case "gebuehr": var g = GeldBetrag(v, "Gebühr"); if (g is < 0 or > 100) throw new ArgumentException("Gebühr: 0 bis 100 €."); s.Gebuehr = g; break;
            case "text": if (v.Length < 20) throw new ArgumentException("Der Text ist zu kurz."); s.Text = v; break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
        MnSpeichern(d, b, "Mahnstufe geändert");
    }

    /// <summary>Offene-Posten-Liste (CSV) einlesen – Dialog oder Ablegen.</summary>
    public int MnCsv(ProgramDocument d, string file)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Die Datei gibt es nicht (mehr).", file);
        if (new FileInfo(file).Length > 20_000_000) throw new InvalidOperationException("Die Liste ist größer als 20 MB.");
        var b = MnBuch(d);
        var (neu, fehler) = Mahnwesen.OpCsv(b, File.ReadAllText(file));
        if (neu > 0) MnSpeichern(d, b, $"{neu} Posten aus „{Path.GetFileName(file)}“");
        if (neu == 0 && fehler.Count > 0) throw new InvalidDataException(fehler[0] + (fehler.Count > 1 ? $" (+{fehler.Count - 1} weitere)" : ""));
        _progMsg[MahnKey] = $"{neu} Posten aus „{Path.GetFileName(file)}“ übernommen" + (fehler.Count > 0 ? $" – {fehler.Count} Zeile(n) nicht: " + string.Join(" · ", fehler.Take(3)) : ".");
        return neu;
    }

    async Task MnCsvWaehlen(ProgramDocument d)
    {
        if (await PickMediaFile("mn-csv", "Offene-Posten-Liste (CSV aus Calc, Excel oder Buchhaltung)", ["*.csv", "*.txt"]) is not { } f) return;
        ProgramRun(MahnKey, () => MnCsv(d, f)); Show(MahnKey);
    }

    // ---------------- Ausgabe ----------------

    (MahnBuch B, MahnFall F, MahnEintrag E) MnLetztes(ProgramDocument d)
    {
        var b = MnBuch(d);
        var id = MnAktuell(d)?.Id ?? throw new InvalidOperationException("Wähle zuerst links einen Posten.");
        var f = b.Faelle.First(x => x.Id == id);
        var e = f.Verlauf.LastOrDefault() ?? throw new InvalidOperationException($"Zu {f.Rechnung} gibt es noch kein Schreiben – erst „Nächste Stufe schreiben“ oder den Mahnlauf starten.");
        return (b, f, e);
    }

    public string MnPdf(ProgramDocument d, string file)
    {
        var (b, f, e) = MnLetztes(d);
        return RzAtomic(file, t => Mahnwesen.Pdf(b, f, e, t, f.EigenerText));
    }

    /// <summary>„Als E-Mail-Entwurf“: erst fragen (Ja/Abbrechen) – nichts geht ohne Ja ins Postfach.</summary>
    public void MnMailFragen(ProgramDocument d)
    {
        var (_, f, _) = MnLetztes(d);
        if (f.Email.Trim().Length == 0) throw new InvalidOperationException($"Für {f.Kunde} fehlt die E-Mail-Adresse – rechts eintragen.");
        _mnMailFrage.Add(d.Id);
        _progMsg[MahnKey] = "Bitte bestätigen: Entwurf mit dem Mahnschreiben als PDF im Postfach öffnen?";
    }

    /// <summary>Nach „Ja“: PDF im Ordner „Mahnungen“ ablegen und den Entwurf im Postfach öffnen. Gesendet wird nichts – Senden fragt dort noch einmal.</summary>
    public string MnMailJa(ProgramDocument d)
    {
        if (!_mnMailFrage.Remove(d.Id)) throw new InvalidOperationException("Bitte zuerst „Als E-Mail-Entwurf“ wählen und dann bestätigen.");
        var (b, f, e) = MnLetztes(d);
        var stufe = b.Einstellungen.Stufen[Math.Clamp(e.Stufe, 0, b.Einstellungen.Stufen.Count - 1)].Name;
        var pdf = Path.Combine(WorkFolder(Path.Combine("Mahnungen", "Entwürfe")), DevStudio.SafeName($"{stufe} {f.Rechnung}") + ".pdf");
        RzAtomic(pdf, t => Mahnwesen.Pdf(b, f, e, t, f.EigenerText));
        var text = "Sehr geehrte Damen und Herren,\n\n" + Mahnwesen.Brieftext(b, f, e, f.EigenerText) + "\n\nDas Schreiben liegt als PDF bei.\n\nMit freundlichen Grüßen\n" + b.Absender.Name;
        MnEntwurf = new MailDraft(f.Email.Trim(), $"{stufe} zur Rechnung {f.Rechnung}", text, "", [pdf]);
        _core.Audit.Append(Principal.LocalOwner.Name, "mahnungen.entwurf", f.Rechnung);
        _progMsg[MahnKey] = $"Entwurf an {f.Email} liegt im Postfach – gesendet wird erst, wenn du dort auf „Senden“ drückst und bestätigst.";
        MailCompose(MnEntwurf);
        return pdf;
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Mahntext formulieren“: Die KI schreibt den Text des aktuellen Schreibens neu (Ton wählbar) – mit Platzhaltern statt Beträgen, ohne Drohungen.
    /// Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt. Beträge, Fristen und Zinsen rechnet weiter Trendo.</summary>
    ProgramKiAction MnKiText => new(new AssistAction("mahntext.formulieren", "Text des aktuellen Mahnschreibens neu formulieren (text = Brieftext ohne Anrede und Gruß, mit Platzhaltern {nummer} {datum} {betrag} {frist} {summe})",
        ["mahnung", "mahntext", "mahnschreiben", "erinnerung", "text", "formulier", "schreib", "freundlich", "höflich", "bestimmt", "ton"],
        [new AssistParam("text", "Brieftext mit Platzhaltern", Max: 2500, Multiline: true), new AssistParam("ton", "Ton (freundlich, sachlich, bestimmt)", Required: false, Default: "sachlich")]),
        (d, a) =>
        {
            var t = (a.GetValueOrDefault("text") ?? "").Replace("\\n", "\n").Replace("\r", "").Trim();
            var b = MnBuch(d);
            var id = MnAktuell(d)?.Id ?? throw new InvalidOperationException("Wähle zuerst einen Posten, für den die KI den Text schreiben soll.");
            var f = b.Faelle.First(x => x.Id == id);
            if (f.Verlauf.Count == 0) throw new InvalidOperationException($"Zu {f.Rechnung} gibt es noch kein Schreiben – erst den Mahnlauf starten, dann formuliert die KI den Text.");
            if (Mahnwesen.KiTextProblem(t, f) is { } p) throw new InvalidOperationException(p);
            f.EigenerText = t; MnSpeichern(d, b, "Mahntext von der KI");
            _mnSel[d.Id] = f.Id;
            _progMsg[MahnKey] = $"KI: neuer Text für das Schreiben zu {f.Rechnung} – Beträge, Frist und Zinsen setzt Trendo selbst ein. Prüfe den Text in der Vorschau.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ ersetzt der Text den Stufentext dieses einen Schreibens – ein Rückgängig-Schritt nimmt ihn wieder heraus." };

    /// <summary>Nach jeder KI-Änderung: Die KI darf nur den eigenen Text eines Schreibens ändern – nichts an Beträgen, Fristen, Zahlungen, Stufen oder Einstellungen.</summary>
    public static string? MnKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Mahnwesen.Lesen(vorher); var b = Mahnwesen.Lesen(nachher);
        var texte = b.Faelle.ToDictionary(f => f.Id, f => f.EigenerText);
        foreach (var f in a.Faelle) f.EigenerText = "";
        var ohne = BizJson.Clone(b); foreach (var f in ohne.Faelle) f.EigenerText = "";
        if (Mahnwesen.Json(a).ToJsonString() != Mahnwesen.Json(ohne).ToJsonString()) return "Die KI darf in „Mahnungen“ nur den Text eines Schreibens ändern – Beträge, Fristen, Zahlungen und Einstellungen bleiben bei dir.";
        foreach (var f in b.Faelle) if (texte[f.Id] is { Length: > 0 } t && Mahnwesen.KiTextProblem(t, f) is { } p) return p;
        return null;
    }

    ProgramSpec MnSpec() => new(MahnKey, MahnStudio, "Mahnungen")
    {
        Sentence = "Überfällige Rechnungen aus „Geld“ übernehmen, Zahlungserinnerung und Mahnungen mit Fristen, Gebühren und Verzugszinsen nach § 288 BGB schreiben – als PDF oder E-Mail-Entwurf, Zahlung beendet den Lauf.",
        Folder = "Mahnungen",
        FillHeight = true,
        GroupLevels = new() { ["Mahnen"] = 0, ["Posten"] = 0, ["Liste"] = 1 },
        Templates =
        [
            new("leer", "Neues Mahnbuch", "Rechnungen aus „Geld“ holen oder Posten anlegen", Mahnwesen.Neu),
            new("beispiel", "Beispiel: drei offene Posten", "Unternehmen, Verbraucher, Posten mit Mahnsperre", () => Mahnwesen.Beispiel(GeldTag)),
        ],
        Ribbon =
        [
            ("Mahnen", [
                new ProgramCmd("mn-lauf", "Mahnlauf starten", d => MnLauf(d), Primary: true, Tip: "Für jeden fälligen Posten das nächste Schreiben anlegen (Strg+Umschalt+L)") { NoKi = true },
                new ProgramCmd("mn-geld", "Aus „Geld“ holen", d => MnAusGeld(d), Tip: "Überfällige Rechnungen übernehmen und Zahlungen abgleichen") { NoKi = true },
                new ProgramCmd("mn-csv", "Liste einlesen …", d => _ = MnCsvWaehlen(d), Tip: "Offene Posten als CSV (Rechnung;Kunde;Betrag;Fällig) – auch per Ziehen", Level: 1) { NoKi = true },
            ]),
            ("Posten", [
                new ProgramCmd("mn-stufe", "Nächste Stufe schreiben", d => MnMahnen(d), Tip: "Nur für den gewählten Posten (Strg+Umschalt+M)") { NoKi = true },
                new ProgramCmd("mn-bezahlt", "Als bezahlt markieren", d => MnBezahlt(d), Tip: "Ganzer offener Betrag ist eingegangen (Strg+Umschalt+B)") { NoKi = true },
                new ProgramCmd("mn-sperre", "Mahnsperre an/aus", d => MnSperre(d), Level: 1) { NoKi = true },
                new ProgramCmd("mn-mail", "Als E-Mail-Entwurf …", d => MnMailFragen(d), Tip: "Erst nach deinem Ja – gesendet wird im Postfach erst nach einer eigenen Bestätigung") { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("pdf", "Mahnschreiben (PDF)", ".pdf", (d, f) => MnPdf(d, f)),
            new("liste", "Mahnliste (CSV für Calc/Excel)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Mahnwesen.ListeCsv(MnBuch(d), GeldTag), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2,
        SimplePrefer = ["mn-lauf", "mn-geld", "mn-bezahlt", "mn-mail"],
        KiActions = [MnKiText],
        KiCheck = MnKiCheck,
        KiHint = "In „Mahnungen“ formulierst du mit „mahntext.formulieren“ nur den Text des aktuellen Schreibens: text (ohne Anrede und Gruß, 2–5 Sätze, sachlich und höflich) und ton. "
               + "Setz Beträge, Daten und Fristen NIE selbst ein, sondern nur die Platzhalter {nummer}, {datum}, {betrag}, {frist}, {summe}. Keine Drohungen (Schufa, Anzeige, Pfändung). "
               + "Beträge, Zinsen, Stufen und Zahlungen ändert nur die Person.",
        Menus = d =>
        [
            new("Mahnen",
            [
                new("mn-key-lauf", "Mahnlauf starten", () => ProgramRun(MahnKey, () => MnLauf(d)), "Strg+Umschalt+L"),
                new("mn-key-stufe", "Nächste Stufe schreiben", () => ProgramRun(MahnKey, () => MnMahnen(d)), "Strg+Umschalt+M"),
                new("mn-key-bezahlt", "Als bezahlt markieren", () => ProgramRun(MahnKey, () => MnBezahlt(d)), "Strg+Umschalt+B"),
                new("mn-key-mail", "Als E-Mail-Entwurf …", () => ProgramRun(MahnKey, () => MnMailFragen(d)), "Strg+Umschalt+E"),
            ]),
        ],
        FirstStep = new("Überfällige Rechnungen aus „Geld“ holen", "Trendo übernimmt die überfälligen Rechnungen aus dem Programm „Geld“. Posten lassen sich auch von Hand anlegen oder als Liste (CSV) hierher ziehen.",
            d => MnAusGeld(d), d => MnBuch(d).Faelle.Count == 0),
        Workspace = MnWorkspace, DataCheck = d => MnBuch(d), // T-0820k (K5)
        Properties = MnProperties,
        Status = d =>
        {
            var b = MnBuch(d); var k = Mahnwesen.Kennzahlen(b, GeldTag);
            return $"{b.Faelle.Count} Posten · offen {BizJson.Euro(k.Offen)} · {k.Faellig} jetzt mahnen · {k.InMahnung} in Mahnung · Basiszins Stand {b.Einstellungen.BasiszinsStand}";
        },
        Help = "Links stehen die Posten, oben die, die heute dran sind. „Mahnlauf starten“ legt für jeden fälligen Posten das nächste Schreiben an: Zahlungserinnerung, 1. Mahnung, 2. Mahnung (Namen, Fristen, Gebühren und Texte unter „Eigenschaften“). "
             + "Verzug beginnt mit dem ersten Mahnschreiben oder 30 Tage nach Fälligkeit (§ 286 Abs. 3 BGB; bei Verbrauchern nur, wenn die Rechnung darauf hinweist). Erst ab Verzug kosten Schreiben Gebühr. "
             + "Verzugszinsen: Basiszins plus 9 Prozentpunkte gegenüber Unternehmen, plus 5 gegenüber Verbrauchern (§ 288 BGB), je Halbjahr mit dem gültigen Basiszins – die Tabelle mit Stand steht unter „Eigenschaften“ und ist von Hand zu pflegen. "
             + "Gegenüber Unternehmen kommt die Pauschale von 40 € dazu, Mahngebühren werden darauf angerechnet. Eine Zahlung (rechts oder in „Geld“) beendet den Lauf. "
             + "Versand: „Als E-Mail-Entwurf“ fragt erst nach deinem Ja und öffnet dann einen Entwurf im Postfach; gesendet wird nur dort und nach einer eigenen Bestätigung. Keine Rechtsberatung.",
    };

    // ---------------- Arbeitsfläche ----------------

    static IBrush MnFarbe(string art) => art switch { "mahnen" => K4Warn, "ausgeschoepft" => K4Bad, "bezahlt" => K4Good, _ => Muted };

    Control MnWorkspace(ProgramDocument d)
    {
        var b = MnBuch(d); var heute = GeldTag; var k = Mahnwesen.Kennzahlen(b, heute);
        var kopf = new WrapPanel { Name = "mn-kopf" };
        kopf.Children.Add(GeldKennzahl("mn-k-offen", "Offen gesamt", BizJson.Euro(k.Offen)));
        kopf.Children.Add(GeldKennzahl("mn-k-faellig", "Jetzt mahnen", k.Faellig.ToString(), k.Faellig > 0 ? K4Warn : null));
        kopf.Children.Add(GeldKennzahl("mn-k-mahnung", "In Mahnung", k.InMahnung.ToString()));
        kopf.Children.Add(GeldKennzahl("mn-k-sperre", "Gesperrt", k.Gesperrt.ToString()));
        kopf.Children.Add(GeldKennzahl("mn-k-bezahlt", "Bezahlt", k.Bezahlt.ToString(), k.Bezahlt > 0 ? K4Good : null));

        // links: Posten
        var left = new StackPanel { Name = "mn-liste", Spacing = 2 };
        left.Children.Add(H("Posten", Schrift.Zwischentitel));
        var sel = MnAktuell(d);
        var i = 0;
        foreach (var f in Mahnwesen.Sortiert(b, heute))
        {
            var n = Mahnwesen.Naechster(b, f, heute); var fid = f.Id; var idx = i++;
            var row = new Button
            {
                Name = "mn-item-" + idx, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(Raster.A8, 5),
                Background = f.Id == sel?.Id ? GeldWahl : Brushes.Transparent, BorderBrush = f.Id == sel?.Id ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein),
                Content = new StackPanel { Spacing = 1, Children = {
                    new DockPanel { Children = {
                        new TextBlock { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Right, Text = BizJson.Euro(f.Offen), Foreground = Text, FontSize = Schrift.Text, Margin = new Thickness(Raster.A12, 0, 0, 0) },
                        new TextBlock { Text = $"{f.Rechnung} · {f.Kunde}", Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis } } },
                    new TextBlock { Text = n.Art switch { "mahnen" => "Jetzt: " + b.Einstellungen.Stufen[n.Stufe].Name, "warten" => "Frist läuft", "bezahlt" => "Bezahlt", "gesperrt" => "Mahnsperre", "ausgeschoepft" => "Alle Stufen durch", _ => "Noch nicht fällig" },
                        Foreground = MnFarbe(n.Art), FontSize = Schrift.Hilfe } } },
            };
            AutomationProperties.SetName(row, $"{f.Rechnung}, {f.Kunde}, {BizJson.Euro(f.Offen)}, {n.Text}");
            row.Click += (_, _) => { MnWaehle(d, fid); Show(MahnKey); };
            row.ContextMenu = BueroMenu(MahnKey, "mn-item-menu-" + idx, () => MnWaehle(d, fid),
                ("mn-m-stufe", "Nächste Stufe schreiben", () => MnMahnen(d), n.Art == "mahnen"),
                ("mn-m-bezahlt", "Als bezahlt markieren", () => MnBezahlt(d), !f.Erledigt),
                ("mn-m-sperre", f.Gesperrt ? "Mahnsperre aufheben" : "Mahnsperre setzen", () => MnSperre(d), !f.Erledigt),
                ("-", "", () => { }, true),
                ("mn-m-del", "Posten löschen", () => MnLoeschen(d, fid), true));
            left.Children.Add(row);
        }
        if (b.Faelle.Count == 0) left.Children.Add(P("Noch keine Posten. Oben „Aus „Geld“ holen“ – oder unten einen Posten anlegen, oder eine Liste (CSV) hierher ziehen.", Muted));
        left.Children.Add(MnNeuFormular(d));

        var right = sel is null ? (Control)P("Wähle links einen Posten.", Muted) : MnDetail(d, b, sel, heute);
        var grid = new Grid { Name = "mn-work", [WorkSurface.KindProperty] = "Mahnliste mit Mahnstufen und Brief-Vorschau (wie lexoffice)", RowDefinitions = new RowDefinitions("Auto,*"), ColumnDefinitions = new ColumnDefinitions("320,12,*"), Margin = new Thickness(4, 0, 10, 4) };
        Grid.SetColumnSpan(kopf, 3); grid.Children.Add(kopf);
        var lc = GeldKarte(new ScrollViewer { Content = left, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "mn-liste-karte");
        Grid.SetRow(lc, 1); grid.Children.Add(lc);
        var rc = GeldKarte(new ScrollViewer { Content = right, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "mn-detail-karte");
        Grid.SetRow(rc, 1); Grid.SetColumn(rc, 2); grid.Children.Add(rc);
        BueroFileDrop(grid, MahnKey, BueroExt(".csv", ".txt"), "eine Offene-Posten-Liste (CSV: Rechnung;Kunde;Betrag;Fällig)", (doc, files) => { foreach (var f in files) MnCsv(doc, f); });
        return grid;
    }

    Control MnNeuFormular(ProgramDocument d)
    {
        var r = new TextBox { Name = "mn-neu-rechnung", PlaceholderText = "Rechnungsnummer" };
        var k = new TextBox { Name = "mn-neu-kunde", PlaceholderText = "Kunde" };
        var bt = new TextBox { Name = "mn-neu-betrag", PlaceholderText = "Offener Betrag, z. B. 1.250,00" };
        var fa = new TextBox { Name = "mn-neu-faellig", PlaceholderText = "Fällig am (TT.MM.JJJJ)" };
        var u = new CheckBox { Name = "mn-neu-unternehmen", Content = "Kunde ist ein Unternehmen", IsChecked = true };
        foreach (var (t, l) in new[] { (r, "Rechnungsnummer"), (k, "Kunde"), (bt, "Offener Betrag"), (fa, "Fällig am") }) AutomationProperties.SetName(t, l);
        var go = GeldKnopf("mn-neu-anlegen", "Posten anlegen", () => ProgramRun(MahnKey, () => MnNeu(d, r.Text ?? "", k.Text ?? "", bt.Text ?? "", fa.Text ?? "", u.IsChecked == true)));
        var sp = new StackPanel { Spacing = 6, Margin = new Thickness(0, Raster.A8, 0, 0), Children = { r, k, bt, fa, u, go } };
        return new Expander { Name = "mn-neu", Header = "Posten von Hand anlegen", Content = sp, IsExpanded = MnBuch(d).Faelle.Count == 0, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, Raster.A12, 0, 0) };
    }

    Control MnDetail(ProgramDocument d, MahnBuch b, MahnFall f, DateOnly heute)
    {
        var sp = new StackPanel { Name = "mn-detail", Spacing = Raster.A8, MaxWidth = 960, HorizontalAlignment = HorizontalAlignment.Left };
        var n = Mahnwesen.Naechster(b, f, heute);
        sp.Children.Add(H($"{f.Rechnung} · {f.Kunde}", Schrift.Abschnitt));
        sp.Children.Add(new TextBlock { Name = "mn-naechster", Text = n.Text, Foreground = MnFarbe(n.Art), FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });

        // Aktionen des Postens
        var akt = new WrapPanel { Name = "mn-aktionen" };
        var stufe = GeldKnopf("mn-d-stufe", n.Art == "mahnen" ? b.Einstellungen.Stufen[n.Stufe].Name + " schreiben" : "Nächste Stufe schreiben", () => ProgramRun(MahnKey, () => MnMahnen(d)), "Nur dieser Posten");
        stufe.IsEnabled = n.Art == "mahnen"; akt.Children.Add(stufe);
        var mail = GeldKnopf("mn-d-mail", "Als E-Mail-Entwurf …", () => ProgramRun(MahnKey, () => MnMailFragen(d)), "Fragt erst nach deinem Ja");
        mail.IsEnabled = f.Verlauf.Count > 0 && !f.Erledigt; akt.Children.Add(mail);
        var sperre = GeldKnopf("mn-d-sperre", f.Gesperrt ? "Mahnsperre aufheben" : "Mahnsperre", () => ProgramRun(MahnKey, () => MnSperre(d)));
        sperre.IsEnabled = !f.Erledigt; akt.Children.Add(sperre);
        sp.Children.Add(akt);

        if (_mnMailFrage.Contains(d.Id))
        {
            var ja = GeldKnopf("mn-mail-ja", "Ja, Entwurf öffnen", () => { var offen = false; ProgramRun(MahnKey, () => { MnMailJa(d); offen = true; }); if (offen) Show("posteingang"); }); // Schreibfenster sichtbar – gesendet wird erst dort
            var nein = GeldKnopf("mn-mail-nein", "Abbrechen", () => { _mnMailFrage.Remove(d.Id); _progMsg[MahnKey] = "Kein Entwurf – nichts ins Postfach gelegt."; Show(MahnKey); });
            sp.Children.Add(new Border { Name = "mn-mail-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8),
                Child = new StackPanel { Spacing = 6, Children = {
                    P($"Entwurf an {f.Email} mit dem letzten Schreiben als PDF im Postfach öffnen? Gesendet wird erst, wenn du dort auf „Senden“ drückst und bestätigst.", Text, Schrift.Text),
                    new WrapPanel { Children = { ja, nein } } } } });
        }

        // Zahlung
        if (!f.Erledigt)
        {
            var betrag = new TextBox { Name = "mn-zahlung-betrag", PlaceholderText = "Betrag, z. B. " + f.Offen.ToString("N2", GeldDe), Width = 170 };
            AutomationProperties.SetName(betrag, "Eingegangener Betrag");
            var buchen = GeldKnopf("mn-zahlung-buchen", "Zahlung buchen", () => ProgramRun(MahnKey, () => MnZahlung(d, betrag.Text ?? "")));
            OnEnter(betrag, () => ProgramRun(MahnKey, () => MnZahlung(d, betrag.Text ?? "")));
            sp.Children.Add(new WrapPanel { Children = { new TextBlock { Text = "Zahlungseingang", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A8, 0) }, betrag, new Border { Width = 6 }, buchen } });
        }

        // Angaben
        var form = new WrapPanel { Name = "mn-angaben" };
        form.Children.Add(GeldBeschriftet("Rechnung", GeldFeld(MahnKey, "mn-f-rechnung", f.Rechnung, "Rechnungsnummer", v => MnFeld(d, "rechnung", v), 140)));
        form.Children.Add(GeldBeschriftet("Kunde", GeldFeld(MahnKey, "mn-f-kunde", f.Kunde, "Kunde", v => MnFeld(d, "kunde", v), 200)));
        form.Children.Add(GeldBeschriftet("E-Mail", GeldFeld(MahnKey, "mn-f-email", f.Email, "E-Mail des Kunden", v => MnFeld(d, "email", v), 220)));
        form.Children.Add(GeldBeschriftet("Betrag", GeldFeld(MahnKey, "mn-f-betrag", f.Betrag.ToString("N2", GeldDe), "Rechnungsbetrag offen", v => MnFeld(d, "betrag", v), 110)));
        form.Children.Add(GeldBeschriftet("Fällig am", GeldFeld(MahnKey, "mn-f-faellig", BizJson.TextOf(f.Faellig), "Fällig am", v => MnFeld(d, "faellig", v), 110)));
        form.Children.Add(GeldBeschriftet("Rechnungsdatum", GeldFeld(MahnKey, "mn-f-rdatum", BizJson.TextOf(f.RechnungDatum), "Rechnungsdatum", v => MnFeld(d, "rechnungdatum", v), 110)));
        sp.Children.Add(form);
        sp.Children.Add(GeldBeschriftet("Anschrift (eine Zeile je Zeile im Brief)", GeldFeld(MahnKey, "mn-f-anschrift", f.Anschrift, "Anschrift", v => MnFeld(d, "anschrift", v), 360, multi: true)));
        var unt = new CheckBox { Name = "mn-f-unternehmen", Content = "Kunde ist ein Unternehmen (9 Prozentpunkte, 40 € Pauschale)", IsChecked = f.Unternehmer };
        unt.IsCheckedChanged += (_, _) => { if (unt.IsChecked != f.Unternehmer) ProgramRun(MahnKey, () => MnFeld(d, "unternehmer", unt.IsChecked == true ? "1" : "0")); };
        var hin = new CheckBox { Name = "mn-f-hinweis", Content = "Rechnung weist auf den Verzug nach 30 Tagen hin (nötig bei Verbrauchern)", IsChecked = f.HinweisVerzug, IsVisible = !f.Unternehmer };
        hin.IsCheckedChanged += (_, _) => { if (hin.IsChecked != f.HinweisVerzug) ProgramRun(MahnKey, () => MnFeld(d, "hinweis", hin.IsChecked == true ? "1" : "0")); };
        sp.Children.Add(unt); sp.Children.Add(hin);

        // Forderung
        sp.Children.Add(H("Forderung heute", Schrift.Zwischentitel));
        try
        {
            var fo = Mahnwesen.Forderung(f, b.Einstellungen, heute);
            var tab = new Grid { Name = "mn-forderung", ColumnDefinitions = new ColumnDefinitions("*,110,110"), MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left };
            var r = 0;
            void Z(string a, string s, string v, bool fett = false)
            {
                tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var w = fett ? FontWeight.SemiBold : FontWeight.Normal;
                var t1 = new TextBlock { Text = a, Foreground = Text, FontSize = Schrift.Text, FontWeight = w, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2) };
                var t2 = new TextBlock { Text = s, Foreground = Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2) };
                var t3 = new TextBlock { Text = v, Foreground = Text, FontSize = Schrift.Text, FontWeight = w, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2) };
                Grid.SetRow(t1, r); Grid.SetRow(t2, r); Grid.SetColumn(t2, 1); Grid.SetRow(t3, r); Grid.SetColumn(t3, 2);
                tab.Children.Add(t1); tab.Children.Add(t2); tab.Children.Add(t3); r++;
            }
            Z("Offener Rechnungsbetrag", "", BizJson.Euro(fo.Haupt));
            if (fo.Gebuehren > 0) Z("Mahngebühren", "", BizJson.Euro(fo.Gebuehren));
            if (fo.Pauschale > 0) Z("Pauschale § 288 Abs. 5 BGB" + (fo.Gebuehren > 0 ? " (abzüglich Gebühren)" : ""), "", BizJson.Euro(fo.Pauschale));
            foreach (var z in fo.Rechnung.Abschnitte) Z($"Zinsen {BizJson.Text(z.Von)} – {BizJson.Text(z.Bis)} ({z.Tage} Tage)", BizJson.Num(z.Satz, "0.00") + " %", BizJson.Euro(z.Zins));
            Z("Gesamt", "", BizJson.Euro(fo.Gesamt), true);
            sp.Children.Add(tab);
            sp.Children.Add(P(fo.Rechnung.Grund + ".", Muted));
        }
        catch (InvalidOperationException ex) { sp.Children.Add(new TextBlock { Name = "mn-forderung-fehler", Text = ex.Message, Foreground = K4Warn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }); }

        // Brief
        sp.Children.Add(H("Schreiben", Schrift.Zwischentitel));
        if (f.Verlauf.LastOrDefault() is { } e)
        {
            try
            {
                sp.Children.Add(P($"{b.Einstellungen.Stufen[Math.Clamp(e.Stufe, 0, b.Einstellungen.Stufen.Count - 1)].Name} vom {BizJson.TextOf(e.Datum)} · Frist bis {BizJson.TextOf(e.FristBis)}" + (f.EigenerText.Length > 0 ? " · eigener Text" : ""), Muted));
                sp.Children.Add(new SelectableTextBlock { Name = "mn-brief", Text = Mahnwesen.Brieftext(b, f, e, f.EigenerText), Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap, MaxWidth = 720 });
            }
            catch (InvalidOperationException ex) { sp.Children.Add(P(ex.Message, K4Warn)); }
            if (f.EigenerText.Length > 0) sp.Children.Add(GeldKnopf("mn-eigen-weg", "Wieder den Stufentext nehmen", () => ProgramRun(MahnKey, () => MnFeld(d, "eigenertext", ""))));
        }
        else sp.Children.Add(P("Noch kein Schreiben. „Mahnlauf starten“ oder „Nächste Stufe schreiben“ legt es an; danach gibt es das PDF unter „Exportieren“.", Muted));

        // Verlauf
        if (f.Verlauf.Count > 0)
        {
            sp.Children.Add(H("Verlauf", Schrift.Zwischentitel));
            var vi = 0;
            foreach (var v in f.Verlauf)
                sp.Children.Add(new TextBlock { Name = "mn-verlauf-" + vi++, Text = $"{BizJson.TextOf(v.Datum)} · {b.Einstellungen.Stufen[Math.Clamp(v.Stufe, 0, b.Einstellungen.Stufen.Count - 1)].Name} · Frist {BizJson.TextOf(v.FristBis)}" + (v.Gebuehr > 0 ? $" · Gebühr {BizJson.Euro(v.Gebuehr)}" : "") + $" · Forderung {BizJson.Euro(v.Summe)}" + (v.Hinweis.Length > 0 ? " · " + v.Hinweis : ""), Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        }
        if (f.Bezahlt > 0) sp.Children.Add(P($"Eingegangen: {BizJson.Euro(f.Bezahlt)}" + (f.BezahltAm.Length > 0 ? $" (zuletzt {BizJson.TextOf(f.BezahltAm)})" : ""), K4Good));
        sp.Children.Add(GeldBeschriftet("Notiz", GeldFeld(MahnKey, "mn-f-notiz", f.Notiz, "Notiz zum Posten", v => MnFeld(d, "notiz", v), 360, multi: true)));
        return sp;
    }

    Control MnProperties(ProgramDocument d)
    {
        var b = MnBuch(d); var e = b.Einstellungen; var a = b.Absender;
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Absender", Schrift.Zwischentitel));
        sp.Children.Add(GeldFeld(MahnKey, "mn-a-name", a.Name, "Name oder Firma", v => MnEinstellung(d, "name", v)));
        sp.Children.Add(GeldFeld(MahnKey, "mn-a-strasse", a.Strasse, "Straße und Hausnummer", v => MnEinstellung(d, "strasse", v)));
        sp.Children.Add(GeldFeld(MahnKey, "mn-a-plzort", a.PlzOrt, "PLZ und Ort", v => MnEinstellung(d, "plzort", v)));
        sp.Children.Add(GeldFeld(MahnKey, "mn-a-email", a.Email, "E-Mail", v => MnEinstellung(d, "email", v)));
        sp.Children.Add(GeldFeld(MahnKey, "mn-a-iban", a.Iban, "IBAN", v => MnEinstellung(d, "iban", v)));
        sp.Children.Add(GeldFeld(MahnKey, "mn-a-bank", a.Bank, "Bank", v => MnEinstellung(d, "bank", v)));

        sp.Children.Add(H("Basiszins (§ 247 BGB)", Schrift.Zwischentitel));
        sp.Children.Add(P($"Je Zeile: gültig ab und Satz in Prozent. Stand {e.BasiszinsStand}. Quelle: {e.BasiszinsQuelle}. Neue Sätze (1. Januar, 1. Juli) bitte selbst nachtragen.", Muted));
        sp.Children.Add(GeldFeld(MahnKey, "mn-basiszins", string.Join("\n", e.Basiszins.Select(x => $"{BizJson.TextOf(x.Ab)} {x.Satz.ToString("0.00", GeldDe)}")), "Basiszins-Tabelle", v => MnEinstellung(d, "basiszins", v), multi: true));
        sp.Children.Add(GeldBeschriftet("Stand der Tabelle", GeldFeld(MahnKey, "mn-stand", e.BasiszinsStand, "Stand der Basiszins-Tabelle", v => MnEinstellung(d, "stand", v), 140)));
        var zins = new CheckBox { Name = "mn-zinsen", Content = "Verzugszinsen berechnen", IsChecked = e.ZinsenBerechnen };
        zins.IsCheckedChanged += (_, _) => { if (zins.IsChecked != e.ZinsenBerechnen) ProgramRun(MahnKey, () => MnEinstellung(d, "zinsen", zins.IsChecked == true ? "1" : "0")); };
        var pau = new CheckBox { Name = "mn-pauschale", Content = "40-€-Pauschale gegenüber Unternehmen", IsChecked = e.Pauschale40 };
        pau.IsCheckedChanged += (_, _) => { if (pau.IsChecked != e.Pauschale40) ProgramRun(MahnKey, () => MnEinstellung(d, "pauschale", pau.IsChecked == true ? "1" : "0")); };
        sp.Children.Add(zins); sp.Children.Add(pau);

        sp.Children.Add(H("Mahnstufen", Schrift.Zwischentitel));
        sp.Children.Add(P("Platzhalter im Text: {nummer} {datum} {faellig} {betrag} {frist} {summe} {kunde}.", Muted));
        for (var i = 0; i < e.Stufen.Count; i++)
        {
            var ii = i; var s = e.Stufen[i];
            sp.Children.Add(GeldFeld(MahnKey, $"mn-stufe-{i}-name", s.Name, $"Name der Stufe {i + 1}", v => MnStufe(d, ii, "name", v)));
            sp.Children.Add(new WrapPanel { Children = {
                GeldBeschriftet("Frist (Tage)", GeldFeld(MahnKey, $"mn-stufe-{i}-tage", s.Tage.ToString(), $"Frist der Stufe {i + 1} in Tagen", v => MnStufe(d, ii, "tage", v), 70)),
                GeldBeschriftet("Gebühr (€)", GeldFeld(MahnKey, $"mn-stufe-{i}-gebuehr", s.Gebuehr.ToString("0.00", GeldDe), $"Gebühr der Stufe {i + 1}", v => MnStufe(d, ii, "gebuehr", v), 80)) } });
            sp.Children.Add(GeldFeld(MahnKey, $"mn-stufe-{i}-text", s.Text, $"Text der Stufe {i + 1}", v => MnStufe(d, ii, "text", v), multi: true));
        }
        sp.Children.Add(P(Mahnwesen.Rechtsquelle + " Keine Rechtsberatung.", Muted));
        return sp;
    }
}
