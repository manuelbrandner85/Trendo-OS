using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c: Graphwelt (Algebra-Liste), Funktionsanalyse, Matrizen, Statistik, Erklärungen, Elementdaten, Isotope, Stoffmengen, Verbindungen.</summary>
public class T0829cMatheNaturTests
{
    static GraphWelt Welt(params (string N, string A, string D)[] o) => new(o.Select(x => new GraphObjekt(x.N, x.A, x.D)));
    static Term T(string def) { var w = Welt(("f", "funktion", def))["f"]; Assert.Null(w.Fehler); return w.Term!; }
    static List<double> Xe(string def, string art, double a = -10, double b = 10) => [.. FunktionsAnalyse.Untersuche(T(def), a, b).Where(s => s.Art == art).Select(s => s.X)];

    static void Nah(double[] soll, List<double> ist, double tol = 1e-7)
    {
        Assert.True(soll.Length == ist.Count, $"erwartet {string.Join("; ", soll)} – gefunden {string.Join("; ", ist)}");
        for (var i = 0; i < soll.Length; i++) Assert.True(Math.Abs(soll[i] - ist[i]) <= tol, $"{soll[i]} gegen {ist[i]}");
    }

    // ---------------- Funktionsanalyse ----------------
    public static TheoryData<string, double[], double[], double[], double[]> Kurven => new()
    {
        // Term, Nullstellen, Hochpunkte, Tiefpunkte, Polstellen
        { "x^2 - 5x + 6", [2, 3], [], [2.5], [] },
        { "x^3 - 3x", [-Math.Sqrt(3), 0, Math.Sqrt(3)], [-1], [1], [] },
        { "(x-2)^2", [2], [], [2], [] },                          // Berührstelle ohne Vorzeichenwechsel
        { "-(x+1)^4", [-1], [-1], [], [] },
        { "1/x", [], [], [], [0] },                               // Pol mit Vorzeichenwechsel ist keine Nullstelle
        { "1/(x-1)^2", [], [], [], [1] },
        { "(x^2-1)/(x-2)", [-1, 1], [2 - Math.Sqrt(3)], [2 + Math.Sqrt(3)], [2] },
        { "|x|", [0], [], [0], [] },
        { "|x-1| - 2", [-1, 3], [], [1], [] },
        { "5", [], [], [], [] },
        { "e^x", [], [], [], [] },
        { "ln(x)", [1], [], [], [0] },
        { "sin(x)^2 + cos(x)^2", [], [], [], [] },                // überall 1: kein Rauschen als Extremum
        { "x^(1/3)", [0], [], [], [] },
        { "0,001x^2 - 0,001", [-1, 1], [], [0], [] },
        { "1000000x", [0], [], [], [] },
    };

    [Theory(DisplayName = "T-0829c Analyse: Nullstellen, Extrema und Polstellen stimmen mit den bekannten Werten überein")]
    [MemberData(nameof(Kurven))]
    public void Analyse(string f, double[] nst, double[] hoch, double[] tief, double[] pol)
    {
        Nah(nst, Xe(f, "nullstelle")); Nah(hoch, Xe(f, "hochpunkt"), 1e-5); Nah(tief, Xe(f, "tiefpunkt"), 1e-5); Nah(pol, Xe(f, "polstelle"));
    }

    [Fact(DisplayName = "T-0829c Analyse: Sinus und Tangens im Bogenmaß – alle Stellen im Bereich, Tangens mit Polen")]
    public void Winkel()
    {
        Nah([-2 * Math.PI, -Math.PI, 0, Math.PI, 2 * Math.PI], Xe("sin(x)", "nullstelle", -7, 7));
        Nah([-1.5 * Math.PI, Math.PI / 2], Xe("sin(x)", "hochpunkt", -7, 7), 1e-5);
        Nah([-1.5 * Math.PI, -Math.PI / 2, Math.PI / 2, 1.5 * Math.PI], Xe("tan(x)", "polstelle", -5, 5));
        Nah([-Math.PI, 0, Math.PI], Xe("tan(x)", "nullstelle", -5, 5));
    }

