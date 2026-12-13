using System.Numerics;

namespace Trendo.Core.Wissen;

/// <summary>T-0781: Auswerten (Gleitkomma und exakt), Vereinfachen und Polynome mit Bruch-Koeffizienten.</summary>
public static class Auswertung
{
    /// <summary>Wert mit Gleitkomma (Bogenmaß). Fehlende Variablen werfen eine verständliche Meldung. T-0829c2: Teilen durch 0 und ln(0) sind „nicht definiert“ (NaN), auch mitten im Term –
    /// vorher wurde mit ∞ weitergerechnet und atan(1/0) ergab π/2. ∞ heißt jetzt nur noch „zu groß“.</summary>
    public static double Wert(Term t, IReadOnlyDictionary<string, double>? werte = null) => t switch
    {
        Zahl z => z.Wert.AlsDouble(),
        Konst k => k.Wert,
        Var v => werte is not null && werte.TryGetValue(v.Name, out var d) ? d : throw new ArgumentException($"Für „{v.Name}“ fehlt ein Wert."),
        Summe s => s.Glieder.Sum(g => Wert(g, werte)),
        Produkt p => p.Faktoren.Aggregate(1.0, (a, f) => a * Wert(f, werte)),
        Potenz w => Pow(Wert(w.Basis, werte), w, werte),
        Fkt f => f.Name switch
        {
            "sin" or "cos" or "tan" => Winkel(f.Name, f.Argument, Wert(f.Argument, werte)),
            "asin" => Math.Asin(Wert(f.Argument, werte)), "acos" => Math.Acos(Wert(f.Argument, werte)), "atan" => Math.Atan(Wert(f.Argument, werte)),
            "ln" => Ln(Wert(f.Argument, werte)), "log" => Log10(Wert(f.Argument, werte)), "abs" => Math.Abs(Wert(f.Argument, werte)),
            _ => double.NaN,
        },
        _ => double.NaN,
    };

    /// <summary>T-0829c6: an Vielfachen von π exakt (tan(π/2) ist nicht definiert, cos(π/2) genau 0), sonst mit Gleitkomma.</summary>
    static double Winkel(string name, Term argument, double v) => PiVielfache.Winkel(name, argument, v) is (true, var w) ? w?.AlsDouble() ?? double.NaN : name switch { "sin" => Math.Sin(v), "cos" => Math.Cos(v), _ => Math.Tan(v) };

    internal static double Ln(double v) => v > 0 ? Math.Log(v) : double.NaN;
    internal static double Log10(double v) => v > 0 ? Math.Log10(v) : double.NaN;
    /// <summary>b^e ohne versteckte Unendlichkeit: 0 hoch negativ ist nicht definiert; was nur zu klein für eine Gleitkommazahl ist, bleibt größer als 0.</summary>
    internal static double Hoch(double b, double e) => double.IsNaN(b) || double.IsNaN(e) || b == 0 && e < 0 ? double.NaN : Math.Pow(b, e) is var r && r == 0 && b != 0 ? Math.CopySign(Messung.Winzig, r) : r;

    static double Pow(double b, Potenz w, IReadOnlyDictionary<string, double>? werte)
    {
        var e = w.Exponent;
        // ungerade Wurzeln aus negativen Zahlen (∛(−8) = −2) wie in der Schule
        // T-0781: auch „1/3“ aus der Eingabe (Bruch-Gruppe, noch kein einzelner Zahl-Knoten)
        Bruch? ez = e is Zahl z0 ? z0.Wert : b < 0 && !e.Variablen().Any() ? Exakt(e) : null;
        if (b < 0 && ez is { } zw && !zw.IstGanz && zw.N % 2 == 1)
        {
            var r = Hoch(-b, zw.AlsDouble());
            return zw.Z % 2 == 0 ? r : -r;
        }
        var ew = Wert(e, werte); if (ew < 0 && b != 0 && Math.Abs(b) < 1e-9 && Exakt(w.Basis) is { IstNull: true }) return double.NaN; // T-0829c6: 0,1 + 0,2 − 0,3 ist genau 0
        return b == 0 && ew == 0 && e.Variablen().Any() ? double.NaN : Hoch(b, ew); // x^x bei 0: nicht festgelegt
    }

    /// <summary>Exakter Wert als Bruch, wenn das ohne Näherung geht (sonst null) – z. B. für die Probe durch Einsetzen.</summary>
    public static Bruch? Exakt(Term t, IReadOnlyDictionary<string, Bruch>? werte = null)
    {
        try { return E(t, werte); }
        catch (Exception e) when (e is DivideByZeroException or OverflowException) { return null; }
    }

    static Bruch? E(Term t, IReadOnlyDictionary<string, Bruch>? werte)
    {
        switch (t)
        {
            case Zahl z: return z.Wert;
            case Var v: return werte is not null && werte.TryGetValue(v.Name, out var b) ? b : null;
            case Summe s:
                {
                    var r = Bruch.Null;
                    foreach (var g in s.Glieder) { if (E(g, werte) is not { } x) return null; r = Begrenzt(r + x); }
                    return r;
                }
            case Produkt p:
                {
                    var r = Bruch.Eins;
                    foreach (var g in p.Faktoren) { if (E(g, werte) is not { } x) return null; r = Begrenzt(r * x); }
                    return r;
                }
            case Potenz w:
                {
                    if (w.Basis is Konst) return E(w.Exponent, werte) is { IstNull: true } ? Bruch.Eins : null; // e⁰ = 1
                    if (E(w.Basis, werte) is not { } bb || E(w.Exponent, werte) is not { } ee) return null;
                    if (ee.IstGanz) return bb.Hoch((int)ee.Z);
                    if (ee.N > 12 || BigInteger.Abs(ee.Z) > 64) return null;
                    if (bb.Wurzel((int)ee.N) is not { } root) return null;
                    return root.Hoch((int)ee.Z);
                }
            case Fkt f when f.Name == "abs": return E(f.Argument, werte) is { } a ? a.Betrag : null;
            case Fkt f when f.Name is "sin" or "cos" or "tan": return PiVielfache.Winkel(f.Name, f.Argument, werte).Wert;
            case Fkt f when f.Name is "asin" or "atan": return E(f.Argument, werte) is { IstNull: true } ? Bruch.Null : null;
            case Fkt f when f.Name is "ln" or "log": return E(f.Argument, werte) is not { } arg ? null : arg == Bruch.Eins ? Bruch.Null : f.Name == "log" && Zehnerpotenz(arg) is { } n ? new Bruch(n) : null;
            default: return null;
        }
    }

