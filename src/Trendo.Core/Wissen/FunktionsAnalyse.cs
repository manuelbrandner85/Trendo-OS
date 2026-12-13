namespace Trendo.Core.Wissen;

/// <summary>Eine ablesbare Stelle. Art: nullstelle, hochpunkt, tiefpunkt, polstelle, randpol (Definitionsgrenze, an der die Kurve ins Unbegrenzte geht: ln(x) bei 0), sprung, luecke (hebbar, Y = Grenzwert),
/// rand (Grenze des Definitionsbereichs), achse (Schnitt mit der y-Achse), schnittpunkt, unsicher (Verhalten lässt sich rechnerisch nicht sicher bestimmen).</summary>
public sealed record Stelle(string Art, double X, double Y)
{
    /// <summary>Nur „sprung“: Grenzwerte von links und rechts.</summary>
    public double Links { get; init; } = double.NaN;
    public double Rechts { get; init; } = double.NaN;
    /// <summary>Nachkommastellen von x in der Anzeige – mehr als vier, wenn sonst zwei verschiedene Stellen gleich aussähen.</summary>
    public int Stellen { get; init; } = 4;

    public string Name => Art switch
    {
        "nullstelle" => "Nullstelle", "hochpunkt" => "Hochpunkt", "tiefpunkt" => "Tiefpunkt", "polstelle" => "Polstelle", "sprung" => "Sprungstelle", "luecke" => "Definitionslücke", "rand" or "randpol" => "Definitionsgrenze",
        "achse" => "Schnitt mit der y-Achse", "unsicher" => "Nicht sicher bestimmbar", _ => "Schnittpunkt",
    };
    /// <summary>Trennt die Kurve an dieser Stelle: hier darf keine Verbindungslinie gezeichnet werden.</summary>
    public bool Trennt => Art is "polstelle" or "randpol" or "sprung" or "luecke" or "unsicher";
    public string XText => GraphWelt.Rund(X, Stellen);
    public string YText => GraphWelt.RundGenau(Y);
    string Bei => "bei x " + GraphWelt.Gleich(X, Stellen);
    public string Text => Art switch
    {
        "nullstelle" => $"x {GraphWelt.Gleich(X, Stellen)}", "polstelle" or "rand" => Bei, "randpol" => Bei + ", die Kurve geht dort ins Unbegrenzte", "unsicher" => Bei + ", Verhalten dort bitte selbst prüfen",
        "sprung" => $"{Bei}, von {GraphWelt.RundGenau(Links)} auf {GraphWelt.RundGenau(Rechts)}", "luecke" => $"{Bei}, Grenzwert {YText}", _ => $"({XText} | {YText})",
    };
}

/// <summary>Ergebnis der Untersuchung einer Funktion in einem Bereich.</summary>
/// <param name="Weitere">Gefundene Stellen, die wegen der Menge nicht in der Liste stehen.</param>
/// <param name="Hinweis">Verständlicher Satz, wenn nicht alles untersucht werden konnte; sonst leer.</param>
public sealed record Untersuchung(IReadOnlyList<Stelle> Stellen, int Weitere, string Hinweis)
{
    /// <summary>x-Werte der <see cref="Weitere"/>n Stellen, damit sich auch für einen Teilbereich genau zählen lässt.</summary>
    public IReadOnlyList<double> WeitereBei { get; init; } = [];
}

/// <summary>T-0829c: besondere Stellen einer Funktion im sichtbaren Bereich. Kritische Stellen (Nenner, Logarithmus, Tangens) kommen aus dem Aufbau des Terms.
/// T-0829c2: gerechnet wird mit Fehlerschranken (<see cref="Messwert"/>); gemeldet wird nur, was größer als der Rundungsfehler ist. Die einseitigen Grenzwerte trennen Polstelle, Sprung, Lücke und Definitionsgrenze;
/// was sich nicht einordnen lässt, heißt „nicht sicher bestimmbar“.</summary>
public static class FunktionsAnalyse
{
    public const int MaxJeArt = 40;
    const int Proben = 1600;
    public const string ZuSchnell = "Nicht alles untersucht: Die Kurve schwankt hier sehr schnell. Zoome hinein.";

    public static IReadOnlyList<Stelle> Untersuche(Term t, double von, double bis) => Voll(t, von, bis).Stellen;
    public static Untersuchung Voll(Term t, double von, double bis) => !(bis > von) || !double.IsFinite(bis - von) ? new([], 0, "") : Voll(new Kurvenprobe(t, von, bis));

    public static Untersuchung Voll(Kurvenprobe p)
    {
        var (von, bis) = (p.Von, p.Bis); var r = new List<Stelle>(p.Besonders); var (xs, ms) = p.Voll();
        var g = new Gitter(p.M, xs, ms, p.Kritisch, (bis - von) / Proben);
        Nullstellen(g, x => r.Add(new("nullstelle", x, 0)), x => r.Add(new("unsicher", x, double.NaN)));
        r.AddRange(g.Extrema);
        Raender(p.M, xs, ms, p.Kritisch, r);
        if (von <= 0 && bis >= 0 && p.M(0) is { Definiert: true } y0 && y0.E <= 1e-6 * Math.Max(1, Math.Abs(y0.W))) r.Add(new("achse", 0, Wert(y0)));
        var viele = r.GroupBy(s => s.Art).Any(g => g.Count() > Proben / 5);
        var kurz = r.GroupBy(s => s.Art).SelectMany(g => g.OrderBy(s => Math.Abs(s.X - (von + bis) / 2)).Take(MaxJeArt)).OrderBy(s => s.X).ToList();
        var drin = kurz.ToHashSet(ReferenceEqualityComparer.Instance); // vor „Unterscheidbar“: dort entstehen neue Einträge
        return new(Unterscheidbar(kurz), r.Count - kurz.Count, viele ? ZuSchnell : g.Hinweis) { WeitereBei = [.. r.Where(s => !drin.Contains(s)).Select(s => s.X)] };
    }

