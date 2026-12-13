using System.IO.Compression;
using System.Text;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.Core.Tests.T0832PdfKernTests;

namespace Trendo.Core.Tests;

/// <summary>T-0832b: Nach dem Schwärzen gibt es kein Formular mehr, beim Entfernen von Seiten wandert kein Feldinhalt mit, und was sich nicht lesen lässt, wird abgelehnt.</summary>
public class T0832bPdfTests
{
    static byte[] Weiss(int page, int dpi) { var px = new Pixmap(595 * dpi / 72, 842 * dpi / 72); px.Fill(255, 255, 255, 255); return PngCodec.Encode(px); }
    static (string Ein, string Aus) Datei(string trailer, params string[] objekte)
    {
        PdfTools.EnsureFonts(); var dir = Directory.CreateTempSubdirectory("trendo-0832b-").FullName; var f = Path.Combine(dir, "a.pdf");
        File.WriteAllBytes(f, Roh(trailer, objekte)); return (f, Path.Combine(dir, "o.pdf"));
    }
    /// <summary>Seite <paramref name="weg"/> (0-basiert, von zwei) schwärzen oder weglassen.</summary>
    static void Tun(string ein, string aus, bool schwarz, int weg, List<string>? verlust = null)
    {
        if (schwarz) PdfTools.Redact(ein, aus, [new RedactBox(weg, 70, 220, 140, 30)], Weiss, verlust: verlust); else PdfTools.SelectPages(ein, weg == 0 ? "2" : "1", aus);
    }
    static string Ap(string text) => Strom("/Type/XObject/Subtype/Form/BBox[0 0 128 20]/Resources<</Font<</F1<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>>>>>", $"BT /F1 12 Tf 2 5 Td ({text}) Tj ET");

    // ---------- die zwölf Proben ----------

    static void Gemeinsam(string eltern, bool form, bool schwarz, bool umgekehrt)
    {
        var (f, o) = Datei("", "<</Type/Catalog/Pages 2 0 R" + (form ? "/AcroForm<</Fields[5 0 R]>>" : "") + ">>", "<</Type/Pages/Kids[" + (umgekehrt ? "4 0 R 3 0 R" : "3 0 R 4 0 R") + "]/Count 2/MediaBox[0 0 595 842]>>",
            "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[6 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[7 0 R]>>", "<</T(H)/FT/Tx" + eltern + "/Kids[6 0 R 7 0 R]>>",
            "<</Type/Annot/Subtype/Widget/Parent 5 0 R/T(A)" + (eltern.Contains("/V") ? "" : "/V(ok)") + "/Rect[72 600 200 620]>>", "<</Type/Annot/Subtype/Widget/Parent 5 0 R/T(B)/Rect[72 600 200 620]>>");
        Tun(f, o, schwarz, umgekehrt ? 0 : 1); Assert.DoesNotContain("GEHEIM", Alles(o));
    }
    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void Vorgabe_und_Auswahlliste_des_Elternfelds_kommen_nicht_mit(bool schwarz, bool umgekehrt) => Gemeinsam("/DV(GEHEIM)/Opt[(GEHEIM)]", true, schwarz, umgekehrt);
    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void Hinweis_des_Elternfelds_kommt_nicht_mit(bool schwarz, bool umgekehrt) => Gemeinsam("/TU(GEHEIM)", true, schwarz, umgekehrt);
    [Theory]
    [InlineData(true, false)] [InlineData(true, true)] [InlineData(false, false)] [InlineData(false, true)]
    public void Geerbter_Wert_kommt_nicht_mit(bool form, bool umgekehrt) => Gemeinsam("/V(GEHEIM)", form, true, umgekehrt);

    // ---------- allgemein: keine der Zeichenketten, egal wo ----------