    /// <summary>T-0829c: lange Ketten großer Zahlen nicht ausufern lassen (<see cref="Exakt"/> liefert dann null).</summary>
    internal static Bruch Begrenzt(Bruch b) { Rechenzeit.Pruefe(); return b.Bits <= Bruch.MaxBits ? b : throw new OverflowException("Die Zahl wird zu groß."); }

    static int? Zehnerpotenz(Bruch a)
    {
        if (a.Vorzeichen <= 0) return null;
        for (var n = -30; n <= 30; n++) if (new Bruch(10).Hoch(n) == a) return n;
        return null;
    }
}

/// <summary>Vereinfachen: Zahlen zusammenrechnen, gleiche Glieder und gleiche Basen zusammenfassen, Hoch 0/1 und Mal 0/1 entfernen.
/// Klammern werden hier NICHT ausmultipliziert (dafür <see cref="Polynom"/>).</summary>
public static class Vereinfacher
{
    public static Term Vereinfache(Term t)
    {
        for (var k = 0; k < 6; k++)
        {
            var n = Term.Begrenzt(Einmal(Term.Begrenzt(t, Term.MaxArbeit)), Term.MaxArbeit);
            if (n.Schluessel == t.Schluessel) return n;
            t = n;
        }
        return t;
    }

    static Term Einmal(Term t)
    {
        Rechenzeit.Pruefe();
        return EinmalOhne(t);
    }

    static Term EinmalOhne(Term t) => t switch
    {
        Summe s => Sum(s.Glieder.Select(Einmal)),
        Produkt p => Prod(p.Faktoren.Select(Einmal)),
        Potenz w => Pot(Einmal(w.Basis), Einmal(w.Exponent)),
        Fkt f => Fn(f.Name, Einmal(f.Argument)),
        _ => t,
    };

    static Term Fn(string name, Term a)
    {
        if (a is Zahl z)
        {
            if (z.Wert.IstNull && name is "sin" or "tan" or "asin" or "atan") return Term.Null;
            if (z.Wert.IstNull && name == "cos") return Term.Eins;
            if (z.Wert == Bruch.Eins && name is "ln" or "log") return Term.Null;
            if (name == "abs") return new Zahl(z.Wert.Betrag);
            // T-0781: Hauptwerte der Umkehrfunktionen an den bekannten Stellen exakt (für allgemeine Lösungen wie π/6 + 2kπ)
            if (HauptwertPi(name, z.Wert) is { } p) return p.IstNull ? Term.Null : p == Bruch.Eins ? Konst.Pi : new Produkt([new Zahl(p), Konst.Pi]);
        }
        if (name is "sin" or "cos" && PiVielfaches(a) is { } k && (k * 2).IstGanz)
        {
            // sin(kπ), cos(kπ) für halbe Vielfache exakt: Viertel der Umdrehung zählen
            var viertel = (int)(((k * 2).Z % 4 + 4) % 4);
            return new Zahl(name == "sin" ? viertel switch { 1 => 1, 3 => -1, _ => 0 } : viertel switch { 0 => 1, 2 => -1, _ => 0 });
        }
        if (name == "tan" && PiVielfaches(a) is { IstGanz: true }) return Term.Null; // T-0829c6
        if (name is "sin" or "cos" or "tan" && PiVielfaches(a) is { } q && q * 12 is { IstGanz: true } zw && Bekannt(name, (int)((zw.Z % 24 + 24) % 24)) is { } wert) return wert;
        if (name == "ln" && a is Konst { Name: "e" }) return Term.Eins;
        if (name == "ln" && a is Potenz w && w.Basis is Konst { Name: "e" }) return w.Exponent;
        if (name == "abs" && a is Fkt { Name: "abs" }) return a;
        return new Fkt(name, a);
    }

    /// <summary>T-0829c6: die Schulwerte bei 30°, 45°, 60° … genau: sin(30°) = 1/2, cos(45°) = √2/2, tan(60°) = √3. <paramref name="z"/>: Zwölftel von π, 0 bis 23.</summary>
    static Term? Bekannt(string name, int z)
    {
        static Term? Wurzel(Bruch k, int r) => new Produkt([new Zahl(k), new Potenz(new Zahl(r), new Zahl(new Bruch(1, 2)))]);
        if (name == "tan") return (z % 12) switch { 2 => Wurzel(new Bruch(1, 3), 3), 3 => Term.Eins, 4 => new Potenz(new Zahl(3), new Zahl(new Bruch(1, 2))), 8 => Wurzel(Bruch.MinusEins, 3), 9 => Term.MinusEins, 10 => Wurzel(new Bruch(-1, 3), 3), _ => null };
        if (name == "cos") z = (z + 6) % 24; var h = new Bruch(z < 12 ? 1 : -1, 2); z %= 12;
        return z switch { 2 or 10 => new Zahl(h), 3 or 9 => Wurzel(h, 2), 4 or 8 => Wurzel(h, 3), _ => null };
    }

    /// <summary>Hauptwert von asin, acos und atan als Vielfaches von π, wo er eines ist.</summary>
    internal static Bruch? HauptwertPi(string name, Bruch w) => name switch
    {
        "asin" => w.IstNull ? Bruch.Null : w == Bruch.Eins ? new Bruch(1, 2) : w == Bruch.MinusEins ? new Bruch(-1, 2) : w == new Bruch(1, 2) ? new Bruch(1, 6) : w == new Bruch(-1, 2) ? new Bruch(-1, 6) : null,
        "acos" => w == Bruch.Eins ? Bruch.Null : w == Bruch.MinusEins ? Bruch.Eins : w.IstNull ? new Bruch(1, 2) : w == new Bruch(1, 2) ? new Bruch(1, 3) : w == new Bruch(-1, 2) ? new Bruch(2, 3) : null,
        "atan" => w.IstNull ? Bruch.Null : w == Bruch.Eins ? new Bruch(1, 4) : w == Bruch.MinusEins ? new Bruch(-1, 4) : null,
        _ => null,
    };

