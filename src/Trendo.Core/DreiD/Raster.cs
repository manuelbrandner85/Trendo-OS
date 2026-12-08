using System.Numerics;

namespace Trendo.Core.DreiD;

/// <summary>Farbbild für den eingebauten Zeichner, sRGB mit Deckung, mit verkleinerten Stufen gegen Flimmern.</summary>
public sealed class Textur
{
    readonly List<(int W, int H, byte[] Px)> _stufen = [];
    public int W => _stufen[0].W; public int H => _stufen[0].H; public int Stufen => _stufen.Count; public byte[] Rohbild => _stufen[0].Px;
    public Textur(int w, int h, byte[] rgba)
    {
        if (w < 1 || h < 1 || rgba.Length < (long)w * h * 4) throw new ArgumentException("Das Bild ist unvollständig."); _stufen.Add((w, h, rgba));
        while (w > 1 || h > 1)
        {
            int W = Math.Max(1, w / 2), H = Math.Max(1, h / 2); var q = _stufen[^1].Px; var z = new byte[W * H * 4];
            for (var y = 0; y < H; y++) for (var x = 0; x < W; x++) for (var c = 0; c < 4; c++)
            { int x0 = Math.Min(w - 1, x * 2), x1 = Math.Min(w - 1, x0 + 1), y0 = Math.Min(h - 1, y * 2), y1 = Math.Min(h - 1, y0 + 1); z[(y * W + x) * 4 + c] = (byte)((q[(y0 * w + x0) * 4 + c] + q[(y0 * w + x1) * 4 + c] + q[(y1 * w + x0) * 4 + c] + q[(y1 * w + x1) * 4 + c] + 2) / 4); }
            _stufen.Add((W, H, z)); (w, h) = (W, H);
        }
    }
    public static readonly float[] Linear = [.. Enumerable.Range(0, 256).Select(i => { var v = i / 255f; return v <= .04045f ? v / 12.92f : MathF.Pow((v + .055f) / 1.055f, 2.4f); })];
    /// <summary>Linearer Farbwert, bilinear, gekachelt.</summary>
    public Vector4 Lesen(float u, float v, int stufe)
    {
        var (w, h, p) = _stufen[Math.Clamp(stufe, 0, _stufen.Count - 1)]; if (!float.IsFinite(u) || !float.IsFinite(v)) return Vector4.One; u = (u - MathF.Floor(u)) * w - .5f; v = (v - MathF.Floor(v)) * h - .5f;
        int x = (int)MathF.Floor(u), y = (int)MathF.Floor(v); float fx = u - x, fy = v - y; int x0 = ((x % w) + w) % w, x1 = (x0 + 1) % w, y0 = ((y % h) + h) % h, y1 = (y0 + 1) % h;
        Vector4 L(int X, int Y) { var i = (Y * w + X) * 4; return new(Linear[p[i]], Linear[p[i + 1]], Linear[p[i + 2]], p[i + 3] / 255f); }
        return Vector4.Lerp(Vector4.Lerp(L(x0, y0), L(x1, y0), fx), Vector4.Lerp(L(x0, y1), L(x1, y1), fx), fy);
    }
}

/// <summary>Oberfläche im eingebauten Zeichner. Farbe linear, Deckung unter 1 wird als dünne Scheibe überblendet.</summary>
public sealed record Anstrich(Vector3 Farbe, Textur? Bild = null, float Schnitt = 0, float Rau = .7f, float Metall = 0, Vector3 Leuchten = default, float Deckung = 1);

/// <summary>Dreiecksnetz in Metern, Y oben.</summary>
public sealed class Netz3
{
    public required Vector3[] P { get; set; } public required Vector3[] N { get; set; } public Vector2[]? Uv { get; init; } public required int[] I { get; init; } public required Anstrich A { get; set; } public string Name { get; init; } = ""; public bool Schatten { get; init; } = true;
}

/// <summary>Lampe im Raum. <paramref name="Raum"/> begrenzt das Licht auf ein Zimmer (0 = überall).</summary>
public sealed record Lampe3(Vector3 Ort, Vector3 Licht, int Raum = 0);

