using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c6: tan(π/2) ist nicht definiert – exakt über rationale Vielfache von π entschieden, nicht über eine Schwelle. Nur vorhandene Schnittstellen, damit dieselben Tests auf d7e62611 rot sind.</summary>
public class T0829c6Tests
{
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));

    [Theory(DisplayName = "T-0829c6 „nicht definiert“ statt ≈ 16331239353195400 mit bestandener Probe")]
    [InlineData("tan(pi/2)")] [InlineData("tan(-pi/2)")] [InlineData("-tan(pi/2)")] [InlineData("tan(3pi/2)")] [InlineData("tan(5pi/2)")] [InlineData("2*tan(pi/2)+1")] [InlineData("tan(pi/4+pi/4)")] [InlineData("sin(pi/2)/cos(pi/2)")] [InlineData("1/cos(3pi/2)")]
    [InlineData("cot(0)")] [InlineData("cot(pi)")] [InlineData("cot(2pi)")] [InlineData("cot(-3pi)")] [InlineData("1/sinh(0)")] [InlineData("cosh(0)/sinh(0)")] [InlineData("1/tanh(0)")] [InlineData("1/(cosh(0)-1)")] [InlineData("tan(1001pi/2)")] [InlineData("tan(1000000000000000000001*pi/2)")]
    [InlineData("tan(asin(1))")] [InlineData("tan(2*atan(1))")] [InlineData("tan(pi^2/(2*pi))")] [InlineData("tan(sqrt(4)*pi/4)")] [InlineData("1/(sin(pi/6)-1/2)")] [InlineData("1/(2*cos(pi/3)-1)")] [InlineData("1/(tan(pi/4)-1)")] [InlineData("1/sin(pi)")] [InlineData("0*tan(pi/2)")]
    [InlineData("tan(pi/2)-tan(pi/2)")] [InlineData("tan(pi/2)/tan(pi/2)")] [InlineData("ln(cos(pi/2))")] [InlineData("abs(tan(pi/2))")] [InlineData("atan(tan(pi/2))")] [InlineData("tan(0,5*pi)")] [InlineData("tan(pi/3+pi/6)")] [InlineData("x+tan(pi/2)")] [InlineData("1/(e^2-e^2)")]
    public void NichtDefiniert(string e)
    {
        foreach (var l in new[] { R(e), R(e, MatheArt.Vereinfachen), R(e, MatheArt.Ausmultiplizieren) })
        {
            Assert.Contains("nicht definiert", l.Ergebnis); Assert.DoesNotContain("≈", l.Ergebnis); Assert.False(l.ProbeOk); Assert.True(l.Unsicher, e); Assert.DoesNotContain("✗", string.Join(" ", l.Proben.Select(p => p.Text))); Assert.Contains("icht definiert", Assert.Single(l.Proben).Text);
        }
    }

    [Theory(DisplayName = "T-0829c6 Was einen Wert hat, bleibt eine Zahl mit bestandener Probe")]
    [InlineData("tan(1,5707963)", 37320539.63)] [InlineData("tan(1,57079632679)", 2.04223e11)] [InlineData("tan(pi/4)", 1)] [InlineData("tan(pi)", 0)] [InlineData("tan(1000pi)", 0)] [InlineData("sin(pi)", 0)] [InlineData("cos(pi/2)", 0)] [InlineData("cos(1001pi/2)", 0)] [InlineData("sin(pi/6)", 0.5)]
    [InlineData("1/cos(0)", 1)] [InlineData("1/cosh(0)", 1)] [InlineData("cot(pi/4)", 1)] [InlineData("cot(pi/2)", 0)] [InlineData("sinh(0)", 0)] [InlineData("tan(pi/3)", 1.7320508076)] [InlineData("tan(1)", 1.5574077247)] [InlineData("tan(pi/2-0,001)", 999.99966667)] [InlineData("1/sin(3,14159)", 376848.3)] [InlineData("tan(3pi/4)", -1)]
    [InlineData("tan(90)", -1.9952004122)] [InlineData("1/sinh(1)", 0.8509181282)]
    public void Bleibt(string e, double soll)
    {
        var l = R(e); Assert.True(l.ProbeOk, e + ": " + string.Join(" ", l.Proben.Select(p => p.Text))); Assert.DoesNotContain("nicht definiert", l.Ergebnis);
        var w = Auswertung.Wert(TermLeser.Lies(e)); Assert.True(Math.Abs(w - soll) <= 1e-4 * Math.Abs(soll) + 1e-9 && (soll != 0 || w == 0), $"{e}: {w:R}");
    }

    [Fact(DisplayName = "T-0829c6 Alle Vielfachen von π/12 bis ±50π: tan nur bei ungeraden Vielfachen von π/2 nicht definiert, sonst richtig; Auswertung und Messung sind sich einig")]
    public void Vielfache()
    {
        for (var k = -600; k <= 600; k++)
        {
            var arg = $"({k})*pi/12"; var x = k * Math.PI / 12; var polTan = k % 12 is 6 or -6; var polCot = k % 12 == 0;
            foreach (var (t, pol, soll) in new[] { ($"tan({arg})", polTan, Math.Tan(x)), ($"cot({arg})", polCot, 1 / Math.Tan(x)), ($"1/cos({arg})", polTan, 1 / Math.Cos(x)), ($"sin({arg})", false, Math.Sin(x)), ($"cos({arg})", false, Math.Cos(x)) })
            {
                var term = TermLeser.Lies(t); var w = Auswertung.Wert(term); var m = Messung.Uebersetze(term)(0);
                if (pol) { Assert.True(double.IsNaN(w), $"{t}: {w:R}"); Assert.Equal(Wertart.Undefiniert, m.Art); }
                else { Assert.True(Math.Abs(w - soll) <= 1e-9 * Math.Max(1, Math.Abs(soll)), $"{t}: {w:R} statt {soll:R}"); Assert.True(m.Definiert && Math.Abs(m.W - w) <= 1e-9 * Math.Max(1, Math.Abs(w)), $"{t}: {m}"); }
            }
        }
    }

    [Theory(DisplayName = "T-0829c6 Naturwissenschaft rechnet mit Grad: tan(90°) ist nicht definiert, tan(89,9999°) bleibt eine Zahl")]
    [InlineData("tan(90°)", null)] [InlineData("tan(-90°)", null)] [InlineData("tan(270°)", null)] [InlineData("tan(45° + 45°)", null)] [InlineData("1/cos(90°)", null)] [InlineData("1/sin(180°)", null)] [InlineData("tan(pi/2)", null)] [InlineData("5 m * tan(90°)", null)] [InlineData("tan(180000000090°)", null)]
    [InlineData("tan(45°)", 1.0)] [InlineData("tan(89,9999°)", 572957.795)] [InlineData("cos(90°)", 0.0)] [InlineData("sin(30°)", 0.5)] [InlineData("sin(180°)", 0.0)] [InlineData("tan(1,5707963)", 37320539.63)]
    public void Grad(string e, double? soll)
    {
        if (soll is not { } s) { var ex = Assert.Throws<ArgumentException>(() => Einheiten.Rechne(e)); Assert.Contains("nicht definiert", ex.Message); return; }
        var w = Einheiten.Rechne(e).Wert; Assert.True(Math.Abs(w - s) <= 1e-6 * Math.Abs(s) && (s != 0 || w == 0), $"{e}: {w:R}");
    }

    [Theory(DisplayName = "T-0829c6 Rechner: Tangens an den Polstellen nicht definiert, auch bei sehr vielen Umdrehungen; knapp daneben eine Zahl")]
    [InlineData("tan(90)", true, true)] [InlineData("tan(-270)", true, true)] [InlineData("tan(90+180*1000000)", true, true)] [InlineData("tan(pi/2)", false, true)] [InlineData("1/cos(90)", true, true)] [InlineData("tan(89,9999999)", true, false)] [InlineData("tan(1,5707963)", false, false)]
    public void Rechner(string e, bool grad, bool pol)
    {
        if (pol) Assert.ThrowsAny<Exception>(() => Calc.Eval(e, grad, null)); else Assert.True(Math.Abs(Calc.Eval(e, grad, null)) > 1e7);
    }

    [Fact(DisplayName = "T-0829c6 Andere Aufgabenarten zeigen nie den falschen Riesenwert; die Graphfläche zeichnet tan(π/2) nicht")]
    public void AndereArten()
    {
        foreach (var (e, a) in new[] { ("x = tan(pi/2)", MatheArt.Gleichung), ("x - tan(pi/2) = 0", MatheArt.Gleichung), ("tan(pi/2)", MatheArt.Bruchrechnen), ("tan(pi/2)*x", MatheArt.Ableiten), ("tan(pi/2)*x", MatheArt.Integrieren), ("[tan(pi/2); 1]", MatheArt.Matrix), ("tan(pi/2)", MatheArt.Faktorisieren) })
        {
            string text; try { var l = R(e, a); Assert.True(!l.ProbeOk || l.Ergebnis.Contains("keine Lösung"), $"{a} {e}: {l.Ergebnis}"); text = l.Ergebnis + string.Join(" ", l.Schritte.Select(s => s.Text + s.Formel)) + string.Join(" ", l.Proben.Select(p => p.Text)); }
            catch (Exception ex) when (ex is ArgumentException or FormatException or DivideByZeroException) { text = ex.Message; }
            Assert.DoesNotContain("1633", text.Replace(".", ""));
        }
        Assert.True(double.IsNaN(GraphWelt.Uebersetze(TermLeser.Lies("tan(pi/2)"))(1))); Assert.True(double.IsNaN(GraphWelt.Uebersetze(TermLeser.Lies("x*tan(pi/2)"))(1)));
    }

    [Fact(DisplayName = "T-0829c6 Tief verschachtelte Funktionen rechnen weiter schnell")]
    public void Tief()
    {
        foreach (var f in new[] { "sin", "tan", "log", "cos" }) { var e = string.Concat(Enumerable.Repeat(f + "(", 60)) + "pi/2" + new string(')', 60); var uhr = System.Diagnostics.Stopwatch.StartNew(); try { R(e); } catch (ArgumentException) { } Assert.True(uhr.Elapsed.TotalSeconds < 15, $"{f}: {uhr.Elapsed}"); }
    }

    [Fact(DisplayName = "T-0829c6 Einheiten über die KI-Eingabe: ist die Rechenzeit um, kommt eine Meldung statt eines Absturzes; verschachtelte Riesenzahlen halten nie an")]
    public void Zeitgrenze()
    {
        var a = new Trendo.Core.PromptAction.NaturRechnungAdapter(); Dictionary<string, string> P(string e) => new() { ["art"] = "einheiten", ["eingabe"] = e };
        Assert.Empty(a.Validate(P("sin(30°)"))); Assert.Contains("nicht definiert", Assert.Single(a.Validate(P("tan(90°)"))).Message);
        using (Rechenzeit.Grenze(TimeSpan.FromMilliseconds(-1))) Assert.Contains("dauert zu lange", Assert.Single(a.Validate(P("tan(90°)"))).Message);
        foreach (var e in new[] { "sin(" + string.Join("*", Enumerable.Repeat("(1,0000001+pi)^60", 12)) + ")", string.Concat(Enumerable.Repeat("sin(", 60)) + "(1/3+pi)^64" + new string(')', 60), "tan(" + string.Join("+", Enumerable.Range(3, 60).Select(i => $"(1/{i}+pi)^16")) + ")" })
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew(); a.Validate(P(e)); Assert.True(uhr.Elapsed.TotalSeconds < 20, $"{uhr.Elapsed.TotalSeconds:0.0} s");
        }
    }
}