    /// <summary>a = k·π? Dann k.</summary>
    static Bruch? PiVielfaches(Term a) => a switch
    {
        Konst { Name: "pi" } => Bruch.Eins,
        Zahl { Wert.IstNull: true } => Bruch.Null,
        Produkt { Faktoren: [Zahl z, Konst { Name: "pi" }] } => z.Wert,
        _ => null,
    };

    static Term Pot(Term b, Term e)
    {
        if (e is Zahl ez)
        {
            if (ez.Wert.IstNull) return Term.Eins;
            if (ez.Wert == Bruch.Eins) return b;
            if (b is Zahl bz)
            {
                if (ez.Wert.IstGanz)
                {
                    // Gegenprüfung T-0781: große Potenzen nicht still stehen lassen (Probe rot) und nicht endlos rechnen – ausrechnen oder klar ablehnen
                    if (bz.Wert.IstNull && ez.Wert.Vorzeichen < 0) throw new DivideByZeroException("Teilen durch 0 geht nicht.");
                    if (bz.Wert.IstNull || bz.Wert == Bruch.Eins) return new Zahl(bz.Wert);
                    if (bz.Wert == Bruch.MinusEins) return new Zahl(ez.Wert.Z.IsEven ? Bruch.Eins : Bruch.MinusEins);
                    if (BigInteger.Abs(ez.Wert.Z) > 100_000) throw new OverflowException("Die Zahl wird zu groß – das rechnet der Mathe-Helfer nicht aus.");
                    return new Zahl(bz.Wert.Hoch((int)ez.Wert.Z));
                }
                if (ez.Wert.N <= 12 && bz.Wert.Wurzel((int)ez.Wert.N) is { } r && BigInteger.Abs(ez.Wert.Z) <= 512) return new Zahl(r.Hoch((int)ez.Wert.Z));
            }
            if (b is Potenz bw && ez.Wert.IstGanz) return Pot(bw.Basis, Prod([bw.Exponent, e]));
            if (b is Potenz bw2 && bw2.Exponent is Zahl ie && ie.Wert.IstGanz && ie.Wert.Z % 2 != 0) return Pot(bw2.Basis, new Zahl(ie.Wert * ez.Wert)); // (x³)^(1/3) = x
            if (b is Produkt bp && ez.Wert.IstGanz) return Prod(bp.Faktoren.Select(f => Pot(f, e)));
        }
        if (b is Zahl one && one.Wert == Bruch.Eins) return Term.Eins;
        if (b is Zahl zero && zero.Wert.IstNull && e is Zahl pos && pos.Wert.Vorzeichen > 0) return Term.Null;
        if (b is Konst { Name: "e" } && e is Fkt { Name: "ln" } lf) return lf.Argument;
        return new Potenz(b, e);
    }

    /// <summary>Glied = Zahl · Rest (Rest ohne Zahlfaktor).</summary>
    public static (Bruch Koeff, Term? Teil) Zerlege(Term t)
    {
        if (t is Zahl z) return (z.Wert, null);
        if (t is Produkt p && p.Faktoren.Count > 0 && p.Faktoren[0] is Zahl c)
            return (c.Wert, p.Faktoren.Count == 2 ? p.Faktoren[1] : new Produkt([.. p.Faktoren.Skip(1)]));
        return (Bruch.Eins, t);
    }

    static Term Sum(IEnumerable<Term> glieder)
    {
        var flat = new List<Term>();
        foreach (var g in glieder) if (g is Summe s) flat.AddRange(s.Glieder); else flat.Add(g);
        var konst = Bruch.Null;
        var gruppen = new List<(string Key, Term Teil, Bruch Koeff)>();
        foreach (var g in flat)
        {
            var (c, rest) = Zerlege(g);
            if (rest is null) { konst += c; continue; }
            var i = gruppen.FindIndex(x => x.Key == rest.Schluessel);
            if (i < 0) gruppen.Add((rest.Schluessel, rest, c)); else gruppen[i] = (gruppen[i].Key, gruppen[i].Teil, gruppen[i].Koeff + c);
        }
        var res = gruppen.Where(x => !x.Koeff.IstNull).OrderByDescending(x => Grad(x.Teil)).ThenBy(x => Ordnung(x.Teil), StringComparer.Ordinal)
            .Select(x => x.Koeff == Bruch.Eins ? x.Teil : Prod([new Zahl(x.Koeff), x.Teil])).ToList();
        if (!konst.IstNull) res.Add(new Zahl(konst));
        return res.Count switch { 0 => Term.Null, 1 => res[0], _ => new Summe(res) };
    }

    static Term Prod(IEnumerable<Term> faktoren)
    {
        var flat = new List<Term>();
        foreach (var f in faktoren) if (f is Produkt p) flat.AddRange(p.Faktoren); else flat.Add(f);
        var koeff = Bruch.Eins;
        var basen = new List<(string Key, Term Basis, List<Term> Exp)>();
        foreach (var f in flat)
        {
            if (f is Zahl z) { koeff *= z.Wert; continue; }
            Term b = f, e = Term.Eins;
            if (f is Potenz w) { b = w.Basis; e = w.Exponent; }
            // Zahlenbasen mit Bruch-Exponent (√2, 2^(1/3)) bleiben eigene Faktoren; Zahl^(−1) ist ein Kehrwert
            if (b is Zahl bz && e is Zahl ez && ez.Wert.IstGanz) { koeff *= bz.Wert.Hoch((int)ez.Wert.Z); continue; }
            var i = basen.FindIndex(x => x.Key == b.Schluessel);
            if (i < 0) basen.Add((b.Schluessel, b, [e])); else basen[i].Exp.Add(e);
        }
        if (koeff.IstNull) return Term.Null;
        var rest = new List<Term>();
        foreach (var (_, b, ex) in basen)
        {
            var e = ex.Count == 1 ? ex[0] : Sum(ex);
            var p = Pot(b, e);
            if (p is Zahl pz) koeff *= pz.Wert;
            else if (p is Produkt pp) foreach (var x in pp.Faktoren) { if (x is Zahl xz) koeff *= xz.Wert; else rest.Add(x); }
            else rest.Add(p);
        }
        rest = [.. rest.OrderBy(Ordnung, StringComparer.Ordinal)];
        if (koeff.IstNull) return Term.Null;
        if (rest.Count == 0) return new Zahl(koeff);
        if (koeff == Bruch.Eins) return rest.Count == 1 ? rest[0] : new Produkt(rest);
        return new Produkt([new Zahl(koeff), .. rest]);
    }

