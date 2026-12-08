using System.Globalization;
using System.Numerics;

namespace Trendo.Core.DreiD;

public sealed record BewegungsArt(string Id, string Name, string Was, bool Schleife, string Wert, float Von, float Bis, float Normal, string Einheit);

/// <summary>Eine fertige Bewegung: Bilder in fester Rate, Vorwärtsweg der Wurzel getrennt gespeichert. So gibt es jede Bewegung am Platz und mit Vorwärtsbewegung.</summary>
public sealed class Ablauf
{
    public required string Name { get; init; } public required List<Pose> Bilder { get; init; } public List<Vector3> Weg { get; init; } = []; public float Rate { get; init; } = 30; public bool Schleife { get; init; }
    /// <summary>Rechte an eingelesenen Bewegungen: leer = frei, „mixamo“ oder „offen“ (noch nicht angegeben) sperren die einzelne Ausgabe. Jede Umrechnung nimmt die Angabe mit.</summary>
    public string Quelle { get; init; } = "";
    public static string QuelleAus(IEnumerable<string> q) { var l = q.ToHashSet(); return l.Contains("mixamo") ? "mixamo" : l.Contains("offen") ? "offen" : ""; }
    public float Dauer => MathF.Max(0, (Bilder.Count - 1) / Rate);
    public Pose Bei(float t, out Vector3 weg) { var x = Math.Clamp(t * Rate, 0, Bilder.Count - 1); var i = Math.Min((int)x, Math.Max(0, Bilder.Count - 2)); var j = Math.Min(i + 1, Bilder.Count - 1); weg = Weg.Count == Bilder.Count ? Vector3.Lerp(Weg[i], Weg[j], x - i) : default; return Pose.Mischen(Bilder[i], Bilder[j], x - i); }
}

public sealed record Messung(float Rutschen, float Schleifensprung, float TiefsterPunkt, float? Gleichgewicht, int UeberGrenze, string? Schlimmstes, float Zwischen = 0, float ZwischenTief = 0)
{
    /// <summary>Größtes Rutschen an den Bildern und dazwischen.</summary>
    public float Gleiten => MathF.Max(Rutschen, Zwischen);
    public bool FuesseFest => Gleiten <= .01f; public bool SchleifeGlatt => Schleifensprung <= .01f;
}

