namespace Trendo.Core.Wissen;

/// <summary>Zustand eines gerechneten Werts. <c>Gross</c>: rechnerisch zu groß für eine Gleitkommazahl (nicht dasselbe wie „nicht definiert“);
/// <c>Unklar</c>: der Nenner liegt innerhalb der Rechengenauigkeit bei null.</summary>
public enum Wertart : byte { Definiert, Gross, Undefiniert, Unklar }

/// <summary>T-0829c2: Funktionswert mit Schranke für den Rundungsfehler und Steigung. Nur was größer als der eigene Fehler ist, hat ein sicheres Vorzeichen –
/// so entsteht aus Rundungsrauschen oder Überlauf nie eine Nullstelle, ein Extremum oder eine Definitionsgrenze.</summary>
public readonly record struct Messwert(double W, double E, double D, Wertart Art = Wertart.Definiert)
{
    public bool Definiert => Art == Wertart.Definiert;
    /// <summary>Sicheres Vorzeichen; 0, wenn der Wert im Rahmen des Rundungsfehlers null ist oder gar kein Vorzeichen hat.</summary>
    public int Zeichen => Art is Wertart.Definiert or Wertart.Gross && Math.Abs(W) > E ? Math.Sign(W) : 0;
}

/// <summary>Übersetzt einen Term in <see cref="Messwert"/>e (gleiche Rechenregeln wie <see cref="GraphWelt.Uebersetze"/>).</summary>
public static class Messung
{
    /// <summary>Kleinste positive Zahl: steht für „nicht null, aber zu klein“ (e^(−1000) ist keine Nullstelle).</summary>
    public const double Winzig = double.Epsilon;
    const double U = 1.2e-16;
    static readonly Messwert Undef = new(double.NaN, double.PositiveInfinity, double.NaN, Wertart.Undefiniert), Unklar = new(double.NaN, double.PositiveInfinity, double.NaN, Wertart.Unklar);
    static Messwert Gross(double w) => new(w, double.IsNaN(w) ? double.PositiveInfinity : 0, double.NaN, Wertart.Gross);

    static Messwert Fertig(double w, double e, double d) => double.IsFinite(w) ? new(w, e, d) : Gross(w);
    static Wertart Schlechter(in Messwert a, in Messwert b) => a.Art == Wertart.Undefiniert || b.Art == Wertart.Undefiniert ? Wertart.Undefiniert : a.Art == Wertart.Unklar || b.Art == Wertart.Unklar ? Wertart.Unklar : a.Art == Wertart.Gross || b.Art == Wertart.Gross ? Wertart.Gross : Wertart.Definiert;

    public static Func<double, Messwert> Uebersetze(Term t) => new Uebersetzer(false).Von(t);

    /// <summary>T-0829c4 (Sicherheit): Übersetzer für einen ganzen Term. Jeder Teilterm wird nur einmal übersetzt und je Stelle nur einmal ausgewertet – auch wenn mehrere Stufen mit getrennter
    /// Größenordnung nachrechnen. Vorher verdoppelte sich die Arbeit mit jeder Stufe von 10⁻²⁰⁰·sin(…), und die Zeitgrenze kam innerhalb einer Auswertung nie an die Reihe.</summary>
    /// <param name="merkt">false = gewöhnliche Auswertung ohne Merkzettel; erst wo Faktoren überlaufen oder verschwinden, übernimmt die zweite, merkende Fassung.</param>
    internal sealed class Uebersetzer(bool merkt)
    {
        readonly Dictionary<Term, Func<double, Messwert>> _m = new(ReferenceEqualityComparer.Instance); readonly Dictionary<Term, Func<double, Skala>> _s = new(ReferenceEqualityComparer.Instance); readonly Dictionary<Term, bool> _mitProdukt = new(ReferenceEqualityComparer.Instance);

        public Func<double, Messwert> Von(Term t) { lock (_m) return M(t); }

        Func<double, Messwert> M(Term t)
        {
            if (_m.TryGetValue(t, out var fertig)) return fertig;
            var f = Innen(t); if (t is not (Zahl or Konst or Var) && !t.Enthaelt("x")) { var fest = f(0); f = _ => fest; } // ohne x nur einmal rechnen
            else if (merkt && t is Produkt or Fkt && Verschachtelt(t)) f = Merke(f);
            return _m[t] = f;
        }

