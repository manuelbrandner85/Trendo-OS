using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Office;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c8: beschädigtes UTF-8, führende Nullen in CSV, Ausfüllen, REST, zu genaue Werte in der E-Rechnung.</summary>
public class T0829c8Tests
{
    static SheetDoc Lies(byte[] inhalt) { var p = Datei(); try { File.WriteAllBytes(p, inhalt); return SheetFiles.ReadCsv(p); } finally { File.Delete(p); } }
    static string Datei(string endung = ".csv") => Path.Combine(Path.GetTempPath(), "trendo-c8-" + Guid.NewGuid().ToString("N") + endung);
    static string A1(byte[] b) => Lies(b).Sheets[0].Raw(0, 0);

    [Fact(DisplayName = "T-0829c8 (1) CSV ohne Kennung: ein kaputtes oder abgeschnittenes Zeichen macht aus UTF-8 kein Windows-1252")]
    public void Zeichensatz()
    {
        var u = new UTF8Encoding(false); var ansi = CodePagesEncodingProvider.Instance.GetEncoding(1252)!; const string t = "Straße größer Äpfel";
        Assert.Equal(t + " \uFFFD x", A1([.. u.GetBytes(t + " "), 0xFF, .. " x"u8])); Assert.Equal(t + " \uFFFD", A1([.. u.GetBytes(t + " "), 0xC3])); Assert.Equal(t + " \uFFFD", A1([.. u.GetBytes(t + " "), 0xE2, 0x82]));
        Assert.Equal(t, A1(ansi.GetBytes(t))); Assert.Equal(t + " –", A1(ansi.GetBytes(t + " –"))); Assert.Equal("ä", A1([0xE4])); Assert.Equal(t, A1(u.GetBytes(t)));
        Assert.Equal("ÄÖÜ größer Ã¤", A1(ansi.GetBytes("ÄÖÜ größer Ã¤"))); // eine zufällig gültige Folge überwiegt nicht
    }

    [Theory(DisplayName = "T-0829c8 (2) CSV: Werte mit führender Null sind Text und bleiben beim Speichern erhalten")]
    [InlineData("01067")] [InlineData("0170 1234567")] [InlineData("01701234567")] [InlineData("007")] [InlineData("00")] [InlineData("+49 0170 123")] [InlineData("+49 170 1234567")]
    public void NullBleibt(string wert)
    {
        var doc = Lies(Encoding.UTF8.GetBytes("Nr;Rufnummer\n1;" + wert + "\n2;\"" + wert + "\"")); var s = doc.Sheets[0]; var calc = new SheetCalc(doc);
        var (p, x) = (Datei(), Datei(".xlsx"));
        try
        {
            foreach (var r in new[] { 1, 2 }) { Assert.Equal(CellValue.K.Text, calc.Value(s, r, 1).Kind); Assert.Equal(wert, calc.Display(s, r, 1)); Assert.Equal(wert, s.Raw(r, 1)); }
            SheetFiles.WriteCsv(doc, s, p); Assert.Equal($"Nr;Rufnummer\r\n1;{wert}\r\n2;{wert}\r\n", File.ReadAllText(p)); Assert.Equal(wert, SheetFiles.ReadCsv(p).Sheets[0].Raw(1, 1));
            SheetFiles.WriteXlsx(doc, x); var z = SheetFiles.ReadXlsx(x); Assert.Equal(wert, new SheetCalc(z).Display(z.Sheets[0], 1, 1)); Assert.Equal(CellValue.K.Text, new SheetCalc(z).Value(z.Sheets[0], 1, 1).Kind);
        }
        finally { File.Delete(p); File.Delete(x); }
    }

    [Theory(DisplayName = "T-0829c8 (2) CSV: 0, 0,5 und gewöhnliche Zahlen bleiben Zahlen")]
    [InlineData("0", 0)] [InlineData("0,5", 0.5)] [InlineData("0.5", 0.5)] [InlineData("-0,25", -0.25)] [InlineData("10", 10)] [InlineData("+5", 5)] [InlineData("10 000", 10000)] [InlineData("+10 000", 10000)] [InlineData("1.234,50", 1234.5)]
    public void ZahlBleibt(string wert, double soll) { var doc = Lies(Encoding.UTF8.GetBytes("Nr;Wert\n1;" + wert)); var v = new SheetCalc(doc).Value(doc.Sheets[0], 1, 1); Assert.True(v.IsNumber); Assert.Equal(soll, v.Number); }

    [Fact(DisplayName = "T-0829c8 (3) Ausfüllen: ISO-Datum über das Jahresende, Schrittweite bei „Raum 001; Raum 003“, Telefonnummer bleibt Text")]
    public void Ausfuellen()
    {
        static string R(int n, params string[] s) => string.Join(" | ", SheetSeries.Continue(s, n));
        Assert.Equal("2027-01-01 | 2027-01-02", R(2, "2026-12-31")); Assert.Equal("2026-03-01", R(1, "2026-02-28")); Assert.Equal("2026-01-15 | 2026-01-22", R(2, "2026-01-01", "2026-01-08"));
        Assert.Equal("01.01.2027", R(1, "31.12.2026")); Assert.Equal("9999-12-31 | 9999-12-31", R(2, "9999-12-31")); Assert.Equal("2026-13-46", R(1, "2026-13-45"));
        Assert.Equal("Raum 005 | Raum 007", R(2, "Raum 001", "Raum 003")); Assert.Equal("Raum 2 | Raum 3", R(2, "Raum 1")); Assert.Equal("RE-2026-030", R(1, "RE-2026-010", "RE-2026-020")); Assert.Equal("Halle 8", R(1, "Raum 1", "Halle 7")); Assert.Equal("Raum 1 | Raum 1", R(2, "Raum 5", "Raum 3")); // wie Tabellenprogramme: nie „Raum -1“
        Assert.Equal("+49 0171 | +49 0172", R(2, "+49 0170")); Assert.Equal("0170 1234568", R(1, "0170 1234567")); Assert.Equal("01068", R(1, "01067")); Assert.Equal("3", R(1, "1", "2"));
    }

