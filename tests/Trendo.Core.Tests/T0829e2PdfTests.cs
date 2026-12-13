using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.Core.Tests.T0832PdfKernTests;

namespace Trendo.Core.Tests;

/// <summary>T-0829e2 (B3, W4): Formulare, Lesezeichen, Anlagen, Verweise und Ebenen überstehen Zusammenfügen, Ordnen, Teilen und Schwärzen –
/// und die Meldung bei Passwörtern sagt, welches Passwort nötig ist. Vorlagen als Rohbytes, je Falle die passende Dateiart.</summary>
public class T0829e2PdfTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0829e2-" + Guid.NewGuid().ToString("N")[..8]);
    public T0829e2PdfTests() { Directory.CreateDirectory(_dir); PdfTools.EnsureFonts(); }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }
    string F(string n) => Path.Combine(_dir, n);

    static PdfItem? W(PdfItem? i) => i is PdfReference r ? r.Value : i;
    static string S(PdfItem? i) => W(i) switch { PdfString s => s.Value, PdfStringObject s => s.Value, _ => "" };
    static byte[] Weiss(int page, int dpi) { var px = new Pixmap(595 * dpi / 72, 842 * dpi / 72); px.Fill(255, 255, 255, 255); return PngCodec.Encode(px); }
    /// <summary>Formularbaum unabhängig vom Produkt gelesen: voller Name = Wert (geerbt), Reihenfolge wie in der Datei. Jede Anzeige muss auf einer Seite stehen.</summary>
    internal static string Felder(string f)
    {
        using var d = PdfReader.Open(f, PdfDocumentOpenMode.Import); if (W(d.Internals.Catalog.Elements["/AcroForm"]) is not PdfDictionary form) return "";
        var anzeigen = d.Pages.Cast<PdfPage>().SelectMany(p => (W(p.Elements["/Annots"]) as PdfArray)?.Elements.Select(W) ?? []).ToHashSet(ReferenceEqualityComparer.Instance!); var l = new List<string>();
        void Geh(PdfItem? i, string name, string wert)
        {
            var x = (PdfDictionary)W(i)!; if (x.Elements.ContainsKey("/T")) name += (name.Length > 0 ? "." : "") + S(x.Elements["/T"]); if (x.Elements.ContainsKey("/V")) wert = W(x.Elements["/V"]) is PdfName n ? n.Value : S(x.Elements["/V"]);
            if (W(x.Elements["/Kids"]) is not PdfArray k) { Assert.Contains(x, anzeigen); l.Add($"{name}={wert}"); return; }
            foreach (var e in k.Elements) { Assert.Same(x, W(((PdfDictionary)W(e)!).Elements["/Parent"])); Geh(e, name, wert); }
        }
        foreach (var e in ((PdfArray)W(form.Elements["/Fields"])!).Elements) Geh(e, "", "");
        return string.Join(" ", l.Distinct());
    }

    /// <summary>Lesezeichen als Text: „Titel→Seite(Kinder)“, Seite 1-basiert, 0 = kein Ziel; „-“ vor den Kindern = zugeklappt.</summary>
    internal static string Zeichen(string f)
    {
        using var d = PdfReader.Open(f, PdfDocumentOpenMode.Import); var ids = d.Pages.Cast<PdfPage>().Select(p => p.Reference!.ObjectID).ToList();
        string Kinder(PdfDictionary o)
        {
            var l = new List<string>();
            for (var x = W(o.Elements["/First"]) as PdfDictionary; x is not null; x = W(x.Elements["/Next"]) as PdfDictionary)
            {
                var k = Kinder(x); var z = W(x.Elements["/Dest"]) is PdfArray a && a.Elements[0] is PdfReference r ? ids.IndexOf(r.ObjectID) + 1 : 0;
                l.Add($"{S(x.Elements["/Title"])}→{z}" + (k.Length > 0 ? $"{(x.Elements.GetInteger("/Count") < 0 ? "-" : "")}({k})" : ""));
            }
            return string.Join(" ", l);
        }
        return W(d.Internals.Catalog.Elements["/Outlines"]) is PdfDictionary w ? Kinder(w) : "";
    }
    internal static string Anlagen(string f)
    {
        using var d = PdfReader.Open(f, PdfDocumentOpenMode.Import);
        if (W((W((W(d.Internals.Catalog.Elements["/Names"]) as PdfDictionary)?.Elements["/EmbeddedFiles"]) as PdfDictionary)?.Elements["/Names"]) is not PdfArray n) return "";
        var l = new List<string>();
        for (var i = 0; i < n.Elements.Count; i += 2)
            l.Add($"{S(n.Elements[i])}:{System.Text.Encoding.Latin1.GetString(((PdfDictionary)W(((PdfDictionary)W(((PdfDictionary)W(n.Elements[i + 1])!).Elements["/EF"])!).Elements["/F"])!).Stream.UnfilteredValue)}");
        return string.Join(" ", l);
    }
    /// <summary>Einseitige PDF mit Feld „Kunde“ und Anlage a.txt.</summary>
    string Zweite(string wert)
    {
        var f = F($"zwei-{wert}.pdf");
        File.WriteAllBytes(f, Roh("", "<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[5 0 R]/DA(/F1 12 Tf 0 g)/DR<</Font<</F1 6 0 R>>>>>>/Names<</EmbeddedFiles<</Names[(a.txt) 7 0 R]>>>>>>",
            "<</Type/Pages/Kids[3 0 R]/Count 1/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Contents 4 0 R/Resources<</Font<</F1 6 0 R>>>>/Annots[5 0 R]>>", Strom("", T0832PdfKernTests.Text("Zweite")),
            $"<</Type/Annot/Subtype/Widget/T(Kunde)/FT/Tx/V({wert})/P 3 0 R/Rect[72 600 200 620]>>", "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>", "<</Type/Filespec/F(a.txt)/EF<</F 8 0 R>>>>", Strom("/Type/EmbeddedFile", "zweite Anlage")));
        return f;
    }

    [Fact(DisplayName = "B3: Zusammenfügen behält Formularfelder mit Werten (gleichnamige bleiben getrennt), Lesezeichen, beide Anlagen und interne Verweise")]
    public void Zusammenfuegen()
    {
        var a = Verwoben(F("a.pdf")); var b = Zweite("Schulz"); PdfTools.Merge([a, b], F("z.pdf"));
        Assert.Equal("Kunde=Meier Konto=GEHEIMFELD Kunde_2=Schulz", Felder(F("z.pdf")));
        Assert.Equal("GEHEIMTITEL→2", Zeichen(F("z.pdf"))); Assert.Equal("a (2).txt:zweite Anlage a.txt:GEHEIMANLAGE", Anlagen(F("z.pdf")));
        // weiter ausfüllbar, auch das umbenannte Feld der zweiten Datei
        PdfFormular.Fill(F("z.pdf"), F("voll.pdf"), new Dictionary<string, string> { ["Kunde_2"] = "Neu", ["Konto"] = "12" }); Assert.Equal("Kunde=Meier Konto=12 Kunde_2=Neu", Felder(F("voll.pdf")));
        PdfTools.Merge([b, b], F("doppelt.pdf")); Assert.Equal("Kunde=Schulz Kunde_2=Schulz", Felder(F("doppelt.pdf")));
    }

    [Fact(DisplayName = "B3: Umordnen behält alles und richtet Lesezeichen auf die neue Stelle; gelöschte Seiten nehmen ihr Feld, dessen Wert und ihr Lesezeichen mit, Anlagen bleiben beim Dokument")]
    public void Ordnen()
    {
        var a = Verwoben(F("a.pdf")); PdfTools.Rearrange([new(a, 2), new(a, 0, 90), new(a, 1)], F("o.pdf"));
        Assert.Equal("Kunde=Meier Konto=GEHEIMFELD", Felder(F("o.pdf")));
        Assert.Equal("GEHEIMTITEL→3", Zeichen(F("o.pdf"))); Assert.Equal("a.txt:GEHEIMANLAGE", Anlagen(F("o.pdf")));
        PdfTools.Rearrange([new(a, 0), new(a, 2)], F("w.pdf")); Assert.Equal("Kunde=", Felder(F("w.pdf"))); Assert.Equal("", Zeichen(F("w.pdf"))); Assert.Equal("a.txt:GEHEIMANLAGE", Anlagen(F("w.pdf"))); Assert.DoesNotContain("GEHEIM", Alles(F("w.pdf")).Replace("GEHEIMANLAGE", ""));
        PdfTools.Rearrange([new(a, 0), new(a, 0), new(a, 1), new(a, 2)], F("doppelt.pdf")); Assert.StartsWith("Kunde=Meier", Felder(F("doppelt.pdf"))); // dieselbe Seite zweimal: ein Feld, mehrere Anzeigen
    }

    [Fact(DisplayName = "B3: Teilen und Seiten auswählen behalten die Felder der erhaltenen Seiten; nach dem Schwärzen gibt es weder Formular noch Lesezeichen noch Anlagen")]
    public void Teilen_und_Schwaerzen()
    {
        var a = Verwoben(F("a.pdf")); var teile = PdfTools.Split(a, F("teile"));
        Assert.Equal(["Kunde=", "Kunde= Konto=GEHEIMFELD", ""], teile.Select(Felder)); Assert.Equal(["", "GEHEIMTITEL→1", ""], teile.Select(Zeichen));
        var bereiche = PdfTools.SplitRanges(a, F("bereiche"), "1-2; 3"); Assert.Equal(["Kunde=Meier Konto=GEHEIMFELD", ""], bereiche.Select(Felder));
        PdfTools.SelectPages(a, "2", F("s.pdf")); Assert.Equal("Kunde= Konto=GEHEIMFELD", Felder(F("s.pdf")));
        PdfTools.Redact(a, F("r3.pdf"), [new RedactBox(2, 60, 100, 300, 60)], Weiss); Assert.Equal("", Felder(F("r3.pdf")) + Zeichen(F("r3.pdf")) + Anlagen(F("r3.pdf"))); // beim Schwärzen kommt nichts davon mit
        PdfTools.Redact(a, F("r2.pdf"), [new RedactBox(1, 60, 100, 300, 60)], Weiss); Assert.Equal("", Felder(F("r2.pdf"))); Assert.DoesNotContain("GEHEIM", Alles(F("r2.pdf")));
    }

    /// <summary>Verschachtelte Lesezeichen (Umlaute, zugeklappt, Webadresse, benanntes Ziel), Felder „Adresse.Ort“ und „Adresse.Plz“, Optionsfeld mit zwei Anzeigen, ausgeblendete Ebene.</summary>
    string Baum()
    {
        var f = F("baum.pdf"); static string U(string s) => "<FEFF" + Convert.ToHexString(System.Text.Encoding.BigEndianUnicode.GetBytes(s)) + ">";
        File.WriteAllBytes(f, Roh("",
            "<</Type/Catalog/Pages 2 0 R/Outlines 10 0 R/Dests<</ende[4 0 R/Fit]>>/AcroForm<</Fields[15 0 R 18 0 R]/DR<</Font<</F1 5 0 R>>>>>>/OCProperties<</OCGs[21 0 R 22 0 R]/D<</OFF[22 0 R]/Order[21 0 R 22 0 R]>>>>>>", // 1
            "<</Type/Pages/Kids[3 0 R 4 0 R]/Count 2/MediaBox[0 0 595 842]>>", // 2
            "<</Type/Page/Parent 2 0 R/Contents 6 0 R/Resources<</Font<</F1 5 0 R>>/Properties<</M1 21 0 R/M2 22 0 R>>>>/Annots[16 0 R 19 0 R]>>", // 3
            "<</Type/Page/Parent 2 0 R/Contents 7 0 R/Resources<</Font<</F1 5 0 R>>>>/Annots[17 0 R 20 0 R]>>", // 4
            "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>", // 5
            Strom("", "/OC /M1 BDC " + T0832PdfKernTests.Text("Ebene an") + " EMC /OC /M2 BDC " + T0832PdfKernTests.Text("Ebene aus", 600) + " EMC"), Strom("", T0832PdfKernTests.Text("Blatt zwei")), "<<>>", "<<>>", // 6–9
            "<</Type/Outlines/First 11 0 R/Last 14 0 R/Count 3>>", // 10
            $"<</Title{U("Übersicht")}/Parent 10 0 R/Dest[3 0 R/XYZ 0 800 0]/Next 14 0 R/First 12 0 R/Last 13 0 R/Count -2>>", // 11
            "<</Title(Kapitel)/Parent 11 0 R/A<</S/GoTo/D/ende>>/Next 13 0 R>>", // 12
            "<</Title(Netz)/Parent 11 0 R/Prev 12 0 R/A<</S/URI/URI(https://example.org/)>>>>", // 13
            "<</Title(Schluss)/Parent 10 0 R/Prev 11 0 R/Dest/ende>>", // 14
            "<</T(Adresse)/FT/Tx/Kids[16 0 R 17 0 R]>>", // 15
            "<</Type/Annot/Subtype/Widget/Parent 15 0 R/T(Ort)/V(Berlin)/Rect[72 500 200 520]>>", "<</Type/Annot/Subtype/Widget/Parent 15 0 R/T(Plz)/V(10115)/Rect[72 500 200 520]>>", // 16, 17
            "<</T(Wahl)/FT/Btn/Ff 49152/V/ja/Kids[19 0 R 20 0 R]>>", // 18
            "<</Type/Annot/Subtype/Widget/Parent 18 0 R/AS/ja/AP<</N<</ja 23 0 R/Off 23 0 R>>>>/Rect[72 400 90 418]>>", "<</Type/Annot/Subtype/Widget/Parent 18 0 R/AS/Off/AP<</N<</nein 23 0 R/Off 23 0 R>>>>/Rect[72 400 90 418]>>", // 19, 20
            "<</Type/OCG/Name(An)>>", "<</Type/OCG/Name(Aus)>>", Strom("/Type/XObject/Subtype/Form/BBox[0 0 18 18]", "0 0 18 18 re S"))); // 21–23
        return f;
    }

    [Fact(DisplayName = "B3: Lesezeichen-Baum mit Umlauten, Unterpunkten, Webadresse und zugeklappten Zweigen; fehlt die Seite des Oberpunkts, rücken die Unterpunkte auf")]
    public void Lesezeichen_Baum()
    {
        var a = Baum(); PdfTools.Merge([Zweite("X"), a], F("z.pdf")); Assert.Equal("Übersicht→2-(Kapitel→3 Netz→0) Schluss→3", Zeichen(F("z.pdf"))); Assert.Contains("https://example.org/", Alles(F("z.pdf")));
        PdfTools.SelectPages(a, "2", F("s.pdf")); Assert.Equal("Kapitel→1 Schluss→1", Zeichen(F("s.pdf")));
        PdfTools.SelectPages(a, "1", F("t.pdf")); Assert.Equal("Übersicht→1-(Netz→0)", Zeichen(F("t.pdf")));
    }

    [Fact(DisplayName = "B3: zusammengesetzte Feldnamen, Optionsfelder über zwei Seiten und ausgeblendete Ebenen bleiben")]
    public void Feldbaum_und_Ebenen()
    {
        var a = Baum(); PdfTools.Rearrange([new(a, 1), new(a, 0)], F("o.pdf"));
        Assert.Equal("Adresse.Ort=Berlin Adresse.Plz=10115 Wahl=/ja", string.Join(" ", Felder(F("o.pdf")).Split(' ').Order(StringComparer.Ordinal)));
        using (var d = PdfReader.Open(F("o.pdf"), PdfDocumentOpenMode.Import))
        {
            var oc = (PdfDictionary)W(d.Internals.Catalog.Elements["/OCProperties"])!; Assert.Equal(2, ((PdfArray)W(oc.Elements["/OCGs"])!).Elements.Count);
            Assert.Equal(["Aus"], ((PdfArray)W(((PdfDictionary)W(oc.Elements["/D"])!).Elements["/OFF"])!).Elements.Select(x => S(((PdfDictionary)W(x)!).Elements["/Name"])));
        }
        PdfTools.SelectPages(a, "1", F("s.pdf")); Assert.DoesNotContain("10115", Alles(F("s.pdf"))); Assert.DoesNotContain("Blatt zwei", Alles(F("s.pdf"))); Assert.Equal("Adresse.Ort=Berlin Wahl=/ja", Felder(F("s.pdf")));
    }

    [Fact(DisplayName = "W4: Das richtige Öffnen-Passwort wird erkannt; die Meldung sagt, dass zum Ändern das Besitzer-Passwort nötig ist – falsches und fehlendes klar getrennt")]
    public void Passwoerter()
    {
        var a = Zweite("X"); PdfTools.Encrypt(a, F("p.pdf"), "auf", "chef");
        string Nein(Action x) => Assert.ThrowsAny<Exception>(x).Message;
        Assert.Contains("Besitzer-Passwort", Nein(() => PdfTools.Decrypt(F("p.pdf"), F("x.pdf"), "auf"))); Assert.Contains("stimmt nicht", Nein(() => PdfTools.Decrypt(F("p.pdf"), F("x.pdf"), "falsch")));
        Assert.Contains("Besitzer-Passwort", Nein(() => PdfTools.Encrypt(F("p.pdf"), F("x.pdf"), "neu", null, "auf")));
        Assert.Contains("mit einem Passwort geschützt", Nein(() => PdfTools.Merge([F("p.pdf"), a], F("x.pdf")))); Assert.Contains("p.pdf", Nein(() => PdfTools.Rotate(F("p.pdf"), F("x.pdf"), 90)));
        Assert.False(File.Exists(F("x.pdf"))); PdfTools.Decrypt(F("p.pdf"), F("offen.pdf"), "chef"); Assert.Equal(1, PdfTools.Read(F("offen.pdf")).Pages); Assert.False(PdfTools.Read(F("p.pdf"), "auf").NeedsPassword); Assert.True(PdfTools.Read(F("p.pdf"), "falsch").NeedsPassword);
    }
}
