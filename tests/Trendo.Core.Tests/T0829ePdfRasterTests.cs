using System.Text.Json.Nodes;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829e: Rechenregeln des Seitenrasters der PDF-Werkstatt.</summary>
public class T0829ePdfRasterTests
{
    [Fact(DisplayName = "T-0829e Raster: gespeicherte Seiten lesen und schreiben; unsinnige Einträge fallen weg, die Anzahl ist begrenzt")]
    public void Lesen()
    {
        var s = new List<RasterSeite> { new(0, 2, 90), new(1, 0, 0) }; Assert.Equal(s, PdfRaster.Lesen(PdfRaster.Json(s), 2));
        Assert.Equal([new RasterSeite(0, 1, 270), new RasterSeite(0, 3, 90)], PdfRaster.Lesen(JsonNode.Parse("""[{"f":0,"p":1,"r":-90},{"f":5,"p":0},{"f":-1,"p":0},{"f":0,"p":-3},{"f":"x","p":1},7,null,{"f":0,"p":3.0,"r":460},{"f":1e300,"p":1}]"""), 1));
        Assert.Empty(PdfRaster.Lesen(null, 3)); Assert.Empty(PdfRaster.Lesen(JsonNode.Parse("\"x\""), 3));
        Assert.Equal(PdfRaster.MaxSeiten, PdfRaster.Lesen(PdfRaster.Json(Enumerable.Range(0, PdfRaster.MaxSeiten + 50).Select(i => new RasterSeite(0, i, 0))), 1).Count);
    }

    [Fact(DisplayName = "T-0829e Raster: unverändert nur, wenn alle Seiten ungedreht in alter Folge stehen")]
    public void Unveraendert()
    {
        List<RasterSeite> a = [new(0, 0, 0), new(0, 1, 0)]; Assert.True(PdfRaster.Unveraendert(a, 2)); Assert.False(PdfRaster.Unveraendert(a, 3));
        Assert.False(PdfRaster.Unveraendert([a[1], a[0]], 2)); Assert.False(PdfRaster.Unveraendert([a[0], a[1] with { Dreh = 90 }], 2));
    }

    [Fact(DisplayName = "T-0829e Raster: Dateien umstellen oder entfernen verliert keine Drehung und keine Löschung")]
    public void Dateien()
    {
        List<RasterSeite> s = [new(0, 1, 90), new(1, 0, 0), new(0, 0, 0), new(2, 4, 180)];
        Assert.Equal([new(0, 0, 0), new(1, 1, 90), new(1, 0, 0), new(2, 4, 180)], PdfRaster.DateienNeu(s, [1, 0, 2], true));
        Assert.Equal([new(0, 1, 90), new(0, 0, 0), new(1, 4, 180)], PdfRaster.DateienNeu(s, [0, -1, 1], false));
    }

    [Theory(DisplayName = "T-0829e Teilen im Raster: Schnitt setzen und wieder entfernen")]
    [InlineData("1-z", 6, 3, "1-3; 4-z")]
    [InlineData("1-3; 4-z", 6, 3, "1-z")]
    [InlineData("1-3; 4-z", 6, 5, "1-3; 4-5; z")]
    [InlineData("1-3; 4-z", 6, 1, "1; 2-3; 4-z")]
    [InlineData("1,5", 6, 2, "1-2; 3-z")]
    [InlineData("quatsch", 6, 2, "1-2; 3-z")]
    [InlineData("", 2, 1, "1; z")]
    [InlineData("99999999999999", 6, 2, "1-2; 3-z")]
    public void Schnitt(string vorher, int n, int nach, string soll)
    {
        var s = PdfRaster.Schnitt(vorher, n, nach); Assert.Equal(soll, s); var t = PdfRaster.Teile(s, n); Assert.DoesNotContain(-1, t); Assert.Equal(t.Order(), t);
    }