    [Theory(DisplayName = "T-0829c Analyse: hebbare Lücken mit Grenzwert, keine Polstelle")]
    [InlineData("(x^2-1)/(x-1)", 1, 2)]
    [InlineData("sin(x)/x", 0, 1)]
    [InlineData("(1-cos(x))/x^2", 0, 0.5)]
    [InlineData("(x^2-0,09)/(x-0,3)", 0.3, 0.6)]
    [InlineData("x/x", 0, 1)]
    public void Luecken(string f, double x, double grenz)
    {
        var l = FunktionsAnalyse.Untersuche(T(f), -10, 10); var s = Assert.Single(l, q => q.Art == "luecke");
        Assert.Equal(x, s.X, 7); Assert.Equal(grenz, s.Y, 5); Assert.DoesNotContain(l, q => q.Art == "polstelle");
        Assert.DoesNotContain(l, q => q.Art == "nullstelle" && Math.Abs(q.X - x) < 1e-6);
    }

    [Fact(DisplayName = "T-0829c Analyse: Definitionsgrenzen (Wurzel, Arkussinus) und Schnitt mit der y-Achse")]
    public void Raender()
    {
        Nah([2], Xe("√(x-2)", "rand")); Nah([2], Xe("√(x-2)", "nullstelle"));
        Nah([-1, 1], Xe("asin(x)", "rand"));
        Assert.Equal(6, Assert.Single(FunktionsAnalyse.Untersuche(T("x^2-5x+6"), -1, 9), s => s.Art == "achse").Y, 9);
        Assert.DoesNotContain(FunktionsAnalyse.Untersuche(T("ln(x)"), -5, 5), s => s.Art == "achse");
        Assert.Empty(FunktionsAnalyse.Untersuche(T("√(-1-x^2)"), -5, 5)); // nirgends definiert
        Assert.Empty(FunktionsAnalyse.Untersuche(T("x"), 5, 5));
    }

    [Fact(DisplayName = "T-0829c Analyse: 200 zufällige Polynome – gefundene Nullstellen sind genau die eingebauten")]
    public void Zufall()
    {
        var r = new Random(829);
        for (var n = 0; n < 200; n++)
        {
            var st = Enumerable.Range(0, r.Next(1, 5)).Select(_ => r.Next(-18, 19) / 2.0).Distinct().Order().ToArray();
            var f = (r.Next(2) == 0 ? "-" : "") + r.Next(1, 5) + string.Concat(st.Select(x => $"*(x-({x.ToString(System.Globalization.CultureInfo.InvariantCulture)}))" + (r.Next(4) == 0 ? "^2" : "")));
            Nah(st, Xe(f, "nullstelle"));
        }
    }

    [Fact(DisplayName = "T-0829c Schnittpunkte: Parabel mit Gerade, Berührung, kein Schnitt, gleiche Kurven; kein Schnitt an der Polstelle")]
    public void Schnitt()
    {
        var s = FunktionsAnalyse.Schnitt(T("x^2"), T("x+2"), -10, 10, out var g); Assert.False(g);
        Nah([-1, 2], [.. s.Select(p => p.X)]); Nah([1, 4], [.. s.Select(p => p.Y)]);
        Nah([1], [.. FunktionsAnalyse.Schnitt(T("x^2"), T("2x-1"), -10, 10, out _).Select(p => p.X)]);
        Assert.Empty(FunktionsAnalyse.Schnitt(T("x^2"), T("-1"), -10, 10, out _));
        Assert.Empty(FunktionsAnalyse.Schnitt(T("(x+1)^2"), T("x^2+2x+1"), -10, 10, out g)); Assert.True(g);
        Nah([-1, 1], [.. FunktionsAnalyse.Schnitt(T("1/x"), T("x"), -10, 10, out _).Select(p => p.X)]);
    }

