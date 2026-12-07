namespace Trendo.Core.DreiD;

/// <summary>T-0824b: kachelbares Rauschen. Alle Gitter laufen modulo der Periode, darum passen linke und rechte sowie obere und untere Kante ohne Naht aneinander.
/// Verfahren: Gradientenrauschen nach Perlin (2002, „Improving Noise“) und Zellrauschen nach Worley (1996), eigene Umsetzung.</summary>
public static class Rauschen
{
    public static uint Hash(int x, int y, int saat)
    {
        unchecked { var h = (uint)x * 0x8DA6B343u ^ (uint)y * 0xD8163841u ^ (uint)saat * 0xCB1AB31Fu; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; return h ^ (h >> 15); }
    }
    /// <summary>Zufallszahl 0 … 1 je Gitterzelle.</summary>
    public static float Zelle(int x, int y, int saat) => Hash(x, y, saat) * (1f / 4294967296f);
    static int Mod(int a, int n) { var r = a % n; return r < 0 ? r + n : r; }
    static float Grad(uint h, float x, float y) => (h & 7) switch { 0 => x + y, 1 => x - y, 2 => -x + y, 3 => -x - y, 4 => 1.4142f * x, 5 => -1.4142f * x, 6 => 1.4142f * y, _ => -1.4142f * y };

    /// <summary>Gradientenrauschen, etwa −1 … 1. x und y in Gitterzellen, Periode px × py Zellen.</summary>
    public static float Perlin(float x, float y, int px, int py, int saat)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = x - xi, fy = y - yi;
        int x0 = Mod(xi, px), x1 = Mod(xi + 1, px), y0 = Mod(yi, py), y1 = Mod(yi + 1, py);
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
        float a = Grad(Hash(x0, y0, saat), fx, fy), b = Grad(Hash(x1, y0, saat), fx - 1, fy), c = Grad(Hash(x0, y1, saat), fx, fy - 1), d = Grad(Hash(x1, y1, saat), fx - 1, fy - 1);
        var o = a + u * (b - a); return o + v * (c + u * (d - c) - o);
    }

    /// <summary>Mehrere Oktaven. u und v 0 … 1 über die Kachel, fx und fy = Zellen der gröbsten Oktave (ganze Zahlen).</summary>
    public static float Fbm(float u, float v, int fx, int fy, int oktaven, int saat, float abfall = .5f)
    {
        float s = 0, a = 1, n = 0;
        for (var i = 0; i < oktaven; i++) { s += a * Perlin(u * fx, v * fy, fx, fy, saat + i * 101); n += a; a *= abfall; fx *= 2; fy *= 2; }
        return s / n;
    }

    /// <summary>Zellrauschen: Abstand zum nächsten und zweitnächsten Punkt (in Zellen) und Kennzahl der Zelle (0 … 1).</summary>
    public static (float F1, float F2, float Id) Worley(float x, float y, int px, int py, int saat)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float f1 = 9, f2 = 9, id = 0;
        for (var j = -1; j <= 1; j++)
            for (var i = -1; i <= 1; i++)
            {
                int cx = Mod(xi + i, px), cy = Mod(yi + j, py); var h = Hash(cx, cy, saat);
                float dx = xi + i + (h & 0xFFFF) / 65536f - x, dy = yi + j + (h >> 16) / 65536f - y, q = dx * dx + dy * dy;
                if (q < f1) { f2 = f1; f1 = q; id = Zelle(cx, cy, saat + 7); } else if (q < f2) f2 = q;
            }
        return (MathF.Sqrt(f1), MathF.Sqrt(f2), id);
    }
}
