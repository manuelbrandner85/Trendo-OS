using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0820a „Geld“: Mahnungen (STUDIO-DUNNING-01), Belege &amp; Spesen (STUDIO-EXPENSE-01), Preise kalkulieren (STUDIO-PRICING-01) als Programme der Hülle –
/// vom Klick bis zur Datei. Mahnungen: überfällige Rechnung aus „Geld“ → Mahnlauf → PDF und Mahnliste → E-Mail-Entwurf nur nach Ja → Zahlung in „Geld“ beendet den Lauf.
/// Spesen: Beleg-PDF und Belegfoto (Tesseract echt, sonst übersprungen) → Reise mit Pauschalen → PDF, CSV, DATEV. Preise: Beispielwerte, Zuschläge, Staffel, Varianten → XLSX mit Formeln, PDF, CSV.
/// KI-Fachaktionen je Studio mit Vorschau, „Ja, behalten“ und einem Rückgängig-Schritt; KiCheck lehnt Fremdänderungen ab. Echtlauf mit Ollama nur mit TRENDO_T0820A_ECHT=&lt;Belegordner&gt;.
[Collection("Claude")]
public class T0820aGeld_Ui
{
    const string MK = MainWindow.MahnKey, SK = MainWindow.SpesenKey, PK = MainWindow.PreisKey;
    static readonly DateOnly Heute = new(2026, 11, 20);

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Systems = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Systems.Add(messages[0].Content); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok()); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static bool BelegBild(MainWindow w) => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w).OfType<Border>().Any(b => b.Name == "sp-bild");
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();

    /// <summary>Tippen wie eine Person: Text setzen, dann verlässt der Fokus das Feld (übernimmt).</summary>
    static void Tippe(MainWindow w, string name, string text)
    {
        var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle();
        t.Text = text; Settle();
        w.Find<TextBox>("auftrag-prompt").Focus(); Settle();
    }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level);
        w.Show(key); Settle(); RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); Settle();
        Assert.True(w.ProgramMessage(key).StartsWith("Exportiert:", StringComparison.Ordinal), w.ProgramMessage(key));
        var file = w.ProgramMessage(key)["Exportiert: ".Length..].Trim();
        Assert.True(File.Exists(file) && new FileInfo(file).Length > 100, name + ": " + file);
        return file;
    }

    static string PdfText(string pdf) => string.Join("\n", Enumerable.Range(0, PdfView.PageCount(pdf)).Select(i => PdfView.Text(pdf, i)));

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen"); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen", $"Phase {w.AssistLast?.Phase} ({w.AssistLastKey}) – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)} | KI: {w.AssistLastKiAnswer} | {string.Join(" / ", w.GetLogicalTexts().Where(x => x.Contains("?")).Take(6))}");
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    /// <summary>Kassenbon als echtes PDF mit Text (wie von einer Tankstelle per E-Mail).</summary>
    static string Kassenbon(string dir)
    {
        var f = Path.Combine(dir, "Tankbeleg Müller-Lüdenscheidt.pdf");
        using var p = new BizPdf("Beleg", "Beispiel");
        var y = 30.0;
        foreach (var (t, pt) in new[] { ("Tankstelle Beispiel", 20.0), ("Musterstr. 3, 12345 Musterstadt", 14.0), ("05.11.2026 14:22", 14.0), ("Super E10 32,15 l x 1,819", 14.0), ("SUMME EUR 58,47", 18.0), ("MwSt 19% 9,34", 14.0), ("Netto 49,13", 14.0) })
        { p.At(t, 25, y, 170, pt, pt > 15); y += 12; }
        p.Save(f); return f;
    }

    static string? Tesseract()
    {
        var t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DataLocation.ToolsFolderName, "tesseract", "tesseract.exe");
        return File.Exists(t) ? t : null;
    }

    // ===================================================================== Mahnungen

    [AvaloniaFact(DisplayName = "T-0820a Mahnungen: überfällige Rechnung aus „Geld“ → Mahnlauf (ein Rückgängig-Schritt) → PDF und Mahnliste → E-Mail-Entwurf erst nach Ja → Zahlung in „Geld“ beendet den Lauf")]
    public void Mahnung_klick_bis_datei()
    {
        var (w, _, _) = Ui.Open(); MainWindow.GeldHeute = Heute;
        try
        {
            var rb = Rechnungen.Beispiel(new DateOnly(2026, 10, 1)); var v = rb.Vorgaenge[0];
            Rechnungen.Festschreiben(rb, v, w.GeldKreis); w.GeldStore.Speichern(rb);
            var d = Open(w, MK);
            Assert.NotNull(w.TryFind<Button>("prog-first-step")); // erster Schritt im Leerzustand sichtbar
            Tap(w, "prog-first-step");
            var f = Assert.Single(MainWindow.MnBuch(d).Faelle);
            Assert.Equal(v.Nummer, f.Rechnung); Assert.Equal("geld", f.Quelle);
            Assert.Contains("1 überfällige", w.ProgramMessage(MK));
            // Mahnlauf über den goldenen Knopf
            var hist = d.History.Count;
            Tap(w, "prog-cmd-mn-lauf");
            Assert.Equal(hist + 1, d.History.Count);
            var e = Assert.Single(MainWindow.MnBuch(d).Faelle[0].Verlauf);
            Assert.Equal(0, e.Stufe);
            Assert.Contains(v.Nummer, w.Find<SelectableTextBlock>("mn-brief").Text);
            Assert.Contains("1 Schreiben", w.ProgramMessage(MK));
            Tap(w, "prog-undo"); Assert.Empty(MainWindow.MnBuch(d).Faelle[0].Verlauf);
            Tap(w, "prog-redo"); Assert.Single(MainWindow.MnBuch(d).Faelle[0].Verlauf);
            // Ausgaben
            var txt = PdfText(Exportiere(w, MK, "pdf"));
            Assert.Contains(v.Nummer, txt); Assert.Contains("Zahlungserinnerung", txt);
            var csv = File.ReadAllText(Exportiere(w, MK, "liste"));
            Assert.Contains(v.Nummer, csv); Assert.Contains("Zahlungserinnerung", csv);
            // Versand nur als Entwurf und erst nach Ja
            Tippe(w, "mn-f-email", "einkauf@example.com");
            Assert.Equal("einkauf@example.com", MainWindow.MnBuch(d).Faelle[0].Email);
            Tap(w, "mn-d-mail");
            Assert.Null(w.MnEntwurf); Assert.NotNull(w.TryFind<Border>("mn-mail-frage"));
            Tap(w, "mn-mail-nein");
            Assert.Null(w.MnEntwurf); Assert.Null(w.TryFind<Border>("mn-mail-frage")); Assert.Contains("Kein Entwurf", w.ProgramMessage(MK));
            Tap(w, "mn-d-mail"); Tap(w, "mn-mail-ja");
            var m = w.MnEntwurf!;
            Assert.Equal("einkauf@example.com", m.To); Assert.Contains(v.Nummer, m.Subject); Assert.Contains("Zahlungserinnerung", m.Subject);
            var anhang = Assert.Single(m.Attachments!); Assert.True(File.Exists(anhang)); Assert.Contains(v.Nummer, PdfText(anhang));
            Assert.Equal("posteingang", w.CurrentView); Assert.False(w.SendConfirmOpen); // nur Schreibfenster, nichts gesendet
            // Zahlung in „Geld“ → Lauf endet
            w.Show(MK); Settle();
            rb = w.GeldStore.Laden(); var v2 = rb.Vorgaenge.First(x => x.Nummer == v.Nummer);
            Rechnungen.ZahlungZuordnen(v2, Rechnungen.Offen(v2), Heute.AddDays(1)); w.GeldStore.Speichern(rb);
            MainWindow.GeldHeute = Heute.AddDays(2);
            Tap(w, "prog-cmd-mn-geld");
            Assert.True(MainWindow.MnBuch(d).Faelle[0].Erledigt);
            Assert.Contains("bezahlt", w.ProgramMessage(MK));
            Assert.Equal("bezahlt", Mahnwesen.Naechster(MainWindow.MnBuch(d), MainWindow.MnBuch(d).Faelle[0], Heute.AddDays(3)).Art);
            Tap(w, "prog-cmd-mn-lauf"); Assert.Contains("kein Posten dran", w.ProgramMessage(MK));
        }
        finally { MainWindow.GeldHeute = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820a Mahnungen: Posten von Hand, Teilzahlung, Mahnsperre per Rechtsklick, CSV-Liste per Dialog, falsche Eingaben mit verständlicher Meldung, Einfach/Profi")]
    public void Mahnung_hand_csv_und_fehler()
    {
        var (w, _, root) = Ui.Open(); MainWindow.GeldHeute = Heute;
        try
        {
            var d = Open(w, MK);
            Assert.True(w.Find<Expander>("mn-neu").IsExpanded); // leer: Anlegen offen
            Tippe(w, "mn-neu-rechnung", "RE-77"); Tippe(w, "mn-neu-kunde", "Beispiel GmbH"); Tippe(w, "mn-neu-betrag", "1.000,00"); Tippe(w, "mn-neu-faellig", "01.10.2026");
            Tap(w, "mn-neu-anlegen");
            var f = Assert.Single(MainWindow.MnBuch(d).Faelle);
            Assert.Equal(1000m, f.Betrag); Assert.True(f.Unternehmer);
            // falscher Betrag: Meldung, nichts geändert
            var vorher = d.Data.ToJsonString();
            Tippe(w, "mn-f-betrag", "minus zehn");
            Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Contains("Betrag", w.ProgramMessage(MK));
            // Verzugszinsen in der Forderungstabelle (B2B, 9 Prozentpunkte über dem Basiszins, 40 € Pauschale)
            Tap(w, "mn-d-stufe");
            Assert.NotNull(w.TryFind<Grid>("mn-forderung"));
            // Teilzahlung
            w.Find<TextBox>("mn-zahlung-betrag").Text = "400"; Tap(w, "mn-zahlung-buchen");
            Assert.Equal(600m, MainWindow.MnBuch(d).Faelle[0].Offen); Assert.Contains("Teilzahlung", w.ProgramMessage(MK));
            // Mahnsperre über das Kontextmenü der Liste
            var mi = w.Find<Control>("mn-item-0").ContextMenu!.Items.OfType<MenuItem>().First(x => x.Name == "mn-m-sperre");
            mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.True(MainWindow.MnBuch(d).Faelle[0].Gesperrt);
            // CSV aus Calc/Excel per Dialog; Original bleibt unverändert
            var csv = Path.Combine(root, "Offene Posten Ü.csv");
            File.WriteAllText(csv, "Rechnung;Kunde;Betrag;Fällig;E-Mail;Art\nRE-90;Max Mustermann;249,90;05.10.2026;max@example.net;privat\nRE-91;Beispiel AG;1.200,00;2026-09-30;;\nkaputt;;abc;;;\n", new UTF8Encoding(true));
            var h = Hash(csv);
            w.PickOverride = _ => Task.FromResult<string[]?>([csv]);
            Tap(w, "prog-cmd-mn-csv");
            for (var i = 0; i < 200 && MainWindow.MnBuch(d).Faelle.Count < 3; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
            var b = MainWindow.MnBuch(d);
            Assert.Equal(3, b.Faelle.Count);
            Assert.False(b.Faelle.First(x => x.Rechnung == "RE-90").Unternehmer); Assert.True(b.Faelle.First(x => x.Rechnung == "RE-91").Unternehmer);
            Assert.Contains("2 Posten", w.ProgramMessage(MK)); Assert.Contains("Zeile 4", w.ProgramMessage(MK));
            Assert.Equal(h, Hash(csv));
            // Einfach: Grundbefehle sichtbar, genau eine goldene Hauptaktion; Profi zeigt die Liste-Befehle
            w.ProgramSetLevel(UserLevel.Einfach); w.Show(MK); Settle();
            foreach (var n in new[] { "prog-cmd-mn-lauf", "prog-cmd-mn-geld", "prog-cmd-mn-bezahlt", "prog-cmd-mn-mail" }) Assert.NotNull(w.TryFind<Button>(n));
            Assert.Null(w.TryFind<Button>("prog-cmd-mn-csv"));
            w.ProgramSetLevel(UserLevel.Profi); w.Show(MK); Settle();
            Assert.NotNull(w.TryFind<Button>("prog-cmd-mn-csv")); Assert.NotNull(w.TryFind<Button>("prog-cmd-mn-sperre"));
        }
        finally { w.PickOverride = null; MainWindow.GeldHeute = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820a Mahnungen KI: Vorschau ändert nichts, „Ja, behalten“ setzt nur den Text (ein Rückgängig-Schritt), Rückgängig nimmt ihn heraus; Drohung und erfundener Betrag werden abgelehnt (KI ersetzt)")]
    public async Task Mahnung_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; MainWindow.GeldHeute = Heute;
        const string Gut = "Leider konnten wir zu unserer Rechnung {nummer} vom {datum} noch keinen Zahlungseingang feststellen. Bitte überweisen Sie {betrag} bis zum {frist}. Sollte sich Ihre Zahlung mit diesem Schreiben überschnitten haben, betrachten Sie es bitte als gegenstandslos.";
        var answer = Plan("mahntext.formulieren", new JsonObject { ["text"] = Gut, ["ton"] = "freundlich" });
        var ki = new FixedKi(_ => answer);
        try
        {
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, MK, "beispiel");
            var id = MainWindow.MnBuch(d).Faelle.First(f => f.Rechnung == "RE-2026-014").Id;
            w.MnWaehle(d, id); w.Show(MK); Settle();
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal(AssistRoute.Dokument, w.AssistRouteFor(MK));
            Assert.Equal("vorschau", await Ask(w, MK, "Formuliere bitte den Text des aktuellen Mahnschreibens freundlicher und höflicher neu"));
            Assert.Contains("mahntext.formulieren", ki.Systems[^1]); Assert.Contains("Platzhalter", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Equal(hist, d.History.Count);
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var f = MainWindow.MnBuch(d).Faelle.First(x => x.Id == id);
            Assert.Equal(Gut, f.EigenerText); Assert.Equal(hist + 1, d.History.Count);
            Assert.Contains("RE-2026-014", w.Find<SelectableTextBlock>("mn-brief").Text); Assert.DoesNotContain("{betrag}", w.Find<SelectableTextBlock>("mn-brief").Text);
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(MK)!.Data.ToJsonString());
            foreach (var schlecht in new[] { "Wenn Sie nicht zahlen, melden wir Sie bei der Schufa und erstatten Anzeige. Zahlen Sie {betrag} sofort.", "Bitte überweisen Sie umgehend 1.500,00 € auf unser Konto, sonst folgen weitere Schritte von uns." })
            {
                answer = Plan("mahntext.formulieren", new JsonObject { ["text"] = schlecht });
                var ph = await Ask(w, MK, "Formuliere bitte den Text des aktuellen Mahnschreibens deutlich schärfer und strenger neu");
                Assert.NotEqual("fertig", ph);
                if (ph == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
                Assert.Equal(vorher, w.ProgramActive(MK)!.Data.ToJsonString());
            }
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.GeldHeute = null; w.KiBackendsOverride = null; w.Close(); }
    }

    [Fact(DisplayName = "T-0820a KiCheck: Mahnungen erlauben der KI nur den Text, Spesen nur Kategorie/Satz/Händler, Preise nur neue Varianten – Fremdänderungen werden abgelehnt")]
    public void Ki_check_lehnt_fremdes_ab()
    {
        // Mahnungen
        var a = Mahnwesen.Beispiel(Heute); var mb = Mahnwesen.Lesen(a);
        var nurText = Mahnwesen.Lesen(a); nurText.Faelle[0].EigenerText = "Bitte begleichen Sie {betrag} zur Rechnung {nummer} bis zum {frist}. Vielen Dank.";
        Assert.Null(MainWindow.MnKiCheck(a, Mahnwesen.Json(nurText)));
        var betrag = Mahnwesen.Lesen(a); betrag.Faelle[0].Betrag += 100;
        Assert.Contains("nur den Text", MainWindow.MnKiCheck(a, Mahnwesen.Json(betrag)));
        var zahlung = Mahnwesen.Lesen(a); Mahnwesen.Zahlung(zahlung.Faelle[1], zahlung.Faelle[1].Offen, Heute);
        Assert.NotNull(MainWindow.MnKiCheck(a, Mahnwesen.Json(zahlung)));
        var zins = Mahnwesen.Lesen(a); zins.Einstellungen.Basiszins[^1].Satz = 9;
        Assert.NotNull(MainWindow.MnKiCheck(a, Mahnwesen.Json(zins)));
        Assert.Equal(mb.Faelle.Count, Mahnwesen.Lesen(a).Faelle.Count);
        // Spesen
        var s = Spesen.Beispiel(Heute);
        var kat = Spesen.Lesen(s); kat.Belege[0].Kategorie = "Sonstiges"; kat.Belege[0].Satz = 7;
        Assert.Null(MainWindow.SpKiCheck(s, Spesen.Json(kat)));
        var brutto = Spesen.Lesen(s); brutto.Belege[0].Brutto += 1;
        Assert.Contains("nur Kategorie", MainWindow.SpKiCheck(s, Spesen.Json(brutto)));
        var falsch = Spesen.Lesen(s); falsch.Belege[0].Kategorie = "Urlaub";
        Assert.NotNull(MainWindow.SpKiCheck(s, Spesen.Json(falsch)));
        var km = Spesen.Lesen(s); km.Reisen[0].Km = 9999;
        Assert.NotNull(MainWindow.SpKiCheck(s, Spesen.Json(km)));
        // Preise
        var p = Kalkulation.Beispiel();
        var neu = Kalkulation.Lesen(p); var nv = Kalkulation.Standard("Neu"); nv.Material = 10; neu.Varianten.Add(nv);
        Assert.Null(MainWindow.PrKiCheck(p, Kalkulation.Json(neu)));
        var alt = Kalkulation.Lesen(p); alt.Varianten[0].Gewinn = 80;
        Assert.Contains("nur neue Varianten", MainWindow.PrKiCheck(p, Kalkulation.Json(alt)));
        var marge = Kalkulation.Lesen(p); marge.MindestMarge = 1;
        Assert.NotNull(MainWindow.PrKiCheck(p, Kalkulation.Json(marge)));
        var unsinn = Kalkulation.Lesen(p); var uv = Kalkulation.Standard("X"); uv.Material = -5; unsinn.Varianten.Add(uv);
        Assert.NotNull(MainWindow.PrKiCheck(p, Kalkulation.Json(unsinn)));
    }

    // ===================================================================== Spesen

    [AvaloniaFact(DisplayName = "T-0820a Spesen: Beleg-PDF per erstem Schritt (Text aus dem PDF, Original bleibt) → Reise mit Verpflegung und Kilometern, Frühstück kürzt → Abrechnung als PDF, CSV und DATEV-Stapel")]
    public void Spesen_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open(); MainWindow.GeldHeute = Heute; MainWindow.SpesenWerkzeugOverride = _ => null;
        try
        {
            var d = Open(w, SK);
            Assert.NotNull(w.TryFind<Button>("prog-first-step"));
            var bon = Kassenbon(root); var h = Hash(bon);
            w.PickOverride = _ => Task.FromResult<string[]?>([bon]);
            Tap(w, "prog-first-step");
            for (var t0826d = System.Diagnostics.Stopwatch.StartNew(); ((MainWindow.SpBuch(d).Belege.Count == 0 || w.SpBusy > 0)) && t0826d.Elapsed < TimeSpan.FromSeconds(60);) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } // T-0826d: Obergrenze als Zeit (60 s) statt fester Durchläufe – unter Last dauerte ein Durchlauf länger
            var x = Assert.Single(MainWindow.SpBuch(d).Belege);
            Assert.Equal(58.47m, x.Brutto); Assert.Equal("2026-11-05", x.Datum); Assert.Equal(19m, x.Satz); Assert.Equal("Tankstelle Beispiel", x.Haendler); Assert.Equal("Fahrtkosten", x.Kategorie);
            Assert.Contains("Text aus dem PDF", w.ProgramMessage(SK));
            Assert.Equal(h, Hash(bon)); Assert.Equal(Path.GetFileName(x.Datei), x.Datei); var xd = w.SpBelegDatei(x); Assert.NotNull(xd); Assert.True(File.Exists(xd)); Assert.NotEqual(Path.GetFullPath(bon), Path.GetFullPath(xd!));
            Assert.Equal("58,47", w.Find<TextBox>("sp-f-brutto").Text);
            // Händler korrigieren (ein Rückgängig-Schritt)
            var hist = d.History.Count;
            Tippe(w, "sp-f-haendler", "Tankstelle Beispiel Süd");
            Assert.Equal("Tankstelle Beispiel Süd", MainWindow.SpBuch(d).Belege[0].Haendler); Assert.Equal(hist + 1, d.History.Count);
            // Reise
            Tap(w, "prog-cmd-sp-reise");
            Tippe(w, "sp-r-beginn", "03.11.2026 08:00"); Tippe(w, "sp-r-ende", "05.11.2026 18:30"); Tippe(w, "sp-r-km", "312");
            Assert.Contains("Verpflegung 56,00 €", w.Find<TextBlock>("sp-reise-summe").Text); // 14 + 28 + 14
            Assert.Contains("Fahrt 93,60 €", w.Find<TextBlock>("sp-reise-summe").Text);   // 312 × 0,30
            var cb = w.Find<CheckBox>("sp-mz-1-F"); cb.BringIntoView(); Settle(); RealClick(w, cb); Settle();
            Assert.Contains("Verpflegung 50,40 €", w.Find<TextBlock>("sp-reise-summe").Text); // Frühstück: −20 % von 28 €
            Tippe(w, "sp-r-ende", "kein Datum");
            Assert.Contains("Ende", w.ProgramMessage(SK)); Assert.Equal("2026-11-05T18:30", MainWindow.SpBuch(d).Reisen[0].Ende);
            // Abrechnung
            Tap(w, "sp-mode-2");
            Assert.Equal(202.47m, Spesen.Summe(MainWindow.SpBuch(d)).Erstattung); // 58,47 Beleg + 50,40 Verpflegung + 93,60 Kilometer
            Assert.Equal("202,47 €", w.Find<TextBlock>("sp-k-erstattung-wert").Text);
            var txt = PdfText(Exportiere(w, SK, "pdf"));
            Assert.Contains("Tankstelle Beispiel Süd", txt); Assert.Contains("93,60", txt); Assert.Contains("50,40", txt);
            var csv = File.ReadAllText(Exportiere(w, SK, "csv"));
            Assert.Contains("Tankstelle Beispiel Süd", csv); Assert.Contains("312 km", csv);
            // T-0820k (W5): ohne Berater- und Mandantennummer lehnt Trendo den Stapel ab (DATEV würde ihn auch ablehnen) – dann eintragen wie eine Person
            RealClick(w, w.Find<Button>("prog-export-datev")); Settle();
            Assert.Contains("Beraternummer", w.ProgramMessage(SK));
            Tippe(w, "sp-datev-berater", "1001"); Tippe(w, "sp-datev-mandant", "1");
            var datev = Exportiere(w, SK, "datev");
            Assert.EndsWith("EXTF_Buchungsstapel_2026.csv", datev);
            var zeilen = File.ReadAllLines(datev, Encoding.Latin1);
            Assert.StartsWith("\"EXTF\"", zeilen[0]); Assert.Contains("Süd", string.Join("\n", zeilen)); // Windows-1252 wie DATEV
            Assert.True(zeilen.Length >= 5, string.Join("\n", zeilen));
        }
        finally { w.PickOverride = null; MainWindow.SpesenWerkzeugOverride = null; MainWindow.GeldHeute = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820a Spesen: Belegfoto ohne Texterkennung → Beleg mit Datei und ehrlicher Hinweis; falscher Dateityp wird abgewiesen")]
    public void Spesen_foto_ocr()
    {
        var (w, _, root) = Ui.Open(); MainWindow.GeldHeute = Heute;
        try
        {
            var bon = Kassenbon(root);
            var foto = Path.Combine(root, "Beleg Foto.png"); PdfView.SavePng(bon, 0, 200, foto);
            MainWindow.SpesenWerkzeugOverride = _ => null;
            var d = Open(w, SK);
            w.PickOverride = _ => Task.FromResult<string[]?>([foto]);
            Tap(w, "prog-cmd-sp-datei");
            for (var t0826d = System.Diagnostics.Stopwatch.StartNew(); ((MainWindow.SpBuch(d).Belege.Count == 0 || w.SpBusy > 0)) && t0826d.Elapsed < TimeSpan.FromSeconds(60);) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } // T-0826d: Obergrenze als Zeit (60 s) statt fester Durchläufe – unter Last dauerte ein Durchlauf länger
            var x = Assert.Single(MainWindow.SpBuch(d).Belege);
            Assert.Equal("hand", x.Quelle); Assert.Equal(0m, x.Brutto); Assert.True(w.SpBelegDatei(x) is { } xd && File.Exists(xd));
            Assert.Contains("Tesseract", w.ProgramMessage(SK)); Assert.Contains("von Hand", w.ProgramMessage(SK));
            Assert.True(BelegBild(w)); // genau „sp-bild“ (TryFind sucht nach Anfang und fände auch „sp-bild-leer“)
            // falscher Dateityp: verständliche Meldung, kein Beleg
            var txt = Path.Combine(root, "notiz.txt"); File.WriteAllText(txt, "x");
            w.PickOverride = _ => Task.FromResult<string[]?>([txt]);
            Tap(w, "prog-cmd-sp-datei");
            for (var t0826d = System.Diagnostics.Stopwatch.StartNew(); (!w.ProgramMessage(SK).Contains("Foto")) && t0826d.Elapsed < TimeSpan.FromSeconds(60);) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } // T-0826d: Obergrenze als Zeit (60 s) statt fester Durchläufe – unter Last dauerte ein Durchlauf länger
            Assert.Single(MainWindow.SpBuch(d).Belege); Assert.Contains("Foto", w.ProgramMessage(SK));
        }
        finally { w.PickOverride = null; MainWindow.SpesenWerkzeugOverride = null; MainWindow.GeldHeute = null; w.Close(); }
    }

    // T-0820k: aus Spesen_foto_ocr ausgelagert – die Voraussetzung wird ganz am Anfang geprüft, damit ein Skip nichts anderes mit überspringt
    [AvaloniaFact(DisplayName = "T-0820a Spesen: mit Tesseract dieses PCs werden Betrag und Datum vom Belegfoto gelesen (ohne Tesseract übersprungen)")]
    public void Spesen_foto_ocr_tesseract()
    {
        if (Tesseract() is not { } tess) { Assert.Skip("Übersprungen – Tesseract ist auf diesem PC nicht eingerichtet (der Weg ohne Texterkennung steht im Test Spesen_foto_ocr)."); return; }
        var (w, _, root) = Ui.Open(); MainWindow.GeldHeute = Heute;
        try
        {
            var bon = Kassenbon(root);
            var foto = Path.Combine(root, "Beleg Foto.png"); PdfView.SavePng(bon, 0, 200, foto);
            MainWindow.SpesenWerkzeugOverride = n => n == "tesseract" ? tess : null;
            var d = Open(w, SK);
            w.PickOverride = _ => Task.FromResult<string[]?>([foto]);
            Tap(w, "prog-cmd-sp-datei");
            for (var i = 0; i < 3000 && (MainWindow.SpBuch(d).Belege.Count < 1 || w.SpBusy > 0); i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
            var y = Assert.Single(MainWindow.SpBuch(d).Belege);
            Assert.True(y.Erkannt.Length > 20, w.ProgramMessage(SK));
            Assert.Equal(58.47m, y.Brutto); Assert.Equal("2026-11-05", y.Datum);
            Assert.Contains("Texterkennung", w.ProgramMessage(SK));
        }
        finally { w.PickOverride = null; MainWindow.SpesenWerkzeugOverride = null; MainWindow.GeldHeute = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820a Spesen KI: „beleg.zuordnen“ – Vorschau ändert nichts, „Ja, behalten“ setzt Kategorie und Satz (ein Rückgängig-Schritt), Rückgängig; erfundene Kategorie wird abgelehnt (KI ersetzt)")]
    public async Task Spesen_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; MainWindow.GeldHeute = Heute;
        var answer = Plan("beleg.zuordnen", new JsonObject { ["kategorie"] = "Büromaterial", ["satz"] = "19", ["haendler"] = "Papierhaus Beispiel" });
        var ki = new FixedKi(_ => answer);
        try
        {
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, SK);
            Tap(w, "prog-cmd-sp-hand");
            Tippe(w, "sp-f-brutto", "23,80");
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal("vorschau", await Ask(w, SK, "Ordne den offenen Beleg bitte ein, es waren Druckerpapier und Ordner"));
            Assert.Contains("beleg.zuordnen", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var x = MainWindow.SpBuch(d).Belege[0];
            Assert.Equal("Büromaterial", x.Kategorie); Assert.Equal("Papierhaus Beispiel", x.Haendler); Assert.Equal(23.80m, x.Brutto); Assert.Equal(hist + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(SK)!.Data.ToJsonString());
            answer = Plan("beleg.zuordnen", new JsonObject { ["kategorie"] = "Urlaub", ["satz"] = "19" });
            var ph = await Ask(w, SK, "Ordne den offenen Beleg bitte ein, das war mein privater Urlaub");
            Assert.NotEqual("fertig", ph);
            if (ph == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
            Assert.Equal(vorher, w.ProgramActive(SK)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.GeldHeute = null; w.KiBackendsOverride = null; w.Close(); }
    }

    // ===================================================================== Preise

    [AvaloniaFact(DisplayName = "T-0820a Preise: Beispielwerte per erstem Schritt → Gewinnzuschlag tippen → Schema, Ampel, Gewinnschwelle, Diagramm → Staffel, Variante kopieren und vergleichen → XLSX mit Formeln, PDF, CSV")]
    public void Preise_klick_bis_datei()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PK);
            Assert.NotNull(w.TryFind<Button>("prog-first-step"));
            Tap(w, "prog-first-step");
            var v = MainWindow.PrAktiv(d)!;
            Assert.Equal(100m, v.Material); Assert.Equal(2m, v.Stunden);
            Assert.Null(w.TryFind<Button>("prog-first-step"));
            var hist = d.History.Count;
            Tippe(w, "pr-f-gewinn", "15");
            Assert.Equal(15m, MainWindow.PrAktiv(d)!.Gewinn); Assert.Equal(hist + 1, d.History.Count);
            var e = Kalkulation.Vorwaerts(MainWindow.PrAktiv(d)!);
            var zeilen = Enumerable.Range(0, e.Zeilen.Count).Select(i => w.Find<TextBlock>("pr-z-" + i).Text).ToList();
            Assert.Contains(BizJson.Euro(e.Selbstkosten), zeilen); Assert.Contains(BizJson.Euro(e.ListeNetto), zeilen);
            Assert.NotNull(w.TryFind<Canvas>("pr-diagramm"));
            Assert.Contains("Stück", w.Find<TextBlock>("pr-breakeven").Text);
            Assert.False(string.IsNullOrWhiteSpace(w.Find<TextBlock>("pr-ampel-text").Text));
            // unsinniger Wert: Meldung, nichts übernommen
            var vorher = d.Data.ToJsonString(); var skonto = w.Find<TextBox>("pr-f-skonto").Text!;
            Tippe(w, "pr-f-skonto", "60");
            Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Contains("Skonto", w.ProgramMessage(PK));
            Assert.Equal("60", w.Find<TextBox>("pr-f-skonto").Text); Tippe(w, "pr-f-skonto", skonto); Assert.Equal(vorher, d.Data.ToJsonString()); // T-0830: bleibt stehen und hält den Export auf, bis es verbessert ist
            // Staffel
            w.Find<TextBox>("pr-staffel-ab").Text = "50"; w.Find<TextBox>("pr-staffel-nachlass").Text = "5"; Tap(w, "pr-staffel-add");
            Assert.Single(MainWindow.PrAktiv(d)!.Staffel); Assert.NotNull(w.TryFind<Grid>("pr-staffeln"));
            // Variante kopieren, ändern, vergleichen
            Tap(w, "prog-cmd-pr-kopie");
            Assert.Equal(2, MainWindow.PrBuch(d).Varianten.Count);
            Tippe(w, "pr-f-stundenlohn", "35");
            Assert.NotNull(w.TryFind<StackPanel>("pr-vergleich"));
            Tap(w, "pr-var-0"); Assert.Equal(25m, MainWindow.PrAktiv(d)!.Stundenlohn);
            Tap(w, "prog-undo"); Assert.Equal(35m, MainWindow.PrAktiv(d)!.Stundenlohn);
            // Ausgaben
            var xlsx = Exportiere(w, PK, "xlsx");
            var doc = SheetFiles.Open(xlsx); var calc = new SheetCalc(doc); var ev = Kalkulation.Vorwaerts(MainWindow.PrAktiv(d)!);
            var vs = MainWindow.PrBuch(d).Varianten; Assert.Equal(vs.Count + 1, doc.Sheets.Count); // je Variante ein Blatt, dazu der Vergleich
            for (var i = 0; i < vs.Count; i++) Assert.Equal((double)Kalkulation.Vorwaerts(vs[i]).ListeNetto, calc.Value(doc.Sheets[i], 21, 2).Number, 2);
            Assert.Equal("Vergleich", doc.Sheets[^1].Name);
            var txt = PdfText(Exportiere(w, PK, "pdf"));
            Assert.Contains("Selbstkosten", txt); Assert.Contains(BizJson.Euro(ev.ListeNetto).Replace(" €", ""), txt);
            Assert.Contains("Listenpreis brutto", File.ReadAllText(Exportiere(w, PK, "csv")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820a Preise KI: „variante.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt eine Variante an (Trendo rechnet), Rückgängig; Unsinn wird abgelehnt (KI ersetzt)")]
    public async Task Preise_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var answer = Plan("variante.anlegen", new JsonObject { ["name"] = "Holzregal Eiche", ["material"] = "180", ["stunden"] = "6", ["stundenlohn"] = "38", ["gewinn"] = "12", ["menge"] = "40", ["fixkosten"] = "6000" });
        var ki = new FixedKi(_ => answer);
        try
        {
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, PK, "beispiel");
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count; var n = MainWindow.PrBuch(d).Varianten.Count;
            Assert.Equal("vorschau", await Ask(w, PK, "Kalkuliere ein Holzregal aus Eiche: 180 Euro Material, 6 Stunden Arbeit"));
            Assert.Contains("variante.anlegen", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var b = MainWindow.PrBuch(d);
            Assert.Equal(n + 1, b.Varianten.Count); var v = MainWindow.PrAktiv(d)!;
            Assert.Equal("Holzregal Eiche", v.Name); Assert.Equal(180m, v.Material); Assert.Equal(hist + 1, d.History.Count);
            Assert.Contains(BizJson.Euro(Kalkulation.Vorwaerts(v).ListeNetto), w.ProgramMessage(PK));
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(PK)!.Data.ToJsonString());
            answer = Plan("variante.anlegen", new JsonObject { ["name"] = "Unsinn", ["material"] = "-50", ["stunden"] = "1" });
            var ph = await Ask(w, PK, "Kalkuliere bitte eine neue Variante mit negativem Material und einer Stunde");
            Assert.NotEqual("fertig", ph);
            if (ph == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
            Assert.Equal(vorher, w.ProgramActive(PK)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    // ===================================================================== Sicherheit (Prüfung der Hauptsitzung)

    [AvaloniaFact(DisplayName = "T-0820a Sicherheit Spesen: Belegpfad aus dem Dokument – Netz-, Geräte- und fremde Pfade werden weder angezeigt noch geöffnet; ein Dateiname im Belege-Ordner geht")]
    public void Spesen_fremder_pfad_abgelehnt()
    {
        var (w, _, root) = Ui.Open(); MainWindow.GeldHeute = Heute; MainWindow.SpesenWerkzeugOverride = _ => null;
        try
        {
            var d = Open(w, SK, "leer", UserLevel.Profi);
            var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
            var draussen = Path.Combine(root, "draußen Beleg.png"); File.WriteAllBytes(draussen, png); // echtes Bild AUSSERHALB des Belege-Ordners
            void Setze(string datei)
            {
                var b = MainWindow.SpBuch(d);
                var x = b.Belege.Count > 0 ? b.Belege[0] : Spesen.NeuerBeleg(b, new DateOnly(2026, 11, 5));
                x.Haendler = "Beispiel Markt"; x.Brutto = 12.5m; x.Datei = datei;
                d.ReplaceData(Spesen.Json(b).ToJsonString()); w.Show(SK); Settle();
            }
            foreach (var fremd in new[] { @"\\server\freigabe\beleg.png", @"\\?\" + draussen, @"\\.\" + draussen, "//server/freigabe/beleg.png", draussen, @"..\..\..\draußen Beleg.png", "beleg.png:strom", "NUL.png" })
            {
                Setze(fremd);
                var x = MainWindow.SpBuch(d).Belege[0];
                Assert.Null(w.SpBelegDatei(x));
                Assert.True(!BelegBild(w), "Bild geladen bei " + fremd + " – Datei im Dokument: " + MainWindow.SpBuch(d).Belege[0].Datei); // kein Bild aus einem fremden Ort geladen
                var texte = w.GetLogicalTexts().ToList();
                Assert.Contains(texte, t => t.Contains("nicht im Belege-Ordner"));
                Assert.Contains(texte, t => t.Contains("aus Sicherheitsgründen")); // Prüfhinweis, verständlich
            }
            // erlaubt: nur der Dateiname, aufgelöst im Ordner „Spesen/Belege“ (auch mit Umlauten und langem Namen)
            var name = "Quittung Bäckerei Müller " + new string('x', 180) + ".png";
            Setze(name);
            var ok = MainWindow.SpBuch(d).Belege[0];
            var pfad = w.SpBelegDatei(ok); Assert.NotNull(pfad);
            File.WriteAllBytes(pfad!, png); w.Show(SK); Settle();
            Assert.True(BelegBild(w));
            Assert.EndsWith(Path.Combine("Spesen", "Belege", name), pfad);
        }
        finally { MainWindow.SpesenWerkzeugOverride = null; MainWindow.GeldHeute = null; w.Close(); }
    }

    // ===================================================================== Echtlauf

    static string? Beleg() => Environment.GetEnvironmentVariable("TRENDO_T0820A_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0820a ECHT: lokale KI (Ollama) in allen drei Studios – Mahntext, Beleg zuordnen, Variante anlegen; je Vorschau, „Ja, behalten“, Prüfung, Rückgängig (nur mit TRENDO_T0820A_ECHT)")]
    public async Task Real_local_ki()
    {
        if (Beleg() is not { } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0820A_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; MainWindow.GeldHeute = Heute;
        var log = new StringBuilder();
        void L(string s) => log.AppendLine(s);
        var seen = 0;
        void KiAudit() { var all = w.Core.Audit.ReadAll(); foreach (var a in all.Skip(seen).Where(a => a.Action.StartsWith("ki.", StringComparison.Ordinal) || a.Action.StartsWith("assist.", StringComparison.Ordinal))) L($"  - Protokoll: {a.Action} {a.Detail}"); seen = all.Count; }
        async Task<bool> Lauf(string key, string titel, ProgramDocument d, string prompt, Func<bool> pruefe)
        {
            L(""); L($"## {titel}");
            seen = w.Core.Audit.ReadAll().Count;
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var ph = await Ask(w, key, prompt, 900_000); sw.Stop();
            L($"- Auftrag: {prompt}");
            L($"- Phase: {ph} – {w.AssistLast?.Message}");
            L($"- Plan ({w.Find<TextBlock>("assist-source").Text?.Trim()}, {sw.Elapsed.TotalSeconds:F0} s): {string.Join(" → ", w.AssistLast!.Value.Steps)}");
            L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); KiAudit();
            Assert.Equal("vorschau", ph);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} – {w.ProgramMessage(key)}"); KiAudit();
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            Assert.Equal(hist + 1, d.History.Count);
            var ok = pruefe();
            Tap(w, "assist-undo");
            var zurueck = vorher == w.ProgramActive(key)!.Data.ToJsonString();
            L($"- Rückgängig: Dokument wie vorher = {zurueck}");
            Assert.True(zurueck);
            return ok;
        }
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L("# T-0820a ECHT: KI-Fachaktionen in Mahnungen, Belege & Spesen, Preise kalkulieren"); L("");
            L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason})");
            L("Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Beträge, Zinsen und Preise rechnet der eigene Kern.");

            var md = Open(w, MK, "beispiel");
            w.MnWaehle(md, MainWindow.MnBuch(md).Faelle.First(f => f.Rechnung == "RE-2026-014").Id); w.Show(MK); Settle();
            await Lauf(MK, "Mahnungen: mahntext.formulieren", md, "Formuliere den Text des aktuellen Mahnschreibens neu, freundlich aber bestimmt.", () =>
            {
                var f = MainWindow.MnBuch(md).Faelle.First(x => x.Rechnung == "RE-2026-014");
                L($"- Eigener Text: „{f.EigenerText.ReplaceLineEndings(" ")}“");
                L($"- Brief mit eingesetzten Werten: „{w.Find<SelectableTextBlock>("mn-brief").Text?.ReplaceLineEndings(" ")}“");
                Assert.True(f.EigenerText.Length >= 30); Assert.Null(Mahnwesen.KiTextProblem(f.EigenerText, f));
                return true;
            });

            var sd = Open(w, SK);
            Tap(w, "prog-cmd-sp-hand"); Tippe(w, "sp-f-brutto", "47,60"); Tippe(w, "sp-f-notiz", "Kassenbon: Bürobedarf Beispiel – 2 Pack Kopierpapier A4, 1 Ordner, Kugelschreiber. Summe 47,60 EUR inkl. 19 % MwSt.");
            await Lauf(SK, "Belege & Spesen: beleg.zuordnen", sd, "Ordne den offenen Beleg ein: Kopierpapier, Ordner und Kugelschreiber vom Bürobedarf Beispiel, 19 Prozent Mehrwertsteuer.", () =>
            {
                var x = MainWindow.SpBuch(sd).Belege[0];
                L($"- Beleg: Kategorie „{x.Kategorie}“, Satz {x.Satz} %, Händler „{x.Haendler}“, Betrag {BizJson.Euro(x.Brutto)} (unverändert)");
                Assert.Contains(x.Kategorie, Spesen.Kategorien); Assert.Equal(47.60m, x.Brutto);
                return x.Kategorie == "Büromaterial";
            });

            var pd = Open(w, PK, "beispiel");
            await Lauf(PK, "Preise kalkulieren: variante.anlegen", pd, "Lege eine neue Variante an: Gartenbank aus Lärche, 140 Euro Material, 5 Stunden Arbeit bei 40 Euro Stundenlohn, 15 Prozent Gewinn, 60 Stück geplant, 4000 Euro Fixkosten.", () =>
            {
                var v = MainWindow.PrAktiv(pd)!; var e = Kalkulation.Vorwaerts(v);
                L($"- Variante „{v.Name}“: Material {BizJson.Euro(v.Material)}, {BizJson.Num(v.Stunden)} Std × {BizJson.Euro(v.Stundenlohn)}, Gewinn {BizJson.Num(v.Gewinn)} %, Menge {BizJson.Num(v.Menge)}, Fixkosten {BizJson.Euro(v.Fixkosten)}");
                L($"- Kern rechnet: Selbstkosten {BizJson.Euro(e.Selbstkosten)}, Listenpreis netto {BizJson.Euro(e.ListeNetto)}, brutto {BizJson.Euro(e.Brutto)}, DB {BizJson.Euro(e.Db)} je Stück");
                Assert.Equal(140m, v.Material); Assert.Equal(5m, v.Stunden);
                return true;
            });
            L(""); L("Ergebnis: bestanden.");
        }
        catch (Exception e) { L(""); L("FEHLER: " + e.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; MainWindow.GeldHeute = null; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close();
        }
    }
}