    /// <summary>Schnittpunkte zweier Funktionen im Bereich. Sind beide überall gleich, ist die Liste leer und <paramref name="gleich"/> wahr.</summary>
    public static IReadOnlyList<Stelle> Schnitt(Term a, Term b, double von, double bis, out bool gleich)
    {
        gleich = false; return !(bis > von) || !double.IsFinite(bis - von) ? [] : Schnitt(new Kurvenprobe(a, von, bis), new Kurvenprobe(b, von, bis), out gleich);
    }

    /// <summary>Wie oben mit schon abgetasteten Kurven (gleicher Bereich): das Raster wird nicht noch einmal gerechnet.</summary>
    public static IReadOnlyList<Stelle> Schnitt(Kurvenprobe a, Kurvenprobe b, out bool gleich)
    {
        if (a.Von != b.Von || a.Bis != b.Bis) throw new ArgumentException("Beide Kurven müssen im selben Bereich abgetastet sein.");
        Messwert D(double x) => Messung.Minus(a.M(x), b.M(x));
        var krit = a.Kritisch.Concat(b.Kritisch).Distinct().Order().ToList(); var basis = new Messwert[a.Raster.Length]; int da = 0, gl = 0;
        for (var i = 0; i < basis.Length; i++) { var d = basis[i] = Messung.Minus(a.Werte[i], b.Werte[i]); if (!d.Definiert) continue; da++; if (Math.Abs(d.W) <= 4 * d.E + 1e-12 * Math.Abs(a.Werte[i].W)) gl++; }
        gleich = da > 0 && gl == da; if (da == 0 || gleich) return [];
        var (xs, ms) = Kurvenprobe.MitKritischen(a.Raster, basis, krit, a.Bis - a.Von, D); var r = new List<Stelle>();
        Nullstellen(new(D, xs, ms, krit, (a.Bis - a.Von) / Proben), x => { if (a.M(x) is { Definiert: true } y) r.Add(new("schnittpunkt", x, Wert(y))); }, _ => { });
        return Unterscheidbar([.. r.OrderBy(s => s.X)]);
    }

    /// <summary>Was im Rahmen des Rundungsfehlers null ist, ist null; alles andere bleibt stehen, auch wenn es sehr klein ist.</summary>
    static double Wert(in Messwert m) => Math.Abs(m.W) <= m.E ? 0 : m.W;

    /// <summary>Zwei nahe Stellen gleicher Art, die gerundet gleich aussähen, mit mehr Nachkommastellen zeigen.</summary>
    static IReadOnlyList<Stelle> Unterscheidbar(List<Stelle> l)
    {
        for (var i = 0; i < l.Count; i++)
            for (var j = i + 1; j < l.Count && l[j].X - l[i].X < 1e-4; j++)
                if (l[i].Art == l[j].Art) { var n = 5; while (n < 12 && GraphWelt.Rund(l[i].X, n) == GraphWelt.Rund(l[j].X, n)) n++; l[i] = l[i] with { Stellen = Math.Max(n, l[i].Stellen) }; l[j] = l[j] with { Stellen = n }; }
        return l;
    }

    // ---------- Kritische Stellen ----------
    /// <summary>Teilterme, deren Nullstellen den Definitionsbereich begrenzen können – innere zuerst, damit sie beim Suchen in den äußeren schon bekannt sind.</summary>
    static List<Term> Teilterme(Term t)
    {
        var terme = new List<Term>();
        void Walk(Term u)
        {
            if (!u.Enthaelt("x")) return;
            switch (u)
            {
                case Summe s: foreach (var g in s.Glieder) Walk(g); break;
                case Produkt p: foreach (var g in p.Faktoren) Walk(g); break;
                case Potenz w: Walk(w.Basis); Walk(w.Exponent); if (w.Basis.Enthaelt("x") && (w.Exponent.Enthaelt("x") || Auswertung.Wert(w.Exponent) < 0)) terme.Add(w.Basis); break;
                case Fkt k: Walk(k.Argument); if (k.Name == "tan") terme.Add(new Fkt("cos", k.Argument)); else if (k.Name is "ln" or "log") terme.Add(k.Argument); break;
            }
        }
        Walk(t); return [.. terme.DistinctBy(x => x.Schluessel)];
    }

    internal static (List<double> Krit, List<Stelle> Besonders) Kritisch(Term t, Func<double, Messwert> m, double von, double bis, double[] raster)
    {
        var stellen = new List<double>(); var besonders = new List<Stelle>();
        foreach (var n in Teilterme(t))
        {
            var nm = Messung.Uebersetze(n); var krit = stellen.Order().ToList(); var (xs, ms) = Kurvenprobe.MitKritischen(raster, Kurvenprobe.Messen(nm, raster), krit, bis - von, nm);
            Nullstellen(new(nm, xs, ms, krit, (bis - von) / Proben), x => { if (stellen.All(s => Math.Abs(s - x) > 1e-8 * Math.Max(1, Math.Abs(x)))) stellen.Add(x); }, _ => { });
        }
        stellen.Sort();
        for (var i = 0; i < stellen.Count; i++)
        {
            var x = stellen[i]; var h = Math.Min((bis - von) * 1e-3, 1e-2); // so klein, dass keine Nachbarstelle dazwischenliegt
            if (i > 0) h = Math.Min(h, (x - stellen[i - 1]) / 4); if (i + 1 < stellen.Count) h = Math.Min(h, (stellen[i + 1] - x) / 4);
            var s = Einordnen(m, x, h); if (s?.Art == "unsicher" && stellen.Count == 1 && h < 1e-2) s = Einordnen(m, x, 1e-2) ?? s; // weit hineingezoomt: der Verlauf weiter außen sagt mehr als verrauschte Werte
            if (s is not null) besonders.Add(s);
        }
        return (stellen, besonders);
    }