public sealed class Licht3
{
    /// <summary>Richtung zur Sonne; Länge 0 heißt keine Sonne.</summary>
    public Vector3 ZurSonne { get; init; } = Vector3.Normalize(new(-.45f, .8f, .6f)); public Vector3 Sonne { get; init; } = new(2.6f, 2.5f, 2.35f); public Vector3 Himmel { get; init; } = new(.62f, .68f, .78f); public Vector3 Boden { get; init; } = new(.32f, .29f, .26f);
    public Vector3 Oben { get; init; } = new(.21f, .22f, .235f); public Vector3 Horizont { get; init; } = new(.21f, .22f, .235f); public float Belichtung { get; set; } = .62f; public List<Lampe3> Lampen { get; init; } = []; public Func<Vector3, int>? Raum { get; init; }
    /// <summary>Anteil des Himmelslichts an einem Punkt (innen weniger als draußen).</summary>
    public Func<Vector3, float>? HimmelAnteil { get; init; }
}

public sealed record Kamera3(Vector3 Ort, Vector3 Ziel, float WinkelHoch)
{
    public Matrix4x4 Blick => Matrix4x4.CreateLookAt(Ort, Ziel, MathF.Abs(Vector3.Normalize(Ziel - Ort).Y) > .999f ? Vector3.UnitZ : Vector3.UnitY);
    /// <summary>Punkt im Bild (x, y, Tiefe); Tiefe ≤ 0 liegt hinter der Kamera.</summary>
    public Vector3 Bildpunkt(Vector3 p, int w, int h) { var v = Vector3.Transform(p, Blick); var f = h / 2f / MathF.Tan(WinkelHoch / 2); var z = -v.Z; return z < 1e-4f ? new(0, 0, z) : new(w / 2f + v.X * f / z, h / 2f - v.Y * f / z, z); }
    /// <summary>Strahl durch einen Bildpunkt.</summary>
    public Vector3 Strahl(float x, float y, int w, int h) { var f = h / 2f / MathF.Tan(WinkelHoch / 2); Matrix4x4.Invert(Blick, out var i); return Vector3.Normalize(Vector3.TransformNormal(new((x - w / 2f) / f, (h / 2f - y) / f, -1), i)); }
}

/// <summary>T-0824b: eingebaute Ansicht ohne Grafikkarte: Tiefenpuffer, Texturen, Sonne mit Schattenkarte, Lampen, filmische Tonkurve. Eine Vorschau, kein fotoreales Bild; das rechnet Blender.</summary>
public static class Raster
{
    const float Nah = .03f;
    struct Ecke { public float X, Y, Iz; public Vector3 P, N; public Vector2 T; }
    struct Dreieck { public Ecke A, B, C; public int Netz; public float X0, Y0, X1, Y1; public int Stufe; }

    /// <summary>Schattenkarte der Sonne; lässt sich für eine stehende Szene wiederverwenden.</summary>
    public sealed class Schattenkarte { internal float[] Z = []; internal int K; internal Matrix4x4 M; internal float Korn; internal Vector3 L; }

