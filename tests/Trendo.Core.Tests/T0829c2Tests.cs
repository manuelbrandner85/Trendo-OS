using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c2: Befunde der Abnahme von T-0829c. Alle Tests hier benutzen nur Schnittstellen, die es schon vorher gab – am alten Stand (8e0e6081) sind sie rot.</summary>
public class T0829c2Tests
{
    static GraphWert W(string def) { var w = new GraphWelt([new("f", "funktion", def)])["f"]; Assert.Null(w.Fehler); return w; }
    static IReadOnlyList<Stelle> S(string def, double a = -10, double b = 10) => FunktionsAnalyse.Untersuche(W(def).Term!, a, b);
    static string Liste(IEnumerable<Stelle> l) => string.Join(" | ", l.Select(s => $"{s.Art} {s.Text}"));
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));

    // ---------- 1 ----------
    [Theory(DisplayName = "T-0829c2 (1) Hochzahlen: die ganze Hochzahl wird hochgestellt, Kommazahlen und Hochzahlen aus Termen bleiben lesbar")]
    [InlineData("x^20", "x²⁰")] [InlineData("x^25", "x²⁵")] [InlineData("x^2,5", "x^2,5")] [InlineData("2^20x", "2²⁰x")] [InlineData("x^2 + x^3", "x² + x³")] [InlineData("x^123", "x¹²³")] [InlineData("x^(2+1)", "x^(2+1)")] [InlineData("x^2^3", "x^2³")]
    public void Hochzahlen(string def, string soll) => Assert.Equal("f(x) = " + soll, W(def).Anzeige);

    [Fact(DisplayName = "T-0829c2 (1) Was angezeigt wird, liest der Kern mit demselben Wert wieder ein; Ausgaben (Markdown, LaTeX, PDF) tragen die ganze Hochzahl")]
    public void HochzahlenKreis()
    {
        foreach (var d in new[] { "x^20", "x^25", "x^2,5", "2^20*x", "x^2^3", "x^12 - x^2" }) Assert.Equal(W(d).F!(1.1), W(W(d).Anzeige["f(x) = ".Length..]).F!(1.1), 9);
        var e = new BlattEintrag("Graph", "Graph", [new Schritt("Funktion", W("x^20").Anzeige)], W("x^20").Anzeige, "", []);
        Assert.Contains("x²⁰", Rechenblatt.Markdown("T", [e])); Assert.DoesNotContain("x²0", Rechenblatt.Markdown("T", [e])); Assert.DoesNotContain("x²0", Rechenblatt.Latex("T", [e])); Assert.Equal("f(x) = x^(20)", Rechenblatt.PdfText(W("x^20").Anzeige));
    }

    // ---------- 2 ----------
    [Theory(DisplayName = "T-0829c2 (2) Sprungstellen werden gemeldet, mit den Werten links und rechts; keine Polstelle, keine Lücke, keine Nullstelle dort")]
    [InlineData("|x-2,3|/(x-2,3)", 2.3, "von −1 auf 1")] [InlineData("atan(1/x)", 0, "von −1,5708 auf 1,5708")] [InlineData("atan(1/(x-2,37))", 2.37, "von −1,5708 auf 1,5708")]
    [InlineData("1/(1+e^(1/x))", 0, "von 1 auf 0")] [InlineData("3/(1+e^(1/(x-1,23)))", 1.23, "von 3 auf 0")] [InlineData("|x|/x", 0, "von −1 auf 1")] [InlineData("1/(1-e^(1/x))", 0, "von 1 auf 0")]
    public void Spruenge(string f, double x, string text)
    {
        foreach (var (a, b) in new[] { (-10.0, 10.0), (-3.3, 7.1), (x - 0.31, x + 0.17) })
        {
            var l = S(f, a, b); var s = Assert.Single(l, q => q.Art == "sprung"); Assert.Equal(x, s.X, 7); Assert.Contains(text, s.Text);
            Assert.DoesNotContain(l, q => q.Art is "polstelle" or "luecke" or "nullstelle" or "hochpunkt" or "tiefpunkt" or "rand");
        }
    }

    // ---------- 3 ----------
    [Theory(DisplayName = "T-0829c2 (3) Nichts erfinden: e^(1/x) und Verwandte haben bei 0 eine Polstelle, keine Nullstelle, keinen y-Schnitt, keine Definitionsgrenze")]
    [InlineData("e^(1/x)")] [InlineData("2^(1/x)")] [InlineData("x*e^(1/x)")] [InlineData("e^(-1/x)")]
    public void Pole(string f)
    {
        var l = S(f); Assert.Equal(0, Assert.Single(l, s => s.Art == "polstelle").X, 9); Assert.DoesNotContain(l, s => s.Art is "nullstelle" or "achse" or "rand");
    }

    [Theory(DisplayName = "T-0829c2 (3) „nicht definiert“: an diesen Stellen wird kein Wert gezeigt, 1/0 wird nie als unendlich weitergerechnet")]
    [InlineData("atan(1/x)", 0)] [InlineData("1/ln(x)", 0)] [InlineData("1/(1+e^(1/x))", 0)] [InlineData("e^(-1/x)", 0)] [InlineData("1/(1-e^(1/x))", 0)] [InlineData("x^(1/x)", 0)] [InlineData("(1+1/x)^x", 0)] [InlineData("e^(-1/x^2)", 0)] [InlineData("3/(1+e^(1/(x-1,23)))", 1.23)] [InlineData("1/(1/x)", 0)]
    public void NichtDefiniert(string f, double x)
    {
        Assert.True(double.IsNaN(W(f).F!(x)), $"f({x}) = {W(f).F!(x)}"); Assert.DoesNotContain(S(f), s => s.Art == "achse" && x == 0);
        Assert.Contains("nicht definiert", new GraphWelt([new("f", "funktion", f), new("b", "wert", $"f({x.ToString(System.Globalization.CultureInfo.GetCultureInfo("de-DE"))})")])["b"].Fehler);
    }

    [Fact(DisplayName = "T-0829c2 (3) (1-cos(x))/x²: Rundungsrauschen nahe 0 ist kein Hochpunkt")]
    public void Rauschen()
    {
        foreach (var (a, b) in new[] { (-10.0, 10.0), (-1e-3, 1e-3) }) { var l = S("(1-cos(x))/x^2", a, b); Assert.DoesNotContain(l, s => s.Art is "hochpunkt" or "tiefpunkt" && Math.Abs(s.X) < 1); Assert.Equal(0.5, Assert.Single(l, s => s.Art == "luecke").Y, 6); }
        Assert.DoesNotContain(S("(1-cos(x))/x^2", -1e-6, 1e-6), s => s.Art is "hochpunkt" or "tiefpunkt" or "nullstelle"); // so nah trägt die Rechengenauigkeit nicht: höchstens „nicht sicher bestimmbar“
        Assert.Equal([-8.9868, 8.9868], S("(1-cos(x))/x^2").Where(s => s.Art == "hochpunkt").Select(s => Math.Round(s.X, 4)));
    }

    [Fact(DisplayName = "T-0829c2 (3) Gegenprobe an 300 zufälligen Termen: jede gemeldete Nullstelle hat links und rechts verschiedene Vorzeichen oder den Wert 0, jeder y-Schnitt ist ein echter Funktionswert")]
    public void Gegenprobe()
    {
        var r = new Random(2); string[] teile = ["x", "(x-1,3)", "e^(1/x)", "1/x", "ln(x)", "|x|", "sin(x)", "1/(x-2)", "atan(1/x)", "√(x+3)", "x^2", "(x+0,7)", "cos(x)"]; string[] z = ["+", "-", "*"];
        for (var n = 0; n < 300; n++)
        {
            var f = teile[r.Next(teile.Length)] + z[r.Next(3)] + teile[r.Next(teile.Length)] + z[r.Next(3)] + teile[r.Next(teile.Length)]; var w = W(f); var l = FunktionsAnalyse.Untersuche(w.Term!, -8, 8);
            foreach (var s in l.Where(s => s.Art == "nullstelle"))
            {
                double h = 1e-7, y = w.F!(s.X), a = w.F!(s.X - h), b = w.F!(s.X + h); Assert.True(Math.Abs(y) < 1e-6, $"{f}: Nullstelle {s.X} hat den Wert {y}");
                Assert.True(double.IsNaN(a) || double.IsNaN(b) || Math.Max(Math.Abs(a), Math.Abs(b)) < 1e-2, $"{f}: neben {s.X} liegen {a} und {b}");
            }
            foreach (var s in l.Where(s => s.Art == "achse")) Assert.Equal(w.F!(0), s.Y, 9);
        }
    }

    // ---------- 4 ----------
    [Theory(DisplayName = "T-0829c2 (4) Warum? bei Integralen: erklärt wird das Integrieren, nicht das Ableiten")]
    [InlineData("x^2")] [InlineData("3x^4 - 2x")] [InlineData("x")] [InlineData("√(x)")] [InlineData("(2x+1)^3")]
    public void IntegralErklaerung(string f)
    {
        var s = R(f, MatheArt.Integrieren).Schritte.Where(x => x.Text.Contains("Potenzregel")).ToList(); Assert.NotEmpty(s);
        Assert.All(s, x => { var t = SchrittErklaerung.Zu(x.Text)!; Assert.Contains("um 1 größer", t); Assert.DoesNotContain("kleiner", t); });
    }

    [Fact(DisplayName = "T-0829c2 (4) Alle Regeln: beim Ableiten die Ableitungsregel, beim Integrieren die Integralregel; e-Funktion ohne „einzige Funktion“")]
    public void AlleErklaerungen()
    {
        static string? W(string f, MatheArt a, string wort) => SchrittErklaerung.Zu(R(f, a).Schritte.First(s => s.Text.StartsWith(wort)).Text);
        Assert.Contains("kleiner", W("x^3", MatheArt.Ableiten, "Potenzregel")); Assert.Contains("malgenommen", SchrittErklaerung.Zu("Faktorregel: der Faktor 3 bleibt stehen"));
        foreach (var t in new[] { W("e^x", MatheArt.Ableiten, "e-Funktion")!, W("e^(2x)", MatheArt.Integrieren, "e-Funktion")! }) Assert.DoesNotContain("einzige", t);
        Assert.Contains("c·eˣ", W("e^x", MatheArt.Ableiten, "e-Funktion")); Assert.Contains("teilt man", W("e^(2x)", MatheArt.Integrieren, "e-Funktion"));
        Assert.Contains("ln(a)", W("2^x", MatheArt.Integrieren, "Exponentialfunktion")); Assert.Contains("teilt man", W("2^x", MatheArt.Integrieren, "Exponentialfunktion"));
        Assert.DoesNotContain("Bruch", SchrittErklaerung.Zu("Kehrwert auf beiden Seiten")!); Assert.Contains("Produktregel rückwärts", SchrittErklaerung.Zu("Partielle Integration: ∫ u·v' dx = u·v − ∫ u'·v dx"));
        Assert.Contains("größer als −1", SchrittErklaerung.Zu("Potenzregel an der Stelle 0: ∫ (x)^a konvergiert dort genau für a > −1"));
    }

    // ---------- 8 ----------
    [Fact(DisplayName = "T-0829c2 (8) Entdeckung: Aluminium 1825, Calcium 1808; „vor der Neuzeit“ nur für die elf Stoffe, die es wirklich waren")]
    public void Entdeckung()
    {
        Assert.Equal(1825, ElementDaten.Werte(13).Entdeckt); Assert.Equal(1808, ElementDaten.Werte(20).Entdeckt);
        Assert.Equal(["C", "S", "Fe", "Cu", "As", "Ag", "Sn", "Sb", "Au", "Hg", "Pb"], Elemente.Alle.Where(e => ElementDaten.Werte(e.Z).Entdeckt == 0).Select(e => e.Symbol));
        Assert.Equal((1886, 1844, 1824, 1981), (ElementDaten.Werte(9).Entdeckt, ElementDaten.Werte(44).Entdeckt, ElementDaten.Werte(14).Entdeckt, ElementDaten.Werte(107).Entdeckt)); // Fluor, Ruthenium, Silicium, Bohrium
    }

    // ---------- 9 ----------
    [Fact(DisplayName = "T-0829c2 (9) Massenzahl der Elemente ohne Standard-Atomgewicht = langlebigstes Isotop der eigenen Tabelle, für alle 118 geprüft")]
    public void Massenzahl()
    {
        foreach (var e in Elemente.Alle)
        {
            var l = ElementDaten.Isotope(e.Z); if (!e.MasseGeschaetzt) { Assert.Contains(l, i => i.Anteil > 0); continue; }
            var lang = l.MaxBy(i => i.Halbwertszeit ?? double.PositiveInfinity)!; Assert.True(lang.Massenzahl == e.Masse, $"{e.Symbol}: {e.Masse} gegen {lang.Massenzahl}"); Assert.DoesNotContain(l, i => i.Anteil > 0);
        }
    }

    // ---------- 10 und Kleinigkeiten an den Daten ----------
    [Fact(DisplayName = "T-0829c2 (10) Vorhergesagte und geschätzte Werte stehen gekennzeichnet in der Tabelle (Konfiguration ab Z = 104, Elektronegativität Am bis No)")]
    public void Vorhergesagt()
    {
        var z = Elemente.Csv().Split("\r\n"); string Letzte(int n) => z[n][(z[n].LastIndexOf(';') + 1)..];
        Assert.Contains("Vorhergesagte", z[0]); Assert.Equal("", Letzte(26)); Assert.Equal("", Letzte(103));
        for (var n = 104; n <= 118; n++) Assert.Contains("Elektronenkonfiguration", Letzte(n)); for (var n = 95; n <= 102; n++) Assert.Contains("Elektronegativität", Letzte(n));
    }

    [Fact(DisplayName = "T-0829c2 Daten: Astat und Francium überall „unbekannt“, Kohlenstoff mit einem Wert für den Übergang in Gas, Ta-180m dabei")]
    public void Datenkleinigkeiten()
    {
        foreach (var e in Elemente.Alle) Assert.Equal(ElementDaten.Zustand(e.Z, 298.15), e.Zustand);
        Assert.Equal("unbekannt", Elemente.Symbol("At")!.Zustand); Assert.Equal("unbekannt", Elemente.Symbol("Fr")!.Zustand);
        var c = ElementDaten.Werte(6).Siede!.Value; Assert.Equal(("fest", "gasförmig"), (ElementDaten.Zustand(6, c - 1), ElementDaten.Zustand(6, c)));
        var ta = ElementDaten.Isotope(73); Assert.Equal(0.012, ta.Single(i => i.Massenzahl == 180).Anteil!.Value, 3); Assert.Equal(100, ta.Sum(i => i.Anteil ?? 0), 2);
    }

    // ---------- 11 ----------
    [Fact(DisplayName = "T-0829c2 (11) Mehrdeutiger Punkt: „1.000 g“ und „1.000; 2.000“ werden nie stillschweigend als 1 und 2 gelesen")]
    public void Punkt()
    {
        var s = Stoffmengen.Rechne("CH4 + O2 -> CO2 + H2O", new Dictionary<string, string> { ["CH4"] = "1.000 g" }).Blatt.Schritte[0]; Assert.Contains("Schreibweise", s.Text); Assert.Contains("„1.000“ als 1", s.Formel);
        var l = R("1.000; 2.000", MatheArt.Statistik); Assert.Contains("„2.000“ als 2", l.Schritte[0].Formel); Assert.Contains("„1.250“ als 1,25", R("1.250*2").Schritte[0].Formel);
        foreach (var klar in new[] { "0.125*2", "1,000*2", "2.5*2", "1000*2" }) Assert.DoesNotContain(R(klar).Schritte, x => x.Text.Contains("Schreibweise"));
    }

    // ---------- 12 ----------
    [Theory(DisplayName = "T-0829c2 (12) Nahe Nullstellen werden einzeln gefunden und in der Anzeige unterschieden")]
    [InlineData("(x-1,0001)(x-1)", 1, 1.0001)] [InlineData("(x-1,00001)*(x-1)", 1, 1.00001)] [InlineData("(x-2,5)(x-2,50003)", 2.5, 2.50003)]
    public void Nahe(string f, double a, double b)
    {
        var l = S(f).Where(s => s.Art == "nullstelle").ToList(); Assert.True(l.Count == 2, Liste(l)); Assert.Equal(a, l[0].X, 8); Assert.Equal(b, l[1].X, 8); Assert.NotEqual(l[0].Text, l[1].Text);
    }

    // ---------- Kleinigkeiten ----------
    [Fact(DisplayName = "T-0829c2 Kleinigkeiten der Analyse: x^x ohne Grenze am Bildrand, Tiefpunkt von x²+10⁻¹² nicht „(0 | 0)“, ln(x) hat eine Definitionsgrenze und keine Polstelle")]
    public void Analysekleinigkeiten()
    {
        Assert.DoesNotContain(S("x^x"), s => s.X > 1); Assert.DoesNotContain(S("e^(x^3)", -20, 20), s => s.Name == "Definitionsgrenze");
        Assert.NotEqual("(0 | 0)", S("x^2+0,000000000001").Single(s => s.Art == "tiefpunkt").Text);
        var ln = S("ln(x)"); Assert.DoesNotContain(ln, s => s.Art == "polstelle"); Assert.Equal(0, Assert.Single(ln, s => s.Name == "Definitionsgrenze").X, 9);
    }

    [Fact(DisplayName = "T-0829c2 Schreibweise: [1,2; 3,4] und 2/3 : 4/5 sagen, wie gelesen wurde")]
    public void Lesart()
    {
        Assert.Contains(R("[1,2; 3,4]").Schritte, s => s.Text.Contains("Schreibweise") && s.Formel.Contains("[1 2; 3 4]")); Assert.DoesNotContain(R("[1 2; 3 4]").Schritte, s => s.Text.Contains("Schreibweise")); Assert.DoesNotContain(R("[1,5 2; 0 1]·[2; 1]").Schritte, s => s.Text.Contains("Schreibweise"));
        Assert.Contains(R("2/3 : 4/5").Schritte, s => s.Text.Contains("Schreibweise") && s.Formel.Contains("(4/5)")); Assert.DoesNotContain(R("2/3 : (4/5)").Schritte, s => s.Text.Contains("Schreibweise"));
    }

    [Fact(DisplayName = "T-0829c2 Chemie: „H2O 5“ wird erklärt statt als H₂O₅ gerechnet; Ladung mit Leerzeichen bleibt erlaubt; Gramm für Elektronen mit Meldung")]
    public void Chemiekleinigkeiten()
    {
        foreach (var f in new[] { "H2O 5", "Fe 2 O 3", "CuSO4 5H2O" }) Assert.Contains("Leerzeichen", Assert.Throws<FormatException>(() => Chemie.Molmasse(f)).Message);
        Assert.Equal(Chemie.Molmasse("SO4^2-").Summe, Chemie.Molmasse("SO4 2-").Summe, 9); Assert.Equal(18.015, Chemie.Molmasse(" H2 O ").Summe, 3);
        var e = Assert.Throws<FormatException>(() => Stoffmengen.Menge("5 g", 0)); Assert.Contains("Elektronen", e.Message); Assert.Equal(2, Stoffmengen.Menge("2 mol", 0)!.Value, 9);
    }

    [Fact(DisplayName = "T-0829c2 Anzeige: „x₁ = 3 = 3“ und doppelte Klammern in der Ableitung gibt es nicht mehr; x₁ = 10 + 3 bleibt ganz")]
    public void Anzeige()
    {
        Assert.Contains(R("x^2 = 9").Schritte, s => s.Formel == "x₁ = 3;  x₂ = −3"); Assert.Contains(R("x^2 - 20x + 91 = 0").Schritte, s => s.Formel.Contains("x₁ = 10 + 3 = 13"));
        foreach (var f in new[] { "x/(x+1)", "(x+1)/(x-1)", "1/(x^2+1)", "√(x+1)", "ln(x+1)/x", "(x^2+1)^3" })
        {
            var l = R(f, MatheArt.Ableiten); foreach (var t in l.Schritte.Select(s => s.Formel).Append(l.Ergebnis)) Assert.False(Doppelt(t), $"{f}: {t}");
        }
        static bool Doppelt(string s) // Klammerpaar, das genau ein anderes Klammerpaar enthält
        {
            var offen = new Stack<int>(); var paare = new HashSet<(int, int)>();
            for (var i = 0; i < s.Length; i++) if (s[i] == '(') offen.Push(i); else if (s[i] == ')' && offen.Count > 0) paare.Add((offen.Pop(), i));
            return paare.Any(p => paare.Contains((p.Item1 + 1, p.Item2 - 1)));
        }
    }
}
