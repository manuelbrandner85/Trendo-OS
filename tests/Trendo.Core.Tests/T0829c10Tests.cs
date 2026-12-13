using Trendo.Core.Office;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c10: Ein Textwert ohne Ziffern („unbekannt“, „-“) in einer Spalte mit eindeutiger Kennziffer-Überschrift kostet die führenden Nullen nicht mehr.</summary>
public class T0829c10Tests
{
    static SheetDoc Lies(string csv) { var p = Path.Combine(Path.GetTempPath(), "trendo-c10-" + Guid.NewGuid().ToString("N") + ".csv"); try { File.WriteAllText(p, csv); return SheetFiles.ReadCsv(p); } finally { File.Delete(p); } }

    [Theory(DisplayName = "T-0829c10 CSV: Textwert ohne Ziffern in einer Kennziffer-Spalte – 01067 bleibt 01067")]
    [InlineData("PLZ", "01067", "unbekannt")] [InlineData("Postleitzahl", "01067", "keins")] [InlineData("Telefon", "0351123456", "Summe")] [InlineData("Mobil", "01701234567", "-")]
    [InlineData("Fax", "0351123456", "k. A.")] [InlineData("BLZ", "01050000", "n/a")] [InlineData("EAN", "0401234567890", "?")] [InlineData("Kundennummer", "0042", "– keine –")]
    [InlineData("Artikel-Nr.", "007", "entfällt (siehe Notiz)")] [InlineData("Vorwahl", "0351", "#NV")]
    public void Text_Dulden(string kopf, string wert, string text)
    {
        foreach (var csv in new[] { $"{kopf};Menge\n{wert};05\n{text};07", $"{kopf};Menge\n{text};05\n{wert};07" })
        {
            var d = Lies(csv); var s = d.Sheets[0]; var r = csv.Contains(kopf + ";Menge\n" + wert, StringComparison.Ordinal) ? 1 : 2;
            Assert.Equal((wert, NumFmt.Text), (s.Get(r, 0)!.Raw, s.Get(r, 0)!.Format)); Assert.Equal(wert, new SheetCalc(d).Display(s, r, 0));
            Assert.Equal([0], CsvSpalten.AlsText(s)); Assert.Contains("Spalte A als Text", CsvSpalten.Meldung(CsvSpalten.AlsText(s)));
        }
    }

    [Theory(DisplayName = "T-0829c10 CSV: Wertspalten und Spalten ohne eindeutige Überschrift bleiben trotz Textwert Zahl; ein Betrag hebt die Überschrift auf")]
    [InlineData("Menge", "05", "unbekannt")] [InlineData("Betrag", "01067", "Summe")] [InlineData("Anzahl Codes", "05", "-")] [InlineData("Spalte", "01067", "unbekannt")]
    [InlineData("PLZ", "01067", "12,50")]
    public void Werte_Bleiben_Zahl(string kopf, string wert, string anders)
    {
        var s = Lies($"{kopf};X\n{wert};a\n{anders};b").Sheets[0]; Assert.Empty(CsvSpalten.AlsText(s)); Assert.NotEqual(NumFmt.Text, s.Get(1, 0)!.Format);
    }

    [Theory(DisplayName = "T-0829c10 CSV: Speichern und erneut öffnen ändert weder Nummern noch Texte, auch nicht „=…“ als Text")]
    [InlineData("unbekannt")] [InlineData("-")] [InlineData("=SUMME(A:A)")]
    public void Hin_Und_Zurueck(string text)
    {
        var p = Path.Combine(Path.GetTempPath(), "trendo-c10-" + Guid.NewGuid().ToString("N") + ".csv"); var d = Lies($"PLZ;Menge\n01067;05\n{text};07\n80331;1");
        static string[] Bild(SheetDoc x) { var c = new SheetCalc(x); return [.. Enumerable.Range(0, 4).SelectMany(r => new[] { c.Display(x.Sheets[0], r, 0), c.Display(x.Sheets[0], r, 1) })]; }
        Assert.Equal(["PLZ", "Menge", "01067", "5", text, "7", "80331", "1"], Bild(d));
        try { SheetFiles.WriteCsv(d, d.Sheets[0], p); Assert.Equal(Bild(d), Bild(SheetFiles.ReadCsv(p))); } finally { File.Delete(p); }
    }
}