        /// <summary>Steckt im Inneren ein Produkt? Nur dann kann sich das Nachrechnen über die Stufen vervielfachen; „2x“ und „sin(x)“ bleiben ohne Merkzettel.</summary>
        bool Verschachtelt(Term t) => t switch { Summe s => s.Glieder.Any(MitProdukt), Produkt p => p.Faktoren.Any(MitProdukt), Potenz w => MitProdukt(w.Basis) || MitProdukt(w.Exponent), Fkt f => MitProdukt(f.Argument), _ => false };
        bool MitProdukt(Term t) => _mitProdukt.TryGetValue(t, out var b) ? b : _mitProdukt[t] = t is Produkt || Verschachtelt(t);

        Uebersetzer? _zweite;
        sealed record Zettel<T>(long X, T Wert);

        /// <summary>Merkt sich die letzte Stelle samt Ergebnis. Der Zettel wird als Ganzes ausgetauscht, darum darf aus mehreren Threads gleichzeitig gerechnet werden.</summary>
        static Func<double, T> Merke<T>(Func<double, T> f)
        {
            Zettel<T>? zettel = null;
            return x =>
            {
                if (Volatile.Read(ref zettel) is { } z && z.X == BitConverter.DoubleToInt64Bits(x)) return z.Wert;
                var w = f(x); Volatile.Write(ref zettel, new(BitConverter.DoubleToInt64Bits(x), w)); return w;
            };
        }

        Func<double, Messwert> Innen(Term t)
        {
            switch (t)
            {
                case Zahl z: { var v = z.Wert.AlsDouble(); var m = Fertig(v, z.Wert.IstGanz && Math.Abs(v) < 9e15 ? 0 : Math.Abs(v) * U, 0); return _ => m; }
                case Konst k: { var m = new Messwert(k.Wert, Math.Abs(k.Wert) * U, 0); return _ => m; }
                case Var v: return v.Name == "x" ? x => new(x, Math.Abs(x) * U, 1) : throw new ArgumentException($"Für „{v.Name}“ fehlt ein Wert.");
                case Summe s: { var g = s.Glieder.Select(M).ToArray(); return x => { var r = new Messwert(0, 0, 0); foreach (var h in g) { r = Plus(r, h(x)); if (r.Art >= Wertart.Undefiniert) return r; } return r; }; }
                case Produkt p:
                    {
                        // feste Faktoren am Anfang (2·x, −x) nur einmal rechnen
                        var fest = new Messwert(1, 0, 0); var festRand = false; var k = 0; for (; k < p.Faktoren.Count && !p.Faktoren[k].Enthaelt("x"); k++) { var m = M(p.Faktoren[k])(0); festRand |= AmRand(m); fest = Mal(fest, m); }
                        if (fest.Art == Wertart.Undefiniert) return _ => Undef;
                        var g = p.Faktoren.Skip(k).Select(M).ToArray(); Func<double, Skala>? genau = null; Func<double, Messwert>? zweite = null;
                        return x =>
                        {
                            var r = fest; var rand = festRand;
                            foreach (var h in g) { var m = h(x); rand |= AmRand(m); r = Mal(r, m); if (r.Art == Wertart.Undefiniert) return r; }
                            if (!rand) return r; if (!merkt) return (zweite ??= Zweite(p))(x);
                            Rechenzeit.Pruefe(); return Zurueck((genau ??= Skalen(p))(x)) ?? r;
                        };
                    }
                case Potenz w:
                    {
                        var b = M(w.Basis);
                        if (w.Exponent.Enthaelt("x")) { var e = M(w.Exponent); return x => HochVariabel(b(x), e(x)); }
                        var ev = Auswertung.Wert(w.Exponent); if (double.IsNaN(ev)) return _ => Undef;
                        var q = Auswertung.Exakt(w.Exponent); var ganz = q is { IstGanz: true }; var ungeradeWurzel = q is { IstGanz: false } r && r.N % 2 == 1; var gerade = q is { } z && z.Z % 2 == 0;
                        var genau = ev is 2 or -1 ? 3 * U : ganz && Math.Abs(ev) <= 8 ? 12 * U : 80 * U;
                        if (ev < 0 && !w.Basis.Enthaelt("x") && b(0).Definiert && Math.Abs(b(0).W) <= b(0).E && Auswertung.Exakt(w.Basis) is { IstNull: true }) return _ => Undef; // T-0829c6: genau 0, nicht nur „im Rahmen der Rundung“
                        return x => HochFest(b(x), ev, ganz, ungeradeWurzel, gerade, genau);
                    }
                case Fkt f:
                    {
                        var a = M(f.Argument); var n = f.Name;
                        if (n is "sin" or "cos" or "tan" && !f.Argument.Enthaelt("x") && PiVielfache.Winkel(n, f.Argument, a(0).W) is (true, var genau)) { var fest = genau is { } g ? new Messwert(g.AlsDouble(), 0, 0) : Undef; return _ => fest; } // T-0829c6
                        // T-0829c6: ln(e^1000) = 1000 – der Logarithmus braucht nur die Größenordnung
                        if (n is "ln" or "log" && !f.Argument.Enthaelt("x") && a(0) is { Art: Wertart.Gross, W: > 0 } && Skalen(f.Argument)(0) is { M: { Definiert: true, W: > 0 } k } s && double.IsFinite(s.S))
                        { var w = (s.S + Math.Log(k.W)) / (n == "ln" ? 1 : Math.Log(10)); return _ => new(w, k.E / k.W * 1.2 + 4 * U * Math.Abs(w), 0); }
                        return x => Funktion(n, a(x));
                    }
                default: return _ => Undef;
            }
        }