    enum Verhalten { Undefiniert, Endlich, Unbeschraenkt, Unklar }

    static Stelle? Einordnen(Func<double, Messwert> m, double x, double h)
    {
        var (l, lw, lu) = Seite(m, x, -h); var (r, rw, ru) = Seite(m, x, h); if (l == Verhalten.Undefiniert && r == Verhalten.Undefiniert) return null;
        if (l == Verhalten.Undefiniert || r == Verhalten.Undefiniert)
            return (l == Verhalten.Undefiniert ? r : l) switch { Verhalten.Unbeschraenkt => new("randpol", x, double.NaN), Verhalten.Endlich => new("rand", x, m(x) is { Definiert: true } y ? Wert(y) : double.NaN), _ => new("unsicher", x, double.NaN) };
        if (l == Verhalten.Unbeschraenkt || r == Verhalten.Unbeschraenkt) return new("polstelle", x, double.NaN);
        if (l == Verhalten.Unklar || r == Verhalten.Unklar) return new("unsicher", x, double.NaN);
        var tol = lu + ru + 1e-9 * Math.Max(1, Math.Max(Math.Abs(lw), Math.Abs(rw))); var d = Math.Abs(lw - rw);
        if (d > 3 * tol) return new("sprung", x, double.NaN) { Links = Glatt(lw, lu), Rechts = Glatt(rw, ru) };
        if (tol > 1e-4 * Math.Max(1, Math.Abs(lw))) return new("unsicher", x, double.NaN);
        return m(x).Definiert ? null : new("luecke", x, Glatt((lw + rw) / 2, tol));
    }

    static double Glatt(double v, double u)
    {
        if (Math.Abs(v) <= Math.Max(3 * u, 1e-9)) return 0;
        for (var n = 0; n <= 8; n++) { var r = Math.Round(v, n); if (Math.Abs(r - v) <= Math.Max(3 * u, 1e-9 * Math.Abs(v))) return r; }
        return v;
    }

    /// <summary>Verhalten auf einer Seite der Stelle: immer näher heran (je ein Zehntel), solange der Rundungsfehler es erlaubt.</summary>
    static (Verhalten, double Grenzwert, double Unsicher) Seite(Func<double, Messwert> m, double x, double h)
    {
        var v = new List<Messwert>();
        for (var k = 0; k < 16 && Math.Abs(h) > 1e-12 * Math.Abs(x); k++, h /= 10)
        {
            var w = m(x + h); if (w.Art == Wertart.Unklar || w.Art == Wertart.Gross && double.IsNaN(w.W)) continue;
            if (w.Definiert && w.E > 1e-6 * Math.Max(1, Math.Abs(w.W))) continue; // Auslöschung: dieser Wert sagt nichts mehr aus
            v.Add(w);
        }
        if (v.Count == 0) return (Verhalten.Unklar, 0, 0);
        var innen = v.Skip(Math.Max(0, v.Count - 3)).ToList();
        if (innen.All(w => w.Art == Wertart.Undefiniert)) return (Verhalten.Undefiniert, 0, 0); if (innen.Any(w => w.Art == Wertart.Undefiniert)) return (Verhalten.Unklar, 0, 0);
        if (innen[^1].Art == Wertart.Gross) return (Verhalten.Unbeschraenkt, 0, 0); if (innen.Count < 3 || innen.Any(w => w.Art == Wertart.Gross)) return (Verhalten.Unklar, 0, 0);
        double a = innen[0].W, b = innen[1].W, c = innen[2].W, d1 = Math.Abs(b - a), d2 = Math.Abs(c - b), f = innen.Max(w => w.E);
        if (d2 <= 2 * f + 1e-9 * Math.Max(1, Math.Abs(c))) return (Verhalten.Endlich, c, d2 + f);
        var gleichsinnig = Math.Sign(b - a) == Math.Sign(c - b);
        if (gleichsinnig && Math.Abs(c) > Math.Abs(b) && Math.Abs(b) > Math.Abs(a) && d2 >= 0.9 * d1) return (Verhalten.Unbeschraenkt, 0, 0); // ein Pol wächst, der Logarithmus wächst gleichmäßig
        var q = d2 / d1; if (!gleichsinnig || v.Count < 4 || v[^4].Art != Wertart.Definiert || Math.Abs(a - v[^4].W) <= d1) return (Verhalten.Unklar, 0, 0); // schwankt statt sich zu beruhigen
        if (q < 0.5) { var z = (c - b) * q / (1 - q); return (Verhalten.Endlich, c + z, Math.Abs(z) * 0.2 + f); }
        return q < 0.95 ? (Verhalten.Endlich, c, 25 * d2) : (Verhalten.Unklar, 0, 0); // 1/ln(x): nähert sich nur sehr langsam
    }

    static bool Dazwischen(List<double> krit, double a, double b) { var i = krit.BinarySearch(a); if (i < 0) i = ~i; return i < krit.Count && krit[i] <= b; }

