using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Trendo.Core.Office;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0799 Punkt 1: DOCX, das mit einer Tabelle endet, bekommt vor w:sectPr einen leeren Absatz (Befund T-0788: LibreOffice hängt sonst beim Einlesen).</summary>
public class T0799DocxTests(ITestOutputHelper log)
{
    static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    static List<XElement> Bloecke(string docx)
    {
        using var z = ZipFile.OpenRead(docx);
        using var s = z.GetEntry("word/document.xml")!.Open();
        return [.. XDocument.Load(s).Root!.Element(W + "body")!.Elements().Where(e => e.Name != W + "sectPr")];
    }

    static Table Tab() { var t = new Table(2, 2); t.Rows[0][0] = "Name"; t.Rows[0][1] = "Jahr"; t.Rows[1][0] = "Größer"; t.Rows[1][1] = "1850"; return t; }

    public static TheoryData<string> Faelle => new() { "nur Tabelle", "Text + Tabelle am Ende" };

    [Theory(DisplayName = "T-0799 P1: DocxFormat – endet das Dokument mit einer Tabelle, ist der letzte Body-Block ein Absatz; beim Einlesen bleibt es bei denselben Blöcken")]
    [MemberData(nameof(Faelle))]
    public void Docx_endet_mit_absatz(string fall)
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0799-");
        try
        {
            var doc = new TextDoc { Blocks = fall == "nur Tabelle" ? [Tab()] : [new Para("Bericht"), Tab()] };
            var f = Path.Combine(dir.FullName, "t.docx");
            DocxFormat.Write(doc, f);
            var b = Bloecke(f);
            log.WriteLine(string.Join(" ", b.Select(e => e.Name.LocalName)));
            Assert.Equal("p", b[^1].Name.LocalName);
            Assert.Equal("tbl", b[^2].Name.LocalName);
            var back = DocxFormat.Read(f);
            Assert.Equal(doc.Blocks.Select(x => x.GetType().Name), back.Blocks.Select(x => x.GetType().Name)); // kein zusätzlicher leerer Absatz
            Assert.Equal("Größer", ((Table)back.Blocks[^1]).Rows[1][0]);
            DocxFormat.Write(back, f); Assert.Equal(b.Count, Bloecke(f).Count); // stabil beim erneuten Speichern
        }
        finally { dir.Delete(true); }
    }

    [Fact(DisplayName = "T-0799 P1: ohne Tabelle am Ende bleibt der Inhalt unverändert (kein zusätzlicher Absatz)")]
    public void Docx_ohne_tabelle_unveraendert()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0799-");
        try
        {
            var f = Path.Combine(dir.FullName, "t.docx");
            DocxFormat.Write(new TextDoc { Blocks = [Tab(), new Para("Schluss")] }, f);
            var b = Bloecke(f);
            Assert.Equal(["tbl", "p"], b.Select(e => e.Name.LocalName));
            Assert.Equal("Schluss", b[^1].Value);
            Assert.Equal("<w:tbl></w:tbl><w:p/>", DocxFormat.MitSchlussabsatz("<w:tbl></w:tbl>"));
            Assert.Equal("<w:p><w:r><w:t>a</w:t></w:r></w:p>", DocxFormat.MitSchlussabsatz("<w:p><w:r><w:t>a</w:t></w:r></w:p>"));
        }
        finally { dir.Delete(true); }
    }

    [Fact(DisplayName = "T-0799 P1: auch Sys10 (Ooxml.WriteDocxXml) setzt nach einer Schluss-Tabelle einen Absatz")]
    public void Ooxml_endet_mit_absatz()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0799-");
        try
        {
            var f = Path.Combine(dir.FullName, "s.docx");
            Trendo.Core.Sys.Ooxml.WriteDocxXml(f, "<w:p><w:r><w:t>Titel</w:t></w:r></w:p><w:tbl><w:tr><w:tc><w:p><w:r><w:t>A</w:t></w:r></w:p></w:tc></w:tr></w:tbl>");
            var b = Bloecke(f);
            Assert.Equal(["p", "tbl", "p"], b.Select(e => e.Name.LocalName));
        }
        finally { dir.Delete(true); }
    }
}