/// <summary>T-0824b: Bewegungen. Gehen, Laufen, Stehen, Sitzen und Springen werden für die Maße der jeweiligen Figur gerechnet, die Füße stehen dabei über Rückwärtskinematik fest auf dem Boden.</summary>
public static class Bewegungen
{
    public static readonly IReadOnlyList<BewegungsArt> Arten = [new("stehen", "Stehen", "Ruhiger Stand mit Atmung", true, "Unruhe", 0, 2, 1, "fach"), new("gehen", "Gehen", "Gehen mit Abrollen der Füße", true, "Tempo", .6f, 1.9f, 1.3f, "m/s"), new("laufen", "Laufen", "Laufen mit Flugphase", true, "Tempo", 2.2f, 5, 3, "m/s"), new("sitzen", "Sitzen", "Aus dem Stand auf einen Stuhl setzen", false, "Sitzhöhe", .38f, .55f, .46f, "m"), new("springen", "Springen", "Aus dem Stand hochspringen und landen", false, "Höhe", .1f, .6f, .3f, "m")];
    public static BewegungsArt Art(string id) => Arten.FirstOrDefault(a => a.Id == id) ?? throw new ArgumentException("Diese Bewegung gibt es nicht.");
    const float G = MathF.PI / 180, Tau = MathF.PI * 2; public const float Erde = 9.81f;
    static float Weich(float x) { x = Math.Clamp(x, 0, 1); return x * x * x * (x * (x * 6 - 15) + 10); }
    static float Hermite(float a, float b, float va, float vb, float f) { float f2 = f * f, f3 = f2 * f; return a * (2 * f3 - 3 * f2 + 1) + va * (f3 - 2 * f2 + f) + b * (3 * f2 - 2 * f3) + vb * (f3 - f2); }
    static Quaternion X(float grad) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, grad * G);
    static void Setze(Pose p, Rolle r, float b, float n = 0, float d = 0) => p.Q[(int)r] = FigurKern.AusGrad(r, new(b, n, d));

    public static Ablauf Rechnen(string art, Skelett s, float wert, float rate = 30)
    {
        var a = Art(art); if (!s.Brauchbar) throw new InvalidOperationException("Der Figur fehlen Gelenke: " + string.Join(", ", s.Fehlt) + "."); if (!float.IsFinite(wert) || wert < a.Von || wert > a.Bis) throw new ArgumentException(string.Create(CultureInfo.GetCultureInfo("de-DE"), $"{a.Wert}: bitte {a.Von:0.##} bis {a.Bis:0.##} {a.Einheit}."));
        var bein = s.M.Ober + s.M.Unter; var gr = MathF.Sqrt(bein / .88f); // kleine Figuren bewegen sich bei gleicher Froude-Zahl langsamer
        return art switch { "stehen" => Stehen(s, wert, rate), "gehen" => Gang(s, a, wert * gr, rate, false), "laufen" => Gang(s, a, wert * gr, rate, true), "sitzen" => Sitzen(s, wert * bein / .88f, rate), _ => Springen(s, wert * bein / .88f, rate) };
    }

    static Vector3 Knoechel(Skelett s, bool rechts, float breit = 1) { var k = s.Stellung0.Ort(rechts ? Rolle.FussR : Rolle.FussL); return new(k.X * breit, s.M.Knoechel, k.Z); }
    static void Beine(Skelett s, Pose p, Vector3 l, Vector3 r, float nl = 0, float nr = 0, float zl = 0, float zr = 0) { foreach (var (f, z, n, zh) in new[] { (Rolle.FussL, l, nl, zl), (Rolle.FussR, r, nr, zr) }) { var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (f == Rolle.FussL ? 5 : -5) * G) * X(n); s.Greifen(p, f, z, null, q); p.Q[(int)f + 1] = X(zh); } }
    static float Streckung(Skelett s, Pose p, Rolle fuss, Vector3 z) => (z - s.Stellen(p).Ort(fuss - 2)).Length() / (s.M.Ober + s.M.Unter);

    static Pose Grund(Skelett s) { var p = new Pose(); foreach (var o in new[] { 0, 8 }) { Setze(p, Rolle.OberarmL + o, 4, 7, 4); Setze(p, Rolle.UnterarmL + o, 14); } p.Becken.Y = -(s.M.Ober + s.M.Unter) * .008f; return p; }

    static Ablauf Stehen(Skelett s, float unruhe, float rate)
    {
        const float T = 6; var n = (int)(T * rate); var l = new List<Pose>(); Vector3 a = Knoechel(s, false), b = Knoechel(s, true); var fest = Grund(s); Beine(s, fest, a, b); fest = s.Ausgleichen(fest); var mitte = fest.Becken;
        for (var i = 0; i <= n; i++)
        {
            var f = Tau * (i % n) / n; var p = Grund(s); var at = MathF.Sin(f * 2); p.Becken = mitte + new Vector3(.009f * MathF.Sin(f), .0015f * at, .004f * MathF.Sin(f * 2 + .7f)) * unruhe; Setze(p, Rolle.Becken, 0, -.5f * MathF.Sin(f) * unruhe); Setze(p, Rolle.Ruecken, -.8f * at * MathF.Min(1, unruhe), .6f * MathF.Sin(f) * unruhe); Setze(p, Rolle.Kopf, .6f * at * unruhe, 0, 1.6f * MathF.Sin(f + 1) * unruhe);
            foreach (var o in new[] { 0, 8 }) { Setze(p, Rolle.SchulterL + o, 0, .7f + .7f * at * MathF.Min(1, unruhe)); Setze(p, Rolle.OberarmL + o, 4 + .8f * MathF.Sin(f + o) * unruhe, 7 + .4f * at * unruhe, 4); Setze(p, Rolle.UnterarmL + o, 14 + 1.2f * MathF.Sin(f + 1 + o) * unruhe); } Beine(s, p, a, b); l.Add(p);
        }
        return new() { Name = "Stehen", Bilder = l, Rate = rate, Schleife = true, Weg = [.. l.Select(_ => Vector3.Zero)] };
    }

    /// <summary>Fuß im Gangzyklus, am Platz gerechnet: Knöchel (Z, Y), Neigung des Fußes (plus = Spitze hoch) und der Zehen.</summary>
    static (float Z, float Y, float Neig, float Zehen) Fuss(Skelett s, float ph, float stand, float weg, bool lauf)
    {
        var m = s.M; float auf = lauf ? 6 : 18, sprint = lauf ? Math.Clamp((.275f - stand) / .045f, 0, 1) : 0, ab = lauf ? 48 + 8 * sprint : 46; // Aufsatz- und Abdruckwinkel in Grad; sprint: ab 4 m/s hebt die Ferse früher ab, sonst knickt der Fuß über seine Grenze
        (float, float, float, float) Boden(float q) // q = 0 Aufsetzen … 1 Abheben
        {
            float flach = lauf ? .12f : .14f, heb = lauf ? .2f - .07f * sprint : .34f, n = q < flach ? auf * (1 - Weich(q / flach)) : q > heb ? -ab * MathF.Pow((q - heb) / (1 - heb), lauf ? 1.5f - .25f * sprint : 1.8f) : 0; var kz = weg * ((lauf ? .4f : .43f) - q); // Auflagepunkt läuft mit fester Geschwindigkeit nach hinten
            if (n >= 0) { var c = Vector3.Transform(new Vector3(0, m.Knoechel, -m.Ferse), X(-n)); return (kz + m.Ferse + c.Z, c.Y, n, 0); }
            var d = Vector3.Transform(new Vector3(0, m.Knoechel - m.BallenHoch, -m.Ballen), X(-n)); return (kz + m.Ballen + d.Z, m.BallenHoch + d.Y, n, n);
        }
        if (ph <= stand) return Boden(ph / stand); var f = (ph - stand) / (1 - stand); var e = 1e-3f; var k = (1 - stand) / stand / e; var a0 = Boden(1 - e); var a1 = Boden(1); var b0 = Boden(0); var b1 = Boden(e); var bein = m.Ober + m.Unter; var he = (lauf ? .27f : .055f) * bein; var gb = MathF.Sin(MathF.PI * f);
        var z = Hermite(a1.Item1, b0.Item1, (a1.Item1 - a0.Item1) * k, (b1.Item1 - b0.Item1) * k, f); var y = Hermite(a1.Item2, b0.Item2, (a1.Item2 - a0.Item2) * k, (b1.Item2 - b0.Item2) * k, f) + he * gb * gb * (lauf ? 1.25f - .5f * f : 1); var nn = Hermite(a1.Item3, b0.Item3, (a1.Item3 - a0.Item3) * k * .6f, (b1.Item3 - b0.Item3) * k * .3f, f); if (lauf) nn -= 22 * gb * gb * (1 - f); var ze = MathF.Min(0, nn) * (1 - .45f * Weich(f * 1.6f)) * (1 - Weich((f - .55f) / .4f));
        // Freiraum unter der Sohle: der Fuß schleift im Schwung nicht
        var qf = X(-nn); var ba = Vector3.Transform(new(0, m.BallenHoch - m.Knoechel, m.Ballen), qf); var qz = X(-nn + ze); var tief = MathF.Min(Vector3.Transform(new(0, -m.Knoechel, m.Ferse), qf).Y, MathF.Min(ba.Y + Vector3.Transform(new(0, -m.BallenHoch, 0), qz).Y, ba.Y + Vector3.Transform(new(0, -m.BallenHoch, m.Zehe - m.Ballen), qz).Y)); var mind = -tief + .02f * bein * Weich(f / .13f) * Weich((1 - f) / .12f); var ec = .012f * gb; y = (y + mind + MathF.Sqrt((y - mind) * (y - mind) + ec * ec)) / 2; return (z, y, nn, ze);
    }

    static Ablauf Gang(Skelett s, BewegungsArt a, float v, float rate, bool lauf)
    {
        // Schrittfrequenz beim Gehen ~ Wurzel des Tempos (Grieve und Gear 1966, hier vereinfacht), beim Laufen fast gleichbleibend
        var bein = s.M.Ober + s.M.Unter; var gr = MathF.Sqrt(.88f / bein); var takt = (lauf ? 2.55f + .12f * (v * gr - 2.2f) : 1.62f * MathF.Sqrt(v * gr)) * gr; var T = 2 / takt; var n = Math.Max(8, (int)MathF.Round(T * rate)); T = n / rate; var stand = lauf ? Math.Clamp(.36f - .05f * (v * gr - 2.2f), .23f, .36f) : .62f; var weg = v * T * stand; var l = new List<Pose>(); var schritt = v * T / 2;
        var breit = lauf ? .35f : .62f; float yaw = lauf ? 7 : 5, arm = lauf ? 34 : 20 * Math.Clamp(v * gr / 1.3f, .5f, 1.3f);
        Pose Bau(float ph, float tief)
        {
            var p = new Pose(); var w = Tau * ph; var hoch = lauf ? -.035f * bein * MathF.Cos(2 * (w - Tau * stand / 2)) : .016f * bein * MathF.Cos(2 * (w - Tau * stand / 2)); // Gehen: hoch in der Standmitte, Laufen: tief in der Standmitte
            var seit = MathF.Cos(w - Tau * stand / 2); p.Becken = new((lauf ? .008f : .02f) * bein * seit, hoch - tief, 0); Setze(p, Rolle.Becken, lauf ? 7 : 2, (lauf ? 3 : 3.5f) * seit, -yaw * MathF.Cos(w)); Setze(p, Rolle.Ruecken, lauf ? 5 : 2, (lauf ? -3 : -4) * seit, yaw * 1.9f * MathF.Cos(w)); Setze(p, Rolle.Kopf, lauf ? -9 : -3, .5f * seit, -yaw * .9f * MathF.Cos(w));
            foreach (var o in new[] { 0, 8 }) { var g = MathF.Cos(w + (o == 0 ? MathF.PI : 0)); Setze(p, Rolle.SchulterL + o, 3 * g); Setze(p, Rolle.OberarmL + o, (lauf ? -12 : 2) + arm * g, lauf ? 12 : 7, lauf ? -8 : 3); Setze(p, Rolle.UnterarmL + o, lauf ? 92 + 14 * g : 20 + 10 * g); } if (lauf) p.FaustL = p.FaustR = .6f; return p;
        }
        (Vector3 O, float N, float Z) Ziel(float ph, bool r) { var q = Fuss(s, (ph + (r ? .5f : 0)) % 1, stand, weg, lauf); var k = Knoechel(s, r, breit); return (new(k.X, q.Y, q.Z + k.Z), q.Neig, q.Zehen); }
        // Becken so tief, dass beide Beine im Standabschnitt reichen; ein Wert für den ganzen Zyklus, damit nichts ruckt
        float Reicht(float tief) { float m = 0; for (var i = 0; i < 48; i++) { var ph = i / 48f; var p = Bau(ph, tief); foreach (var r in new[] { false, true }) { var fp = (ph + (r ? .5f : 0)) % 1; m = MathF.Max(m, Streckung(s, p, r ? Rolle.FussR : Rolle.FussL, Ziel(ph, r).O) - (fp <= stand ? 0 : 0)); } } return m; }
        float lo = -.02f * bein, hi = .35f * bein; for (var i = 0; i < 18; i++) { var mi = (lo + hi) / 2; if (Reicht(mi) > .992f) lo = mi; else hi = mi; }
        for (var i = 0; i <= n; i++) { var ph = (float)(i % n) / n; var p = Bau(ph, hi); var (zl, nl, hl) = Ziel(ph, false); var (zr, nr, hr) = Ziel(ph, true); Beine2(p, zl, zr, nl, nr, hl, hr); l.Add(p); }
        void Beine2(Pose p, Vector3 a1, Vector3 b1, float n1, float n2, float h1, float h2) { s.Greifen(p, Rolle.FussL, a1, new(.06f, 0, 1), X(-n1)); s.Greifen(p, Rolle.FussR, b1, new(-.06f, 0, 1), X(-n2)); p.Q[(int)Rolle.ZehenL] = X(h1); p.Q[(int)Rolle.ZehenR] = X(h2); }
        return new() { Name = a.Name, Bilder = l, Rate = rate, Schleife = true, Weg = [.. Enumerable.Range(0, n + 1).Select(i => new Vector3(0, 0, v * i / rate))] };
    }

    /// <summary>Wie weit das Becken beim Sitzen hinter den Knöcheln liegt.</summary>
    public static float SitzTiefe(Skelett s) => s.M.Ober * .97f;
    static Ablauf Sitzen(Skelett s, float sitz, float rate)
    {
        const float T = 2.4f; var n = (int)MathF.Round(T * rate); var l = new List<Pose>(); Vector3 a = Knoechel(s, false), b = Knoechel(s, true); var p0 = Grund(s); Beine(s, p0, a, b); p0 = s.Ausgleichen(p0); var start = p0.Becken; var ende = new Vector3(0, sitz + .095f * (s.M.Ober + s.M.Unter) - s.M.Huefte, -SitzTiefe(s) + .03f);
        for (var i = 0; i <= n; i++)
        {
            var t = (float)i / n; var f = Weich(t / .86f); var vor = MathF.Sin(MathF.PI * Math.Clamp(t / .86f, 0, 1)); var p = Grund(s); var zu = Weich(t / .62f); p.Becken = new(0, start.Y + (ende.Y - start.Y) * f, start.Z + (ende.Z - start.Z) * zu); Setze(p, Rolle.Becken, 34 * vor - 6 * f); Setze(p, Rolle.Ruecken, 20 * vor + 7 * f); Setze(p, Rolle.Kopf, -16 * vor - 1 * f);
            foreach (var o in new[] { 0, 8 }) { Setze(p, Rolle.OberarmL + o, 4 + 26 * f + 14 * vor, 7 + 3 * f, 4 - 12 * f); Setze(p, Rolle.UnterarmL + o, 14 + 46 * f); } Beine(s, p, a, b);
            // Zum Schluss liegen die Hände mit der Handfläche auf den Oberschenkeln
            var auf = Weich((t - .42f) / .5f); if (auf > 0) foreach (var o in new[] { 0, 8 }) { var st = s.Stellen(p); Vector3 hu = st.Ort(Rolle.OberschenkelL + o), kn = st.Ort(Rolle.UnterschenkelL + o); var ziel = Vector3.Lerp(hu, kn, .56f) + new Vector3(0, .115f * (s.M.Ober + s.M.Unter), 0); var x = o == 0 ? 1 : -1; var flach = Quaternion.CreateFromRotationMatrix(new(0, x, 0, 0, 0, 0, -1, 0, -x, 0, 0, 0, 0, 0, 0, 1)) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, 8 * G * x); s.Greifen(p, Rolle.HandL + o, Vector3.Lerp(st.Ort(Rolle.HandL + o), ziel, auf), null, Quaternion.Slerp(st.Rq[(int)Rolle.HandL + o], flach, auf)); } l.Add(p);
        }
        return new() { Name = "Sitzen", Bilder = l, Rate = rate, Weg = [.. l.Select(_ => Vector3.Zero)] };
    }

    static Ablauf Springen(Skelett s, float h, float rate)
    {
        // Ausholen, Strecken, Flug nach v = Wurzel(2·g·h), Landen, Aufrichten
        float bein = s.M.Ober + s.M.Unter, v = MathF.Sqrt(2 * Erde * h), flug = 2 * v / Erde, tief = -.24f * bein, oben = .035f * bein, t1 = .55f, t2 = t1 + 2.2f * (oben - tief) / v, t3 = t2 + flug, t4 = t3 + .24f, t5 = t4 + .7f; var n = (int)MathF.Ceiling(t5 * rate); var l = new List<Pose>(); Vector3 a = Knoechel(s, false), b = Knoechel(s, true); var p0 = Grund(s); Beine(s, p0, a, b); p0 = s.Ausgleichen(p0); var ru = p0.Becken;
        for (var i = 0; i <= n; i++)
        {
            var t = MathF.Min(t5, i / rate); float y, ho, heb = 0, anz = 0; if (t < t1) { var f = Weich(t / t1); y = ru.Y + (tief - ru.Y) * f; ho = f; } else if (t < t2) { var f = (t - t1) / (t2 - t1); y = Hermite(tief, oben, 0, v * (t2 - t1), f); ho = 1 - Weich(f); heb = Weich((f - .45f) / .55f); } else if (t < t3) { var u = t - t2; y = oben + v * u - Erde / 2 * u * u; ho = 0; heb = 1 - .55f * Weich(u / flug); anz = MathF.Sin(MathF.PI * u / flug); } else if (t < t4) { var f = (t - t3) / (t4 - t3); y = Hermite(oben, tief * .72f, -v * (t4 - t3), 0, f); ho = .75f * Weich(f); heb = .45f * (1 - Weich(f * 2.2f)); } else { var f = Weich((t - t4) / (t5 - t4)); y = tief * .72f + (ru.Y - tief * .72f) * f; ho = .75f * (1 - f); }
            if (t <= t2 || t >= t3) { var x = Math.Clamp((ru.Y - y) / (ru.Y - tief), 0, 1); ho = x * (1.6f - .6f * x) * (1 - MathF.Exp(-12 * x)); } var p = Grund(s); var ta = t1 - .14f; var arm = t < ta ? -42 * Weich(t / ta) : t < t2 ? -42 + 122 * Weich((t - ta) / (t2 - ta)) : t < t3 ? 80 - 25 * Weich((t - t2) / flug) : 55 - 51 * Weich((t - t3) / (t5 - t3)); if (t < ta) arm += 4 * (1 - Weich(t / ta)); p.Becken = new(0, y, ru.Z - .25f * bein * ho); Setze(p, Rolle.Becken, 36 * ho); Setze(p, Rolle.Ruecken, 18 * ho - 4 * heb); Setze(p, Rolle.Kopf, -16 * ho); foreach (var o in new[] { 0, 8 }) { Setze(p, Rolle.OberarmL + o, arm, 7 + 6 * heb, 4); Setze(p, Rolle.UnterarmL + o, 14 + 26 * ho + 18 * heb); }
            var luft = t > t2 && t < t3; var hub = luft ? y - oben : 0; var ng = 44 * heb; var d = Vector3.Transform(new Vector3(0, s.M.Knoechel - s.M.BallenHoch, -s.M.Ballen), X(ng)); var dz = s.M.Ballen + d.Z; var dy = s.M.BallenHoch + d.Y - s.M.Knoechel + hub + .07f * bein * anz * h / .3f; foreach (var (f, k) in new[] { (Rolle.FussL, a), (Rolle.FussR, b) }) { var gier = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0); s.Greifen(p, f, k + new Vector3(0, dy, dz), null, gier * X(ng)); p.Q[(int)f + 1] = X(luft ? -ng * (1 - .8f * anz) : -ng); } l.Add(p);
        }
        return new() { Name = "Springen", Bilder = l, Rate = rate, Weg = [.. l.Select(_ => Vector3.Zero)] };
    }

    /// <summary>Misst eine Bewegung an der Figur: Rutschen der Sohlen am Boden, Sprung an der Schleifennaht, tiefster Punkt, Gleichgewicht, Gelenkgrenzen.</summary>
    public static Messung Messen(Skelett s, Ablauf a)
    {
        var m = MessenBilder(s, a, .003f); var n = a.Bilder.Count - 1; var f = Math.Min((int)MathF.Ceiling(240 / a.Rate), n < 1 ? 1 : 20000 / n); if (f < 2) return m with { ZwischenTief = m.TiefsterPunkt };
        // Zwischen den Bildern dreht jedes Programm die Gelenke gleichmäßig weiter. Am Boden ist dort, was höchstens 1 mm hoch ist: sonst zählte schon das Abheben als Rutschen.
        var fein = new Ablauf { Name = a.Name, Rate = a.Rate * f, Schleife = a.Schleife, Bilder = new(n * f + 1), Weg = [] }; for (var i = 0; i <= n * f; i++) { fein.Bilder.Add(a.Bei(i / fein.Rate, out var w)); fein.Weg.Add(w); } var z = MessenBilder(s, fein, .001f);
        return m with { Zwischen = z.Rutschen, ZwischenTief = z.TiefsterPunkt, UeberGrenze = Math.Max(m.UeberGrenze, z.UeberGrenze), Schlimmstes = m.Schlimmstes ?? z.Schlimmstes };
    }
    static Messung MessenBilder(Skelett s, Ablauf a, float boden)
    {
        float rutsch = 0, tief = 9, sprung = 0; float? gl = null; var ueber = 0; string? schlimm = null; var max = 0f; Vector3[]? vor = null; var summe = new Vector2[12]; var steh = a.Weg.All(w => w.LengthSquared() < 1e-6f);
        for (var i = 0; i < a.Bilder.Count; i++)
        {
            var st = s.Stellen(a.Bilder[i], a.Weg.Count == a.Bilder.Count ? a.Weg[i] : default); var so = s.Sohle(st, false).Concat(s.Sohle(st, true)).ToArray(); tief = MathF.Min(tief, so.Min(p => p.Y)); for (var k = 0; k < 12; k++) { if (vor is null || so[k].Y > boden || vor[k].Y > boden) { summe[k] = default; continue; } summe[k] += new Vector2(so[k].X - vor[k].X, so[k].Z - vor[k].Z); rutsch = MathF.Max(rutsch, summe[k].Length()); } vor = so;
            if (steh && s.Gleichgewicht(st) is { } g) gl = MathF.Min(gl ?? 9, g); for (var r = 1; r < FigurKern.Rollen; r++) { var u = FigurKern.Ueber((Rolle)r, FigurKern.InGrad((Rolle)r, a.Bilder[i].Q[r])); if (u > 2) ueber++; if (u > 2 && u > max) { max = u; schlimm = FigurKern.Info((Rolle)r).Name; } }
        }
        if (a.Bilder.Count > 1) { var x = s.Stellen(a.Bilder[0]); var y = s.Stellen(a.Bilder[^1]); for (var i = 0; i < FigurKern.Rollen; i++) sprung = MathF.Max(sprung, (x.Rp[i] - y.Rp[i]).Length()); } return new(rutsch, sprung, tief, gl, ueber, schlimm);
    }

    /// <summary>Hält Füße am Boden fest, die nur leicht rutschen (übernommene Bewegungen und Übergänge). Der Fuß bleibt stehen, solange die Sohle unten und langsam ist.</summary>
    public static Ablauf FuesseHalten(Skelett s, Ablauf a, float hoehe = .035f, float tempo = .45f)
    {
        var n = a.Bilder.Count; if (n < 3) return a; var neu = a.Bilder.Select(p => p.Kopie()).ToList(); var weg = a.Weg.Count == n ? a.Weg : [.. a.Bilder.Select(_ => Vector3.Zero)]; foreach (var re in new[] { false, true })
        {
            var fu = re ? Rolle.FussR : Rolle.FussL; var st = Enumerable.Range(0, n).Select(i => s.Stellen(a.Bilder[i], weg[i])).ToArray(); var ort = st.Select(x => x.Ort(fu)).ToArray(); var fest = new bool[n]; for (var i = 0; i < n; i++) { int v = Math.Max(0, i - 1), w = Math.Min(n - 1, i + 1); var d = (ort[w] - ort[v]) * a.Rate / (w - v); d.Y = 0; fest[i] = s.Sohle(st[i], re).Min(p => p.Y) < hoehe && d.Length() < tempo; }
            var ab = new Vector3[n]; var gew = new bool[n]; for (var i = 0; i < n;) { if (!fest[i]) { i++; continue; } var e = i; while (e + 1 < n && fest[e + 1]) e++; if (e - i >= 2) { var m = ort[(i + e) / 2]; for (var k = i; k <= e; k++) { ab[k] = new(m.X - ort[k].X, 0, m.Z - ort[k].Z); gew[k] = true; } } i = e + 1; }
            for (var i = 0; i < n; i++) { if (gew[i]) continue; int l = i, r = i; while (l >= 0 && !gew[l]) l--; while (r < n && !gew[r]) r++; var vl = l >= 0 ? ab[l] * (1 - Weich((i - l) / (a.Rate * .2f))) : default; var vr = r < n ? ab[r] * (1 - Weich((r - i) / (a.Rate * .2f))) : default; ab[i] = vl + vr; }
            for (var i = 0; i < n; i++) if (ab[i].LengthSquared() > 1e-10f) s.Greifen(neu[i], fu, ort[i] - weg[i] + ab[i], null, st[i].Rq[(int)fu]);
        }
        return new() { Name = a.Name, Bilder = neu, Weg = a.Weg, Rate = a.Rate, Schleife = a.Schleife, Quelle = a.Quelle };
    }

    /// <summary>Hängt Bewegungen aneinander und blendet weich über. Der Weg läuft ohne Sprung weiter, Schleifen wiederholen sich bis zur gewünschten Länge.</summary>
    public static Ablauf Verbinden(Skelett s, string name, IReadOnlyList<(Ablauf A, float Sek, float Blende)> teile, float rate = 30)
    {
        if (teile.Count == 0) throw new ArgumentException("Der Ablauf ist leer."); if (teile.Sum(t => t.Sek) > 600) throw new ArgumentException("Der Ablauf ist länger als zehn Minuten."); var l = new List<Pose>(); var w = new List<Vector3>(); Vector3 ort = default;
        (Pose, Vector3) Lies(Ablauf a, float t) { if (!a.Schleife || a.Dauer <= 0) { var p = a.Bei(t, out var v); return (p, v); } var r = (int)MathF.Floor(t / a.Dauer); var q = a.Bei(t - r * a.Dauer, out var u); return (q, u + (a.Weg.Count > 0 ? (a.Weg[^1] - a.Weg[0]) * r : default)); }
        // Schleifen beginnen und enden in der Phase, die am besten zum Nachbarn passt (Füße nebeneinander). Dafür laufen sie höchstens 15 % schneller oder langsamer.
        Vector3[] Fuss(Pose p) { var t = s.Stellen(p); return [t.Ort(Rolle.FussL) - t.Ort(Rolle.Becken), t.Ort(Rolle.FussR) - t.Ort(Rolle.Becken)]; }
        float Phase(Ablauf a, Pose ziel) { var z = Fuss(ziel); float best = float.MaxValue, bei = 0; for (var i = 0; i < a.Bilder.Count - 1; i++) { var f = Fuss(a.Bilder[i]); var d = (f[0] - z[0]).LengthSquared() + (f[1] - z[1]).LengthSquared(); if (d < best - 1e-7f) (best, bei) = (d, i / a.Rate); } return bei; }
        var ab = new float[teile.Count]; var schnell = Enumerable.Repeat(1f, teile.Count).ToArray(); for (var k = 0; k < teile.Count; k++)
        {
            var (a, sek, bl) = teile[k]; if (!a.Schleife || a.Dauer <= .05f || a.Weg.Count == 0 || (a.Weg[^1] - a.Weg[0]).Length() < .05f) continue; if (k > 0) { var v = teile[k - 1]; ab[k] = Phase(a, Lies(v.A, ab[k - 1] + v.Sek * schnell[k - 1]).Item1) - MathF.Min(bl, MathF.Min(sek, 2)) / 2; if (ab[k] < 0) ab[k] += a.Dauer; }
            if (k + 1 < teile.Count && !(teile[k + 1].A.Schleife && teile[k + 1].A.Weg.Count > 0 && (teile[k + 1].A.Weg[^1] - teile[k + 1].A.Weg[0]).Length() > .05f)) { var e = Phase(a, teile[k + 1].A.Bilder[0]) - MathF.Min(teile[k + 1].Blende, 2) / 2; var n = MathF.Round((ab[k] + sek - e) / a.Dauer); var q = (e + n * a.Dauer - ab[k]) / sek; if (q is > .85f and < 1.15f) schnell[k] = q; }
        }
        for (var k = 0; k < teile.Count; k++)
        {
            var (a, sek, bl) = teile[k]; var n = Math.Max(1, (int)MathF.Round(sek * rate)); bl = k == 0 ? 0 : Math.Clamp(bl, 0, MathF.Min(sek, 2)); var alt = k > 0 ? teile[k - 1] : default; for (var i = k == 0 ? 0 : 1; i <= n; i++)
            { var t = i / rate; var (p, v) = Lies(a, ab[k] + t * schnell[k]); var (_, v0) = Lies(a, ab[k] + (t - (i == 0 ? 0 : 1 / rate)) * schnell[k]); var d = v - v0; if (t < bl) { var f = Weich(t / bl); var (q, u) = Lies(alt.A, ab[k - 1] + (alt.Sek + t) * schnell[k - 1]); var (_, u0) = Lies(alt.A, ab[k - 1] + (alt.Sek + t - 1 / rate) * schnell[k - 1]); p = Pose.Mischen(q, p, f); d = Vector3.Lerp(u - u0, d, f); } ort += d; l.Add(p); w.Add(ort); }
        }
        var erg = new Ablauf { Name = name, Bilder = l, Weg = w, Rate = rate, Quelle = Ablauf.QuelleAus(teile.Select(t => t.A.Quelle)) }; return teile.Count > 1 ? Schritte(s, erg) : erg;
    }

    /// <summary>Übergänge ohne Gleiten: Der Punkt der Sohle, der den Boden berührt, bleibt stehen. Wird der Abstand zur Bewegung zu groß, macht der Fuß einen kleinen Schritt, nie beide zugleich.</summary>
    static Ablauf Schritte(Skelett s, Ablauf a)
    {
        var n = a.Bilder.Count; var neu = a.Bilder.Select(p => p.Kopie()).ToList(); var st = a.Bilder.Select((p, i) => s.Stellen(p, a.Weg[i])).ToArray(); var so = new[] { false, true }.Select(r => st.Select(x => s.Sohle(x, r)).ToArray()).ToArray(); const float Unten = .012f; var dauer = Math.Max(4, (int)(a.Rate * .3f));
        var ab = new Vector3[2]; var von = new Vector3[2]; int[] schritt = [-1, -1]; var ruhe = (int)(a.Rate * .3f);
        for (var i = 0; i < n; i++) for (var f = 0; f < 2; f++)
        {
            var q = so[f][i]; var k = Array.IndexOf(q, q.MinBy(p => p.Y)); var hoch = MathF.Max(0, -q[k].Y); var kontakt = i > 0 && q[k].Y < Unten && so[f][i - 1][k].Y < Unten;
            if (schritt[f] >= 0) { var t = (i - schritt[f]) / (float)dauer; ab[f] = von[f] * (1 - Weich(t)); hoch += .055f * MathF.Sin(MathF.PI * Math.Clamp(t, 0, 1)); if (t >= 1) { schritt[f] = -1; ab[f] = default; } }
            else if (kontakt)
            {
                var d = q[k] - so[f][i - 1][k]; d.Y = 0; ab[f] -= d; var w = ab[f].Length(); var j = Math.Min(n - 1, i + dauer); var steht = (so[f][j][k] - q[k]).Length() < .02f; var andere = schritt[1 - f] < 0 && so[1 - f][i].Min(p => p.Y) < Unten; if (andere && (w > .14f || w > .012f && steht && (i > ruhe))) { schritt[f] = i; von[f] = ab[f]; }
            }
            else if (ab[f].LengthSquared() > 0) { var w = ab[f].Length(); ab[f] *= MathF.Max(0, 1 - MathF.Max(.12f, .02f / w) * MathF.Min(1, 30 / a.Rate)); }
            if (ab[f].LengthSquared() > 1e-9f || hoch > 1e-4f) { var fu = f == 0 ? Rolle.FussL : Rolle.FussR; s.Greifen(neu[i], fu, st[i].Ort(fu) - a.Weg[i] + ab[f] + new Vector3(0, hoch, 0), null, st[i].Rq[(int)fu]); }
        }
        return new() { Name = a.Name, Bilder = neu, Weg = a.Weg, Rate = a.Rate, Schleife = a.Schleife, Quelle = a.Quelle };
    }

    // ---------------------------------------------------------------- Schlüsselbilder
    public static readonly IReadOnlyList<(string Id, string Name)> Kurven = [("fliessend", "Fließend"), ("weich", "Weich anhalten"), ("gerade", "Gleichmäßig"), ("halten", "Halten und springen")];
    public sealed record Schluessel(float T, Pose P, string Kurve);
    /// <summary>Haltung zwischen Schlüsselbildern. Fließend läuft ohne Halt durch, Weich anhalten bremst an jedem Bild.</summary>
    public static Pose Zwischen(IReadOnlyList<Schluessel> k, float t)
    {
        if (k.Count == 0) return new(); if (t <= k[0].T) return k[0].P.Kopie(); if (t >= k[^1].T) return k[^1].P.Kopie(); var i = 0; while (k[i + 1].T <= t) i++; var (a, b) = (k[i], k[i + 1]); var d = b.T - a.T; var f = (t - a.T) / d; if (a.Kurve == "halten") return a.P.Kopie(); if (a.Kurve == "weich") return Pose.Mischen(a.P, b.P, Weich(f)); if (a.Kurve == "gerade") return Pose.Mischen(a.P, b.P, f);
        var v = i > 0 ? k[i - 1] : a; var n = i + 2 < k.Count ? k[i + 2] : b; float sa = i > 0 ? d / (b.T - v.T) : 0, sb = i + 2 < k.Count ? d / (n.T - a.T) : 0; var p = new Pose { FaustL = a.P.FaustL + (b.P.FaustL - a.P.FaustL) * f, FaustR = a.P.FaustR + (b.P.FaustR - a.P.FaustR) * f }; float f2 = f * f, f3 = f2 * f, h0 = 2 * f3 - 3 * f2 + 1, h1 = f3 - 2 * f2 + f, h2 = 3 * f2 - 2 * f3, h3 = f3 - f2;
        p.Becken = a.P.Becken * h0 + (b.P.Becken - v.P.Becken) * sa * h1 + b.P.Becken * h2 + (n.P.Becken - a.P.Becken) * sb * h3; for (var r = 0; r < p.Q.Length; r++) { var q1 = a.P.Q[r]; Quaternion N(Quaternion q) => Quaternion.Dot(q, q1) < 0 ? -q : q; var q0 = N(v.P.Q[r]); var q2 = N(b.P.Q[r]); var q3 = N(n.P.Q[r]); p.Q[r] = Quaternion.Normalize(q1 * h0 + (q2 - q0) * (sa * h1) + q2 * h2 + (q3 - q1) * (sb * h3)); } return p;
    }
    public static Ablauf AusSchluesseln(string name, IReadOnlyList<Schluessel> k, bool schleife, float rate = 30) { if (k.Count == 0) throw new ArgumentException("Es gibt noch kein Schlüsselbild."); var n = Math.Max(1, (int)MathF.Round(k[^1].T * rate)); return new() { Name = name, Schleife = schleife, Rate = rate, Bilder = [.. Enumerable.Range(0, n + 1).Select(i => Zwischen(k, i / rate))], Weg = [.. Enumerable.Repeat(Vector3.Zero, n + 1)] }; }

    /// <summary>Bewegung einer eingelesenen GLB-Datei in Trendos Haltungen umrechnen.</summary>
    public static Ablauf AusGlb(GlbDatei d, Skelett s, int[] gelenke, GlbDatei.Animation a, float rate = 30)
    {
        var n = Math.Min(18000, Math.Max(1, (int)MathF.Round(a.Dauer * rate))); if (n * (long)(d.K.Count + a.Kurven.Count) > 60_000_000) throw new InvalidDataException("Die Bewegung in der Datei ist zu umfangreich. Kürze sie oder entferne unbenutzte Knoten."); var l = new List<Pose>(); for (var i = 0; i <= n; i++) { var w = d.Welt(d.Abspielen(a, i / rate)); l.Add(s.Ablesen([.. gelenke.Select(g => w[g].Translation)], [.. gelenke.Select(g => FigurDatei.Drehung(w[g]))])); } return WegTrennen(a.Name, l, rate);
    }
    /// <summary>Trennt den waagrechten Weg des Beckens ab, wenn sich die Figur wirklich fortbewegt.</summary>
    public static Ablauf WegTrennen(string name, List<Pose> l, float rate)
    {
        var d = l[^1].Becken - l[0].Becken; d.Y = 0; var weg = l.Select(_ => Vector3.Zero).ToList(); if (d.Length() > .35f) for (var i = 0; i < l.Count; i++) { var v = d * ((float)i / Math.Max(1, l.Count - 1)); weg[i] = v; l[i].Becken -= v; } return new() { Name = name, Bilder = l, Weg = weg, Rate = rate };
    }
}

