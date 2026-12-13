using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using SkiaSharp;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0832 (B1): Schwärzen trifft genau die Stelle, die im Bild markiert wurde – gezeichnet mit PDFium und im Textauszug geprüft.</summary>
public class T0832PdfSchwaerzen_Ui
{
    /// <summary>Eine Seite: rotes Feld mit dem Wort GEHEIM, grünes Feld daneben, dazu blaues Feld – an festen Stellen im sichtbaren Teil.</summary>
    static string Seite(string ziel, string seite, string eltern, double x0, double y0)
    {
        var l = Encoding.Latin1; string N(double v) => v.ToString(CultureInfo.InvariantCulture);
        var inhalt = $"1 0 0 rg {N(x0 + 40)} {N(y0 + 250)} 90 30 re f 0 1 0 rg {N(x0 + 180)} {N(y0 + 250)} 60 30 re f 0 0 1 rg {N(x0 + 40)} {N(y0 + 60)} 60 30 re f BT 1 0 0 rg /F1 12 Tf {N(x0 + 45)} {N(y0 + 258)} Td (GEHEIM) Tj ET";
        string[] o = ["<</Type/Catalog/Pages 2 0 R>>", $"<</Type/Pages/Kids[3 0 R 5 0 R]/Count 2{eltern}>>", $"<</Type/Page/Parent 2 0 R/Contents 4 0 R/Resources<</Font<</F1 6 0 R>>>>{seite}>>",
            $"<</Length {inhalt.Length}>>\nstream\n{inhalt}\nendstream", $"<</Type/Page/Parent 2 0 R/Contents 7 0 R/Resources<</Font<</F1 6 0 R>>>>{seite}>>", "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>",
            $"<</Length 54>>\nstream\n{$"BT /F1 12 Tf {N(x0 + 45)} {N(y0 + 258)} Td (Seite zwei) Tj ET".PadRight(54)}\nendstream"];
        using var ms = new MemoryStream(); var lage = new List<long>(); void W(string s) => ms.Write(l.GetBytes(s));
        W("%PDF-1.7\n"); for (var i = 0; i < o.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{o[i]}\nendobj\n"); }
        var x = ms.Position; W($"xref\n0 {o.Length + 1}\n0000000000 65535 f \n"); foreach (var p in lage) W(p.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        W($"trailer\n<</Size {o.Length + 1}/Root 1 0 R>>\nstartxref\n{x}\n%%EOF\n"); File.WriteAllBytes(ziel, ms.ToArray()); return ziel;
    }

    /// <summary>Umgebendes Rechteck einer Farbe in Punkten der sichtbaren Seite (null = kommt nicht vor).</summary>
    static SKRect? Feld(SKBitmap b, int dpi, Func<SKColor, bool> farbe)
    {
        int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
        for (var y = 0; y < b.Height; y++) for (var x = 0; x < b.Width; x++) if (farbe(b.GetPixel(x, y))) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
        var k = 72f / dpi; return x1 < 0 ? null : new SKRect(x0 * k, y0 * k, (x1 + 1) * k, (y1 + 1) * k);
    }
    static bool Rot(SKColor c) => c.Red > 150 && c.Green < 110 && c.Blue < 110;
    static bool Gruen(SKColor c) => c.Green > 150 && c.Red < 110 && c.Blue < 110;
    static bool Blau(SKColor c) => c.Blue > 150 && c.Red < 110 && c.Green < 110;
    static bool Schwarz(SKColor c) => c.Red < 40 && c.Green < 40 && c.Blue < 40;

    static void Geprueft(string vorher, string nachher)
    {
        const int dpi = 72; using var a = PdfView.RenderSk(vorher, 0, dpi); using var b = PdfView.RenderSk(nachher, 0, dpi);
        Assert.Equal(a.Width, b.Width, 1.01); Assert.Equal(a.Height, b.Height, 1.01);
        var rot = Feld(a, dpi, Rot)!.Value; Assert.Null(Feld(b, dpi, Rot));
        var s = Feld(b, dpi, Schwarz)!.Value;
        Assert.True(s.Left <= rot.Left && s.Top <= rot.Top && s.Right >= rot.Right && s.Bottom >= rot.Bottom, $"Balken {s} deckt {rot} nicht");
        foreach (var f in new Func<SKColor, bool>[] { Gruen, Blau }) // der Rest bleibt, wo er war
        { var v = Feld(a, dpi, f)!.Value; var n = Feld(b, dpi, f)!.Value; Assert.Equal(v.MidX, n.MidX, 2f); Assert.Equal(v.MidY, n.MidY, 2f); }
        Assert.Contains("GEHEIM", PdfView.Text(vorher, 0)); Assert.DoesNotContain("GEHEIM", PdfView.Text(nachher, 0)); Assert.Equal("", PdfView.Text(nachher, 0).Trim());
        Assert.Contains("Seite zwei", PdfView.Text(nachher, 1)); Assert.Equal(PdfView.Sizes(vorher)[1], PdfView.Sizes(nachher)[1]);
        Assert.DoesNotContain("GEHEIM", Encoding.Latin1.GetString(File.ReadAllBytes(nachher)));
    }

    public static TheoryData<string, string, double, double> Lagen
    {
        get
        {
            var t = new TheoryData<string, string, double, double>();
            foreach (var d in new[] { "", "/Rotate 90", "/Rotate 180", "/Rotate 270", "/Rotate -90" })
            {
                t.Add("/MediaBox[0 0 300 400]" + d, "", 0, 0);
                t.Add("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]" + d, "", 100, 200);
                t.Add("/MediaBox[-50 30 250 430]" + d, "", -50, 30);
                t.Add("", "/MediaBox[0 0 600 800]/CropBox[100 200 400 600]" + d, 100, 200);
            }
            t.Add("/MediaBox[0 0 600 800]/CropBox[400 600 100 200]", "", 100, 200); // Ecken vertauscht
            t.Add("/MediaBox[0 0 300 400]/CropBox[-100 -100 900 900]", "", 0, 0); // größer als das Blatt
            t.Add("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/UserUnit 2", "", 100, 200);
            t.Add("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/UserUnit 2/Rotate 90", "", 100, 200);
            return t;
        }
    }

    [Theory(DisplayName = "B1: Balken trifft die markierte Stelle bei CropBox, Drehung, verschobenem Ursprung, geerbten Boxen und UserUnit")]
    [MemberData(nameof(Lagen))]
    public void Trifft(string seite, string eltern, double x, double y)
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0832-").FullName;
        try
        {
            var a = Seite(Path.Combine(dir, "a.pdf"), seite, eltern, x, y); var b = Path.Combine(dir, "b.pdf");
            using var bild = PdfView.RenderSk(a, 0, 72); var r = Feld(bild, 72, Rot)!.Value;
            PdfTools.Redact(a, b, [new RedactBox(0, r.Left - 2, r.Top - 2, r.Width + 4, r.Height + 4)], (p, dpi) => { using var m = PdfView.RenderSk(a, p, dpi); using var d = m.Encode(SKEncodedImageFormat.Png, 100); return d.ToArray(); });
            Geprueft(a, b);
        }
        finally { Directory.Delete(dir, true); }
    }

    [AvaloniaFact(DisplayName = "B1 UI: In der Werkstatt den Rahmen über die Stelle ziehen (Zuschnitt + Drehung) und ausführen – genau diese Stelle ist schwarz")]
    public void Von_Hand()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var a = Seite(Path.Combine(root, "Zuschnitt.pdf"), "/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/Rotate 90", "", 100, 200);
            using var bild = PdfView.RenderSk(a, 0, 72); var r = Feld(bild, 72, Rot)!.Value;
            var d = PdfWerkstatt_Ui.Open(w, "schwaerzen", a); var c = V<Canvas>(w, "pw-redact-canvas"); c.BringIntoView(); Settle();
            var k = c.Width / bild.Width;
            var from = c.TranslatePoint(new Point((r.Left - 4) * k, (r.Top - 4) * k), w)!.Value; var to = c.TranslatePoint(new Point((r.Right + 4) * k, (r.Bottom + 4) * k), w)!.Value;
            w.MouseDown(from, MouseButton.Left); for (var i = 1; i <= 6; i++) { w.MouseMove(from + (to - from) * (i / 6.0)); Settle(); } w.MouseUp(to, MouseButton.Left); Settle();
            Assert.Single(d.List("boxes")); PdfWerkstatt_Ui.Click(w, "pw-run-now");
            Geprueft(a, d.List("results").Select(x => x!["file"].AsText()!).Single());
        }
        finally { w.Close(); }
    }
}

