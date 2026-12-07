namespace Trendo.Core.DreiD;

/// <summary>Ein Bild im Speicher: RGB mit 8 Bit.</summary>
public sealed record RgbBild(int B, int H, byte[] Px);

/// <summary>T-0824b: Material aus einem eigenen Foto. Entzerren (vier Ecken), Licht ausgleichen, nahtlos machen (Schnitt mit dem kleinsten Fehler nach
/// Efros und Freeman 2001, eigene Umsetzung) und Karten schätzen. Höhe und Rauheit sind aus der Helligkeit geschätzt, nicht gemessen.</summary>
public static class MaterialFoto
{
    public const string Hinweis = "Höhe, Normalen und Rauheit sind aus der Helligkeit des Fotos geschätzt, nicht gemessen.";

    /// <summary>Projektive Abbildung vom Einheitsquadrat auf vier Punkte im Uhrzeigersinn (nach Heckbert 1989).</summary>
    public static double[] Homographie(IReadOnlyList<(double X, double Y)> p)
    {
        for (var i = 0; i < 4; i++) { var (a, b, c) = (p[i], p[(i + 1) % 4], p[(i + 2) % 4]); if ((b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X) <= 1e-6) throw new ArgumentException("Die vier Ecken müssen im Uhrzeigersinn liegen und eine Fläche aufspannen."); }
        double dx1 = p[1].X - p[2].X, dx2 = p[3].X - p[2].X, sx = p[0].X - p[1].X + p[2].X - p[3].X, dy1 = p[1].Y - p[2].Y, dy2 = p[3].Y - p[2].Y, sy = p[0].Y - p[1].Y + p[2].Y - p[3].Y, det = dx1 * dy2 - dx2 * dy1, g = (sx * dy2 - dx2 * sy) / det, h = (dx1 * sy - sx * dy1) / det;
        return [p[1].X - p[0].X + g * p[1].X, p[3].X - p[0].X + h * p[3].X, p[0].X, p[1].Y - p[0].Y + g * p[1].Y, p[3].Y - p[0].Y + h * p[3].Y, p[0].Y, g, h];
    }
    public static (double X, double Y) Abbilden(double[] m, double u, double v) { var w = m[6] * u + m[7] * v + 1; return ((m[0] * u + m[1] * v + m[2]) / w, (m[3] * u + m[4] * v + m[5]) / w); }