        /// <summary>So groß oder klein, dass das Produkt überlaufen oder verschwinden kann. Bei „zu groß“ ist der Wert ∞ oder NaN, beides fällt hier mit hinein.</summary>
        static bool AmRand(in Messwert m) { var a = Math.Abs(m.W); return !(a < 1e140) || a < 1e-140 && a > 0; }

        /// <summary>Übersetzt erst beim ersten Bedarf, also womöglich aus mehreren Threads zugleich.</summary>
        Func<double, Skala> Skalen(Term t) { lock (_m) return Sk(t); }
        Func<double, Messwert> Zweite(Term t) { lock (_m) return (_zweite ??= new(true)).Von(t); }

        Func<double, Skala> Sk(Term t)
        {
            if (_s.TryGetValue(t, out var fertig)) return fertig; var f = SkInnen(t); return _s[t] = t is Produkt && Verschachtelt(t) ? Merke(f) : f;
        }

        Func<double, Skala> SkInnen(Term t)
        {
            switch (t)
            {
                case Produkt p: { var g = p.Faktoren.Select(Sk).ToArray(); return x => { var r = new Skala(0, new(1, 0, 0)); foreach (var h in g) { var m = h(x); r = Norm(r.S + m.S, Mal(r.M, m.M)); if (!r.M.Definiert) return r; } return r; }; }
                case Summe s:
                    {
                        var g = s.Glieder.Select(Sk).ToArray();
                        return x =>
                        {
                            var m = new Skala[g.Length]; var hoch = double.NegativeInfinity; for (var i = 0; i < g.Length; i++) { m[i] = g[i](x); if (!m[i].M.Definiert) return m[i]; if (m[i].M.W != 0 || m[i].M.E != 0 || m[i].M.D != 0) hoch = Math.Max(hoch, m[i].S); }
                            var r = new Messwert(0, 0, 0); if (double.IsNegativeInfinity(hoch)) return new(0, r); foreach (var h in m) r = Plus(r, Mit(h.M, Math.Min(0, h.S - hoch))); return Norm(hoch, r);
                        };
                    }
                case Potenz { Exponent: var h } w when !h.Enthaelt("x") && Auswertung.Wert(h) is var ev && double.IsFinite(ev):
                    {
                        var b = Sk(w.Basis); var q = Auswertung.Exakt(h); var ganz = q is { IstGanz: true }; var ungerade = q is { IstGanz: false } r && r.N % 2 == 1; var gerade = q is { } z && z.Z % 2 == 0;
                        return x => { var m = b(x); return Norm(m.S * ev, HochFest(m.M, ev, ganz, ungerade, gerade, 80 * U)); };
                    }
                case Potenz w when !w.Basis.Enthaelt("x") && Auswertung.Wert(w.Basis) is > 0 and < double.PositiveInfinity and var basis:
                    {
                        var e = M(w.Exponent); var l = Math.Log(basis);
                        return x => { var m = e(x); if (!m.Definiert) return new(0, m); var el = Math.Abs(l) * m.E + U * (8 + 2 * Math.Abs(m.W * l)); return new(m.W * l, new(1, el < 0.5 ? el * 1.4 : Math.Exp(el), m.D * l)); };
                    }
                default: { var f = M(t); return x => Norm(0, f(x)); }
            }
        }
    }

    // ---------- Sehr große und sehr kleine Faktoren ----------
    /// <summary>T-0829c4: Wert M·e^S. Mit abgetrennter Größenordnung lässt sich e^(2u)/(e^(2u) + 1)² auch dort rechnen, wo Zähler und Nenner einzeln keine Gleitkommazahl mehr sind.</summary>
    readonly record struct Skala(double S, Messwert M);