    // ---------- Nullstellen ----------
    static void Nullstellen(Gitter gitter, Action<double> dazu, Action<double> unsicher)
    {
        var (m, xs, ms, krit) = (gitter.M, gitter.Xs, gitter.Ms, gitter.Krit); var gefunden = new List<double>();
        void Add(double x)
        {
            x = Glattziehen(m, x); var tol = 1e-9 * Math.Max(1, Math.Abs(x));
            if (Dazwischen(krit, x - tol, x + tol)) return; for (var k = gefunden.Count - 1; k >= 0 && k >= gefunden.Count - 4; k--) if (Math.Abs(gefunden[k] - x) <= tol) return;
            if (Steil(x)) { unsicher(x); return; }
            gefunden.Add(x); dazu(x); if (Verschwommen(x)) gitter.Merke(Flach(x));
        }
        // T-0829c4: direkt neben einer Polstelle ist der Fehler so groß wie der Wert – ohne Vorzeichen, aber keine Nullstelle: ein Stück daneben ist der Betrag viel kleiner
        bool Steil(double x) { var w = 1e-6 * Math.Max(Math.Abs(x), 1e-3); var y = Math.Abs(m(x).W); return m(x - w) is { Definiert: true } l && m(x + w) is { Definiert: true } r && y > 1e3 * Math.Max(Math.Abs(l.W) + l.E, Math.Abs(r.W) + r.E); }
        static string Flach(double x) => $"Nicht alles untersucht: Um x ≈ {GraphWelt.Rund(x)} ist die Kurve so flach, dass die Rechengenauigkeit nicht reicht. Dort können mehrere Stellen dicht beieinanderliegen.";
        // Auch ein Stück daneben noch ohne sicheres Vorzeichen: ausmultiplizierte Terme mit mehreren fast gleichen Nullstellen
        bool Verschwommen(double x) { var w = 2e-3 * Math.Max(1, Math.Abs(x) / 10); return w < gitter.Weite && m(x - w) is { Definiert: true, Zeichen: 0 } && m(x + w) is { Definiert: true, Zeichen: 0 }; }
        void Wechsel(double a, double b, int sa) { if (Wurzel(m, a, b, sa) is { } x) Add(x); else unsicher((a + b) / 2); }
        int letzt = -1, offen = 0; // letzte Probe mit sicherem Vorzeichen, danach Proben ohne
        for (var i = 0; i < xs.Length; i++)
        {
            if (i % 64 == 0) Rechenzeit.Pruefe();
            if (i > 0 && krit.Count > 0 && Dazwischen(krit, xs[i - 1], xs[i])) { letzt = -1; offen = 0; }
            if (ms[i].Art >= Wertart.Undefiniert || double.IsNaN(ms[i].W)) { letzt = -1; offen = 0; continue; }
            var z = ms[i].Zeichen; if (z == 0) { offen++; continue; }
            if (letzt >= 0 && ms[letzt].Zeichen != z) { if (offen <= 8) Wechsel(xs[letzt], xs[i], -z); else unsicher((xs[letzt] + xs[i]) / 2); }
            else if (letzt >= 0 && offen is 1 or 2 && letzt >= 0) Add(Tiefste(m, z, xs[letzt], xs[i])); // Berührstelle, im Rahmen der Rechengenauigkeit null
            else if (letzt >= 1 && offen == 0 && letzt == i - 1 && ms[i - 2].Zeichen == z && Math.Abs(ms[i - 1].W) <= Math.Abs(ms[i - 2].W) && Math.Abs(ms[i - 1].W) <= Math.Abs(ms[i].W) && (krit.Count == 0 || !Dazwischen(krit, xs[i - 2], xs[i])))
            {
                // Der Betrag hat zwischen zwei Proben ein Minimum: dort berührt die Kurve die Achse oder schneidet sie zweimal kurz hintereinander
                var x = Tiefste(m, z, xs[i - 2], xs[i]); var y = m(x); var g = Glattrund(x); if (m(g) is { Definiert: true } yg && z * yg.W < z * y.W) { x = g; y = yg; } // |x|: der tiefste Wert liegt genau auf 0
                if (y.Zeichen == -z) { Wechsel(xs[i - 2], x, z); Wechsel(x, xs[i], -z); } else if (y.Definiert && y.Zeichen == 0) Add(x);
            }
            letzt = i; offen = 0;
        }
        // Randproben und Grenzen des Definitionsbereichs: √x ist links von 0 nicht definiert und genau dort null
        if (xs.Length > 1) { if (Null(0) && ms[1].Zeichen != 0) Add(xs[0]); if (Null(xs.Length - 1) && ms[^2].Zeichen != 0) Add(xs[^1]); }
        bool Null(int i) => ms[i].Definiert && ms[i].Zeichen == 0;
        for (var i = 1; i < xs.Length; i++)
        {
            if (ms[i - 1].Art == Wertart.Undefiniert == (ms[i].Art == Wertart.Undefiniert) || Dazwischen(krit, xs[i - 1], xs[i])) continue;
            var x = Rand(m, xs[i - 1], xs[i]); var innen = ms[i].Art == Wertart.Undefiniert ? ms[i - 1] : ms[i]; if (innen.Zeichen != 0 && m(x) is { Definiert: true, Zeichen: 0 }) Add(x);
        }
        // Ein gesicherter Hoch- oder Tiefpunkt mit dem Wert 0 ist eine Berührstelle – auch dicht neben einer anderen Nullstelle
        foreach (var x in gitter.Beruehrt) if (!gefunden.Any(g => Math.Abs(g - x) <= gitter.Schritt && m(g + (x - g) / 2) is { Definiert: true, Zeichen: 0 })) if (Verschwommen(x)) gitter.Merke(Flach(x)); else Add(x);
    }