    [Fact(DisplayName = "T-0829e Teilen im Raster: je Seite der richtige Teil, ausgelassene Seiten −1, Unverständliches wird gemeldet")]
    public void Teile()
    {
        Assert.Equal([0, 0, -1, 1, -1], PdfRaster.Teile("1-2; 4", 5)); Assert.Throws<ArgumentException>(() => PdfRaster.Teile("1-9", 5)); Assert.Throws<ArgumentException>(() => PdfRaster.Teile(" ; ", 5));
        Assert.Throws<ArgumentException>(() => PdfRaster.Schnitt("1-z", 5, 5)); Assert.Throws<ArgumentException>(() => PdfRaster.Schnitt("1-z", 5, 0));
    }

    [Fact(DisplayName = "T-0829e Raster verschieben: einzeln und mehrere zusammen, vor und hinter das Ziel, nichts geht verloren")]
    public void Verschieben()
    {
        Assert.Equal([3, 0, 1, 2], PdfRaster.Verschieben(4, [3], 3, 0).Folge); Assert.Equal([1, 2, 3, 0], PdfRaster.Verschieben(4, [0], 0, 3).Folge);
        var (f, e) = PdfRaster.Verschieben(6, [0, 2], 0, 4); Assert.Equal([1, 3, 4, 0, 2, 5], f); Assert.Equal(3, e);
        Assert.Equal(-1, PdfRaster.Verschieben(4, [1, 2], 1, 2).Erste); Assert.Equal(-1, PdfRaster.Verschieben(4, [], 1, 2).Erste);
        var r = new Random(5); for (var i = 0; i < 500; i++) { var n = r.Next(2, 30); var was = Enumerable.Range(0, n).Where(_ => r.Next(3) == 0).ToList(); var von = was.Count > 0 ? was[r.Next(was.Count)] : 0; Assert.Equal(Enumerable.Range(0, n), PdfRaster.Verschieben(n, was, von, r.Next(n)).Folge.Order()); }
    }

    [Fact(DisplayName = "T-0829e Datei vor dem Lesen prüfen: fehlt, leer, zu groß – ohne sie einzulesen")]
    public void Pruefen()
    {
        var d = Directory.CreateTempSubdirectory("t0829e-").FullName;
        try
        {
            Assert.Throws<FileNotFoundException>(() => PdfRaster.Pruefen(Path.Combine(d, "x.pdf"))); var f = Path.Combine(d, "leer.pdf"); File.WriteAllBytes(f, []); Assert.Throws<InvalidDataException>(() => PdfRaster.Pruefen(f));
            File.WriteAllText(f, "abc"); Assert.Equal(3, PdfRaster.Pruefen(f));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0829e Vergleichen: gleicher Anfang und gleiches Ende kosten nichts, Seitenangaben stimmen; zu viele verschiedene Zeilen werden verständlich abgelehnt")]
    public void Vergleichen()
    {
        var a = Enumerable.Range(0, 300).Select(s => string.Join('\n', Enumerable.Range(0, 100).Select(z => $"Seite {s} Zeile {z}"))).ToList(); var b = a.ToList(); b[150] = b[150].Replace("Zeile 7\n", "Zeile neu\n");
        var sw = System.Diagnostics.Stopwatch.StartNew(); var c = PdfTools.Compare(a, b); Assert.True(sw.ElapsedMilliseconds < 10000, $"{sw.ElapsedMilliseconds} ms"); // 30.000 × 30.000 Zeilen wären als Tabelle 3,6 GB
        Assert.Equal((1, 1, 29999), (c.Added, c.Removed, c.Same)); Assert.Equal((151, "Seite 150 Zeile neu"), c.Lines.Where(l => l.Op == '+').Select(l => (l.PageB, l.Text)).Single()); Assert.Equal(151, c.Lines.Single(l => l.Op == '−').PageA); Assert.Equal(300, c.Lines[^1].PageA);
        var e = Assert.Throws<InvalidOperationException>(() => PdfTools.Compare(a, [.. a.Select(x => x.Replace("Seite", "Blatt"))])); Assert.Contains("zu vielen Zeilen", e.Message);
        Assert.Equal((2, 0), (PdfTools.Compare([], ["x\ny"]).Added, PdfTools.Compare([""], [" "]).Lines.Count)); Assert.Equal(1, PdfTools.Compare(["x"], []).Removed);
    }
}