/// <summary>T-0832 (B6): präparierte Dateien auf den Wegen der Programme.</summary>
public class T0832PdfWege_Ui
{
    /// <summary>Seitenbaum, der auf sich selbst zeigt – brachte PDFsharp (und damit Trendo) zum Absturz.</summary>
    static string Kreis(string ziel)
    {
        var l = Encoding.Latin1; string[] o = ["<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>", "<</Type/Pages/Parent 2 0 R/Kids[2 0 R]/Count 1>>"];
        using var ms = new MemoryStream(); var lage = new List<long>(); void W(string s) => ms.Write(l.GetBytes(s));
        W("%PDF-1.7\n"); for (var i = 0; i < o.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{o[i]}\nendobj\n"); }
        var x = ms.Position; W("xref\n0 4\n0000000000 65535 f \n"); foreach (var p in lage) W(p.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        W($"trailer\n<</Size 4/Root 1 0 R>>\nstartxref\n{x}\n%%EOF\n"); File.WriteAllBytes(ziel, ms.ToArray()); return ziel;
    }

    [AvaloniaFact(DisplayName = "B6 UI: Präparierte PDF wird in Trendo PDF, PDF-Werkstatt, Formulare und Verträgen verständlich abgelehnt – Trendo läuft weiter")]
    public void Praepariert()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var a = Kreis(Path.Combine(root, "Post.pdf")); var gut = PdfWerkstatt_Ui.TextPdf(Path.Combine(root, "gut.pdf"), "Guten Tag");
            w.OpenPdf(gut); w.Show("pdf"); w.OpenPdf(a); w.Show("pdf"); Settle();
            Assert.Null(w.PdfPath); Assert.Contains("Post.pdf", w.Find<TextBlock>("pdf-msg").Text); Assert.Contains("beschädigt", w.Find<TextBlock>("pdf-msg").Text);
            w.OpenPdf(gut); w.Show("pdf"); Settle(); Assert.Equal(1, w.PdfPages);
            Assert.True(w.OpenInOwnViewer(a)); w.OpenOfficeDoc(a); Assert.Null(w.PdfPath);

            foreach (var t in new[] { "zusammenfuegen", "teilen", "komprimieren", "wasserzeichen", "stempel", "seitenzahlen", "metadaten", "passwort", "ordnen" })
            {
                var d = PdfWerkstatt_Ui.Open(w, t, a, gut); d.Data["file"] = a;
                var e = Record.Exception(() => w.PwRun(d));
                Assert.True(t == "ordnen" || e is InvalidOperationException, $"{t}: {e}"); if (t != "ordnen" && t != "passwort") Assert.Contains("Post.pdf", e!.Message);
            }
            var f = w.ProgramNew(MainWindow.FoKey);
            Assert.Contains("Post.pdf", Assert.Throws<PdfNichtLesbarException>(() => w.FoOpen(f, a)).Message);
            w.Show("pdf"); Settle();
        }
        finally { w.Close(); }
    }
}
