using System.Runtime.CompilerServices;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>Eine Funktion in einem x-Bereich, fertig gerechnet: besondere Stellen und Abtastpunkte der Linie. NaN in <see cref="Ys"/> trennt die Kurve (Polstelle, Sprung, Lücke, nicht definiert).</summary>
/// <param name="U">null: aus Zeitgründen nicht untersucht.</param>
sealed record Kurvenbild(Untersuchung? U, double[] Xs, double[] Ys);

/// <summary>Auftrag für eine Funktion der Graphfläche.</summary>
sealed record Kurvenauftrag(string Name, Term Term, Func<double, double> F)
{
    public string Schluessel { get; } = PlotRechner.Schluessel(Term);
}

/// <summary>T-0829c2: Rechnen für die Graphfläche – ohne Bezug zur Oberfläche, läuft auf jedem Thread. Ergebnisse hängen nur von Term und Bereich ab und werden begrenzt zwischengespeichert;
/// beim Auswählen, Zurückzoomen und Neuaufbau der Seite wird deshalb nichts doppelt gerechnet.</summary>
static class PlotRechner
{
    /// <summary>Gemeinsame Zeit für alle Funktionen und Schnittpunkte eines Ausschnitts.</summary>
    public static TimeSpan Zeit = TimeSpan.FromSeconds(6);
    const int MaxBilder = 240, MaxProben = 130, MaxSchnitte = 600;

    static readonly Speicher<(string, double, double, int), Kurvenbild> Bilder = new(MaxBilder);
    static readonly Speicher<(string, double, double), Kurvenprobe> Proben = new(MaxProben);
    static readonly Speicher<(string, double, double), Untersuchung> Untersucht = new(MaxBilder);
    static readonly Speicher<(string, string, double, double), IReadOnlyList<Stelle>> Schnitte = new(MaxSchnitte);
    static readonly ConditionalWeakTable<Term, string> Schluesseltexte = new();

    public static string Schluessel(Term t) => Schluesseltexte.GetValue(t, x => x.Schluessel);

    /// <summary>Untersuchter Bereich: etwas breiter als der Ausschnitt, damit die Linie am Rand richtig getrennt wird.</summary>
    public static (double Von, double Bis) Bereich(PlotBlick b) { var r = (b.X1 - b.X0) * 0.02; return (b.X0 - r, b.X1 + r); }

    public static Untersuchung? Vorhanden(Term t, PlotBlick b) { var (v, e) = Bereich(b); return Untersucht.Hole((Schluessel(t), v, e)); }
    public static Kurvenbild? Vorhanden(Kurvenauftrag a, PlotBlick b, int n) => Bilder.Hole((a.Schluessel, b.X0, b.X1, n));
    public static IReadOnlyList<Stelle>? Vorhanden(Kurvenauftrag a, Kurvenauftrag c, PlotBlick b) { var (v, e) = Bereich(b); return Schnitte.Hole((a.Schluessel, c.Schluessel, v, e)); }

    static Kurvenprobe Probe(Term t, double von, double bis)
    {
        var k = (Schluessel(t), von, bis); if (Proben.Hole(k) is { } p) return p;
        p = new Kurvenprobe(t, von, bis); Proben.Lege(k, p); return p;
    }

    public static Untersuchung Untersuche(Term t, double von, double bis)
    {
        var k = (Schluessel(t), von, bis); if (Untersucht.Hole(k) is { } u) return u;
        u = FunktionsAnalyse.Voll(Probe(t, von, bis)); Untersucht.Lege(k, u); return u;
    }

    public static IReadOnlyList<Stelle> Schnitt(Kurvenauftrag a, Kurvenauftrag c, double von, double bis)
    {
        var k = (a.Schluessel, c.Schluessel, von, bis); if (Schnitte.Hole(k) is { } s) return s;
        s = FunktionsAnalyse.Schnitt(Probe(a.Term, von, bis), Probe(c.Term, von, bis), out _); Schnitte.Lege(k, s); return s;
    }

    /// <summary>Linie mit <paramref name="n"/> Abschnitten. Mit <paramref name="untersuchen"/> wird an jeder trennenden Stelle links beendet und rechts neu begonnen – dort entsteht keine Verbindungslinie.</summary>
    public static Kurvenbild Bild(Kurvenauftrag a, PlotBlick b, int n, bool untersuchen = true)
    {
        var k = (a.Schluessel, b.X0, b.X1, n); if (Bilder.Hole(k) is { } fertig) return fertig;
        Untersuchung? u = null; if (untersuchen) { var (von, bis) = Bereich(b); u = Untersuche(a.Term, von, bis); }
        var trennt = u?.Stellen.Where(s => s.Trennt).Select(s => s.X).Distinct().Order().ToArray() ?? []; double w = b.X1 - b.X0, eps = Math.Max(1e-9, w * 1e-7);
        var xs = new List<double>(n + trennt.Length * 3 + 1); var ys = new List<double>(xs.Capacity); var t = 0;
        void Nimm(double x, double y) { xs.Add(x); ys.Add(double.IsFinite(y) ? y : double.NaN); }
        void Trennen() { var x = trennt[t++]; Nimm(x - eps, a.F(x - eps)); Nimm(x, double.NaN); Nimm(x + eps, a.F(x + eps)); }
        for (var i = 0; i <= n; i++)
        {
            if (i % 32 == 0) Rechenzeit.Pruefe(); var x = b.X0 + w * i / n; while (t < trennt.Length && trennt[t] < x - eps) Trennen();
            if (t < trennt.Length && Math.Abs(trennt[t] - x) <= eps) { Trennen(); continue; }
            Nimm(x, a.F(x));
        }
        while (t < trennt.Length) Trennen();
        var r = new Kurvenbild(u, [.. xs], [.. ys]); if (untersuchen) Bilder.Lege(k, r); return r;
    }

    /// <summary>Begrenzter Zwischenspeicher: wird er voll, fällt die länger nicht benutzte Hälfte heraus.</summary>
    sealed class Speicher<TK, TV>(int max) where TK : notnull where TV : class
    {
        readonly Dictionary<TK, (TV Wert, long Zuletzt)> _d = []; long _uhr;
        public TV? Hole(TK k) { lock (_d) { if (!_d.TryGetValue(k, out var v)) return null; _d[k] = (v.Wert, ++_uhr); return v.Wert; } }
        public void Lege(TK k, TV v)
        {
            lock (_d)
            {
                _d[k] = (v, ++_uhr); if (_d.Count <= max) return;
                foreach (var alt in _d.OrderBy(x => x.Value.Zuletzt).Take(_d.Count / 2).Select(x => x.Key).ToList()) _d.Remove(alt);
            }
        }
    }
}