    public static Schattenkarte? Schatten(IReadOnlyList<Netz3> netze, Vector3 zurSonne, int kante = 1536)
    {
        if (zurSonne.LengthSquared() < .5f) return null; Vector3 lo = new(1e9f), hi = new(-1e9f); foreach (var n in netze) if (n.Schatten) foreach (var p in n.P) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
        if (lo.X > hi.X) return null; var m = (lo + hi) / 2; var r = Math.Max(.1f, (hi - lo).Length() / 2) * 1.02f; var L = Vector3.Normalize(zurSonne); var blick = Matrix4x4.CreateLookAt(m + L * r * 2, m, MathF.Abs(L.Y) > .98f ? Vector3.UnitZ : Vector3.UnitY);
        var s = new Schattenkarte { K = kante, Z = new float[kante * kante], M = blick * Matrix4x4.CreateScale(kante / (2 * r), -kante / (2 * r), -1) * Matrix4x4.CreateTranslation(kante / 2f, kante / 2f, 0), Korn = 2 * r / kante, L = L }; Array.Fill(s.Z, float.MaxValue);
        var dr = new List<(Vector3 A, Vector3 B, Vector3 C)>(); foreach (var n in netze) if (n.Schatten && n.A.Deckung >= 1) for (var i = 0; i + 2 < n.I.Length; i += 3) dr.Add((Vector3.Transform(n.P[n.I[i]], s.M), Vector3.Transform(n.P[n.I[i + 1]], s.M), Vector3.Transform(n.P[n.I[i + 2]], s.M)));
        const int B = 32; Parallel.For(0, B, b =>
        {
            int ya = kante * b / B, yb = kante * (b + 1) / B; foreach (var (a, bb, c) in dr)
            {
                int y0 = Math.Max(ya, (int)MathF.Ceiling(Math.Min(a.Y, Math.Min(bb.Y, c.Y)) - .5f)), y1 = Math.Min(yb - 1, (int)MathF.Floor(Math.Max(a.Y, Math.Max(bb.Y, c.Y)) - .5f)); if (y0 > y1) continue; var f = (bb.X - a.X) * (c.Y - a.Y) - (bb.Y - a.Y) * (c.X - a.X); if (MathF.Abs(f) < 1e-9f) continue;
                int x0 = Math.Max(0, (int)MathF.Ceiling(Math.Min(a.X, Math.Min(bb.X, c.X)) - .5f)), x1 = Math.Min(kante - 1, (int)MathF.Floor(Math.Max(a.X, Math.Max(bb.X, c.X)) - .5f));
                for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++)
                { float px = x + .5f - a.X, py = y + .5f - a.Y, u = (px * (c.Y - a.Y) - py * (c.X - a.X)) / f, v = ((bb.X - a.X) * py - (bb.Y - a.Y) * px) / f; if (u < 0 || v < 0 || u + v > 1) continue; var z = a.Z + u * (bb.Z - a.Z) + v * (c.Z - a.Z); ref var q = ref s.Z[y * kante + x]; if (z < q) q = z; }
            }
        });
        return s;
    }

    static float Frei(Schattenkarte s, Vector3 p, Vector3 n)
    {
        var q = Vector3.Transform(p + n * s.Korn * 1.6f, s.M); float x = q.X - .5f, y = q.Y - .5f, z = q.Z - s.Korn * 1.2f - .002f; int X = (int)MathF.Floor(x), Y = (int)MathF.Floor(y); if (X < 1 || Y < 1 || X >= s.K - 2 || Y >= s.K - 2) return 1; float fx = x - X, fy = y - Y, su = 0;
        for (var j = -1; j <= 2; j++) for (var i = -1; i <= 2; i++) { var w = (i == -1 ? 1 - fx : i == 2 ? fx : 1) * (j == -1 ? 1 - fy : j == 2 ? fy : 1); if (z <= s.Z[(Y + j) * s.K + X + i]) su += w; }
        return su / 9;
    }

    public static float Ton(float x) { x = Math.Max(0, x); x = x * (2.51f * x + .03f) / (x * (2.43f * x + .59f) + .14f); x = Math.Clamp(x, 0, 1); return x <= .0031308f ? 12.92f * x : 1.055f * MathF.Pow(x, 1 / 2.4f) - .055f; }

    /// <summary>Zeichnet die Szene. Ergebnis RGB, 8 Bit. <paramref name="tiefe"/> bekommt auf Wunsch den Abstand je Bildpunkt.</summary>
    public static byte[] Zeichnen(IReadOnlyList<Netz3> netze, Kamera3 k, Licht3 l, int w, int h, Schattenkarte? schatten = null, float[]? tiefe = null)
    {
        if (w is < 8 or > 8192 || h is < 8 or > 8192) throw new ArgumentException("Die Bildgröße ist ungültig.");
        var blick = k.Blick; var f = h / 2f / MathF.Tan(k.WinkelHoch / 2); var listen = new List<Dreieck>[netze.Count];
        Parallel.For(0, netze.Count, m =>
        {
            var n = netze[m]; var aus = new List<Dreieck>(n.I.Length / 6); var v = new Vector3[n.P.Length]; for (var i = 0; i < v.Length; i++) v[i] = Vector3.Transform(n.P[i], blick); Span<Ecke> poly = stackalloc Ecke[4];
            for (var i = 0; i + 2 < n.I.Length; i += 3)
            {
                int a = n.I[i], b = n.I[i + 1], c = n.I[i + 2]; if (-v[a].Z < Nah && -v[b].Z < Nah && -v[c].Z < Nah) continue; var cnt = 0;
                for (var e = 0; e < 3; e++)
                {
                    int p = e == 0 ? a : e == 1 ? b : c, q = e == 0 ? b : e == 1 ? c : a; float zp = -v[p].Z, zq = -v[q].Z; if (zp >= Nah) poly[cnt++] = Bau(n, v[p], n.P[p], n.N[p], n.Uv is null ? default : n.Uv[p]);
                    if (zp >= Nah != zq >= Nah) { var t = (Nah - zp) / (zq - zp); poly[cnt++] = Bau(n, Vector3.Lerp(v[p], v[q], t), Vector3.Lerp(n.P[p], n.P[q], t), Vector3.Lerp(n.N[p], n.N[q], t), n.Uv is null ? default : Vector2.Lerp(n.Uv[p], n.Uv[q], t)); }
                }
                for (var e = 1; e + 1 < cnt; e++)
                {
                    var d = new Dreieck { A = poly[0], B = poly[e], C = poly[e + 1], Netz = m }; d.X0 = Math.Min(d.A.X, Math.Min(d.B.X, d.C.X)); d.X1 = Math.Max(d.A.X, Math.Max(d.B.X, d.C.X)); d.Y0 = Math.Min(d.A.Y, Math.Min(d.B.Y, d.C.Y)); d.Y1 = Math.Max(d.A.Y, Math.Max(d.B.Y, d.C.Y)); if (d.X1 < 0 || d.Y1 < 0 || d.X0 > w || d.Y0 > h || !float.IsFinite(d.X1 + d.Y1 + d.X0 + d.Y0)) continue;
                    if (n.A.Bild is { } t) { var fb = MathF.Abs((d.B.X - d.A.X) * (d.C.Y - d.A.Y) - (d.B.Y - d.A.Y) * (d.C.X - d.A.X)); var ft = MathF.Abs((d.B.T.X - d.A.T.X) * (d.C.T.Y - d.A.T.Y) - (d.B.T.Y - d.A.T.Y) * (d.C.T.X - d.A.T.X)) * t.W * t.H; d.Stufe = fb > 1e-6f && ft > fb ? Math.Min(t.Stufen - 1, (int)(MathF.Log2(ft / fb) / 2 + .35f)) : 0; }
                    aus.Add(d);
                }
            }
            listen[m] = aus;
        });
        Ecke Bau(Netz3 n, Vector3 v, Vector3 p, Vector3 nn, Vector2 t) { var iz = 1 / -v.Z; return new() { X = w / 2f + v.X * f * iz, Y = h / 2f - v.Y * f * iz, Iz = iz, P = p, N = nn, T = t }; }
        var fest = listen.Where((_, i) => netze[i].A.Deckung >= 1).SelectMany(x => x).ToArray(); var klar = listen.Where((_, i) => netze[i].A.Deckung < 1).SelectMany(x => x).OrderBy(d => d.A.Iz + d.B.Iz + d.C.Iz).ToArray();
        var bild = new byte[w * h * 3]; Matrix4x4.Invert(blick, out var zur); int B = Math.Max(1, h / 12);
        Parallel.For(0, B, b =>
        {
            int ya = h * b / B, yb = h * (b + 1) / B, n = (yb - ya) * w; var iz = new float[n]; var id = new int[n]; var bu = new float[n]; var bv = new float[n]; Array.Fill(id, -1);
            for (var i = 0; i < fest.Length; i++)
            {
                ref var d = ref fest[i]; if (d.Y1 < ya || d.Y0 > yb) continue; var an = netze[d.Netz].A; Flaeche(ref d, ya, yb, w, (x, y, u, v, z) => { var q = (y - ya) * w + x; if (z <= iz[q]) return; if (an.Schnitt > 0 && an.Bild is { } t) { var g = fest[i]; var (_, _, uv) = Mitte(g, u, v, z); if (t.Lesen(uv.X, uv.Y, Math.Min(2, g.Stufe)).W < an.Schnitt) return; } iz[q] = z; id[q] = i; bu[q] = u; bv[q] = v; });
            }
            var far = new Vector3[n];
            for (var y = ya; y < yb; y++) for (var x = 0; x < w; x++)
            {
                var q = (y - ya) * w + x; if (id[q] < 0) { var r = Vector3.Normalize(Vector3.TransformNormal(new((x + .5f - w / 2f) / f, (h / 2f - y - .5f) / f, -1), zur)); far[q] = Vector3.Lerp(l.Horizont, l.Oben, MathF.Sqrt(Math.Clamp(r.Y, 0, 1))) / l.Belichtung; continue; }
                far[q] = Farbe(fest[id[q]], bu[q], bv[q], iz[q]); if (tiefe is not null) tiefe[y * w + x] = 1 / iz[q];
            }
            for (var i = 0; i < klar.Length; i++)
            {
                ref var d = ref klar[i]; if (d.Y1 < ya || d.Y0 > yb) continue; var dk = netze[d.Netz].A.Deckung; Flaeche(ref d, ya, yb, w, (x, y, u, v, z) => { var q = (y - ya) * w + x; if (z > iz[q]) far[q] = Vector3.Lerp(far[q], Farbe(klar[i], u, v, z), dk); });
            }
            for (var q = 0; q < n; q++) { var o = (ya * w + q) * 3; var c = far[q] * l.Belichtung; bild[o] = (byte)(Ton(c.X) * 255 + .5f); bild[o + 1] = (byte)(Ton(c.Y) * 255 + .5f); bild[o + 2] = (byte)(Ton(c.Z) * 255 + .5f); }
        });
        return bild;

        Vector3 Farbe(in Dreieck d, float u, float v, float z)
        {
            var a = netze[d.Netz].A; var (p, nn, uv) = Mitte(d, u, v, z); var zurK = Vector3.Normalize(k.Ort - p); var no = nn.LengthSquared() > 1e-12f ? Vector3.Normalize(nn) : zurK; if (Vector3.Dot(no, zurK) < 0 && Vector3.Dot(Vector3.Cross(d.B.P - d.A.P, d.C.P - d.A.P), zurK) * Vector3.Dot(Vector3.Cross(d.B.P - d.A.P, d.C.P - d.A.P), no) < 0) no = -no;
            var c = a.Farbe; if (a.Bild is { } t) { var q = t.Lesen(uv.X, uv.Y, d.Stufe); c *= new Vector3(q.X, q.Y, q.Z); }
            var hi = l.HimmelAnteil?.Invoke(p + no * .06f) ?? 1; var e = Vector3.Lerp(l.Boden, l.Himmel, no.Y * .5f + .5f) * hi; var gl = Vector3.Zero; var exp = 2 / MathF.Max(.02f, a.Rau * a.Rau * a.Rau * a.Rau); exp = MathF.Min(600, exp); var ks = a.Metall > .5f ? c : new Vector3(.04f);
            void Dazu(Vector3 L, Vector3 s) { var nl = Vector3.Dot(no, L); if (nl <= 0) return; e += s * nl; var hv = Vector3.Normalize(L + zurK); gl += s * nl * MathF.Pow(MathF.Max(0, Vector3.Dot(no, hv)), exp) * (exp + 8) / 25f; }
            if (l.ZurSonne.LengthSquared() > .5f) { var fr = Vector3.Dot(no, l.ZurSonne) <= 0 ? 0 : schatten is null ? 1 : Frei(schatten, p, no); if (fr > 0) Dazu(l.ZurSonne, l.Sonne * fr); }
            if (l.Lampen.Count > 0) { var r = l.Raum?.Invoke(p + no * .06f) ?? 0; foreach (var la in l.Lampen) { if (la.Raum != 0 && la.Raum != r) continue; var dv = la.Ort - p; var d2 = MathF.Max(.04f, dv.LengthSquared()); Dazu(dv / MathF.Sqrt(d2), la.Licht / d2); e += la.Licht * .05f; } }
            return c * (1 - a.Metall * .75f) * e + ks * (gl + e * .35f * a.Metall) + a.Leuchten;
        }
    }

    static (Vector3 P, Vector3 N, Vector2 T) Mitte(in Dreieck d, float u, float v, float z) { float b = u * d.B.Iz / z, c = v * d.C.Iz / z, a = 1 - b - c; return (d.A.P * a + d.B.P * b + d.C.P * c, d.A.N * a + d.B.N * b + d.C.N * c, d.A.T * a + d.B.T * b + d.C.T * c); }

    delegate void Punkt(int x, int y, float u, float v, float z);
    static void Flaeche(ref Dreieck d, int ya, int yb, int w, Punkt tun)
    {
        float ax = d.A.X, ay = d.A.Y, e1x = d.B.X - ax, e1y = d.B.Y - ay, e2x = d.C.X - ax, e2y = d.C.Y - ay, f = e1x * e2y - e1y * e2x; if (MathF.Abs(f) < 1e-7f) return; f = 1 / f;
        int y0 = Math.Max(ya, (int)MathF.Ceiling(Math.Max(-1, d.Y0) - .5f)), y1 = Math.Min(yb - 1, (int)MathF.Floor(Math.Min(yb + 1, d.Y1) - .5f)), x0 = Math.Max(0, (int)MathF.Ceiling(Math.Max(-1, d.X0) - .5f)), x1 = Math.Min(w - 1, (int)MathF.Floor(Math.Min(w + 1, d.X1) - .5f));
        for (var y = y0; y <= y1; y++)
        {
            var py = y + .5f - ay; var drin = false; for (var x = x0; x <= x1; x++)
            { var px = x + .5f - ax; float u = (px * e2y - py * e2x) * f, v = (e1x * py - e1y * px) * f; if (u < -1e-6f || v < -1e-6f || u + v > 1.000001f) { if (drin) break; continue; } drin = true; tun(x, y, u, v, d.A.Iz + u * (d.B.Iz - d.A.Iz) + v * (d.C.Iz - d.A.Iz)); }
        }
    }
}