    [Theory(DisplayName = "T-0829c: die übersetzte Funktion rechnet wie die Auswertung des Kerns, auch an undefinierten Stellen")]
    [InlineData("x^3 - 2x + 1/(x-1)")] [InlineData("√(x) + ln(x+2)")] [InlineData("x^(2/3) + x^(-1/3)")] [InlineData("e^(-x^2)*sin(3x)")] [InlineData("x^x")] [InlineData("|tan(x)| + atan(x)")] [InlineData("log(x) + acos(x/10)")]
    public void Uebersetzt(string f)
    {
        var t = T(f); var u = GraphWelt.Uebersetze(t);
        for (var x = -9.75; x < 10; x += 0.25)
        {
            var soll = Auswertung.Wert(t, new Dictionary<string, double> { ["x"] = x }); var ist = u(x);
            if (!double.IsFinite(soll)) Assert.True(double.IsNaN(ist), $"{f} bei {x}: {ist}"); else Assert.True(Math.Abs(soll - ist) <= 1e-9 * Math.Max(1, Math.Abs(soll)), $"{f} bei {x}: {soll} gegen {ist}");
        }
    }

    // ---------------- Graphwelt ----------------
    [Fact(DisplayName = "T-0829c Graphwelt: Regler, Verkettung f(g(x)), Ableitung f'(x), f''(x), Werte und Punkte hängen zusammen")]
    public void Verweise()
    {
        var w = Welt(("a", "regler", "2"), ("f", "funktion", "a*x^2 + 1"), ("g", "funktion", "f(x+1)"), ("h", "funktion", "f'(x)"), ("k", "funktion", "f''(x)"), ("b", "wert", "f(3) - 1"),
            ("A", "punkt", "(1,5; f(1,5))"), ("B", "punkt", "(x(A) + 1; 2y(A))"), ("p", "funktion", "a f(x)"));
        Assert.All(w.Objekte, o => Assert.Null(w[o.Name].Fehler));
        Assert.Equal(19, w["g"].F!(2), 9); Assert.Equal(12, w["h"].F!(3), 9); Assert.Equal(4, w["k"].F!(7), 9); Assert.Equal(18, w["b"].Zahl!.Value, 9); Assert.Equal(6, w["p"].F!(1), 9);
        Assert.Equal((1.5, 5.5), w["A"].Punkt); Assert.Equal("f", w["A"].AufKurve); Assert.Equal((2.5, 11.0), w["B"].Punkt); Assert.False(w["B"].Frei);
        Assert.Equal("f(x) = a·x² + 1", w["f"].Anzeige); Assert.Equal("A = (1,5 | 5,5)", w["A"].Anzeige);
    }

    [Fact(DisplayName = "T-0829c Graphwelt: Fehler bleiben beim Objekt und sind verständlich (unbekannt, im Kreis, nicht definiert, Schreibfehler)")]
    public void Fehler()
    {
        var w = Welt(("f", "funktion", "g(x)+1"), ("g", "funktion", "f(x)"), ("h", "funktion", "c*x"), ("k", "funktion", "x +* 2"), ("b", "wert", "1/0"), ("A", "punkt", "(1)"), ("B", "punkt", "(x(C); 1)"), ("C", "punkt", "(x(B); 1)"), ("q", "funktion", "x^2"));
        Assert.Contains("im Kreis", w["f"].Fehler); Assert.Contains("im Kreis", w["g"].Fehler); Assert.Contains("„c“ ist noch nicht festgelegt", w["h"].Fehler);
        Assert.NotNull(w["k"].Fehler); Assert.Contains("nicht", w["b"].Fehler); Assert.Contains("zwei Koordinaten", w["A"].Fehler); Assert.Contains("im Kreis", w["B"].Fehler);
        Assert.Null(w["q"].Fehler); Assert.Equal(9, w["q"].F!(3), 9); // ein Fehler reißt die anderen nicht mit
        Assert.Contains("gibt es nicht", w["z"].Fehler);
    }