    [Theory(DisplayName = "T-0829c8 (4) REST passt zu GANZZAHL: REST(a;b) = a − b·GANZZAHL(a/b) mit der gezeigten Dezimalzahl")]
    [InlineData("=REST(8,2*100;1)", 0)] [InlineData("=REST(8,2*100;10)", 0)] [InlineData("=REST(1;0,1)", 0)] [InlineData("=REST(0,3;0,1)", 0)] [InlineData("=REST(5,35;0,1)", 0.05)] [InlineData("=REST(1;1/3)", 0)] [InlineData("=REST(2;2/3)", 0)] [InlineData("=REST(1000;1/3)", 0)]
    [InlineData("=REST(7;3)", 1)] [InlineData("=REST(-7;3)", 2)] [InlineData("=REST(7;-3)", -2)] [InlineData("=REST(-7;-3)", -1)] [InlineData("=REST(6;3)", 0)] [InlineData("=REST(0;5)", 0)] [InlineData("=REST(999999999999995;10)", 5)] [InlineData("=REST(1234567890123457;10)", 7)] [InlineData("=REST(99999999999999,3;1)", 0.3)] [InlineData("=REST(-8,2*100;1)", 0)] [InlineData("=REST(1E-40;3)", 1e-40)] [InlineData("=REST(7,5;2)", 1.5)]
    public void Rest(string f, double soll) { var doc = new SheetDoc(); doc.Sheets[0].Set(0, 0, f); var v = new SheetCalc(doc).Value(doc.Sheets[0], 0, 0); Assert.True(v.IsNumber, f); Assert.Equal(soll, v.Number); }

    static (RechnungsBuch Buch, Vorgang V) Beleg(decimal menge, decimal preis, decimal rabatt)
    {
        var b = Rechnungen.Beispiel(new DateOnly(2026, 1, 15)); var v = b.Vorgaenge[0]; v.Positionen = [new Position { Text = "Schraube", Menge = menge, Preis = preis, Rabatt = rabatt, Ust = 19 }]; return (b, v);
    }

    [Theory(DisplayName = "T-0829c8 (5) E-Rechnung: zu genaue Preise, Rabatte und Mengen werden mit Vorschlag gemeldet, nie still gerundet")]
    [InlineData("1000", "0.12345", "0", "Preis 0,12345", "0,1235", "123,50", "123,45")] [InlineData("10", "100", "10.555", "Rabatt 10,555", "10,56", "894,40", "894,45")] [InlineData("0.33333", "300", "0", "Menge 0,33333", "0,3333", "99,99", "100,00")]
    public void ZuGenau(string menge, string preis, string rabatt, string was, string gerundet, string neu, string alt)
    {
        static decimal D(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture); var (b, v) = Beleg(D(menge), D(preis), D(rabatt));
        var vorher = Rechnungen.Pruefen(b, v).Single(p => p.Id == "erechnung"); Assert.Contains(was, vorher.Text); Assert.True(Rechnungen.Vollstaendig(b, v)); // schon im Entwurf sichtbar, hält aber keine gewöhnliche Rechnung auf
        v.Nummer = "RE-2026-001";
        foreach (var x in new[] { true, false })
        {
            var m = Assert.Single(Rechnungen.ERechnungFehlend(b, v, x)); foreach (var teil in new[] { "„Schraube“", was, gerundet, neu + " €", alt + " €", "stornieren" }) Assert.Contains(teil, m);
            Assert.Contains(was, Assert.Throws<ArgumentException>(() => Rechnungen.ERechnungXml(b, v, x)).Message);
        }
    }

    [Theory(DisplayName = "T-0829c8 (5) E-Rechnung: bis 4 Stellen beim Preis und 2 beim Rabatt steht alles genau in der Datei")]
    [InlineData("1000", "0.1235", "0")] [InlineData("3", "19.9900000", "12.50000")] [InlineData("0.3333", "300", "33.33")]
    public void Genau(string menge, string preis, string rabatt)
    {
        static decimal D(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture); var (b, v) = Beleg(D(menge), D(preis), D(rabatt)); Assert.DoesNotContain(Rechnungen.Pruefen(b, v), p => p.Id == "erechnung"); v.Nummer = "RE-2026-001";
        foreach (var x in new[] { true, false }) { Assert.Empty(Rechnungen.ERechnungFehlend(b, v, x)); var z = ERechnung.ReadDetailed(Rechnungen.ERechnungXml(b, v, x)).Lines.Single(); Assert.Equal((D(menge), D(preis), D(rabatt), Rechnungen.PosNetto(v.Positionen[0])), (z.Menge, z.NettoEinzel, z.Rabatt, z.NettoGesamt)); }
    }
}
