using System.Globalization;
using System.Text;
using SkiaSharp;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0829e2 (W3, B3): mit PDFium gezeichnet geprüft – Stempel, Wasserzeichen, Seitenzahlen, Notizen und Unterschrift stehen auf gedrehten und zugeschnittenen Seiten
/// genau dort, wo sie auf einer schlichten Seite gleicher Größe stehen.</summary>
public class T0829e2PdfLage_Ui : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("trendo-t0829e2-").FullName;
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }
    string F(string n) => Path.Combine(_dir, n);

    /// <summary>Eine Seite mit einem schwachen blauen Feld; <paramref name="vorweg"/> steht ohne q/Q im Inhalt (verstellt die Zeichenlage wie bei manchen Scannern).</summary>
    static string Seite(string ziel, string seite, string vorweg = "", string eltern = "")
    {
        var inhalt = $"{vorweg} 0.7 0.7 1 rg 150 250 20 20 re f"; string[] o = ["<</Type/Catalog/Pages 2 0 R>>", $"<</Type/Pages/Kids[3 0 R]/Count 1{eltern}>>", $"<</Type/Page/Parent 2 0 R/Contents 4 0 R/Resources<<>>{seite}>>", $"<</Length {inhalt.Length}>>\nstream\n{inhalt}\nendstream"];
        using var ms = new MemoryStream(); var lage = new List<long>(); void W(string s) => ms.Write(Encoding.Latin1.GetBytes(s));
        W("%PDF-1.7\n"); for (var i = 0; i < o.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{o[i]}\nendobj\n"); }
        var x = ms.Position; W($"xref\n0 {o.Length + 1}\n0000000000 65535 f \n"); foreach (var p in lage) W(p.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        W($"trailer\n<</Size {o.Length + 1}/Root 1 0 R>>\nstartxref\n{x}\n%%EOF\n"); File.WriteAllBytes(ziel, ms.ToArray()); return ziel;
    }

    static bool Rot(SKColor c) => c.Red - c.Blue > 40 && c.Red - c.Green > 40;
    static bool Farbig(SKColor c) => Rot(c) || c.Red < 110 && c.Green < 110 && c.Blue < 110 || c.Red > 200 && c.Green > 190 && c.Blue < 200;
    static SKRectI Feld(SKBitmap b, Func<SKColor, bool> farbe)
    {
        int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
        for (var y = 0; y < b.Height; y++) for (var x = 0; x < b.Width; x++) if (farbe(b.GetPixel(x, y))) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
        Assert.True(x1 >= 0, "nichts gezeichnet"); return new(x0, y0, x1 + 1, y1 + 1);
    }
    static int Zahl(SKBitmap b, SKRectI r, Func<SKColor, bool> farbe) { var n = 0; for (var y = r.Top; y < r.Bottom; y++) for (var x = r.Left; x < r.Right; x++) if (farbe(b.GetPixel(x, y))) n++; return n; }

    static string Bild(string f) { using var b = new SKBitmap(60, 30); b.Erase(SKColors.Red); using (var c = new SKCanvas(b)) c.DrawRect(0, 0, 20, 10, new SKPaint { Color = SKColors.Black }); using var d = b.Encode(SKEncodedImageFormat.Png, 100); using var s = File.Create(f); d.SaveTo(s); return f; }

    [Theory(DisplayName = "W3: Stempel, Wasserzeichen, Seitenzahl, Markierung, Notiz und Unterschrift sitzen auf jeder Seite wie auf einer schlichten gleicher Größe")]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 90", "", "", 400, 300)]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 180", "", "", 300, 400)]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 270", "", "", 400, 300)]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]", "", "", 300, 400)]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/Rotate 90", "", "", 400, 300)]
    [InlineData("/MediaBox[-50 30 250 430]/Rotate -90", "", "", 400, 300)]
    [InlineData("", "", "/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/Rotate 270", 400, 300)]
    [InlineData("/MediaBox[0 0 300 400]", "0.24 0 0 -0.24 0 400 cm", "", 300, 400)]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 90", "0.24 0 0 -0.24 0 400 cm", "", 400, 300)]
    public void Lage(string seite, string vorweg, string eltern, int b, int h)
    {
        var a = Seite(F("a.pdf"), seite, vorweg, eltern); var s = Seite(F("s.pdf"), $"/MediaBox[0 0 {b} {h}]"); var bild = Bild(F("u.png")); var tag = new DateTime(2026, 11, 15);
        foreach (var (name, tu) in new (string, Action<string, string>)[]
        {
            ("stempel", (i, o) => PdfTools.Stamp(i, o, "Geprüft", "oben-rechts", date: tag)), ("wasserzeichen", (i, o) => PdfTools.Watermark(i, o, "ENTWURF", 1)), ("seitenzahl", (i, o) => PdfTools.PageNumbers(i, o, "Seite {n} von {N}", "unten-links")),
            ("markierung", (i, o) => PdfTools.AddMark(i, o, 0, PdfTools.Mark.Highlight, 20, 60, 120, 14)), ("unterschrift", (i, o) => PdfTools.AddImage(i, o, 0, bild, 200, 40, 60)),
        })
        {
            var (va, vs) = (F($"{name}-a.pdf"), F($"{name}-s.pdf")); tu(a, va); tu(s, vs);
            Assert.Equal(PdfView.Sizes(a), PdfView.Sizes(va)); using var ist = PdfView.RenderSk(va, 0, 144); using var soll = PdfView.RenderSk(vs, 0, 144); Assert.Equal((soll.Width, soll.Height), (ist.Width, ist.Height));
            var (fi, fs) = (Feld(ist, Farbig), Feld(soll, Farbig));
            Assert.True(Math.Abs(fi.Left - fs.Left) <= 3 && Math.Abs(fi.Top - fs.Top) <= 3 && Math.Abs(fi.Right - fs.Right) <= 3 && Math.Abs(fi.Bottom - fs.Bottom) <= 3, $"{name}: {fi} statt {fs}");
            // gleiche Richtung, nicht nur gleicher Kasten: oberes linkes Viertel gleich stark gefüllt
            var q = new SKRectI(fs.Left, fs.Top, fs.MidX, fs.MidY); Assert.Equal(Zahl(soll, q, Farbig) / (double)(q.Width * q.Height), Zahl(ist, q, Farbig) / (double)(q.Width * q.Height), 0.15);
        }
        // Notiz: PDFium zeichnet Freitext ohne eigenes Bild nicht zwingend – die Lage steht im Rechteck
        PdfTools.AddNote(a, F("n.pdf"), 0, 30, h - 50, "Bitte prüfen"); Assert.Equal("FreeText", PdfTools.Annotations(F("n.pdf"), 0)[^1].Kind);
    }

    [Theory(DisplayName = "T-0829e4: Formularfelder liegen auf gedrehten und zugeschnittenen Seiten wie auf einer schlichten gleicher Größe – gelesen, ausgefüllt und geglättet, Text aufrecht")]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 90", "", 400, 300)]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 180", "", 300, 400)]
    [InlineData("/MediaBox[0 0 300 400]/Rotate 270", "", 400, 300)]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]", "", 300, 400)]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/Rotate 90", "", 400, 300)]
    [InlineData("", "/MediaBox[-50 30 250 430]/Rotate 270", 400, 300)]
    public void Feldlage(string seite, string eltern, int b, int h)
    {
        FormFieldSpec[] felder = [new("name", "text", 0, 30, 40, 160, 24), new("ja", "haken", 0, 220, 90, 24, 18)]; var w = new Dictionary<string, string> { ["name"] = "Anna LANG", ["ja"] = "ja" };
        SKBitmap Glatt(string n, string s, string e)
        {
            var a = Seite(F(n + ".pdf"), s, "", e); PdfFormular.AddFields(a, F(n + "-f.pdf"), felder);
            Assert.Equal([(30d, 40d, 160d, 24d), (220d, 90d, 24d, 18d)], PdfFormular.Fields(F(n + "-f.pdf")).Select(x => (x.X, x.YTop, x.W, x.H)));
            PdfFormular.Fill(F(n + "-f.pdf"), F(n + "-g.pdf"), w, flatten: true); PdfFormular.Fill(F(n + "-f.pdf"), F(n + "-o.pdf"), w); return PdfView.RenderSk(F(n + "-g.pdf"), 0, 144);
        }
        using var ist = Glatt("a", seite, eltern); using var offen = PdfView.RenderSk(F("a-o.pdf"), 0, 144); using var soll = Glatt("s", $"/MediaBox[0 0 {b} {h}]", ""); Assert.Equal((soll.Width, soll.Height), (ist.Width, ist.Height));
        static bool Dunkel(SKColor c) => c.Red < 120 && c.Green < 120 && c.Blue < 150;
        foreach (var (x, y, bb, hh) in new[] { (30, 40, 160, 24), (220, 90, 24, 18) })
        {
            SKRectI Kasten(SKBitmap m) { int x0 = 9999, y0 = 9999, x1 = -1, y1 = -1; for (var yy = y * 2; yy < (y + hh) * 2; yy++) for (var xx = x * 2; xx < (x + bb) * 2; xx++) if (Dunkel(m.GetPixel(xx, yy))) { x0 = Math.Min(x0, xx); y0 = Math.Min(y0, yy); x1 = Math.Max(x1, xx); y1 = Math.Max(y1, yy); } Assert.True(x1 > 0, $"Feld {x}/{y} leer"); return new(x0, y0, x1, y1); }
            var (fi, fs) = (Kasten(ist), Kasten(soll)); Assert.True(fi.Width > fi.Height, $"Text liegt quer: {fi}");
            Assert.True(Math.Abs(fi.Left - fs.Left) <= 8 && Math.Abs(fi.Top - fs.Top) <= 10 && Math.Abs(fi.Bottom - fs.Bottom) <= 10, $"{fi} statt {fs}"); var fo = Kasten(offen); Assert.True(fo.Width > fo.Height, $"ungeglättet quer: {fo}");
        }
        Assert.Equal(Zahl(soll, new(0, 0, soll.Width, soll.Height), Dunkel) / 1000.0, Zahl(ist, new(0, 0, ist.Width, ist.Height), Dunkel) / 1000.0, 0.5); // nichts daneben
    }

    [Theory(DisplayName = "W3: „VERTRAULICH“ steht auf A4, A5 und A3, hoch und quer, ganz auf der Seite – auch bei zu groß gewählter Schrift")]
    [InlineData(595, 842, 0, -45)] [InlineData(842, 595, 0, -45)] [InlineData(420, 595, 0, -45)] [InlineData(842, 1191, 0, -45)] [InlineData(595, 842, 200, -45)] [InlineData(595, 842, 0, 0)] [InlineData(595, 842, 0, 90)] [InlineData(595, 842, 120, 30)]
    public void Ganz(int b, int h, double groesse, double winkel)
    {
        var a = Seite(F("a.pdf"), $"/MediaBox[0 0 {b} {h}]"); PdfTools.Watermark(a, F("w.pdf"), "VERTRAULICH", 1, groesse, winkel); using var m = PdfView.RenderSk(F("w.pdf"), 0, 72); var f = Feld(m, Rot);
        Assert.True(f.Left >= 5 && f.Top >= 5 && f.Right <= b - 5 && f.Bottom <= h - 5, $"{f} auf {b}×{h}"); Assert.True(f.Width > b * 0.5 || f.Height > h * 0.5, $"zu klein: {f}"); Assert.Equal(b / 2.0, (f.Left + f.Right) / 2.0, b * 0.04); Assert.Equal(h / 2.0, (f.Top + f.Bottom) / 2.0, h * 0.04);
    }

    [Fact(DisplayName = "B3: Formularfelder und Werte bleiben nach dem Herauslösen einer Seite sichtbar")]
    public void Felder_bleiben_sichtbar()
    {
        var a = PdfWerkstatt_Ui.TextPdf(F("a.pdf"), "Antrag", "zweite"); var b = F("b.pdf"); var c = F("c.pdf"); var z = F("z.pdf");
        PdfFormular.AddFields(a, b, [new FormFieldSpec("name", "text", 0, 60, 200, 200, 24), new FormFieldSpec("ja", "haken", 0, 60, 260, 18, 18)]);
        PdfFormular.Fill(b, c, new Dictionary<string, string> { ["name"] = "SICHTBAR", ["ja"] = "ja" }); PdfTools.SelectPages(c, "1", z);
        using var v = PdfView.RenderSk(c, 0, 72); using var n = PdfView.RenderSk(z, 0, 72);
        int Dunkel(SKBitmap m, int y0, int y1) { var k = 0; for (var y = y0; y < y1; y++) for (var x = 55; x < 270; x++) { var p = m.GetPixel(x, y); if (p.Red + p.Green + p.Blue < 300) k++; } return k; }
        Assert.True(Dunkel(v, 195, 230) > 20); Assert.Equal(Dunkel(v, 195, 230), Dunkel(n, 195, 230)); Assert.Equal(Dunkel(v, 255, 285), Dunkel(n, 255, 285));
        Assert.Equal(["name=SICHTBAR", "ja=ja"], PdfFormular.Fields(z).Select(x => $"{x.Name}={x.Value}")); PdfFormular.Fill(z, F("y.pdf"), new Dictionary<string, string> { ["name"] = "NEU" }); Assert.Equal("NEU", PdfFormular.Fields(F("y.pdf"))[0].Value);
    }
}