    [Theory(DisplayName = "T-0829c Eingabezeile: Festlegungen werden erkannt, Rechnungen bleiben Rechnungen")]
    [InlineData("f(x) = x^2", "f", "funktion", "x^2")] [InlineData("y = 2x + 1", "f", "funktion", "2x + 1")] [InlineData("h(t) = t^2", "h", "funktion", null)] [InlineData("a = 2", "a", "regler", "2")] [InlineData("a = -1,5", "a", "regler", "-1,5")]
    [InlineData("c = 2a + 1", "c", "wert", "2a + 1")] [InlineData("A = (2; 3)", "A", "punkt", "(2; 3)")] [InlineData("A(2|3)", "A", "punkt", "(2|3)")] [InlineData("(1; 2)", "A", "punkt", "(1; 2)")] [InlineData("Kreis(A; 3)", "s", "figur", "Kreis(A; 3)")]
    [InlineData("3x + 7 = 22", null, null, null)] [InlineData("x = 5", null, null, null)] [InlineData("2x + 3y = 12; x - y = 1", null, null, null)] [InlineData("y = 2x; y = x + 1", null, null, null)] [InlineData("x^2 + 1", null, null, null)] [InlineData("3/4 + 5/6", null, null, null)] [InlineData("(x + 3)^2", null, null, null)] [InlineData("a = a + 1 = 3", null, null, null)]
    public void Eingabe(string text, string? name, string? art, string? def)
    {
        var o = GraphWelt.Eingabe(text, []);
        if (name is null) { Assert.Null(o); return; }
        Assert.NotNull(o); Assert.Equal((name, art), (o.Name, o.Art)); if (def is not null) Assert.Equal(def, o.Def);
        else Assert.Equal(9, Welt((o.Name, o.Art, o.Def))[o.Name].F!(3), 9);
    }

    [Fact(DisplayName = "T-0829c Eingabezeile: „Zeichnen“ macht auch einen einfachen Ausdruck zur Funktion; fehlende Buchstaben werden Regler; ungültige Namen werden erklärt")]
    public void Zeichnen()
    {
        var o = GraphWelt.Eingabe("m*x + b", ["f"], immer: true)!; Assert.Equal(("g", "funktion"), (o.Name, o.Art));
        var r = GraphWelt.FehlendeRegler(o, []); Assert.Equal(["b", "m"], r.Select(x => x.Name).Order()); Assert.All(r, x => Assert.Equal("regler", x.Art));
        Assert.Null(new GraphWelt([.. r, o])["g"].Fehler);
        Assert.Throws<FormatException>(() => GraphWelt.Eingabe("x(x) = 2", [])); Assert.Throws<FormatException>(() => GraphWelt.Eingabe("f(x) =", [])); Assert.Throws<FormatException>(() => GraphWelt.Eingabe("x + (", [], true));
        Assert.Equal("f_1", GraphWelt.FreierName("funktion", [.. "fghpqrst".Select(c => c.ToString())]));
    }

    [Theory(DisplayName = "T-0829c Punkte: Komma, Strichpunkt und senkrechter Strich; Mehrdeutiges wird abgelehnt")]
    [InlineData("(1,5; -2)", "1,5", "-2")] [InlineData("(2|3)", "2", "3")] [InlineData("(2, 3)", "2", "3")] [InlineData("(2,3)", "2", "3")] [InlineData("(sin(1); √(2))", "sin(1)", "√(2)")]
    public void Punkte(string def, string x, string y) => Assert.Equal((x, y), GraphWelt.Koordinaten(def));

    [Fact] public void Punkte_mehrdeutig() { Assert.Throws<FormatException>(() => GraphWelt.Koordinaten("(1,5,2,5)")); Assert.Throws<FormatException>(() => GraphWelt.Koordinaten("(1;2;3)")); }