    static Skala Norm(double s, in Messwert m)
    {
        if (!m.Definiert || m.W == 0) return new(s, m); var k = Math.Log(Math.Abs(m.W)); return new(s + k, Mit(m, -k));
    }

    /// <summary>m·e^k, in zwei Schritten, damit e^k selbst nicht überläuft.</summary>
    static Messwert Mit(in Messwert m, double k) { var f = Math.Exp(k / 2); return new(m.W * f * f, m.E * f * f + Math.Abs(m.W * f * f) * U * (2 + Math.Abs(k)), m.D * f * f); }

    /// <summary>Zurück zum gewöhnlichen Wert; null, wenn auch so nichts Sicheres herauskommt.</summary>
    static Messwert? Zurueck(in Skala s)
    {
        if (!s.M.Definiert || double.IsNaN(s.S)) return null; if (s.M.W == 0) return Mit(s.M, s.S) is var n && double.IsFinite(n.E) ? n : null;
        var k = s.S + Math.Log(Math.Abs(s.M.W)); if (k > 709.7) return Gross(Math.Sign(s.M.W) * double.PositiveInfinity);
        var m = Mit(s.M, s.S); return k < -744 || m.W == 0 ? new(Math.Sign(s.M.W) * Winzig, s.M.Zeichen != 0 ? 0 : Winzig, 0) : m;
    }

    internal static Messwert Plus(in Messwert a, in Messwert b)
    {
        switch (Schlechter(a, b)) { case Wertart.Undefiniert: return Undef; case Wertart.Unklar: return Unklar; case Wertart.Gross: return Gross(a.W + b.W); } // ∞ − ∞ ergibt NaN: zu groß, Vorzeichen offen
        var w = a.W + b.W; return Fertig(w, a.E + b.E + Math.Abs(w) * U, a.D + b.D);
    }
    internal static Messwert Minus(in Messwert a, in Messwert b) => Plus(a, new(-b.W, b.E, -b.D, b.Art));

    static Messwert Mal(in Messwert a, in Messwert b)
    {
        switch (Schlechter(a, b))
        {
            case Wertart.Undefiniert: return Undef;
            case Wertart.Unklar: return Unklar;
            case Wertart.Gross:
                if (a.W == 0 && a.E == 0 || b.W == 0 && b.E == 0) return new(0, 0, double.NaN);
                return Math.Abs(a.W) is var p && Math.Abs(b.W) is var q && p > a.E && q > b.E && Math.Min(p, q) > 1e-200 ? Gross(a.W * b.W) : Gross(double.NaN); // 0,000…1 · ∞ bleibt offen
        }
        var w = a.W * b.W; if (w == 0 && a.W != 0 && b.W != 0) return new(Math.Sign(a.W) * Math.Sign(b.W) * Winzig, a.Zeichen != 0 && b.Zeichen != 0 ? 0 : Winzig, 0);
        return Fertig(w, Math.Abs(a.W) * b.E + Math.Abs(b.W) * a.E + a.E * b.E + Math.Abs(w) * U, a.D * b.W + a.W * b.D);
    }

    static Messwert HochFest(in Messwert b, double ev, bool ganz, bool ungeradeWurzel, bool gerade, double genau)
    {
        if (b.Art >= Wertart.Undefiniert) return b; if (ev == 0) return new(1, 0, 0);
        double Zeichen(double v) => v < 0 && (ganz || ungeradeWurzel) && !gerade ? -1 : 1;
        if (b.Art == Wertart.Gross)
        {
            if (double.IsNaN(b.W)) return Gross(double.NaN); if (b.W < 0 && !ganz && !ungeradeWurzel) return Undef;
            return ev > 0 ? Gross(Zeichen(b.W) * double.PositiveInfinity) : new(Zeichen(b.W) * Winzig, 0, 0);
        }
        var a = Math.Abs(b.W);
        if (ev < 0 && a <= b.E) return a == 0 && b.E == 0 ? Undef : Unklar;
        if (b.W < 0 && !ganz && !ungeradeWurzel) return Undef;
        var w = ev == 2 ? a * a : ev == -1 ? 1 / a : Math.Pow(a, ev); if (a == 0) return new(0, b.E == 0 ? 0 : Math.Pow(b.E, ev), ev == 1 ? b.D : ev > 1 ? 0 : double.NaN);
        if (double.IsInfinity(w)) return Gross(Zeichen(b.W) * w); if (w == 0) return new(Zeichen(b.W) * Winzig, b.Zeichen != 0 ? 0 : Winzig, 0);
        var e = b.E < 0.01 * a ? Math.Abs(ev) * w * (b.E / a) * 1.2 : ev > 0 ? Math.Max(Math.Pow(a + b.E, ev) - w, w) : a > b.E ? Math.Pow(a - b.E, ev) - w : double.PositiveInfinity;
        var z = Zeichen(b.W); return new(z * w, e + w * genau, z * ev * w * (b.D / b.W)); // erst b.D/b.W: w/b.W wäre bei sehr großem b schon 0
    }