/// <summary>T-0799 Punkt 1, Fremdlauf: LibreOffice (nur Kopie aus dem Werkzeugordner, eigenes Profil, nie das Original) liest die DOCX „nur Tabelle“
/// und „Text + Tabelle am Ende“ innerhalb von 120 s. Vorher hing es dort (T-0788: Exit −2 nach 300 s).</summary>
public class T0799_DocxLibreOffice(T0776_LoKopie loKopie, ITestOutputHelper log) : IClassFixture<T0776_LoKopie>
{
    [Fact(DisplayName = "T-0799 P1 echt: LibreOffice-Kopie liest DOCX mit Tabelle am Ende ohne Hängen (Zeitgrenze 120 s je Datei)")]
    public void LibreOffice_liest_tabelle_am_ende()
    {
        var orig = NeedsFactAttribute.Tool("libreoffice");
        if (orig is null) { Ueberspringen.Weil("BLOCKIERT – LibreOffice fehlt auf diesem PC."); return; }
        var lo = loKopie.Exe(orig); loKopie.BeginCase();
        var work = Directory.CreateTempSubdirectory("trendo-t0799-lo-").FullName;
        try
        {
            foreach (var (name, doc) in new[] {
                ("nur-tabelle", new TextDoc { Blocks = [Tab()] }),
                ("text-tabelle", new TextDoc { Blocks = [new Para("Bericht Größer"), Tab()] }) })
            {
                var f = Path.Combine(work, name + ".docx"); DocxFormat.Write(doc, f);
                var outDir = Path.Combine(work, "aus-" + name); Directory.CreateDirectory(outDir);
                var args = new List<string> { "-env:UserInstallation=" + new Uri(Path.Combine(work, "lo-profil")).AbsoluteUri, "--headless", "--norestore", "--nolockcheck", "--convert-to", "txt:Text (encoded):UTF8", "--outdir", outDir, f };
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var run = loKopie.Run(lo, args, 120_000);
                log.WriteLine($"{name}: Exit {run.Result.Exit} nach {sw.Elapsed.TotalSeconds:0.0} s, eigene Prozesse {run.Own.Count}, fremde {run.Foreign.Count}");
                Assert.True(run.Result.Ok, $"{name}: LibreOffice Exit {run.Result.Exit} nach {sw.Elapsed.TotalSeconds:0.0} s {run.Result.Err}");
                var txt = File.ReadAllText(Path.Combine(outDir, name + ".txt"), Encoding.UTF8);
                Assert.Contains("Größer", txt); Assert.Contains("1850", txt);
            }
        }
        finally { try { Directory.Delete(work, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    static Table Tab() { var t = new Table(2, 2); t.Rows[0][0] = "Name"; t.Rows[0][1] = "Jahr"; t.Rows[1][0] = "Größer"; t.Rows[1][1] = "1850"; return t; }
}

/// <summary>T-0799 Punkt 5: Sprünge und logarithmische Pole im Graphen unterbrechen, stetige steile Kurven nicht; Definitionsbereich zusammenfassen.</summary>
public class T0799MatheZeichnungTests
{
    static List<(double X, double Y)> P(string f, double a, double b, int n) => Trendo.Core.Calc.Plot(f, a, b, n);
    static bool LueckeBei(List<(double X, double Y)> p, double x, double tol) => p.Any(q => double.IsNaN(q.Y) && Math.Abs(q.X - x) < tol);

    [Fact(DisplayName = "T-0799 P5: ln|x|, floor, sign, round und 1/x bei grober Abtastung – die Linie wird an der Stelle unterbrochen")]
    public void Spruenge_und_log_pole()
    {
        Assert.True(LueckeBei(P("ln(abs(x))", -1, 1.05, 50), 0, 0.05));
        var fl = P("floor(x)", -3, 3.05, 60);
        foreach (var k in new[] { -2, -1, 0, 1, 2, 3 }) Assert.True(LueckeBei(fl, k, 0.06), $"floor: keine Lücke bei {k}");
        Assert.True(LueckeBei(P("sign(x)", -1, 1.1, 21), 0, 0.06));
        Assert.True(LueckeBei(P("round(x)", -2, 2.05, 40), 0.5, 0.06));
        Assert.True(LueckeBei(P("1/x", -1, 1.1, 7), 0, 0.2));
    }

    [Fact(DisplayName = "T-0799 P5: stetige steile Kurven bleiben verbunden (x⁹, tan vor dem Pol, exp, x³ − x, sin grob)")]
    public void Stetig_bleibt_verbunden()
    {
        foreach (var (f, a, b, n) in new[] { ("x^9", -3.0, 3.01, 7), ("tan(x)", -1.5, 1.5, 30), ("exp(x)", -5.0, 5.0, 10), ("x^3-x", -3.0, 3.01, 9), ("sin(x)", 0.0, 10 * Math.PI, 10), ("abs(x)", -1.0, 1.1, 7), ("sqrt(x)", 0.0, 4.0, 8) })
            Assert.DoesNotContain(P(f, a, b, n), q => double.IsNaN(q.Y) && q.X > a);
    }

    [Theory(DisplayName = "T-0799 P5: Definitionsbereich exakt zusammengefasst")]
    [InlineData("(x-1)^(-1/2) + (3-x)^(1/2)", "Definitionsbereich: 1 < x ≤ 3")]
    [InlineData("(x-1)^(-1/2) + (x-1)^(1/2)", "Definitionsbereich: x > 1")]
    [InlineData("(x-1)^(1/2) + (1-x)^(1/2)", "Definitionsbereich: x = 1")]
    [InlineData("x^(-1/3) + (x-2)^(1/2)", "Definitionsbereich: x ≥ 2")]
    [InlineData("x^(-1/3) + (x+2)^(1/2)", "Definitionsbereich: x ≥ −2 und x ≠ 0")]
    [InlineData("(x-1)^(-0,99)", "Definitionsbereich: x > 1")]
    // T-0799 Korrekturrunde 1 (M1): „≠“ genau auf einer nicht strengen Grenze macht sie streng
    [InlineData("(x-1)^(1/2)+(x-1)^(-1/3)", "Definitionsbereich: x > 1")]
    [InlineData("(1-x)^(1/2)+(x-1)^(-1/3)", "Definitionsbereich: x < 1")]
    [InlineData("(x-1)^(1/2)+(3-x)^(1/2)+(x-3)^(-1/3)", "Definitionsbereich: 1 ≤ x < 3")]
    [InlineData("(x-1)^(1/2)+(1-x)^(1/2)+(x-1)^(-1/3)", "Definitionsbereich: keine reelle Zahl (die Bedingungen widersprechen sich)")]
    public void Definitionsbereich_zusammengefasst(string e, string soll) =>
        Assert.Contains(Trendo.Core.Wissen.MatheKern.Rechne(new Trendo.Core.Wissen.MatheAuftrag(Trendo.Core.Wissen.MatheArt.Vereinfachen, e)).Schritte, s => s.Text == soll);

    [Theory(DisplayName = "T-0799 K1: ln|x| wird an der Stelle 0 bei jeder Abtastdichte getrennt (n = 8, 400, 5000, 20000)")]
    [InlineData(8)]
    [InlineData(400)]
    [InlineData(5000)]
    [InlineData(20000)]
    public void Log_pol_jede_dichte(int n) => Assert.True(LueckeBei(P("ln(abs(x))", -1, 1.05, n), 0, Math.Max(0.002, 2.05 / n)), $"n = {n}");

    [Theory(DisplayName = "T-0799 K1: Gegenproben bleiben verbunden – x·sin(1/x), exp(−1/x²), 1/(x² + 10⁻⁹), atan(10⁶x) bei verschiedenen Dichten")]
    [InlineData("x*sin(1/x)")]
    [InlineData("exp(-1/x^2)")]
    [InlineData("1/(x^2+1e-9)")]
    [InlineData("atan(1e6*x)")]
    public void Gegenproben_verbunden(string f)
    {
        foreach (var n in new[] { 8, 400, 5000 })
            Assert.DoesNotContain(P(f, -1, 1.05, n), q => double.IsNaN(q.Y) && Math.Abs(q.X) > 1e-6); // an x = 0 selbst ist x·sin(1/x) bzw. exp(−1/x²) nicht definiert
    }

    [Fact(DisplayName = "T-0799 P5: widersprüchliche Bedingungen ergeben einen leeren Bereich")]
    public void Definitionsbereich_leer() =>
        Assert.Contains(Trendo.Core.Wissen.MatheKern.Rechne(new Trendo.Core.Wissen.MatheAuftrag(Trendo.Core.Wissen.MatheArt.Vereinfachen, "(x-3)^(1/2) + (1-x)^(1/2)")).Schritte,
            s => s.Text == "Definitionsbereich: keine reelle Zahl (die Bedingungen widersprechen sich)");
}
