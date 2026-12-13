using Trendo.Core.Office;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c5: sehr kleine und sehr große Zahlen in der Tabelle, Rechnungen ohne Wert. Nur vorhandene Schnittstellen, damit dieselben Tests auf dem alten Stand (d7e62611) rot sind.</summary>
public class T0829c5Tests
{
    static readonly double[] Zahlen = [1e-7, -1e-7, 1.5e-7, 9.99999999e-7, 1e-9, 1.23456789012e-8, 1e-15, 1e-20, 1e-300, double.Epsilon, 1e-6, 1e-5, 1e-4, 0.00012345, 1e10, 1e11, 1e15, 1.5e16, 1e21, -1e300, double.MaxValue];
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));

    // ---------- 1 ----------
    [Theory(DisplayName = "T-0829c5 (1) Standardformat: sehr kleine und sehr große Zahlen wissenschaftlich wie in Tabellenprogrammen")]
    [InlineData(1e-7, "1E-07")] [InlineData(-1e-7, "-1E-07")] [InlineData(1.5e-7, "1,5E-07")] [InlineData(1.23456789e-8, "1,23457E-08")] [InlineData(9.99e-6, "9,99E-06")] [InlineData(0.00001, "1E-05")] [InlineData(0.0001, "0,0001")] [InlineData(0.00012345, "0,00012345")]
    [InlineData(1e-300, "1E-300")] [InlineData(0.1 + 0.2, "0,3")] [InlineData(1 / 3.0, "0,3333333333")] [InlineData(1234.5, "1234,5")] [InlineData(12345678901, "12345678901")] [InlineData(1e11, "100000000000")] [InlineData(1e15, "1E+15")] [InlineData(-1.5e300, "-1,5E+300")] [InlineData(0, "0")]
    public void Standard(double x, string text)
    {
        Assert.Equal(text, SheetFormat.General(x)); Assert.Equal(text, SheetNumberFormat.Format(x, "General", out _)); Assert.Equal(text, SheetNumberFormat.Format(x, "@", out _));
    }

    [Fact(DisplayName = "T-0829c5 (1) Jede Größenordnung von 10⁻³²³ bis 10³⁰⁸ lässt sich anzeigen, mit Achse, jedem Zahlenformat und beim Ausfüllen; die Anzeige ist auf 5 Stellen richtig")]
    public void JedeGroessenordnung()
    {
        for (var e = -323; e <= 308; e++) foreach (var m in new[] { 1, 1.5, 9.99999, -2.5 })
        {
            var x = m * Math.Pow(10, e); if (!double.IsFinite(x)) continue; var t = SheetFormat.General(x); Assert.True(t.Length <= 16, $"{x:R}: {t}");
            Assert.True(SheetFormat.TryNumber(t, out var d)); if (e > -300) Assert.True(Math.Abs(d - x) <= 2e-5 * Math.Abs(x), $"{x:R}: {t}"); Assert.InRange(ChartData.AxisLabel(x).Length, 1, 16);
            foreach (var f in Enum.GetValues<NumFmt>()) SheetFormat.Display(CellValue.Num(x), f);
            foreach (var c in new[] { "0.00", "#,##0.00", "0.00E+00", "##0.0E+0", "0%", "# ?/?", "0." + new string('0', 20), "General;-General" }) SheetNumberFormat.Format(x, c, out _);
            Assert.Equal([t, t], SheetSeries.Continue([t, t], 2));
        }
    }

    [Theory(DisplayName = "T-0829c5 (1) Achsenbeschriftung: kleine und große Werte lesbar, 0 bleibt 0, gewohnte Werte unverändert")]
    [InlineData(new[] { 1e-7, 3e-7 }, "0 | 1E-07 | 2E-07 | 3E-07")] [InlineData(new[] { 1e-12, 4e-12 }, "0 | 1E-12 | 2E-12 | 3E-12 | 4E-12")] [InlineData(new[] { 1e20, 4e20 }, "0 | 1E+20 | 2E+20 | 3E+20 | 4E+20")] [InlineData(new[] { 2500.0, 10000 }, "0 | 2.000 | 4.000 | 6.000 | 8.000 | 10.000")] [InlineData(new[] { -0.3, 0.3 }, "-0,4 | -0,2 | 0 | 0,2 | 0,4")]
    public void Achse(double[] werte, string soll) => Assert.Equal(soll, string.Join(" | ", new ChartData(["a", "b"], [("R", werte)]).Achse().Striche.Select(v => ChartData.AxisLabel(v))));

    [Fact(DisplayName = "T-0829c5 (1) PDF mit Diagramm, CSV, XLSX und Auswertung: sehr kleine und sehr große Zahlen brechen nichts ab und kommen richtig zurück")]
    public void Dateien()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-c5-").FullName;
        try
        {
            var doc = new SheetDoc(); var s = doc.Sheets[0]; s.Set(0, 0, "Wert"); s.Set(0, 1, "Formel");
            for (var i = 0; i < Zahlen.Length; i++) { s.Set(i + 1, 0, Zahlen[i].ToString("R", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))); s.Set(i + 1, 1, $"=A{i + 2}/2"); }
            foreach (var art in Enum.GetValues<ChartKind>()) s.Charts.Add(new SheetChart(art, $"A1:A{Zahlen.Length + 1}", "Probe"));
            Assert.Equal("1E-07", new SheetCalc(doc).Display(s, 1, 0)); SheetPdf.Export(doc, s, Path.Combine(dir, "a.pdf")); Assert.True(new FileInfo(Path.Combine(dir, "a.pdf")).Length > 1000);
            foreach (var ext in new[] { ".csv", ".xlsx" })
            {
                var datei = Path.Combine(dir, "a" + ext); SheetFiles.Save(doc, datei); var zurueck = SheetFiles.Open(datei); var calc = new SheetCalc(zurueck);
                for (var i = 0; i < Zahlen.Length; i++) { var v = calc.Value(zurueck.Sheets[0], i + 1, 0); Assert.True(v.IsNumber && Math.Abs(v.Number - Zahlen[i]) <= (ext == ".xlsx" ? 0 : 1e-5 * Math.Abs(Zahlen[i])), $"{ext} {Zahlen[i]:R}: {v}"); }
            }
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory(DisplayName = "T-0829c5 (1) RUNDEN mit mehr als 15 Stellen rundet wirklich dort, statt kleine Zahlen auf 0 zu setzen; viele Nachkommastellen im Format bleiben sichtbar")]
    [InlineData("=RUNDEN(1,2345E-18;20)*1E18", 1.23)] [InlineData("=RUNDEN(1,2345E-300;400)*1E300", 1.2345)] [InlineData("=RUNDEN(0,1;20)", 0.1)] [InlineData("=RUNDEN(2,5;0)", 3)] [InlineData("=RUNDEN(1234;-2)", 1200)] [InlineData("=RUNDEN(1234;-400)", 0)]
    public void Runden(string formel, double soll)
    {
        var doc = new SheetDoc(); doc.Sheets[0].Set(0, 0, formel); var v = new SheetCalc(doc).Value(doc.Sheets[0], 0, 0); Assert.True(v.IsNumber && Math.Abs(v.Number - soll) <= 1e-12, $"{formel}: {v}");
        Assert.Equal("0,000000000000000002", SheetNumberFormat.Format(2e-18, "0." + new string('0', 18), out _)); Assert.Equal("0,100000000000000000", SheetNumberFormat.Format(0.1, "0." + new string('0', 18), out _));
    }

    // ---------- 4 ----------
    [Theory(DisplayName = "T-0829c5 (4) Ohne Wert: „nicht definiert“ statt „Probe nicht bestanden“")]
    [InlineData("ln(0)")] [InlineData("ln(-1)")] [InlineData("asin(2)")] [InlineData("ln(0)+1")] [InlineData("2*acos(-3)")] [InlineData("ln(1-1)")]
    public void NichtDefiniert(string e)
    {
        foreach (var l in new[] { R(e), R(e, MatheArt.Vereinfachen) }) { Assert.Contains("nicht definiert", l.Ergebnis); Assert.True(l.Unsicher && !l.ProbeOk); var p = Assert.Single(l.Proben); Assert.Contains("icht definiert", p.Text); Assert.DoesNotContain("✗", p.Text); Assert.DoesNotContain("≈", l.Ergebnis); Assert.Contains("nicht definiert", l.ErgebnisLatex); }
    }

    [Theory(DisplayName = "T-0829c5 (4) Zu groß: „zu groß für eine Dezimalzahl“, der genaue Wert bleibt stehen")]
    [InlineData("e^1000", "e^1000")] [InlineData("-e^1000", "e^1000")] [InlineData("e^1000+1", "e^1000")] [InlineData("e^(e^10)", "e^")]
    public void ZuGross(string e, string genau)
    {
        var l = R(e); Assert.Contains("zu groß für eine Dezimalzahl", l.Ergebnis); Assert.Contains(genau, l.Ergebnis); Assert.True(l.Unsicher); Assert.DoesNotContain("✗", Assert.Single(l.Proben).Text);
    }

    [Theory(DisplayName = "T-0829c5 (4) Was einen Wert hat, bleibt wie bisher mit bestandener Probe")]
    [InlineData("ln(2)")] [InlineData("asin(1)")] [InlineData("e^100")] [InlineData("sinh(1)")] [InlineData("tan(1)")] [InlineData("ln(x)")] [InlineData("ln(x-x+3)")] [InlineData("3/4+5/6")]
    public void Bleibt(string e) { var l = R(e); Assert.True(l.ProbeOk, e + ": " + string.Join(" ", l.Proben.Select(p => p.Text))); Assert.DoesNotContain("nicht definiert", l.Ergebnis); Assert.DoesNotContain("zu groß", l.Ergebnis); }
}
