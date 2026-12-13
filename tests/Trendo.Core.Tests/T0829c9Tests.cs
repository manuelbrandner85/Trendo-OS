using System.Text;
using Trendo.Core.Office;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c9: CSV-Spalten mit führenden Nullen – Mengen rechnen mit, Postleitzahlen behalten die Null.</summary>
public class T0829c9Tests
{
    static SheetDoc Lies(string text) { var p = Datei(); try { File.WriteAllText(p, text); return SheetFiles.ReadCsv(p); } finally { File.Delete(p); } }
    static string Datei() => Path.Combine(Path.GetTempPath(), "trendo-c9-" + Guid.NewGuid().ToString("N") + ".csv");
    static double Rechne(SheetDoc d, string formel) { var s = d.Sheets[0]; s.Set(0, 30, formel); var v = new SheetCalc(d).Value(s, 0, 30); Assert.True(v.IsNumber, formel); s.Clear(0, 30); return v.Number; }
    /// <summary>Je Spalte T (Text) oder Z (Zahl), gelesen an den Zellen mit Ziffern unter der Überschrift.</summary>
    static bool Text(SheetDoc d, int spalte) { var s = d.Sheets[0]; var c = new SheetCalc(d); return Enumerable.Range(1, s.MaxRow).Where(r => s.Raw(r, spalte).Length > 0).All(r => c.Value(s, r, spalte).Kind == CellValue.K.Text); }

    [Theory(DisplayName = "T-0829c9 Summe und Mittelwert zählen Mengen mit führender Null mit")]
    [InlineData("Artikel;Menge\na;05\nb;08\nc;10\nd;12", 35)] [InlineData("Artikel;Bestand\na;000120\nb;000075\nc;100000", 100195)] [InlineData("Tag;Minuten\na;00\nb;15\nc;30\nd;05", 50)] [InlineData("a;05\nb;08\nc;10\nd;12", 35)]
    [InlineData("Tag;Wert\na;05\nb;08", 13)] [InlineData("Tag;Anzahl Codes\na;00005\nb;00008", 13)] [InlineData("x;Rechnungsbetrag\na;00005\nb;00008", 13)] [InlineData("x;Lager\na;05\nb;Summe\nc;06", 11)] [InlineData("x;Soll\na;0170 1234567\nb;1", 1701234568)]
    [InlineData("x;PLZ\na;01067\nb;1,5", 1068.5)] [InlineData("x;Lager\na;00005\nb;1234567", 1234572)] [InlineData("Bank\nKonto 12\nStand heute\nArt;Menge\na;05\nb;08", 13)]
    public void SummeStimmt(string text, double soll) { var d = Lies(text); Assert.Equal(soll, Rechne(d, "=SUMME(B1:B20)")); Assert.Empty(CsvSpalten.AlsText(d.Sheets[0])); }

    [Fact(DisplayName = "T-0829c9 MITTELWERT über 05, 08, 10, 12 ist 8,75")]
    public void Mittel() => Assert.Equal(8.75, Rechne(Lies("Artikel;Menge\na;05\nb;08\nc;10\nd;12"), "=MITTELWERT(B2:B5)"));

    [Theory(DisplayName = "T-0829c9 Kennziffern: die ganze Spalte ist Text, auch Werte ohne führende Null")]
    [InlineData("PLZ")] [InlineData("Postleitzahl")] [InlineData("PLZ (Kunde)")] [InlineData("Kunden-Nr.")] [InlineData("Steuer-Nr.")] [InlineData("Steuer Nr.")] [InlineData("Nr.")] [InlineData("Artikelnummer")] [InlineData("KundenID")] [InlineData("kunden_id")] [InlineData("Barcode")] [InlineData("BLZ")] [InlineData("EAN")] [InlineData("TELEFON privat")] [InlineData("Fax")]
    public void Kennziffer(string kopf) { var d = Lies($"Name;{kopf};Menge\na;0106;01\nb;80331;02\nc;;03"); Assert.True(Text(d, 1)); Assert.Equal("0106", new SheetCalc(d).Display(d.Sheets[0], 1, 1)); Assert.Equal([1], CsvSpalten.AlsText(d.Sheets[0])); Assert.Equal(6, Rechne(d, "=SUMME(C2:C4)")); }

