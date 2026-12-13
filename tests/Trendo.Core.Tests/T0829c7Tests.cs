using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Trendo.Core.Business;

using Trendo.Core.Office;
using Trendo.Core.Print3D;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c7: Folgepunkte zu Runden, CSV und E-Rechnung.</summary>
public class T0829c7Tests
{
    static CellValue F(string formel) { var doc = new SheetDoc(); doc.Sheets[0].Set(0, 0, formel); return new SheetCalc(doc).Value(doc.Sheets[0], 0, 0); }
    static string Csv(byte[] inhalt)
    {
        var p = Path.Combine(Path.GetTempPath(), "trendo-c7-" + Guid.NewGuid().ToString("N") + ".csv");
        try { File.WriteAllBytes(p, inhalt); var s = SheetFiles.ReadCsv(p).Sheets[0]; return string.Join(" / ", Enumerable.Range(0, s.MaxRow + 1).Select(r => string.Join(" | ", Enumerable.Range(0, s.MaxCol + 1).Select(c => s.Get(r, c)?.Raw ?? "")).TrimEnd(' ', '|'))); } finally { File.Delete(p); }
    }

    // ---------- 1 ----------
    [Theory(DisplayName = "T-0829c7 (1) CSV: langer Vorspann und wenige Buchungen werden trotzdem in Spalten getrennt")]
    [InlineData("Musterbank\nKonto 123\nInhaber Muster\nZeitraum Januar\nStand heute\nDatum;Text;Betrag\n1.1.;Miete, kalt;-500,00", "Musterbank / Konto 123 / Inhaber Muster / Zeitraum Januar / Stand heute / Datum | Text | Betrag / 1.1. | Miete, kalt | -500,00")]
    [InlineData("Bank\nKonto\nSaldo 1.234,50 EUR\nMuster, Eva\nUlm\n\nDatum\tBetrag\n1.1.\t5,00\n2.1.\t6,00", "Bank / Konto / Saldo 1.234,50 EUR / Muster, Eva / Ulm /  / Datum | Betrag / 1.1. | 5,00 / 2.1. | 6,00")]
    [InlineData("A\nB\nC\nD\nE\na;b\n1;2\nEnde\nSumme 3\nF", "A / B / C / D / E / a | b / 1 | 2 / Ende / Summe 3 / F")]
    public void Vorspann(string text, string soll) => Assert.Equal(soll, Csv(Encoding.UTF8.GetBytes(text)));

    [Theory(DisplayName = "T-0829c7 (1) CSV: eine Spalte bleibt eine Spalte, Kommadateien bleiben Kommadateien")]
    [InlineData("Titel\n19,99\n5,00\nMüller, Hans\nMeier, Eva", "Titel / 19,99 / 5,00 / Müller, Hans / Meier, Eva")] [InlineData("19,99\n5,00\n7,50", "19,99 / 5,00 / 7,50")] [InlineData("Müller, Hans\nMeier, Eva", "Müller, Hans / Meier, Eva")]
    [InlineData("Eins\nZwei; drei\nVier\nFünf\nSechs", "Eins / Zwei; drei / Vier / Fünf / Sechs")] [InlineData("id,text\n1,a;b\n2,c;d\n3,e\n4,f\n5,g\n6,h", "id | text / 1 | a;b / 2 | c;d / 3 | e / 4 | f / 5 | g / 6 | h")]
    public void KeinTrenner(string text, string soll) => Assert.Equal(soll, Csv(Encoding.UTF8.GetBytes(text)));

    // ---------- 2 ----------
    static (RechnungsBuch Buch, Vorgang V) Beleg(params Position[] pos)
    {
        var b = Rechnungen.Beispiel(new DateOnly(2026, 1, 15)); var v = b.Vorgaenge[0]; v.Positionen = [.. pos]; v.Nummer = "RE-2026-001"; return (b, v);
    }

