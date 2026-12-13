using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c3: kleine Runde vor der Veröffentlichung. Nur vorhandene Schnittstellen, damit dieselben Tests auf dem alten Stand (f98080d6) rot sind.</summary>
public class T0829c3Tests
{
    static GraphWert W(string def) { var w = new GraphWelt([new("f", "funktion", def)])["f"]; Assert.Null(w.Fehler); return w; }
    static Untersuchung V(string def, double a = -10, double b = 10) => FunktionsAnalyse.Voll(W(def).Term!, a, b);
    static string Liste(Untersuchung u) => string.Join(" | ", u.Stellen.Select(s => $"{s.Art} {s.Text}")) + " " + u.Hinweis;
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));

    // ---------- 1 ----------
    [Theory(DisplayName = "T-0829c3 (1) Rechenrest: der Tiefpunkt von |x|, x⁴, x^(2/3) … ist genau (0 | 0)")]
    [InlineData("|x|")] [InlineData("x^4")] [InlineData("x^6")] [InlineData("x^10")] [InlineData("x^(2/3)")] [InlineData("√(x^2)")] [InlineData("(x^2)^20")] [InlineData("3*|x|")]
    public void Rechenrest(string f)
    {
        foreach (var (a, b) in new[] { (-10.0, 10.0), (-3.3, 7.1), (-0.71, 0.92), (-250.0, 190.0) })
        {
            var u = V(f, a, b); var t = Assert.Single(u.Stellen, s => s.Art == "tiefpunkt"); Assert.Equal("(0 | 0)", t.Text); Assert.Equal((0.0, 0.0), (t.X, t.Y)); Assert.Equal("x = 0", Assert.Single(u.Stellen, s => s.Art == "nullstelle").Text); Assert.DoesNotContain(u.Stellen, s => s.Art == "hochpunkt");
        }
    }

    [Theory(DisplayName = "T-0829c3 (1) Gegenprobe: wirklich kleine Werte werden nicht auf 0 gesetzt")]
    [InlineData("10^(-30)*x^2 + 10^(-20)", 1e-20)] [InlineData("|x| + 10^(-30)", 1e-30)] [InlineData("x^4 + 10^(-40)", 1e-40)] [InlineData("10^(-12)*(x^2+1)", 1e-12)] [InlineData("(x-1)^2 + 10^(-9)", 1e-9)]
    public void KleineWerte(string f, double y)
    {
        var u = V(f); var t = Assert.Single(u.Stellen, s => s.Art == "tiefpunkt"); Assert.Equal(1, t.Y / y, 9); Assert.DoesNotContain(" 0)", t.Text); Assert.DoesNotContain(u.Stellen, s => s.Art == "nullstelle");
    }

    [Fact(DisplayName = "T-0829c3 (1) Krumme Stellen bleiben krumm: gerundet wird nur, wenn die Funktion dort nicht schlechter ist")]
    public void Krumm()
    {
        Assert.Equal(1.23456, V("(x-1,23456)^4").Stellen.Single(s => s.Art == "tiefpunkt").X, 9); Assert.Equal(Math.Sqrt(2), V("|x-√2|").Stellen.Single(s => s.Art == "tiefpunkt").X, 12); Assert.Equal(Math.PI / 2, V("sin(x)", 0, 3).Stellen.Single(s => s.Art == "hochpunkt").X, 7);
    }

    // ---------- 3 ----------
    [Fact(DisplayName = "T-0829c3 (3) Doppelte neben einfacher Nullstelle im Abstand 0,008 bis 0,02: beide Nullstellen und beide Extrema")]
    public void DoppeltNebenEinfach()
    {
        var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        foreach (var a in new[] { 1.0, -2.3, 4.057, 0.0 })
            for (var k = 8; k <= 20; k++)
            {
                var b = a + k / 1000.0; string G(double v) => v < 0 ? $"(x+{(-v).ToString("0.###", de)})" : $"(x-{v.ToString("0.###", de)})"; var f = $"{G(a)}^2*{G(b)}"; var u = V(f);
                Assert.True(u.Stellen.Where(s => s.Art == "nullstelle").Select(s => Math.Round(s.X, 7)).SequenceEqual([Math.Round(a, 7), Math.Round(b, 7)]), f + ": " + Liste(u));
                Assert.Equal(a, Assert.Single(u.Stellen, s => s.Art == "hochpunkt").X, 7); Assert.Equal(a + (b - a) * 2 / 3, Assert.Single(u.Stellen, s => s.Art == "tiefpunkt").X, 7);
            }
    }

    [Theory(DisplayName = "T-0829c3 (3) x³ − 3x und Verwandte auch in sehr weiten Ausschnitten")]
    [InlineData("x^3 - 3x", 1e6, 3)] [InlineData("x^3 - 3x", 1e4, 3)] [InlineData("x^3 - 3x", 37_123, 3)] [InlineData("x^5 - 5x", 1e6, 3)] [InlineData("x^4 - 8x^2", 1e5, 3)] [InlineData("x^4 - 8x^2", 777, 3)] [InlineData("x^4 - 8x^2", 1e6, 3)] [InlineData("x - 4x/(x^2+1)", 1e5, 3)]
    public void WeiterAusschnitt(string f, double r, int nullstellen)
    {
        var u = V(f, -r, r * 0.93); Assert.True(nullstellen == u.Stellen.Count(s => s.Art == "nullstelle"), Liste(u)); var ex = u.Stellen.Where(s => s.Art is "hochpunkt" or "tiefpunkt").Select(s => Math.Round(s.X, 6)).ToArray();
        Assert.Equal(f.StartsWith("x^4") ? [-2.0, 0, 2] : f.Contains('/') ? [-0.68125, 0.68125] : new double[] { -1, 1 }, ex); Assert.Equal("", u.Hinweis);
        var k = V("√(1-x^2)", -r, r); Assert.Equal("(0 | 1)", Assert.Single(k.Stellen, s => s.Art == "hochpunkt").Text); Assert.Equal(2, k.Stellen.Count(s => s.Art == "nullstelle"));
    }

    [Theory(DisplayName = "T-0829c3 (3) Sehr flache Spitze: Hochpunkt von e^(−x²⁰) und 1/(1+x²⁰) bei 0")]
    [InlineData("e^(-x^20)")] [InlineData("1/(1+x^20)")] [InlineData("e^(-x^40)")]
    public void FlacheSpitze(string f) { foreach (var (a, b) in new[] { (-10.0, 10.0), (-3.3, 7.1), (-2.0, 1.5) }) { var h = Assert.Single(V(f, a, b).Stellen, s => s.Art is "hochpunkt" or "tiefpunkt"); Assert.Equal("hochpunkt (0 | 1)", $"{h.Art} {h.Text}"); } }

    [Fact(DisplayName = "T-0829c3 (3) Ein waagerechtes Stück hat keinen einzelnen Tiefpunkt: Hinweis statt Stille, nichts Erfundenes")]
    public void Waagerecht()
    {
        var u = V("|x-1| + |x+1|"); Assert.True(u.Stellen.All(s => s.Art == "achse"), Liste(u)); Assert.StartsWith("Nicht alles untersucht", u.Hinweis); Assert.Contains("waagerecht", u.Hinweis);
        foreach (var f in new[] { "x", "2", "x^3", "x^2", "|x|", "sin(x)", "e^x", "1/x", "x+|x|", "ln(x)", "(1-cos(x))/x^2", "√x", "x^20", "(x-1)^5", "tan(x)", "x+sin(x)" }) Assert.Equal("", V(f).Hinweis);
        foreach (var f in new[] { "e^x", "x^3", "tanh(x)", "x*e^(-x)", "ln(x)" }) { var w = V(f, -1000, 1000); Assert.Equal("", w.Hinweis); Assert.Equal(f == "x*e^(-x)" ? 1 : 0, w.Stellen.Count(s => s.Art is "hochpunkt" or "tiefpunkt")); } // e^(−x) läuft hinten unter die kleinste darstellbare Zahl
    }

    [Fact(DisplayName = "T-0829c3 (3) Gegenprobe in weiten Ausschnitten (±10 bis ±1.000.000): 1000 zufällige Polynome, kein erfundener Punkt und höchstens zwei, bei denen einer fehlt")]
    public void PolynomeWeit()
    {
        var r = new Random(5); var fehlt = new List<string>();
        for (var n = 0; n < 1000; n++)
        {
            var z = Enumerable.Range(0, r.Next(1, 6)).Select(_ => r.Next(-500, 500)).Distinct().Order().ToList(); var t = Polynom.Aus(new Produkt([.. z.Select(q => Term.Plus(new Var("x"), new Zahl(new Bruch(-q, 100))))]))!.AlsTerm(); var weit = Math.Pow(10, r.Next(1, 7)); var u = FunktionsAnalyse.Voll(t, -weit, weit * 0.9);
            var f = $"±{weit} [{string.Join(", ", z)}]: {Liste(u)}"; var nn = u.Stellen.Where(s => s.Art == "nullstelle").ToList(); var ex = u.Stellen.Count(s => s.Art is "hochpunkt" or "tiefpunkt");
            Assert.True(nn.All(s => z.Any(q => Math.Abs(q / 100.0 - s.X) < 1e-6)) && ex < z.Count, f); if (nn.Count < z.Count || ex < z.Count - 1) fehlt.Add(f);
        }
        Assert.True(fehlt.Count <= 2, string.Join("\n", fehlt));
    }

    [Fact(DisplayName = "T-0829c3 (3) Gegenprobe an 600 zufälligen Polynomen mit bekannten Nullstellen: nichts erfunden, nichts still weggelassen – als Produkt und ausmultipliziert")]
    public void Polynome()
    {
        var r = new Random(829); var fehler = new List<string>(); var still = 0;
        for (var n = 0; n < 600; n++)
        {
            var ns = new SortedDictionary<int, int>(); var k = r.Next(1, 5); // Nullstellen in Tausendsteln → Vielfachheit
            while (ns.Count < k) { var z = ns.Count > 0 && r.Next(3) == 0 ? ns.Keys.First() + r.Next(8, 60) : r.Next(-8000, 8000); if (ns.Keys.All(q => Math.Abs(q - z) >= 8)) ns[z] = r.Next(4) == 0 ? 2 : r.Next(12) == 0 ? 3 : 1; }
            var t = (Term)new Produkt([.. ns.Select(q => Term.Hoch(Term.Plus(new Var("x"), new Zahl(new Bruch(-q.Key, 1000))), q.Value))]); var ausm = n % 2 == 1; if (ausm) t = Polynom.Aus(t)!.AlsTerm();
            var u = FunktionsAnalyse.Voll(t, -10, 10); var f = t.ToString() + " [" + string.Join(", ", ns.Select(q => $"{q.Key / 1000.0}^{q.Value}")) + "]: " + Liste(u); double D(double x) => ns.Sum(q => q.Value / (x - q.Key / 1000.0)); // f'/f
            var soll = ns.Keys.Select(q => q / 1000.0).ToList(); var ist = u.Stellen.Where(s => s.Art == "nullstelle").Select(s => s.X).ToList();
            var ex = ns.Where(q => q.Value % 2 == 0).Select(q => q.Key / 1000.0).ToList(); for (var i = 1; i < soll.Count; i++) { double a = soll[i - 1], b = soll[i]; for (var j = 0; j < 100; j++) { var m = (a + b) / 2; if (D(m) > 0) a = m; else b = m; } ex.Add((a + b) / 2); }
            ex.Sort(); var exIst = u.Stellen.Where(s => s.Art is "hochpunkt" or "tiefpunkt").Select(s => s.X).ToList(); var tol = !ausm ? 1e-6 : u.Hinweis.Length > 0 ? 1.2e-2 : 4e-3; // mit Hinweis ist es nur die ungefähre Lage der ganzen Gruppe
            if (ist.Any(x => soll.All(q => Math.Abs(q - x) > tol)) || exIst.Any(x => ex.All(q => Math.Abs(q - x) > tol)) || ist.Count > soll.Count || exIst.Count > ex.Count || u.Stellen.Any(s => s.Art is not ("nullstelle" or "hochpunkt" or "tiefpunkt" or "achse"))) fehler.Add("erfunden " + f);
            else if (ist.Count < soll.Count || exIst.Count < ex.Count) { if (u.Hinweis.Length == 0) still++; if (!ausm) fehler.Add("fehlt " + f); else if (u.Hinweis.Length == 0) fehler.Add("still " + f); }
        }
        Assert.True(fehler.Count == 0, $"{fehler.Count} Fehler, {still} still:\n" + string.Join("\n", fehler.Take(12)));
    }

    // ---------- 4 ----------
    [Theory(DisplayName = "T-0829c3 (4) Nicht unterstützte Funktionen werden beim Namen genannt, kein Regler wird vorgeschlagen")]
    [InlineData("floor(x)", "floor")] [InlineData("sign(x)", "sign")] [InlineData("round(x)", "round")] [InlineData("2*ceil(x)+1", "ceil")] [InlineData("sgn(x)", "sgn")] [InlineData("max(x; 2)", "max")] [InlineData("arsinh(x)", "arsinh")] [InlineData("asinh(x)", "asinh")] [InlineData("sec(x)", "sec")] [InlineData("Floor(x)", "Floor")] [InlineData("xfloor(x)", "floor")]
    public void NichtUnterstuetzt(string f, string name)
    {
        var o = new GraphObjekt("g", "funktion", f); Assert.Empty(GraphWelt.FehlendeRegler(o, [new("r", "funktion", "x^2")])); var m = new GraphWelt([o])["g"].Fehler; Assert.Contains($"„{name}“", m); Assert.Contains("unterstützt", m); Assert.DoesNotContain("Regler", m);
        Assert.Contains($"„{name}“", Assert.Throws<FormatException>(() => TermLeser.Lies(f)).Message);
    }

    [Theory(DisplayName = "T-0829c3 (4) Stückweise Funktionen: ehrliche Meldung")]
    [InlineData("x^2 für x<0")] [InlineData("x wenn x > 0 sonst 0")] [InlineData("stückweise(x; 1)")] [InlineData("falls(x; 1)")] [InlineData("x ≥ 1")]
    public void Stueckweise(string f)
    {
        var o = new GraphObjekt("g", "funktion", f); Assert.Empty(GraphWelt.FehlendeRegler(o, [])); Assert.Contains("tückweise", new GraphWelt([o])["g"].Fehler);
    }

    [Fact(DisplayName = "T-0829c3 (4) Produkte aus Buchstaben bleiben Produkte: „ab(x+1)“ und „mx“ schlagen weiter Regler vor; „f(x)“ mit f, l, o, r bleibt ein Aufruf")]
    public void ProdukteBleiben()
    {
        Assert.Equal(["a", "b"], GraphWelt.FehlendeRegler(new("g", "funktion", "ab(x+1)"), []).Select(o => o.Name)); Assert.Equal(["b", "m"], GraphWelt.FehlendeRegler(new("g", "funktion", "mx+b"), []).Select(o => o.Name));
        Assert.Equal(9, new GraphWelt([new("r", "funktion", "x^2"), new("g", "funktion", "r(x)")])["g"].F!(3)); Assert.Equal(Math.Sin(2), W("sin(x)").F!(2));
    }

    [Theory(DisplayName = "T-0829c3 (4) sinh, cosh, tanh und cot rechnen richtig: Werte und Ableitung")]
    [InlineData("sinh(x)")] [InlineData("cosh(x)")] [InlineData("tanh(x)")] [InlineData("cot(x)")] [InlineData("sinh(2x-1)")] [InlineData("x*tanh(x)")]
    public void Hyperbel(string f)
    {
        double Soll(double x) => f switch { "sinh(x)" => Math.Sinh(x), "cosh(x)" => Math.Cosh(x), "tanh(x)" => Math.Tanh(x), "cot(x)" => Math.Cos(x) / Math.Sin(x), "sinh(2x-1)" => Math.Sinh(2 * x - 1), _ => x * Math.Tanh(x) };
        var w = W(f); var ab = GraphWelt.Uebersetze(MatheKern.Ableitung(w.Term!, "x")); foreach (var x in new[] { -2.7, -0.4, 0.3, 1.9, 5.1 }) { Assert.Equal(Soll(x), w.F!(x), 9); Assert.Equal((Soll(x + 1e-5) - Soll(x - 1e-5)) / 2e-5, ab(x), 4); }
    }

    [Fact(DisplayName = "T-0829c3 (4) Stammfunktion von sinh und cosh mit Probe; cot hat Polstellen, tanh keine; tanh und cot sagen ehrlich, wenn das Integral nicht geht")]
    public void HyperbelStellen()
    {
        foreach (var f in new[] { "sinh(x)", "cosh(2x)" }) Assert.All(R(f, MatheArt.Integrieren).Proben, p => Assert.True(p.Ok, p.Text)); Assert.Contains("kann der Mathe-Helfer nicht", Assert.Throws<ArgumentException>(() => R("tanh(x)", MatheArt.Integrieren)).Message);
        var cot = V("cot(x)", -4, 4).Stellen; Assert.Equal([-Math.PI, 0, Math.PI], cot.Where(s => s.Art == "polstelle").Select(s => s.X), (a, b) => Math.Abs(a - b) < 1e-9); Assert.Equal(2, cot.Count(s => s.Art == "nullstelle"));
        var th = V("tanh(x)").Stellen; Assert.Equal(["achse", "nullstelle"], th.Select(s => s.Art).Order()); Assert.Equal("(0 | 1)", Assert.Single(V("cosh(x)").Stellen, s => s.Art == "tiefpunkt").Text);
    }

    // ---------- Sicherheit: Argument verdoppelnde Funktionen ----------
    static string Tief(string fn, int n, string kern = "x") => string.Concat(Enumerable.Repeat(fn + "(", n)) + kern + new string(')', n);
    /// <summary>Antwort innerhalb der Rechenzeit; läuft abgeschirmt, damit ein Einfrieren den Test rot macht statt anzuhalten.</summary>
    static string Antwort(Func<string> f, double sekunden = 1)
    {
        // T-0829c6: Rechenzeit des Fadens, nicht die Wanduhr – sonst zählten auf einem ausgelasteten Rechner die anderen Programme mit
        string r = ""; var ms = Fadenzeit.Miss(() => { try { r = f(); } catch (Exception e) when (e is not OutOfMemoryException) { r = "✗ " + e.Message; } });
        Assert.True(ms <= sekunden * 1000, $"Antwort erst nach {ms:0} ms Rechenzeit (Grenze {sekunden} s)"); return r;
    }

    [Theory(DisplayName = "T-0829c3 (Sicherheit) 45-fach geschachtelt, auch aus einer fremden Datei: verständliche Meldung in unter 1 s, überall wo Ausdrücke gelesen werden")]
    [InlineData("sinh", "x")] [InlineData("cosh", "x")] [InlineData("cot", "x")] [InlineData("cot", "1")] [InlineData("sinh", "r(x)")]
    public void Baumbombe(string fn, string kern)
    {
        TermLeser.Lies("x"); var f = Tief(fn, 45, kern); var o = new GraphObjekt("f", "funktion", f);
        string[] a = [Antwort(() => new GraphWelt([o, new("r", "funktion", "x")])["f"].Fehler!), Antwort(() => GraphWelt.Eingabe("f(x) = " + f, ["r"])?.Def ?? "leer")]; Assert.Contains("zu groß", a[0]);
        if (kern != "r(x)") foreach (var art in new[] { MatheArt.Automatisch, MatheArt.Vereinfachen, MatheArt.Ableiten, MatheArt.Integrieren, MatheArt.Gleichung }) Assert.Contains("zu groß", Antwort(() => R(art == MatheArt.Gleichung ? f + " = 2" : f, art).Ergebnis));
        Assert.Contains("zu groß", Antwort(() => TermLeser.Lies(Tief(fn, 45, kern == "1" ? "1" : "x")).Schluessel));
    }

    [Fact(DisplayName = "T-0829c3 (Sicherheit) Verweisketten und gemischte Schachtelung: Antwort in unter 1 s")]
    public void Baumbombe_Verweise()
    {
        var l = Enumerable.Range(0, 20).Select(i => new GraphObjekt(((char)('A' + i)).ToString().ToLowerInvariant(), "funktion", i == 0 ? "sinh(x)" : $"cosh({(char)('a' + i - 1)}(x))")).Where(o => o.Name is not ("e" or "x")).ToList();
        Assert.Contains("zu groß", Antwort(() => string.Join("|", new GraphWelt(l).Objekte.Select(o => new GraphWelt(l)[o.Name].Fehler)))); Assert.Contains("zu groß", Antwort(() => new GraphWelt([new("f", "funktion", "sinh(cosh(sinh(x)))"), new("g", "funktion", "f(f(f(f(f(x)))))")])["g"].Fehler!));
        Assert.Contains("zu groß", Antwort(() => new GraphWelt([new("f", "funktion", "sinh(cosh(sinh(cosh(x))))"), new("g", "funktion", "f'''(x)")])["g"].Fehler!, 3.5));
    }

    [Fact(DisplayName = "T-0829c3 (Sicherheit) Jede Schachtelung bis 12 gibt beim Ableiten, Vereinfachen, Integrieren und Lösen in höchstens 4 s eine Antwort")]
    public void Schachtelung_rechnet_oder_meldet()
    {
        foreach (var fn in new[] { "sinh", "cosh", "cot", "tanh" }) foreach (var n in new[] { 3, 5, 7, 9, 12 }) foreach (var art in new[] { MatheArt.Vereinfachen, MatheArt.Ausmultiplizieren, MatheArt.Ableiten, MatheArt.Integrieren, MatheArt.Gleichung }) Assert.NotEqual("", Antwort(() => R(Tief(fn, n) + (art == MatheArt.Gleichung ? " = 2" : ""), art).Ergebnis, 4));
    }

    [Theory(DisplayName = "T-0829c3 (Sicherheit) Gewöhnliche Schachtelung bis Tiefe 3 rechnet weiter: Wert, Ableitung und Graph")]
    [InlineData("sinh")] [InlineData("cosh")] [InlineData("tanh")] [InlineData("cot")]
    public void Schachtelung_bleibt(string fn)
    {
        double F(double x) => fn switch { "sinh" => Math.Sinh(x), "cosh" => Math.Cosh(x), "tanh" => Math.Tanh(x), _ => 1 / Math.Tan(x) };
        for (var n = 1; n <= 3; n++)
        {
            double Soll(double x) { for (var k = 0; k < n; k++) x = F(x); return x; }
            double Steigung(double x) { var m = 1.0; for (var k = 0; k < n; k++) { var y = F(x); m *= fn switch { "sinh" => Math.Cosh(x), "cosh" => Math.Sinh(x), "tanh" => 1 - y * y, _ => -1 - y * y }; x = y; } return m; }
            var w = W(Tief(fn, n)); var ab = GraphWelt.Uebersetze(MatheKern.Ableitung(w.Term!, "x")); foreach (var x in new[] { 0.31, 0.74 }) { Assert.Equal(1, w.F!(x) / Soll(x), 9); Assert.Equal(1, ab(x) / Steigung(x), 8); }
            Assert.StartsWith("f'(x)", R(Tief(fn, n), MatheArt.Ableiten).Ergebnis); Assert.NotEmpty(V(Tief(fn, n), -1, 1).Stellen);
        }
    }

    // ---------- 6 ----------
    [Fact(DisplayName = "T-0829c3 (6) Einzahl bei genau einer Einheit: „1 Minute“, nie „1 Minuten“")]
    public void Einzahl()
    {
        Assert.Equal("1 Minute", Elemente.Symbol("Bh") is { } bh ? ElementDaten.Isotope(bh.Z).Single(i => i.Massenzahl == 270).HalbwertszeitText : ""); Assert.Equal(("1 Sekunde", "1 Stunde", "1 Tag", "1 Jahr", "2 Minuten", "1,5 Stunden"), (ElementDaten.Dauer(1), ElementDaten.Dauer(3600), ElementDaten.Dauer(86400), ElementDaten.Dauer(31_556_952), ElementDaten.Dauer(120), ElementDaten.Dauer(5400)));
        foreach (var e in Elemente.Alle) foreach (var i in ElementDaten.Isotope(e.Z)) Assert.DoesNotMatch(@"(^|\s)1 (Jahre|Tage|Stunden|Minuten|Sekunden|Millisekunden|Mikrosekunden)$", i.HalbwertszeitText);
    }

    [Fact(DisplayName = "T-0829c3 (6) Ts und Og: Halogen und Edelgas sind vorhergesagt, so steht es auch in der Tabelle")]
    public void Vorhergesagt()
    {
        var csv = Elemente.Csv().Split("\r\n"); foreach (var s in new[] { "Ts", "Og" }) Assert.Contains("Kategorie", csv.Single(z => z.Contains($";{s};")).Split(';')[^1]); foreach (var s in new[] { "Cl", "At", "Rn", "Ar" }) Assert.DoesNotContain("Kategorie", csv.Single(z => z.Contains($";{s};")).Split(';')[^1]);
    }
}
