namespace Trendo.Core.Wissen;

/// <summary>T-0829c6: Sinus, Kosinus und Tangens an Vielfachen von π exakt. Ein Argument wird als Summe von Brüchen mal Potenzen von π gelesen, nicht als Gleitkommazahl –
/// darum ist tan(π/2) nicht definiert (statt 16331239353195400), tan(1,5707963) aber weiter eine Zahl. Entschieden wird ohne Schwelle.</summary>
public static class PiVielfache
{
    const int MaxGlieder = 16, MaxHoch = 64;

    /// <summary>t = k·π mit einem Bruch k? Sonst null.</summary>
    /// <param name="ersatz">Bedeutung von Variablen, z. B. ° = π/180.</param>
    public static Bruch? Von(Term t, IReadOnlyDictionary<string, Bruch>? werte = null, IReadOnlyDictionary<string, Term>? ersatz = null)
    {
        try { return Lies(t, werte, ersatz) switch { { Count: 0 } => Bruch.Null, { Count: 1 } p when p.TryGetValue(1, out var k) => k, _ => null }; }
        catch (Exception e) when (e is DivideByZeroException or OverflowException) { return null; }
    }

    /// <summary>Exakter Wert von sin, cos oder tan. <c>Bekannt</c>: an dieser Stelle entschieden; <c>Wert</c> null heißt dann „nicht definiert“.</summary>
    public static (bool Bekannt, Bruch? Wert) Winkel(string funktion, Term argument, IReadOnlyDictionary<string, Bruch>? werte = null, IReadOnlyDictionary<string, Term>? ersatz = null)
        => funktion is "sin" or "cos" or "tan" ? Winkel(funktion, Von(argument, werte, ersatz)) : (false, null);

    static (bool Bekannt, Bruch? Wert) Winkel(string funktion, Bruch? pi)
    {
        if (funktion is not ("sin" or "cos" or "tan") || pi is not { } k || k * 12 is not { IstGanz: true } m) return (false, null);
        var z = (int)(((m.Z % 24) + 24) % 24); // Zwölftel von π, eine Umdrehung = 24
        if (funktion != "tan") return Sinus(funktion == "sin" ? z : (z + 6) % 24) is { } s ? (true, s) : (false, null);
        return (z % 12) switch { 0 => (true, Bruch.Null), 3 => (true, Bruch.Eins), 9 => (true, Bruch.MinusEins), 6 => (true, null), _ => (false, null) };
    }

    /// <summary>Wie <see cref="Winkel"/>, aber nur, wenn der schon gerechnete Zahlenwert des Arguments überhaupt neben einem Vielfachen von π/12 liegt. Das spart bei Kurven die Arbeit; entschieden wird trotzdem exakt.</summary>
    internal static (bool Bekannt, Bruch? Wert) Winkel(string funktion, Term argument, double wert, IReadOnlyDictionary<string, Term>? ersatz = null)
    {
        var r = wert * (12 / Math.PI); return Math.Abs(r - Math.Round(r)) <= 1e-9 + Math.Abs(r) * 1e-14 ? Winkel(funktion, ersatz is null ? Gemerkt(argument) : Von(argument, null, ersatz)) : (false, null);
    }

    /// <summary>Beim Absuchen einer Gleichung wird derselbe feste Winkel zehntausendfach gebraucht: einmal exakt lesen genügt. Terme ändern sich nie; der Merker hält sie nicht fest.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Term, object> Merker = [];
    static Bruch? Gemerkt(Term t)
    {
        if (Merker.TryGetValue(t, out var alt)) return alt as Bruch?;
        var k = Von(t); Merker.AddOrUpdate(t, k is { } b ? b : Merker); return k;
    }

    static Bruch? Sinus(int z) => z switch { 0 or 12 => Bruch.Null, 2 or 10 => new Bruch(1, 2), 6 => Bruch.Eins, 14 or 22 => new Bruch(-1, 2), 18 => Bruch.MinusEins, _ => null };

    /// <summary>Summe aus Bruch·π^Hochzahl (Hochzahl → Bruch, ohne Nullen); null, wenn etwas anderes vorkommt.</summary>
    static Dictionary<int, Bruch>? Lies(Term t, IReadOnlyDictionary<string, Bruch>? werte, IReadOnlyDictionary<string, Term>? ersatz)
    {
        Rechenzeit.Pruefe();
        switch (t)
        {
            case Zahl z: return Zahl(z.Wert);
            case Konst { Name: "pi" }: return new() { [1] = Bruch.Eins };
            case Var v: return werte is not null && werte.TryGetValue(v.Name, out var fest) ? Zahl(fest) : ersatz is not null && ersatz.TryGetValue(v.Name, out var statt) ? Lies(statt, werte, null) : null;
            case Summe s:
                {
                    var r = new Dictionary<int, Bruch>();
                    foreach (var g in s.Glieder) { if (Lies(g, werte, ersatz) is not { } x) return null; foreach (var (h, k) in x) Dazu(r, h, k); if (r.Count > MaxGlieder) return null; }
                    return r;
                }
            case Produkt p:
                {
                    var r = Zahl(Bruch.Eins);
                    foreach (var f in p.Faktoren) { if (Lies(f, werte, ersatz) is not { } x || Mal(r, x) is not { } n) return null; r = n; }
                    return r;
                }
            case Potenz w:
                {
                    if (Lies(w.Basis, werte, ersatz) is not { } b || Auswertung.Exakt(w.Exponent, werte) is not { } e) return null;
                    if (b.Count == 0 || b.Count == 1 && b.ContainsKey(0)) return Auswertung.Exakt(new Potenz(new Zahl(b.GetValueOrDefault(0)), new Zahl(e))) is { } zahl ? Zahl(zahl) : null;
                    if (!e.IstGanz || Math.Abs(e.AlsDouble()) > MaxHoch) return null;
                    var n = (int)e.Z; if (b.Count == 1) { var (h, k) = b.First(); return (long)h * n is var neu && Math.Abs(neu) <= MaxHoch ? new() { [(int)neu] = k.Hoch(n) } : null; }
                    if (n < 0) return null; var r = Zahl(Bruch.Eins); for (var i = 0; i < n; i++) if (Mal(r, b) is { } m) r = m; else return null; return r;
                }
            case Fkt f when f.Name is "asin" or "acos" or "atan":
                return Auswertung.Exakt(f.Argument, werte) is { } a && Vereinfacher.HauptwertPi(f.Name, a) is { } q ? q.IstNull ? [] : new() { [1] = q } : null;
            default: return Auswertung.Exakt(t, werte) is { } r0 ? Zahl(r0) : null;
        }
    }

    static Dictionary<int, Bruch> Zahl(Bruch b) => b.IstNull ? [] : new() { [0] = b };
    static void Dazu(Dictionary<int, Bruch> r, int h, Bruch k) { var s = Auswertung.Begrenzt(r.GetValueOrDefault(h, Bruch.Null) + k); if (s.IstNull) r.Remove(h); else r[h] = s; }
    static Dictionary<int, Bruch>? Mal(Dictionary<int, Bruch> a, Dictionary<int, Bruch> b)
    {
        var r = new Dictionary<int, Bruch>(); foreach (var (h, k) in a) foreach (var (i, l) in b) { if (Math.Abs(h + i) > MaxHoch) return null; Dazu(r, h + i, Auswertung.Begrenzt(k * l)); }
        return r.Count > MaxGlieder ? null : r;
    }
}
