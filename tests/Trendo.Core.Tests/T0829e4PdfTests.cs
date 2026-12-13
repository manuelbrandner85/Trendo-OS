using PdfSharp.Pdf.IO;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.Core.Tests.T0832PdfKernTests;

namespace Trendo.Core.Tests;

/// <summary>T-0829e4: verschachtelte Formularfelder mit vollem Namen, Feldlage wie angezeigt, ehrlicher Hinweis zu Skripten.</summary>
public class T0829e4PdfTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("trendo-t0829e4-").FullName;
    public T0829e4PdfTests() => PdfTools.EnsureFonts();
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }
    string F(string n) => Path.Combine(_dir, n);

    /// <summary>kunde(ort, plz) und kunde_2(ort); <paramref name="feld"/> hängt am Feld kunde.ort, <paramref name="katalog"/> am Dokument, <paramref name="form"/> am Formular.</summary>
    string Nest(string feld = "", string katalog = "", string form = "")
    {
        var f = F("nest.pdf");
        File.WriteAllBytes(f, Roh("", $"<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[5 0 R 6 0 R]/DA(/F1 12 Tf 0 g)/DR<</Font<</F1 10 0 R>>>>{form}>>{katalog}>>",
            "<</Type/Pages/Kids[3 0 R]/Count 1/MediaBox[0 0 595 842]>>", "<</Type/Page/Parent 2 0 R/Contents 4 0 R/Resources<</Font<</F1 10 0 R>>>>/Annots[7 0 R 8 0 R 9 0 R]>>", Strom("", T0832PdfKernTests.Text("Antrag")),
            "<</T(kunde)/Kids[7 0 R 8 0 R]>>", "<</T(kunde_2)/Kids[9 0 R]>>",
            $"<</Type/Annot/Subtype/Widget/Parent 5 0 R/T(ort)/FT/Tx/V(Ulm)/P 3 0 R/Rect[72 600 200 620]{feld}>>", "<</Type/Annot/Subtype/Widget/Parent 5 0 R/T(plz)/FT/Tx/P 3 0 R/Rect[72 560 200 580]>>",
            "<</Type/Annot/Subtype/Widget/Parent 6 0 R/T(ort)/FT/Tx/V(Bonn)/P 3 0 R/Rect[72 520 200 540]>>", "<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>"));
        return f;
    }

    [Fact(DisplayName = "T-0829e4: verschachtelte Felder heißen überall mit vollem Namen; der kurze Name gilt nur, wenn er eindeutig ist, sonst wird er gemeldet und nichts gefüllt")]
    public void Volle_namen()
    {
        var f = Nest(); string[] alle = ["kunde.ort", "kunde.plz", "kunde_2.ort"];
        Assert.Equal(alle, PdfFormular.Fields(f).Select(x => x.Name)); Assert.Equal(alle, PdfTools.Fields(f).Select(x => x.Name)); Assert.Equal(alle, PdfForm.Fields(f).Select(x => x.Name));
        var w = new Dictionary<string, string> { ["kunde_2.ort"] = "Köln", ["plz"] = "89073", ["ort"] = "FALSCH", ["gibtsnicht"] = "x" };
        var r = PdfFormular.Fill(f, F("a.pdf"), w); Assert.Equal(2, r.Filled); Assert.Equal(["ort", "gibtsnicht"], r.Unknown);
        Assert.Equal("kunde.ort=Ulm kunde.plz=89073 kunde_2.ort=Köln", T0829e2PdfTests.Felder(F("a.pdf")));
        Assert.Equal(["ort", "gibtsnicht"], PdfTools.Fill(f, F("b.pdf"), w)); Assert.Equal("kunde.ort=Ulm kunde.plz=89073 kunde_2.ort=Köln", T0829e2PdfTests.Felder(F("b.pdf")));
        Assert.Equal(["Ulm", "89073", "Hof"], PdfForm.Fields(PdfForm.Fill(f, new() { ["kunde_2.ort"] = "Hof", ["plz"] = "89073", ["ort"] = "FALSCH" })).Select(x => x.Value));
        Assert.Equal("Voll", PdfFormular.Zuordnen(alle, new Dictionary<string, string> { ["plz"] = "kurz", ["kunde.plz"] = "Voll" })["kunde.plz"]); // der volle Name geht vor
    }

    [Fact(DisplayName = "T-0829e4: Skripte einzelner Felder bleiben beim Zusammenstellen und werden nicht als Verlust gemeldet; Skripte des Dokuments und Berechnungsfolge schon")]
    public void Skripte()
    {
        var neu = new PdfEingriff(Neu: true); const string js = "<</S/JavaScript/JS(AFNumber_Format\\(2,0,0,0,\"\",true\\);)>>";
        var f = Nest(feld: $"/AA<</F {js}>>"); Assert.Empty(PdfBestand.Lesen(f).Verlust(neu)); PdfTools.SelectPages(f, "1", F("s.pdf"));
        using (var d = PdfReader.Open(F("s.pdf"), PdfDocumentOpenMode.Import)) Assert.Contains(d.Internals.GetAllObjects().OfType<PdfSharp.Pdf.PdfDictionary>(), o => o.Elements.ContainsKey("/AA"));
        Assert.Contains(PdfBestand.Lesen(f).Verlust(neu with { Schwaerzen = true }), v => v.Contains("Skripte")); // beim Schwärzen geht alles
        Assert.Contains("Skripte einzelner Felder bleiben", Assert.Single(PdfBestand.Lesen(Nest(form: "/CO[7 0 R]")).Verlust(neu)));
        Assert.Contains("ganzen Dokuments", Assert.Single(PdfBestand.Lesen(Nest(katalog: $"/OpenAction{js}")).Verlust(neu)));
    }
}