    /// <summary>Sortierung: Variablen vor Funktionen, Nenner zuletzt.</summary>
    static string Ordnung(Term t) => t switch
    {
        Var v => "1" + v.Name,
        Potenz w when w.Exponent is Zahl e && e.Wert.Vorzeichen < 0 => "9" + w.Basis.Schluessel,
        Potenz w => (w.Basis is Var ? "1" : "5") + w.Basis.Schluessel,
        Konst => "0",
        Fkt f => "6" + f.Name,
        Summe => "4",
        _ => "7" + t.Schluessel,
    };

    /// <summary>Grad eines Glieds (Summe der ganzzahligen Exponenten seiner Variablen) – für die Reihenfolge „höchste Potenz zuerst“.</summary>
    public static int Grad(Term t) => t switch
    {
        Var => 1,
        Potenz w when w.Basis is Var && w.Exponent is Zahl e && e.Wert.IstGanz => (int)e.Wert.Z,
        Produkt p => p.Faktoren.Sum(Grad),
        _ => 0,
    };
}

/// <summary>Polynom in einer oder mehreren Variablen mit exakten Koeffizienten. Monome als „x^2*y“.</summary>
public sealed class Polynom
{
    /// <summary>Monom-Schlüssel → (Exponenten je Variable, Koeffizient).</summary>
    readonly Dictionary<string, (SortedDictionary<string, int> Exp, Bruch C)> _m = [];

    public IEnumerable<(IReadOnlyDictionary<string, int> Exp, Bruch C)> Glieder => _m.Values.Select(v => ((IReadOnlyDictionary<string, int>)v.Exp, v.C));
    public bool IstNull => _m.Count == 0;
    public int Anzahl => _m.Count;

    static string Key(SortedDictionary<string, int> e)
    {
        // T-0798: ohne LINQ/Zwischenstrings (vorher string.Join über Select – der größte Einzelposten beim Ausmultiplizieren)
        var sb = new System.Text.StringBuilder();
        foreach (var (v, n) in e) { if (sb.Length > 0) sb.Append('*'); sb.Append(v).Append('^').Append(n); }
        return sb.ToString();
    }

    public static Polynom Konstante(Bruch c) { var p = new Polynom(); p.Add([], c); return p; }
    public static Polynom Variable(string v) { var p = new Polynom(); p.Add(new SortedDictionary<string, int>(StringComparer.Ordinal) { [v] = 1 }, Bruch.Eins); return p; }

    void Add(SortedDictionary<string, int> e, Bruch c)
    {
        if (c.IstNull) return;
        var k = Key(e);
        if (_m.TryGetValue(k, out var have)) { var s = have.C + c; if (s.IstNull) _m.Remove(k); else _m[k] = (have.Exp, s); }
        else _m[k] = (new SortedDictionary<string, int>(e, StringComparer.Ordinal), c);
    }

    /// <summary>Wie <see cref="Add"/>, übernimmt aber das frisch gebaute Exponenten-Wörterbuch ohne Kopie.</summary>
    void AddEigen(SortedDictionary<string, int> e, Bruch c)
    {
        if (c.IstNull) return;
        var k = Key(e);
        if (_m.TryGetValue(k, out var have)) { var s = have.C + c; if (s.IstNull) _m.Remove(k); else _m[k] = (have.Exp, s); }
        else _m[k] = (e, c);
    }

    public static Polynom operator +(Polynom a, Polynom b) { var r = a.Kopie(); foreach (var (e, c) in b._m.Values) r.Add(e, c); return r; }
    public static Polynom operator -(Polynom a, Polynom b) => a + b * Konstante(Bruch.MinusEins);
    /// <summary>Höchstzahl der Glieder eines Ergebnisses (sonst „zu groß“).</summary>
    public const int MaxGlieder = 5000;

    public static Polynom operator *(Polynom a, Polynom b)
    {
        // T-0798: Zeitprüfung nach Schleifendurchläufen (vorher nach r._m.Count & 255 – blieb die Gliederzahl stehen, wurde nie geprüft)
        // und Abbruch, sobald das Ergebnis mehr als 5000 Glieder hat (vorher erst nach allen Paaren: bis zu 1,6 Mio. unnötige Produkte).
        if ((long)a._m.Count * b._m.Count >= 256) return MalGanz(a, b); // T-0801: große Produkte mit ganzen Zahlen und Zahlenfeldern
        var r = new Polynom(); var schritte = 0;
        foreach (var (ea, ca) in a._m.Values)
            foreach (var (eb, cb) in b._m.Values)
            {
                if ((++schritte & 1023) == 0) Rechenzeit.Pruefe();
                var e = new SortedDictionary<string, int>(ea, StringComparer.Ordinal);
                foreach (var (v, n) in eb) e[v] = checked(e.GetValueOrDefault(v) + n); // T-0801 K: Überlauf → „zu groß“ statt falscher Hochzahl
                r.AddEigen(e, ca * cb);
                if (r._m.Count > MaxGlieder) throw new OverflowException("Das Ergebnis wird zu groß (mehr als 5000 Glieder).");
            }
        return r;
    }
    public Polynom Hoch(int n)
    {
        if (n < 0) throw new ArgumentException("negativer Exponent");
        // T-0798: vorab nur die Exponenten zählen (ohne Bruchrechnung): hat schon die Hochzahl-Form mehr als 5000 verschiedene Glieder,
        // sofort „zu groß“ statt sekundenlang Zwischenpotenzen wie b^16 auszurechnen. (x+y+z+w+v+1)^30 hätte 324 632 Glieder.
        if (n > 1 && _m.Count > 1 && GliederVonPotenzMehrAls(n, MaxGlieder)) throw new OverflowException("Das Ergebnis wird zu groß (mehr als 5000 Glieder).");
        if (n == 0) return Konstante(Bruch.Eins);
        if (n == 1 || _m.Count <= 1)
        {
            var r = Konstante(Bruch.Eins); var b = this;
            while (n > 0) { if ((n & 1) == 1) r *= b; n >>= 1; if (n > 0) b *= b; }
            return r;
        }
        return HochSchrittweise(n);
    }

