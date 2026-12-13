using System.Diagnostics;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c Sicherheitsprüfung: präparierte Eingaben (riesige Längen, Verschachtelung, Verweisketten, Potenzketten) enden mit einer Meldung –
/// nie mit einem Stapelüberlauf (der ließe sich nicht abfangen) und nie ohne Zeitgrenze. Gerechnet wird mit kleinem Stapel, damit Reserve bleibt.</summary>
public class T0829cGrenzenTests
{
    /// <summary>Auf einem Thread mit nur 768 KB Stapel ausführen (das Fenster hat mindestens 1 MB) und die Dauer messen.</summary>
    static (T? Wert, Exception? Fehler) Knapp<T>(Func<T> f, double maxSekunden = 8)
    {
        T? w = default; Exception? e = null; var sw = Stopwatch.StartNew();
        var t = new Thread(() => { try { w = f(); } catch (Exception x) { e = x; } }, 768 * 1024); t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "hängt"); Assert.True(sw.Elapsed.TotalSeconds < maxSekunden, $"dauerte {sw.Elapsed.TotalSeconds:0.0} s");
        return (w, e);
    }
    static void Meldung(Exception? e, int max = 410) { Assert.True(e is FormatException or ArgumentException or OverflowException or OperationCanceledException or DivideByZeroException or InvalidOperationException, e?.ToString() ?? "keine Meldung"); Assert.InRange(e!.Message.Length, 10, max); }
    static string X(string s, int n) => string.Concat(Enumerable.Repeat(s, n));
    static GraphWelt Welt(params (string N, string A, string D)[] o) => new(o.Select(x => new GraphObjekt(x.N, x.A, x.D)));
    static string Matrix(string s) => MatheKern.Rechne(new MatheAuftrag(MatheArt.Matrix, s)).Ergebnis;

    public static TheoryData<string> Boese => new()
    {
        X("(", 100_000), X("-", 100_000), X("[", 100_000), X("√", 100_000), X("|", 100_000), X("2^", 100_000), X("det", 100_000), X("x²", 60_000), X("1e50000;", 12_000), "x" + X("²", 100_000), X("sin(", 30_000),
        // dieselben Muster knapp unter den Längengrenzen: hier muss der Zähler greifen
        X("(", 1990), X("-", 1990) + "1", X("- ", 900) + "x", X("√", 1990) + "2", X("2^", 990) + "2", X("2^-", 600) + "2", "x" + X("²", 1990), X("sin(", 490), X("sin ", 490) + "x", X("|1+", 490), X("1/(1+", 199) + "x" + X(")", 199), X("√(1+", 199) + "x" + X(")", 199), X("-(", 199) + "x" + X(")", 199),
        "[1 2; 3 4]·" + X("(", 4900), "[1 2; 3 4]·" + X("-", 4900) + "1", X("det", 1600) + "[1 2; 3 4]", X("det(", 1200) + "[1 2; 3 4]", "[1 2; 3 4]" + X("·2", 2400), "[9 9; 9 9]" + X("^12", 1600), "[9 9; 9 9]" + X("^12^T", 900), X("(", 60) + "[9 8; 7 6]" + X(")^12", 60),
        X("x=1;", 1249), X("1e999;", 3000),
    };

    [Theory(DisplayName = "T-0829c Grenzen: präparierte Texte enden in jeder Aufgabenart mit einem Ergebnis oder einer verständlichen Meldung, ohne Stapelüberlauf"), MemberData(nameof(Boese))]
    public void Mathe_haelt_stand(string text)
    {
        foreach (var art in Enum.GetValues<MatheArt>())
        {
            var (w, e) = Knapp(() => MatheKern.Rechne(new MatheAuftrag(art, text), TimeSpan.FromSeconds(1)));
            if (text.Length > 20_000) Assert.Contains("zu lang", e!.Message); else if (w is null) Meldung(e);
        }
        var (g, gf) = Knapp(() => Welt(("f", "funktion", text), ("a", "regler", text), ("b", "wert", text), ("A", "punkt", text), ("B", "punkt", $"({text};1)"), ("u", "figur", $"Kreis(A; {text})"), ("h", "funktion", "f'''(f(x))"))); Assert.Null(gf);
        foreach (var o in g!.Objekte) { Assert.InRange(g[o.Name].Anzeige.Length, 1, 5000); if (text.Length > 2000) Assert.NotNull(g[o.Name].Fehler); }
        if (Knapp(() => Calc.Eval(text)) is { Fehler: { } c }) Meldung(c, 5100);
        foreach (var f in new Action[] { () => Chemie.Lies(text), () => Chemie.Ausgleichen(text + " -> " + text), () => Chemie.Ausgleichen("H2 + O2 -> " + text), () => Einheiten.Ausrechnen(text), () => Einheiten.Ausrechnen("1 m in " + text), () => Einheiten.Lies(text), () => Stoffmengen.Menge(text, 1) })
            Meldung(Knapp(() => { f(); return 0; }).Fehler ?? new FormatException("gerechnet, keine Meldung nötig"), 2500);
    }

    [Fact(DisplayName = "T-0829c Grenzen: 100.000 Klammern und Vorzeichen werden vor dem Lesen abgelehnt (Matrix, Statistik, Automatisch), unter der Länge greift die Verschachtelung")]
    public void Matrix_Laenge_und_Tiefe()
    {
        foreach (var art in new[] { MatheArt.Automatisch, MatheArt.Matrix, MatheArt.Statistik })
            foreach (var z in new[] { "(", "-" }) { var (_, e) = Knapp(() => MatheKern.Rechne(new MatheAuftrag(art, "[1 2; 3 4]" + X(z, 100_000)))); Assert.IsType<FormatException>(e); Assert.Contains("zu lang", e.Message); }
        foreach (var t in new[] { X("(", 101) + "[1 2; 3 4]" + X(")", 101), X("-", 101) + "[1 2; 3 4]" }) Assert.Contains("verschachtelte", Assert.Throws<FormatException>(() => Matrix(t)).Message);
        Assert.Equal("[1  2; 3  4]", Matrix(X("(", 90) + "[1 2; 3 4]·1" + X(")", 90))); Assert.Equal("[1  2; 3  4]", Matrix(X("-", 90) + "[1 2; 3 4]·1"));
    }

    [Fact(DisplayName = "T-0829c Grenzen: Potenzketten in Matrizen – Hochzahl und Stellenzahl begrenzt, 2^3^2 = 512 wie im übrigen Mathe-Helfer, normale Potenzen unverändert")]
    public void Potenzketten()
    {
        Assert.Equal("[512  1024]", Matrix("2^3^2·[1 2]")); Assert.Equal("512", MatheKern.Rechne(new MatheAuftrag(MatheArt.Automatisch, "2^3^2")).Ergebnis.Split(' ')[0]);
        Assert.Equal(Matrix("[1 1; 0 1]^9"), Matrix("[1 1; 0 1]^3^2")); Assert.Equal("[1  9; 0  1]", Matrix("[1 1; 0 1]^3^2")); Assert.Equal("[1  2; 0  1]", Matrix("[1 1; 0 1]^2^1^12")); Assert.Equal("[1  -1; 0  1]", Matrix("[1 1; 0 1]^-1").Replace('−', '-'));
        Assert.Equal("[1  0; -1  1]", Matrix("[1 1; 0 1]^-1^T").Replace('−', '-')); Assert.Equal("[1  0; 12  1]", Matrix("[1 1; 0 1]^T^12")); Assert.Equal("[1  2; 0  1]", Matrix("([1 1; 0 1]^-2)^-1"));
        foreach (var t in new[] { "9" + X("^12", 30) + "·[1 2]", "[9 9; 9 9]" + X("^12", 30) }) Assert.Contains("ganze Kette", Knapp(() => Matrix(t), 4).Fehler!.Message);
        foreach (var t in new[] { X("(", 30) + "[9 9; 9 8]" + X(")^12", 30), "[9 9; 9 8]" + X("^12^T", 30), X("(", 30) + "9" + X(")^12", 30) + "·[1 2]", X("(", 30) + "[0,9 0,7; 0,3 0,1]" + X(")^-12", 30) }) Assert.Contains("zu groß", Knapp(() => Matrix(t), 4).Fehler!.Message);
        Assert.Contains("zu lang", Assert.Throws<FormatException>(() => Matrix("[1 2]" + X("·1", 300))).Message);
        // volle Größe bleibt möglich
        var acht = "[" + string.Join("; ", Enumerable.Range(0, 8).Select(i => string.Join(" ", Enumerable.Range(0, 8).Select(j => i == j ? "12,5" : (i * 7 + j * 3) % 10 + ",25")))) + "]";
        Assert.Contains("Inverse", Matrix(acht)); Assert.True(MatheKern.Rechne(new MatheAuftrag(MatheArt.Matrix, acht + "^12")).ProbeOk);
    }

    [Fact(DisplayName = "T-0829c Grenzen: 40 Werte, die sich je verdoppeln, rechnen genau; Funktionen, Wurzeln und Quadrate, die ausufern, enden mit Meldung in der Zeitgrenze")]
    public void Verdopplung()
    {
        static string N(int i) => "a_" + i;
        GraphObjekt[] Kette(string art, Func<string, string> f, string ende) => [.. Enumerable.Range(0, 40).Select(i => new GraphObjekt(N(i), art, i == 39 ? ende : f(N(i + 1))))];
        GraphWelt W(GraphObjekt[] o, double max = 3) { var (w, e) = Knapp(() => new GraphWelt(o), max); Assert.Null(e); return w!; }
        var zahl = W(Kette("wert", n => $"{n}+{n}", "1")); Assert.Equal(Math.Pow(2, 39), zahl[N(0)].Zahl); Assert.All(zahl.Objekte, o => Assert.Null(zahl[o.Name].Fehler));
        Assert.Equal(0.1 * Math.Pow(2, 39), W(Kette("wert", n => $"{n}+{n}", "0,1"))[N(0)].Zahl!.Value, 3);
        var quadrat = W(Kette("wert", n => $"{n}·{n}", "3")); Assert.Contains("zu groß", quadrat[N(0)].Fehler); Assert.Equal(Math.Pow(3, 16), quadrat[N(35)].Zahl);
        Assert.Contains("zu groß", W(Kette("wert", n => $"{n}+{n}", "√2"))[N(0)].Fehler);
        var f = W(Kette("funktion", n => $"{n}(x)+{n}(x)", "x²")); Assert.Contains("zu groß", f[N(0)].Fehler); Assert.Equal(32.0, f[N(37)].F!(2) * 2);
        Assert.Contains("zu groß", W(Kette("funktion", n => $"{n}({n}(x))", "x²+x"))[N(0)].Fehler);
        Assert.NotNull(W(Kette("funktion", n => $"{n}'''(x)·{n}''(x)", "sin(x²)·exp(x)/(x+1)"))[N(0)].Fehler);
        // Regler, die selbst eine verbotene Verdopplung über Platzhalter und Punkte versuchen
        Assert.NotNull(W([new("f", "funktion", X("(x+x)·", 200) + "1"), new("g", "funktion", "f(f(f(x)))"), new("h", "funktion", "g(g(x))")])["h"].Fehler);
    }

    [Fact(DisplayName = "T-0829c Grenzen: Verweise im Kreis (a → a, a → b → a, über Punkte) und lange Ketten werden gemeldet, unbeteiligte Objekte rechnen weiter")]
    public void Kreise()
    {
        var w = Welt(("a", "wert", "a+1"), ("b", "wert", "c"), ("c", "wert", "b"), ("f", "funktion", "g(x)"), ("g", "funktion", "f'(x)"), ("A", "punkt", "(k;1)"), ("k", "wert", "x(A)"), ("B", "punkt", "(x(B);1)"), ("h", "funktion", "x+2"));
        foreach (var n in "abcfgAkB") Assert.Contains("im Kreis", w[n.ToString()].Fehler); Assert.Equal(5, w["h"].F!(3));
        var kette = new GraphWelt([.. Enumerable.Range(0, 60).Select(i => new GraphObjekt("k_" + i, "wert", i == 59 ? "1" : $"-(-(-k_{i + 1}))"))]); Assert.Null(kette["k_0"].Fehler); Assert.Equal(-1, kette["k_0"].Zahl);
        var tief = Knapp(() => Welt(("f", "funktion", "x+1"), ("g", "funktion", X("f(", 300) + "x" + X(")", 300)), ("h", "funktion", X("f(", 50) + "x" + X(")", 50)))).Wert!; Assert.Contains("verschachtelte", tief["g"].Fehler); Assert.Equal(50, tief["h"].F!(0));
        // Tiefe über eine Kette von Funktionen: jede für sich erlaubt, zusammen zu tief
        var sinus = Knapp(() => new GraphWelt([.. Enumerable.Range(0, 60).Select(i => new GraphObjekt("s_" + i, "funktion", i == 59 ? "x" : X("sin(", 80) + $"s_{i + 1}(x)" + X(")", 80)))])).Wert!; Assert.NotNull(sinus["s_0"].Fehler); Assert.Null(sinus["s_58"].Fehler);
    }

    [Fact(DisplayName = "T-0829c Grenzen: Chemie – zu viele Stoffe, riesige Zahlen und verschachtelte Anzahlen werden gemeldet statt falsch gerechnet")]
    public void Chemie_Grenzen()
    {
        foreach (var t in new[] { "H99999999999", "((((H10000)10000)10000)10000)10000", "Fe^99999999999+", "99999999999H2O" }) Meldung(Knapp(() => Chemie.Lies(t)).Fehler);
        Assert.Contains("26 Stoffe", Assert.Throws<FormatException>(() => Chemie.Ausgleichen(string.Join(" + ", Enumerable.Repeat("H2", 30)) + " -> O2")).Message);
        Assert.Equal("2 H₂ + O₂ → 2 H₂O", Chemie.Ausgleichen("H2 + O2 -> H2O").Gleichung); Assert.Equal(10, Chemie.Lies("CuSO4·5H2O").Anzahl("H"));
    }

    [Fact(DisplayName = "T-0829c Grenzen: eine innere Zeitgrenze verlängert die äußere nicht")]
    public void Zeitgrenze()
    {
        using var aussen = Rechenzeit.Grenze(TimeSpan.FromMilliseconds(20));
        using (Rechenzeit.Grenze(TimeSpan.FromSeconds(30))) { Thread.Sleep(60); Assert.Throws<OperationCanceledException>(Rechenzeit.Pruefe); }
    }

    [Fact(DisplayName = "T-0829c Grenzen: normale Statistik mit 1000 Werten und Summen mit Brüchen rechnet weiter")]
    public void Statistik_gross() =>
        Assert.StartsWith("Mittelwert = 500,5", MatheKern.Rechne(new MatheAuftrag(MatheArt.Statistik, string.Join("; ", Enumerable.Range(1, 1000)))).Ergebnis);
}
