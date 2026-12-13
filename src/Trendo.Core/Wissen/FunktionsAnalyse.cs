namespace Trendo.Core.Wissen;

/// <summary>Eine ablesbare Stelle. Art: nullstelle, hochpunkt, tiefpunkt, polstelle, luecke (hebbar, Y = Grenzwert), rand (Grenze des Definitionsbereichs), achse (Schnitt mit der y-Achse), schnittpunkt.</summary>
public sealed record Stelle(string Art, double X, double Y)
{
    public string Name => Art switch
    {
        "nullstelle" => "Nullstelle", "hochpunkt" => "Hochpunkt", "tiefpunkt" => "Tiefpunkt", "polstelle" => "Polstelle", "luecke" => "Definitionslücke", "rand" => "Definitionsgrenze",
        "achse" => "Schnitt mit der y-Achse", _ => "Schnittpunkt",
    };
    public string Text => Art switch
    {
        "nullstelle" => $"x {GraphWelt.Gleich(X)}", "polstelle" or "rand" => $"bei x {GraphWelt.Gleich(X)}",
        "luecke" => $"bei x {GraphWelt.Gleich(X)}, Grenzwert {GraphWelt.Rund(Y)}", _ => $"({GraphWelt.Rund(X)} | {GraphWelt.Rund(Y)})",
    };
}

/// <summary>T-0829c: besondere Stellen einer Funktion im sichtbaren Bereich – rechnerisch gesucht und danach geprüft, damit keine Polstelle als Nullstelle erscheint.
/// Polstellen und Lücken kommen aus dem Aufbau des Terms (Nenner, Logarithmus, Tangens), nicht nur aus dem Kurvenbild.</summary>
public static class FunktionsAnalyse
{
    public const int MaxJeArt = 40;
    const int Proben = 1600;

    public static IReadOnlyList<Stelle> Untersuche(Term t, double von, double bis)
    {
        if (!(bis > von) || !double.IsFinite(bis - von)) return [];
        var f = GraphWelt.Uebersetze(t); var r = new List<Stelle>();
        var krit = Kritisch(t, von, bis, f, r);
        var xs = Gitter(von, bis, krit); var ys = Array.ConvertAll(xs, x => f(x));
        Nullstellen(f, t, xs, ys, krit, x => r.Add(new("nullstelle", x, 0)));
        Extrema(f, t, xs, ys, krit, r);
        Raender(f, xs, ys, krit, r);
        if (von <= 0 && bis >= 0 && !r.Any(s => s.Art is "polstelle" or "luecke" && s.X == 0) && f(0) is var y0 && double.IsFinite(y0)) r.Add(new("achse", 0, Glatt(y0)));
        return [.. r.GroupBy(s => s.Art).SelectMany(g => g.OrderBy(s => Math.Abs(s.X - (von + bis) / 2)).Take(MaxJeArt)).OrderBy(s => s.X)];
    }

    /// <summary>Schnittpunkte zweier Funktionen im Bereich. Sind beide überall gleich, ist die Liste leer und <paramref name="gleich"/> wahr.</summary>
    public static IReadOnlyList<Stelle> Schnitt(Term a, Term b, double von, double bis, out bool gleich)
    {
        gleich = false; if (!(bis > von) || !double.IsFinite(bis - von)) return [];
        var d = Term.Plus(a, Term.Minus(b)); var f = GraphWelt.Uebersetze(d); var fa = GraphWelt.Uebersetze(a);
        var krit = Kritisch(d, von, bis, f, null); var xs = Gitter(von, bis, krit); var ys = Array.ConvertAll(xs, x => f(x));
        var endlich = ys.Where(double.IsFinite).ToList(); if (endlich.Count == 0) return [];
        var mass = xs.Select(fa).Where(double.IsFinite).Select(Math.Abs).Max();
        if (endlich.All(y => Math.Abs(y) <= 1e-11 * Math.Max(1, mass))) { gleich = true; return []; }
        var r = new List<Stelle>(); Nullstellen(f, d, xs, ys, krit, x => { var y = fa(x); if (double.IsFinite(y)) r.Add(new("schnittpunkt", x, Glatt(y))); });
        return [.. r.OrderBy(s => s.X)];
    }

    static double Glatt(double v) => Math.Abs(v) < 1e-11 ? 0 : v;

