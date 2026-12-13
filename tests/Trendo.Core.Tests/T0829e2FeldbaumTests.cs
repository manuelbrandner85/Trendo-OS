using PdfSharp.Pdf;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.Core.Tests.T0829e2PdfTests;
using static Trendo.Core.Tests.T0832PdfKernTests;

namespace Trendo.Core.Tests;

/// <summary>T-0829e2 (Sicherheitsprüfung zu B3): Beim Nachbau des Formularbaums darf kein Wert, Hinweis oder Titel mitkommen, der nur zu entfernten oder geschwärzten Seiten gehört.</summary>
public class T0829e2FeldbaumTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0829e2f-" + Guid.NewGuid().ToString("N")[..8]);
    public T0829e2FeldbaumTests() { Directory.CreateDirectory(_dir); PdfTools.EnsureFonts(); }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }
    string F(string n) => Path.Combine(_dir, n);
    static byte[] Weiss(int page, int dpi) { var px = new Pixmap(595 * dpi / 72, 842 * dpi / 72); px.Fill(255, 255, 255, 255); return PngCodec.Encode(px); }

    /// <summary>Seite 1: Akte.Person.Ort (eigener Wert), Telefon (auch auf Seite 2), Wahl „nein“. Seite 2: Akte.Person.Befund (erbt den Wert vom Elternfeld), Wahl „GEHEIMJA“.</summary>
    string Akte()
    {
        var f = F("akte.pdf");
        File.WriteAllBytes(f, Roh("",
            "<</Type/Catalog/Pages 2 0 R/Outlines 16 0 R/AcroForm<</Fields[6 0 R 10 0 R 13 0 R]/DR<</Font<</F1 5 0 R>>>>>>>>", // 1
            "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", // 2
            "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[8 0 R 11 0 R 14 0 R]>>", "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[9 0 R 12 0 R 15 0 R]>>", // 3, 4
            "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>", // 5
            "<</T(Akte)/TU(GEHEIMHINWEIS)/TM(GEHEIMEXPORT)/Kids[7 0 R]>>", // 6
            "<</T(Person)/Parent 6 0 R/FT/Tx/V(GEHEIMBEFUND)/DV(GEHEIMVORGABE)/RV(GEHEIMRICH)/Opt[(GEHEIMWAHL)]/I[0]/Kids[8 0 R 9 0 R]>>", // 7
            "<</Type/Annot/Subtype/Widget/Parent 7 0 R/T(Ort)/V(Berlin)/DV()/Opt[(Berlin)]/Rect[72 600 200 620]>>", // 8
            "<</Type/Annot/Subtype/Widget/Parent 7 0 R/T(Befund)/Rect[72 600 200 620]>>", // 9
            "<</T(Telefon)/FT/Tx/V(0301234)/TU(Rufnummer)/Kids[11 0 R 12 0 R]>>", "<</Type/Annot/Subtype/Widget/Parent 10 0 R/Rect[72 500 200 520]>>", "<</Type/Annot/Subtype/Widget/Parent 10 0 R/Rect[72 500 200 520]>>", // 10–12
            "<</T(Wahl)/FT/Btn/Ff 49152/V/GEHEIMJA/Opt[(nein)(GEHEIMOPTION)]/Kids[14 0 R 15 0 R]>>", // 13
            "<</Type/Annot/Subtype/Widget/Parent 13 0 R/AS/Off/AP<</N<</nein 19 0 R/Off 19 0 R>>>>/Rect[72 400 90 418]>>", "<</Type/Annot/Subtype/Widget/Parent 13 0 R/AS/GEHEIMJA/AP<</N<</GEHEIMJA 19 0 R/Off 19 0 R>>>>/Rect[72 400 90 418]>>", // 14, 15
            "<</Type/Outlines/First 17 0 R/Last 17 0 R/Count 1>>", "<</Title(GEHEIMKAPITEL)/Parent 16 0 R/Dest[4 0 R/Fit]/First 18 0 R/Last 18 0 R/Count 1>>", "<</Title(GEHEIMQUELLE)/Parent 17 0 R/A<</S/URI/URI(https://example.org/GEHEIM)>>>>", // 16–18
            Strom("/Type/XObject/Subtype/Form/BBox[0 0 18 18]", "0 0 18 18 re S"))); // 19
        return f;
    }

    [Fact(DisplayName = "B3 Feldbaum: Wert, Vorgabe, Auswahlliste und Hinweis des Elternfelds kommen nicht mit, wenn nur die Anzeige auf der entfernten Seite sie benutzt")]
    public void Entfernte_Seite()
    {
        var a = Akte();
        PdfTools.SelectPages(a, "1", F("s.pdf")); PdfTools.Rearrange([new(a, 0)], F("r.pdf")); var teile = PdfTools.Split(a, F("t"));
        foreach (var f in new[] { F("s.pdf"), F("r.pdf"), teile[0] })
        { Assert.Equal("Akte.Person.Ort=Berlin Telefon=0301234 Wahl=", Felder(f)); Assert.DoesNotContain("GEHEIM", Alles(f)); Assert.Equal("", Zeichen(f)); Assert.Contains("Rufnummer", Alles(f)); }
        // die andere Hälfte behält, was auf ihr zu sehen ist
        Assert.Equal("Akte.Person.Befund=GEHEIMBEFUND Telefon=0301234 Wahl=/GEHEIMJA", Felder(teile[1])); Assert.Equal("GEHEIMKAPITEL→1(GEHEIMQUELLE→0)", Zeichen(teile[1]));
        PdfTools.Rearrange([new(a, 1), new(a, 0)], F("o.pdf")); Assert.Equal("Akte.Person.Befund=GEHEIMBEFUND Akte.Person.Ort=Berlin Telefon=0301234 Wahl=/GEHEIMJA", string.Join(" ", Felder(F("o.pdf")).Split(' ').Order(StringComparer.Ordinal)));
    }

    [Fact(DisplayName = "B3 Feldbaum: Liegt ein Balken auf einem Feld, verschwindet dasselbe Feld auch von den anderen Seiten – und das wird genannt; unverdeckte Felder bleiben")]
    public void Balken_auf_Feld()
    {
        var a = Akte(); var l = new List<string>(); PdfTools.Redact(a, F("r.pdf"), [new RedactBox(1, 60, 842 - 525, 200, 30)], Weiss, verlust: l);
        Assert.Equal("Akte.Person.Ort=Berlin Wahl=", Felder(F("r.pdf"))); foreach (var w in new[] { "GEHEIM", "0301234", "Telefon", "Rufnummer" }) Assert.DoesNotContain(w, Alles(F("r.pdf")));
        Assert.Contains(l, v => v.Contains("Formularfelder auf geschwärzten Seiten") && v.Contains("anderen Seiten")); Assert.Equal(PdfBestand.Lesen(a).Verlust(new(true, Schwaerzen: true)), l);
        PdfTools.Redact(a, F("n.pdf"), [new RedactBox(1, 60, 20, 200, 30)], Weiss); Assert.Equal("Akte.Person.Ort=Berlin Telefon=0301234 Wahl=", Felder(F("n.pdf"))); Assert.DoesNotContain("GEHEIM", Alles(F("n.pdf")));
    }

    [Fact(DisplayName = "B3 Feldbaum: Erbt ein verdecktes Feld den Wert vom Elternfeld, verschwindet auch das Nachbarfeld mit demselben geerbten Wert")]
    public void Geerbter_Wert_verdeckt()
    {
        var f = F("erbe.pdf");
        File.WriteAllBytes(f, Roh("", "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[5 0 R]>>>>", "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>",
            "<</Type/Page/Parent 2 0 R/Resources<<>>/Annots[6 0 R]>>", "<</Type/Page/Parent 2 0 R/Rotate 90/Resources<<>>/Annots[7 0 R]>>", "<</T(Haupt)/FT/Tx/V(GEHEIM)/Kids[6 0 R 7 0 R]>>",
            "<</Type/Annot/Subtype/Widget/Parent 5 0 R/T(A)/Rect[72 600 200 620]>>", "<</Type/Annot/Subtype/Widget/Parent 5 0 R/T(B)/Rect[100 700 200 720]>>"));
        static byte[] Quer(int p, int dpi) { var px = new Pixmap(842 * dpi / 72, 595 * dpi / 72); px.Fill(255, 255, 255, 255); return PngCodec.Encode(px); }
        // um 90° gedreht liegt x=100–200, y=700–720 bei 700–720 von links und 100–200 von oben
        PdfTools.Redact(f, F("r.pdf"), [new RedactBox(1, 705, 120, 10, 10)], Quer); Assert.DoesNotContain("GEHEIM", Alles(F("r.pdf"))); Assert.Equal("", Felder(F("r.pdf")));
        PdfTools.Redact(f, F("n.pdf"), [new RedactBox(1, 110, 120, 10, 10)], Quer); Assert.Equal("Haupt.A=GEHEIM", Felder(F("n.pdf")));
    }

    [Fact(DisplayName = "B3 Feldbaum: Die Selbstprüfung findet Angaben entfernter Felder, Lesezeichen und Anlagen und gibt dann keine Datei aus")]
    public void Selbstpruefung()
    {
        HashSet<string> leer = [], x = ["GEHEIMKAPITEL"], feld = ["0301234"], anlage = ["a.txt"]; var a = Akte(); var v = Verwoben(F("v.pdf"));
        void Nein(string f, PdfWorte w, string was)
        {
            using var d = PdfSharp.Pdf.IO.PdfReader.Open(f, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Modify);
            Assert.Contains(was, Assert.Throws<PdfNichtLesbarException>(() => PdfTools.SchreibenGeprueft(d, F("x.pdf"), [], null, w)).Message); Assert.False(File.Exists(F("x.pdf")));
        }
        Nein(a, new(feld, leer, leer), "Formularfelds"); Nein(a, new(leer, x, leer), "Lesezeichens"); Nein(v, new(leer, leer, anlage), "Anlage");
        using var gut = PdfSharp.Pdf.IO.PdfReader.Open(a, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Modify); PdfTools.SchreibenGeprueft(gut, F("gut.pdf"), [], null, new(x, feld, anlage)); Assert.True(File.Exists(F("gut.pdf"))); // gleicher Text an anderer Stelle ist erlaubt
    }

    [Fact(DisplayName = "B3 Feldbaum: Gleiche Namen aus mehreren Dateien lösen keinen Fehlalarm aus")]
    public void Kein_Fehlalarm()
    {
        var a = Akte(); var b = F("b.pdf"); File.Copy(a, b);
        PdfTools.Rearrange([new(a, 0), new(b, 0), new(b, 1)], F("o.pdf")); Assert.Contains("Telefon=0301234", Felder(F("o.pdf"))); Assert.Contains("Telefon_2=0301234", Felder(F("o.pdf")));
    }
}