    /// <summary>Nullstelle zwischen zwei Stellen mit sicherem, verschiedenem Vorzeichen (Newton-Schritte, sonst Halbieren). Null, wenn die Funktion dort springt statt durch null zu gehen.</summary>
    static double? Wurzel(Func<double, Messwert> m, double a, double b, int sa)
    {
        var x = a + (b - a) / 2; var schritte = 0; var anfang = Math.Min(Math.Abs(m(a).W), Math.Abs(m(b).W));
        for (var k = 0; k < 160; k++)
        {
            var y = m(x); if (y.Art >= Wertart.Undefiniert || double.IsNaN(y.W)) return null;
            if (y.W == 0) { if (y.Zeichen == 0) return x; return null; }
            if (Math.Sign(y.W) == sa) a = x; else b = x;
            var mitte = a + (b - a) / 2; if (mitte <= a || mitte >= b) break;
            var n = x - y.W / y.D; var gut = double.IsFinite(n) && n > a && n < b && schritte < 40 && k % 4 != 3;
            if (gut && Math.Abs(n - x) <= 1e-16 * Math.Abs(x)) break; schritte++; x = gut ? n : mitte;
        }
        var (ma, mb, mx) = (m(a), m(b), m(x)); var best = Math.Abs(ma.W) <= Math.Abs(mb.W) ? (a, ma) : (b, mb); if (Math.Abs(mx.W) <= Math.Abs(best.Item2.W)) best = (x, mx);
        return best.Item2.Definiert && Math.Abs(best.Item2.W) <= 1e3 * anfang && ( // an einer Polstelle wachsen Wert und Fehler gemeinsam
            Math.Abs(best.Item2.W) <= 16 * best.Item2.E + 1e-300 || b - a < 1e-30 && Math.Abs(best.Item2.W) <= 1e-9 * anfang) ? best.Item1 : null; // ein Sprung behält bis zuletzt einen großen Rest
    }

    /// <summary>Letzte definierte Stelle zwischen a und b (genau eine der beiden ist definiert).</summary>
    static double Rand(Func<double, Messwert> m, double a, double b)
    {
        bool Da(double x) => m(x).Art != Wertart.Undefiniert; var links = Da(a);
        for (var k = 0; k < 1100; k++) { var c = a + (b - a) / 2; if (c <= a || c >= b) break; if (Da(c) == links) a = c; else b = c; }
        var r = links ? a : b; var g = Glattrund(r); return Da(g) ? g : r;
    }

    /// <summary>Liegt die Stelle fast auf einer Zahl mit wenigen Nachkommastellen und ist die Funktion dort ebenso null, diese Zahl nehmen (2 statt 1,9999999999).</summary>
    static double Glattziehen(Func<double, Messwert> m, double x)
    {
        for (var n = 0; n <= 6; n++)
        {
            var r = Math.Round(x, n); var d = Math.Abs(r - x); if (d > 1e-7 * Math.Max(1, Math.Abs(x)) && !(n <= 3 && d <= 2e-5)) continue;
            if (m(r) is { Definiert: true, Zeichen: 0 } && m((r + x) / 2) is { Definiert: true } mitte && Math.Abs(mitte.W) <= 4 * mitte.E) return r == 0 ? 0 : r; // dazwischen nichts sicher Verschiedenes, also dieselbe Nullstelle
        }
        return Math.Abs(x) < 1e-13 && m(0) is { Definiert: true, Zeichen: 0 } ? 0 : x;
    }

    static double Glattrund(double x) { for (var n = 0; n <= 4; n++) { var r = Math.Round(x, n); if (Math.Abs(r - x) <= 2e-7 * Math.Max(1, Math.Abs(x))) return r == 0 ? 0 : r; } return x; }

    // ---------- Extrema ----------
    /// <summary>Tiefste Stelle von s·f in [a; b]: über die Steigung, sonst mit dem Goldenen Schnitt.</summary>
    static double Tiefste(Func<double, Messwert> m, int s, double a, double b)
    {
        double D(double x) => s * m(x).D; double da = D(a), db = D(b);
        if (da < 0 && db > 0)
        {
            double u = a, o = b; var seite = 0;
            for (var k = 0; k < 120; k++)
            {
                var mitte = u + (o - u) / 2; if (mitte <= u || mitte >= o) return mitte;
                var x = k % 3 == 2 ? mitte : u + (o - u) * (-da / (db - da)); if (!(x > u && x < o)) x = mitte; // Regula falsi, jeder dritte Schritt halbiert
                var dm = D(x); if (!double.IsFinite(dm)) return x; if (dm == 0) return x;
                if (dm < 0) { if (x - u <= 1e-16 * Math.Abs(x)) return x; u = x; da = dm; if (seite == -1) db /= 2; seite = -1; } else { if (o - x <= 1e-16 * Math.Abs(x)) return x; o = x; db = dm; if (seite == 1) da /= 2; seite = 1; }
            }
            return u + (o - u) / 2;
        }
        double F(double x) => s * m(x).W; const double g = 0.6180339887498949; double x1 = b - g * (b - a), x2 = a + g * (b - a), f1 = F(x1), f2 = F(x2);
        for (var k = 0; k < 70; k++) { if (f1 < f2) { b = x2; x2 = x1; f2 = f1; x1 = b - g * (b - a); f1 = F(x1); } else { a = x1; x1 = x2; f1 = f2; x2 = a + g * (b - a); f2 = F(x2); } }
        return (a + b) / 2;
    }