    /// <summary>T-0801: Potenz Schritt für Schritt (r ← r · b, n-mal) mit ganzen Zahlen statt Quadrieren mit Brüchen.
    /// Vorher (T-0798) wurde quadriert: b², b⁴, b⁸, b¹⁶ und dann große mal große Zwischenpotenzen multipliziert – bei (x+y+z+1)^28 rund 440 000 Produkte
    /// zweier Brüche, je mit neuem Exponenten-Wörterbuch, Schlüssel-Text und ggT. Jetzt: gemeinsamer Nenner D vorab (b = b'/D), b'^n mit ganzen Zahlen
    /// (rund 126 000 Produkte), Exponenten als Zahlenfeld; erst am Ende je Glied ein Bruch c/Dⁿ. Ergebnis und Grenzen (5000 Glieder, Rechenzeit) unverändert.</summary>
    Polynom HochSchrittweise(int n)
    {
        var vars = Variablen;
        var (basis, nenner) = Ganz(this, vars);
        var cur = new Dictionary<int[], BigInteger>(new ExpVergleich()) { [new int[vars.Count]] = BigInteger.One };
        var schritte = 0;
        for (var s = 0; s < n; s++) cur = Mal(cur, basis, vars.Count, ref schritte);
        return AusGanz(cur, vars, BigInteger.Pow(nenner, n));
    }

    /// <summary>T-0801: Produkt zweier großer Polynome auf demselben Weg (ganze Zahlen, Exponenten als Zahlenfeld) – vorher je Paar ein neues
    /// Exponenten-Wörterbuch, ein Schlüssel-Text und ein Bruch mit ggT; (x+y+z+1)^14 · (x+y+z+2)^14 (680 · 680 Paare) brauchte so rund 150 ms.</summary>
    static Polynom MalGanz(Polynom a, Polynom b)
    {
        var vars = a.Variablen.Union(b.Variablen).Order(StringComparer.Ordinal).ToList();
        var (ga, na) = Ganz(a, vars); var (gb, nb) = Ganz(b, vars);
        var cur = new Dictionary<int[], BigInteger>(ga.Length, new ExpVergleich());
        foreach (var (e, c) in ga) cur[e] = c; // Glieder eines Polynoms sind verschieden
        var schritte = 0;
        return AusGanz(Mal(cur, gb, vars.Count, ref schritte), vars, na * nb);
    }

    /// <summary>Polynom = (Summe ganzzahliger Glieder) / Nenner, Exponenten in der Reihenfolge von <paramref name="vars"/>.</summary>
    static ((int[] E, BigInteger C)[] Glieder, BigInteger Nenner) Ganz(Polynom p, IReadOnlyList<string> vars)
    {
        var nenner = p._m.Values.Aggregate(BigInteger.One, (acc, m) => acc / BigInteger.GreatestCommonDivisor(acc, m.C.N) * m.C.N);
        return (p._m.Values.Select(m => (vars.Select(v => m.Exp.GetValueOrDefault(v)).ToArray(), m.C.Z * (nenner / m.C.N))).ToArray(), nenner);
    }

    /// <summary>Alle Paare multiplizieren und gleiche Exponenten zusammenzählen; Zeitprüfung alle 1024 Paare, Abbruch über 5000 Glieder wie bisher.</summary>
    static Dictionary<int[], BigInteger> Mal(Dictionary<int[], BigInteger> cur, (int[] E, BigInteger C)[] basis, int k, ref int schritte)
    {
        var next = new Dictionary<int[], BigInteger>((int)Math.Min(MaxGlieder + 1L, (long)cur.Count * basis.Length), new ExpVergleich());
        var aktiv = 0;
        foreach (var (e1, c1) in cur)
            foreach (var (e2, c2) in basis)
            {
                if ((++schritte & 1023) == 0) Rechenzeit.Pruefe();
                var e = new int[k]; for (var j = 0; j < k; j++) e[j] = checked(e1[j] + e2[j]);
                ref var slot = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(next, e, out _);
                var vorher = !slot.IsZero;
                slot += c1 * c2;
                if (!slot.IsZero != vorher && (aktiv += vorher ? -1 : 1) > MaxGlieder) // wie bisher: Abbruch, sobald mehr als 5000 Glieder (ohne ausgelöschte) da sind
                    throw new OverflowException("Das Ergebnis wird zu groß (mehr als 5000 Glieder).");
            }
        foreach (var e in next.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) next.Remove(e); // Auslöschung ganzer Glieder
        if (next.Count > MaxGlieder) throw new OverflowException("Das Ergebnis wird zu groß (mehr als 5000 Glieder).");
        return next;
    }

    static Polynom AusGanz(Dictionary<int[], BigInteger> glieder, IReadOnlyList<string> vars, BigInteger nenner)
    {
        var r = new Polynom();
        foreach (var (e, c) in glieder)
        {
            if (c.IsZero) continue;
            var ex = new SortedDictionary<string, int>(StringComparer.Ordinal);
            for (var j = 0; j < e.Length; j++) if (e[j] != 0) ex[vars[j]] = e[j];
            r.AddEigen(ex, new Bruch(c, nenner));
        }
        return r;
    }

    /// <summary>T-0798: Anzahl verschiedener Exponenten-Kombinationen von this^n über eine Mengen-Faltung (Glied für Glied), Abbruch über <paramref name="grenze"/>.
    /// Ohne Auslöschung ist das genau die Gliederzahl. Auslöschung ganzer Glieder in einer Potenz kommt bei Schulaufgaben praktisch nicht vor;
    /// auch der alte Weg brach schon bei zu großen Zwischenpotenzen ab.</summary>
    bool GliederVonPotenzMehrAls(int n, int grenze)
    {
        var vars = Variablen; var k = vars.Count;
        var basis = _m.Values.Select(m => vars.Select(v => m.Exp.GetValueOrDefault(v)).ToArray()).ToList();
        if (k <= 1 && EineVariableMehrAls(basis.Select(e => e.Length == 0 ? 0 : e[0]).ToList(), n, grenze) is { } schnell) return schnell;
        var vergleich = new ExpVergleich();
        var menge = new HashSet<int[]>(vergleich) { new int[k] };
        for (var i = 0; i < n; i++)
        {
            var neu = new HashSet<int[]>(vergleich);
            foreach (var m in menge)
                foreach (var g in basis)
                {
                    var e = new int[k]; for (var j = 0; j < k; j++) e[j] = checked(m[j] + g[j]);
                    neu.Add(e);
                    if (neu.Count > grenze) return true;
                }
            menge = neu;
            Rechenzeit.Pruefe();
        }
        return false;
    }