    /// <summary>Stellen, an denen der Term aufhören kann, definiert zu sein; ordnet sie als Polstelle oder hebbare Lücke ein.</summary>
    static List<double> Kritisch(Term t, double von, double bis, Func<double, double> f, List<Stelle>? r)
    {
        var terme = new List<Term>();
        void Walk(Term u)
        {
            switch (u)
            {
                case Summe s: foreach (var g in s.Glieder) Walk(g); break;
                case Produkt p: foreach (var g in p.Faktoren) Walk(g); break;
                case Potenz w:
                    if (w.Basis.Enthaelt("x") && (w.Exponent.Enthaelt("x") || Auswertung.Wert(w.Exponent) < 0)) terme.Add(w.Basis);
                    Walk(w.Basis); Walk(w.Exponent); break;
                case Fkt k:
                    if (k.Argument.Enthaelt("x")) { if (k.Name == "tan") terme.Add(new Fkt("cos", k.Argument)); else if (k.Name is "ln" or "log") terme.Add(k.Argument); }
                    Walk(k.Argument); break;
            }
        }
        Walk(t);
        var stellen = new List<double>();
        foreach (var n in terme.DistinctBy(x => x.Schluessel).Take(40))
        {
            var nf = GraphWelt.Uebersetze(n); var xs = Gitter(von, bis, []); var ys = Array.ConvertAll(xs, x => nf(x));
            Nullstellen(nf, n, xs, ys, [], x => { if (stellen.All(s => Math.Abs(s - x) > 1e-7 * Math.Max(1, Math.Abs(x)))) stellen.Add(x); });
        }
        stellen.Sort();
        if (r is null) return stellen;
        for (var i = 0; i < stellen.Count; i++)
        {
            var x = stellen[i];
            var h = Math.Min((bis - von) * 1e-3, 1e-2); // so klein, dass keine Nachbarstelle dazwischenliegt
            if (i > 0) h = Math.Min(h, (x - stellen[i - 1]) / 4);
            if (i + 1 < stellen.Count) h = Math.Min(h, (stellen[i + 1] - x) / 4);
            var (lv, lw) = Grenzwert(f, x, -h); var (rv, rw) = Grenzwert(f, x, h);
            if (lv == Verhalten.Unbeschraenkt || rv == Verhalten.Unbeschraenkt) r.Add(new("polstelle", x, double.NaN));
            else if (lv == Verhalten.Endlich && rv == Verhalten.Endlich && Math.Abs(lw - rw) <= 1e-3 * Math.Max(1, Math.Abs(lw)) && Undefiniert(terme, x)) r.Add(new("luecke", x, Glatt(Math.Round((lw + rw) / 2, 7))));
        }
        return stellen;
    }

    /// <summary>Ist an dieser Stelle wirklich ein Nenner (oder Logarithmus) null, auch wenn Rundung noch einen Wert liefert?</summary>
    static bool Undefiniert(List<Term> terme, double x) => terme.Any(n => GraphWelt.Uebersetze(n)(x) is var v && Math.Abs(v) <= 1e-9 * Math.Max(1, Math.Abs(x)));

    enum Verhalten { Keins, Endlich, Unbeschraenkt }
    static (Verhalten, double) Grenzwert(Func<double, double> f, double x, double h)
    {
        double a = f(x + h), b = f(x + h / 10), c = f(x + h / 100);
        if (!double.IsFinite(a) || !double.IsFinite(b) || !double.IsFinite(c)) return (Verhalten.Keins, 0);
        double d1 = Math.Abs(b - a), d2 = Math.Abs(c - b);
        if (d2 <= 1e-7 * Math.Max(1, Math.Abs(c)) || d2 < 0.75 * d1) return (Verhalten.Endlich, c + (c - b) / 9);
        return (Verhalten.Unbeschraenkt, 0); // ein Pol wächst, der Logarithmus wächst gleichmäßig – Konvergentes wird immer ruhiger
    }

    /// <summary>Gitter mit leicht unregelmäßiger Schrittweite, dazu Punkte dicht links und rechts jeder kritischen Stelle.</summary>
    static double[] Gitter(double von, double bis, List<double> krit)
    {
        var l = new List<double>(Proben + 2 * krit.Count + 1); var w = bis - von;
        for (var i = 0; i <= Proben; i++) l.Add(i == 0 ? von : i == Proben ? bis : von + w * (i + 0.2137 * Math.Sin(i * 1.7)) / Proben);
        foreach (var k in krit) { var e = w * 1e-7; if (k - e > von) l.Add(k - e); if (k + e < bis) l.Add(k + e); }
        l.Sort(); return [.. l];
    }

    static bool Dazwischen(List<double> krit, double a, double b) { foreach (var k in krit) if (k >= a && k <= b) return true; return false; }