    public static MatKarten Rechnen(RgbBild bild, MatProjekt p, int px = 0, CancellationToken ct = default)
    {
        int n = px > 0 ? px : p.Px, o = n / 5, g = n + o; var f = p.Foto; var lin = new float[3][]; for (var c = 0; c < 3; c++) lin[c] = new float[g * g];
        var m = Homographie([.. f.Ecken.Select(e => (e.X * (bild.B - 1), e.Y * (bild.H - 1)))]); var tab = new float[256]; for (var i = 0; i < 256; i++) tab[i] = MaterialKern.ZuLinear(i / 255f);
        double fl = 0; for (var i = 0; i < 4; i++) fl += f.Ecken[i].X * f.Ecken[(i + 1) % 4].Y - f.Ecken[(i + 1) % 4].X * f.Ecken[i].Y;
        var fein = Math.Clamp((int)Math.Round(Math.Sqrt(Math.Abs(fl / 2) * bild.B * bild.H) / g), 1, 4); // große Fotos werden beim Verkleinern gemittelt
        Parallel.For(0, g, new ParallelOptions { CancellationToken = ct }, y =>
        {
            for (var x = 0; x < g; x++)
                for (var s = 0; s < fein * fein; s++)
                {
                    var (qx, qy) = Abbilden(m, (x + (s % fein + .5) / fein) / g, (y + (s / fein + .5) / fein) / g); qx = Math.Clamp(qx, 0, bild.B - 1); qy = Math.Clamp(qy, 0, bild.H - 1);
                    int x0 = (int)qx, y0 = (int)qy, x1 = Math.Min(x0 + 1, bild.B - 1), y1 = Math.Min(y0 + 1, bild.H - 1); float tx = (float)(qx - x0), ty = (float)(qy - y0);
                    for (var c = 0; c < 3; c++) { float L(int xx, int yy) => tab[bild.Px[(yy * bild.B + xx) * 3 + c]]; lin[c][y * g + x] += ((L(x0, y0) * (1 - tx) + L(x1, y0) * tx) * (1 - ty) + (L(x0, y1) * (1 - tx) + L(x1, y1) * tx) * ty) / (fein * fein); }
                }
        });
        LichtAusgleich(lin, g, (float)f.Licht); ct.ThrowIfCancellationRequested();
        var q = Nahtlos(lin, n, o); ct.ThrowIfCancellationRequested();
        var k = new MatKarten(n) { Cm = p.Cm }; var hell = new float[n * n]; double sum = 0, qu = 0; for (var i = 0; i < n * n; i++) { hell[i] = MathF.Pow(Math.Clamp(Lum(q, i), 0, 1), 1 / 2.2f); sum += hell[i]; qu += hell[i] * hell[i]; }
        var grob = Weich(hell, n, n, Math.Max(2, n / 12), true); var mittel = Weich(hell, n, n, Math.Max(1, n / 256), true); var streu = MathF.Max(.02f, (float)Math.Sqrt(Math.Max(0, qu / hell.Length - sum / hell.Length * (sum / hell.Length))));
        for (var i = 0; i < n * n; i++)
        {
            // mittlere Strukturen zählen mehr als Pixelrauschen; große Flächen (Farbunterschiede) zählen nicht als Höhe
            var h = Math.Clamp((.75f * (mittel[i] - grob[i]) + .25f * (hell[i] - mittel[i])) / streu * .25f, -.5f, .5f) * (f.Hell ? 1 : -1); k.Hoehe[i] = h * (float)f.Relief;
            float max = MathF.Max(1e-4f, MathF.Max(q[0][i], MathF.Max(q[1][i], q[2][i]))), z = Math.Clamp(max, f.Metall ? .5f : .013f, f.Metall ? 1f : .871f) / max; for (var c = 0; c < 3; c++) k.Farbe[i * 3 + c] = (byte)(MaterialKern.ZuSrgb(q[c][i] * z) * 255 + .5f);
            k.Rauheit[i] = (byte)(Math.Clamp((float)f.Rauheit - h * .22f, .02f, 1) * 255 + .5f); k.Metall[i] = f.Metall ? (byte)255 : (byte)0;
        }
        var flach = f.Relief <= 0; MaterialRechner.Normieren(k); if (!flach) k.ReliefMm = Math.Min(k.ReliefMm, f.Relief); MaterialRechner.NormalAusHoehe(k, ct); MaterialRechner.AoAusHoehe(k, ct); k.Hinweise.Add(Hinweis); return k;
    }
    static float Lum(float[][] a, int i) => .2126f * a[0][i] + .7152f * a[1][i] + .0722f * a[2][i];

    /// <summary>Weiche Helligkeitsverläufe (Schatten, Randabdunklung) herausteilen, der Mittelwert bleibt.</summary>
    static void LichtAusgleich(float[][] lin, int g, float staerke)
    {
        if (staerke <= 0) return; var l = new float[g * g]; double sum = 0; for (var i = 0; i < l.Length; i++) sum += l[i] = Lum(lin, i);
        var m = (float)(sum / l.Length); var w = Weich(l, g, g, g / 7, false);
        for (var i = 0; i < l.Length; i++) { var f = MathF.Pow(Math.Clamp(m / MathF.Max(w[i], .004f), .2f, 5f), staerke); for (var c = 0; c < 3; c++) lin[c][i] *= f; }
    }

    /// <summary>Dreifacher Kastenfilter, fast eine Gauß-Glocke. rund = über den Kachelrand, sonst wird am Rand nur über vorhandene Punkte gemittelt.</summary>
    static float[] Weich(float[] a, int w, int h, int r, bool rund)
    {
        var q = (float[])a.Clone(); var z = new float[a.Length]; r = Math.Min(r, Math.Min(w, h) / 2 - 1); if (r < 1) return q;
        for (var d = 0; d < 3; d++) { Zug(q, z, w, h, 1, w); Zug(z, q, h, w, w, 1); }
        return q;
        void Zug(float[] von, float[] nach, int laenge, int zeilen, int schritt, int zeile) => Parallel.For(0, zeilen, y =>
        {
            var b = y * zeile; double s = 0; var n = 0; int I(int x) => b + (rund ? (x % laenge + laenge) % laenge : x) * schritt; bool Da(int x) => rund || x >= 0 && x < laenge;
            for (var x = -r; x <= r; x++) if (Da(x)) { s += von[I(x)]; n++; }
            for (var x = 0; x < laenge; x++) { nach[b + x * schritt] = (float)(s / n); if (Da(x - r)) { s -= von[I(x - r)]; n--; } if (Da(x + r + 1)) { s += von[I(x + r + 1)]; n++; } }
        });
    }