    [Theory(DisplayName = "T-0829c7 (2) E-Rechnung mit Rabatt: Einzelpreis ungerundet, Nachlass je Position (BG-27), Menge × Preis − Nachlass = Zeilensumme")]
    [InlineData(true)] [InlineData(false)]
    public void Positionsnachlass(bool xrechnung)
    {
        var pos = new List<Position>();
        foreach (var menge in new[] { 1m, 3m, 1000m, 2.5m, -2m }) foreach (var preis in new[] { 0.99m, 33.33m, 85m, 0.05m }) foreach (var rabatt in new[] { 0m, 10m, 12.5m, 33.33m, 100m }) pos.Add(new Position { Text = $"P{pos.Count}", Menge = menge, Preis = preis, Rabatt = rabatt, Ust = pos.Count % 2 == 0 ? 19 : 7 });
        var (b, v) = Beleg([.. pos]); var xml = Rechnungen.ERechnungXml(b, v, xrechnung); var x = XDocument.Load(new MemoryStream(xml)); decimal D(XElement e) => decimal.Parse(e.Value, CultureInfo.InvariantCulture);
        XElement? E(XElement w, string n) => w.Descendants().FirstOrDefault(e => e.Name.LocalName == n); var zeilen = x.Descendants().Where(e => e.Name.LocalName == "IncludedSupplyChainTradeLineItem").ToList(); Assert.Equal(pos.Count, zeilen.Count);
        for (var i = 0; i < pos.Count; i++)
        {
            var (p, z) = (pos[i], zeilen[i]); var preis = D(E(E(z, "NetPriceProductTradePrice")!, "ChargeAmount")!); Assert.Equal(p.Preis, preis); decimal nachlass = 0;
            var abzug = E(E(z, "SpecifiedLineTradeSettlement")!, "SpecifiedTradeAllowanceCharge"); Assert.Equal(p.Rabatt != 0 && Rechnungen.PosNetto(p) != Geld.Runden(p.Menge * p.Preis), abzug is not null);
            if (abzug is not null)
            {
                var betrag = D(E(abzug, "ActualAmount")!); Assert.True(betrag > 0); nachlass = E(abzug, "Indicator")!.Value == "true" ? -betrag : betrag; Assert.Equal("Rabatt", E(abzug, "Reason")!.Value);
                Assert.Equal(p.Rabatt, D(E(abzug, "CalculationPercent")!)); Assert.InRange(Math.Abs(D(E(abzug, "BasisAmount")!) * p.Rabatt / 100 - betrag), 0, 0.02m);
            }
            Assert.Equal(Rechnungen.PosNetto(p), D(E(z, "LineTotalAmount")!)); Assert.Equal(Rechnungen.PosNetto(p), Geld.Runden(p.Menge * preis) - nachlass);
        }
        var g = ERechnung.ReadDetailed(xml); var s = Rechnungen.Summe(v); Assert.Equal((s.Netto, s.Steuer, s.Brutto), (g.Net, g.Vat, g.Gross)); Assert.Equal(pos.Select(Rechnungen.PosNetto), g.Lines.Select(l => l.NettoGesamt)); Assert.All(g.Lines.Zip(pos).Where(x => Rechnungen.PosNetto(x.Second) != Geld.Runden(x.Second.Menge * x.Second.Preis)), x => Assert.Equal(x.Second.Rabatt, x.First.Rabatt));
    }

    // ---------- 3 ----------
    [Fact(DisplayName = "T-0829c7 (3) Netto aus Brutto, Filamentkosten und Briefsumme runden halbe Cent auf; die Briefsumme ist die Summe der gezeigten Zeilen")]
    public void Cent()
    {
        Assert.Equal(0.13m, new Entry(default, "x", 0.15m, VatRate: 20m).Net); Assert.Equal(-0.13m, new Entry(default, "x", -0.15m, VatRate: 20m).Net); // 0,125
        Assert.Equal(1.01, new SliceInfo(true, 1, 50.25, 1, false).Euro(20)); Assert.Equal(0.13, new SliceInfo(true, 1, 5, 1, false).Euro(25));
        var brief = TypstDoc.Letter("R", "T", [(1.5m, "a", 0.03m), (1.5m, "b", 0.03m), (1.5m, "c", 0.03m)]); Assert.Equal(3, brief.Split("[0,05 €]").Length - 1); Assert.Contains("0,15 €", brief.Split("Gesamt: ")[1]);
    }