    static void Nullstellen(Func<double, double> f, Term t, double[] xs, double[] ys, List<double> krit, Action<double> dazu)
    {
        var gefunden = new List<double>(); var w = xs[^1] - xs[0];
        void Add(double x)
        {
            x = Glattziehen(f, x);
            if (gefunden.Count >= 400 || gefunden.Any(g => Math.Abs(g - x) < 1e-7 * w) || krit.Any(k => Math.Abs(k - x) < 1e-9 * Math.Max(1, Math.Abs(x)))) return;
            gefunden.Add(x); dazu(x);
        }
        if (ys.Where(double.IsFinite).Select(Math.Abs).DefaultIfEmpty(0).Max() <= 1e-13) return; // überall null
        var ableitung = new Lazy<Func<double, double>?>(() => Ableitung(t));
        for (var i = 0; i < xs.Length; i++)
        {
            if (!double.IsFinite(ys[i])) continue;
            if (ys[i] == 0) { if (!(i > 0 && ys[i - 1] == 0) && !(i + 1 < ys.Length && ys[i + 1] == 0)) Add(xs[i]); continue; }
            if (i == 0 || !double.IsFinite(ys[i - 1]) || ys[i - 1] == 0) continue;
            if (Math.Sign(ys[i]) != Math.Sign(ys[i - 1]))
            {
                if (Dazwischen(krit, xs[i - 1], xs[i])) continue;
                double a = xs[i - 1], b = xs[i]; var sa = Math.Sign(ys[i - 1]); var ok = true;
                for (var k = 0; k < 100; k++)
                {
                    var m = (a + b) / 2; if (m <= a || m >= b) break;
                    var fm = f(m); if (!double.IsFinite(fm)) { ok = false; break; }
                    if (fm == 0) { a = b = m; break; }
                    if (Math.Sign(fm) == sa) a = m; else b = m;
                }
                double ra = Math.Abs(f(a)), rb = Math.Abs(f(b));
                if (ok && Math.Max(ra, rb) <= 1e-5 * Math.Max(Math.Abs(ys[i - 1]), Math.Abs(ys[i]))) Add(ra <= rb ? a : b); // ein Sprung behält bis zuletzt einen großen Rest
            }
            // Berührstelle: der Betrag hat ein Minimum nahe null, ohne dass sich das Vorzeichen ändert
            else if (i + 1 < xs.Length && double.IsFinite(ys[i + 1]) && Math.Sign(ys[i + 1]) == Math.Sign(ys[i])
                && Math.Abs(ys[i]) <= Math.Abs(ys[i - 1]) && Math.Abs(ys[i]) <= Math.Abs(ys[i + 1]) && !Dazwischen(krit, xs[i - 1], xs[i + 1]))
            {
                var s = Math.Sign(ys[i]); var x = Tiefste(v => s * f(v), ableitung.Value is { } d ? v => s * d(v) : null, xs[i - 1], xs[i + 1]);
                var y = f(x); if (double.IsFinite(y) && Math.Abs(y) <= 1e-9 * Math.Max(Math.Abs(ys[i - 1]), Math.Abs(ys[i + 1]))) Add(x);
            }
            // Randstelle: √x ist links von 0 nicht definiert und genau dort null
        }
        for (var i = 1; i < xs.Length; i++)
        {
            if (double.IsFinite(ys[i - 1]) == double.IsFinite(ys[i]) || Dazwischen(krit, xs[i - 1], xs[i])) continue;
            var x = Rand(f, xs[i - 1], xs[i]); var innen = Math.Abs(double.IsFinite(ys[i]) ? ys[i] : ys[i - 1]);
            if (Math.Abs(f(x)) <= 1e-6 * innen) Add(x);
        }
    }

    /// <summary>Letzte definierte Stelle zwischen a und b (genau eine der beiden ist definiert).</summary>
    static double Rand(Func<double, double> f, double a, double b)
    {
        var links = double.IsFinite(f(a));
        for (var k = 0; k < 1100; k++) { var m = a + (b - a) / 2; if (m <= a || m >= b) break; if (double.IsFinite(f(m)) == links) a = m; else b = m; }
        var x = links ? a : b; var g = Glattrund(x); return double.IsFinite(f(g)) ? g : x;
    }