    /// <summary>Aus (n + o) × (n + o) eine Kachel n × n: Der überstehende Streifen liegt über dem Anfang und wird entlang des unauffälligsten Wegs geschnitten.</summary>
    static float[][] Nahtlos(float[][] q, int n, int o)
    {
        var g = n + o; float[][] a = [new float[n * g], new float[n * g], new float[n * g]], r = [new float[n * n], new float[n * n], new float[n * n]];
        var weg = Weg(g, o, false, (z, s) => Abstand(q, z * g + s, z * g + n + s));
        Parallel.For(0, g, y => { for (var x = 0; x < n; x++) { var t = x < o ? Blende(x, weg[y], o) : 1; for (var c = 0; c < 3; c++) a[c][y * n + x] = t >= 1 ? q[c][y * g + x] : q[c][y * g + x] * t + q[c][y * g + n + x] * (1 - t); } });
        var weg2 = Weg(n, o, true, (z, s) => Abstand(a, s * n + z, (n + s) * n + z));
        Parallel.For(0, n, y => { for (var x = 0; x < n; x++) { var t = y < o ? Blende(y, weg2[x], o) : 1; for (var c = 0; c < 3; c++) r[c][y * n + x] = t >= 1 ? a[c][y * n + x] : a[c][y * n + x] * t + a[c][(n + y) * n + x] * (1 - t); } });
        return r;
    }
    static float Abstand(float[][] a, int i, int j) { float s = 0; for (var c = 0; c < 3; c++) { var d = a[c][i] - a[c][j]; s += d * d; } return s; }
    static float Blende(int x, int schnitt, int o) { var w = Math.Min(Math.Max(2, o / 24), Math.Min(schnitt, o - 1 - schnitt)); return w <= 0 ? x >= schnitt ? 1 : 0 : Math.Clamp((x - schnitt + w) / (2f * w), 0, 1); }

    static int[] Weg(int zeilen, int o, bool rund, Func<int, int, float> kosten)
    {
        const float Nie = 1e30f; var rand = Math.Max(3, o / 12); var summe = new float[zeilen, o]; var k = new float[zeilen, o]; Parallel.For(0, zeilen, z => { for (var s = rand; s < o - rand; s++) k[z, s] = kosten(z, s); });
        var erst = Lauf(-1); return rund ? Lauf(erst[zeilen / 2]) : erst; // beim zweiten Schnitt müssen Anfang und Ende zusammenpassen
        int[] Lauf(int fest)
        {
            for (var z = 0; z < zeilen; z++)
                for (var s = 0; s < o; s++)
                {
                    if (s < rand || s >= o - rand || fest >= 0 && Math.Abs(s - fest) > Math.Min(z, zeilen - 1 - z)) { summe[z, s] = Nie; continue; }
                    var vor = z == 0 ? 0 : Math.Min(summe[z - 1, s], Math.Min(summe[z - 1, s - 1], summe[z - 1, s + 1])); summe[z, s] = vor >= Nie ? Nie : vor + k[z, s];
                }
            var w = new int[zeilen]; var b = fest >= 0 ? fest : rand; if (fest < 0) for (var s = rand; s < o - rand; s++) if (summe[zeilen - 1, s] < summe[zeilen - 1, b]) b = s;
            for (var z = zeilen - 1; ; z--) { w[z] = b; if (z == 0) return w; var c = b; if (summe[z - 1, b - 1] < summe[z - 1, c]) c = b - 1; if (summe[z - 1, b + 1] < summe[z - 1, c]) c = b + 1; b = c; }
        }
    }
}