    /// <summary>T-0798 K3: eine Variable – Exponenten als Bitfeld (Summenmenge per Verschieben und Oder) statt Hash-Menge von Feldern.
    /// Liegt schon die größtmögliche Zahl n·(max − min) + 1 unter der Grenze, entfällt das Zählen ganz (z. B. (x + 1)^n mit n·1 + 1 ≤ 5000).</summary>
    static bool? EineVariableMehrAls(List<int> exps, int n, int grenze)
    {
        int lo = exps.Min(), hi = exps.Max();
        var spanne = (long)n * (hi - lo) + 1;
        if (spanne <= grenze) return false;
        var abst = exps.Select(e => e - lo).Distinct().ToArray();
        if (abst.Length == 2) return (long)n + 1 > grenze; // Binom: genau n + 1 Glieder (bei zwei Exponenten immer)
        if (spanne > 64L * 1024 * 1024) return null; // sehr dünn besetzt (riesige Exponenten) – allgemeiner Weg zählt
        var w = (int)((spanne + 63) / 64);
        var menge = new ulong[w]; menge[0] = 1;
        for (var i = 0; i < n; i++)
        {
            var neu = new ulong[w];
            foreach (var d in abst)
            {
                int ws = d / 64, bs = d % 64;
                for (var j = w - 1; j >= ws; j--)
                {
                    var v = menge[j - ws] << bs;
                    if (bs > 0 && j - ws - 1 >= 0) v |= menge[j - ws - 1] >> (64 - bs);
                    neu[j] |= v;
                }
            }
            menge = neu;
            if (menge.Sum(x => (long)System.Numerics.BitOperations.PopCount(x)) > grenze) return true;
            Rechenzeit.Pruefe();
        }
        return false;
    }

    sealed class ExpVergleich : IEqualityComparer<int[]>
    {
        public bool Equals(int[]? x, int[]? y) => x!.AsSpan().SequenceEqual(y);
        public int GetHashCode(int[] o) { var h = new HashCode(); foreach (var v in o) h.Add(v); return h.ToHashCode(); }
    }
    public Polynom Kopie() { var r = new Polynom(); foreach (var (e, c) in _m.Values) r.Add(e, c); return r; }
    public bool Gleich(Polynom o) => (this - o).IstNull;

    public IReadOnlyList<string> Variablen => _m.Values.SelectMany(v => v.Exp.Keys).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    public int Grad(string v) => _m.Count == 0 ? 0 : _m.Values.Max(m => m.Exp.GetValueOrDefault(v));
    public int Gesamtgrad => _m.Count == 0 ? 0 : _m.Values.Max(m => m.Exp.Values.Sum());
    public bool IstKonstant(out Bruch c) { c = _m.Count == 0 ? Bruch.Null : _m.Values.First().C; return _m.Count == 0 || _m.Count == 1 && _m.Values.First().Exp.Count == 0; }

    /// <summary>Koeffizienten nach Potenzen von <paramref name="v"/> (Index = Exponent); nur wenn keine andere Variable vorkommt.</summary>
    /// <summary>T-0803: höchster Grad für die dichte Koeffizienten-Liste. Darüber null (wie „kein Polynom in einer Variablen“) statt einer riesigen Liste:
    /// vorher legte x^16777216 − x − 2 vor jeder Prüfung 16,8 Mio. Einträge an (rund 512 MB). Alle Aufrufer brauchen kleine Grade (Gleichungen bis 64,
    /// lineare/quadratische Erkennung, Faktorisieren) und haben für null schon einen anderen Weg.</summary>
    public const int DichtMaxGrad = 10_000;

    public Bruch[]? Koeffizienten(string v)
    {
        if (Variablen.Any(x => x != v)) return null;
        if (Grad(v) > DichtMaxGrad) return null;
        var r = new Bruch[Grad(v) + 1]; for (var k = 0; k < r.Length; k++) r[k] = Bruch.Null;
        foreach (var (e, c) in _m.Values) r[e.GetValueOrDefault(v)] += c;
        return r;
    }

    public static Polynom AusKoeffizienten(string v, IReadOnlyList<Bruch> k)
    {
        var p = new Polynom();
        for (var i = 0; i < k.Count; i++) p.Add(i == 0 ? [] : new SortedDictionary<string, int>(StringComparer.Ordinal) { [v] = i }, k[i]);
        return p;
    }

    public Bruch? Wert(IReadOnlyDictionary<string, Bruch> werte)
    {
        var r = Bruch.Null;
        foreach (var (e, c) in _m.Values)
        {
            var t = c;
            foreach (var (v, n) in e) { if (!werte.TryGetValue(v, out var x)) return null; t *= x.Hoch(n); }
            r += t;
        }
        return r;
    }

    /// <summary>Polynom aus einem Term oder null (Funktionen, Wurzeln, Variablen im Nenner).</summary>
    public static Polynom? Aus(Term t)
    {
        // T-0798: Ergebnis je Term-Objekt merken (Terme ändern sich nicht, Polynom-Ergebnisse werden nur über Operatoren neu gebaut).
        // Vereinfachen rechnete (x+y+1)^60 fünfmal aus (Kern, Aufloesen zweimal, Probe) – 2,3 s statt 0,4 s.
        if (_cache.TryGetValue(t, out var c)) return c.P;
        Polynom? r; string? grund = null;
        try { r = A(t); }
        catch (OverflowException e) { r = null; grund = e.Message; }
        _cache.AddOrUpdate(t, new Gemerkt(r, grund));
        return r;
    }

