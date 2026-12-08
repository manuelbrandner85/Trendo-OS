using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Trendo.Core.Spiele.Brett;

/// <summary>T-0824c: Würfelausdruck wie „2W6+1“, „4W6b3“ (beste drei) oder „1W{0,1,1,2}“ (eigene Seiten). Verteilung wird exakt gezählt, nicht geschätzt.</summary>
public sealed partial class Wuerfel
{
    sealed record Teil(int Vorzeichen, int Anzahl, int[] Seiten, int Beste);
    readonly List<Teil> _teile = []; int _plus;
    public int Max { get; private set; }
    public int Min { get; private set; }

    [GeneratedRegex(@"^(\d{0,2})[wWdD](?:(\d{1,3})|\{(-?\d{1,3}(?:,-?\d{1,3}){0,99})\})(?:[bB](\d{1,2}))?$")] private static partial Regex TeilForm();
    [GeneratedRegex(@"[+-]?(?:\{[^}]*\}|[^+\-{])+")] private static partial Regex Trenner();

    public static string? Problem(string? text) { try { Lesen(text); return null; } catch (ArgumentException e) { return e.Message; } }

    public static Wuerfel Lesen(string? text)
    {
        const string hilfe = "Würfel bitte wie 2W6, 2W6+1, 4W6b3 oder 1W{0,1,2} eintragen."; var t = string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c))).Replace('−', '-'); if (t.Length is 0 or > 400) throw new ArgumentException(hilfe);
        var w = new Wuerfel(); var gelesen = 0; var zahl = 0;
        foreach (Match m in Trenner().Matches(t))
        {
            if (m.Index != gelesen) throw new ArgumentException(hilfe); gelesen += m.Length; var s = m.Value; var v = s[0] == '-' ? -1 : 1; if (s[0] is '+' or '-') s = s[1..];
            if (int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var k) && k <= 1000) { w._plus += v * k; continue; }
            var f = TeilForm().Match(s); if (!f.Success) throw new ArgumentException(hilfe); var n = f.Groups[1].Length == 0 ? 1 : int.Parse(f.Groups[1].Value, CultureInfo.InvariantCulture); var seiten = f.Groups[3].Success ? f.Groups[3].Value.Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray() : [.. Enumerable.Range(1, int.Parse(f.Groups[2].Value, CultureInfo.InvariantCulture))];
            var b = f.Groups[4].Success ? int.Parse(f.Groups[4].Value, CultureInfo.InvariantCulture) : n; if (n is < 1 or > 20 || seiten.Length is < 1 or > 100) throw new ArgumentException("1 bis 20 Würfel mit 1 bis 100 Seiten."); if (b < 1 || b > n || b < n && (n > 10 || seiten.Length > 20)) throw new ArgumentException("„Beste“ geht bis 10 Würfel mit höchstens 20 Seiten.");
            w._teile.Add(new(v, n, seiten, b)); zahl += n;
        }
        if (gelesen != t.Length || w._teile.Count is 0 or > 5 || zahl > 20) throw new ArgumentException(w._teile.Count == 0 || gelesen != t.Length ? hilfe : "Höchstens 20 Würfel auf einmal.");
        w.Max = w._plus + w._teile.Sum(x => x.Vorzeichen > 0 ? x.Beste * x.Seiten.Max() : -x.Beste * x.Seiten.Min()); w.Min = w._plus + w._teile.Sum(x => x.Vorzeichen > 0 ? x.Beste * x.Seiten.Min() : -x.Beste * x.Seiten.Max()); return w;
    }

    public int Wurf(BrettZufall z)
    {
        var s = _plus; Span<int> a = stackalloc int[20];
        foreach (var t in _teile) { for (var i = 0; i < t.Anzahl; i++) a[i] = t.Seiten[z.Bis(t.Seiten.Length)]; if (t.Beste < t.Anzahl) a[..t.Anzahl].Sort((x, y) => y.CompareTo(x)); for (var i = 0; i < t.Beste; i++) s += t.Vorzeichen * a[i]; } return s;
    }

    public sealed record Verteilung(SortedDictionary<int, BigInteger> Anzahl, BigInteger Alle)
    {
        static double Q(BigInteger a, BigInteger b) => Math.Exp(BigInteger.Log(a) - BigInteger.Log(b));
        double P(BigInteger a) => a.IsZero ? 0 : a == Alle ? 1 : Alle < (BigInteger.One << 900) ? (double)a / (double)Alle : Q(a, Alle);
        public double Genau(int x) => P(Anzahl.GetValueOrDefault(x));
        public double Mindestens(int x) => P(Anzahl.Where(k => k.Key >= x).Aggregate(BigInteger.Zero, (s, k) => s + k.Value));
        public double Mittel => Anzahl.Sum(k => k.Key * P(k.Value));
        public double Streuung { get { var m = Mittel; return Math.Sqrt(Anzahl.Sum(k => (k.Key - m) * (k.Key - m) * P(k.Value))); } }
    }

    public Verteilung Rechnen()
    {
        var d = new SortedDictionary<int, BigInteger> { [_plus] = 1 }; var alle = BigInteger.One;
        foreach (var t in _teile) { d = Falten(d, EinTeil(t), t.Vorzeichen); alle *= BigInteger.Pow(t.Seiten.Length, t.Anzahl); } return new(d, alle);
    }

    static SortedDictionary<int, BigInteger> Falten(SortedDictionary<int, BigInteger> a, SortedDictionary<int, BigInteger> b, int v = 1) { var r = new SortedDictionary<int, BigInteger>(); foreach (var x in a) foreach (var y in b) { var s = x.Key + v * y.Key; r[s] = r.GetValueOrDefault(s) + x.Value * y.Value; } return r; }

    /// <summary>Ohne „beste“ wird Würfel für Würfel gefaltet. Mit „beste“ geht es die Seiten von oben nach unten durch: j der übrigen r Würfel zeigen die Seite, C(r, j) Möglichkeiten.</summary>
    static SortedDictionary<int, BigInteger> EinTeil(Teil t)
    {
        var seiten = t.Seiten.GroupBy(x => x).OrderByDescending(g => g.Key).Select(g => (Wert: g.Key, Mal: g.Count())).ToList();
        if (t.Beste == t.Anzahl) { var eins = new SortedDictionary<int, BigInteger>(seiten.ToDictionary(s => s.Wert, s => (BigInteger)s.Mal)); var d = eins; for (var i = 1; i < t.Anzahl; i++) d = Falten(d, eins); return d; }
        var st = new Dictionary<(int Offen, int Summe), BigInteger> { [(t.Anzahl, 0)] = 1 };
        foreach (var (wert, mal) in seiten)
        {
            var neu = new Dictionary<(int, int), BigInteger>();
            foreach (var ((rest, summe), n) in st) { var frei = Math.Max(0, t.Beste - (t.Anzahl - rest)); for (var j = 0; j <= rest; j++) { var k = (rest - j, summe + wert * Math.Min(j, frei)); neu[k] = neu.GetValueOrDefault(k) + n * Chance.Binomial(rest, j) * BigInteger.Pow(mal, j); } } st = neu;
        }
        return new(st.Where(x => x.Key.Offen == 0).ToDictionary(x => x.Key.Summe, x => x.Value));
    }
}

