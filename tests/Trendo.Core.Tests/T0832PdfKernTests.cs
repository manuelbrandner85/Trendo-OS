using System.Globalization;
using System.IO.Compression;
using System.Text;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0832: Schwärzen und Herauslösen ohne Reste, verschlüsselte und präparierte PDFs. Die Vorlagen sind von Hand gebaut (Rohbytes),
/// damit jede Falle genau in der passenden Dateiart steckt.</summary>
public class T0832PdfKernTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0832-" + Guid.NewGuid().ToString("N")[..8]);
    public T0832PdfKernTests() { Directory.CreateDirectory(_dir); PdfTools.EnsureFonts(); }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }
    string F(string n) => Path.Combine(_dir, n);

    // ---------- Bausteine ----------

    /// <summary>PDF aus Objekt-Texten (Objekt 1 = Katalog) mit klassischem Querverweis. <paramref name="trailer"/>: zusätzliche Einträge im Trailer.</summary>
    internal static byte[] Roh(string trailer, params string[] objekte)
    {
        var l = Encoding.Latin1; using var ms = new MemoryStream(); var lage = new List<long>();
        void W(string s) => ms.Write(l.GetBytes(s));
        W("%PDF-1.7\n%âãÏÓ\n");
        for (var i = 0; i < objekte.Length; i++) { lage.Add(ms.Position); W($"{i + 1} 0 obj\n{objekte[i]}\nendobj\n"); }
        var x = ms.Position;
        W($"xref\n0 {objekte.Length + 1}\n0000000000 65535 f \n");
        foreach (var p in lage) W(p.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        W($"trailer\n<</Size {objekte.Length + 1}/Root 1 0 R{trailer}>>\nstartxref\n{x}\n%%EOF\n");
        return ms.ToArray();
    }

    internal static string Strom(string kopf, string inhalt, bool packen = true)
    {
        var b = Encoding.Latin1.GetBytes(inhalt);
        if (packen) { using var o = new MemoryStream(); using (var z = new ZLibStream(o, CompressionLevel.SmallestSize, true)) z.Write(b); b = o.ToArray(); kopf += "/Filter/FlateDecode"; }
        return $"<<{kopf}/Length {b.Length}>>\nstream\n{Encoding.Latin1.GetString(b)}\nendstream";
    }

    internal static string Text(string t, int y = 700) => $"BT /F1 18 Tf 72 {y} Td ({t}) Tj ET\n";

    /// <summary>Drei Seiten mit allem, was Seiten aneinander bindet: gemeinsames Formularfeld auf Seite 1 und 2, Feld nur auf Seite 2, Verweise zwischen den
    /// Seiten, Notiz, Lesezeichen, Anlage, Seitenvorschau, XMP – und gemeinsame Ressourcen mit einem Bild, das nur Seite 2 zeigt.</summary>
    internal static string Verwoben(string ziel)
    {
        var bild = string.Concat(Enumerable.Repeat("GEHEIMBILD-", 30))[..300];
        File.WriteAllBytes(ziel, Roh("/Info 20 0 R",
            "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[11 0 R 14 0 R]/DA(/F1 12 Tf 0 g)/DR 7 0 R>>/Outlines 15 0 R/Names<</EmbeddedFiles<</Names[(a.txt) 17 0 R]>>/Dests<</Names[(zwei)[4 0 R/Fit](drei)[5 0 R/Fit]]>>>>/Metadata 19 0 R>>", // 1
            "<</Type/Pages/Kids[3 0 R 4 0 R 5 0 R]/Count 3/MediaBox[0 0 595 842]/Resources 7 0 R>>", // 2
            "<</Type/Page/Parent 2 0 R/Contents 8 0 R/Annots[12 0 R 21 0 R 24 0 R 25 0 R]>>", // 3
            "<</Type/Page/Parent 2 0 R/Contents 9 0 R/Annots[13 0 R 14 0 R 22 0 R]/Thumb 23 0 R>>", // 4
            "<</Type/Page/Parent 2 0 R/Contents 10 0 R/Annots[26 0 R]>>", // 5
            "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>", // 6
            "<</Font<</F1 6 0 R>>/XObject<</Geheim 18 0 R>>>>", // 7
            Strom("", Text("Seite eins")), // 8
            Strom("", Text("GEHEIMTEXT") + "q 100 0 0 100 72 400 cm /Geheim Do Q\n"), // 9
            Strom("", Text("Seite drei")), // 10
            "<</T(Kunde)/FT/Tx/V(Meier)/Kids[12 0 R 13 0 R]>>", // 11
            "<</Type/Annot/Subtype/Widget/Parent 11 0 R/P 3 0 R/Rect[72 600 200 620]>>", // 12
            "<</Type/Annot/Subtype/Widget/Parent 11 0 R/P 4 0 R/Rect[72 600 200 620]/MK<</CA(GEHEIMKNOPF)>>>>", // 13
            "<</Type/Annot/Subtype/Widget/T(Konto)/FT/Tx/V(GEHEIMFELD)/P 4 0 R/Rect[72 560 200 580]>>", // 14
            "<</Type/Outlines/First 16 0 R/Last 16 0 R/Count 1>>", // 15
            "<</Title(GEHEIMTITEL)/Parent 15 0 R/Dest[4 0 R/Fit]>>", // 16
            "<</Type/Filespec/F(a.txt)/EF<</F 27 0 R>>>>", // 17
            Strom("/Type/XObject/Subtype/Image/Width 10/Height 10/ColorSpace/DeviceRGB/BitsPerComponent 8", bild), // 18
            Strom("/Type/Metadata/Subtype/XML", "<x>GEHEIMXMP</x>", false), // 19
            "<</Title(GEHEIMINFO)>>", // 20
            "<</Type/Annot/Subtype/Link/P 3 0 R/Rect[72 500 200 520]/Dest[4 0 R/XYZ 0 800 0]>>", // 21
            "<</Type/Annot/Subtype/Text/P 4 0 R/Rect[300 700 320 720]/Contents(GEHEIMNOTIZ)>>", // 22
            Strom("/Width 10/Height 10/ColorSpace/DeviceRGB/BitsPerComponent 8", bild.Replace("BILD", "DAUM")), // 23
            "<</Type/Annot/Subtype/Link/P 3 0 R/Rect[72 470 200 490]/A<</S/GoTo/D(zwei)>>>>", // 24
            "<</Type/Annot/Subtype/Link/P 3 0 R/Rect[72 440 200 460]/A<</S/GoTo/D(drei)>>>>", // 25
            "<</Type/Annot/Subtype/Link/P 5 0 R/Rect[72 440 200 460]/Dest[3 0 R/XYZ 10 700 0]>>", // 26
            Strom("/Type/EmbeddedFile", "GEHEIMANLAGE"))); // 27
        return ziel;
    }

    /// <summary>Alles, was in der Datei steht: Rohbytes, alle Zeichenketten und alle entpackten Datenströme.</summary>
    internal static string Alles(string f)
    {
        var sb = new StringBuilder(Encoding.Latin1.GetString(File.ReadAllBytes(f)));
        using var d = PdfReader.Open(f, PdfDocumentOpenMode.Import);
        void Geh(PdfItem? i)
        {
            switch (i)
            {
                case PdfString s: sb.Append('\n').Append(s.Value); break;
                case PdfStringObject s: sb.Append('\n').Append(s.Value); break;
                case PdfDictionary x: foreach (var (k, v) in x.Elements) { sb.Append(k); Geh(v); } if (x.Stream is { } st) sb.Append('\n').Append(Encoding.Latin1.GetString(st.UnfilteredValue)); break;
                case PdfArray a: foreach (var v in a.Elements) Geh(v); break;
            }
        }
        foreach (var o in d.Internals.GetAllObjects()) Geh(o);
        return sb.ToString();
    }

    static int SeitenObjekte(string f)
    {
        using var d = PdfReader.Open(f, PdfDocumentOpenMode.Import);
        return d.Internals.GetAllObjects().OfType<PdfDictionary>().Count(o => o.Elements.GetName("/Type") == "/Page");
    }

    static byte[] Weiss(int page, int dpi, double w = 595, double h = 842)
    {
        var px = new Pixmap((int)(w * dpi / 72), (int)(h * dpi / 72)); px.Fill(255, 255, 255, 255); return PngCodec.Encode(px);
    }

    /// <summary>Wohin zeigen die Verweise einer Seite (Seitenindex, −1 = kein Ziel)?</summary>
    static List<int> Ziele(string f, int seite)
    {
        using var d = PdfReader.Open(f, PdfDocumentOpenMode.Import);
        var ids = d.Pages.Cast<PdfPage>().Select(p => p.Reference!.ObjectID).ToList();
        if (d.Pages[seite].Elements.GetObject("/Annots") is not PdfArray a) return [];
        return [.. a.Elements.Select(e => (e is PdfReference r ? r.Value : e) as PdfDictionary).Where(x => x?.Elements.GetName("/Subtype") == "/Link")
            .Select(x => x!.Elements.GetObject("/Dest") is PdfArray z && z.Elements[0] is PdfReference p ? ids.IndexOf(p.ObjectID) : -1)];
    }

    // ---------- B2 Reste ----------

    [Fact(DisplayName = "B2: Schwärzen einer PDF mit Formular, Verweisen, Notiz, Lesezeichen, Anlage, Vorschau und XMP – von der geschwärzten Seite steht nichts mehr in der Datei")]
    public void Schwaerzen_ohne_Reste()
    {
        var a = Verwoben(F("a.pdf"));
        Assert.Equal(1, PdfTools.Redact(a, F("b.pdf"), [new RedactBox(1, 60, 100, 300, 60)], (p, dpi) => Weiss(p, dpi)));
        var alles = Alles(F("b.pdf"));
        Assert.DoesNotContain("GEHEIM", alles); Assert.Contains("Seite eins", alles); Assert.Contains("Seite drei", alles);
        Assert.Equal(3, SeitenObjekte(F("b.pdf")));
    }

    [Fact(DisplayName = "B2: Gelöschte Seiten und abgetrennte Teile – weder Seite noch Feldwert noch Bild der anderen Seiten bleiben zurück")]
    public void Loeschen_und_Teilen_ohne_Reste()
    {
        var a = Verwoben(F("a.pdf"));
        Assert.Equal(2, PdfTools.Rearrange([new(a, 0), new(a, 2)], F("ordnen.pdf")));
        Assert.Equal(2, PdfTools.SelectPages(a, "1,3", F("wahl.pdf")));
        var teile = PdfTools.SplitRanges(a, F("t"), "1; 3"); var je = PdfTools.Split(a, F("u"));
        Pdf.Extract(a, 1, 1, F("sys10.pdf"));
        foreach (var (f, n) in new[] { (F("ordnen.pdf"), 2), (F("wahl.pdf"), 2), (teile[0], 1), (teile[1], 1), (je[0], 1), (je[2], 1), (F("sys10.pdf"), 1) })
        {
            Assert.DoesNotContain("GEHEIM", Alles(f).Replace("GEHEIMANLAGE", "")); Assert.Equal(n, SeitenObjekte(f)); // Anlagen gehören zum ganzen Dokument und bleiben
        }
        Assert.Contains("GEHEIMTEXT", Alles(je[1])); Assert.Equal(1, SeitenObjekte(je[1]));
    }

    [Fact(DisplayName = "B2: Verweise zwischen übernommenen Seiten zeigen auf die neuen Seiten – auch über einen Namen; Verweise auf fehlende Seiten haben kein Ziel")]
    public void Verweise()
    {
        var a = Verwoben(F("a.pdf"));
        PdfTools.Rearrange([new(a, 2), new(a, 0)], F("b.pdf"));
        Assert.Equal([1], Ziele(F("b.pdf"), 0)); Assert.Equal([-1, -1, 0], Ziele(F("b.pdf"), 1));
        PdfTools.Merge([a, a], F("c.pdf"));
        Assert.Equal(6, SeitenObjekte(F("c.pdf")));
        Assert.Equal([1, 1, 2], Ziele(F("c.pdf"), 0)); Assert.Equal([4, 4, 5], Ziele(F("c.pdf"), 3)); Assert.Equal([3], Ziele(F("c.pdf"), 5));
    }

    [Fact(DisplayName = "B2: Schlägt die Selbstprüfung fehl, gibt es keine Datei und eine ehrliche Meldung – eine alte Datei am Ziel bleibt unberührt")]
    public void Selbstpruefung()
    {
        var a = Verwoben(F("a.pdf")); File.WriteAllText(F("b.pdf"), "alt");
        using var d = PdfReader.Open(a, PdfDocumentOpenMode.Import); using var ziel = new PdfDocument();
        ziel.AddPage(d.Pages[0]); // der alte Weg: zieht Seite 2 unsichtbar mit
        var e = Assert.Throws<PdfNichtLesbarException>(() => PdfTools.SchreibenGeprueft(ziel, F("b.pdf"), []));
        Assert.Contains("keine Datei", e.Message); Assert.Equal("alt", File.ReadAllText(F("b.pdf")));
        Assert.Equal(["a.pdf", "b.pdf"], Directory.GetFiles(_dir).Select(Path.GetFileName).Order());
    }

    [Fact(DisplayName = "B2: Ältere Fassungen (angehängte Änderungen) der Vorlage kommen nie mit")]
    public void Aeltere_Fassung()
    {
        var alt = Roh("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>", "<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]/Contents 4 0 R/Resources<</Font<</F1<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>>>>>>>", Strom("", Text("GEHEIMALT"), false));
        var l = Encoding.Latin1; var x = l.GetString(alt).LastIndexOf("xref\n0", StringComparison.Ordinal);
        var neu = "4 0 obj\n" + Strom("", Text("neuer Text"), false) + "\nendobj\n"; var at = alt.Length + neu.Length;
        File.WriteAllBytes(F("a.pdf"), [.. alt, .. l.GetBytes(neu + $"xref\n4 1\n{alt.Length:0000000000} 00000 n \ntrailer\n<</Size 5/Root 1 0 R/Prev {x}>>\nstartxref\n{at}\n%%EOF\n")]);
        PdfTools.SelectPages(F("a.pdf"), "1", F("b.pdf"));
        Assert.Contains("neuer Text", Alles(F("b.pdf"))); Assert.DoesNotContain("GEHEIMALT", Alles(F("b.pdf")));
    }

    // ---------- B1 Lage ----------

    /// <summary>Eine Seite mit frei wählbaren Seitenangaben.</summary>
    internal static byte[] Eine(string seite, string inhalt, string eltern = "") => Roh("", "<</Type/Catalog/Pages 2 0 R>>", $"<</Type/Pages/Kids[3 0 R]/Count 1{eltern}>>",
        $"<</Type/Page/Parent 2 0 R/Contents 4 0 R/Resources<</Font<</F1<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>>>>>{seite}>>", Strom("", inhalt));

    [Theory(DisplayName = "B1: Die geschwärzte Seite hat die Größe des sichtbaren Ausschnitts (CropBox, Drehung, Ursprung, geerbte Boxen)")]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]", "", 300, 400)]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/Rotate 90", "", 400, 300)]
    [InlineData("/MediaBox[50 60 650 860]", "", 600, 800)]
    [InlineData("", "/MediaBox[0 0 600 800]/CropBox[100 200 400 600]/Rotate 270", 400, 300)]
    [InlineData("/MediaBox[0 0 600 800]/CropBox[-50 -50 300 400]", "", 300, 400)]
    public void Lage(string seite, string eltern, double w, double h)
    {
        File.WriteAllBytes(F("a.pdf"), Eine(seite, Text("x"), eltern));
        PdfTools.Redact(F("a.pdf"), F("b.pdf"), [new RedactBox(0, 30, 40, 60, 50)], (p, dpi) => Weiss(p, dpi, w, h));
        using var d = PdfReader.Open(F("b.pdf"), PdfDocumentOpenMode.Import); var s = d.Pages[0];
        Assert.Equal(w, s.MediaBox.Width, 0.6); Assert.Equal(h, s.MediaBox.Height, 0.6); Assert.Equal(0, s.Rotate);
        Assert.False(s.Elements.ContainsKey("/CropBox") && s.Elements.GetRectangle("/CropBox").Width < w - 1);
    }

    // ---------- B5 Verschlüsselung direkt im Trailer ----------

    [Theory(DisplayName = "B5: Von MuPDF geschützte PDF (Verschlüsselung direkt im Trailer): mit richtigem Passwort echter Inhalt, sonst klare Ablehnung – in jedem Werkzeug")]
    [InlineData(true)]
    [InlineData(false)]
    public void MuPdf(bool aes256)
    {
        var a = F("mu.pdf"); File.WriteAllBytes(a, Convert.FromBase64String(aes256 ? T0832Vorlagen.MuPdfAes256 : T0832Vorlagen.MuPdfRc4));
        Assert.Matches(@"/Encrypt\s*<<", Encoding.Latin1.GetString(File.ReadAllBytes(a)));
        var i = PdfTools.Read(a); Assert.True(i.NeedsPassword); Assert.True(i.Encrypted);
        Assert.Equal(1, PdfTools.Read(a, "offen").Pages);
        PdfTools.Decrypt(a, F("auf.pdf"), "besitzer"); Assert.Contains("48616c6c6f", Alles(F("auf.pdf")).ToLowerInvariant()); // „Hallo“, MuPDF schreibt Text als Hexziffern
        Assert.ThrowsAny<Exception>(() => PdfTools.Decrypt(a, F("falsch.pdf"), "ganz falsch")); Assert.False(File.Exists(F("falsch.pdf")));
        var b = PdfWerkstattTests.TextPdf(F("b.pdf"), "B");
        void Abgelehnt(string name, Action<string> tu) { Assert.ThrowsAny<PdfReaderException>(() => tu(F(name))); Assert.False(File.Exists(F(name)), name); }
        Abgelehnt("1.pdf", o => PdfTools.Merge([a, b], o)); Abgelehnt("2.pdf", o => PdfTools.SelectPages(a, "1", o)); Abgelehnt("3.pdf", o => PdfTools.Rearrange([new(a, 0)], o));
        Abgelehnt("4.pdf", o => PdfTools.Rotate(a, o, 90)); Abgelehnt("5.pdf", o => PdfTools.Watermark(a, o, "X")); Abgelehnt("6.pdf", o => PdfTools.RemoveMeta(a, o));
        Abgelehnt("7.pdf", o => PdfTools.Compress(a, o, CompressLevel.Get("stark"))); Abgelehnt("8.pdf", o => PdfTools.Redact(a, o, [new RedactBox(0, 1, 1, 9, 9)], (p, d) => Weiss(p, d)));
        Abgelehnt("9.pdf", o => Pdf.Extract(a, 1, 1, o)); Abgelehnt("10.pdf", o => Pdf.Merge([a, b], o)); Abgelehnt("11.pdf", o => PdfFormular.Fill(a, o, new Dictionary<string, string>()));
        Assert.ThrowsAny<PdfReaderException>(() => ZugferdPdf.Extract(a)); Assert.ThrowsAny<PdfReaderException>(() => PdfTools.Split(a, F("t")));
    }

    [Fact(DisplayName = "B5: „Passwort entfernen“ bei einer PDF ohne Passwort sagt genau das, statt Erfolg zu melden")]
    public void Nicht_geschuetzt()
    {
        var a = PdfWerkstattTests.TextPdf(F("a.pdf"), "frei mit dem Wort /Encrypt im Text");
        var e = Assert.Throws<InvalidOperationException>(() => PdfTools.Decrypt(a, F("b.pdf"), "x"));
        Assert.Contains("kein Passwort", e.Message); Assert.False(File.Exists(F("b.pdf")));
        Assert.False(PdfTools.Read(a).Encrypted);
    }

    // ---------- B6 präparierte Dateien ----------

    public static TheoryData<string> Fallen => ["kreis", "kreis-tief", "selbst", "fächer", "klammern", "trailer", "objstm", "länge", "prev", "felder", "eltern", "geschützt"];

    internal static byte[] Falle(string art)
    {
        const string kat = "<</Type/Catalog/Pages 2 0 R>>"; const string seite = "<</Type/Page/Parent 2 0 R/MediaBox[0 0 100 100]>>";
        var tief = new string('[', 200_000) + new string(']', 200_000);
        switch (art)
        {
            case "kreis": return Roh("", kat, "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2>>", "<</Type/Pages/Parent 2 0 R/Kids[2 0 R]/Count 1>>", seite);
            case "kreis-tief": return Roh("", kat, "<</Type/Pages/Kids[3 0 R]/Count 1>>", "<</Type/Pages/Kids 4 0 R/Count 1>>", "[5 0 R]", "<</Kids[3 0 R]/Count 1>>");
            case "selbst": return Roh("", kat, "<</Type/Pages/Kids[2 0 R]/Count 1>>");
            case "fächer": return Roh("", [kat, .. Enumerable.Range(2, 40).Select(i => $"<</Type/Pages/Count 2/Kids[{i + 1} 0 R {i + 1} 0 R]>>"), seite]);
            case "klammern": return Roh("", kat, "<</Type/Pages/Kids[3 0 R]/Count 1>>", seite, tief);
            case "trailer": return Roh("/X" + tief, kat, "<</Type/Pages/Kids[3 0 R]/Count 1>>", seite);
            case "länge": return Roh("", kat, "<</Type/Pages/Kids[3 0 R]/Count 1>>", seite, "<</Length 5 0 R>>\nstream\nx\nendstream", "<</Length 4 0 R>>\nstream\nx\nendstream");
            case "felder": return Roh("", "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[4 0 R]>>>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>", seite, "<</T(a)/Kids[5 0 R]>>", "<</T(b)/Parent 4 0 R/Kids[4 0 R]>>");
            case "eltern": return Roh("", "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[4 0 R]>>>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>", seite, "<</T(a)/FT/Tx/Parent 5 0 R>>", "<</T(b)/Parent 4 0 R>>");
            case "prev":
                {
                    var s = Encoding.Latin1.GetString(Roh("/Prev 0000", kat, "<</Type/Pages/Kids[3 0 R]/Count 1>>", seite));
                    return Encoding.Latin1.GetBytes(s.Replace("/Prev 0000", "/Prev " + s.LastIndexOf("xref\n0", StringComparison.Ordinal).ToString("0000", CultureInfo.InvariantCulture)));
                }
            case "geschützt": return ObjektstromFalle(tief[150_000..250_000], verschluesselt: true);
            default: return ObjektstromFalle(tief, false);
        }
    }

    /// <summary>Verschachtelung gepackt in einem Objektstrom; <paramref name="verschluesselt"/>: RC4 40 Bit ohne Öffnen-Passwort (PDF 1.7, 7.6.3).</summary>
    static byte[] ObjektstromFalle(string tief, bool verschluesselt)
    {
        var l = Encoding.Latin1; using var ms = new MemoryStream(); void W(string t) => ms.Write(l.GetBytes(t));
        var pad = Convert.FromHexString("28BF4E5E4E758A4164004E56FFFA01082E2E00B6D0683E802F0CA9FE6453697A");
        static byte[] Rc4(byte[] k, byte[] d)
        {
            var s = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray(); for (int i = 0, j = 0; i < 256; i++) { j = j + s[i] + k[i % k.Length] & 255; (s[i], s[j]) = (s[j], s[i]); }
            var r = new byte[d.Length]; for (int n = 0, i = 0, j = 0; n < d.Length; n++) { i = i + 1 & 255; j = j + s[i] & 255; (s[i], s[j]) = (s[j], s[i]); r[n] = (byte)(d[n] ^ s[s[i] + s[j] & 255]); }
            return r;
        }
        var id = new byte[16]; var o = Rc4(System.Security.Cryptography.MD5.HashData(pad)[..5], pad); var key = System.Security.Cryptography.MD5.HashData([.. pad, .. o, 0xFC, 0xFF, 0xFF, 0xFF, .. id])[..5];
        string Geheim(int nr, string strom)
        {
            if (!verschluesselt) return strom;
            var b = l.GetBytes(strom); var an = strom.IndexOf("stream\n", StringComparison.Ordinal) + 7; var bis = strom.LastIndexOf("\nendstream", StringComparison.Ordinal);
            return l.GetString([.. b[..an], .. Rc4(System.Security.Cryptography.MD5.HashData([.. key, (byte)nr, 0, 0, 0, 0])[..10], b[an..bis]), .. b[bis..]]);
        }
        W("%PDF-1.7\n"); var p1 = ms.Position; W("1 0 obj\n<</Type/Catalog/Pages 2 0 R>>\nendobj\n"); var p2 = ms.Position; W("2 0 obj\n<</Type/Pages/Kids[3 0 R]/Count 1>>\nendobj\n"); var p3 = ms.Position; W("3 0 obj\n<</Type/Page/Parent 2 0 R/MediaBox[0 0 100 100]>>\nendobj\n");
        var p4 = ms.Position; W("4 0 obj\n" + Geheim(4, Strom("/Type/ObjStm/N 1/First 4", "5 0 " + tief)) + "\nendobj\n"); var p7 = ms.Position;
        if (verschluesselt) W($"7 0 obj\n<</Filter/Standard/V 1/R 2/P -4/O<{Convert.ToHexString(o)}>/U<{Convert.ToHexString(Rc4(key, pad))}>>>\nendobj\n");
        var p6 = ms.Position; var t = new StringBuilder(); void E(int a, long b, int c) { t.Append((char)a).Append((char)(b >> 16 & 255)).Append((char)(b >> 8 & 255)).Append((char)(b & 255)).Append((char)c); }
        E(0, 0, 0); E(1, p1, 0); E(1, p2, 0); E(1, p3, 0); E(1, p4, 0); E(2, 4, 0); E(1, p6, 0); E(verschluesselt ? 1 : 0, p7, 0);
        W("6 0 obj\n" + Strom("/Type/XRef/Size 8/W[1 3 1]/Root 1 0 R" + (verschluesselt ? $"/Encrypt 7 0 R/ID[<{Convert.ToHexString(id)}><{Convert.ToHexString(id)}>]" : ""), t.ToString()) + $"\nendobj\nstartxref\n{p6}\n%%EOF\n");
        return ms.ToArray();
    }

    [Theory(DisplayName = "B6: Eine präparierte PDF, die sich „bild.png“ nennt, beendet Trendo nicht – Briefkopf-Foto, Rechnungslogo, Unterschrift")]
    [InlineData("kreis")]
    [InlineData("klammern")]
    public void Als_Bild_getarnt(string art)
    {
        var bild = F("bild.png"); File.WriteAllBytes(bild, Falle(art));
        Assert.Contains("bild.png", Assert.Throws<PdfNichtLesbarException>(() => PdfOeffner.Bild(bild)).Message);
        using (var ms = new MemoryStream(Falle(art))) Assert.Throws<PdfNichtLesbarException>(() => PdfOeffner.Bild(ms));
        Assert.DoesNotContain(Directory.GetFiles(Quelle, "*.cs", SearchOption.AllDirectories), f => !f.EndsWith("PdfOeffner.cs", StringComparison.Ordinal) && File.ReadAllText(f) is var t
            && (t.Contains("XImage.FromFile(", StringComparison.Ordinal) || t.Contains("XImage.FromStream(", StringComparison.Ordinal) || t.Contains("PdfReader.Open(", StringComparison.Ordinal) && !f.EndsWith("ZugferdPdf.cs", StringComparison.Ordinal)));
    }

    /// <summary>Quelltext von Trendo (src) – damit kein neuer Weg an der Prüfung vorbei entsteht.</summary>
    static string Quelle { get { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d is not null && !Directory.Exists(Path.Combine(d.FullName, "src", "Trendo.Core"))) d = d.Parent; return Path.Combine(d!.FullName, "src"); } }

    [Fact(DisplayName = "B6: Derselbe Aufbau mit harmlosem Objektstrom ist lesbar – offen und geschützt")]
    public void Objektstrom_harmlos()
    {
        foreach (var v in new[] { false, true }) { File.WriteAllBytes(F("a.pdf"), ObjektstromFalle("[[1 2]]", v)); var i = PdfTools.Read(F("a.pdf")); Assert.Equal(1, i.Pages); Assert.Equal(v, i.Encrypted); }
    }

    [Theory(DisplayName = "B6: Präparierte PDF wird vor PDFsharp erkannt und mit Dateiname abgelehnt – auf jedem Weg, ohne Absturz und ohne Hänger")]
    [MemberData(nameof(Fallen))]
    public void Praepariert(string art)
    {
        var a = F("falle.pdf"); File.WriteAllBytes(a, Falle(art)); var b = PdfWerkstattTests.TextPdf(F("b.pdf"), "B");
        void Abgelehnt(Action<string> tu)
        {
            var e = Assert.Throws<PdfNichtLesbarException>(() => tu(F("aus.pdf"))); Assert.Contains("falle.pdf", e.Message); Assert.False(File.Exists(F("aus.pdf")));
        }
        Abgelehnt(_ => PdfTools.Read(a)); Abgelehnt(o => PdfTools.Merge([b, a], o)); Abgelehnt(o => PdfTools.SelectPages(a, "1", o)); Abgelehnt(o => PdfTools.Rearrange([new(a, 0)], o));
        Abgelehnt(_ => PdfTools.Split(a, F("t"))); Abgelehnt(_ => PdfTools.SplitRanges(a, F("t"), "1")); Abgelehnt(o => PdfTools.Rotate(a, o, 90)); Abgelehnt(o => PdfTools.Watermark(a, o, "X"));
        Abgelehnt(o => PdfTools.Stamp(a, o, "X")); Abgelehnt(o => PdfTools.PageNumbers(a, o)); Abgelehnt(o => PdfTools.Compress(a, o, CompressLevel.Get("stark"))); Abgelehnt(o => PdfTools.RemoveMeta(a, o));
        Abgelehnt(_ => PdfTools.ReadMeta(a)); Abgelehnt(o => PdfTools.Encrypt(a, o, "pw")); Abgelehnt(o => PdfTools.Decrypt(a, o, art == "geschützt" ? "" : "pw")); Abgelehnt(_ => PdfTools.Annotations(a, 0));
        Abgelehnt(_ => PdfTools.Fields(a)); Abgelehnt(o => PdfTools.Fill(a, o, new Dictionary<string, string>())); Abgelehnt(_ => PdfTools.PageRotation(a, 0));
        Abgelehnt(o => PdfTools.Redact(a, o, [new RedactBox(0, 1, 1, 9, 9)], (p, d) => Weiss(p, d)));
        Abgelehnt(_ => PdfFormular.Fields(a)); Abgelehnt(o => PdfFormular.Fill(a, o, new Dictionary<string, string>())); Abgelehnt(o => PdfFormular.AddFields(a, o, [new FormFieldSpec("x", "text", 0, 1, 1, 9, 9)]));
        Abgelehnt(o => Pdf.Merge([b, a], o)); Abgelehnt(o => Pdf.Extract(a, 1, 1, o)); Abgelehnt(_ => ZugferdPdf.Extract(a)); Abgelehnt(_ => ZugferdPdf.Metadata(a));
    }

    [Fact(DisplayName = "B6: Kein Müll, kein Abschneiden, kein leerer Inhalt bringt etwas anderes als eine klare Meldung mit Dateiname")]
    public void Beschaedigt()
    {
        var gut = File.ReadAllBytes(Verwoben(F("gut.pdf"))); var rnd = new Random(3);
        var proben = new List<byte[]> { Array.Empty<byte>(), Encoding.ASCII.GetBytes("Hallo"), gut[..(gut.Length / 2)], gut[..^40], Roh(""), Roh("", "<</Type/Catalog>>"), Roh("", "<</Type/Catalog/Pages 9 0 R>>"), Roh("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Kids[7 0 R]/Count 1>>"), Roh("", "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Count 1>>") };
        for (var i = 0; i < 300; i++) { var k = (byte[])gut.Clone(); for (var j = 0; j < 4; j++) k[rnd.Next(k.Length)] = (byte)rnd.Next(256); proben.Add(k); }
        foreach (var p in proben)
        {
            File.WriteAllBytes(F("kaputt.pdf"), p);
            foreach (var tu in new Action[] { () => PdfTools.Read(F("kaputt.pdf")), () => PdfTools.SelectPages(F("kaputt.pdf"), "1", F("o.pdf")), () => PdfTools.Rotate(F("kaputt.pdf"), F("o.pdf"), 90) })
                if (Record.Exception(tu) is { } e) { Assert.IsType<PdfNichtLesbarException>(e); Assert.Contains("kaputt.pdf", e.Message); }
        }
    }

    [Fact(DisplayName = "B6: Normale Tiefe, viele Seiten und mehrstufiger Seitenbaum werden weiter gelesen")]
    public void Normales_bleibt()
    {
        var objekte = new List<string> { "<</Type/Catalog/Pages 2 0 R>>", "<</Type/Pages/Count 900/Kids[" + string.Concat(Enumerable.Range(0, 30).Select(i => $"{3 + i} 0 R ")) + "]/MediaBox[0 0 200 300]>>" };
        for (var i = 0; i < 30; i++) objekte.Add("<</Type/Pages/Parent 2 0 R/Count 30/Kids[" + string.Concat(Enumerable.Range(0, 30).Select(j => $"{33 + i * 30 + j} 0 R ")) + "]>>");
        for (var i = 0; i < 900; i++) objekte.Add($"<</Type/Page/Parent {3 + i / 30} 0 R/X{new string('[', 40)}{new string(']', 40)}>>");
        File.WriteAllBytes(F("a.pdf"), Roh("", [.. objekte]));
        Assert.Equal(900, PdfTools.Read(F("a.pdf")).Pages); PdfTools.Rotate(F("a.pdf"), F("b.pdf"), 90); Assert.Equal(90, PdfTools.PageRotation(F("b.pdf"), 899));
    }
}
