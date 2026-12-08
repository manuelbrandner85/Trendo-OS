namespace Trendo.Core.Spiele.Pixel;

/// <summary>Spielt ein Pixel-Spiel selbst: sucht Tastenfolgen bis zum Ziel und lässt die Figur auch absichtlich verlieren.
/// Alles läuft über <see cref="PixelLauf"/>, der gefundene Weg ist also ein echter Durchlauf. „Kein Weg gefunden“ heißt nicht, dass es keinen gibt.</summary>
public static class PixelBot
{
    /// <summary>Band: eine Tastenzahl je Schritt. Level: so viele Level hat der Bot geschafft.</summary>
    public sealed record Ergebnis(bool Geschafft, byte[] Band, int Level, int Punkte, int Leben);
    sealed class Knoten(PixelLauf s, Knoten? vor, byte taste, int lang) { public readonly PixelLauf S = s; public readonly Knoten? Vor = vor; public readonly byte Taste = taste; public readonly int Lang = lang; public long Wert; }
    const int Takt = 8, MaxSekunden = 300;

    public static Ergebnis Suche(PixelDaten d, int breite = 90, int maxMs = 60_000, CancellationToken ct = default)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var s = new PixelLauf(d); var band = new List<byte>(); var geschafft = 0;
        while (s.Modus == 0)
        {
            var k = EinLevel(s, breite, () => uhr.ElapsedMilliseconds > maxMs, ct);
            if (k is null) return new(false, [.. band], geschafft, s.Punkte, s.Leben);
            var teil = new List<byte[]>();
            for (var n = k; n.Vor is not null; n = n.Vor) teil.Add([.. Enumerable.Repeat(n.Taste, n.Lang)]);
            teil.Reverse(); foreach (var t in teil) band.AddRange(t);
            s = k.S; geschafft++;
        }
        return new(s.Modus == 1, [.. band], s.Modus == 1 ? d.Levels.Length : geschafft, s.Punkte, s.Leben);
    }

    static Knoten? EinLevel(PixelLauf start, int breite, Func<bool> zuSpaet, CancellationToken ct)
    {
        var d = start.D; var ziel = new Ziele(d, start); var lv = start.Lv;
        byte f = d.Spieler[8] >= 0 ? (byte)PixelLauf.B : (byte)0;
        byte[] zuege = d.Ansicht == 0 ? [2, 2 | 16, 16, 1, 1 | 16, 0] : [0, 1, 2, 4, 8, 5, 6, 9, 10];
        var strahl = new List<Knoten> { new(start.Kopie(), null, 0, 0) };
        var gesehen = new HashSet<((int, int, int, int, int), int)>(); // jeden Stand nur einmal je vier Sekunden weiterverfolgen, sonst hängt die Suche an Ecken
        for (var tiefe = 0; tiefe < MaxSekunden * 60 / Takt && strahl.Count > 0; tiefe++)
        {
            ct.ThrowIfCancellationRequested();
            if (zuSpaet()) return null;
            var neu = new Dictionary<(int, int, int, int, int), Knoten>(); Knoten? fertig = null;
            foreach (var k in strahl)
                foreach (var z in zuege)
                {
                    var s = k.S.Kopie(); var t = (byte)(z | f); var n = 0;
                    while (n < Takt) { s.Schritt(t); n++; if (s.Modus != 0 || s.Lv != lv) break; }
                    if (s.Modus == 2) continue;
                    var kn = new Knoten(s, k, t, n);
                    if (s.Modus == 1 || s.Lv != lv) { if (fertig is null || s.Leben > fertig.S.Leben) fertig = kn; continue; }
                    kn.Wert = ziel.Wert(s);
                    var key = d.Ansicht == 2 ? (s.X >> 11, (s.Y >> 8) - s.KY >> 4, s.Leben, s.Punkte, 0) : (s.X >> 10, s.Y >> 10, s.VY >> 8, s.Leben, ziel.Fortschritt(s));
                    if (d.Ansicht != 2 && gesehen.Contains((key, s.T / 240))) continue;
                    if (!neu.TryGetValue(key, out var da) || da.Wert < kn.Wert) neu[key] = kn;
                }
            if (fertig is not null) return fertig;
            var wahl = neu.OrderByDescending(k => k.Value.Wert).Take(breite).ToList();
            if (d.Ansicht != 2) foreach (var k in wahl) gesehen.Add((k.Key, k.Value.S.T / 240));
            strahl = [.. wahl.Select(k => k.Value)];
        }
        return null;
    }

    /// <summary>Was zum Ziel führt: gebrauchte Gegenstände, versperrte Wege, Ziele – mit Wegfeldern über die Karte.</summary>
    sealed class Ziele
    {
        readonly PixelDaten _d; readonly int[] _brauch, _fest; readonly bool[] _ziel, _weg, _punkt; readonly Dictionary<string, int[]> _felder = []; readonly int _summeL;
        public Ziele(PixelDaten d, PixelLauf s)
        {
            _d = d; var n = d.Arten.Length; _brauch = new int[n]; _ziel = new bool[n]; _weg = new bool[n]; _punkt = new bool[n]; _fest = new int[n]; Array.Fill(_fest, -2);
            foreach (var r in d.Regeln)
            {
                var taten = Enumerable.Range(0, (r.Length - 5) / 4).Select(i => r[5 + i * 4]).ToArray();
                var ende = taten.Contains(12) || taten.Contains(13);
                if (ende) { if (r[0] is 1 or 2) _ziel[r[1]] = true; if (r[0] is 3 or 5 or 9) _weg[r[1]] = true; if (r[0] == 4) foreach (var q in d.Regeln) if (q[0] == 1 && Enumerable.Range(0, (q.Length - 5) / 4).Any(i => q[5 + i * 4] == 2)) _punkt[q[1]] = true; }
                var oeffnet = r[0] == 1 && d.Arten[r[1]][4] == 1 && (taten.Contains(0) || taten.Contains(1));
                if (oeffnet && s.Zahl(r[1]) > 0) _fest[r[1]] = r[3];
                if (r[3] >= 0 && (ende || oeffnet && s.Zahl(r[1]) > 0)) _brauch[r[3]] = Math.Max(_brauch[r[3]], r[4]);
            }
            foreach (var o in s.O) if (_weg[o.A]) _summeL += o.L;
        }
        public int Fortschritt(PixelLauf s)
        {
            var p = 0;
            for (var a = 0; a < _brauch.Length; a++) if (_brauch[a] > 0) p += Math.Min(s.Sam[a], _brauch[a]);
            int fest = 0, l = 0;
            foreach (var o in s.O) { if (_fest[o.A] != -2) fest++; if (_weg[o.A]) l += o.L; }
            return p + (200 - fest) * 2 + _summeL - l;
        }
        public long Wert(PixelLauf s)
        {
            long w = s.Leben * 400L + Fortschritt(s) * (_d.Ansicht == 2 ? 1500L : 40_000L) + (_punkt.Any(x => x) ? s.Punkte * 20L : 0);
            if (_d.Ansicht == 2)
            {
                w += s.Punkte;
                int nah = 400; foreach (var o in s.O) if (o.Von == 0 && o.An == 1 && o.Y < s.Y) nah = Math.Min(nah, Math.Abs((o.X >> 8) + _d.Arten[o.A][11] / 2 - (s.X >> 8) - 8));
                return w - nah - Math.Abs((s.X >> 8) - 152) / 8;
            }
            return w - Entfernung(s) * 4L;
        }
        /// <summary>Entfernung in Viertelkacheln zum nächsten sinnvollen Punkt.</summary>
        int Entfernung(PixelLauf s)
        {
            for (var stufe = 0; stufe < 4; stufe++)
            {
                var orte = new List<PixelLauf.Obj>();
                foreach (var o in s.O)
                    if (stufe == 0 ? _brauch[o.A] > s.Sam[o.A] || _punkt[o.A] : stufe == 1 ? _fest[o.A] is var f && (f == -1 || f >= 0 && s.Sam[f] >= _brauch[f]) : stufe == 2 ? _ziel[o.A] || _weg[o.A] : true) orte.Add(o);
                if (orte.Count == 0) continue;
                var e = Feld(s, stufe, orte, out var nah);
                if (e < 100_000) return e + nah;
            }
            return 100_000;
        }
        int Feld(PixelLauf s, int stufe, List<PixelLauf.Obj> orte, out int nah)
        {
            var l = s.Level; int W = l.W, H = l.H; nah = 0;
            static (int, int) Mitte(PixelLauf.Obj o, int[] a, int W, int H) => (Math.Clamp((o.X >> 8) + a[7] + a[9] / 2, 0, W * 16 - 1) >> 4, Math.Clamp((o.Y >> 8) + a[8] + a[10] - 2, 0, H * 16 - 1) >> 4);
            var schl = stufe + ":" + string.Join(",", orte.Select(o => Mitte(o, _d.Arten[o.A], W, H)).Select(p => p.Item1 + p.Item2 * W)) + "|" + s.O.Count(o => _d.Arten[o.A][4] == 1);
            if (!_felder.TryGetValue(schl, out var f))
            {
                if (_felder.Count > 3000) _felder.Clear();
                f = new int[W * H]; Array.Fill(f, 100_000);
                var zu = new bool[W * H]; foreach (var o in s.O) if (_d.Arten[o.A][4] == 1) { var (x, y) = Mitte(o, _d.Arten[o.A], W, H); zu[y * W + x] = true; }
                var q = new PriorityQueue<int, int>();
                foreach (var o in orte) { var (x, y) = Mitte(o, _d.Arten[o.A], W, H); f[y * W + x] = 0; q.Enqueue(y * W + x, 0); }
                while (q.TryDequeue(out var p, out var e))
                {
                    if (e > f[p]) continue;
                    for (var r = 0; r < 4; r++)
                    {
                        int x = p % W + (r == 0 ? 1 : r == 1 ? -1 : 0), y = p / W + (r == 2 ? 1 : r == 3 ? -1 : 0);
                        if (x < 0 || y < 0 || x >= W || y >= H) continue;
                        var n = y * W + x; var k = _d.Kacheln[l.Boden[n]][1];
                        if (k == 1 || zu[n]) continue;
                        var kosten = e + 16 + (k == 3 ? 120 : 0) + (_d.Ansicht == 0 && y == H - 1 ? 60 : 0);
                        if (kosten < f[n]) { f[n] = kosten; q.Enqueue(n, kosten); }
                    }
                }
                _felder[schl] = f;
            }
            int px = Math.Clamp((s.X >> 8) + _d.Spieler[14] / 2, 0, W * 16 - 1), py = Math.Clamp((s.Y >> 8) + _d.Spieler[15] - 4, 0, H * 16 - 1), hier = f[(py >> 4) * W + (px >> 4)];
            // Innerhalb der Kachel: wie weit noch bis zum besseren Nachbarn?
            int bx = px >> 4, by = py >> 4, best = hier, dx = 0, dy = 0;
            for (var r = 0; r < 4; r++)
            {
                int x = bx + (r == 0 ? 1 : r == 1 ? -1 : 0), y = by + (r == 2 ? 1 : r == 3 ? -1 : 0);
                if (x >= 0 && y >= 0 && x < W && y < H && f[y * W + x] < best) { best = f[y * W + x]; dx = x - bx; dy = y - by; }
            }
            nah = dx > 0 ? 8 - (px & 15) : dx < 0 ? (px & 15) - 8 : dy > 0 ? 8 - (py & 15) : dy < 0 ? (py & 15) - 8 : 0;
            return hier;
        }
    }

    /// <summary>Spielt ohne Plan, bis die Leben weg sind. null, wenn das in fünf Minuten Spielzeit nicht gelingt.</summary>
    public static byte[]? Niederlage(PixelDaten d)
    {
        foreach (var art in new[] { 2, 0, 1, 8, -1 })
        {
            var s = new PixelLauf(d); var band = new List<byte>(); var z = 99;
            for (var t = 0; t < MaxSekunden * 60 && s.Modus == 0; t++)
            {
                if (art < 0 && t % 20 == 0) z = (z * 1103515245 + 12345) & 0x7fffffff;
                var e = (byte)(art < 0 ? 1 << (z >> 16) % 4 : art); s.Schritt(e); band.Add(e);
            }
            if (s.Modus == 2) return [.. band];
        }
        return null;
    }
}