    // ---------- 4, 6 ----------
    [Theory(DisplayName = "T-0829c7 (4, 6) GANZZAHL wie KÜRZEN mit der gezeigten Dezimalzahl, Extremwerte beim Auf- und Vielfachrunden")]
    [InlineData("=GANZZAHL(8,2*100)", 820)] [InlineData("=GANZZAHL(-8,2*100)", -820)] [InlineData("=GANZZAHL(2,9)", 2)] [InlineData("=GANZZAHL(-2,1)", -3)] [InlineData("=GANZZAHL(-1E-40)", -1)] [InlineData("=GANZZAHL(1E-40)", 0)] [InlineData("=GANZZAHL(1E20)", 1e20)] [InlineData("=GANZZAHL(0)", 0)] [InlineData("=GANZZAHL(123456789012345,5)", 123456789012345)]
    [InlineData("=AUFRUNDEN(1E-40;2)", 0.01)] [InlineData("=AUFRUNDEN(-1E-40;2)", -0.01)] [InlineData("=AUFRUNDEN(5;-20)", 1e20)] [InlineData("=AUFRUNDEN(0;-400)", 0)] [InlineData("=ABRUNDEN(1E-40;2)", 0)] [InlineData("=ABRUNDEN(5;-400)", 0)] [InlineData("=RUNDEN(5;-400)", 0)] [InlineData("=AUFRUNDEN(5;400)", 5)]
    [InlineData("=VRUNDEN(1E-14;3E-15)", 9e-15)] [InlineData("=VRUNDEN(6,05;0,1)", 6.1)] [InlineData("=VRUNDEN(10;3)", 9)] [InlineData("=VRUNDEN(-10;-3)", -9)] [InlineData("=VRUNDEN(1E-300;3E-301)", 9e-301)] [InlineData("=VRUNDEN(1E20;3)", 1e20)]
    public void Extrem(string formel, double soll) { var v = F(formel); Assert.True(v.IsNumber, $"{formel}: {v}"); Assert.Equal(soll, v.Number); }

    [Theory(DisplayName = "T-0829c7 (6) Aufrunden auf eine unendlich große Stelle bleibt #ZAHL!")]
    [InlineData("=AUFRUNDEN(5;-400)")] [InlineData("=AUFRUNDEN(-5;-400)")]
    public void ZuGross(string formel) { var v = F(formel); Assert.True(v.IsError); Assert.Equal("#ZAHL!", v.Text); }

    // ---------- 5 ----------
    [Fact(DisplayName = "T-0829c7 (5) CSV in Windows-1252, UTF-8 mit und ohne Kennung und UTF-16: Umlaute, ß und € stimmen")]
    public void Zeichensatz()
    {
        const string text = "Straße;Größe\nÄpfel – „süß“;5 €"; const string soll = "Straße | Größe / Äpfel – „süß“ | 5 €"; var ansi = CodePagesEncodingProvider.Instance.GetEncoding(1252)!;
        Assert.Equal(soll, Csv(ansi.GetBytes(text))); Assert.Equal(soll, Csv(new UTF8Encoding(false).GetBytes(text)));
        foreach (Encoding e in new Encoding[] { new UTF8Encoding(true), Encoding.Unicode, Encoding.BigEndianUnicode }) Assert.Equal(soll, Csv([.. e.GetPreamble(), .. e.GetBytes(text)]));
        Assert.Equal("a | b / \uFFFD | 1", Csv([0xEF, 0xBB, 0xBF, .. "a;b\n"u8, 0xFF, .. ";1"u8])); // Kennung UTF-8, aber beschädigt: lesen statt abbrechen
    }

    [Fact(DisplayName = "T-0829c7 (5) Ausfüllen behält führende Nullen")]
    public void FuehrendeNullen()
    {
        Assert.Equal(["01068", "01069"], SheetSeries.Continue(["01067"], 2)); Assert.Equal(["004", "005"], SheetSeries.Continue(["002", "003"], 2)); Assert.Equal(["1000"], SheetSeries.Continue(["0999"], 1)); Assert.Equal(["100"], SheetSeries.Continue(["099"], 1)); Assert.Equal(["10"], SheetSeries.Continue(["09"], 1));
        Assert.Equal(["0012345678901235"], SheetSeries.Continue(["0012345678901234"], 1)); Assert.Equal(["Raum 002"], SheetSeries.Continue(["Raum 001"], 1)); Assert.Equal(["RE-2026-010"], SheetSeries.Continue(["RE-2026-009"], 1)); Assert.Equal(["Nr 99999999999999999999"], SheetSeries.Continue(["Nr 99999999999999999998"], 1));
        Assert.Equal(["1", "2"], SheetSeries.Continue(["0"], 2)); Assert.Equal(["0,7"], SheetSeries.Continue(["0,5", "0,6"], 1)); Assert.Equal(["000", "-1"], SheetSeries.Continue(["002", "001"], 2));
    }
}
