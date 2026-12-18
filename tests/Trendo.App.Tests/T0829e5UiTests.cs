using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.BueroAusbau_Ui;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829e5: alte kurze Feldnamen gehen nie still verloren, Festschreiben behält Zeilen, Ausrichtung und Schrift, enge Kopfzeile mit Knopfleiste und Reitern.</summary>
[Collection("Claude")]
public class T0829e5_Ui
{
    const string K = MainWindow.FoKey;

    internal static string Roh(string ziel, params string[] o)
    {
        using var ms = new MemoryStream(); var lage = new List<long>(); void W(string s) => ms.Write(Encoding.Latin1.GetBytes(s));
        W("%PDF-1.7\n"); for (var i = 0; i < o.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{o[i]}\nendobj\n"); }
        var x = ms.Position; W($"xref\n0 {o.Length + 1}\n0000000000 65535 f \n"); foreach (var p in lage) W(p.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        W($"trailer\n<</Size {o.Length + 1}/Root 1 0 R>>\nstartxref\n{x}\n%%EOF\n"); File.WriteAllBytes(ziel, ms.ToArray()); return ziel;
    }
    /// <summary>kunde.ort, firma.ort, kunde.plz; mit <paramref name="einzeln"/> außerdem ein Feld „ort“ ohne Gruppe (und dann kein firma.ort).</summary>
    internal static string Nest(string ziel, bool einzeln = false, string vorbelegt = "") => Roh(ziel,
        $"<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[4 0 R {(einzeln ? "8 0 R" : "5 0 R")}]/DA(/F1 12 Tf 0 g)/DR<</Font<</F1 9 0 R>>>>>>>>", "<</Type/Pages/Kids[3 0 R]/Count 1/MediaBox[0 0 595 842]>>",
        $"<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[6 0 R 7 0 R 8 0 R]>>", "<</T(kunde)/Kids[6 0 R 7 0 R]>>", "<</T(firma)/Kids[8 0 R]>>",
        $"<</Type/Annot/Subtype/Widget/Parent 4 0 R/T(ort)/FT/Tx{(vorbelegt.Length > 0 ? $"/V({vorbelegt})" : "")}/P 3 0 R/Rect[72 600 200 620]>>", "<</Type/Annot/Subtype/Widget/Parent 4 0 R/T(plz)/FT/Tx/P 3 0 R/Rect[72 560 200 580]>>",
        $"<</Type/Annot/Subtype/Widget{(einzeln ? "" : "/Parent 5 0 R")}/T(ort)/FT/Tx/V({(vorbelegt.Length > 0 ? vorbelegt : "Vorher")})/P 3 0 R/Rect[72 520 200 540]>>", "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>");

    internal static (MainWindow W, ProgramDocument D) Alt(string pdf, JsonObject werte)
    {
        var (w, _, root) = Ui.Open(knopfleiste: false); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Einfach);
        var t = Path.Combine(root, "alt.tdoc"); new ProgramDocument("STUDIO-FORMS-01", "Alt", new JsonObject { ["file"] = pdf, ["values"] = werte, ["overlays"] = new JsonArray(), ["page"] = 0 }).Save(t);
        w.ProgramOpen(K, t); w.Show(K); Settle(); return (w, w.ProgramActive(K)!);
    }
    internal static string Hinweis(MainWindow w) => string.Join("\n", V<Border>(w, "fo-namen").GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
    internal static Dictionary<string, string> Werte(string f) => PdfFormular.Fields(f).ToDictionary(x => x.Name, x => x.Value);

    [AvaloniaFact(DisplayName = "T-0829e5: ein altes Dokument mit mehrdeutigem kurzen Feldnamen meldet den Wert und die möglichen Felder beim Öffnen und beim Speichern; ein Klick trägt ihn ein")]
    public void Mehrdeutig()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e5-").FullName; var (w, d) = Alt(Nest(Path.Combine(o, "nest.pdf")), new() { ["ort"] = "Ulm", ["plz"] = "89073" });
        try
        {
            foreach (var t in new[] { "ort", "Ulm", "kunde.ort", "firma.ort" }) Assert.Contains(t, Hinweis(w)); Assert.DoesNotContain("89073", Hinweis(w)); Bild(w, "formular"); // eindeutig: steht im Feld
            var f = w.FoSave(d, false); foreach (var t in new[] { "ort", "Ulm", "kunde.ort", "firma.ort" }) Assert.Contains(t, w.ProgramMessage(K)); Assert.Equal("89073", Werte(f)["kunde.plz"]); Assert.Equal("", Werte(f)["kunde.ort"]);
            w.Show(K); Settle(); Click(w, "fo-namen-ja"); Settle(); Assert.DoesNotContain(w.GetVisualDescendants().OfType<Border>(), b => b.Name == "fo-namen" && b.IsEffectivelyVisible);
            f = w.FoSave(d, true); Assert.DoesNotContain("nicht eingetragen", w.ProgramMessage(K)); f = w.FoSave(d, false); Assert.Equal(("Ulm", "Ulm", "89073"), (Werte(f)["kunde.ort"], Werte(f)["firma.ort"], Werte(f)["kunde.plz"]));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e5: gibt es „ort“ und „kunde.ort“, meldet ein altes Dokument, dass der Wert nur noch in „ort“ steht; „So lassen“ beendet den Hinweis, ein neues Dokument meldet nichts")]
    public void Nur_eines()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e5-").FullName; var pdf = Nest(Path.Combine(o, "nest.pdf"), true); var (w, d) = Alt(pdf, new() { ["ort"] = "Ulm" });
        try
        {
            foreach (var t in new[] { "Ulm", "kunde.ort", "nur" }) Assert.Contains(t, Hinweis(w)); var f = w.FoSave(d, false); Assert.Contains("kunde.ort", w.ProgramMessage(K)); Assert.Contains("Ulm", w.ProgramMessage(K)); Assert.Equal(("Ulm", ""), (Werte(f)["ort"], Werte(f)["kunde.ort"]));
            w.Show(K); Settle(); Click(w, "fo-namen-nein"); Settle(); w.FoSave(d, false); Assert.DoesNotContain("kunde.ort", w.ProgramMessage(K)); Assert.Equal("Ulm", d.Data["values"]!["ort"]!.ToString());
            var neu = w.ProgramNew(K, "oeffnen"); w.FoOpen(neu, pdf); w.FoSetValue(neu, "ort", "Bonn"); w.Show(K); Settle(); Assert.DoesNotContain(w.GetVisualDescendants().OfType<Border>(), b => b.Name == "fo-namen" && b.IsEffectivelyVisible);
            w.FoSave(neu, false); Assert.DoesNotContain("kunde.ort", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e5: eine alte Notsicherung aus „Trendo PDF“ mit kurzen Feldnamen füllt eindeutige Felder und meldet den Rest, kein Feld wird still leer")]
    public void Notsicherung()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e5-").FullName; var pdf = Path.GetFullPath(Nest(Path.Combine(o, "nest.pdf"))); var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000;
        try
        {
            w.PdfFormLink.Apply(new JsonObject { ["id"] = pdf, ["feld:ort"] = "Ulm", ["feld:plz"] = "89073" }); w.Show("pdf"); Until(() => w.GetVisualDescendants().OfType<TextBox>().Any(t => t.Name == "pdf-field-kunde.plz"), "Formular"); Settle();
            Assert.Equal("89073", V<TextBox>(w, "pdf-field-kunde.plz").Text); Assert.Equal("Vorher", V<TextBox>(w, "pdf-field-firma.ort").Text); // Wert der Datei, nicht leer
            var h = V<TextBlock>(w, "pdf-form-hinweis").Text!; foreach (var t in new[] { "Ulm", "kunde.ort", "firma.ort" }) Assert.Contains(t, h); Bild(w, "pdf");
        }
        finally { w.Close(); }
    }
    internal static void Until(Func<bool> b, string was) { for (var i = 0; i < 400 && !b(); i++) { Settle(); Thread.Sleep(10); } Assert.True(b(), was); }

    // ---------- Festschreiben ----------
    static string Feldseite(string ziel, string seite, string rect, string feld, string schrift) => Roh(ziel, $"<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[4 0 R]/DR<</Font<</F1 5 0 R>>>>>>>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>",
        $"<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[4 0 R]{seite}>>", $"<</Type/Annot/Subtype/Widget/T(t)/FT/Tx/DA(/F1 12 Tf 0 g)/P 3 0 R/Rect[{rect}]{feld}>>", $"<</Type/Font/Subtype/Type1/BaseFont/{schrift}>>");
    static SKRectI Schwarz(SKBitmap m) { int x0 = 9999, y0 = 9999, x1 = -1, y1 = -1; for (var y = 0; y < m.Height; y++) for (var x = 0; x < m.Width; x++) if (m.GetPixel(x, y).Red < 120) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); } Assert.True(x1 > 0, "leer"); return new(x0, y0, x1, y1); }

    [Theory(DisplayName = "T-0829e5: Festschreiben behält mehrere Zeilen mit Umbruch, Ausrichtung und Schriftart des Felds – gedreht wie ungedreht")]
    [InlineData("/MediaBox[0 0 300 400]", "50 200 250 300")]
    [InlineData("/MediaBox[0 0 400 300]/Rotate 90", "100 50 200 250")]
    public void Festschreiben(string seite, string rect)
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e5-").FullName; var n = 0; // Feld angezeigt: x 50–250, y 100–200
        SKBitmap M(string wert, string feld, string schrift = "Helvetica") { var a = Path.Combine(o, $"{n++}.pdf"); Feldseite(a, seite, rect, feld, schrift); PdfFormular.Fill(a, a + ".g.pdf", new Dictionary<string, string> { ["t"] = wert }, flatten: true); if (Ablage is { } b) { using var s = File.Create(Path.Combine(b, $"fest_{(seite.Contains("90") ? "gedreht" : "gerade")}_{n}.png")); using var gross = PdfView.RenderSk(a + ".g.pdf", 0, 144); using var d = gross.Encode(SKEncodedImageFormat.Png, 90); d.SaveTo(s); } return PdfView.RenderSk(a + ".g.pdf", 0, 72); }
        using var eine = M("Hof", ""); using var zwei = M("Hof\nHof\nHof", "/Ff 4096"); using var lang = M(string.Join(" ", Enumerable.Repeat("Wort", 24)), "/Ff 4096"); using var mitte = M("Hof", "/Q 1"); using var rechts = M("Hof", "/Q 2"); using var cour = M("iiiiiiiiii", "", "Courier"); using var helv = M("iiiiiiiiii", "");
        SKRectI e = Schwarz(eine), z = Schwarz(zwei), l = Schwarz(lang), m = Schwarz(mitte), r = Schwarz(rechts);
        Assert.Equal((300, 400), (eine.Width, eine.Height)); Assert.InRange(e.Left, 50, 56); Assert.True(z.Height > e.Height * 3, $"{z} / {e}"); Assert.InRange(z.Top, 100, 110); Assert.InRange(l.Right, 180, 250); Assert.True(l.Height > 30 && l.Bottom <= 200, $"{l}");
        Assert.Equal(150, m.MidX, 4.0); Assert.InRange(r.Right, 244, 251); Assert.True(Schwarz(cour).Width > Schwarz(helv).Width * 1.8, "Schriftart verloren");
    }

    // ---------- Kopfzeile ----------
    /// <summary>Mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER werden Bilder zum Ansehen abgelegt (nie im Repo).</summary>
    static string? Ablage => Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") == "1" && Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is { Length: > 0 } o ? o : null;
    static void Bild(MainWindow w, string name) { if (Ablage is { } o) { Settle(); w.CaptureRenderedFrame()?.Save(Path.Combine(o, name + ".png"), new PngBitmapEncoderOptions()); } }
    static Grid Zeile(MainWindow w) => w.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "prog-title" && t.IsEffectivelyVisible).GetVisualAncestors().OfType<Grid>().First();
    static string Lage(Grid z) => string.Join(", ", z.Children.Where(c => c.IsVisible).Select(c => $"{c.GetType().Name} {c.Name} r{Grid.GetRow(c)} {c.Bounds.Width:0}x{c.Bounds.Height:0}"));
    static Rect Wo(MainWindow w, Control c) => new(c.TranslatePoint(default, w)!.Value, c.TranslatePoint(new(c.Bounds.Width, c.Bounds.Height), w)!.Value); // große Fenster sind skaliert