    /// <summary>T-0829c3: Raster einer Kurve, dort verfeinert, wo Werte und Steigungen zwischen zwei Proben mehr erwarten lassen, als die Proben zeigen; dazu alle gesicherten Hoch- und Tiefpunkte.
    /// Die Extrema sind selbst Rasterpunkte. Zwischen zwei Rasterpunkten verläuft die Kurve dann gleichsinnig, und ein Vorzeichenwechsel kann nicht mehr übersehen werden.</summary>
    sealed class Gitter
    {
        const int MaxDazu = 14_000;
        public Func<double, Messwert> M { get; }
        public double[] Xs { get; }
        public Messwert[] Ms { get; }
        public List<double> Krit { get; }
        /// <summary>Üblicher Abstand zweier Proben.</summary>
        public double Schritt { get; }
        public List<Stelle> Extrema { get; } = [];
        /// <summary>Extrema, deren Wert im Rahmen der Rechengenauigkeit null ist.</summary>
        public List<double> Beruehrt { get; } = [];
        public string Hinweis { get; private set; } = "";
        /// <summary>Breite des untersuchten Bereichs.</summary>
        public double Weite => Schritt * Proben;
        int _rest = MaxDazu;

        public void Merke(string hinweis) { if (Hinweis.Length == 0) Hinweis = hinweis; }

        public Gitter(Func<double, Messwert> m, double[] xs, Messwert[] ms, List<double> krit, double schritt)
        {
            (M, Krit, Schritt) = (m, krit, schritt); var dazu = new List<(double X, Messwert M)>();
            // Weit herausgezoomt liegt das Eigentliche meist zwischen zwei Proben nahe 0: dort immer engere Proben dazu
            if (schritt > 0.05 && xs[0] < 0 && xs[^1] > 0)
            {
                for (var x = 0.02; x < 2 * schritt; x *= 1.3) foreach (var z in new[] { -x, x }) if (z > xs[0] && z < xs[^1]) dazu.Add((z, m(z)));
                (xs, ms) = Mische(xs, ms, dazu); dazu.Clear();
            }
            for (var i = 1; i < xs.Length; i++) if (ms[i - 1].Definiert && ms[i].Definiert && double.IsFinite(ms[i - 1].D) && double.IsFinite(ms[i].D) && (krit.Count == 0 || !Dazwischen(krit, xs[i - 1], xs[i]))) Teile(xs[i - 1], ms[i - 1], xs[i], ms[i], 0, dazu);
            if (_rest <= 0) dazu.Clear(); // sin(1/x): halb verfeinert zeigte es nur das Gedränge an einer Stelle
            var (fx, fm) = Mische(xs, ms, dazu); Suche(fx, fm, dazu); (Xs, Ms) = Mische(xs, ms, [.. dazu.Where(d => d.M.Zeichen != 0)]); // ohne sicheres Vorzeichen sagt eine Probe nichts über Nullstellen
            if (_rest <= 0) Merke("Nicht alles untersucht: Die Kurve hat hier sehr viele enge Stellen. Zoome hinein.");
        }

        static (double[], Messwert[]) Mische(double[] xs, Messwert[] ms, List<(double X, Messwert M)> dazu)
        {
            if (dazu.Count == 0) return (xs, ms); dazu.Sort((a, b) => a.X.CompareTo(b.X)); var x = new List<double>(xs.Length + dazu.Count); var y = new List<Messwert>(xs.Length + dazu.Count); var j = 0;
            for (var i = 0; i <= xs.Length; i++)
            {
                for (; j < dazu.Count && (i == xs.Length || dazu[j].X < xs[i]); j++) if (x.Count == 0 || dazu[j].X > x[^1]) { x.Add(dazu[j].X); y.Add(dazu[j].M); }
                if (i < xs.Length && (x.Count == 0 || xs[i] > x[^1])) { x.Add(xs[i]); y.Add(ms[i]); }
            }
            return ([.. x], [.. y]);
        }

        /// <summary>Steigung des Ausgleichsbogens (kubisch, aus Werten und Steigungen an beiden Enden): Wird sie zwischen den Enden fast null oder wechselt sie öfter das Vorzeichen, wird geteilt.</summary>
        void Teile(double a, in Messwert ma, double b, in Messwert mb, int tiefe, List<(double, Messwert)> dazu)
        {
            double h = b - a, da = ma.D, db = mb.D, s = (mb.W - ma.W) / h, gross = Math.Max(Math.Abs(s), Math.Max(Math.Abs(da), Math.Abs(db)));
            if (gross * h <= 4 * (ma.E + mb.E) || gross * h is < 1e-200 or > 1e300 || tiefe > 45 || !double.IsFinite(gross)) return; // feiner trägt die Rechengenauigkeit nicht
            double q = 3 * da + 3 * db - 6 * s, l = -4 * da - 2 * db + 6 * s, t = q == 0 ? -1 : -l / (2 * q), tief = t is > 0 and < 1 ? q * t * t + l * t + da : double.NaN; var gleich = da > 0 == db > 0 && da != 0 && db != 0;
            var glatt = gleich && (double.IsNaN(tief) || tief * Math.Sign(da) > 0.3 * Math.Min(Math.Abs(da), Math.Abs(db)));
            if (gleich && tiefe >= 10 && Math.Abs(tief) < 1e-7 * gross) return; // Sattelpunkt: die Steigung wird null, ohne das Vorzeichen zu wechseln
            var mitte = a + h / 2; if (mitte <= a || mitte >= b) return; if (_rest-- <= 0) return; if (_rest % 64 == 0) Rechenzeit.Pruefe();
            var mm = M(mitte); if (!mm.Definiert || !double.IsFinite(mm.D)) return; double dd = Math.Abs(mm.D - (q / 4 + l / 2 + da)) / gross, dw = Math.Abs(mm.W - ((ma.W + mb.W) / 2 + h * (da - db) / 8)) / (gross * h); // Passt der Bogen auch in der Mitte?
            if (glatt && (tiefe >= 20 || dd <= 0.1 && dw <= 0.01)) return; dazu.Add((mitte, mm));
            if (!gleich && (tiefe >= 20 || dd <= 0.02 && dw <= 0.002)) return; // ein einzelner Vorzeichenwechsel: den findet die Suche
            Teile(a, ma, mitte, mm, tiefe + 1, dazu); Teile(mitte, mm, b, mb, tiefe + 1, dazu);
        }

