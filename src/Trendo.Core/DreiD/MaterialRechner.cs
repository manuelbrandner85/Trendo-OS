using System.Globalization;
using static Trendo.Core.DreiD.Rauschen;

namespace Trendo.Core.DreiD;

/// <summary>Fertige Karten eines Materials. Farbe in sRGB, alles andere linear. Zeile 0 ist oben.</summary>
public sealed class MatKarten(int n)
{
    public int N { get; } = n;
    public byte[] Farbe { get; init; } = new byte[n * n * 3];
    /// <summary>Normalen nach OpenGL (Grün zeigt nach oben). DirectX: <see cref="NormalDx"/>.</summary>
    public byte[] Normal { get; init; } = new byte[n * n * 3];
    public byte[] Rauheit { get; init; } = new byte[n * n];
    public byte[] Metall { get; init; } = new byte[n * n];
    public byte[] Ao { get; init; } = new byte[n * n];
    /// <summary>Höhe 0 … 1, dazu <see cref="ReliefMm"/> als Abstand zwischen 0 und 1.</summary>
    public float[] Hoehe { get; init; } = new float[n * n];
    public double ReliefMm { get; set; }
    public double Cm { get; set; } = 100;
    public List<string> Hinweise { get; } = [];

    public byte[] NormalDx() { var r = (byte[])Normal.Clone(); for (var i = 1; i < r.Length; i += 3) r[i] = (byte)(255 - r[i]); return r; }
    /// <summary>Umgebungsverdeckung, Rauheit, Metall in einem Bild (Unreal, Godot, glTF).</summary>
    public byte[] Orm() { var r = new byte[N * N * 3]; for (var i = 0; i < N * N; i++) { r[i * 3] = Ao[i]; r[i * 3 + 1] = Rauheit[i]; r[i * 3 + 2] = Metall[i]; } return r; }
}

/// <summary>Gut: true = in Ordnung, false = Fehler, null = Hinweis.</summary>
public sealed record MatPruefung(string Was, bool? Gut, string Text);

/// <summary>T-0824b: rechnet die Karten aus den Schichten. Jeder Bildpunkt entsteht aus periodischem Rauschen, darum ist die Kachel ohne Nachbearbeitung nahtlos.</summary>
public static class MaterialRechner
{
    /// <summary>Zustand eines Bildpunkts. Höhe in mm; Tief und Kante sind Masken von 0 bis 1 für Schmutz und Abrieb.</summary>
    struct S { public float R, G, B, H, Rau, Met, Tief, Kante; }
    sealed record E(MatEbene Q, int Nr, int Nx, int Ny, (float R, float G, float B) F1, (float R, float G, float B) F2, float PxMm);