    [AvaloniaTheory(DisplayName = "T-0829e5 Kopfzeile: auch im engen Fenster ist jeder Knopf ganz zu sehen, mit und ohne Knopfleiste; die Höhe springt nach dem ersten Zeichnen nicht; Reiter stehen oben, sobald dort Platz ist")]
    [InlineData(false, "quellen-programm")] [InlineData(true, "quellen-programm")] [InlineData(false, K)] [InlineData(true, K)]
    public void Kopf(bool leiste, string key)
    {
        var (w, _, root) = Ui.Open(knopfleiste: leiste); Directory.CreateDirectory(root); w.Height = 900; w.ProgramSetLevel(UserLevel.Profi); var fehler = new List<string>(); int reiterOben = 0, menuOben = 0, menuDrin = 0;
        try
        {
            for (var n = 1; n <= 4; n++)
            {
                w.ProgramNew(key, "beispiel"); w.Width = 1900; w.Show(key); Settle(); if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(key); Settle(); }
                foreach (var b in new[] { 1900, 1700, 1500, 1300, 1200, 1100, 960, -1100, -950, -800, -700, -600, 1500 }) // negativ: verkleinertes Programmfenster
                {
                    w.Width = b < 0 ? 1600 : b; Settle(); var pw = w.Windows.Active!; if (b < 0) w.Windows.ResizeEdge(pw.Id, "R", -b - pw.W, 0); else if (!pw.Maximized) w.Windows.ToggleMaximize(pw.Id); w.Show(key); Settle(); w.Show(key); w.UpdateLayout(); var z = Zeile(w); var hoch = z.Bounds.Height; var vorher = Lage(z); Settle(); w.UpdateLayout(); Settle(); z = Zeile(w); var kopf = z.GetVisualAncestors().OfType<Border>().First(x => x.Name == "prog-band"); var rand = Wo(w, kopf); var wer = $"{key} {n} Dok. {b} ({rand.Width:0})";
                    if (Math.Abs(hoch - z.Bounds.Height) > 4 && /* eine zweizeilige Meldung, die gleich neben die Menüs rückt, macht 3 px aus */ !z.Children.OfType<SelectableTextBlock>().Any()) fehler.Add($"{wer}: Höhe {hoch:0} → {z.Bounds.Height:0} | {vorher} | {Lage(z)}");
                    foreach (var k in kopf.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && (c is Button && c.Name is { Length: > 0 } || c is MenuItem { Name: not null })))
                    { var r = Wo(w, k); if (r.Right > rand.Right + 1 || r.Left < rand.Left - 1 || k.Bounds.Width + 1 < k.DesiredSize.Width - k.Margin.Left - k.Margin.Right) fehler.Add($"{wer}: {k.Name} {r.Left:0}–{r.Right:0} von {rand.Left:0}–{rand.Right:0} | {z.Bounds.Width:0}: {Lage(z)} | {string.Join(" ", z.GetVisualDescendants().OfType<MenuItem>().Where(x => x.IsVisible).Select(x => $"{x.Name} {x.Bounds.Width:0}"))}"); }
                    if (key != K && n == 2) Bild(w, $"kopf_{(leiste ? "leiste" : "ohne")}_{b}");
                    var titel = z.Children.OfType<TextBox>().Single(); var menu = kopf.GetVisualDescendants().OfType<Menu>().FirstOrDefault(); if (leiste && menu is not null) { if (Wo(w, menu).Bottom <= Wo(w, titel).Top + 4) menuOben++; else menuDrin++; }
                    if (n is 2 or 3 && kopf.GetVisualDescendants().OfType<Panel>().FirstOrDefault(p => p.Name == "prog-tabs") is { } reiter)
                    {
                        var aktion = kopf.GetVisualDescendants().OfType<Control>().First(c => c.Name is "prog-head-actions" or "prog-save-state"); bool tief = Wo(w, aktion).Top > Wo(w, titel).Bottom - 2, oben = Wo(w, reiter).Top < Wo(w, titel).Bottom - 2; if (tief && oben) reiterOben++;
                        if (tief && !oben && menu is not null && Wo(w, titel).Right + (10 + reiter.DesiredSize.Width + 40) * rand.Width / kopf.Bounds.Width < rand.Right && titel.Bounds.Width >= 165) fehler.Add($"{wer}: oben ist Platz, die Reiter stehen trotzdem unten");
                    }
                }
            }
            Assert.True(fehler.Count == 0, $"{fehler.Count}:\n" + string.Join("\n", fehler.Take(40))); if (leiste) Assert.True(menuOben > 0 && menuDrin > 0, $"oben {menuOben}, in der Zeile {menuDrin}");
        }
        finally { w.Close(); }
    }
}