        void Suche(double[] xs, Messwert[] ms, List<(double, Messwert)> dazu)
        {
            for (var i = 1; i + 1 < xs.Length; i++)
            {
                if (i % 64 == 0) Rechenzeit.Pruefe();
                if (!ms[i - 1].Definiert || !ms[i].Definiert || !ms[i + 1].Definiert) continue;
                double l = ms[i - 1].W, w = ms[i].W, o = ms[i + 1].W; var s = l > w && w <= o ? 1 : l < w && w >= o ? -1 : 0; if (s == 0 || Krit.Count > 0 && Dazwischen(Krit, xs[i - 1], xs[i + 1])) continue;
                Nimm(s, i - 1, i + 1, false);
            }
            // Wechselt die Steigung das Vorzeichen, liegt dazwischen ein Extremum – auch wenn die Werte selbst zu dicht beieinander liegen, um es zu zeigen
            var j = -1;
            for (var i = 0; i < xs.Length; i++)
            {
                if (!ms[i].Definiert || j >= 0 && Krit.Count > 0 && Dazwischen(Krit, xs[j], xs[i])) j = -1; if (!ms[i].Definiert || !double.IsFinite(ms[i].D) || Math.Abs(ms[i].D) < 1e-290) continue; // noch kleiner reicht die Zahlendarstellung nicht: das Vorzeichen ist Zufall
                if (j >= 0 && ms[j].D > 0 != ms[i].D > 0) Nimm(ms[j].D < 0 ? 1 : -1, j, i, true); j = i;
            }

            void Nimm(int s, int links, int rechts, bool steigung)
            {
                double a = xs[links], b = xs[rechts]; var art = s > 0 ? "tiefpunkt" : "hochpunkt"; if (Extrema.Any(e => e.Art == art && e.X >= a && e.X <= b)) return;
                var x = Tiefste(M, s, a, b); var y = M(x); if (!y.Definiert) return;
                var g = Glattrund(x); if (M(g) is { Definiert: true } yg && Math.Abs(yg.W - y.W) <= yg.E + y.E + 1e-13 * Math.Abs(y.W)) (x, y) = (g, yg);
                // Eine Zahl mit wenigen Nachkommastellen im selben Abschnitt, an der die Funktion mindestens so tief (hoch) liegt, ist die bessere Stelle: |x| bei 0 statt bei 2,7·10⁻³⁸
                for (var n = 0; n <= 4; n++) { var z = Math.Round(x, n); if (z > a && z < b && M(z) is { Definiert: true } yz && s * yz.W <= s * y.W) { (x, y) = (z == 0 ? 0 : z, yz); break; } }
                // Mehrere Proben auf gleicher Höhe ohne jede Steigung sind ein waagerechtes Stück, kein einzelner Punkt
                int eben = 0, laenge = 0; for (var k = links; k < xs.Length && (k <= rechts || laenge > 0); k++) { laenge = ms[k].Definiert && ms[k].D == 0 && ms[k].W == y.W ? laenge + 1 : 0; eben = Math.Max(eben, laenge); }
                if (eben > 1 && !steigung) return; // meldet der Durchgang über die Steigungen
                // Auf beiden Seiten muss die Kurve um mehr als den Rundungsfehler ansteigen: Rauschen und Plateaus sind keine Extrema
                var (li, re) = (Steigt(links, -1), Steigt(rechts, 1));
                if (li != 1 || re != 1) { if (steigung && li != 0 && re != 0) Merke($"Nicht alles untersucht: Bei x ≈ {GraphWelt.Rund(x)} verläuft die Kurve über ein Stück waagerecht oder fast waagerecht. Ein einzelner Hoch- oder Tiefpunkt lässt sich dort nicht bestimmen."); return; }
                if (M(x + (b - a) * 5e-7) is { Definiert: true } neben && Math.Abs(neben.W - y.W) > 0.05 * Math.Max(Math.Abs(ms[links].W - y.W), Math.Abs(ms[rechts].W - y.W)) + neben.E + y.E) return; // Sprung
                if (!Wendet(x, Math.Min(x - a, b - x))) return;
                Extrema.Add(new(art, x, Wert(y))); if (y.Zeichen == 0) Beruehrt.Add(x); else dazu.Add((x, y));

                // T-0829c4: dicht an der Stelle muss die Steigung links fallend und rechts steigend sein (beim Hochpunkt umgekehrt). Liegen unerkannte Polstellen im Abschnitt, zeigt sie auf beiden Seiten in dieselbe Richtung.
                bool Wendet(double x, double weit)
                {
                    if (!(weit > 0)) weit = b - a; var falsch = 0; var mitte = M(x);
                    for (var h = weit * 1e-4; h < weit; h *= 4)
                    {
                        Messwert l = M(x - h), r = M(x + h); if (!l.Definiert || !r.Definiert) return false; if (!double.IsFinite(l.D) || !double.IsFinite(r.D) || Math.Abs(l.D) < 1e-290 || Math.Abs(r.D) < 1e-290) continue;
                        if (s * l.D < 0 && s * r.D > 0) return true; if (Math.Abs(l.W - mitte.W) <= l.E + mitte.E || Math.Abs(r.W - mitte.W) <= r.E + mitte.E) continue; // nur Rundungsrauschen (dicht beieinander liegende Nullstellen): sagt nichts aus
                        if (++falsch == 2) return false;
                    }
                    return true;
                }

                // 1: steigt sicher an; 2: steigt an, aber erst hinter einem Stück, in dem die Steigung null ist oder hin und her springt; 0: steigt nicht
                int Steigt(int k, int dir)
                {
                    var klar = eben < 2;
                    for (; k >= 0 && k < xs.Length && ms[k].Definiert; k += dir)
                    {
                        if (Krit.Count > 0 && Dazwischen(Krit, Math.Min(x, xs[k]), Math.Max(x, xs[k]))) return 0;
                        var d = s * (ms[k].W - y.W); var f = ms[k].E + y.E + 1e-15 * Math.Abs(y.W) + 1e-300; if (d < -f) return 0; if (d > f) return klar || !steigung ? 1 : 2;
                        if (steigung) klar &= s * dir * ms[k].D > 0; else if (Math.Abs(xs[k] - x) > 4 * Schritt) return 0;
                    }
                    return 0;
                }
            }
        }
    }

