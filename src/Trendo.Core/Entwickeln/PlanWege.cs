using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.Core.Entwickeln;

/// <summary>T-0825k: Verbindungen mit Pfeilspitze für Server-Plan und Gesprächsplan. Eine Linie läuft nie durch einen fremden Kasten, sondern um ihn herum.
/// Nur wenn Kästen übereinander liegen oder der Plan riesig ist, bleibt es bei der geraden Linie.</summary>
public static class PlanWege
{
    const double Luft = 7, Ecke = 15; const int MaxSchritte = 1500;
    public static void Zeichne(List<Prim> p, IReadOnlyList<(double X, double Y, double B, double H)> k, IEnumerable<(int Von, int Nach, bool Strich)> l, string farbe = "#8C929B")
    {
        var rest = MaxSchritte;
        foreach (var (von, nach, strich) in l)
        {
            if (von == nach) continue; var w = Weg(k, von, nach, ref rest); w[0] = Rand(k[von], w[1]); w[^1] = Rand(k[nach], w[^2]); for (var i = 1; i < w.Count; i++) p.Add(new PLine(w[i - 1].X, w[i - 1].Y, w[i].X, w[i].Y, farbe, 1.6, strich));
            var (e, s) = (w[^1], w[^2]); var r = Math.Atan2(e.Y - s.Y, e.X - s.X); foreach (var v in new[] { 0.45, -0.45 }) p.Add(new PLine(e.X, e.Y, e.X - 11 * Math.Cos(r + v), e.Y - 11 * Math.Sin(r + v), farbe, 1.8));
        }
    }
    static (double X, double Y) Mitte((double X, double Y, double B, double H) k) => (k.X + k.B / 2, k.Y + k.H / 2);
    static (double X, double Y) Rand((double X, double Y, double B, double H) k, (double X, double Y) t) { var (vx, vy) = Mitte(k); double dx = t.X - vx, dy = t.Y - vy; if (dx == 0 && dy == 0) return (vx, vy); var s = Math.Min(dx == 0 ? double.MaxValue : k.B / 2 / Math.Abs(dx), dy == 0 ? double.MaxValue : k.H / 2 / Math.Abs(dy)); return (vx + dx * s, vy + dy * s); }
    /// <summary>Schneidet die Strecke den Kasten, samt etwas Luft?</summary>
    public static bool Trifft((double X, double Y) a, (double X, double Y) b, (double X, double Y, double B, double H) k, double luft = Luft)
    {
        double von = 0, bis = 1; bool Achse(double s, double d, double min, double max) { if (Math.Abs(d) < 1e-9) return s > min && s < max; var (t, u) = ((min - s) / d, (max - s) / d); if (t > u) (t, u) = (u, t); von = Math.Max(von, t); bis = Math.Min(bis, u); return von < bis; }
        return Achse(a.X, b.X - a.X, k.X - luft, k.X + k.B + luft) && Achse(a.Y, b.Y - a.Y, k.Y - luft, k.Y + k.H + luft);
    }
    /// <summary>Kürzester Weg über die Ecken der Kästen (A*). Anfang und Ende sind die Mitten der beiden Kästen.</summary>
    static List<(double X, double Y)> Weg(IReadOnlyList<(double X, double Y, double B, double H)> k, int von, int nach, ref int rest)
    {
        var (a, z) = (Mitte(k[von]), Mitte(k[nach])); bool Frei((double, double) s, (double, double) e, bool ersteRaus, bool letzteRein) { for (var i = 0; i < k.Count; i++) if (!(i == von && ersteRaus) && !(i == nach && letzteRein) && Trifft(s, e, k[i])) return false; return true; }
        if (Frei(a, z, true, true)) return [a, z];
        List<(double X, double Y)> n = [a, z, .. k.SelectMany(q => new[] { (q.X - Ecke, q.Y - Ecke), (q.X + q.B + Ecke, q.Y - Ecke), (q.X - Ecke, q.Y + q.H + Ecke), (q.X + q.B + Ecke, q.Y + q.H + Ecke) })];
        static double D((double X, double Y) s, (double X, double Y) e) => Math.Sqrt((s.X - e.X) * (s.X - e.X) + (s.Y - e.Y) * (s.Y - e.Y)); var g = new double[n.Count]; Array.Fill(g, double.MaxValue); var vor = new int[n.Count]; var fertig = new bool[n.Count]; g[0] = 0; var offen = new PriorityQueue<int, double>(); offen.Enqueue(0, 0);
        while (offen.TryDequeue(out var i, out _))
        {
            if (fertig[i]) continue; if (i == 1) { List<(double X, double Y)> w = [z]; for (var j = vor[1]; ; j = vor[j]) { w.Insert(0, n[j]); if (j == 0) return w; } }
            fertig[i] = true; if (rest-- <= 0) break;
            for (var j = 1; j < n.Count; j++) if (!fertig[j] && g[i] + D(n[i], n[j]) + 12 is var neu && neu < g[j] && Frei(n[i], n[j], i == 0, j == 1)) { g[j] = neu; vor[j] = i; offen.Enqueue(j, neu + D(n[j], z)); }
        }
        return [a, z];
    }
}