    /// <summary>Seite 2 trägt überall „GEHEIM…“: an gemeinsamen Elternknoten, an einem zweiten Feld gleichen Namens, außerhalb des Formulars, in Skripten, XFA, Lesezeichen, Anlage, Zielen und Angaben.</summary>
    static (string, string) Alle_Wege(bool umgekehrt) => Datei("/Info 20 0 R",
        "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[5 0 R 8 0 R 9 0 R 17 0 R]/XFA(GEHEIMxfa)/NeedAppearances true>>/Outlines 12 0 R/Names<</EmbeddedFiles<</Names[(GEHEIManlage.txt) 14 0 R]>>/JavaScript<</Names[(GEHEIMname) 16 0 R]>>/Dests<</Names[(GEHEIMziel)[4 0 R/Fit]]>>>>/OpenAction 16 0 R/Metadata 19 0 R>>",
        "<</Type/Pages/Kids[" + (umgekehrt ? "4 0 R 3 0 R" : "3 0 R 4 0 R") + "]/Count 2/MediaBox[0 0 595 842]>>",
        "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[6 0 R 8 0 R 10 0 R 18 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[7 0 R 9 0 R 11 0 R 21 0 R]>>",
        "<</T(H)/FT/Ch/V(GEHEIMv)/DV(GEHEIMdv)/Opt[[(GEHEIMexp)(GEHEIMopt)]]/TU(GEHEIMtu)/TM(GEHEIMtm)/RV(GEHEIMrv)/I[0]/Kids[6 0 R 7 0 R]/AA<</K<</S/JavaScript/JS(GEHEIMjs)>>>>>>",
        "<</Type/Annot/Subtype/Widget/Parent 5 0 R/Rect[72 600 200 620]/F 4>>", "<</Type/Annot/Subtype/Widget/Parent 5 0 R/Rect[72 600 200 620]>>", // 7
        "<</Type/Annot/Subtype/Widget/FT/Tx/T(Gleich)/V(offen)/Rect[72 500 200 520]/F 4/AP<</N 22 0 R>>>>", "<</Type/Annot/Subtype/Widget/FT/Tx/T(Gleich)/V(GEHEIMgleich)/Rect[72 500 200 520]>>", // 9
        "<</Type/Annot/Subtype/Widget/Parent 17 0 R/Rect[72 400 200 420]/F 2>>", "<</Type/Annot/Subtype/Widget/Parent 23 0 R/Rect[72 400 200 420]>>", // 11
        "<</Type/Outlines/First 13 0 R/Last 13 0 R/Count 1>>", "<</Title(GEHEIMlesezeichen)/Parent 12 0 R/Dest[4 0 R/Fit]>>",
        "<</Type/Filespec/F(GEHEIManlage.txt)/EF<</F 15 0 R>>>>", Strom("/Type/EmbeddedFile", "GEHEIMinhalt"), "<</S/JavaScript/JS(GEHEIMskript)>>",
        "<</T(Kennwort)/FT/Tx/Ff 8192/V(GEHEIMkennwort)/Kids[10 0 R 21 0 R]>>", "<</Type/Annot/Subtype/Widget/Parent 23 0 R/Rect[72 300 200 320]>>", // 18 außerhalb von /Fields
        Strom("/Type/Metadata/Subtype/XML", "<x>GEHEIMxmp</x>"), "<</Title(GEHEIMtitel)/Author(GEHEIMautor)>>",
        "<</Type/Annot/Subtype/Widget/Parent 17 0 R/Rect[72 200 200 220]>>", Ap("offen"), "<</T(Frei)/FT/Tx/V(GEHEIMfrei)/TU(GEHEIMfreitu)/Kids[18 0 R 11 0 R]>>");

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Nach_dem_Schwaerzen_steht_keine_der_Zeichenketten_irgendwo(bool umgekehrt)
    {
        var (f, o) = Alle_Wege(umgekehrt); var verlust = new List<string>(); Tun(f, o, true, umgekehrt ? 0 : 1, verlust);
        var alles = Alles(o); Assert.DoesNotContain("GEHEIM", alles); Assert.Contains("(offen) Tj", alles); // das Aussehen des offenen Felds bleibt
        foreach (var k in new[] { "/AcroForm", "/Widget", "/FT", "/Outlines", "/EmbeddedFile", "/JavaScript", "/Names", "/OpenAction" }) Assert.DoesNotContain(k, alles);
        Assert.Contains(verlust, v => v.Contains("2 ausgefüllten Formularfeldern")); // H und Frei ohne Aussehen; das versteckte Kennwort zählt nicht
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Nach_dem_Weglassen_einer_Seite_steht_kein_Feldinhalt_von_dort_in_der_Datei(bool umgekehrt)
    {
        var (f, o) = Alle_Wege(umgekehrt); Tun(f, o, false, umgekehrt ? 0 : 1);
        var alles = Alles(o); Assert.Contains("GEHEIMinhalt", alles); // Anlagen gehören zum ganzen Dokument und bleiben (wird gesagt)
        Assert.DoesNotContain("GEHEIM", alles.Replace("GEHEIManlage", "").Replace("GEHEIMinhalt", "")); Assert.Contains("(offen) Tj", alles);
    }

    [Fact]
    public void Teilen_prueft_jede_Datei()
    {
        var (f, o) = Alle_Wege(false); var teile = PdfTools.SplitRanges(f, Path.GetDirectoryName(o)!, "1; 2; 1-2");
        Assert.DoesNotContain("GEHEIM", Alles(teile[0]).Replace("GEHEIManlage", "").Replace("GEHEIMinhalt", "")); Assert.Contains("GEHEIMv", Alles(teile[2])); // Seite 1 war schon in Datei 1, hier sind beide da: alles bleibt
         Assert.Contains("GEHEIMgleich", Alles(teile[1])); Assert.Equal(3, teile.Count);
    }

    /// <summary>Notizfenster, Anhang mit Notizfenster und Antwort auf eine versteckte Notiz: die Verweise darauf dürfen die Selbstprüfung nicht auslösen (so geschehen bei einer Datei aus MuPDF).</summary>
    [Fact]
    public void Notizen_mit_Fenster_und_Anhang_lassen_sich_schwaerzen()
    {
        var (f, o) = Datei("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[5 0 R 6 0 R 7 0 R 8 0 R 9 0 R 10 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>",
            "<</Type/Annot/Subtype/Text/Rect[300 526 316 542]/Popup 6 0 R/Contents(Notiz)>>", "<</Type/Annot/Subtype/Popup/Parent 5 0 R/Rect[32 730 232 830]>>",
            "<</Type/Annot/Subtype/FileAttachment/Rect[400 426 416 442]/Popup 8 0 R/FS<</Type/Filespec/F(GEHEIM.txt)/EF<</F 11 0 R>>>>/Contents(GEHEIM)>>", "<</Type/Annot/Subtype/Popup/Parent 7 0 R/Rect[32 730 232 830]>>",
            "<</Type/Annot/Subtype/Text/F 2/Rect[300 426 316 442]/Contents(GEHEIM)>>", "<</Type/Annot/Subtype/Text/Rect[300 326 316 342]/IRT 9 0 R/Contents(Antwort)>>", Strom("/Type/EmbeddedFile", "GEHEIM"));
        Tun(f, o, true, 1); var alles = Alles(o); Assert.DoesNotContain("GEHEIM", alles); Assert.Contains("Notiz", alles); Assert.Contains("Antwort", alles);
    }

    // ---------- Inhalte, die sich nicht ohne Weiteres entpacken lassen ----------

    static string Gepackt(string art, string inhalt, string kopf = "")
    {
        var l = Encoding.Latin1; byte[] Z(byte[] b) { using var o = new MemoryStream(); using (var z = new ZLibStream(o, CompressionLevel.Optimal, true)) z.Write(b); return o.ToArray(); }
        var roh = l.GetBytes(inhalt); byte[] lauf = [.. roh.Chunk(128).SelectMany(c => (byte[])[(byte)(c.Length - 1), .. c]), 128];
        var (filter, b) = art switch
        {
            "null" => ("/Filter[/FlateDecode]/DecodeParms[null]", Z(roh)),
            "lauf" => ("/Filter/RunLengthDecode", lauf),
            "lauf+flate" => ("/Filter[/FlateDecode/RunLengthDecode]/DecodeParms[null null]", Z(lauf)),
            "crypt" => ("/Filter[/Crypt/FlateDecode]/DecodeParms[<</Name/Identity>>null]", Z(roh)),
            "kaputt" => ("/Filter/FlateDecode", l.GetBytes("das ist kein gepackter Strom")),
            _ => ("/Filter/Unbekannt", roh),
        };
        return $"<<{kopf}{filter}/Length {b.Length}>>\nstream\n{l.GetString(b)}\nendstream";
    }

    /// <summary>Beide Seiten teilen sich die Ressourcen; /Geheim benutzt nur Seite 2. <paramref name="tief"/>: die gemeinsamen Ressourcen hängen an einem Formular im Formular.</summary>
    static (string, string) Geteilt(string art, bool tief)
    {
        const string gemeinsam = "<</XObject<</Offen 6 0 R/Geheim 7 0 R>>>>"; string offen = "q /Offen Do Q", geheim = "q /Offen Do /Geheim Do Q";
        string F(string inhalt, string res) => Gepackt(art, inhalt, $"/Type/XObject/Subtype/Form/BBox[0 0 595 842]/Resources{res}");
        string S(int n, int formular) => $"<</Type/Page/Parent 2 0 R/Contents {n} 0 R/Resources" + (tief ? $"<</XObject<</A {formular} 0 R>>>>" : " 8 0 R") + ">>";
        string K(string klar) => tief ? Strom("", "/A Do") : Gepackt(art, klar);
        return Datei("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", S(5, 9), S(10, 11), K(offen),
            Strom("/Type/XObject/Subtype/Form/BBox[0 0 10 10]", "0 0 5 5 re f"), Strom("/Type/XObject/Subtype/Form/BBox[0 0 100 100]", "BT (GEHEIM) Tj ET"), gemeinsam,
            F("/B Do", "<</XObject<</B 12 0 R>>>>"), K(geheim), F("/B Do", "<</XObject<</B 13 0 R>>>>"), F(offen, " 8 0 R"), F(geheim, " 8 0 R"));
    }

    [Theory]
    [InlineData("null", false, true)] [InlineData("lauf", false, true)] [InlineData("lauf+flate", false, true)] [InlineData("crypt", false, true)]
    [InlineData("null", true, true)] [InlineData("lauf", true, true)] [InlineData("lauf+flate", true, true)] [InlineData("crypt", true, true)]
    [InlineData("null", false, false)] [InlineData("lauf", false, false)] [InlineData("crypt", false, false)]
    [InlineData("null", true, false)] [InlineData("lauf", true, false)] [InlineData("crypt", true, false)]
    public void Ungewoehnlich_gepackte_Inhalte_werden_gelesen(string art, bool tief, bool schwarz)
    {
        var (f, o) = Geteilt(art, tief); Tun(f, o, schwarz, 1);
        using var d = PdfSharp.Pdf.IO.PdfReader.Open(o, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import); var alles = string.Join('\n', d.Internals.GetAllObjects().OfType<PdfSharp.Pdf.PdfDictionary>().Where(x => x.Stream is not null).Select(x => Encoding.Latin1.GetString(x.Elements["/DecodeParms"] is null && x.Elements.GetName("/Filter") == "/FlateDecode" ? x.Stream.UnfilteredValue : x.Stream.Value)));
        Assert.DoesNotContain("GEHEIM", alles); Assert.Contains("0 0 5 5 re f", alles);
    }

    [Theory]
    [InlineData("kaputt", false, true)] [InlineData("kaputt", true, true)] [InlineData("kaputt", false, false)] [InlineData("kaputt", true, false)]
    [InlineData("fremd", false, true)] [InlineData("fremd", true, true)] [InlineData("fremd", false, false)] [InlineData("fremd", true, false)]
    public void Nicht_lesbare_Inhalte_werden_abgelehnt(string art, bool tief, bool schwarz)
    {
        var (f, o) = Geteilt(art, tief); var e = Assert.Throws<PdfNichtLesbarException>(() => Tun(f, o, schwarz, 1));
        Assert.Contains("Seite 1", e.Message); Assert.Contains("a.pdf", e.Message); Assert.False(File.Exists(o));
        PdfTools.SelectPages(f, "2,1", o); Assert.True(File.Exists(o)); // fehlt keine Seite, gibt es nichts zu verraten
    }

    [Fact]
    public void Schrift_mit_eigenen_Ressourcen_zieht_nichts_mit()
    {
        var (f, o) = Datei("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Contents 5 0 R/Resources<</Font<</T 6 0 R>>>>>>",
            "<</Type/Page/Parent 2 0 R/Contents 8 0 R/Resources 7 0 R>>", Strom("", "BT /T 12 Tf (a) Tj ET"),
            "<</Type/Font/Subtype/Type3/FontBBox[0 0 1 1]/FontMatrix[1 0 0 1 0 0]/CharProcs<</a 9 0 R>>/Encoding<</Differences[97/a]>>/FirstChar 97/LastChar 97/Widths[1]/Resources 7 0 R>>",
            "<</XObject<</Geheim 10 0 R>>>>", Strom("", "/Geheim Do"), Strom("", "1 0 0 0 1 1 d1 0 0 1 1 re f"), Strom("/Type/XObject/Subtype/Form/BBox[0 0 9 9]", "BT (GEHEIM) Tj ET"));
        Tun(f, o, false, 1); Assert.DoesNotContain("GEHEIM", Alles(o));
    }

    /// <summary>Gültige Bilder dürfen „%PDF“ in einem Kommentar tragen; eine PDF mit Bildnamen bleibt verboten.</summary>
    [Fact]
    public void Foto_mit_PDF_Kommentar_ist_ein_Bild()
    {
        PdfTools.EnsureFonts(); var dir = Directory.CreateTempSubdirectory("trendo-0832b-").FullName; var px = new Pixmap(20, 30); px.Fill(255, 0, 0, 255); var png = PngCodec.Encode(px);
        byte[] text = [.. "Comment\0aus %PDF-1.4"u8]; byte[] block = [0, 0, 0, (byte)text.Length, .. "tEXt"u8, .. text, 0, 0, 0, 0]; var f = Path.Combine(dir, "foto.png"); File.WriteAllBytes(f, [.. png[..33], .. block, .. png[33..]]);
        Assert.Equal(1, PdfTools.ImagesToPdf([f], Path.Combine(dir, "o.pdf"))); File.WriteAllBytes(f, Roh("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[]/Count 0>>")); Assert.ThrowsAny<Exception>(() => PdfTools.ImagesToPdf([f], Path.Combine(dir, "p.pdf"))); Assert.False(File.Exists(Path.Combine(dir, "p.pdf")));
    }

    [Fact]
    public void Link_auf_eine_geschwaerzte_Seite_springt_weiter_dorthin()
    {
        var (f, o) = Datei("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[<</Type/Annot/Subtype/Link/Rect[1 1 9 9]/Dest[4 0 R/Fit]>>]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>");
        Tun(f, o, true, 1); using var d = PdfSharp.Pdf.IO.PdfReader.Open(o, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        var link = (PdfSharp.Pdf.PdfDictionary)(d.Pages[0].Elements.GetArray("/Annots")!.Elements[0] is PdfSharp.Pdf.Advanced.PdfReference r ? r.Value : d.Pages[0].Elements.GetArray("/Annots")!.Elements[0]);
        Assert.Equal(d.Pages[1].Reference!.ObjectID, ((PdfSharp.Pdf.Advanced.PdfReference)link.Elements.GetArray("/Dest")!.Elements[0]).ObjectID);
    }

    /// <summary>Ein Seiteninhalt, der entpackt ein halbes Gigabyte ergäbe, wird vorher erkannt.</summary>
    [Fact]
    public void Riesiger_Seiteninhalt_wird_abgelehnt()
    {
        var leer = new byte[1 << 20]; using var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) for (var i = 0; i < 500; i++) z.Write(leer);
        var (f, o) = Datei("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Contents 5 0 R/Resources<<>>>>", "<</Type/Page/Parent 2 0 R/Resources<<>>>>",
            $"<</Filter/FlateDecode/Length {ms.Length}>>\nstream\n{Encoding.Latin1.GetString(ms.ToArray())}\nendstream");
        Assert.Contains("Seite 1", Assert.Throws<PdfNichtLesbarException>(() => Tun(f, o, false, 1)).Message);
    }

    // ---------- Balken neben der Seite ----------

    [Theory]
    [InlineData(700, 10)] [InlineData(10, 900)] [InlineData(-200, 10)] [InlineData(10, -50)] [InlineData(double.NaN, 10)]
    public void Balken_ganz_ausserhalb_ist_kein_Erfolg(double x, double y)
    {
        var (f, o) = Alle_Wege(false); var e = Assert.Throws<ArgumentException>(() => PdfTools.Redact(f, o, [new RedactBox(1, 10, 10, 50, 20), new RedactBox(1, x, y, 100, 20)], Weiss));
        Assert.Contains("außerhalb von Seite 2", e.Message); Assert.False(File.Exists(o));
    }
}