    [Fact(DisplayName = "T-0829c Figuren: Länge, Fläche, Umfang, Geradengleichung; überschlagenes Vieleck ohne falsche Fläche")]
    public void Figuren()
    {
        var w = Welt(("A", "punkt", "(0;0)"), ("B", "punkt", "(3;0)"), ("C", "punkt", "(3;4)"), ("D", "punkt", "(0;4)"), ("s", "figur", "Strecke(A; C)"), ("t", "figur", "Vieleck(A, B, C)"), ("u", "figur", "Kreis(A; B)"), ("v", "figur", "Gerade(A; C)"),
            ("w", "figur", "Vieleck(A;C;B;D)"), ("r", "figur", "Gerade(B; C)"), ("k", "figur", "Kreis(A; -1)"), ("l", "figur", "Strecke(A; Z)"));
        Assert.Equal(5, w["s"].Zahl!.Value, 9); Assert.Equal(6, w["t"].Zahl!.Value, 9); Assert.Contains("Umfang 12", w["t"].Anzeige); Assert.Equal(3, w["u"].Radius, 9); Assert.Contains("28,2743", w["u"].Anzeige);
        Assert.Contains("y = 1,3333x", w["v"].Anzeige); Assert.Contains("x = 3", w["r"].Anzeige); Assert.Null(w["w"].Zahl); Assert.Contains("überschneiden", w["w"].Anzeige); Assert.Contains("größer als 0", w["k"].Fehler); Assert.Contains("„Z“ gibt es nicht", w["l"].Fehler);
    }