    /// <summary>Übergang zwischen „definiert“ und „nicht definiert“ (√x bei 0). Zu große Zahlen und der Bildrand sind keine Grenze des Definitionsbereichs.</summary>
    static void Raender(Func<double, Messwert> m, double[] xs, Messwert[] ms, List<double> krit, List<Stelle> r)
    {
        for (var i = 1; i < xs.Length; i++)
        {
            if (ms[i - 1].Art == Wertart.Undefiniert == (ms[i].Art == Wertart.Undefiniert) || Dazwischen(krit, xs[i - 1], xs[i])) continue;
            var x = Rand(m, xs[i - 1], xs[i]); var nach = ms[i].Art == Wertart.Undefiniert ? -1 : 1; var d = (xs[i] - xs[i - 1]) * 1e-4;
            if (m(x + nach * d).Art == Wertart.Undefiniert) continue; // nur ein einzelner definierter Punkt, kein Kurvenstück
            r.Add(new("rand", x, m(x) is { Definiert: true } y ? Wert(y) : double.NaN));
        }
    }
}

/// <summary>Eine abgetastete Kurve in einem Bereich: Raster, Messwerte und kritische Stellen. Einmal gerechnet, reicht sie für Nullstellen, Extrema und alle Schnittpunkte.</summary>
public sealed class Kurvenprobe
{
    const int Proben = 1600;
    public double Von { get; }
    public double Bis { get; }
    internal Func<double, Messwert> M { get; }
    internal double[] Raster { get; }
    internal Messwert[] Werte { get; }
    internal List<double> Kritisch { get; }
    internal List<Stelle> Besonders { get; }

    public Kurvenprobe(Term t, double von, double bis)
    {
        if (!(bis > von) || !double.IsFinite(bis - von)) throw new ArgumentException("Der Bereich ist leer."); (Von, Bis) = (von, bis); var w = bis - von;
        Raster = new double[Proben + 1]; for (var i = 0; i <= Proben; i++) Raster[i] = i == 0 ? von : i == Proben ? bis : von + w * (i + 0.2137 * Math.Sin(i * 1.7)) / Proben; // leicht unregelmäßig: kein Gleichtakt mit einer Schwingung
        M = Messung.Uebersetze(t); Werte = Messen(M, Raster); (Kritisch, Besonders) = FunktionsAnalyse.Kritisch(t, M, von, bis, Raster);
    }

    internal static Messwert[] Messen(Func<double, Messwert> m, double[] xs) { var r = new Messwert[xs.Length]; for (var i = 0; i < r.Length; i++) { if (i % 32 == 0) Rechenzeit.Pruefe(); r[i] = m(xs[i]); } return r; }

    internal (double[], Messwert[]) Voll() => MitKritischen(Raster, Werte, Kritisch, Bis - Von, M);

    /// <summary>Raster um Proben dicht links und rechts jeder kritischen Stelle ergänzen.</summary>
    internal static (double[], Messwert[]) MitKritischen(double[] xs, Messwert[] ms, List<double> krit, double breite, Func<double, Messwert> m)
    {
        if (krit.Count == 0) return (xs, ms); var dazu = new List<double>();
        foreach (var k in krit) foreach (var e in new[] { 1e-7, 1e-5 }) { if (k - breite * e > xs[0]) dazu.Add(k - breite * e); if (k + breite * e < xs[^1]) dazu.Add(k + breite * e); }
        dazu.Sort(); var nx = new double[xs.Length + dazu.Count]; var nm = new Messwert[nx.Length]; int i = 0, j = 0;
        for (var n = 0; n < nx.Length; n++) if (j >= dazu.Count || i < xs.Length && xs[i] <= dazu[j]) { nx[n] = xs[i]; nm[n] = ms[i++]; } else { nx[n] = dazu[j]; nm[n] = m(dazu[j++]); }
        return (nx, nm);
    }
}