    [Theory(DisplayName = "T-0829c9 Ohne sprechende Überschrift: gleich lange Nummern ab 5 Stellen und Telefonform sind Text")]
    [InlineData("x;Ort\na;01067\nb;10115", true)] [InlineData("a;01067\nb;10115", true)] [InlineData("x;Ort\na;0106\nb;1011", false)] [InlineData("x;Kontakt\na;0170 1234567\nb;+49 171 7654321\nc;030/123456", true)] [InlineData("x;Kontakt\na;+491701234567\nb;+491707654321", true)]
    [InlineData("x;Kontakt\na;+10 000\nb;+20 000", false)] [InlineData("x;Artikelnummer\na;00123\nb;A-55", true)] [InlineData("x;Ort\na;10115\nb;80331", false)]
    public void OhneKopf(string text, bool alsText) => Assert.Equal(alsText ? [1] : [], CsvSpalten.AlsText(Lies(text).Sheets[0]));

    [Theory(DisplayName = "T-0829c9 Speichern und erneut öffnen: gleiche Spalten, gleiche Werte, gleiche Summe")]
    [InlineData("Name;PLZ;Menge;Telefon\na;01067;05;0170 1234567\nb;80331;08;+49 171 7654321\nc;10115;10;030 123456")] [InlineData("01067;05\n80331;08")] [InlineData("PLZ\n01067\n80331")] [InlineData("Bank\nKonto 12\nNr.;Menge\n001;05\n002;08")] [InlineData("x;Lager\na;000120\nb;000075")]
    public void HinUndZurueck(string text)
    {
        var d = Lies(text); var p = Datei(); static string Bild(SheetDoc x) { var s = x.Sheets[0]; var c = new SheetCalc(x); return string.Join("\n", Enumerable.Range(0, s.MaxRow + 1).Select(r => string.Join("|", Enumerable.Range(0, s.MaxCol + 1).Select(k => c.Value(s, r, k).Kind + ":" + c.Display(s, r, k))))); }
        try { SheetFiles.WriteCsv(d, d.Sheets[0], p); var e = SheetFiles.ReadCsv(p); Assert.Equal(Bild(d), Bild(e)); Assert.Equal(CsvSpalten.AlsText(d.Sheets[0]), CsvSpalten.AlsText(e.Sheets[0])); Assert.NotEmpty(CsvSpalten.AlsText(e.Sheets[0])); } finally { File.Delete(p); }
    }

    [Fact(DisplayName = "T-0829c9 Meldung nennt jede Spalte, „Als Zahl“ rechnet sie mit; gespeichert und neu geöffnet bleibt sie Zahl")]
    public void AlsZahl()
    {
        var d = Lies("PLZ;Nr.;Menge;Fax\n01067;001;05;0351 123456\n80331;002;08;089 123456"); var s = d.Sheets[0];
        Assert.Equal("Spalten A, B und D als Text übernommen, damit führende Nullen bleiben. Sie zählen in Summen nicht mit.", CsvSpalten.Meldung([0, 1, 3])); Assert.Equal("Spalte B als Text übernommen, damit führende Nullen bleiben. Sie zählt in Summen nicht mit.", CsvSpalten.Meldung([1]));
        Assert.Equal([0, 1, 3], CsvSpalten.AlsText(s)); CsvSpalten.AlsZahl(s, 1); Assert.Equal([0, 3], CsvSpalten.AlsText(s)); Assert.Equal(3, Rechne(d, "=SUMME(B2:B3)"));
        var p = Datei(); try { SheetFiles.WriteCsv(d, s, p); Assert.Equal([0, 3], CsvSpalten.AlsText(SheetFiles.ReadCsv(p).Sheets[0])); } finally { File.Delete(p); }
    }
}