    // ---------------- Matrizen, Vektoren, Statistik, Erklärungen ----------------
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));

    [Theory(DisplayName = "T-0829c Matrizen und Vektoren: bekannte Ergebnisse, jede Probe bestanden")]
    [InlineData("[1 2; 3 4]", "Determinante = −2; Inverse = [−2  1; 3/2  −1/2]")] [InlineData("[1 2; 3 4]·[5 6; 7 8]", "[19  22; 43  50]")] [InlineData("[1; 2; 3]·[4; 5; 6]", "32")] [InlineData("[1; 2; 3]×[4; 5; 6]", "[−3; 6; −3]")]
    [InlineData("[3; 4]", "Länge = 5")] [InlineData("[1 2; 2 4]", "Determinante = 0; keine Inverse")] [InlineData("det[2 0 1; 1 3 2; 1 1 1]", "0")] [InlineData("[1 2 3; 4 5 6]", "Rang = 2")] [InlineData("[1 2; 3 4]^T", "[1  3; 2  4]")]
    [InlineData("[1 1; 0 1]^5", "[1  5; 0  1]")] [InlineData("[2 0; 0 4]^-1", "[1/2  0; 0  1/4]")] [InlineData("2·[1 2; 3 4] + [1 0; 0 1]", "[3  4; 6  9]")] [InlineData("[1,5 2; 0 1]·[2; 1]", "[5; 1]")]
    public void Matrizen(string e, string soll)
    {
        var l = R(e); Assert.Equal(MatheArt.Matrix, l.Art); Assert.Equal(soll, l.Ergebnis); Assert.True(l.ProbeOk, string.Join("\n", l.Proben.Select(p => p.Text))); Assert.NotEmpty(l.Schritte);
    }

    [Theory(DisplayName = "T-0829c Matrizen: Unmögliches wird erklärt, statt zu raten")]
    [InlineData("[1 2; 3]", "gleich viele")] [InlineData("[1 2]·[3 4]", "Spalte")] [InlineData("[1 2; 2 4]^-1", "keine Inverse")] [InlineData("[1; 2]×[3; 4]", "drei Einträgen")] [InlineData("[1 2; 3 4] + [1; 2]", "gleich groß")] [InlineData("[1 a]", "keine Zahl")] [InlineData("[1 2; 3 4", "Klammer")]
    public void MatrizenFehler(string e, string teil) => Assert.Contains(teil, Assert.ThrowsAny<Exception>(() => R(e, MatheArt.Matrix)).Message);

    [Fact(DisplayName = "T-0829c Determinante: 60 zufällige Matrizen bis 8×8 – Gauß und Entwicklung nach Laplace stimmen überein")]
    public void Determinanten()
    {
        var r = new Random(15);
        for (var k = 0; k < 60; k++) { var n = k < 2 ? 8 : 2 + k % 5; var m = "[" + string.Join("; ", Enumerable.Range(0, n).Select(_ => string.Join(" ", Enumerable.Range(0, n).Select(_ => r.Next(-4, 5))))) + "]"; Assert.True(MatheKern.Rechne(new(MatheArt.Matrix, m), TimeSpan.FromSeconds(30)).ProbeOk, m); }
    }

    [Fact(DisplayName = "T-0829c Statistik: Mittelwert, Median, Modus, Streuung – exakt und mit Probe")]
    public void Statistik()
    {
        var l = R("2; 4; 4; 4; 5; 5; 7; 9"); Assert.Equal(MatheArt.Statistik, l.Art); Assert.Equal("Mittelwert = 5; Median = 4,5; σ = 2; s ≈ 2,13809", l.Ergebnis); Assert.True(l.ProbeOk); Assert.Contains(l.Schritte, s => s.Formel.Contains("4 (je 3-mal)"));
        Assert.StartsWith("Mittelwert ≈ 0,333333; Median = 0", R("0;0;1").Ergebnis);
        Assert.Contains("mindestens zwei", Assert.Throws<FormatException>(() => R("5", MatheArt.Statistik)).Message);
    }

    [Fact(DisplayName = "T-0829c Erklärungen: zu den Schritten der Grundaufgaben gibt es überwiegend eine Erklärung")]
    public void Erklaerungen()
    {
        string[] a = ["x^2 - 5x + 6 = 0", "2x + 3y = 12; x - y = 1", "3/4 + 5/6", "3x + 7 = 22", "[1 2; 3 4]", "2;4;4;9"]; var alle = a.SelectMany(x => R(x).Schritte).Concat(R("x^2*sin(x)", MatheArt.Ableiten).Schritte).Concat(R("x*e^x", MatheArt.Integrieren).Schritte).ToList();
        var mit = alle.Count(s => SchrittErklaerung.Zu(s.Text) is not null); Assert.True(mit >= alle.Count * 0.6, $"{mit} von {alle.Count}: " + string.Join(" | ", alle.Where(s => SchrittErklaerung.Zu(s.Text) is null).Select(s => s.Text)));
        Assert.Null(SchrittErklaerung.Zu("Ganz anderer Text"));
    }

    // ---------------- Elementdaten ----------------
    [Fact(DisplayName = "T-0829c Elementdaten: 118 Zeilen, plausible Bereiche, Stichproben; Ungesichertes ist „unbekannt“")]
    public void Elementdaten()
    {
        for (var z = 1; z <= 118; z++)
        {
            var w = ElementDaten.Werte(z);
            if (w.Radius is { } r) Assert.InRange(r, 28, 260); if (w.Ionisierung is { } i) Assert.InRange(i, 3.8, 24.6); if (w.Dichte is { } d) Assert.InRange(d, 0.00008, 23); if (w.Schmelz is { } s && w.Siede is { } b && z is not 33) Assert.True(s < b, $"Z {z}");
            if (z >= 104) Assert.Equal((null, null, null, null, null), (w.Radius, w.Ionisierung, w.Schmelz, w.Siede, w.Dichte));
        }
        var fe = ElementDaten.Werte(26); Assert.Equal(7.902, fe.Ionisierung!.Value, 3); Assert.Equal(1811, fe.Schmelz!.Value, 0); Assert.Equal(7.874, fe.Dichte!.Value, 3); Assert.Equal(0, fe.Entdeckt);
        Assert.Equal(24.587, ElementDaten.Werte(2).Ionisierung!.Value, 3); Assert.Equal(57, ElementDaten.Werte(9).Radius!.Value); Assert.Null(ElementDaten.Werte(85).Siede); Assert.Null(ElementDaten.Werte(87).Schmelz);
        Assert.Equal(Enumerable.Range(1, 118).MaxBy(z => ElementDaten.Werte(z).Ionisierung ?? 0), 2); Assert.Equal(Enumerable.Range(1, 103).MinBy(z => ElementDaten.Werte(z).Ionisierung ?? 99), 55); // Helium höchste, Caesium niedrigste
    }

    [Fact(DisplayName = "T-0829c Aggregatzustand: bei 25 °C wie im Periodensystem; andere Temperaturen; Unbekanntes bleibt unbekannt")]
    public void Zustand()
    {
        foreach (var e in Elemente.Alle) { var z = ElementDaten.Zustand(e.Z, 298.15); if (z != "unbekannt") Assert.True(z == e.Zustand, $"{e.Symbol}: {z} gegen {e.Zustand}"); }
        Assert.Equal("flüssig", ElementDaten.Zustand(31, 310)); Assert.Equal("fest", ElementDaten.Zustand(80, 200)); Assert.Equal("gasförmig", ElementDaten.Zustand(80, 700)); Assert.Equal("flüssig", ElementDaten.Zustand(7, 70));
        Assert.Equal("fest", ElementDaten.Zustand(33, 880)); Assert.Equal("gasförmig", ElementDaten.Zustand(33, 900)); Assert.Equal("gasförmig", ElementDaten.Zustand(6, 4000)); Assert.Equal("unbekannt", ElementDaten.Zustand(110, 298.15)); Assert.Equal("flüssig", ElementDaten.Zustand(2, 1));
    }

    [Fact(DisplayName = "T-0829c Isotope: zu jedem Element, Anteile ergeben 100 %, das Mittel der Massenzahlen passt zur Atommasse; Halbwertszeiten lesbar")]
    public void Isotope()
    {
        foreach (var e in Elemente.Alle)
        {
            var l = ElementDaten.Isotope(e.Z); Assert.NotEmpty(l); Assert.Equal(l.Count, l.Select(i => i.Massenzahl).Distinct().Count());
            var nat = l.Where(i => i.Anteil is not null).ToList(); if (nat.Count == 0) continue;
            Assert.Equal(100, nat.Sum(i => i.Anteil!.Value), 1); Assert.Equal(e.Masse, nat.Sum(i => i.Anteil!.Value * i.Massenzahl) / 100, 0.15);
        }
        var c14 = ElementDaten.Isotope(6).Single(i => i.Massenzahl == 14); Assert.Equal("5.700 Jahre", c14.HalbwertszeitText); Assert.Equal("β⁻", c14.Zerfall); Assert.Equal("stabil", ElementDaten.Isotope(6)[2].HalbwertszeitText);
        Assert.Equal("4,47 Mrd. Jahre", ElementDaten.Isotope(92).Single(i => i.Massenzahl == 238).HalbwertszeitText); Assert.Equal("12,3 Jahre", ElementDaten.Isotope(1).Single(i => i.Massenzahl == 3).HalbwertszeitText);
        Assert.EndsWith("·10¹⁹ Jahre", ElementDaten.Isotope(83).Single(i => i.Massenzahl == 209).HalbwertszeitText); Assert.Equal("580 Mikrosekunden", ElementDaten.Isotope(118)[0].HalbwertszeitText);
    }

    // ---------------- Stoffmengen, Verbindungen ----------------
    [Fact(DisplayName = "T-0829c Stoffmengen: begrenzender Stoff, Masse der Produkte, Rest und Massenerhaltung")]
    public void Stoechiometrie()
    {
        var e = Stoffmengen.Rechne("H2 + O2 -> H2O", new Dictionary<string, string> { ["H2"] = "4 g", ["O2"] = "16 g" });
        Assert.True(e.Zeilen.Single(z => z.Stoff.Text == "O2").Begrenzend); var w = e.Zeilen.Single(z => z.Produkt); Assert.Equal(18.015, w.Umgesetzt * w.Molmasse, 2); Assert.Equal(1.984, e.Zeilen.Single(z => z.Stoff.Text == "H2").Rest!.Value * 2.016, 2);
        Assert.All(e.Blatt.Proben, p => Assert.True(p.Ok, p.Text)); Assert.Contains("H₂O", e.Blatt.Ergebnis);
        var nur = Stoffmengen.Rechne("CaCO3 -> CaO + CO2", new Dictionary<string, string> { ["CaCO3"] = "0,5 mol" }); Assert.Equal(22.0, nur.Zeilen.Single(z => z.Stoff.Text == "CO2") is var c ? c.Umgesetzt * c.Molmasse : 0, 1);
        Assert.Equal(2, Stoffmengen.Menge("2 kg", 1000)!.Value, 9); Assert.Equal(0.005, Stoffmengen.Menge("5 mmol", 1)!.Value, 9); Assert.Null(Stoffmengen.Menge("", 5));
        Assert.Contains("mindestens einen", Assert.Throws<FormatException>(() => Stoffmengen.Rechne("H2 + O2 -> H2O", new Dictionary<string, string>())).Message);
        Assert.Throws<FormatException>(() => Stoffmengen.Menge("5 Löffel", 1)); Assert.Throws<FormatException>(() => Stoffmengen.Menge("0 g", 1)); Assert.Throws<FormatException>(() => Stoffmengen.Menge("viel", 1));
    }

    [Fact(DisplayName = "T-0829c Verbindungen: alle Formeln lesbar und eindeutig, Suche nach mehreren Elementen")]
    public void VerbindungenListe()
    {
        Assert.True(Verbindungen.Alle.Count >= 100); Assert.Equal(Verbindungen.Alle.Count, Verbindungen.Alle.Select(v => v.Formel).Distinct().Count()); Assert.All(Verbindungen.Alle, v => Assert.True(Chemie.Molmasse(v.Formel).Summe > 1));
        Assert.Contains(Verbindungen.Mit("Na", "Cl"), v => v.Name == "Kochsalz"); Assert.All(Verbindungen.Mit("H", "O"), v => Assert.True(v.Elemente.Contains("H") && v.Elemente.Contains("O"))); Assert.Empty(Verbindungen.Mit("He"));
        Assert.Equal(249.68, Chemie.Molmasse("CuSO4·5H2O").Summe, 1);
    }

    [Fact(DisplayName = "T-0829c Foto: nur Rechenzeilen, Nummern und Fließtext entfallen, typografische Zeichen werden umgesetzt, höchstens 20 Zeilen")]
    public void FotoZeilen()
    {
        Assert.Equal(["3x + 7 = 22", "3/4 * 5/6", "f(x) = x^2 - 4", "sin(x) = 0,5", "12 : 4"], FotoAufgaben.Zeilen("Hausaufgabe Seite 12\n1) 3x + 7 = 22\n2) 3/4 × 5/6\nBitte sauber schreiben (2 Seiten)\nc)  f(x) = x^2 – 4.\n4. sin(x) = 0,5\n12 ÷ 4\n17\n\n"));
        Assert.Empty(FotoAufgaben.Zeilen("")); Assert.Empty(FotoAufgaben.Zeilen(new string('1', 5000) + "=2")); Assert.Equal(FotoAufgaben.MaxZeilen, FotoAufgaben.Zeilen(string.Concat(Enumerable.Repeat("1 + 1\n", 100))).Count);
    }

    [Fact(DisplayName = "T-0829c LaufenderSchritt: viele Änderungen sind ein Rückgängig-Schritt; nach Beenden, fremdem Schritt, Rückgängig oder schreibgeschützt richtig getrennt")]
    public void EinSchritt()
    {
        var d = new Programs.ProgramDocument("STUDIO-MATH-01", "t", new System.Text.Json.Nodes.JsonObject { ["a"] = "" }); var s = new Programs.LaufenderSchritt(d, "Text"); void A(string t) => s.Schreibe(x => x["a"] = t);
        A("1"); A("12"); A("123"); Assert.Single(d.History); Assert.Equal("123", d.Text("a")); Assert.False(s.Schreibe(x => { }) && d.History.Count > 1);
        d.Edit("anders", x => x["b"] = 1); A("1234"); Assert.Equal(3, d.History.Count); d.Undo(); Assert.Equal("123", d.Text("a")); A("neu"); Assert.False(d.CanRedo); d.Undo(); Assert.Equal("123", d.Text("a"));
        A("x"); s.Beende(); A("y"); d.Undo(); Assert.Equal("x", d.Text("a"));
    }
}
