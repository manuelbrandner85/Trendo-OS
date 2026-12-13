using System.Text;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.Core.Tests.T0832PdfKernTests;

namespace Trendo.Core.Tests;

/// <summary>T-0832c: Leere Inhalte sind gültig, beim Teilen bleibt nach einem Fehler nichts liegen, Links bleiben an ihrer Anmerkung, ausgeblendete Ebenen werden nicht sichtbar.</summary>
public class T0832cPdfTests
{
    static byte[] Weiss(int page, int dpi) { var px = new Pixmap(595 * dpi / 72, 842 * dpi / 72); px.Fill(255, 255, 255, 255); return PngCodec.Encode(px); }
    static (string Ein, string Aus) Datei(params string[] objekte)
    {
        PdfTools.EnsureFonts(); var dir = Directory.CreateTempSubdirectory("trendo-0832c-").FullName; var f = Path.Combine(dir, "a.pdf");
        File.WriteAllBytes(f, Roh("", objekte)); return (f, Path.Combine(dir, "o.pdf"));
    }
    static void Tun(string ein, string aus, bool schwarz, List<string>? verlust = null) { if (schwarz) PdfTools.Redact(ein, aus, [new RedactBox(1, 70, 220, 140, 30)], Weiss, verlust: verlust); else PdfTools.SelectPages(ein, "1", aus); }
    static PdfItem? W(PdfItem? i) => i is PdfReference r ? r.Value : i;
    const string Wurzel = "<</Type/Catalog/Pages 2 0 R>>", Zwei = "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>";
    static string Hex(string filter, string hex, string kopf = "") { var b = Convert.FromHexString(hex); return $"<<{kopf}/Filter{filter}/Length {b.Length}>>\nstream\n{Encoding.Latin1.GetString(b)}\nendstream"; }

    // ---------- leere Inhalte ----------

    public static TheoryData<string, string> Leere => new()
    {
        { "/FlateDecode", "789C030000000001" }, { "/FlateDecode", "789C010000FFFF00000001" }, { "/FlateDecode", "789C000000FFFF030000000001" }, { "/Fl", "789C0300000000010D0A" }, { "/FlateDecode", "789C0300" }, { "/FlateDecode", "" }, { "/FlateDecode", "0A" },
        { "/LZWDecode", "804040" }, { "/ASCIIHexDecode", "3E" }, { "/ASCIIHexDecode", "200A3E" }, { "/ASCII85Decode", "7E3E" }, { "/RunLengthDecode", "80" }, { "/RunLengthDecode", "" },
        { "[/ASCIIHexDecode/FlateDecode]", "3738394330333030303030303030303" + "13E" }, { "[/FlateDecode/RunLengthDecode]", "789C030000000001" }, { "[/Crypt/FlateDecode]", "789C030000000001" },
    };

    [Theory]
    [MemberData(nameof(Leere))]
    public void Leerer_Inhalt_ist_gueltig(string filter, string hex)
    {
        foreach (var schwarz in new[] { true, false })
        {
            // leere Seite mit gemeinsamen Ressourcen, dazu eine gezeichnete Schrift mit leerem Zeichen
            var (f, o) = Datei(Wurzel, Zwei, "<</Type/Page/Parent 2 0 R/Contents[5 0 R 9 0 R]/Resources 6 0 R>>", "<</Type/Page/Parent 2 0 R/Contents 8 0 R/Resources 6 0 R>>", Hex(filter, hex), "<</Font<</T 10 0 R>>/XObject<</Geheim 7 0 R>>>>",
                Strom("/Type/XObject/Subtype/Form/BBox[0 0 9 9]", "BT (GEHEIM) Tj ET"), Strom("", "/Geheim Do"), Strom("", "BT /T 12 Tf ( ) Tj ET"),
                "<</Type/Font/Subtype/Type3/FontBBox[0 0 1 1]/FontMatrix[1 0 0 1 0 0]/CharProcs<</leer 11 0 R>>/Encoding<</Differences[32/leer]>>/FirstChar 32/LastChar 32/Widths[1]/Resources<<>>>>", Hex(filter, hex));
            Tun(f, o, schwarz); Assert.True(File.Exists(o));
            using var d = PdfReader.Open(o, PdfDocumentOpenMode.Import); Assert.DoesNotContain(d.Internals.GetAllObjects().OfType<PdfDictionary>(), x => x.Elements.ContainsKey("/Geheim"));
        }
    }