    static Messwert HochVariabel(in Messwert b, in Messwert e)
    {
        if (b.Art == Wertart.Undefiniert || e.Art == Wertart.Undefiniert) return Undef; if (b.Art == Wertart.Unklar || e.Art == Wertart.Unklar) return Unklar;
        if (b.W < 0) return Undef; // negative Basis mit veränderlicher Hochzahl: höchstens an einzelnen Stellen definiert, nie ein Kurvenstück
        if (double.IsNaN(b.W) || double.IsNaN(e.W)) return Gross(double.NaN);
        if (b.W == 0) return e.Zeichen > 0 ? new(0, 0, double.NaN) : Undef;
        if (e.Art == Wertart.Gross || b.Art == Wertart.Gross)
        {
            if (b.Art == Wertart.Definiert && Math.Abs(b.W - 1) <= Math.Max(b.E, 1e-12)) return b.E == 0 && b.W == 1 ? new(1, 0, 0) : Gross(double.NaN);
            var hoch = b.W > 1 == e.W > 0; return e.Zeichen == 0 ? Gross(double.NaN) : hoch ? Gross(double.PositiveInfinity) : new(Winzig, 0, 0);
        }
        double w = Math.Pow(b.W, e.W), l = Math.Log(b.W); if (double.IsInfinity(w)) return Gross(w); if (w == 0) return new(Winzig, 0, 0);
        var el = Math.Abs(l) * e.E + Math.Abs(e.W) * b.E / b.W;
        return new(w, w * ((el < 0.5 ? el * 1.4 : Math.Exp(el)) + U * (8 + Math.Abs(e.W * l))), w * (e.D * l + (b.D == 0 ? 0 : e.W * b.D / b.W)));
    }

    static Messwert Funktion(string n, in Messwert a)
    {
        if (a.Art >= Wertart.Undefiniert) return a;
        if (a.Art == Wertart.Gross) return n switch { "atan" when !double.IsNaN(a.W) => new(Math.Atan(a.W), 2 * U, 0), "abs" => Gross(Math.Abs(a.W)), "asin" or "acos" => Undef, "ln" or "log" when a.W < 0 => Undef, _ => Gross(double.NaN) };
        switch (n)
        {
            case "sin": return new(Math.Sin(a.W), Math.Min(a.E, 2) + U, Math.Cos(a.W) * a.D);
            case "cos": return new(Math.Cos(a.W), Math.Min(a.E, 2) + U, -Math.Sin(a.W) * a.D);
            case "tan": { var t = Math.Tan(a.W); var s = 1 + t * t; return Math.Abs(Math.Cos(a.W)) <= a.E ? Unklar : new(t, a.E * s * 1.2 + 4 * U * Math.Abs(t), s * a.D); }
            case "asin" or "acos":
                {
                    if (Math.Abs(a.W) > 1) return Undef; var r = 1 - a.W * a.W; var w = n == "asin" ? Math.Asin(a.W) : Math.Acos(a.W);
                    return new(w, (1 - Math.Abs(a.W) > 4 * a.E ? 1.3 * a.E / Math.Sqrt(r) : 3 * Math.Sqrt(a.E)) + 2 * U, (n == "asin" ? 1 : -1) * a.D / Math.Sqrt(r));
                }
            case "atan": { var q = Math.Max(0, Math.Abs(a.W) - a.E); var w = Math.Atan(a.W); return new(w, a.E / (1 + q * q) + 2 * U * Math.Abs(w), a.D / (1 + a.W * a.W)); }
            case "ln" or "log":
                {
                    if (a.W <= 0) return a.W == 0 && a.E > 0 ? Unklar : Undef; if (a.W <= a.E) return Unklar; var m = n == "ln" ? 1 : 1 / Math.Log(10); var w = n == "ln" ? Math.Log(a.W) : Math.Log10(a.W);
                    return new(w, (a.E < 0.1 * a.W ? a.E / a.W * 1.2 : -Math.Log(1 - a.E / a.W)) * m + 2 * U * Math.Abs(w), a.D / a.W * m);
                }
            case "abs": return new(Math.Abs(a.W), a.E, Math.Sign(a.W) * a.D);
            default: return Undef;
        }
    }
}