    /// <summary>Liegt die Stelle fast auf einer Zahl mit wenigen Nachkommastellen und ist der Rest dort nicht größer, diese Zahl nehmen (2 statt 1,9999999999).</summary>
    static double Glattziehen(Func<double, double> f, double x)
    {
        for (var n = 0; n <= 6; n++)
        {
            var r = Math.Round(x, n); if (Math.Abs(r - x) > 1e-7 * Math.Max(1, Math.Abs(x))) continue;
            var fr = f(r); if (double.IsFinite(fr) && Math.Abs(fr) <= Math.Abs(f(x)) + 1e-15) return r == 0 ? 0 : r;
        }
        return Glatt(x);
    }

    static Func<double, double>? Ableitung(Term t)
    {
        try { return GraphWelt.Uebersetze(MatheKern.Ableitung(t, "x")); }
        catch (Exception e) when (e is ArgumentException or FormatException or OperationCanceledException or DivideByZeroException or OverflowException or NotSupportedException or InvalidOperationException) { return null; }
    }

    /// <summary>Tiefste Stelle in [a; b]: mit der Ableitung (Halbieren), sonst mit dem Goldenen Schnitt.</summary>
    static double Tiefste(Func<double, double> f, Func<double, double>? d, double a, double b)
    {
        if (d is not null && d(a) < 0 && d(b) > 0)
        {
            double u = a, o = b;
            for (var k = 0; k < 80; k++) { var m = (u + o) / 2; if (m <= u || m >= o) break; var dm = d(m); if (!double.IsFinite(dm)) break; if (dm < 0) u = m; else if (dm > 0) o = m; else return m; }
            return (u + o) / 2;
        }
        const double g = 0.6180339887498949; double x1 = b - g * (b - a), x2 = a + g * (b - a), f1 = f(x1), f2 = f(x2);
        for (var k = 0; k < 70; k++) { if (f1 < f2) { b = x2; x2 = x1; f2 = f1; x1 = b - g * (b - a); f1 = f(x1); } else { a = x1; x1 = x2; f1 = f2; x2 = a + g * (b - a); f2 = f(x2); } }
        return (a + b) / 2;
    }

    static void Extrema(Func<double, double> f, Term t, double[] xs, double[] ys, List<double> krit, List<Stelle> r)
    {
        var d = new Lazy<Func<double, double>?>(() => Ableitung(t)); var n = 0;
        for (var i = 1; i + 1 < xs.Length && n < 400; i++)
        {
            double l = ys[i - 1], m = ys[i], o = ys[i + 1]; if (!double.IsFinite(l) || !double.IsFinite(m) || !double.IsFinite(o)) continue;
            var s = l > m && m <= o ? 1 : l < m && m >= o ? -1 : 0; if (s == 0 || Dazwischen(krit, xs[i - 1], xs[i + 1])) continue;
            var x = Tiefste(v => s * f(v), d.Value is { } dd ? v => s * dd(v) : null, xs[i - 1], xs[i + 1]); var y = f(x);
            var g = Glattrund(x); if (f(g) is var yg && double.IsFinite(yg) && Math.Abs(yg - y) <= 1e-12 * Math.Max(1, Math.Abs(y))) { x = g; y = yg; }
            var hub = Math.Min(s * (l - y), s * (o - y)); // muss auf beiden Seiten wirklich ansteigen: Rundungsrauschen und Plateaus sind keine Extrema
            if (!double.IsFinite(y) || hub <= 1e-12 * Math.Max(1, Math.Abs(y))) continue;
            if (Math.Abs(f(x + (xs[i + 1] - xs[i]) * 1e-6) - y) > 0.05 * Math.Max(Math.Abs(l - y), Math.Abs(o - y))) continue; // Sprung
            r.Add(new(s > 0 ? "tiefpunkt" : "hochpunkt", x, Glatt(y))); n++;
        }
    }

    static double Glattrund(double x) { for (var n = 0; n <= 4; n++) { var r = Math.Round(x, n); if (Math.Abs(r - x) <= 2e-7 * Math.Max(1, Math.Abs(x))) return r == 0 ? 0 : r; } return x; }

    /// <summary>Übergang zwischen „definiert“ und „nicht definiert“ (√x bei 0), sofern dort nicht schon eine Polstelle steht.</summary>
    static void Raender(Func<double, double> f, double[] xs, double[] ys, List<double> krit, List<Stelle> r)
    {
        for (var i = 1; i < xs.Length; i++)
        {
            if (double.IsFinite(ys[i - 1]) == double.IsFinite(ys[i]) || Dazwischen(krit, xs[i - 1], xs[i])) continue;
            var x = Rand(f, xs[i - 1], xs[i]); if (!r.Any(s => s.Art == "polstelle" && Math.Abs(s.X - x) < 1e-6)) r.Add(new("rand", x, f(x)));
        }
    }
}