/// <summary>Liest Bewegungsdaten im BVH-Format. Grenzen: 50 MB, 500 Gelenke, 36.000 Bilder, Tiefe 64.</summary>
public static class Bvh
{
    public static Ablauf Lesen(string text, string name, out Skelett skelett)
    {
        if (text.Length > 50 * 1024 * 1024) throw new InvalidDataException("Die BVH-Datei ist größer als 50 MB."); var p = 0; string W() { while (p < text.Length && char.IsWhiteSpace(text[p])) p++; var a = p; while (p < text.Length && !char.IsWhiteSpace(text[p])) p++; return p > a ? text[a..p] : throw new InvalidDataException("Die BVH-Datei ist abgeschnitten."); } float Z() { var s = W(); return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && float.IsFinite(v) ? v : throw new InvalidDataException($"Die BVH-Datei enthält an einer Zahlenstelle „{(s.Length > 20 ? s[..20] : s)}“."); }
        void Muss(string s) { if (!W().Equals(s, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Das ist keine gültige BVH-Datei."); } Muss("HIERARCHY"); var namen = new List<string>(); var eltern = new List<int>(); var off = new List<Vector3>(); var kan = new List<(int G, string K)>(); var st = new Stack<int>(); Muss("ROOT"); var ende = false;
        Neu(); void Neu() { if (namen.Count >= 500 || st.Count >= 64) throw new InvalidDataException("Die BVH-Datei hat zu viele Gelenke."); var s = W(); namen.Add(s.Length > 80 ? s[..80] : s); eltern.Add(st.Count > 0 ? st.Peek() : -1); off.Add(default); Muss("{"); st.Push(namen.Count - 1); }
        while (!ende) switch (W().ToUpperInvariant())
            {
                case "OFFSET": off[st.Peek()] = new(Z(), Z(), Z()); break;
                case "CHANNELS": var n = (int)Z(); if (n is < 0 or > 6) throw new InvalidDataException("Ein Gelenk hat zu viele Kanäle."); for (var i = 0; i < n; i++) { var k = W().ToUpperInvariant(); if (k is not ("XPOSITION" or "YPOSITION" or "ZPOSITION" or "XROTATION" or "YROTATION" or "ZROTATION")) throw new InvalidDataException("Ein Kanal der BVH-Datei ist unbekannt."); if (kan.Count >= 3000) throw new InvalidDataException("Die BVH-Datei hat zu viele Kanäle."); kan.Add((st.Peek(), k)); } break;
                case "JOINT": Neu(); break;
                case "END": W(); Muss("{"); Muss("OFFSET"); Z(); Z(); Z(); Muss("}"); break;
                case "}": st.Pop(); ende = st.Count == 0; break;
                default: throw new InvalidDataException("Das ist keine gültige BVH-Datei.");
            }
        Muss("MOTION"); Muss("Frames:"); var bilder = Z(); Muss("Frame"); Muss("Time:"); var dt = Z(); if (bilder is < 1 or > 36000) throw new InvalidDataException("Die BVH-Datei hat keine oder zu viele Bilder (höchstens 36.000)."); if (dt is < .001f or > 1) throw new InvalidDataException("Die Bildzeit der BVH-Datei ist ungültig."); if ((text.Length - p + 1) / 2 < (long)bilder * kan.Count) throw new InvalidDataException("Die BVH-Datei ist abgeschnitten.");
        var ruhe = new Vector3[namen.Count]; for (var i = 0; i < ruhe.Length; i++) ruhe[i] = eltern[i] < 0 ? default : ruhe[eltern[i]] + off[i]; var roh = new Skelett(namen, eltern, ruhe, [.. namen.Select(_ => Quaternion.Identity)]); if (!roh.Brauchbar) throw new InvalidDataException("Trendo erkennt in der BVH-Datei diese Gelenke nicht: " + string.Join(", ", roh.Fehlt) + ".");
        // BVH kennt keine Einheit: Beinlänge auf 0,88 m bringen
        var f = .88f / MathF.Max(1e-4f, roh.M.Ober + roh.M.Unter); var sk = skelett = new Skelett(namen, eltern, ruhe, [.. namen.Select(_ => Quaternion.Identity)], f); var l = new List<Pose>(); var q = new Quaternion[namen.Count]; var o = new Vector3[namen.Count]; var schritt = Math.Max(1, (int)MathF.Round(1 / 30f / dt));
        for (var b = 0; b < (int)bilder; b++) { for (var i = 0; i < q.Length; i++) { q[i] = Quaternion.Identity; o[i] = off[i]; } foreach (var (g, k) in kan) { var v = Z(); if (k[1] == 'P') { if (k[0] == 'X') o[g].X = v; else if (k[0] == 'Y') o[g].Y = v; else o[g].Z = v; } else q[g] *= Quaternion.CreateFromAxisAngle(k[0] == 'X' ? Vector3.UnitX : k[0] == 'Y' ? Vector3.UnitY : Vector3.UnitZ, v * MathF.PI / 180); } if (b % schritt != 0) continue; var wq = new Quaternion[q.Length]; var wp = new Vector3[q.Length]; for (var i = 0; i < q.Length; i++) { var e = eltern[i]; wq[i] = e < 0 ? q[i] : Quaternion.Normalize(wq[e] * q[i]); wp[i] = e < 0 ? o[i] : wp[e] + Vector3.Transform(o[i], wq[e]); } l.Add(sk.Ablesen(wp, wq)); }
        // Höhe und Startort der Aufnahme auf den Boden der Figur beziehen: im tiefsten Bild stehen die Füße auf 0
        var start = l[0].Becken; var unten = l.Min(x => { var s = sk.Stellen(x); return MathF.Min(sk.Sohle(s, false).Min(v => v.Y), sk.Sohle(s, true).Min(v => v.Y)); }); foreach (var x in l) x.Becken -= new Vector3(start.X, unten, start.Z); return Bewegungen.WegTrennen(name, l, 1 / (dt * schritt));
    }
}
