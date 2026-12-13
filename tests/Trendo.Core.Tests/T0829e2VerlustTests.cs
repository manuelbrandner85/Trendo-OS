using Trendo.Core.Sys;
using Xunit;
using static Trendo.Core.Tests.T0832PdfKernTests;

namespace Trendo.Core.Tests;

/// <summary>T-0829e2 (B3): Was nicht erhalten bleiben kann, wird vorher und nachher mit denselben Worten genannt.</summary>
public class T0829e2VerlustTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0829e2v-" + Guid.NewGuid().ToString("N")[..8]);
    public T0829e2VerlustTests() { Directory.CreateDirectory(_dir); PdfTools.EnsureFonts(); }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }
    string F(string n) => Path.Combine(_dir, n);

    string Voll()
    {
        var f = F("voll.pdf");
        File.WriteAllBytes(f, Roh("", "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[5 0 R 6 0 R]/CO[5 0 R]/XFA 8 0 R/SigFlags 3>>/StructTreeRoot 9 0 R/OutputIntents[<</S/GTS_PDFA1>>]/PageLabels<</Nums[0<</S/r>>]>>/Names<</JavaScript<</Names[(x)<</S/JavaScript/JS(GEHEIMSKRIPT)>>]>>>>>>",
            "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[5 0 R 6 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>",
            "<</Type/Annot/Subtype/Widget/T(Summe)/FT/Tx/V(12)/AA<</C<</S/JavaScript/JS(GEHEIMRECHNEN)>>>>/Rect[72 600 200 620]>>", "<</Type/Annot/Subtype/Widget/T(Unterschrift)/FT/Sig/V 7 0 R/Rect[72 500 200 520]>>",
            "<</Type/Sig/Filter/Adobe.PPKLite/ByteRange[0 1 2 3]/Contents<00>>>", Strom("", "<xdp/>"), "<</Type/StructTreeRoot>>"));
        return f;
    }

    [Fact(DisplayName = "B3: Unterschrift, Skripte, XFA, Vorlese-Struktur, PDF/A und Seitenzählung werden vorher und nachher gleich benannt; die Unterschrift gilt auch bei Bearbeitung an Ort und Stelle nicht mehr")]
    public void Benannt()
    {
        var a = Voll(); var b = PdfBestand.Lesen(a); List<string> nach(Action<List<string>> tu) { var l = new List<string>(); tu(l); return l; }
        var alle = nach(l => PdfTools.Rearrange([new(a, 0), new(a, 1)], F("o.pdf"), verlust: l)); Assert.Equal(b.Verlust(new(true)), alle); Assert.Equal(5, alle.Count);
        foreach (var w in new[] { "digitale Unterschrift", "Skripte", "XFA", "Screenreader", "PDF/A" }) Assert.Contains(alle, v => v.Contains(w));
        Assert.Equal(b.Verlust(new(true, Alle: false, Folge: false)), nach(l => PdfTools.SelectPages(a, "1", F("s.pdf"), verlust: l))); Assert.Contains("eigene Seitenzählung", b.Verlust(new(true, Alle: false, Folge: false)));
        Assert.Equal(["digitale Unterschrift (gilt nach jeder Änderung nicht mehr)"], b.Verlust(new(false)));
        Assert.DoesNotContain("GEHEIMSKRIPT", Alles(F("o.pdf"))); Assert.Contains("Summe=12", T0829e2PdfTests.Felder(F("o.pdf")));
    }

    [Fact(DisplayName = "B3: Anlagen und Lesezeichen – nur genannt, wenn Seiten fehlen oder geschwärzt sind; eine schlichte PDF verliert nichts")]
    public void Anlagen_Lesezeichen()
    {
        var a = Verwoben(F("a.pdf")); var b = PdfBestand.Lesen(a); Assert.Empty(b.Verlust(new(true))); Assert.Equal(["Lesezeichen auf fehlende Seiten"], b.Verlust(new(true, Alle: false, Folge: false)));
        Assert.Empty(b.Verlust(new(true, Schwaerzen: true))); // dafür gilt der feste Hinweis
        Assert.Equal("Die angehängte Datei ist weiter enthalten.", b.AnlagenHinweis(new(true, Alle: false))); Assert.Null(b.AnlagenHinweis(new(true))); Assert.Null(b.AnlagenHinweis(new(true, Alle: false, Schwaerzen: true)));
        var l = new List<string>(); PdfTools.Split(a, F("t"), verlust: l); foreach (var v in b.Verlust(new(true, Alle: false, Folge: false))) Assert.Contains(v, l);
        var s = F("schlicht.pdf"); PdfTools.NewBlank(s); l.Clear(); PdfTools.Merge([s, s], F("m.pdf"), verlust: l); Assert.Empty(l); Assert.Equal(new PdfBestand(), PdfBestand.Lesen(s));
    }
}