    /// <summary>T-0803: Warum <see cref="Aus"/> null lieferte, wenn das Polynom zu groß würde („mehr als 5000 Glieder“, „Exponent zu groß.“);
    /// null, wenn es kein Größenproblem war (z. B. Wurzel, Funktion, Variable im Nenner).</summary>
    public static string? Grund(Term t) { Aus(t); return _cache.TryGetValue(t, out var c) ? c.Grund : null; }
    sealed record Gemerkt(Polynom? P, string? Grund = null);
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Term, Gemerkt> _cache = new();

    /// <summary>T-0801: einzelnes Glied c·x^a·y^b … direkt als Monom (ohne Polynom-Multiplikationen). Vorher lief jedes Glied über
    /// Konstante · Hoch · Produkt – das Rück-Einlesen eines Ergebnisses mit 4495 Gliedern (Probe „gleichwertig“) dauerte so rund 140 ms.
    /// Korrekturrunde 1 (M1): Hochzahlen nur bis <paramref name="maxExp"/>. Im normalen Weg (<see cref="Aus"/>) gilt wie bisher 64 – sonst entfiele die
    /// Gradgrenze für Gleichungen, Ableiten und Vereinfachen (x^65 = 2 wurde abgelehnt). Nur die Rücklese-Probe (<see cref="AusMonomen"/>) erlaubt mehr.
    /// Summen der Hochzahlen sind überlaufgeschützt (checked) – kein falsches „1/x^…“ mehr.</summary>
    static bool Monom(Term t, SortedDictionary<string, int> e, ref Bruch c, int maxExp)
    {
        switch (t)
        {
            case Zahl z: c *= z.Wert; return true;
            case Var v: e[v.Name] = checked(e.GetValueOrDefault(v.Name) + 1); return e[v.Name] <= maxExp;
            case Potenz { Basis: Var bv, Exponent: Zahl { Wert: { IstGanz: true } ez } } when ez.Vorzeichen >= 0 && ez.Z <= maxExp:
                if (!ez.IstNull) e[bv.Name] = checked(e.GetValueOrDefault(bv.Name) + (int)ez.Z);
                return e.GetValueOrDefault(bv.Name) <= maxExp;
            case Produkt pr:
                foreach (var f in pr.Faktoren) if (!Monom(f, e, ref c, maxExp)) return false;
                return true;
            default: return false;
        }
    }

    /// <summary>Höchste Hochzahl je Variable beim Rück-Einlesen eines fertigen Ergebnisses für die Probe (z. B. x^128 aus (x − y)^64·(x + y)^64).
    /// T-0803: 100 000 statt 4096 – so weit rechnet <see cref="Bruch.Hoch"/> exakt (dazu dessen Grenze von 200 000 Binärstellen je Zahl).</summary>
    public const int ProbeMaxExp = 100_000;

    /// <summary>T-0801 Korrekturrunde 1: nur für die Probe „gleichwertig“ – liest eine Summe aus Monomen c·x^a·y^b (a, b ≤ <see cref="ProbeMaxExp"/>)
    /// als Polynom ein. Kein Ausmultiplizieren, keine Klammern; alles andere: null (dann rechnet die Probe wie bisher mit Gleitkomma).
    /// Die Gradgrenze 64 im normalen Weg bleibt unberührt.</summary>
    public static Polynom? AusMonomen(Term t)
    {
        var r = new Polynom();
        try
        {
            foreach (var g in t is Summe s ? s.Glieder : [t])
            {
                var e = new SortedDictionary<string, int>(StringComparer.Ordinal); var c = Bruch.Eins;
                if (!Monom(g, e, ref c, ProbeMaxExp)) return null;
                r.Add(e, c);
            }
        }
        catch (OverflowException) { return null; }
        return r;
    }

    static Polynom? A(Term t)
    {
        if (t is Var or Potenz { Basis: Var } or Produkt)
        {
            var e = new SortedDictionary<string, int>(StringComparer.Ordinal); var c = Bruch.Eins;
            if (Monom(t, e, ref c, 64)) { var m = new Polynom(); m.AddEigen(e, c); return m; } // wie der allgemeine Weg: höchstens x^64
        }
        switch (t)
        {
            case Zahl z: return Konstante(z.Wert);
            case Var v: return Variable(v.Name);
            case Summe s:
                {
                    // T-0798: in ein Ergebnis hinein addieren (vorher r += p: jedes Glied kopierte das ganze bisherige Polynom – quadratisch)
                    var r = new Polynom();
                    foreach (var g in s.Glieder) { if (A(g) is not { } p) return null; foreach (var (e, c) in p._m.Values) r.Add(e, c); }
                    return r;
                }
            case Produkt pr:
                {
                    var r = Konstante(Bruch.Eins);
                    foreach (var g in pr.Faktoren) { if (A(g) is not { } p) return null; r *= p; }
                    return r;
                }
            case Potenz w when w.Exponent is Zahl e && e.Wert.IstGanz:
                {
                    if (A(w.Basis) is not { } b) return null;
                    var n = (int)BigInteger.Max(BigInteger.Min(e.Wert.Z, 10_000), -10_000);
                    if (n >= 0) { if (n > 64 && !b.IstKonstant(out _)) throw new OverflowException("Exponent zu groß."); return b.IstKonstant(out var bc) ? Konstante(bc.Hoch(n)) : b.Hoch(n); }
                    return b.IstKonstant(out var c) && !c.IstNull ? Konstante(c.Hoch(n)) : null;
                }
            case Potenz w when w.Basis is Zahl bz && w.Exponent is Zahl ez && ez.Wert.N <= 12 && bz.Wert.Wurzel((int)ez.Wert.N) is { } root:
                return Konstante(root.Hoch((int)ez.Wert.Z));
            default: return null;
        }
    }

    /// <summary>T-0801 (Korrekturrunde 1, K1): Ordnung gleich hoher Glieder ohne Text-Schlüssel fester Stellenzahl – Variable für Variable
    /// (Name aufsteigend, dann größere Hochzahl zuerst; ein Glied, das früher endet, kommt zuerst). Gleich wie der alte Schlüssel „Name + (99 − Hochzahl)“
    /// bis Hochzahl 99; vorher kippte die Ordnung ab 100 (bzw. mit fünf Stellen ab 100 000).</summary>
    public sealed class Reihenfolge : IComparer<IReadOnlyDictionary<string, int>>
    {
        public static readonly Reihenfolge Instanz = new();
        public int Compare(IReadOnlyDictionary<string, int>? a, IReadOnlyDictionary<string, int>? b)
        {
            using var ea = Sortiert(a!).GetEnumerator();
            using var eb = Sortiert(b!).GetEnumerator();
            while (true)
            {
                bool ha = ea.MoveNext(), hb = eb.MoveNext();
                if (!ha || !hb) return ha == hb ? 0 : ha ? 1 : -1;
                var c = string.CompareOrdinal(ea.Current.Key, eb.Current.Key);
                if (c != 0) return c;
                c = eb.Current.Value.CompareTo(ea.Current.Value);
                if (c != 0) return c;
            }
        }

