using Trendo.Core.Office;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c4: kleine Folgearbeit. Nur vorhandene Schnittstellen, damit dieselben Tests auf dem alten Stand (1ff73d09) rot sind.</summary>
public class T0829c4Tests
{
    static GraphWelt Welt(string f, string g = "f'(x)") => new([new("f", "funktion", f), new("g", "funktion", g)]);
    static Untersuchung V(string def, double a = -10, double b = 10) { var w = Welt(def)["f"]; Assert.Null(w.Fehler); return FunktionsAnalyse.Voll(w.Term!, a, b); }
    static string Liste(Untersuchung u) => string.Join(" | ", u.Stellen.Select(s => $"{s.Art} {s.Text}")) + " " + u.Hinweis;
    static List<Stelle> Extrema(Untersuchung u) => [.. u.Stellen.Where(s => s.Art is "hochpunkt" or "tiefpunkt")];
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));

    // ---------- 1 ----------
    [Theory(DisplayName = "T-0829c4 (1) Keine erfundenen Extrema: tan und cot haben nirgends Hoch- oder Tiefpunkte, auch wenn die Polstellen dichter liegen als das Raster")]
    [InlineData("tan(1/x)")] [InlineData("cot(1/x)")] [InlineData("tan(tan(x))")] [InlineData("cot(cot(x))")] [InlineData("tan(cot(x))")] [InlineData("tan(x^3)")]
    public void KeineErfundenen(string f)
    {
        foreach (var (a, b) in new[] { (-10.0, 10.0), (-3.0, 3.0), (-1.0, 1.0), (0.001, 0.31), (-0.02, 0.013) }) { var u = V(f, a, b); Assert.True(Extrema(u).All(s => f == "tan(x^3)" && s.X == 0), $"{f} {a}..{b}: {Liste(u)}"); }
    }

    [Fact(DisplayName = "T-0829c4 (1) 1/sin(1/x): jeder gemeldete Hochpunkt liegt auf −1, jeder Tiefpunkt auf 1 – und keine Nullstelle wird erfunden")]
    public void EinsDurchSinus()
    {
        foreach (var (a, b) in new[] { (-10.0, 10.0), (-1.0, 1.0), (0.01, 0.5) })
        {
            var u = V("1/sin(1/x)", a, b); var e = Extrema(u); Assert.True(e.Count >= 8, Liste(u)); Assert.True(e.All(s => Math.Abs(s.Y - (s.Art == "hochpunkt" ? -1 : 1)) < 1e-9), Liste(u)); Assert.True(u.Stellen.All(s => s.Art != "nullstelle"), Liste(u));
        }
    }

    [Theory(DisplayName = "T-0829c4 (1) Gegenprobe: echte Extrema bleiben – glatt, mit Knick, flach, dicht neben Polstellen")]
    [InlineData("x^2", 1)] [InlineData("|x|", 1)] [InlineData("x^8", 1)] [InlineData("|x^2-4|", 3)] [InlineData("x+1/(1000x)", 2)] [InlineData("1/(x^2-1)", 1)] [InlineData("e^(0-x^2)", 1)] [InlineData("sin(x)", 6)] [InlineData("1/sin(x)", 6)] [InlineData("x^(2/3)", 1)] [InlineData("sin(3x)", 20)]
    public void EchteBleiben(string f, int n) => Assert.True(Extrema(V(f)).Count == n, $"{f} statt {n}: {Liste(V(f))}");

    // ---------- 2 ----------
    [Theory(DisplayName = "T-0829c4 (2) Kein „sehr viele enge Stellen“, wo die Kurve nur ausläuft oder springt")]
    [InlineData("1/(1+e^(1/x))", 10, "sprung")] [InlineData("3/(1+e^(1/(x-1,23)))", 10, "sprung")] [InlineData("cosh(x)/sinh(x)", 1000, "polstelle")] [InlineData("cosh(x)/sinh(x)", 731, "polstelle")] [InlineData("sinh(x)/cosh(x)", 1000, "nullstelle")] [InlineData("1/(1+e^(0-x))", 1000, "achse")]
    public void KeinHinweis(string f, double r, string art)
    {
        foreach (var u in new[] { V(f, -r, r), V(f, -r * 0.93, r * 1.07) }) { Assert.Equal("", u.Hinweis ?? ""); Assert.Contains(u.Stellen, s => s.Art == art); Assert.Empty(Extrema(u)); Assert.DoesNotContain(u.Stellen, s => s.Art == "unsicher"); }
    }

    [Theory(DisplayName = "T-0829c4 (2) Gegenprobe: bei wirklich vielen engen Stellen bleibt der Hinweis")]
    [InlineData("sin(1/x)")] [InlineData("tan(1/x)")] [InlineData("cot(cot(x))")]
    public void HinweisBleibt(string f) => Assert.Contains("enge Stellen", V(f).Hinweis);

    // ---------- 4 ----------
    [Fact(DisplayName = "T-0829c4 (4) Ableitung von tanh(x²) und tanh(x) läuft weit außen gegen 0 statt ohne Wert zu sein; vorher stimmt sie mit der Formel überein")]
    public void TanhAbleitung()
    {
        var g = Welt("tanh(x^2)")["g"].F!; foreach (var x in new[] { 0.3, 1, 2, 5, 10, 13.3, 17, 18, -2, -18 }) { var h = Math.Cosh(x * x); Assert.Equal(1, g(x) / (2 * x / h / h), 9); }
        foreach (var x in new[] { 20, 20.5, 25, 27, 30, 100, 1e4, -20, -30, -1e4 }) Assert.InRange(Math.Abs(g(x)), 0, 1e-300);
        var t = Welt("tanh(x)")["g"].F!; foreach (var x in new[] { 300.0, 354, 356, 372, 400, 709, 720, 1e5, -360, -720 }) Assert.InRange(Math.Abs(t(x)), 0, 1e-200); Assert.Equal(1, t(150) / (4 * Math.Exp(-300)), 9);
        var f = Welt("tanh(x)")["f"].F!; Assert.Equal(1, f(720), 12); Assert.Equal(-1, f(-5000), 12); var c = Welt("cosh(x)/sinh(x)")["f"].F!; Assert.Equal(1, c(800), 12); Assert.Equal(-1, c(-900), 12);
    }

    [Theory(DisplayName = "T-0829c4 (4) 4x·e^(2x²)/(e^(2x²)+1)²: genau ein Hoch- und ein Tiefpunkt, kein erfundener weit außen")]
    [InlineData(5)] [InlineData(15)] [InlineData(30)] [InlineData(200)]
    public void EinHochEinTief(double r)
    {
        foreach (var u in new[] { V("4x*e^(2x^2)/(e^(2x^2)+1)^2", -r, r), FunktionsAnalyse.Voll(Welt("tanh(x^2)")["g"].Term!, -r, r) })
        {
            var h = Assert.Single(u.Stellen, s => s.Art == "hochpunkt"); var t = Assert.Single(u.Stellen, s => s.Art == "tiefpunkt"); Assert.Equal(h.X, -t.X, 7); Assert.Equal(h.Y, -t.Y, 9); Assert.InRange(h.X, 0.7, 0.75); Assert.Equal("", u.Hinweis ?? ""); Assert.Equal("x = 0", Assert.Single(u.Stellen, s => s.Art == "nullstelle").Text);
        }
    }

    [Fact(DisplayName = "T-0829c4 (4) Gegenprobe: echte Überläufe bekommen keinen erfundenen Wert")]
    public void EchterUeberlauf()
    {
        foreach (var (f, x) in new[] { ("e^x", 800.0), ("x*e^x", 800), ("e^(x^2)*e^x", 40), ("sinh(x)", 800) }) Assert.False(double.IsFinite(Welt(f)["f"].F!(x)), f);
        Assert.False(double.IsFinite(Welt("1/x*x")["f"].F!(0))); Assert.False(double.IsFinite(Welt("x^2/x")["f"].F!(0))); Assert.Equal(Math.Exp(5), Welt("e^(2x)/e^(2x-5)")["f"].F!(900), 6);
    }

    // ---------- Sicherheit: Nachrechnen mit getrennter Größenordnung ----------
    static string Stufen(string vor, string nach, int n) => string.Concat(Enumerable.Repeat(vor, n)) + "x" + string.Concat(Enumerable.Repeat(nach, n));

    [Theory(DisplayName = "T-0829c4 (Sicherheit) Tief geschachtelte winzige und riesige Faktoren: der Aufwand wächst nicht mit jeder Stufe aufs Doppelte")]
    [InlineData("10^(-200)*sin(", ")", 40)] [InlineData("10^(-200)*sin(", ")", 200)] [InlineData("10^(-200)*(1+", ")", 200)] [InlineData("sin(10^(-200)*", ")^2", 200)] [InlineData("10^(-200)*e^(", ")", 40)] [InlineData("10^200*atan(", ")", 45)] [InlineData("10^(-200)*abs(", ")", 60)] [InlineData("10^(-200)*x^(", ")", 45)]
    public void Geschachtelt(string vor, string nach, int n)
    {
        while (n > 5) { try { TermLeser.Lies(Stufen(vor, nach, n)); break; } catch (FormatException) { n--; } } // tiefste erlaubte Schachtelung
        Assert.True(n >= 30, $"nur {n} Stufen erlaubt"); var t = TermLeser.Lies(Stufen(vor, nach, n)); Exception? fehler = null;
        var faden = new Thread(() => { try { var f = GraphWelt.Uebersetze(t); var m = Messung.Uebersetze(t); foreach (var x in new[] { 0.7, 1, -2.3, 40 }) { f(x); m(x); } } catch (Exception e) { fehler = e; } }, 16 << 20) { IsBackground = true };
        faden.Start(); Assert.True(faden.Join(1000), $"{n} Stufen: über 1 s für vier Stellen"); Assert.Null(fehler);
    }

    [Fact(DisplayName = "T-0829c4 (Sicherheit) Die ganze Untersuchung solcher Funktionen endet mit Antwort oder Meldung an der Zeitgrenze, auch über eine Kette von Funktionen")]
    public void GeschachteltGanz()
    {
        var kette = new List<GraphObjekt> { new("a", "funktion", Stufen("10^(-200)*sin(", ")", 40)) }; kette.Add(new("b", "funktion", "10^(-200)*a(a(x))")); kette.Add(new("c", "funktion", "a'(x)")); Exception? fehler = null; var zeit = new List<string>();
        var faden = new Thread(() =>
        {
            try
            {
                var w = new GraphWelt(kette);
                foreach (var n in new[] { "a", "b", "c" })
                {
                    var uhr = System.Diagnostics.Stopwatch.StartNew(); if (w[n].Fehler is null) try { using var grenze = Rechenzeit.Grenze(TimeSpan.FromMilliseconds(700)); FunktionsAnalyse.Voll(w[n].Term!, -10, 10); } catch (OperationCanceledException) { }
                    if (uhr.ElapsedMilliseconds > 1500) zeit.Add($"{n}: {uhr.ElapsedMilliseconds} ms");
                }
            }
            catch (Exception e) { fehler = e; }
        }, 16 << 20) { IsBackground = true };
        faden.Start(); Assert.True(faden.Join(8000), "hängt"); Assert.Null(fehler); Assert.Empty(zeit);
    }

    [Fact(DisplayName = "T-0829c4 (Sicherheit) Gleichzeitiges Auswerten aus mehreren Threads liefert dieselben Werte wie nacheinander")]
    public void Gleichzeitig()
    {
        foreach (var t in new[] { Welt("tanh(x^2)")["g"].Term!, TermLeser.Lies(Stufen("10^(-200)*e^(3*", ")", 6)), TermLeser.Lies("10^(-180)*sin(10^(-180)*x*e^(2x))*e^(x^2)") })
        {
            var xs = Enumerable.Range(0, 4000).Select(i => -30 + i * 0.015).ToArray(); var einzeln = xs.Select(x => Messung.Uebersetze(t)(x)).ToArray(); var f = Messung.Uebersetze(t); var g = GraphWelt.Uebersetze(t); var erwartet = xs.Select(x => GraphWelt.Uebersetze(t)(x)).ToArray();
            Parallel.For(0, 8 * xs.Length, k => { var i = k * 7919 % xs.Length; Assert.Equal(einzeln[i], f(xs[i])); Assert.Equal(erwartet[i], g(xs[i])); });
        }
    }

    // ---------- 5 ----------
    [Theory(DisplayName = "T-0829c4 (5) Rechnung ohne Variable und ohne gewählte Art zeigt den Wert")]
    [InlineData("sinh(1)", "1,1752011936")] [InlineData("cosh(2)", "3,7621956911")] [InlineData("tanh(1)", "0,761594156")] [InlineData("sin(1)", "0,8414709848")] [InlineData("e^2", "7,3890560989")] [InlineData("sin(0)", "0")] [InlineData("1/2+1/3", "5/6")]
    public void ZeigtWert(string e, string wert) { var r = R(e); Assert.Contains(wert, r.Ergebnis); Assert.True(r.ProbeOk); }

    [Theory(DisplayName = "T-0829c4 (5) „3|x|“ ohne Malpunkt, wo es eindeutig ist")]
    [InlineData("3|x|", "3*|x|")] [InlineData("2|x|+3|x|", "2*|x|+3*|x|")] [InlineData("x|x|", "x*|x|")] [InlineData("|x||y|", "|x|*|y|")] [InlineData("|2(3|x|)|", "|2*(3*|x|)|")] [InlineData("|x-1|*2|x|", "|x-1|*2*|x|")] [InlineData("(x+1)|x|", "(x+1)*|x|")] [InlineData("1/2|x|", "1/2*|x|")] [InlineData("|x|3", "|x|*3")] [InlineData("||x|-2|", "||x|-2|")]
    public void Betrag(string kurz, string lang)
    {
        Term a = TermLeser.Lies(kurz), b = TermLeser.Lies(lang); foreach (var x in new[] { -2.3, 0.4, 5 }) { var w = new Dictionary<string, double> { ["x"] = x, ["y"] = -1.7 }; Assert.Equal(Auswertung.Wert(b, w), Auswertung.Wert(a, w), 12); }
    }

    [Theory(DisplayName = "T-0829c4 (5) Mehrdeutige oder offene Betragsstriche werden nicht geraten, sondern gemeldet")]
    [InlineData("|a|b|c|")] [InlineData("|2|x|3|")] [InlineData("3|x")] [InlineData("(2|3)")] [InlineData("|3|x||")]
    public void Mehrdeutig(string e) => Assert.Throws<FormatException>(() => TermLeser.Lies(e));

    // ---------- 6 ----------
    [Fact(DisplayName = "T-0829c4 (6) Tabelle als PDF: Diagramm aus fremder Datei mit riesigen oder winzigen Zahlen wird fertig")]
    public void DiagrammPdf()
    {
        var datei = Path.Combine(Path.GetTempPath(), $"t0829c4-{Guid.NewGuid():N}.pdf");
        try
        {
            foreach (var werte in new[] { new[] { "-1E+17", "-1E+17" }, ["-1E+300", "-1E+300"], ["1E+308", "-1E+308"], ["1E-320", "0"], ["1E+300", "3"], ["-5", "-5"], ["0", "0"] })
                foreach (var art in Enum.GetValues<ChartKind>())
                {
                    var doc = new SheetDoc(); var s = doc.Sheets[0]; for (var i = 0; i < werte.Length; i++) s.Set(i, 0, werte[i]); s.Charts.Add(new SheetChart(art, "A1:A2", "Probe"));
                    Exception? fehler = null; var t = new Thread(() => { try { SheetPdf.Export(doc, s, datei); } catch (Exception e) { fehler = e; } }) { IsBackground = true }; t.Start();
                    Assert.True(t.Join(TimeSpan.FromSeconds(8)), $"{art} {string.Join(" ", werte)}: hängt"); Assert.True(fehler is null, $"{art} {string.Join(" ", werte)}: {fehler}"); Assert.DoesNotContain("NaN", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(datei)));
                }
        }
        finally { try { File.Delete(datei); } catch (IOException) { } }
    }
}