    static float Mix(float a, float b, float t) => a + (b - a) * t;
    static float Klemm(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    static float Stufe(float a, float b, float v) { var t = Klemm((v - a) / (b - a)); return t * t * (3 - 2 * t); }
    static void Farb(ref S s, (float R, float G, float B) f, float t) { s.R = Mix(s.R, f.R, t); s.G = Mix(s.G, f.G, t); s.B = Mix(s.B, f.B, t); }
    static void Grund(ref S s, (float R, float G, float B) f, float rau) => s = new S { R = f.R, G = f.G, B = f.B, Rau = rau };
    static void Hell(ref S s, float f) { f = MathF.Max(.05f, f); s.R *= f; s.G *= f; s.B *= f; }
    static byte B(float v, float dither) => (byte)Math.Clamp(v * 255 + .5f + dither, 0, 255);
    static int Zellen(double mm, double g, int min = 1, int max = 4096) => (int)Math.Clamp(Math.Round(mm / g), min, max);

    public static MatKarten Rechnen(MatProjekt p, int px = 0, CancellationToken ct = default)
    {
        var n = px > 0 ? px : p.Px; var k = new MatKarten(n) { Cm = p.Cm }; var mm = (float)(p.Cm * 10);
        var eb = p.Ebenen.Where(e => e.An).Select((e, i) => { var (x, y, _, _) = MaterialKern.Raster(p, e); return new E(e, i, x, y, MaterialKern.Linear(e.Farbe), MaterialKern.Linear(e.Farbe2), mm / n); }).ToArray();
        Parallel.For(0, n, new ParallelOptions { CancellationToken = ct }, y =>
        {
            for (var x = 0; x < n; x++)
            {
                float u = (x + .5f) / n, v = (y + .5f) / n; var s = new S { R = .36f, G = .36f, B = .36f, Rau = .7f };
                foreach (var e in eb) Schicht(ref s, e, u, v, mm, p.Saat * 131 + e.Nr * 17);
                int i = y * n + x, j = i * 3;
                // Nichtmetalle bleiben zwischen sRGB 30 und 240, blankes Metall zwischen 0,5 und 1 (linear). Das gilt für den hellsten Kanal.
                float lo = Mix(.013f, .5f, s.Met), hi = Mix(.871f, 1, s.Met), max = MathF.Max(1e-4f, MathF.Max(s.R, MathF.Max(s.G, s.B))), f = Math.Clamp(max, lo, hi) / max, d = (Zelle(x, y, 5) - .5f) * .9f;
                k.Farbe[j] = B(MaterialKern.ZuSrgb(s.R * f), d); k.Farbe[j + 1] = B(MaterialKern.ZuSrgb(s.G * f), d); k.Farbe[j + 2] = B(MaterialKern.ZuSrgb(s.B * f), d);
                k.Rauheit[i] = B(Math.Clamp(s.Rau, .02f, 1), d); k.Metall[i] = B(Klemm(s.Met), 0); k.Hoehe[i] = s.H;
            }
        });
        Normieren(k); NormalAusHoehe(k, ct); AoAusHoehe(k, ct);
        return k;
    }

    static void Schicht(ref S s, E e, float u, float v, float mm, int saat)
    {
        var q = e.Q; float rau = (float)q.Rauheit, st = (float)q.Streuung, tief = (float)q.Tiefe, menge = (float)q.Menge;
        switch (q.Art)
        {
            case "rauschen":
            {
                float korn = Fbm(u, v, e.Nx, e.Ny, 3, saat), wolke = Fbm(u, v, 3, 3, 4, saat + 9);
                Grund(ref s, e.F1, rau); Farb(ref s, e.F2, Klemm(.5f + wolke * 1.1f) * st); Hell(ref s, 1 + korn * .16f * st);
                s.H = korn * tief * .5f; s.Rau += (wolke * .12f + korn * .08f) * st; s.Tief = Klemm(-korn * 1.4f); break;
            }
            case "ziegel": Ziegel(ref s, e, u, v, mm, saat, rau, st, tief); break;
            case "holz": Holz(ref s, e, u, v, mm, saat, rau, st, tief); break;
            case "putz": Putz(ref s, e, u, v, saat, rau, st, tief); break;
            case "stoff": Stoff(ref s, e, u, v, saat, rau, st, tief); break;
            case "metall":
            {
                // Schliff entlang x: lange dünne Striche, dazu Bänder und Fingerfett in der Rauheit
                int lx = Zellen(mm, q.Groesse), ly = Zellen(mm, .35, 8), l2 = Math.Min(8192, ly * 2);
                float strich = Fbm(u, v, lx, ly, 3, saat, .7f), fein = Perlin(u * lx * 3, v * l2, lx * 3, l2, saat + 5), fett = Fbm(u, v, 5, 5, 4, saat + 7), band = Fbm(u, v, 1, Math.Max(2, ly / 24), 3, saat + 9);
                Grund(ref s, e.F1, rau); s.Met = 1; Hell(ref s, 1 + (strich * .06f + band * .05f) * st);
                s.H = (strich * .6f + fein * .4f) * tief; s.Rau += (strich * .12f + band * .1f + Stufe(.05f, .4f, fett) * .16f) * st; s.Kante = Klemm(strich); break;
            }
            case "schmutz":
            {
                var f = Zellen(mm, q.Groesse); var w = Fbm(u, v, f, f, 5, saat);
                var m = Klemm(Klemm((s.Tief * 1.15f + w * .7f - .1f) * menge * 1.6f) * (.25f + .75f * Klemm(s.Tief)) + Klemm(w - .25f) * menge * .35f) * .85f;
                Farb(ref s, e.F1, m); s.Rau = Mix(s.Rau, rau, m); if (s.Met > 0) s.Met *= 1 - Stufe(.35f, .5f, m); break;
            }
            case "flecken":
            {
                var f = Zellen(mm, q.Groesse); var w = Fbm(u, v, f, f, 6, saat, .55f); var rand = Stufe(0, .06f, w) * (1 - Stufe(.06f, .16f, w)) * .35f; // eingetrocknete Ränder
                var m = Klemm(Stufe(.02f, .45f, w) + rand) * menge; Farb(ref s, e.F1, m * (s.Met > .5f ? .2f : 1)); s.Rau = Mix(s.Rau, rau, m * .6f); break;
            }
            case "abrieb":
            {
                var f = Zellen(mm, q.Groesse); var w = Fbm(u, v, f, f, 5, saat); var m = Klemm((s.Kante * 1.3f + w * .9f - .45f) * Stufe(0, .3f, s.Kante) * menge * 1.6f);
                Farb(ref s, e.F1, m); s.Rau = Mix(s.Rau, rau, m); break;
            }
            case "rost":
            {
                int f = Zellen(mm, q.Groesse), kf = Math.Min(2048, f * 24); float w = Fbm(u, v, f, f, 7, saat, .58f), korn = Fbm(u, v, kf, kf, 2, saat + 3), grenze = .55f - menge * 1.1f, m = Stufe(grenze, grenze + .05f, w + korn * .06f);
                if (m <= 0) { s.Rau = Mix(s.Rau, rau, Stufe(grenze - .16f, grenze, w) * .3f); break; }
                var innen = Stufe(grenze + .03f, grenze + .4f, w + korn * .22f); var hell = 1 + korn * .55f;
                s.R = Mix(s.R, Mix(e.F1.R, e.F2.R, innen) * hell, m); s.G = Mix(s.G, Mix(e.F1.G, e.F2.G, innen) * hell, m); s.B = Mix(s.B, Mix(e.F1.B, e.F2.B, innen) * hell, m);
                s.Met = Mix(s.Met, 0, m); s.Rau = Mix(s.Rau, rau + korn * .08f, m); s.H += m * tief * (.5f + innen * .5f + korn * .6f); break;
            }
        }
    }

    static void Putz(ref S s, E e, float u, float v, int saat, float rau, float st, float tief)
    {
        // Korn aus zwei Zellmustern, dazu Wolken, Kellenwellen und einzelne Poren
        int zf = Math.Max(1, e.Nx / 3), f2 = Math.Min(4096, e.Nx * 2 + 1); var zug = Fbm(u, v, zf, zf, 2, saat + 3) * .8f;
        var a = Worley(u * e.Nx + zug, v * e.Ny - zug, e.Nx, e.Ny, saat); var b = Worley(u * f2, v * f2, f2, f2, saat + 31);
        float gross = Klemm(1 - a.F1 * 1.25f) * (.35f + .65f * a.Id), klein = Klemm(1 - b.F1 * 1.3f) * b.Id, wolke = Fbm(u, v, 2, 2, 5, saat + 11), welle = Fbm(u, v, 4, 5, 3, saat + 13), pore = b.Id > .985f ? Klemm(1 - b.F1 * 2.2f) : 0;
        Grund(ref s, e.F1, rau); Farb(ref s, e.F2, Klemm(.45f + wolke * 1.3f) * st); Hell(ref s, (1 + (a.Id - .5f) * .14f * st) * (1 - pore * .35f));
        s.H = (gross * .65f + klein * .25f - pore * .8f + welle * .7f) * tief; s.Rau += (wolke * .08f + (b.Id - .5f) * .1f) * st; s.Tief = Klemm(1 - gross * 2.2f) * .6f; s.Kante = Klemm(gross * 1.6f - .6f);
    }

    static void Ziegel(ref S s, E e, float u, float v, float mm, int saat, float rau, float st, float tief)
    {
        int nx = e.Nx, ny = e.Ny; float zx = mm / nx, zy = mm / ny, fuge = (float)e.Q.Fuge;
        // Die Kanten werden leicht verzogen: kein Stein ist ein perfektes Rechteck. Bei kleiner Streuung (Fliesen) bleiben sie gerade.
        int wf = Zellen(mm, 45, 2, 1024), kf = Zellen(mm, 6, 2, 2048); var zug = Math.Min(fuge * .28f, 2.4f) * st * 1.6f;
        float ux = u * mm + (Fbm(u, v, wf, wf, 3, saat + 1) + .45f * Perlin(u * kf, v * kf, kf, kf, saat + 2)) * zug, vy = v * mm + (Fbm(u, v, wf, wf, 3, saat + 3) + .45f * Perlin(u * kf, v * kf, kf, kf, saat + 4)) * zug;
        int r = (int)MathF.Floor(vy / zy), ri = (r % ny + ny) % ny; var sx = ux / zx + e.Q.Verband switch { 1 => (ri & 1) * .5f, 2 => ri % 3 / 3f, _ => 0 }; int c = (int)MathF.Floor(sx), ci = (c % nx + nx) % nx;
        float lx = (sx - c) * zx, ly = vy - r * zy, a = Zelle(ci, ri, saat + 11), b = Zelle(ci, ri, saat + 12), g = Zelle(ci, ri, saat + 13);
        // Abstand zur Steinkante mit runden Ecken
        float dx = MathF.Min(lx, zx - lx) - fuge / 2, dy = MathF.Min(ly, zy - ly) - fuge / 2, ecke = MathF.Min(MathF.Min(zx - fuge, zy - fuge) * .12f, 3f), d = MathF.Min(dx, dy);
        if (dx < ecke && dy < ecke) { float ax = ecke - dx, ay = ecke - dy; d = ecke - MathF.Sqrt(ax * ax + ay * ay); }
        var fase = MathF.Max(.35f, MathF.Min(tief * .55f, 2.6f)); var stein = Stufe(-.25f, fase, d);
        int gf = Zellen(mm, 3.2, 2, 2048), pf = Zellen(mm, 5.5, 2, 2048), of = Zellen(mm, 70, 1, 512); float wolke = Fbm(u, v, of, of, 5, saat + 21 + (int)(a * 5)), korn = Fbm(u, v, gf, gf, 3, saat + 22, .6f);
        if (stein < .5f)
        {
            // Fuge: sandiger Mörtel, leicht hohl gestrichen
            var sf = Zellen(mm, 1.3, 2); var sand = Worley(u * sf, v * sf, sf, sf, saat + 24); var mitte = Klemm(-d / MathF.Max(.2f, fuge / 2)); var fw = Fbm(u, v, of, of, 4, saat + 26);
            Grund(ref s, e.F2, .93f); Hell(ref s, 1 + (fw * .5f + (sand.Id - .5f) * .3f) * (st + .1f));
            s.H = Mix(-tief * (.82f + .18f * mitte) + (Klemm(1 - sand.F1 * 1.3f) * .35f + korn * .3f) * MathF.Min(1, tief * .25f), -tief * (1 - stein), stein * 2); s.Tief = 1; return;
        }
        var p = Worley(u * pf, v * pf, pf, pf, saat + 23); float loch = p.Id > .86f ? Klemm(1 - p.F1 * 2.6f) * st : 0, brand = Stufe(.8f, 1f, g) * st; // Poren im Ton; einzelne Steine sind dunkler gebrannt
        Grund(ref s, e.F1, rau); Hell(ref s, (1 + (a - .5f) * .75f * st) * (1 - brand * .5f) * (1 + wolke * .4f * st + korn * .22f * st) * (1 - loch * .35f)); s.G *= 1 + (b - .5f) * .22f * st; s.B *= 1 + (b - .5f) * .34f * st;
        s.H = -tief * (1 - stein) + ((g - .5f) * .22f + (lx / zx - .5f) * (a - .5f) * .3f) * tief * st + (wolke * .7f + korn * .3f) * st - loch * 1.6f;
        s.Rau = rau + (wolke * .12f + korn * .1f + (a - .5f) * .12f) * (st + .08f); s.Tief = Klemm((1 - stein) * 1.2f + loch * .8f); s.Kante = (1 - Stufe(fase * .6f, fase * 2.4f + 1.5f, d)) * stein;
    }

    static void Holz(ref S s, E e, float u, float v, float mm, int saat, float rau, float st, float tief)
    {
        // Dielen liegen waagerecht, die Stöße sind je Reihe zufällig versetzt. Die Maserung ist der Schnitt der Diele durch Jahrringe.
        const int P = 8192; int nx = e.Nx, ny = e.Ny; float zx = mm / nx, zy = mm / ny, fuge = (float)e.Q.Fuge; var r = Math.Min(ny - 1, (int)(v * ny)); var sx = u * nx + Zelle(0, r, saat + 1); int c = (int)MathF.Floor(sx), ci = c % nx;
        float lang = (sx - c) * zx, ly = v * mm - r * zy, quer = ly - zy / 2, a = Zelle(ci, r, saat + 2), b = Zelle(ci, r, saat + 3), t = Zelle(ci, r, saat + 4); var ds = saat + 100 + ci * 37 + r * 211;
        float zug = Perlin(lang / 420f + a * 40, b * 30 + .5f, P, P, ds) * 16 + Perlin(lang / 110f + b * 40, a * 30 + quer / 160f, P, P, ds + 1) * 4.5f, ry = quer - (t - .5f) * zy * 1.5f + zug * .8f, hoehe = 9 + b * 48 + lang * (a - .5f) * .035f, radius = MathF.Sqrt(ry * ry + hoehe * hoehe) + Perlin(lang / 260f + 9, quer / 30f + a * 20, P, P, ds + 2) * 2.2f;
        float ast = 0, astRing = 0;
        if (Zelle(ci, r, saat + 5) < .34f * (st + .3f)) // Ast in etwa jeder vierten Diele, die Ringe laufen um ihn herum
        {
            float ex = (lang - (.2f + .6f * Zelle(ci, r, saat + 6)) * zx) / 1.35f, ey = quer - (Zelle(ci, r, saat + 7) - .5f) * zy * .5f, gr = 5 + 9 * Zelle(ci, r, saat + 8); astRing = MathF.Sqrt(ex * ex + ey * ey) + Perlin(lang / 14, quer / 14 + 50, P, P, ds + 5) * 1.6f;
            ast = 1 - Stufe(gr * .8f, gr * 1.1f, astRing); radius += 26 * MathF.Exp(-astRing * astRing / (gr * gr * 5)) * Math.Clamp(ey / 3, -1, 1);
        }
        var ring = radius / (3.1f + b * 2.4f); ring -= MathF.Floor(ring); var spaet = Stufe(.35f, .9f, ring) * (1 - Stufe(.93f, 1f, ring)); // Frühholz hell, Spätholz dunkel mit harter Kante
        float faser = Perlin(lang / 38f + a * 90, quer / .55f, P, P, ds + 6) * .6f + Perlin(lang / 12f + b * 90, quer / .28f, P, P, ds + 7) * .4f, pore = Stufe(.26f, .52f, Perlin(lang / 9f + t * 70, quer / .42f, P, P, ds + 8)) * (.45f + .55f * spaet), wolke = Perlin(lang / 190f + a * 10, quer / 70f + b * 10, P, P, ds + 9);
        Grund(ref s, e.F1, rau); Farb(ref s, e.F2, Klemm(spaet * .5f + pore * .42f + faser * .1f + .06f) * (.35f + .65f * st));
        if (ast > 0) { var ar = astRing / 1.7f; ar -= MathF.Floor(ar); Farb(ref s, (e.F2.R * .42f, e.F2.G * .36f, e.F2.B * .32f), ast * (.72f + .28f * ar)); }
        Hell(ref s, (1 + (t - .5f) * .55f * st) * (1 + (wolke * .22f + faser * .12f) * st)); s.B *= 1 + (a - .5f) * .16f * st;
        float d = MathF.Min(MathF.Min(ly, zy - ly), MathF.Min(lang, zx - lang)) - fuge / 2, px = MathF.Max(.45f, e.PxMm * .9f), offen = fuge <= 0 ? 0 : 1 - Stufe(-.15f, px, d), fase = 1 - Stufe(0, MathF.Max(1.3f, px * 1.5f), d); // dünne Fugen sind mindestens einen Bildpunkt breit
        s.H = Mix(-pore * .09f + spaet * .03f + faser * .02f + (a - .5f) * .12f * st - fase * tief * .4f, -tief, offen); s.Rau = rau + (wolke * .1f + pore * .2f - spaet * .05f + (b - .5f) * .08f) * (st + .2f);
        s.Tief = Klemm(offen + pore * .3f + fase * .3f); s.Kante = fase * (1 - offen); if (offen > 0) { Hell(ref s, 1 - offen * .82f); s.Rau = Mix(s.Rau, .95f, offen); }
    }

    static void Stoff(ref S s, E e, float u, float v, int saat, float rau, float st, float tief)
    {
        // Leinwandbindung: abwechselnd liegt Kette oder Schuss oben
        int n = e.Nx, wf = Math.Max(2, n / 9), ff = Math.Min(4096, n * 3); var zug = .22f * st; float x = u * n + Perlin(u * wf, v * wf, wf, wf, saat + 1) * zug, y = v * n + Perlin(u * wf, v * wf, wf, wf, saat + 2) * zug;
        int cx = (int)MathF.Floor(x), cy = (int)MathF.Floor(y); float fx = x - cx - .5f, fy = y - cy - .5f; cx = (cx % n + n) % n; cy = (cy % n + n) % n; var oben = (cx + cy & 1) == 0; var faden = oben ? cx : cy;
        float quer = oben ? fx : fy, laengs = oben ? fy : fx, dick = .43f + (Zelle(faden, oben ? 1 : 2, saat + 3) - .5f) * .14f * st, rund = 1 - quer * quer / (dick * dick), bogen = MathF.Cos(laengs * MathF.PI);
        Grund(ref s, oben ? e.F1 : e.F2, rau); if (rund <= 0) { Hell(ref s, .3f); s.H = -tief * .5f; s.Tief = 1; return; }
        float dreh = MathF.Sin((laengs * 2.2f + quer * 3.4f) * MathF.Tau + Zelle(cx, cy, saat + 4) * 2), wolke = Fbm(u, v, 3, 3, 4, saat + 5), flor = Fbm(u, v, ff, ff, 2, saat + 6), hoch = MathF.Sqrt(rund);
        Hell(ref s, (.55f + .45f * hoch * (.6f + .4f * bogen)) * (1 + dreh * .09f) * (1 + ((Zelle(faden, 7, saat + 8) - .5f) * .3f + wolke * .16f + flor * .24f) * st));
        s.H = tief * (hoch * .5f + bogen * .5f - .5f + dreh * .05f + flor * .12f); s.Rau = rau + flor * .1f; s.Tief = Klemm(1 - hoch * 1.2f); s.Kante = Klemm(hoch * bogen - .5f);
    }

    // ---------------- Ableitungen aus der Höhe ----------------

    public static void Normieren(MatKarten k)
    {
        float a = float.MaxValue, b = float.MinValue; foreach (var h in k.Hoehe) { if (h < a) a = h; if (h > b) b = h; }
        var d = b - a; var flach = d <= 1e-5f; k.ReliefMm = flach ? 0 : d; for (var i = 0; i < k.Hoehe.Length; i++) k.Hoehe[i] = flach ? .5f : (k.Hoehe[i] - a) / d;
    }

    /// <summary>Normale aus der Steigung der Höhe (zentrale Differenz, über den Rand hinweg). Rot = nach rechts, Grün = nach oben geneigt (OpenGL).</summary>
    public static void NormalAusHoehe(MatKarten k, CancellationToken ct = default)
    {
        int n = k.N; var h = k.Hoehe; var f = (float)(k.ReliefMm / (2 * k.Cm * 10 / n));
        Parallel.For(0, n, new ParallelOptions { CancellationToken = ct }, y =>
        {
            int o = (y + n - 1) % n * n, m = y * n, w = (y + 1) % n * n;
            for (var x = 0; x < n; x++)
            {
                float dx = (h[m + (x + 1) % n] - h[m + (x + n - 1) % n]) * f, dy = (h[o + x] - h[w + x]) * f, l = 1 / MathF.Sqrt(dx * dx + dy * dy + 1); var j = (m + x) * 3;
                k.Normal[j] = B(-dx * l * .5f + .5f, 0); k.Normal[j + 1] = B(-dy * l * .5f + .5f, 0); k.Normal[j + 2] = B(l * .5f + .5f, 0);
            }
        });
    }

    static readonly (int X, int Y, float L)[] Richtungen = [(1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.41421f), (-1, 1, 1.41421f), (1, -1, 1.41421f), (-1, -1, 1.41421f)];

    /// <summary>Umgebungsverdeckung: in acht Richtungen den höchsten Horizont suchen, Kosinus-gewichtet 1 − Mittel(sin²).</summary>
    public static void AoAusHoehe(MatKarten k, CancellationToken ct = default)
    {
        int n = k.N; var h = k.Hoehe; float pxMm = (float)(k.Cm * 10 / n), rel = (float)k.ReliefMm; if (rel <= 0) { Array.Fill(k.Ao, (byte)255); return; }
        var schritte = new List<int> { 1 }; for (var s = 1.8f; schritte.Count < 7 && s * pxMm < rel * 4 && s < n / 2; s *= 1.8f) schritte.Add((int)MathF.Ceiling(s));
        Parallel.For(0, n, new ParallelOptions { CancellationToken = ct }, y =>
        {
            for (var x = 0; x < n; x++)
            {
                float h0 = h[y * n + x], sum = 0;
                foreach (var (rx, ry, l) in Richtungen)
                {
                    float best = 0;
                    foreach (var s in schritte) { int xx = x + rx * s, yy = y + ry * s; if (xx < 0) xx += n; else if (xx >= n) xx -= n; if (yy < 0) yy += n; else if (yy >= n) yy -= n; var t = (h[yy * n + xx] - h0) * rel / (s * l * pxMm); if (t > best) best = t; }
                    sum += best * best / (1 + best * best);
                }
                k.Ao[y * n + x] = B(1 - sum / 8, 0);
            }
        });
    }

    // ---------------- Prüfung ----------------

    /// <summary>Sprung über den Kachelrand, geteilt durch den größten Sprung zwischen Nachbarspalten oder -zeilen kurz vor und nach dem Rand. Um 1 oder kleiner heißt: keine Naht.
    /// Der Vergleich mit der Umgebung ist nötig, weil Fugen und Fäden oft genau am Rand liegen.</summary>
    public static double Naht(byte[] px, int n, int kanaele)
    {
        var w = Math.Clamp(n / 48, 2, 64); double schlecht = 0;
        foreach (var quer in new[] { false, true })
        {
            double Sprung(int a) // mittlerer Unterschied zwischen Spalte a und a + 1 (über den Rand gezählt)
            {
                int b = (a + 1) % n; long s = 0; for (var i = 0; i < n; i++) { int p = (quer ? a * n + i : i * n + a) * kanaele, q = (quer ? b * n + i : i * n + b) * kanaele; for (var c = 0; c < kanaele; c++) s += Math.Abs(px[p + c] - px[q + c]); }
                return (double)s / (n * kanaele);
            }
            var nah = .5; for (var i = 0; i < w; i++) nah = Math.Max(nah, Math.Max(Sprung(i), Sprung(n - 2 - i))); schlecht = Math.Max(schlecht, Sprung(n - 1) / nah);
        }
        return schlecht;
    }

    /// <summary>Prüft Wertebereiche und Kachelrand. Grenzen: Nichtmetalle sRGB 30 bis 240, blankes Metall ab 0,5 linear, Metall ist 0 oder 1 bis auf schmale Übergänge.</summary>
    public static List<MatPruefung> Pruefen(MatKarten k)
    {
        long diel = 0, dielAus = 0, met = 0, metAus = 0, halb = 0, nl = 0; double rs = 0, rq = 0; var n = k.N * k.N; var de = CultureInfo.GetCultureInfo("de-DE");
        for (var i = 0; i < n; i++)
        {
            int j = i * 3, m = k.Metall[i], hell = Math.Max(k.Farbe[j], Math.Max(k.Farbe[j + 1], k.Farbe[j + 2]));
            if (m > 229) { met++; if (hell < 186) metAus++; } else { if (m > 25) halb++; else { diel++; if (hell is < 29 or > 241) dielAus++; } }
            rs += k.Rauheit[i]; rq += k.Rauheit[i] * (double)k.Rauheit[i]; double nx = k.Normal[j] / 127.5 - 1, ny = k.Normal[j + 1] / 127.5 - 1, nz = k.Normal[j + 2] / 127.5 - 1, l = nx * nx + ny * ny + nz * nz; if (nz <= 0 || l is < .93 or > 1.07) nl++;
        }
        double mittel = rs / n / 255, streu = Math.Sqrt(Math.Max(0, rq / n - rs / n * (rs / n))) / 255, naht = Math.Max(Naht(k.Farbe, k.N, 3), k.ReliefMm > 0 ? Naht(Array.ConvertAll(k.Hoehe, h => (byte)(Math.Clamp(h, 0, 1) * 255 + .5f)), k.N, 1) : Naht(k.Normal, k.N, 3)); /* Normalen kippen an einer Fuge genau am Rand, darum zählt die Höhe */ string P(double v) => v.ToString("P1", de); string Z(double v) => v.ToString("0.00", de);
        return
        [
            new("Nahtlos", naht < 1.5, naht < 1.5 ? "Die Kachel passt an allen Kanten." : $"Am Rand ist eine Naht zu sehen. Der Sprung ist {Z(naht)}-mal so groß wie daneben."),
            new("Farbe", dielAus < n * .01 && metAus < n * .02, dielAus >= n * .01 ? $"{P((double)dielAus / Math.Max(1, diel))} der Fläche sind heller oder dunkler als echte Stoffe (sRGB 30 bis 240)." : metAus >= n * .02 ? $"{P((double)metAus / Math.Max(1, met))} der Metallfläche sind zu dunkel für blankes Metall." : "Alle Farben liegen im Bereich echter Stoffe."),
            new("Metall", halb < n * .12, halb >= n * .12 ? "Viele Stellen sind halb Metall. In Wirklichkeit gibt es das nur an schmalen Übergängen." : met == 0 ? "Kein Metall." : $"{P((double)met / n)} blankes Metall, Übergänge nur an Rändern."),
            new("Rauheit", streu > .008 ? true : null, streu > .008 ? $"Im Mittel {Z(mittel)}, Unterschiede {Z(streu)}." : $"Überall gleich ({Z(mittel)}). Mit etwas Unterschied wirkt es echter."),
            new("Normalen", nl < n * .01, nl < n * .01 ? "Alle Normalen sind gültig und zeigen nach außen." : $"{P((double)nl / n)} der Normalen sind ungültig."),
        ];
    }
}