        /// <summary>Die Glieder des Polynoms sind schon nach Namen (ordinal) sortiert – dann ohne neues Sortieren.</summary>
        static IEnumerable<KeyValuePair<string, int>> Sortiert(IReadOnlyDictionary<string, int> d) =>
            d is SortedDictionary<string, int> sd && ReferenceEquals(sd.Comparer, StringComparer.Ordinal) ? sd : d.OrderBy(kv => kv.Key, StringComparer.Ordinal);
    }

    /// <summary>Als Term, höchste Potenz zuerst.</summary>
    public Term AlsTerm()
    {
        var glieder = _m.Values
            .OrderByDescending(m => m.Exp.Values.Sum(v => (long)v))
            .ThenBy(m => (IReadOnlyDictionary<string, int>)m.Exp, Reihenfolge.Instanz)
            .Select(m => MonomTerm(m.Exp, m.C)).ToList();
        return glieder.Count switch { 0 => Term.Null, 1 => glieder[0], _ => new Summe(glieder) };
    }

    static Term MonomTerm(IReadOnlyDictionary<string, int> e, Bruch c)
    {
        var f = new List<Term>();
        if (c != Bruch.Eins || e.Count == 0) f.Add(new Zahl(c));
        foreach (var (v, n) in e) f.Add(n == 1 ? new Var(v) : new Potenz(new Var(v), new Zahl(n)));
        return f.Count == 1 ? f[0] : new Produkt(f);
    }

    public override string ToString() => TermText.Anzeige(AlsTerm());

    /// <summary>Polynomdivision durch (x − r) nach Horner: Quotient (Koeffizienten), Rest.</summary>
    public static (Bruch[] Quotient, Bruch Restwert) Horner(IReadOnlyList<Bruch> k, Bruch r)
    {
        var n = k.Count - 1; var q = new Bruch[Math.Max(n, 0)]; var acc = Bruch.Null;
        for (var i = n; i >= 0; i--)
        {
            acc = acc * r + k[i];
            if (i > 0) q[i - 1] = acc;
        }
        return (q, acc);
    }
}

/// <summary>Zahl der Form a + b·√m (m quadratfrei) – exakte Probe für Lösungen mit Wurzel (p-q-Formel).</summary>
public readonly struct WurzelZahl(Bruch a, Bruch b, BigInteger m)
{
    public Bruch A { get; } = a;
    public Bruch B { get; } = b;
    public BigInteger M { get; } = m;
    public static WurzelZahl operator +(WurzelZahl x, WurzelZahl y) => new(x.A + y.A, x.B + y.B, x.M.IsOne ? y.M : x.M);
    public static WurzelZahl operator *(WurzelZahl x, WurzelZahl y) { var m = x.M.IsOne ? y.M : x.M; return new(x.A * y.A + x.B * y.B * new Bruch(m, 1), x.A * y.B + x.B * y.A, m); }
    public bool IstNull => A.IstNull && B.IstNull;
    public double AlsDouble() => A.AlsDouble() + B.AlsDouble() * Math.Sqrt((double)M);

    /// <summary>Polynom (Koeffizienten aufsteigend) an dieser Stelle exakt auswerten (Horner in ℚ(√m)).</summary>
    public WurzelZahl Einsetzen(IReadOnlyList<Bruch> k)
    {
        var acc = new WurzelZahl(Bruch.Null, Bruch.Null, M);
        for (var i = k.Count - 1; i >= 0; i--) acc = acc * this + new WurzelZahl(k[i], Bruch.Null, M);
        return acc;
    }

    /// <summary>√(r) für einen positiven Bruch: k·√m mit quadratfreiem m (√(8/9) = 2/3·√2).</summary>
    public static (Bruch Faktor, BigInteger M) Wurzel(Bruch r)
    {
        if (r.Vorzeichen < 0) throw new ArgumentException("Wurzel aus einer negativen Zahl");
        // √(z/n) = √(z·n)/n
        var zn = r.Z * r.N; BigInteger aussen = 1, innen = 1, rest = zn;
        for (BigInteger p = 2; p * p <= rest && p < 100_000; p++)
        {
            if (p % 1024 == 0) Rechenzeit.Pruefe();
            while (rest % (p * p) == 0) { rest /= p * p; aussen *= p; }
            if (rest % p == 0) { rest /= p; innen *= p; }
        }
        innen *= rest;
        return (new Bruch(aussen, r.N), innen);
    }

    /// <summary>Anzeige wie im Heft: „(−3 + √5)/2“, „1 − 2√3“.</summary>
    public override string ToString()
    {
        if (B.IstNull || M.IsOne) return (A + B).ToString();
        var d = Bruch.Kgv(A.N, B.N); var a = A * new Bruch(d, 1); var b = B * new Bruch(d, 1);
        var w = "√" + M;
        var bt = b.Betrag == Bruch.Eins ? w : b.Betrag + w;
        string inner = a.IstNull ? (b.Vorzeichen < 0 ? "−" : "") + bt : a + (b.Vorzeichen < 0 ? " − " : " + ") + bt;
        return d.IsOne ? inner : (a.IstNull ? inner : "(" + inner + ")") + "/" + d;
    }

    /// <summary>Als Term (für Graph und LaTeX).</summary>
    public Term AlsTerm()
    {
        if (B.IstNull || M.IsOne) return new Zahl(A + B);
        var w = Vereinfacher.Vereinfache(Term.Mal(new Zahl(B), new Potenz(new Zahl(new Bruch(M, 1)), new Zahl(new Bruch(1, 2)))));
        return A.IstNull ? w : new Summe([new Zahl(A), w]);
    }
}