    [Theory]
    [InlineData("/FlateDecode", "789C")] [InlineData("/FlateDecode", "789C010100FEFF")] [InlineData("/FlateDecode", "6B6170757474")] [InlineData("/RunLengthDecode", "05")]
    [InlineData("/LZWDecode", "FFFFFF")] [InlineData("/ASCIIHexDecode", "7A7A3E")]
    public void Gescheiterter_Inhalt_wird_weiter_abgelehnt(string filter, string hex)
    {
        foreach (var schwarz in new[] { true, false })
        {
            var (f, o) = Datei(Wurzel, Zwei, "<</Type/Page/Parent 2 0 R/Contents 5 0 R/Resources<</XObject<</X 6 0 R>>>>>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>", Hex(filter, hex), Strom("/Type/XObject/Subtype/Form/BBox[0 0 9 9]", "0 0 5 5 re f"));
            Assert.Throws<PdfNichtLesbarException>(() => Tun(f, o, schwarz)); Assert.False(File.Exists(o));
        }
    }

    // ---------- Teilen ----------

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void Scheitert_ein_Teil_bleibt_keiner_liegen(bool bereiche, bool ordnerDa)
    {
        var (f, _) = Datei(Wurzel, Zwei, "<</Type/Page/Parent 2 0 R/Contents 5 0 R/Resources<<>>>>", "<</Type/Page/Parent 2 0 R/Contents 6 0 R/Resources<<>>>>", Strom("", "0 0 5 5 re f"), Hex("/FlateDecode", "6B6170757474"));
        var dir = Path.Combine(Path.GetDirectoryName(f)!, "teile"); var alt = Path.Combine(dir, bereiche ? "a-teil1.pdf" : "a-01.pdf"); var neu = new List<string>();
        if (ordnerDa) { Directory.CreateDirectory(dir); File.WriteAllText(alt, "von der Person"); }
        Assert.Throws<PdfNichtLesbarException>(() => bereiche ? PdfTools.SplitRanges(f, dir, "1; 2", created: neu.Add) : PdfTools.Split(f, dir, created: neu.Add));
        Assert.NotEmpty(neu); Assert.Equal(ordnerDa, Directory.Exists(dir));
        if (ordnerDa) Assert.Equal("von der Person", File.ReadAllText(Assert.Single(Directory.GetFileSystemEntries(dir))));
    }

    // ---------- Links ----------

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void Links_bleiben_an_ihrer_Anmerkung(int weg) // 0: schwärzen, 1: auswählen, 2: zusammenfügen
    {
        var (f, o) = Datei("<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[6 0 R]>>>>", "<</Type/Pages/Kids[3 0 R 4 0 R 5 0 R 11 0 R]/Count 4/MediaBox[0 0 595 842]>>",
            "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[6 0 R 7 0 R 8 0 R 9 0 R 10 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/MediaBox[0 0 200 200]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/MediaBox[0 0 300 300]>>",
            "<</Type/Annot/Subtype/Widget/FT/Tx/T(F)/V(x)/Rect[10 10 60 30]>>", "<</Type/Annot/Subtype/Link/Rect[10 100 60 120]/Dest[4 0 R/Fit]>>", "<</Type/Annot/Subtype/Link/Rect[10 200 60 220]/A<</S/GoTo/D[5 0 R/XYZ 1 2 0]>>>>",
            "<</Type/Annot/Subtype/Link/Rect[10 300 60 320]/A<</S/URI/URI(https://beispiel.invalid/)>>>>", "<</Type/Annot/Subtype/Highlight/Rect[10 400 60 420]/QuadPoints[10 420 60 420 10 400 60 400]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>");
        if (weg == 0) PdfTools.Redact(f, o, [new RedactBox(3, 10, 10, 50, 20)], Weiss); else if (weg == 1) PdfTools.SelectPages(f, "1-3", o); else PdfTools.Merge([f, f], o);
        using var d = PdfReader.Open(o, PdfDocumentOpenMode.Import);
        foreach (var start in weg == 2 ? new[] { 0, 4 } : [0])
        {
            var an = ((PdfArray)W(d.Pages[start].Elements["/Annots"])!).Elements.Select(W).OfType<PdfDictionary>().ToList(); PdfDictionary Bei(int y) => an.Single(a => a.Elements.GetRectangle("/Rect").Y1 == y);
            PdfObjectID Ziel(int y) => ((PdfReference)((PdfArray)W(Bei(y).Elements["/Dest"])!).Elements[0]).ObjectID;
            Assert.Equal(d.Pages[start + 1].Reference!.ObjectID, Ziel(100)); Assert.Equal(d.Pages[start + 2].Reference!.ObjectID, Ziel(200));
            Assert.Equal("https://beispiel.invalid/", ((PdfDictionary)W(Bei(300).Elements["/A"])!).Elements.GetString("/URI")); Assert.False(Bei(300).Elements.ContainsKey("/Dest")); Assert.False(Bei(400).Elements.ContainsKey("/Dest"));
        }
    }

    // ---------- Ebenen ----------

