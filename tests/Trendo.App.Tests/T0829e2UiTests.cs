using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.Api;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Business;
using Xunit;
using static Trendo.App.Tests.BueroAusbau_Ui;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829e2: Nacharbeit an „Verträge“ und „PDF-Werkstatt“ – Datenschutz gegenüber der KI, beschädigte Ordner, offene Briefe, Hinweise vor und nach einem PDF-Lauf, schmale Fenster.</summary>
[Collection("Claude")]
public class T0829e2_Ui
{
    const string V = MainWindow.ConKey, P = MainWindow.PwKey, Netz = @"\\127.0.0.1\trendo-gibt-es-nicht\vertrag.pdf";
    static readonly DateTime Heute = new(2026, 11, 16);

    static (MainWindow W, ProgramDocument D, string Root) Auf(string key, string tpl, params string[] dateien)
    {
        MainWindow.ConNowOverride = () => Heute;
        var (w, _, root) = Ui.Open(knopfleiste: false); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Einfach); w.ProgramNew(key, tpl); w.Show(key); Settle();
        if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(key); Settle(); }
        var d = w.ProgramActive(key)!; if (key == P && d.Text("tool") != tpl) d.Edit("Werkzeug", x => x["tool"] = tpl);
        if (dateien.Length > 0) w.PwAddFiles(d, dateien); w.Show(key); Settle(); return (w, d, root);
    }
    static void Zu(MainWindow w) { MainWindow.ConNowOverride = null; w.Close(); }
    static string Ordner() { var o = Path.Combine(Path.GetTempPath(), "trendo-ui-e2-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(o); return o; }
    static string Pdf(string ordner, string name, int seiten) => PdfWerkstatt_Ui.TextPdf(Path.Combine(ordner, name), [.. Enumerable.Range(1, seiten).Select(i => $"{Path.GetFileNameWithoutExtension(name)}{i}")]);
    static string Txt(MainWindow w, string n) => V<TextBlock>(w, n).Text ?? "";
    static void Offen(MainWindow w, string key, string pfad, JsonObject daten) { new ProgramDocument(key == V ? "STUDIO-CONTRACTS-01" : "STUDIO-PDFTOOLS-01", "Fremd", daten).Save(pfad); w.ProgramOpen(key, pfad); w.Show(key); Settle(); }
    static Vertrag Sel(ProgramDocument d) => MainWindow.ConSelected(d)!;
    static JsonObject Ordnerdaten(params string[] dok) { var o = new VertragsOrdner(); o.Vertraege.Add(new Vertrag { Id = "v1", Name = "Handy", Beginn = "2026-01-01", Dokumente = [.. dok] }); return new() { ["ordner"] = o.ToJson() }; }

    static async Task<T> Run<T>(Task<T> t) { for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); } Settle(); return await t; }
    static async Task<JsonObject> Call(TrendoMcp m, string tool, JsonObject args) => (await Run(m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } })))!["result"]!.AsObject();
    static bool Nein(JsonObject r) => (bool)r["isError"]!;
    static string Text(JsonObject r) => (string)r["content"]![0]!["text"]!;

    // ---------- B4: Pfade und Freigaben ----------

    [AvaloniaFact(DisplayName = "T-0829e2 B4 Verträge: Claude trägt keine Dokumentpfade ein und gibt keinen Netzzugriff frei, auch wenn die Zustimmung immer Ja sagt; andere Angaben darf es ändern")]
    public async Task Ki_pfade_vertraege()
    {
        var (w, _, root) = Auf(V, "leer");
        try
        {
            Offen(w, V, Path.Combine(root, "fremd" + ProgramDocument.Extension), Ordnerdaten(Netz)); var d = w.ProgramActive(V)!; w.ClaudeConsentOverride = _ => Task.FromResult(true); var m = w.ClaudeBridgeForTest(Ordner(), V);
            Assert.False(Nein(await Call(m, "dokument_setzen", new() { ["pfad"] = "ordner/vertraege/0/notiz", ["wert"] = "Von Claude" }))); Assert.Equal("Von Claude", Sel(d).Notiz);
            foreach (var (pfad, wert) in new (string, JsonNode)[] { ("ordner/vertraege/0/dokumente", new JsonArray(Netz, @"\\127.0.0.1\x\neu.pdf")), ("ordner/vertraege/0/dokumente/0", @"C:\Windows\win.ini"), ("ordner", Ordnerdaten(Netz, "//127.0.0.1/x/y.pdf")["ordner"]!.DeepClone()) })
            { var r = await Call(m, "dokument_setzen", new() { ["pfad"] = pfad, ["wert"] = wert }); Assert.True(Nein(r), pfad); Assert.Contains("Person", Text(r)); Assert.Equal([Netz], Sel(d).Dokumente); }
            var kl = await Call(m, "klicken", new() { ["ziel"] = "con-doc-0-frei" }); Assert.True(Nein(kl)); Assert.Contains("Person", Text(kl)); Assert.False(w.PfadFrei(Netz));
            // falsch gefüllt: abgelehnt, nichts geleert
            Assert.True(Nein(await Call(m, "dokument_setzen", new() { ["pfad"] = "ordner/vertraege/0/kosten", ["wert"] = "viel" }))); Assert.Equal("Handy", Sel(d).Name);
            w.Show(V); Settle(); Click(w, "con-doc-0-frei"); Assert.True(w.PfadFrei(Netz)); // die Person darf
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e2 B4 PDF-Werkstatt: Claude trägt weder Eingabedateien noch Ergebnisse ein und gibt keinen Netzzugriff frei; Ausführen und Einstellungen gehen weiter")]
    public async Task Ki_pfade_werkstatt()
    {
        var o = Ordner(); var a = Pdf(o, "a.pdf", 2); var (w, _, root) = Auf(P, "stempel");
        try
        {
            Offen(w, P, Path.Combine(root, "fremd" + ProgramDocument.Extension), new() { ["tool"] = "stempel", ["files"] = new JsonArray(Netz), ["pages"] = new JsonArray(), ["results"] = new JsonArray(), ["boxes"] = new JsonArray() });
            w.ClaudeConsentOverride = _ => Task.FromResult(true); var m = w.ClaudeBridgeForTest(Ordner(), P); var d = w.ProgramActive(P)!;
            var kl = await Call(m, "klicken", new() { ["ziel"] = "pw-file-frei-0" }); Assert.True(Nein(kl)); Assert.Contains("Person", Text(kl)); Assert.False(w.PfadFrei(Netz));
            foreach (var (pfad, wert) in new (string, JsonNode)[] { ("files", new JsonArray(Netz, a)), ("files/0", a), ("results", new JsonArray(new JsonObject { ["file"] = a, ["note"] = "x" })) })
            { var r = await Call(m, "dokument_setzen", new() { ["pfad"] = pfad, ["wert"] = wert }); Assert.True(Nein(r), pfad); Assert.Contains("Person", Text(r)); }
            Assert.Equal(Netz, Assert.Single(d.List("files"))!.GetValue<string>()); Assert.Empty(d.List("results"));
            w.ProgramNew(P, "komprimieren"); d = w.ProgramActive(P)!; d.Edit("Werkzeug", x => x["tool"] = "stempel"); w.PwAddFiles(d, [a]); w.Show(P); Settle();
            Assert.False(Nein(await Call(m, "dokument_setzen", new() { ["pfad"] = "stampText", ["wert"] = "VON CLAUDE" }))); var lauf = await Call(m, "klicken", new() { ["ziel"] = "pw-run-now" }); Assert.False(Nein(lauf), Text(lauf));
            Assert.Contains("VON CLAUDE", PdfView.Text(Assert.Single(d.List("results"))!["file"]!.GetValue<string>(), 0)); // eigene Ergebnisse gelten
        }
        finally { Zu(w); }
    }

    // ---------- W6: beschädigter Ordner ----------

    [AvaloniaFact(DisplayName = "T-0829e2 W6: Vertragsordner mit falsch gefülltem Wert wird nicht leer geöffnet und nicht überschrieben; mehr als 2.000 Verträge bleiben vollständig")]
    public void Beschaedigter_ordner()
    {
        var (w, _, root) = Auf(V, "beispiel");
        try
        {
            var f = Path.Combine(root, "Haushalt Ä.tdoc"); w.ProgramSave(V, f); var j = JsonNode.Parse(File.ReadAllText(f))!.AsObject(); j["data"]!["ordner"]!["vertraege"]![1]!["kosten"] = "zwölf Euro"; File.WriteAllText(f, j.ToJsonString()); var vorher = File.ReadAllText(f);
            w.ProgramClose(V, 0); Settle(); var ex = Assert.ThrowsAny<Exception>(() => w.ProgramOpen(V, f)); Assert.Contains("Vertrag 2", ex.Message); w.Show(V); Settle();
            Assert.Null(w.ProgramActive(V)); Assert.Contains("unverändert", Txt(w, "prog-mismatch-text")); Assert.Equal(vorher, File.ReadAllText(f));
            var viele = new VertragsOrdner(); for (var i = 0; i < 2300; i++) viele.Vertraege.Add(new Vertrag { Id = "n" + i, Name = "V" + i, Beginn = "2025-01-01" }); Offen(w, V, Path.Combine(root, "viele.tdoc"), new() { ["ordner"] = viele.ToJson() });
            var d = w.ProgramActive(V)!; w.ConChange(d, "x", o => o.Vertraege[0].Notiz = "geändert"); Assert.Equal(2300, MainWindow.ConOf(d).Vertraege.Count);
            d.Data["ordner"]!["vertraege"]![5]!["laufzeitMonate"] = "lang"; Assert.Throws<BizDatenException>(() => w.ConChange(d, "x", o => o.Vertraege[0].Notiz = "weg")); Assert.Equal(2300, d.Data["ordner"]!["vertraege"]!.AsArray().Count); // nie auf unlesbaren Daten weiterschreiben
        }
        finally { Zu(w); }
    }

    // ---------- offener Brief, W8 ----------

    [AvaloniaFact(DisplayName = "T-0829e2 Verträge: ein offener Briefentwurf wird nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen")]
    public async Task Offener_brief()
    {
        var (w, d, _) = Auf(V, "beispiel");
        try
        {
            Click(w, "con-letter-btn"); Assert.Equal("brief", w.CurrentView); var erster = w.Letter.Subject; Assert.Contains("Kündigung", erster); // leerer Brief: keine Frage
            w.Show(V); Settle(); Click(w, "con-row-1"); var name = Sel(d).Name; Click(w, "con-letter-btn"); Assert.Equal("brief", w.CurrentView); Assert.Null(w.TryFind<Button>("con-letter-ja")); // unveränderte eigene Übergabe: keine Frage
            TypeInto(w, "letter-body", "Mein mühsam geschriebener Text"); w.Show(V); Settle(); Click(w, "con-row-0"); Click(w, "con-letter-btn"); Assert.Equal(V, w.CurrentView); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body);
            Assert.NotNull(V<Button>(w, "con-letter-ja")); Click(w, "con-letter-nein"); Assert.Null(w.TryFind<Button>("con-letter-ja")); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body);
            Click(w, "con-letter-btn"); w.ClaudeConsentOverride = _ => Task.FromResult(true); var m = w.ClaudeBridgeForTest(Ordner(), V);
            var r = await Call(m, "klicken", new() { ["ziel"] = "con-letter-ja" }); Assert.True(Nein(r)); Assert.Contains("Person", Text(r)); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body);
            w.Show(V); Settle(); Click(w, "con-letter-ja"); Assert.Equal("brief", w.CurrentView); Assert.NotEqual("Mein mühsam geschriebener Text", w.Letter.Body); Assert.True(w.LetterUndo()); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body); // und Rückgängig holt ihn zurück
            _ = name;
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e4 Bewerbung: ein offener Briefentwurf wird beim Übergeben nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen")]
    public async Task Offener_brief_bewerbung()
    {
        const string K = MainWindow.CvKey; var (w, d, _) = Auf(K, "beispiel"); void Geben() { w.Show(K); Settle(); w.CvToLetter(d); Settle(); if (w.CurrentView == K) w.Show(K); Settle(); }
        try
        {
            Geben(); Assert.Equal("brief", w.CurrentView); Assert.Contains("Bewerbung", w.Letter.Subject); Geben(); Assert.Equal("brief", w.CurrentView); // leer bzw. unveränderte eigene Übergabe: keine Frage
            TypeInto(w, "letter-body", "Mein mühsam geschriebener Text"); Geben(); Assert.Equal(K, w.CurrentView); Assert.NotNull(V<Button>(w, "cv-letter-ja")); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body);
            Click(w, "cv-letter-nein"); Assert.Null(w.TryFind<Button>("cv-letter-ja")); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body); Geben(); w.ClaudeConsentOverride = _ => Task.FromResult(true);
            var r = await Call(w.ClaudeBridgeForTest(Ordner(), K), "klicken", new() { ["ziel"] = "cv-letter-ja" }); Assert.True(Nein(r)); Assert.Contains("Person", Text(r)); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body);
            w.Show(K); Settle(); Click(w, "cv-letter-ja"); Assert.Equal("brief", w.CurrentView); Assert.NotEqual("Mein mühsam geschriebener Text", w.Letter.Body); Assert.True(w.LetterUndo()); Assert.Equal("Mein mühsam geschriebener Text", w.Letter.Body);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e2 W8: Liste und Vertragsangaben sagen, dass die Kündigung bis zum Termin beim Anbieter sein muss")]
    public void Zugang()
    {
        var (w, _, _) = Auf(V, "beispiel");
        try
        {
            Assert.Contains("beim Anbieter", w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "con-row-0-text").Text); var f = V<TextBlock>(w, "con-fakt-bis"); Assert.Contains("beim Anbieter", ((StackPanel)f.Parent!).Children.OfType<TextBlock>().First().Text);
            Assert.Contains("beim Anbieter bis", Vertraege.Csv(MainWindow.ConOf(w.ProgramActive(V)!).Vertraege, Heute).Split('\n')[0]);
        }
        finally { Zu(w); }
    }

    // ---------- W5: verständliche Fehler ----------

    [AvaloniaTheory(DisplayName = "T-0829e2 W5: kaputte Datei mitten in der Liste – die Meldung nennt genau sie und wird nie zum allgemeinen Programmfehler")]
    [InlineData("zusammenfuegen")] [InlineData("ordnen")] [InlineData("stempel")] [InlineData("teilen")] [InlineData("schwaerzen")] [InlineData("bilder")] [InlineData("vergleichen")]
    public void Kaputte_datei(string tool)
    {
        var o = Ordner(); string a, b;
        if (tool == "bilder") { a = Path.Combine(o, "gut.png"); using (var bmp = new SkiaSharp.SKBitmap(8, 8)) using (var i = bmp.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100)) File.WriteAllBytes(a, i.ToArray()); b = Path.Combine(o, "schlecht.png"); File.Copy(a, b); }
        else { a = Pdf(o, "gut.pdf", 2); b = Pdf(o, "schlecht.pdf", 2); }
        var (w, d, _) = Auf(P, tool, tool == "schwaerzen" ? [b] : [a, b]);
        try
        {
            if (tool == "schwaerzen") w.PwAddBox(d, 0, 10, 10, 50, 50);
            var kopf = File.ReadAllBytes(b)[..(tool == "bilder" ? 20 : 60)]; File.WriteAllBytes(b, [.. kopf, .. new byte[300]]); w.Show(P); Settle(); Click(w, "pw-run-now"); T0829b.Until(() => !w.PwArbeitet, "fertig", 60000); Settle();
            Assert.Contains("schlecht", w.ProgramMessage(P)); Assert.DoesNotContain("gut.", w.ProgramMessage(P)); Assert.Empty(d.List("results"));
        }
        finally { Zu(w); }
    }

    // ---------- B3: Hinweise ----------

    /// <summary>PDF mit Lesezeichen, Anlage, Unterschriftsfeld und eigener Seitenzählung.</summary>
    static string Reich(string ordner, string name = "reich.pdf")
    {
        var f = Path.Combine(ordner, name); string S(string t) => $"<</Length {t.Length}>>\nstream\n{t}\nendstream";
        string[] o = ["<</Type/Catalog/Pages 2 0 R/Outlines 7 0 R/PageLabels<</Nums[0<</S/r>>]>>/Names<</EmbeddedFiles<</Names[(a.txt) 9 0 R]>>>>/AcroForm<</Fields[11 0 R]/SigFlags 3>>>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>",
            "<</Type/Page/Parent 2 0 R/Resources<<>>/Contents 5 0 R/Annots[11 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Contents 6 0 R>>", S("0 0 5 5 re f"), S("0 0 6 6 re f"), "<</First 8 0 R/Last 8 0 R/Count 1>>", "<</Title(Zwei)/Parent 7 0 R/Dest[4 0 R/Fit]>>",
            "<</Type/Filespec/F(a.txt)/EF<</F 10 0 R>>>>", "<</Type/EmbeddedFile/Length 2>>\nstream\nhi\nendstream", "<</Type/Annot/Subtype/Widget/FT/Sig/T(S)/Rect[0 0 0 0]/P 3 0 R/V 12 0 R>>", "<</Type/Sig/Filter/Adobe.PPKLite/ByteRange[0 1 2 3]/Contents<00>>>"];
        using var ms = new MemoryStream(); var lage = new List<long>(); void W(string s) => ms.Write(System.Text.Encoding.Latin1.GetBytes(s)); W("%PDF-1.7\n"); for (var i = 0; i < o.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{o[i]}\nendobj\n"); }
        var x = ms.Position; W($"xref\n0 {o.Length + 1}\n0000000000 65535 f \n"); foreach (var p in lage) W(p.ToString("0000000000") + " 00000 n \n"); W($"trailer\n<</Size {o.Length + 1}/Root 1 0 R>>\nstartxref\n{x}\n%%EOF\n"); File.WriteAllBytes(f, ms.ToArray()); return f;
    }

    [AvaloniaFact(DisplayName = "T-0829e2 B3: was eine PDF verliert oder behält, steht vor dem Ausführen im Fenster und danach in der Meldung – passend zum Werkzeug")]
    public void Verlusthinweise()
    {
        var o = Ordner(); var f = Reich(o); var (w, d, _) = Auf(P, "teilen", f);
        try
        {
            string Vorher() { w.Show(P); Settle(); T0829b.Until(() => w.TryFind<TextBlock>("pw-verlust") is not null, "Hinweis da", 20000); return Txt(w, "pw-verlust"); }
            string Lauf() { Click(w, "pw-run-now"); T0829b.Until(() => !w.PwArbeitet, "fertig", 60000); Settle(); return w.ProgramMessage(P); }
            d.Edit("x", x => x["ranges"] = "1"); var v = Vorher(); Assert.Contains("digitale Unterschrift", v); Assert.Contains("Lesezeichen auf fehlende Seiten", v); Assert.Contains("weiter enthalten", v); var n = Lauf(); Assert.Contains("digitale Unterschrift", n); Assert.Contains("weiter enthalten", n);
            d.Edit("x", x => x["tool"] = "stempel"); v = Vorher(); Assert.Contains("digitale Unterschrift", v); Assert.DoesNotContain("Lesezeichen", v); n = Lauf(); Assert.Contains("digitale Unterschrift", n); Assert.DoesNotContain("Lesezeichen", n);
            d.Edit("x", x => x["tool"] = "schwaerzen"); w.PwAddBox(d, 0, 10, 10, 50, 50); v = Vorher(); Assert.Contains(PdfBestand.SchwaerzHinweis, Txt(w, "pw-redact-hinweis")); Assert.DoesNotContain("weiter enthalten", v); n = Lauf();
            Assert.Contains("Formularfelder sind nicht mehr ausfüllbar, Lesezeichen und Anlagen sind entfernt.", n); Assert.Contains("Derselbe Text auf anderen Seiten bleibt stehen.", n); Assert.DoesNotContain("..", n);
            // eine gewöhnliche PDF: kein Hinweis
            w.ProgramNew(P, "zusammenfuegen"); d = w.ProgramActive(P)!; w.PwAddFiles(d, [Pdf(o, "a.pdf", 1), Pdf(o, "b.pdf", 1)]); w.Show(P); Settle(); n = Lauf(); Assert.Null(w.TryFind<TextBlock>("pw-verlust")); Assert.DoesNotContain("Nicht übernommen", n);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e2: „Verkleinern“ und jedes andere Werkzeug melden sich ohne doppelten Punkt")]
    public void Kein_doppelter_punkt()
    {
        var o = Ordner(); var (w, d, _) = Auf(P, "komprimieren", Pdf(o, "a.pdf", 1));
        try { foreach (var t in new[] { "komprimieren", "stempel", "seitenzahlen", "wasserzeichen", "metadaten" }) { d.Edit("x", x => x["tool"] = t); w.Show(P); Settle(); Click(w, "pw-run-now"); T0829b.Until(() => !w.PwArbeitet, "fertig", 60000); Assert.StartsWith("Fertig: ", w.ProgramMessage(P)); Assert.DoesNotContain("..", w.ProgramMessage(P)); } }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e2 B3: „Trendo PDF“ nennt nach Zusammenfügen, Auswählen und Teilen, was nicht übernommen wurde")]
    public void Trendo_pdf()
    {
        var o = Ordner(); var f = Reich(o); var (w, _, _) = Ui.Open();
        try
        {
            w.OpenPdf(f); w.Show("pdf"); Settle(); T0829b.Until(() => w.TryFind<Button>("pdf-select-go") is not null, "Trendo PDF offen", 20000);
            w.Find<TextBox>("pdf-select-spec").Text = "1"; w.Find<Button>("pdf-select-go").RaiseEvent(new(Button.ClickEvent)); Settle(); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("digitale Unterschrift") == true && t.Text.Contains("weiter enthalten"));
            w.Find<Button>("pdf-split-go").RaiseEvent(new(Button.ClickEvent)); Settle(); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("Dateien im Ordner") == true && t.Text.Contains("digitale Unterschrift"));
        }
        finally { w.Close(); }
    }

    // ---------- ausgeblendete Anmerkung ----------

    [AvaloniaTheory(DisplayName = "T-0829e2: Anmerkung auf einer ausgeblendeten Ebene kommt beim Schwärzen nicht ins Seitenbild, die sichtbare daneben schon")]
    [InlineData("/OC 8 0 R", "")] [InlineData("/OC<</Type/OCMD/OCGs 8 0 R>>", "")] [InlineData("", "/OC 8 0 R")]
    public void Versteckte_anmerkung(string anmerkung, string aussehen)
    {
        var o = Ordner(); var a = Path.Combine(o, "a.pdf"); string S(string t, string mehr = "") => $"<<{mehr}/Length {t.Length}>>\nstream\n{t}\nendstream"; const string Form = "/Type/XObject/Subtype/Form/BBox[0 0 60 30]";
        string[] obj = ["<</Type/Catalog/Pages 2 0 R/OCProperties<</OCGs[8 0 R]/D<</OFF[8 0 R]>>>>>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>", "<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 300]/Resources<<>>/Contents 9 0 R/Annots[4 0 R 5 0 R]>>",
            $"<</Type/Annot/Subtype/Square/F 4/Rect[40 200 100 230]{anmerkung}/AP<</N 6 0 R>>>>", "<</Type/Annot/Subtype/Square/F 4/Rect[160 200 220 230]/AP<</N 7 0 R>>>>", S("1 0 0 rg 0 0 60 30 re f", Form + aussehen), S("0 1 0 rg 0 0 60 30 re f", Form), "<</Type/OCG/Name(Geheim)>>", S("0 0 1 rg 10 10 20 20 re f")];
        using (var ms = new MemoryStream()) { var lage = new List<long>(); void W(string s) => ms.Write(System.Text.Encoding.Latin1.GetBytes(s)); W("%PDF-1.7\n"); for (var i = 0; i < obj.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{obj[i]}\nendobj\n"); } var x = ms.Position; W($"xref\n0 {obj.Length + 1}\n0000000000 65535 f \n"); foreach (var p in lage) W(p.ToString("0000000000") + " 00000 n \n"); W($"trailer\n<</Size {obj.Length + 1}/Root 1 0 R>>\nstartxref\n{x}\n%%EOF\n"); File.WriteAllBytes(a, ms.ToArray()); }
        var vorher = File.ReadAllBytes(a); var (w, d, _) = Auf(P, "schwaerzen", a);
        try
        {
            w.PwAddBox(d, 0, 200, 250, 50, 30); w.Show(P); Settle(); var f = Assert.Single(w.PwRun(d)); using var bild = PdfView.RenderSk(f, 0, 72); int rot = 0, gruen = 0, blau = 0;
            for (var y = 0; y < bild.Height; y++) for (var x = 0; x < bild.Width; x++) { var c = bild.GetPixel(x, y); if (c.Red > 150 && c.Green < 100 && c.Blue < 100) rot++; if (c.Green > 150 && c.Red < 100 && c.Blue < 100) gruen++; if (c.Blue > 150 && c.Red < 100 && c.Green < 100) blau++; }
            Assert.Equal(0, rot); Assert.True(gruen > 1500, $"{gruen}"); Assert.True(blau > 300, $"{blau}"); Assert.Equal(vorher, File.ReadAllBytes(a));
        }
        finally { Zu(w); }
    }

    // ---------- W2: PDFium hängt an einer anderen Datei ----------

    [AvaloniaFact(DisplayName = "T-0829e2 W2: hält PDFium eine Datei fest, bleiben „Trendo PDF“ und die PDF-Werkstatt bedienbar und sagen, worauf sie warten; danach erscheint die Seite von selbst")]
    public void Pdfium_besetzt()
    {
        var o = Ordner(); var a = Pdf(o, "a.pdf", 2); var b = Pdf(o, "b.pdf", 2); var geduld = PdfView.Geduld; var (w, d, _) = Auf(P, "ordnen", a); using var fest = new ManualResetEventSlim(); using var da = new ManualResetEventSlim();
        var halter = Task.Run(() => PdfView.MitSperre(() => { da.Set(); return fest.Wait(60000); }));
        try
        {
            Assert.True(da.Wait(20000)); PdfView.Geduld = TimeSpan.FromMilliseconds(150); var uhr = System.Diagnostics.Stopwatch.StartNew();
            w.OpenPdf(b); w.Show("pdf"); Settle(); w.Show(P); Settle(); Assert.Contains("wird noch gelesen", Assert.Throws<InvalidOperationException>(() => w.PwAddFiles(d, [b])).Message); Assert.Single(d.List("files")); Click(w, "prog-title"); w.Show("pdf"); Settle(); Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(15), $"{uhr.Elapsed}");
            Assert.Contains(w.GetVisualDescendants().OfType<Control>(), c => c.Name is "pdf-wartet" or "pdf-seite-wartet");
            fest.Set(); T0829b.Until(() => !w.GetVisualDescendants().OfType<Control>().Any(c => c.Name is "pdf-wartet" or "pdf-seite-wartet") && w.TryFind<Button>("pdf-select-go") is not null, "Seite erscheint", 30000);
            w.Show(P); w.PwAddFiles(d, [b]); T0829b.Until(() => d.List("pages").Count == 4, "Seiten beider Dateien da", 30000);
        }
        finally { fest.Set(); halter.Wait(20000); PdfView.Geduld = geduld; Zu(w); }
    }

    // ---------- schmale Fenster ----------

    [AvaloniaTheory(DisplayName = "T-0829e2: in schmalen Fenstern bleiben „Speichern“ und das Hauptmenü ganz sichtbar, in jedem Bedienstil")]
    [InlineData("trendo")] [InlineData("windows")] [InlineData("linux")]
    public void Schmal(string stil)
    {
        var w = T0829e.Fenster(stil, "dunkel", out var ende); MainWindow.ConNowOverride = () => Heute;
        try
        {
            foreach (var (key, tpl) in new[] { (V, "beispiel"), (P, "zusammenfuegen") })
                foreach (var b in new[] { 700, 560, 460 })
                {
                    w.ProgramNew(key, tpl); w.Show(key); Settle(); var d = w.ProgramActive(key)!; d.Edit("Neu", x => x["notizprobe"] = "x"); T0829e.Klein(w, key, b, 640);
                    var rahmen = V<Control>(w, key == V ? "con-work" : "pw-work"); var links = rahmen.TranslatePoint(default, w)!.Value.X; var rechts = links + rahmen.Bounds.Width + 14; var namen = stil == "linux" ? new[] { "prog-save", "prog-mainmenu" } : ["prog-save-now"]; if (stil == "linux") { links = V<Control>(w, "prog-headerbar").TranslatePoint(default, w)!.Value.X; rechts = links + b; } // die Kopfleiste reicht bis an den Fensterrand
                    foreach (var n in namen)
                    {
                        var c = w.GetVisualDescendants().OfType<Button>().FirstOrDefault(x => x.Name == n && x.IsEffectivelyVisible); Assert.True(c is not null, $"{stil}/{key}/{b}: {n} fehlt");
                        var p = c!.TranslatePoint(default, w)!.Value; Assert.True(p.X >= links - 14 && p.X + c.Bounds.Width <= rechts && c.Bounds.Width >= c.DesiredSize.Width - c.Margin.Left - c.Margin.Right - 1, $"{stil}/{key}/{b}: {n} liegt bei {p.X:0}–{p.X + c.Bounds.Width:0}, Fenster {links:0}–{rechts:0}");
                    }
                }
        }
        finally { Zu(w); ende(); }
    }
}