/// <summary>Beutel und Kartenstapel.</summary>
public static class Chance
{
    public static BigInteger Binomial(int n, int k) { if (k < 0 || k > n) return 0; k = Math.Min(k, n - k); var r = BigInteger.One; for (var i = 1; i <= k; i++) r = r * (n - k + i) / i; return r; }
    static double Teile(BigInteger a, BigInteger b) => a.IsZero ? 0 : Math.Exp(BigInteger.Log(a) - BigInteger.Log(b));

    /// <summary>Wahrscheinlichkeit für genau k Treffer bei n Zügen aus N Teilen mit T Treffern.</summary>
    public static double Genau(int gesamt, int treffer, int ziehen, int k, bool zurueck) => k < 0 || k > ziehen ? 0 : zurueck
        ? Teile(Binomial(ziehen, k) * BigInteger.Pow(treffer, k) * BigInteger.Pow(gesamt - treffer, ziehen - k), BigInteger.Pow(gesamt, ziehen)) : Teile(Binomial(treffer, k) * Binomial(gesamt - treffer, ziehen - k), Binomial(gesamt, ziehen));
    public static double Mindestens(int gesamt, int treffer, int ziehen, int k, bool zurueck) => k <= 0 ? 1 : Math.Min(1, 2 * k <= ziehen ? 1 - Enumerable.Range(0, k).Sum(i => Genau(gesamt, treffer, ziehen, i, zurueck)) : Enumerable.Range(k, ziehen - k + 1).Sum(i => Genau(gesamt, treffer, ziehen, i, zurueck)));
    /// <summary>Im Schnitt so viele Züge bis zum ersten Treffer: (N + 1) / (T + 1) ohne, N / T mit Zurücklegen.</summary>
    public static double BisTreffer(int gesamt, int treffer, bool zurueck) => treffer == 0 ? double.PositiveInfinity : zurueck ? (double)gesamt / treffer : (gesamt + 1.0) / (treffer + 1);
}

/// <summary>Eigener Zufall (SplitMix64), damit gleiche Saat auf jedem PC und in jeder .NET-Version dieselbe Partie ergibt.</summary>
public sealed class BrettZufall(ulong saat)
{
    ulong _s = saat;
    public static BrettZufall Aus(int saat, int nr) => new(unchecked((ulong)(uint)saat << 32 | (uint)nr) ^ 0x5DEECE66DUL);
    public ulong Naechste() { unchecked { _s += 0x9E3779B97F4A7C15; var z = _s; z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9; z = (z ^ z >> 27) * 0x94D049BB133111EB; return z ^ z >> 31; } }
    public int Bis(int n) => (int)Math.BigMul(Naechste(), (ulong)n, out _);
    public void Mischen<T>(IList<T> l) { for (var i = l.Count - 1; i > 0; i--) { var j = Bis(i + 1); (l[i], l[j]) = (l[j], l[i]); } }
}