    /// <summary>Seite 1 zeigt „offen“ und trägt „VERSTECKT“ auf einer Ebene; Seite 2 nichts Besonderes. Ebene 7 ist aus, 8 an.</summary>
    static (string, string) Ebenen(string sicht, string ebene = "7 0 R", string og = "") => Datei($"<</Type/Catalog/Pages 2 0 R/OCProperties<</OCGs[7 0 R 8 0 R]/D<<{sicht}>>>>>>", Zwei,
        $"<</Type/Page/Parent 2 0 R/Contents 5 0 R/Resources<</Properties<</E {ebene}>>>>>>", "<</Type/Page/Parent 2 0 R/Contents 6 0 R/Resources<</Properties<</E 8 0 R>>>>>>",
        Strom("", "BT (offen) Tj ET /OC /E BDC BT (VERSTECKT) Tj ET EMC"), Strom("", "/OC /E BDC 0 0 5 5 re f EMC"), $"<</Type/OCG/Name(Aus){og}>>", "<</Type/OCG/Name(An)>>");

    [Theory]
    [InlineData("/OFF[7 0 R]")] [InlineData("/BaseState/OFF/ON[8 0 R]")]
    public void Beim_Auswaehlen_bleiben_ausgeblendete_Ebenen_aus(string sicht)
    {
        var (f, o) = Ebenen(sicht); PdfTools.SelectPages(f, "1", o); Pruefen(1); PdfTools.Merge([f, f], o); Pruefen(2);
        void Pruefen(int n)
        {
            using var d = PdfReader.Open(o, PdfDocumentOpenMode.Import); var p = (PdfDictionary)W(d.Internals.Catalog.Elements["/OCProperties"])!; var aus = ((PdfArray)W(((PdfDictionary)W(p.Elements["/D"])!).Elements["/OFF"])!).Elements.Select(W).ToList();
            Assert.Equal(n, aus.Count); var res = (PdfDictionary)W(d.Pages[0].Elements["/Resources"])!; Assert.Same(aus[0], W(((PdfDictionary)W(res.Elements["/Properties"])!).Elements["/E"]));
        }
    }

    [Theory]
    [InlineData("/OFF[7 0 R]", "7 0 R", "")] [InlineData("/BaseState/OFF/ON[8 0 R]", "7 0 R", "")] [InlineData("/OFF[7 0 R]", "<</Type/OCMD/OCGs[7 0 R]>>", "")] [InlineData("", "<</Type/OCMD/OCGs[8 0 R]/P/AllOff>>", "")] [InlineData("", "7 0 R", "/Usage<</View<</ViewState/OFF>>>>")]
    public void Beim_Schwaerzen_wird_eine_Seite_mit_ausgeblendeter_Ebene_zum_Bild(string sicht, string ebene, string og)
    {
        var (f, o) = Ebenen(sicht, ebene, og); var verlust = new List<string>(); Tun(f, o, true, verlust);
        Assert.DoesNotContain("VERSTECKT", Alles(o)); Assert.Contains("Seite 1", Assert.Single(verlust)); Assert.Contains("ausgeblendete", verlust[0]); Assert.Equal(2, PdfTools.Read(o).Pages);
    }

    [Fact]
    public void Beim_Schwaerzen_bleibt_eine_Seite_mit_sichtbarer_Ebene_Text()
    {
        var (f, o) = Ebenen(""); var verlust = new List<string>(); Tun(f, o, true, verlust); Assert.Contains("(offen) Tj", Alles(o)); Assert.Empty(verlust);
    }

    // ---------- Medien ----------

    [Theory]
    [InlineData("RichMedia", "/RichMediaContent<</Assets<</Names[(film) 6 0 R]>>>>")] [InlineData("Screen", "/A<</S/Rendition/R<</S/MR/C<</S/MCD/D 6 0 R>>>>>>")] [InlineData("Movie", "/Movie<</F 6 0 R>>")] [InlineData("Sound", "/Sound 7 0 R")] [InlineData("3D", "/3DD 7 0 R")]
    public void Medien_auf_behaltenen_Seiten_kommen_beim_Schwaerzen_nicht_mit(string art, string inhalt)
    {
        var (f, o) = Datei(Wurzel, Zwei, $"<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[<</Type/Annot/Subtype/{art}/Rect[10 10 90 90]/Contents(GEHEIM){inhalt}/AP<</N 5 0 R>>>>]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>",
            Strom("/Type/XObject/Subtype/Form/BBox[0 0 80 80]", "0 0 70 70 re f"), "<</Type/Filespec/F(GEHEIM.mp4)/EF<</F 7 0 R>>>>", Strom("/Type/EmbeddedFile", "GEHEIM im Film"));
        Tun(f, o, true); var a = Alles(o); Assert.DoesNotContain("GEHEIM", a); Assert.Contains("0 0 70 70 re", a); // das Vorschaubild bleibt
    }
}
