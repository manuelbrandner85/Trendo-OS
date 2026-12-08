using System.Numerics;
using Trendo.Core.Arch;

namespace Trendo.Core.DreiD;

/// <summary>Raum im begehbaren Haus. Nummer ab 1, Maße in Metern.</summary>
public sealed record HausRaum(int Nr, string Id, string Name, string Art, int Geschoss, Vector2[] Ecken, float Boden, float Hoehe, string Belag, string Wand, string Farbe, bool Lampe, Vector2 Mitte, float Flaeche);
/// <summary>Tür: Angel, Richtung des geschlossenen Blatts, Richtung beim Öffnen.</summary>
public sealed record HausTuer(string Id, int Geschoss, Vector2 Mitte, Vector2 Laengs, Vector2 Quer, float Breite, float Hoehe, float Dicke, float Boden, bool AngelLinks, int Seite);
public sealed record HausFenster(int Geschoss, Vector2 Mitte, Vector2 Laengs, Vector2 Quer, float Breite, float Unten, float Hoehe, float Dicke, int Raum, Vector2 NachInnen);
/// <summary>Gerader Treppenlauf. Vorn ist unten, Quer zeigt von unten nach oben.</summary>
public sealed record HausTreppe(string Id, int Geschoss, Vector2 Mitte, Vector2 Seite, Vector2 Rauf, float Breite, float Tiefe, float Hub)
{
    public (float S, float T) Lage(Vector2 p) => (Vector2.Dot(p - Mitte, Seite), Vector2.Dot(p - Mitte, Rauf) / Tiefe + .5f);
}
/// <summary>Hindernis als gedrehtes Rechteck. Tuer nennt die Tür, die es verschließt.</summary>
public sealed record HausBlock(int Geschoss, Vector2 Mitte, Vector2 A, float Ha, float Hb, string? Tuer = null);
/// <summary>Standort der gehenden Person in Metern. Treppe nennt die Treppe, auf der sie gerade ist.</summary>
public sealed record Stand(int Geschoss, float X, float Y, string? Treppe = null);
public readonly record struct FahrtBild(Vector3 Ort, float Blick, float Neigung);

/// <summary>T-0824b: begehbares Haus aus dem Grundriss. Vorschau, Kollision, Kamerafahrt, GLB und HTML nehmen dieselbe Szene. Meter, Y oben, Plan liegt in X und Z.</summary>
public sealed class RgHaus
{
    public const float Koerper = .22f; const float Auf = .15f;
    public static bool Begehbar(PlanRoom r) => r.Points.Count >= 3 && r.Area > 100;
    public RgProjekt P { get; set; } public List<FloorPlan> Plaene { get; } public List<HausRaum> Raeume { get; } = []; public List<HausTuer> Tueren { get; } = []; public List<HausFenster> Fenster { get; } = []; public List<HausTreppe> Treppen { get; } = []; public List<HausBlock> Bloecke { get; } = []; public List<string> Hinweise { get; } = [];
    /// <summary>Verschiedene Nordrichtungen der Geschosse in Grad (0 bis unter 360). Mehr als eine heißt: Der Grundriss widerspricht sich, die Sonne nimmt so lange das oberste Geschoss.</summary>
    public IReadOnlyList<double> Nordrichtungen
    {
        get { var l = new List<double>(); foreach (var g in Plaene) { var n = (g.North % 360 + 360) % 360; if (!l.Any(x => Math.Abs(Math.IEEERemainder(x - n, 360)) <= .5)) l.Add(n); } return l; }
    }
    /// <summary>Feste Teile. Der Name nennt den Stoff (boden:parkett, wand, glas …).</summary>
    public List<Netz3> Netze { get; } = []; public float Nord { get; }
    readonly Dictionary<string, MatKarten> _karten = []; public IReadOnlyDictionary<string, MatKarten> Karten => _karten; readonly Dictionary<string, Textur> _textur = [];
    readonly short[][] _raumkarte; readonly Vector2 _lo; readonly float _zelle; readonly int _w, _h; readonly float[] _wand;

    public RgHaus(RgProjekt p, Func<string, IReadOnlyList<Netz3>?> moebel, int texturPx = 512)
    {
        P = p; Plaene = Rundgang.Geschosse(p); Nord = (float)Plaene[^1].North; _wand = [.. Plaene.Select(g => (float)(g.Walls.Count > 0 ? g.Walls.Max(w => w.Height) : 250) / 100)]; var bau = new Bau();
        for (var g = 0; g < Plaene.Count; g++) foreach (var r in Plaene[g].Rooms.Where(Begehbar)) { var v = p.Raeume.GetValueOrDefault(r.Id) ?? new(); var e = r.Points.Select(q => V(q.X, q.Y)).ToArray(); if (Drehsinn(e) < 0) Array.Reverse(e); Raeume.Add(new(Raeume.Count + 1, r.Id, r.Name ?? "Raum", r.Kind ?? "", g, e, (float)Plaene[g].Elevation / 100, (float)r.Height / 100, v.Boden.Length > 0 ? v.Boden : r.Floor ?? "", r.WallFinish ?? "", v.Farbe, v.Lampe, Innen(e), (float)(r.Area / 1e4))); }
        var alle = Plaene.SelectMany(g => g.Walls.SelectMany(w => new[] { V(w.X1, w.Y1), V(w.X2, w.Y2) })).Concat(Raeume.SelectMany(r => r.Ecken)).DefaultIfEmpty(default).ToList(); _lo = new(alle.Min(q => q.X) - 3, alle.Min(q => q.Y) - 3); var hi = new Vector2(alle.Max(q => q.X) + 3, alle.Max(q => q.Y) + 3); _zelle = MathF.Max(.05f, MathF.Sqrt((hi.X - _lo.X) * (hi.Y - _lo.Y) / 2e6f)); _w = (int)((hi.X - _lo.X) / _zelle) + 1; _h = (int)((hi.Y - _lo.Y) / _zelle) + 1;
        _raumkarte = [.. Plaene.Select((_, g) => Karte(g))];
        for (var g = 0; g < Plaene.Count; g++) foreach (var i in Plaene[g].Items.Where(i => i.Type == "treppe")) { if (g + 1 >= Plaene.Count) { Hinweise.Add("Eine Treppe führt ins Leere: Darüber gibt es kein Geschoss."); continue; } var (s, q) = Achsen(i.Rot); Treppen.Add(new(i.Id ?? "", g, V(i.X, i.Y), s, -q, (float)i.W / 100, (float)i.D / 100, (float)(Plaene[g + 1].Elevation - Plaene[g].Elevation) / 100)); }
        for (var g = 0; g < Plaene.Count; g++) { foreach (var w in Plaene[g].Walls) Wand(bau, g, w); foreach (var i in Plaene[g].Items) Moebel(bau, g, i, moebel); }
        Durchgaenge(); foreach (var r in Raeume) Raum(bau, r); foreach (var t in Treppen) Schacht(bau, t); foreach (var f in Fenster) FensterBau(bau, f); foreach (var t in Tueren) Zarge(bau, t);
        var gz = (float)Plaene[0].Elevation / 100 - .03f; if (Raeume.Count > 0) { Vector2 a = _lo - new Vector2(37), b = hi + new Vector2(37); bau.Viereck("gelaende", new(a.X, gz, a.Y), new(b.X, gz, a.Y), new(b.X, gz, b.Y), new(a.X, gz, b.Y), Vector3.UnitY, .5f); }
        if (Plaene.Any(q => q.Rooms.Any(r => r.SlopeSides > 0))) Hinweise.Add("Dachschrägen zeigt der Rundgang als gerade Decke.");
        foreach (var (n, t) in bau.Teile) { var a = Anstrich(n, texturPx); var kachel = _karten.TryGetValue(n, out var ka) ? (float)(100 / ka.Cm) : 1; Netze.Add(new() { Name = n, P = [.. t.P], N = [.. t.N], Uv = [.. t.U.Select(q => q * kachel)], I = [.. t.I], A = a, Schatten = n is not ("gelaende" or "glas" or "gardine") }); } Netze.AddRange(_moebel); Licht();
    }

    static Vector2 V(double x, double y) => new((float)(x / 100), (float)(y / 100));
    static (Vector2 Seite, Vector2 Vorn) Achsen(double grad) { var (s, c) = Math.SinCos(grad * Math.PI / 180); return (new((float)c, (float)s), new((float)-s, (float)c)); }
    static float Drehsinn(Vector2[] e) { float s = 0; for (var i = 0; i < e.Length; i++) { var q = e[(i + 1) % e.Length]; s += e[i].X * q.Y - q.X * e[i].Y; } return s / 2; }
    static bool Drin(Vector2[] e, Vector2 p) { var d = false; for (int i = 0, j = e.Length - 1; i < e.Length; j = i++) if (e[i].Y > p.Y != e[j].Y > p.Y && p.X < (e[j].X - e[i].X) * (p.Y - e[i].Y) / (e[j].Y - e[i].Y) + e[i].X) d = !d; return d; }
    /// <summary>Punkt mit dem größten Abstand zum Rand (auch bei L-förmigen Räumen innen).</summary>
    static Vector2 Innen(Vector2[] e)
    {
        Vector2 lo = e[0], hi = e[0], best = e[0]; foreach (var q in e) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); } var mitte = (lo + hi) / 2; var w = -1f; for (var y = 0; y <= 24; y++) for (var x = 0; x <= 24; x++) { var q = new Vector2(lo.X + (hi.X - lo.X) * x / 24, lo.Y + (hi.Y - lo.Y) * y / 24); if (!Drin(e, q)) continue; var d = Rand(e, q) - (q - mitte).Length() * .05f; if (d > w) (w, best) = (d, q); } return best;
    }
    static float Rand(Vector2[] e, Vector2 p) { var m = float.MaxValue; for (var i = 0; i < e.Length; i++) { var a = e[i]; var d = e[(i + 1) % e.Length] - a; var t = Math.Clamp(Vector2.Dot(p - a, d) / MathF.Max(1e-9f, d.LengthSquared()), 0, 1); m = MathF.Min(m, (a + d * t - p).Length()); } return m; }

    // ---------------- Räume ----------------

    /// <summary>Je Zelle die Raumnummer, −1 in einer Wand, 0 im Freien.</summary>
    short[] Karte(int g)
    {
        var k = new short[_w * _h]; var w = Plaene[g].Walls.Where(x => x.Length > 1).Select(x => (A: V(x.X1, x.Y1), D: new Vector2((float)x.Dir.X, (float)x.Dir.Y), L: (float)x.Length / 100, H: (float)x.Thickness / 200)).ToArray(); void Fuellen(Vector2 lo, Vector2 hi, Func<Vector2, bool> drin, short wert) { int x0 = Math.Max(0, (int)((lo.X - _lo.X) / _zelle)), x1 = Math.Min(_w - 1, (int)((hi.X - _lo.X) / _zelle) + 1), y0 = Math.Max(0, (int)((lo.Y - _lo.Y) / _zelle)), y1 = Math.Min(_h - 1, (int)((hi.Y - _lo.Y) / _zelle) + 1); for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++) if (drin(_lo + new Vector2(x + .5f, y + .5f) * _zelle)) k[y * _w + x] = wert; }
        foreach (var (a, d, l, h) in w) { var b = a + d * l; var r = new Vector2(h + .01f); Fuellen(Vector2.Min(a, b) - r, Vector2.Max(a, b) + r, q => { var t = Vector2.Dot(q - a, d); return t >= -.001f && t <= l && MathF.Abs(Vector2.Dot(q - a, new(-d.Y, d.X))) <= h; }, -1); } foreach (var r in Raeume.Where(r => r.Geschoss == g)) Fuellen(r.Ecken.Aggregate(Vector2.Min), r.Ecken.Aggregate(Vector2.Max), q => Drin(r.Ecken, q), (short)r.Nr); return k;
    }
    public int RaumBei(int g, float x, float y) { int i = (int)MathF.Floor((x - _lo.X) / _zelle), j = (int)MathF.Floor((y - _lo.Y) / _zelle); return g < 0 || g >= _raumkarte.Length || i < 0 || j < 0 || i >= _w || j >= _h ? 0 : _raumkarte[g][j * _w + i]; }
    /// <summary>Tür- und Fensteröffnungen gehören für Licht und Anzeige zum Raum davor.</summary>
    void Durchgaenge()
    {
        void F(int g, Vector2 m, Vector2 l, Vector2 q, float breite, float dicke, Func<float, int> raum) { for (var s = -dicke / 2; s <= dicke / 2 + .001f; s += _zelle / 2) for (var t = -breite / 2; t <= breite / 2 + .001f; t += _zelle / 2) { var p = m + l * t + q * s; int i = (int)((p.X - _lo.X) / _zelle), j = (int)((p.Y - _lo.Y) / _zelle); if (i >= 0 && j >= 0 && i < _w && j < _h && _raumkarte[g][j * _w + i] == -1) _raumkarte[g][j * _w + i] = (short)Math.Max(0, raum(s)); } }
        foreach (var t in Tueren) { int R(int v) { var p = t.Mitte + t.Quer * v * (t.Dicke / 2 + .1f); return RaumBei(t.Geschoss, p.X, p.Y); } int a = R(1), b = R(-1); F(t.Geschoss, t.Mitte, t.Laengs, t.Quer, t.Breite, t.Dicke, s => a > 0 && (s > 0 || b <= 0) ? a : b); } foreach (var f in Fenster) F(f.Geschoss, f.Mitte, f.Laengs, f.Quer, f.Breite, f.Dicke, _ => f.Raum);
    }
    int GeschossBei(float y) { for (var g = Plaene.Count - 1; g > 0; g--) if (y >= Plaene[g].Elevation / 100 - .12) return g; return 0; }
    public int RaumVon(Vector3 p) { var g = GeschossBei(p.Y); return g == Plaene.Count - 1 && p.Y > Plaene[g].Elevation / 100 + _wand[g] + .05 ? 0 : RaumNah(g, p.X, p.Z); }
    /// <summary>Wie <see cref="RaumBei"/>, zählt aber auch Stellen in der Raumecke zum Raum.</summary>
    int RaumNah(int g, float x, float y) { var r = RaumBei(g, x, y); if (r > 0) return r; foreach (var (a, b) in new[] { (.05f, .05f), (-.05f, .05f), (.05f, -.05f), (-.05f, -.05f) }) if (RaumBei(g, x + a, y + b) is > 0 and var n) return n; return r; }

    // ---------------- Körper ----------------

    sealed class Teil { public readonly List<Vector3> P = [], N = []; public readonly List<Vector2> U = []; public readonly List<int> I = []; }
    sealed class Bau
    {
        public readonly Dictionary<string, Teil> Teile = [];
        public Teil T(string n) => Teile.TryGetValue(n, out var t) ? t : Teile[n] = new();
        public void Viereck(string n, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 no, float kachel = 1)
        {
            var t = T(n); var i = t.P.Count; foreach (var p in new[] { a, b, c, d }) { t.P.Add(p); t.N.Add(no); t.U.Add((MathF.Abs(no.Y) > .7f ? new Vector2(p.X, p.Z) : new Vector2(p.X * -no.Z + p.Z * no.X, -p.Y)) * kachel); } if (Vector3.Dot(Vector3.Cross(b - a, c - a), no) >= 0) t.I.AddRange([i, i + 1, i + 2, i, i + 2, i + 3]); else t.I.AddRange([i, i + 2, i + 1, i, i + 3, i + 2]);
        }
        /// <summary>Quader: Mitte und Achse im Plan, unten und oben in Metern.</summary>
        public void Quader(string n, Vector2 m, Vector2 a, float ha, float hb, float y0, float y1)
        {
            var b = new Vector2(-a.Y, a.X); Vector3 E(int i, int j, float y) { var q = m + a * ha * i + b * hb * j; return new(q.X, y, q.Y); } Vector3 A = new(a.X, 0, a.Y), B = new(b.X, 0, b.Y);
            Viereck(n, E(1, -1, y0), E(1, 1, y0), E(1, 1, y1), E(1, -1, y1), A); Viereck(n, E(-1, -1, y0), E(-1, 1, y0), E(-1, 1, y1), E(-1, -1, y1), -A); Viereck(n, E(-1, 1, y0), E(1, 1, y0), E(1, 1, y1), E(-1, 1, y1), B); Viereck(n, E(-1, -1, y0), E(1, -1, y0), E(1, -1, y1), E(-1, -1, y1), -B); Viereck(n, E(-1, -1, y1), E(1, -1, y1), E(1, 1, y1), E(-1, 1, y1), Vector3.UnitY); Viereck(n, E(-1, -1, y0), E(1, -1, y0), E(1, 1, y0), E(-1, 1, y0), -Vector3.UnitY);
        }
    }

    string Wandstoff(int raum) => raum <= 0 || Raeume[raum - 1].Art == "balkon" ? "fassade" : Raeume[raum - 1] is { Farbe.Length: > 0 } f ? "farbe:" + f.Farbe.ToUpperInvariant() : Raeume[raum - 1].Wand is "fliesen" or "tapete" ? "wand:" + Raeume[raum - 1].Wand : "farbe:#EAE8E2";

    void Wand(Bau b, int g, Wall w)
    {
        var L = (float)w.Length / 100; if (L < .01f) return; var h = (float)w.Thickness / 200; var H = (float)w.Height / 100; var z = (float)Plaene[g].Elevation / 100; var a = V(w.X1, w.Y1); var u = new Vector2((float)w.Dir.X, (float)w.Dir.Y); var q = new Vector2(-u.Y, u.X); Vector3 O(float t, float s, float y) { var p = a + u * t + q * s; return new(p.X, z + y, p.Y); } Vector3 U = new(u.X, 0, u.Y), Q = new(q.X, 0, q.Y);
        var offen = new List<(float S, float E, float Unten, float Oben, Opening O)>(); foreach (var o in Plaene[g].Openings.Where(o => o.WallId == w.Id).OrderBy(o => o.At)) { float s = MathF.Max(0, (float)(o.At - o.Width / 2) / 100), e = MathF.Min(L, (float)(o.At + o.Width / 2) / 100), un = (float)o.Sill / 100, ob = MathF.Min(H, (float)(o.Sill + o.Height) / 100); if (offen.Count > 0) s = MathF.Max(s, offen[^1].E); if (e - s > .2f && ob - un > .2f) offen.Add((s, e, un, ob, o)); }
        var br = new SortedSet<float> { 0, L }; foreach (var o in offen) { br.Add(o.S); br.Add(o.E); } foreach (var r in Raeume.Where(r => r.Geschoss == g)) foreach (var e in r.Ecken) { var t = Vector2.Dot(e - a, u); if (t > .01f && t < L - .01f && MathF.Abs(Vector2.Dot(e - a, q)) < h + .06f) br.Add(t); }
        var l = br.ToList(); for (var i = 0; i + 1 < l.Count; i++)
        {
            float s = l[i], e = l[i + 1], m = (s + e) / 2; if (e - s < .0005f) continue; var o = offen.FirstOrDefault(x => m > x.S && m < x.E); (float, float)[] hoch = o.O is null ? [(0, H)] : [(0, o.Unten), (o.Oben, H)];
            foreach (var (y0, y1) in hoch) { if (y1 - y0 < .001f) continue; foreach (var v in new[] { 1, -1 }) { var p = a + u * m + q * (h + .04f) * v; b.Viereck(Wandstoff(RaumBei(g, p.X, p.Y)), O(s, h * v, y0), O(e, h * v, y0), O(e, h * v, y1), O(s, h * v, y1), Q * v); } if (y0 > 0) b.Viereck("leibung", O(s, -h, y0), O(e, -h, y0), O(e, h, y0), O(s, h, y0), -Vector3.UnitY); b.Viereck("leibung", O(s, -h, y1), O(e, -h, y1), O(e, h, y1), O(s, h, y1), Vector3.UnitY); if (y0 < 1.9f && y1 > .3f) Bloecke.Add(new(g, a + u * m, u, (e - s) / 2, h)); }
        }
        foreach (var (t, n) in new[] { (0f, -1), (L, 1) }) b.Viereck("leibung", O(t, -h, 0), O(t, h, 0), O(t, h, H), O(t, -h, H), U * n);
        foreach (var o in offen)
        {
            foreach (var (t, n) in new[] { (o.S, 1), (o.E, -1) }) b.Viereck("leibung", O(t, -h, o.Unten), O(t, h, o.Unten), O(t, h, o.Oben), O(t, -h, o.Oben), U * n); var m = a + u * (o.S + o.E) / 2;
            if (o.O.Kind == "fenster") { int R(int v) { var p = m + q * (h + .1f) * v; return RaumBei(g, p.X, p.Y); } int r1 = R(1), r2 = R(-1); Fenster.Add(new(g, m, u, q, o.E - o.S, z + o.Unten, o.Oben - o.Unten, 2 * h, r1 > 0 ? r1 : Math.Max(0, r2), r1 > 0 ? q : -q)); if (o.Unten < .3f) Bloecke.Add(new(g, m, u, (o.E - o.S) / 2, .04f)); }
            else { b.Viereck("schwelle", O(o.S, -h, -.001f), O(o.E, -h, -.001f), O(o.E, h, -.001f), O(o.S, h, -.001f), Vector3.UnitY); var t = new HausTuer(o.O.Id, g, m, u, q, o.E - o.S, o.Oben - o.Unten, 2 * h, z + o.Unten, o.O.HingeLeft, o.O.Inward ? 1 : -1); Tueren.Add(t); Bloecke.Add(new(g, m, u, t.Breite / 2, .05f, t.Id)); }
        }
    }

    void Raum(Bau b, HausRaum r)
    {
        void Flaeche(string n, float y, Vector3 no, HausTreppe? loch, float rand = .03f) { var dr = Dreiecke(Weiter(r.Ecken, rand)); foreach (var d in loch is null ? dr : dr.SelectMany(x => Ohne(x, loch))) { var t = b.T(n); var i = t.P.Count; foreach (var p in d) { t.P.Add(new(p.X, y, p.Y)); t.N.Add(no); t.U.Add(p); } var auf = Vector3.Cross(t.P[i + 1] - t.P[i], t.P[i + 2] - t.P[i]).Y > 0; t.I.AddRange(auf == no.Y > 0 ? [i, i + 1, i + 2] : [i, i + 2, i + 1]); } }
        Flaeche("boden:" + r.Belag, r.Boden, Vector3.UnitY, Treppen.FirstOrDefault(t => t.Geschoss == r.Geschoss - 1 && Drin(r.Ecken, t.Mitte))); if (r.Art == "balkon") return; Flaeche("decke", r.Boden + r.Hoehe, -Vector3.UnitY, Treppen.FirstOrDefault(t => t.Geschoss == r.Geschoss && Drin(r.Ecken, t.Mitte)));
        Flaeche("dach", r.Boden + MathF.Max(r.Hoehe, _wand[r.Geschoss]) + .15f, Vector3.UnitY, Treppen.FirstOrDefault(t => t.Geschoss == r.Geschoss && Drin(r.Ecken, t.Mitte)), .12f);
        for (var i = 0; i < 24; i++) { var (s0, c0) = MathF.SinCos(i * MathF.Tau / 24); var (s1, c1) = MathF.SinCos((i + 1) * MathF.Tau / 24); float y = r.Boden + r.Hoehe, R = .17f; Vector3 q0 = new(r.Mitte.X + c0 * R, y, r.Mitte.Y + s0 * R), q1 = new(r.Mitte.X + c1 * R, y, r.Mitte.Y + s1 * R), k = new(0, -.08f, 0); var n = r.Lampe ? "leuchte:an" : "leuchte:aus"; b.Viereck("leuchte:rand", q0, q1, q1 + k, q0 + k, Vector3.Normalize(new(c0 + c1, 0, s0 + s1))); var m = new Vector3(r.Mitte.X, y - .08f, r.Mitte.Y); b.Viereck(n, m, q0 + k, q1 + k, m, -Vector3.UnitY); }
        if (r.Belag == "fliesen") return; for (var i = 0; i < r.Ecken.Length; i++)
        {
            var a = r.Ecken[i]; var e = r.Ecken[(i + 1) % r.Ecken.Length]; var L = (e - a).Length(); if (L < .05f) continue; var u = (e - a) / L; var n = new Vector2(-u.Y, u.X); var stellen = new List<(float S, float E)>(); foreach (var t in Tueren.Where(t => t.Geschoss == r.Geschoss)) { var x = Vector2.Dot(t.Mitte - a, u); if (MathF.Abs(Vector2.Dot(t.Mitte - a, n)) < t.Dicke + .05f && MathF.Abs(Vector2.Dot(t.Laengs, u)) > .9f) stellen.Add((x - t.Breite / 2 - .06f, x + t.Breite / 2 + .06f)); } var pos = 0f; stellen.Add((L, L));
            foreach (var (s, en) in stellen.OrderBy(x => x.S)) { var bis = MathF.Min(s, L); if (bis - pos > .03f && RaumBei(r.Geschoss, (a + u * (pos + bis) / 2 - n * .06f).X, (a + u * (pos + bis) / 2 - n * .06f).Y) != 0) b.Quader("leiste", a + u * (pos + bis) / 2 + n * .007f, u, (bis - pos) / 2, .007f, r.Boden, r.Boden + .06f); pos = MathF.Max(pos, en); }
        }
    }
    /// <summary>Wände des Treppenlochs zwischen Decke und Boden darüber, dazu ein Geländer an den offenen Seiten.</summary>
    void Schacht(Bau b, HausTreppe t)
    {
        var o = (float)Plaene[t.Geschoss + 1].Elevation / 100; var u = Raeume.FirstOrDefault(r => r.Geschoss == t.Geschoss && Drin(r.Ecken, t.Mitte)) is { } r0 ? r0.Boden + r0.Hoehe : o - .2f; Vector2 s = t.Seite * t.Breite / 2, l = t.Rauf * t.Tiefe / 2; Vector2[] e = [t.Mitte - s - l, t.Mitte + s - l, t.Mitte + s + l, t.Mitte - s + l]; for (var i = 0; i < 4; i++) { var a = e[i]; var c = e[(i + 1) % 4]; var n = Vector2.Normalize(t.Mitte - (a + c) / 2); if (o - u > .01f) b.Viereck("leibung", new(a.X, u, a.Y), new(c.X, u, c.Y), new(c.X, o, c.Y), new(a.X, o, a.Y), new(n.X, 0, n.Y)); }
        foreach (var (a, c) in new[] { (e[0], e[1]), (e[1], e[2]), (e[3], e[0]) })
        {
            var L = (c - a).Length(); var d = (c - a) / L; var aus = Vector2.Normalize((a + c) / 2 - t.Mitte); if (RaumBei(t.Geschoss + 1, ((a + c) / 2 + aus * .12f).X, ((a + c) / 2 + aus * .12f).Y) <= 0) continue; b.Quader("holz", (a + c) / 2 + aus * .03f, d, L / 2 + .03f, .025f, o + .88f, o + .92f); var n = Math.Max(1, (int)MathF.Ceiling(L / .12f)); for (var i = 0; i <= n; i++) b.Quader("stab", a + d * (L * i / n) + aus * .03f, d, .007f, .007f, o, o + .88f);
        }
    }

    void FensterBau(Bau b, HausFenster f)
    {
        const float R = .065f; float y0 = f.Unten, y1 = f.Unten + f.Hoehe, w = f.Breite; b.Quader("rahmen", f.Mitte, f.Laengs, w / 2, .035f, y0, y0 + R); b.Quader("rahmen", f.Mitte, f.Laengs, w / 2, .035f, y1 - R, y1); foreach (var v in new[] { -1, 1 }) b.Quader("rahmen", f.Mitte + f.Laengs * v * (w / 2 - R / 2), f.Laengs, R / 2, .035f, y0 + R, y1 - R); if (w > 1.2f) b.Quader("rahmen", f.Mitte, f.Laengs, R / 2, .035f, y0 + R, y1 - R);
        Vector3 E(float t, float y) { var p = f.Mitte + f.Laengs * t; return new(p.X, y, p.Y); } b.Viereck("glas", E(-w / 2 + R, y0 + R), E(w / 2 - R, y0 + R), E(w / 2 - R, y1 - R), E(-w / 2 + R, y1 - R), new(f.Quer.X, 0, f.Quer.Y)); if (f.Unten > Plaene[f.Geschoss].Elevation / 100 + .3f) foreach (var v in new[] { -1, 1 }) b.Quader("bank", f.Mitte + f.Quer * v * (f.Dicke / 2 + .02f), f.Laengs, w / 2 + .03f, .07f, y0 - .02f, y0 + .004f);
        if (!Gardine(f)) return; var r = Raeume[f.Raum - 1]; var oben = MathF.Min(r.Boden + r.Hoehe - .02f, y1 + .22f); var unten = GardineUnten(f); var m = f.Mitte + f.NachInnen * (f.Dicke / 2 + .13f); foreach (var v in new[] { -1, 1 }) { const int N = 60; var B = w * .42f; Vector3 G(int i, float y) { var t = i / (float)N; var p = m + f.Laengs * v * (w / 2 + .15f - B * t) + f.NachInnen * .022f * MathF.Sin(t * 52 + v); return new(p.X, y, p.Y); } for (var i = 0; i < N; i++) { var n = Vector3.Normalize(Vector3.Cross(G(i + 1, 0) - G(i, 0), Vector3.UnitY)); if (Vector2.Dot(new(n.X, n.Z), f.NachInnen) < 0) n = -n; b.Viereck("gardine", G(i, unten), G(i + 1, unten), G(i + 1, oben), G(i, oben), n); } } b.Quader("stab", m, f.Laengs, w / 2 + .22f, .01f, oben, oben + .02f);
    }
    public bool Gardine(HausFenster f) => P.Gardinen && f.Raum > 0 && Raeume[f.Raum - 1].Art is "wohnen" or "schlafen" or "kind" or "arbeiten" or "essen";
    /// <summary>Bodenlang, oder bis zur Fensterbank, wenn davor ein Möbel steht.</summary>
    public float GardineUnten(HausFenster f) { var m = f.Mitte + f.NachInnen * (f.Dicke / 2 + .13f); return Plaene[f.Geschoss].Items.Any(i => i.Type != "teppich" && Enumerable.Range(-4, 9).Any(k => ImMoebel(i, m + f.Laengs * k / 8f * (f.Breite + .3f), .04f))) ? f.Unten - .04f : Raeume[f.Raum - 1].Boden + .02f; }
    static bool ImMoebel(Item i, Vector2 p, float rand) { var (s, v) = Achsen(i.Rot); var d = p - V(i.X, i.Y); return MathF.Abs(Vector2.Dot(d, s)) < i.W / 200 + rand && MathF.Abs(Vector2.Dot(d, v)) < i.D / 200 + rand; }

    static void Zarge(Bau b, HausTuer t) { foreach (var v in new[] { -1, 1 }) { b.Quader("rahmen", t.Mitte + t.Laengs * v * (t.Breite / 2 - .01f), t.Laengs, .01f, t.Dicke / 2 + .01f, t.Boden, t.Boden + t.Hoehe); foreach (var s in new[] { -1, 1 }) b.Quader("rahmen", t.Mitte + t.Laengs * v * (t.Breite / 2 + .025f) + t.Quer * s * (t.Dicke / 2 + .006f), t.Laengs, .035f, .006f, t.Boden, t.Boden + t.Hoehe + .06f); } b.Quader("rahmen", t.Mitte, t.Laengs, t.Breite / 2, t.Dicke / 2 + .01f, t.Boden + t.Hoehe - .02f, t.Boden + t.Hoehe); foreach (var s in new[] { -1, 1 }) b.Quader("rahmen", t.Mitte + t.Quer * s * (t.Dicke / 2 + .006f), t.Laengs, t.Breite / 2 - .01f, .006f, t.Boden + t.Hoehe, t.Boden + t.Hoehe + .06f); }
    /// <summary>Angel und Richtung des Türblatts. Offen 0 bis 1 entspricht 0° bis 88°.</summary>
    public static (Vector2 Angel, Vector2 Blatt) Blattlage(HausTuer t, float offen) { var l = t.AngelLinks ? t.Laengs : -t.Laengs; var q = t.Quer * t.Seite; var (s, c) = MathF.SinCos(offen * 88 * MathF.PI / 180); return (t.Mitte - l * (t.Breite / 2 - .02f) + q * (t.Dicke / 2 - .02f), l * c + q * s); }
    public static List<Netz3> TuerNetze(HausTuer t, float offen)
    {
        var (a, r) = Blattlage(t, offen); var b = new Bau(); var B = t.Breite - .038f; b.Quader("tuer", a + r * B / 2, r, B / 2, .02f, t.Boden + .006f, t.Boden + t.Hoehe - .019f); var n = new Vector2(-r.Y, r.X); foreach (var v in new[] { -1, 1 }) { var g = a + r * (B - .06f) + n * v * .02f; b.Quader("griff", g + n * v * .004f, r, .018f, .004f, t.Boden + .95f, t.Boden + 1.12f); b.Quader("griff", g + n * v * .03f, r, .009f, .024f, t.Boden + 1.041f, t.Boden + 1.059f); b.Quader("griff", g + n * v * .05f - r * .055f, r, .065f, .009f, t.Boden + 1.041f, t.Boden + 1.059f); }
        return [.. b.Teile.Select(x => new Netz3 { Name = x.Key, P = [.. x.Value.P], N = [.. x.Value.N], Uv = [.. x.Value.U], I = [.. x.Value.I], A = Stoff(x.Key) })];
    }

    readonly List<Netz3> _moebel = []; readonly List<HausBlock> _steht = [];
    void Moebel(Bau b, int g, Item i, Func<string, IReadOnlyList<Netz3>?> quelle)
    {
        var m = V(i.X, i.Y); var (s, v) = Achsen(i.Rot); var lauf = Treppen.FirstOrDefault(t => t.Id == i.Id && t.Geschoss == g); var z = (float)Plaene[g].Elevation / 100; var h = lauf?.Hub ?? (float)(FurnitureCatalog.Get(i.Type ?? "")?.H ?? 60) / 100; if (lauf is null && i.Type != "teppich") { Bloecke.Add(new(g, m, s, (float)i.W / 200, (float)i.D / 200)); _steht.Add(Bloecke[^1]); } if (quelle(i.Type ?? "") is not { Count: > 0 } n) return;
        Vector3 lo = new(1e9f), hi = new(-1e9f); foreach (var q in n) foreach (var p in q.P) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } var d = Vector3.Max(hi - lo, new(1e-4f)); var c = (lo + hi) / 2; float sx = (float)i.W / 100 / d.X, sz = (float)i.D / 100 / d.Z, sy = lauf is null ? (sx + sz) / 2 : h / d.Y; if (i.Mirror) sx = -sx;
        foreach (var q in n) _moebel.Add(new() { Name = "moebel:" + i.Type, Uv = q.Uv, A = q.A, I = i.Mirror ? [.. Enumerable.Range(0, q.I.Length / 3).SelectMany(k => new[] { q.I[k * 3], q.I[k * 3 + 2], q.I[k * 3 + 1] })] : q.I, P = [.. q.P.Select(p => { var e = m + s * (p.X - c.X) * sx + v * (p.Z - c.Z) * sz; return new Vector3(e.X, z + (p.Y - lo.Y) * sy, e.Y); })], N = [.. q.N.Select(p => { var e = s * (p.X / sx) + v * (p.Z / sz); var r = new Vector3(e.X, p.Y / sy, e.Y); return r.LengthSquared() > 1e-12f ? Vector3.Normalize(r) : Vector3.UnitY; })] });
    }

    /// <summary>Umriss um ein kleines Stück nach außen, damit Boden und Decke in die Wand reichen.</summary>
    static Vector2[] Weiter(Vector2[] e, float d)
    {
        var r = new Vector2[e.Length]; for (var i = 0; i < e.Length; i++) { Vector2 a = e[i] - e[(i + e.Length - 1) % e.Length], b = e[(i + 1) % e.Length] - e[i]; a = a.LengthSquared() > 1e-10f ? Vector2.Normalize(a) : b.LengthSquared() > 1e-10f ? Vector2.Normalize(b) : default; b = b.LengthSquared() > 1e-10f ? Vector2.Normalize(b) : a; Vector2 n = new(a.Y, -a.X), m = new(b.Y, -b.X); r[i] = e[i] + (n + m) * (d / MathF.Max(.5f, 1 + Vector2.Dot(n, m))); } return r;
    }
    static List<Vector2[]> Dreiecke(Vector2[] e)
    {
        var l = e.ToList(); var r = new List<Vector2[]>(); static float K(Vector2 a, Vector2 b, Vector2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); var sperre = 0;
        while (l.Count > 3 && sperre < l.Count) { var ok = false; for (var i = 0; i < l.Count; i++) { Vector2 a = l[(i + l.Count - 1) % l.Count], b = l[i], c = l[(i + 1) % l.Count]; var k = K(a, b, c); if (MathF.Abs(k) < 1e-7f) { l.RemoveAt(i); ok = true; break; } if (k < 0 || l.Any(p => p != a && p != b && p != c && K(a, b, p) >= 0 && K(b, c, p) >= 0 && K(c, a, p) >= 0)) continue; r.Add([a, b, c]); l.RemoveAt(i); ok = true; break; } if (!ok) break; } if (l.Count == 3) r.Add([.. l]); return r;
    }
    /// <summary>Dreieck ohne die Fläche der Treppe.</summary>
    static IEnumerable<Vector2[]> Ohne(Vector2[] d, HausTreppe t)
    {
        var rest = d.ToList(); foreach (var (n, w) in new[] { (t.Seite, t.Breite / 2), (-t.Seite, t.Breite / 2), (t.Rauf, t.Tiefe / 2), (-t.Rauf, t.Tiefe / 2) })
        {
            float A(Vector2 p) => Vector2.Dot(p - t.Mitte, n) - w; List<Vector2> Teil(int v) { var o = new List<Vector2>(); for (var i = 0; i < rest.Count; i++) { Vector2 a = rest[i], b = rest[(i + 1) % rest.Count]; float x = A(a) * v, y = A(b) * v; if (x >= 0) o.Add(a); if (x >= 0 != y >= 0) o.Add(Vector2.Lerp(a, b, x / (x - y))); } return o; } var aus = Teil(1); rest = Teil(-1); for (var i = 1; i + 1 < aus.Count; i++) yield return [aus[0], aus[i], aus[i + 1]]; if (rest.Count < 3) yield break;
        }
    }

    // ---------------- Stoffe ----------------

    static Vector3 F(string hex) { var (r, g, b) = MaterialKern.Linear(hex); return new(r, g, b); }
    static Anstrich Stoff(string n) => n switch { "fassade" => new(F("#D6D0C4"), Rau: .95f), "decke" => new(F("#EFEEEA"), Rau: .95f), "dach" => new(F("#77736C"), Rau: .95f), "leibung" => new(F("#E6E4DE"), Rau: .9f), "schwelle" => new(F("#8B8175"), Rau: .6f), "rahmen" or "leiste" => new(F("#ECEBE7"), Rau: .4f), "tuer" => new(F("#E9E7E1"), Rau: .4f), "bank" => new(F("#B9B5AD"), Rau: .35f), "glas" => new(F("#BFD0D2"), Rau: .1f, Deckung: .07f), "gardine" => new(F("#F1EEE6"), Rau: 1, Deckung: .62f), "griff" or "stab" => new(F("#A7A6A3"), Rau: .35f, Metall: 1), "holz" => new(F("#9A7450"), Rau: .5f), "leuchte:an" => new(F("#FFFFFF"), Leuchten: new(1, .83f, .62f)), "leuchte:aus" or "leuchte:rand" => new(F("#EDEBE6"), Rau: .5f), "gelaende" => new(F("#66734C"), Rau: 1), _ when n.StartsWith("farbe:", StringComparison.Ordinal) => new(F(n[6..]), Rau: .92f), _ => new(F("#B8A98F"), Rau: .7f) };
    Anstrich Anstrich(string n, int px)
    {
        if (n == "wand:tapete") return new(F("#CDC3AE"), Rau: .85f); if (!n.StartsWith("boden:", StringComparison.Ordinal) && n != "wand:fliesen") return Stoff(n);
        if (!_textur.TryGetValue(n, out var t)) { var k = _fertig.GetOrAdd((n, px), x => MaterialRechner.Rechnen(Boden(x.N), x.Px)); _karten[n] = k; var q = new byte[k.N * k.N * 4]; for (var i = 0; i < k.N * k.N; i++) { q[i * 4] = k.Farbe[i * 3]; q[i * 4 + 1] = k.Farbe[i * 3 + 1]; q[i * 4 + 2] = k.Farbe[i * 3 + 2]; q[i * 4 + 3] = 255; } t = _textur[n] = new(k.N, k.N, q); } return new(Vector3.One, t, Rau: n is "boden:fliesen" or "wand:fliesen" ? .25f : n == "boden:teppich" ? 1 : .45f);
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<(string N, int Px), MatKarten> _fertig = new();
    /// <summary>Belag als Material aus dem Studio „Materialien &amp; Texturen“, Kachel mit echtem Maß.</summary>
    static MatProjekt Boden(string n)
    {
        var p = new MatProjekt { Cm = 200 }; MatEbene E(string a) => MaterialKern.Anfuegen(p, a); switch (n)
        {
            case "boden:fliesen": p.Cm = 120; var f = E("ziegel"); (f.Farbe, f.Farbe2, f.Groesse, f.Groesse2, f.Fuge, f.Tiefe, f.Rauheit, f.Streuung, f.Verband) = ("#C9C5BC", "#8F8A80", 597, 597, 3, 1, .3, .08, 0); break;
            case "wand:fliesen": p.Cm = 120; var w = E("ziegel"); (w.Farbe, w.Farbe2, w.Groesse, w.Groesse2, w.Fuge, w.Tiefe, w.Rauheit, w.Streuung, w.Verband) = ("#E2E2DD", "#B4B0A8", 297, 297, 3, 1, .16, .04, 0); break;
            case "boden:teppich": p.Cm = 50; var t = E("stoff"); (t.Farbe, t.Farbe2) = ("#8E8A82", "#7F7A72"); break;
            default: var h = E("holz"); if (n == "boden:laminat") { h.Farbe = "#C6A57C"; h.Farbe2 = "#A98760"; } else if (n == "boden:vinyl") { h.Farbe = "#A39C92"; h.Farbe2 = "#857E75"; } break;
        }
        return p;
    }

    // ---------------- Licht ----------------

    float[] _innen = [], _flaeche = []; HausFenster[][] _fenster = [];
    void Licht() { _fenster = [.. Raeume.Select(r => Fenster.Where(f => f.Raum == r.Nr).ToArray())]; _flaeche = [.. Raeume.Select(r => { float u = 0; for (var i = 0; i < r.Ecken.Length; i++) u += (r.Ecken[(i + 1) % r.Ecken.Length] - r.Ecken[i]).Length(); return 2 * r.Flaeche + u * r.Hoehe; })]; _innen = new float[Raeume.Count]; _moebelBloecke = [.. Plaene.Select((_, g) => _steht.Where(b => b.Geschoss == g).ToArray())]; Nachbarn(); }
    /// <summary>Himmelslicht an einem Punkt als Anteil vom Freien: direktes Licht aus den Fenstern des Raums plus Aufhellung durch die Wände. Näherung für die Vorschau.</summary>
    public float Himmelsanteil(Vector3 p, int raum, float[]? innen = null)
    {
        if (raum == 0) return 1; if (raum < 0) return .01f; var r = Raeume[raum - 1]; if (r.Art == "balkon") return 1; var s = .002f + (innen ?? _innen)[raum - 1]; foreach (var f in _fenster[raum - 1]) { var m = new Vector3(f.Mitte.X, f.Unten + f.Hoehe / 2, f.Mitte.Y); var d = p - m; var d2 = d.LengthSquared(); var c = (d.X * f.NachInnen.X + d.Z * f.NachInnen.Y) / MathF.Sqrt(d2 + 1e-6f); if (c > 0) s += .32f * f.Breite * f.Hoehe * c / (d2 + f.Breite * f.Hoehe * .5f); } return MathF.Min(1, s) * Kontakt(p, r);
    }
    /// <summary>Weicher Schatten am Boden unter und neben Möbeln.</summary>
    float Kontakt(Vector3 p, HausRaum r)
    {
        if (p.Y - r.Boden > .12f) return 1; var k = 1f; foreach (var b in _moebelBloecke[r.Geschoss]) { var d = new Vector2(p.X, p.Z) - b.Mitte; if (MathF.Abs(d.X) + MathF.Abs(d.Y) > b.Ha + b.Hb + .5f) continue; float x = MathF.Abs(Vector2.Dot(d, b.A)) - b.Ha, y = MathF.Abs(Vector2.Dot(d, new(-b.A.Y, b.A.X))) - b.Hb, a = MathF.Max(x, y) > 0 ? new Vector2(MathF.Max(x, 0), MathF.Max(y, 0)).Length() : MathF.Max(x, y); var t = Math.Clamp((a + .12f) / .32f, 0, 1); k *= .45f + .55f * t * t * (3 - 2 * t); } return k;
    }
    HausBlock[][] _moebelBloecke = [];
    /// <summary>Räume ohne Fenster bekommen etwas Licht aus dem hellsten Raum nebenan (Tür oder Treppe).</summary>
    public List<(int Raum, int Von)> Dunkel { get; } = [];
    void Nachbarn() { void P(int a, int b) { if (a > 0 && b > 0 && a != b) foreach (var (i, j) in new[] { (a, b), (b, a) }) if (_fenster[i - 1].Length == 0 && Raeume[j - 1].Art != "balkon") Dunkel.Add((i, j)); } foreach (var t in Tueren) { Vector2 a = t.Mitte + t.Quer * (t.Dicke / 2 + .1f), b = t.Mitte - t.Quer * (t.Dicke / 2 + .1f); P(RaumBei(t.Geschoss, a.X, a.Y), RaumBei(t.Geschoss, b.X, b.Y)); } foreach (var t in Treppen) P(RaumBei(t.Geschoss, t.Mitte.X, t.Mitte.Y), RaumBei(t.Geschoss + 1, t.Mitte.X, t.Mitte.Y)); }
    static Vector3 Sonnenfarbe(double hoehe) { if (hoehe < -.5) return default; var e = Math.Max(hoehe, 0); var m = (float)(1 / (Math.Sin(e * Math.PI / 180) + .50572 * Math.Pow(e + 6.07995, -1.6364))); return 9 * new Vector3(MathF.Exp(-m * .1f), MathF.Exp(-m * .15f), MathF.Exp(-m * .28f)) * Math.Clamp((float)hoehe + .5f, 0, 1); }
    /// <summary>Sonne und Himmel für eine Höhe, gleiche Werte für Vorschau und HTML.</summary>
    public static (Vector3 Sonne, Vector3 Himmel) Tageslicht(double hoehe) { var t = Math.Clamp(((float)hoehe + 8) / 28, 0, 1); t = t * t * (3 - 2 * t); return (Sonnenfarbe(hoehe), Vector3.Lerp(new(.0012f, .0016f, .003f), new(1.84f, 1.93f, 2.06f), t * t)); }
    public static Vector3 Lampenlicht(HausRaum r) => new Vector3(.34f, .295f, .235f) * MathF.Sqrt(MathF.Max(4, r.Flaeche) / 12);
    public float Wandhoehe(int g) => _wand[g]; public float Oberflaeche(HausRaum r) => _flaeche[r.Nr - 1];
    public Licht3 LichtBei((double Hoehe, double Richtung) so, Vector3 kamera)
    {
        var (sonne, himmel) = Tageslicht(so.Hoehe); var zur = so.Hoehe > -.5 ? Rundgang.ZurSonne(so, Nord) : default; var hl = MathF.Max(1e-4f, (himmel.X + himmel.Y + himmel.Z) / 3);
        for (var i = 0; i < Raeume.Count; i++) { float fl = 0; foreach (var f in _fenster[i]) fl += f.Breite * f.Hoehe * (hl * .5f + (sonne.X + sonne.Y + sonne.Z) / 3 * MathF.Max(0, -(zur.X * f.NachInnen.X + zur.Z * f.NachInnen.Y)) * (Gardine(f) ? .6f : 1)); _innen[i] = MathF.Min(.5f, fl * .9f / (_flaeche[i] * hl)); }
        foreach (var (i, j) in Dunkel) _innen[i - 1] = MathF.Max(_innen[i - 1], .3f * (_fenster[j - 1].Length > 0 ? _innen[j - 1] + .01f : 0)); var la = Raeume.Where(r => r.Lampe && r.Art != "balkon").Select(r => new Lampe3(new(r.Mitte.X, r.Boden + r.Hoehe - .25f, r.Mitte.Y), Lampenlicht(r), r.Nr)).ToList(); var ra = RaumVon(kamera); var e = hl * (ra > 0 ? MathF.Pow(Himmelsanteil(kamera, ra), .25f) * MathF.Pow(Himmelsanteil(new(Raeume[ra - 1].Mitte.X, kamera.Y, Raeume[ra - 1].Mitte.Y), ra), .75f) * .75f : 1) + (ra > 0 ? 0 : .3f * (sonne.X + sonne.Y + sonne.Z) / 3); foreach (var l in la) if (l.Raum == ra) e += l.Licht.X * .28f; e = MathF.Max(e, .0035f);
        var innen = (float[])_innen.Clone(); return new() { ZurSonne = zur, Sonne = sonne, Himmel = himmel, Boden = himmel * .62f, Oben = himmel * new Vector3(.2f, .32f, .5f) * .55f / e * .5f, Horizont = himmel * .42f / e * .5f, Belichtung = .5f / e, Lampen = la, Raum = RaumVon, HimmelAnteil = p => Himmelsanteil(p, RaumVon(p), innen) };
    }

    // ---------------- Gehen ----------------

    public float Bodenhoehe(Stand s) => (float)Plaene[s.Geschoss].Elevation / 100 + (s.Treppe is { } t && Treppen.FirstOrDefault(x => x.Id == t) is { } q ? Math.Clamp(q.Lage(new(s.X, s.Y)).T, 0, 1) * q.Hub : 0);
    public Vector3 Auge(Stand s) => new(s.X, Bodenhoehe(s) + (float)P.Auge, s.Y);
    static float Eindringen(HausBlock b, Vector2 p, float r, out Vector2 weg)
    {
        var d = p - b.Mitte; var q = new Vector2(-b.A.Y, b.A.X); float x = Vector2.Dot(d, b.A), y = Vector2.Dot(d, q), cx = Math.Clamp(x, -b.Ha, b.Ha), cy = Math.Clamp(y, -b.Hb, b.Hb); if (x == cx && y == cy) { float ex = b.Ha - MathF.Abs(x), ey = b.Hb - MathF.Abs(y); weg = ex < ey ? b.A * (x < 0 ? -1 : 1) : q * (y < 0 ? -1 : 1); return MathF.Min(ex, ey) + r; } var v = new Vector2(x - cx, y - cy); var l = v.Length(); weg = l > 1e-9f ? (b.A * v.X + q * v.Y) / l : b.A; return r - l;
    }
    /// <summary>Ist an dieser Stelle Platz für eine Person? Türen zählen nur, wenn sie nicht in <paramref name="offen"/> stehen; null heißt: alle offen.</summary>
    public bool Frei(int g, Vector2 p, float r = Koerper, IReadOnlySet<string>? offen = null)
    {
        foreach (var b in Bloecke) if (b.Geschoss == g && (b.Tuer is null || offen is not null && !offen.Contains(b.Tuer)) && Eindringen(b, p, r, out _) > .001f) return false; foreach (var t in Treppen) if (t.Geschoss == g || t.Geschoss == g - 1) { var (s, l) = t.Lage(p); if (MathF.Abs(s) < t.Breite / 2 + r * .6f && l > 0 && l < 1) return false; } return true;
    }
    /// <summary>Ein Schritt. Wände, Möbel und geschlossene Türen halten auf, an Wänden gleitet man entlang. <paramref name="an"/> nennt eine berührte Tür.</summary>
    public Stand Gehen(Stand von, Vector2 weg, IReadOnlySet<string> offen, out string? an)
    {
        an = null; if (!float.IsFinite(weg.X + weg.Y)) return von; var l = weg.Length(); if (l > 2) weg *= 2 / l; var n = Math.Max(1, (int)MathF.Ceiling(weg.Length() / .05f)); var s = von; for (var i = 0; i < n; i++) s = Schritt(s, weg / n, offen, ref an); return s;
    }
    Stand Schritt(Stand s, Vector2 w, IReadOnlySet<string> offen, ref string? an)
    {
        var alt = new Vector2(s.X, s.Y); var p = alt + w; if (s.Treppe is { } id)
        {
            if (Treppen.FirstOrDefault(x => x.Id == id) is not { } t) return s with { Treppe = null }; var (q, _) = t.Lage(p); var rand = MathF.Max(.02f, t.Breite / 2 - Koerper); p += t.Seite * (Math.Clamp(q, -rand, rand) - q); var l = t.Lage(p).T; if (l is >= 0 and <= 1) return new(s.Geschoss, p.X, p.Y, id); var g = l > 1 ? t.Geschoss + 1 : t.Geschoss; return Stoesst(g, p, offen) ? s : new(g, p.X, p.Y);
        }
        for (var k = 0; k < 5; k++) { var frei = true; foreach (var b in Bloecke) { if (b.Geschoss != s.Geschoss || b.Tuer is not null && offen.Contains(b.Tuer)) continue; var e = Eindringen(b, p, Koerper, out var r); if (e <= .001f) continue; if (b.Tuer is not null) an = b.Tuer; p += r * e; frei = false; } if (frei) break; if (k == 4) return s; } if ((p - alt).Length() > .3f) return s;
        foreach (var t in Treppen) { if (t.Geschoss != s.Geschoss && t.Geschoss != s.Geschoss - 1) continue; var (q, l) = t.Lage(p); if (MathF.Abs(q) >= t.Breite / 2 + .05f || l is <= 0 or >= 1) continue; var rauf = t.Geschoss == s.Geschoss; return (rauf ? l < Auf : l > 1 - Auf) && MathF.Abs(q) < t.Breite / 2 ? new(t.Geschoss, p.X, p.Y, t.Id) : s; } return new(s.Geschoss, p.X, p.Y);
    }
    bool Stoesst(int g, Vector2 p, IReadOnlySet<string> offen) => Bloecke.Any(b => b.Geschoss == g && (b.Tuer is null || !offen.Contains(b.Tuer)) && Eindringen(b, p, Koerper * .5f, out _) > .001f);
    public HausTuer? NaechsteTuer(Stand s, float weite = 1.6f) => Tueren.Where(t => t.Geschoss == s.Geschoss).OrderBy(t => (t.Mitte - new Vector2(s.X, s.Y)).Length()).FirstOrDefault(t => (t.Mitte - new Vector2(s.X, s.Y)).Length() < weite);
    /// <summary>Freie Stelle möglichst nah am Wunschort.</summary>
    public Stand FreierStand(int g, Vector2 p) { g = Math.Clamp(g, 0, Plaene.Count - 1); for (var r = 0f; r < 6; r += .1f) { var n = Math.Max(1, (int)(r * 40)); for (var i = 0; i < n; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / n); var q = p + new Vector2(c, s) * r; if (Frei(g, q)) return new(g, q.X, q.Y); } } return new(g, p.X, p.Y); }

    HashSet<(int, int, int)>? _erreichbar;
    /// <summary>Kommt man von einer Tür aus zu Fuß hierher? Ohne Türen zählt alles als erreichbar.</summary>
    public bool Erreichbar(int g, Vector2 p)
    {
        (int, int, int) K(int e, Vector2 q) => (e, (int)MathF.Round(q.X * 10), (int)MathF.Round(q.Y * 10)); if (_erreichbar is null) { var s = new HashSet<(int, int, int)>(); var l = new Queue<(int G, int X, int Y)>(); foreach (var t in Tueren) if (Frei(t.Geschoss, t.Mitte, Koerper) && s.Add(K(t.Geschoss, t.Mitte))) l.Enqueue(K(t.Geschoss, t.Mitte)); while (l.TryDequeue(out var k)) foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var n = (k.G, k.X + x, k.Y + y); var q = new Vector2(n.Item2 / 10f, n.Item3 / 10f); if (q.X > _lo.X && q.Y > _lo.Y && q.X < _lo.X + _w * _zelle && q.Y < _lo.Y + _h * _zelle && !s.Contains(n) && Frei(k.G, q, Koerper + .03f)) { s.Add(n); l.Enqueue(n); } } _erreichbar = s; }
        return Tueren.All(t => t.Geschoss != g) || _erreichbar.Contains(K(g, p));
    }
    public (float X, float Y, float Blick) BesterBlick(HausRaum r)
    {
        var best = (W: float.MinValue, P: r.Mitte, D: new Vector2(0, -1)); foreach (var e in r.Ecken) for (var k = 0; k < 4; k++) { var zur = r.Mitte - e; var L = zur.Length(); if (L < .2f) continue; var p = e + zur / L * MathF.Min(L, .5f + k * .25f); if (!Drin(r.Ecken, p) || !Frei(r.Geschoss, p, .3f) || !Erreichbar(r.Geschoss, p)) continue; var d = Vector2.Normalize(r.Mitte - p + zur * .01f); var w = (r.Mitte - p).Length() - k * .1f; foreach (var f in Fenster.Where(f => f.Raum == r.Nr)) w += Vector2.Dot(Vector2.Normalize(f.Mitte - p), d) * .6f; foreach (var t in Tueren.Where(t => t.Geschoss == r.Geschoss)) { var (a, b) = Blattlage(t, 1); var v = a + b * t.Breite / 2 - p; if (v.Length() < 1.3f && Drin(r.Ecken, a + b * t.Breite / 2) && Vector2.Dot(v, d) > -.1f) w -= 2; } if (w > best.W) best = (w, p, d); } if (best.W == float.MinValue) { var s = FreierStand(r.Geschoss, r.Mitte); best.P = new(s.X, s.Y); } return (best.P.X, best.P.Y, Grad(best.D));
    }
    public static float Grad(Vector2 d) => (MathF.Atan2(d.X, -d.Y) * 180 / MathF.PI + 360) % 360;
    public static Vector2 Richtung(double grad) { var (s, c) = Math.SinCos(grad * Math.PI / 180); return new((float)s, (float)-c); }
    public static Kamera3 Kamera(Vector3 auge, double blick, double neigung, float hoch = 1.0f) { var d = Richtung(blick); var n = (float)(neigung * Math.PI / 180); return new(auge, auge + new Vector3(d.X * MathF.Cos(n), MathF.Sin(n), d.Y * MathF.Cos(n)), hoch); }

    // ---------------- Kamerafahrt ----------------

    /// <summary>Weg durch Türen und über Treppen, ohne Wände und Möbel zu berühren. Null, wenn es keinen gibt.</summary>
    public List<Stand>? Weg(Stand von, Stand nach)
    {
        const float Z = .1f; int w = (int)(_w * _zelle / Z) + 1, h = (int)(_h * _zelle / Z) + 1; if ((long)w * h * Plaene.Count > 12_000_000) return null; var frei = new Dictionary<int, bool>(); int K(int g, Vector2 p) => g * w * h + Math.Clamp((int)((p.Y - _lo.Y) / Z), 0, h - 1) * w + Math.Clamp((int)((p.X - _lo.X) / Z), 0, w - 1); Vector2 O(int k) { k %= w * h; return _lo + new Vector2(k % w + .5f, k / w + .5f) * Z; } bool F(int k) => frei.TryGetValue(k, out var f) ? f : frei[k] = Frei(k / (w * h), O(k), Koerper + .03f);
        int Nah(Stand s) { var p = new Vector2(s.X, s.Y); for (var r = 0; r < 12; r++) for (var y = -r; y <= r; y++) for (var x = -r; x <= r; x++) if (Math.Max(Math.Abs(x), Math.Abs(y)) == r && F(K(s.Geschoss, p + new Vector2(x, y) * Z))) return K(s.Geschoss, p + new Vector2(x, y) * Z); return -1; }
        int a = Nah(von), z = Nah(nach); if (a < 0 || z < 0) return null; var st = new Dictionary<int, (int K, HausTreppe T)>(); foreach (var t in Treppen) { var u = Nah(new(t.Geschoss, (t.Mitte - t.Rauf * (t.Tiefe / 2 + .35f)).X, (t.Mitte - t.Rauf * (t.Tiefe / 2 + .35f)).Y)); var o = Nah(new(t.Geschoss + 1, (t.Mitte + t.Rauf * (t.Tiefe / 2 + .35f)).X, (t.Mitte + t.Rauf * (t.Tiefe / 2 + .35f)).Y)); if (u >= 0 && o >= 0) { st[u] = (o, t); st[o] = (u, t); } }
        var ko = new Dictionary<int, float> { [a] = 0 }; var her = new Dictionary<int, int>(); var q = new PriorityQueue<int, float>(); q.Enqueue(a, 0); var fertig = new HashSet<int>(); var gleich = Treppen.Count == 0; while (q.TryDequeue(out var k, out _))
        {
            if (k == z) break; if (!fertig.Add(k)) continue; var g = k / (w * h); int x = k % (w * h) % w, y = k % (w * h) / w; void Hin(int n, float c) { c += ko[k]; if (ko.TryGetValue(n, out var alt) && alt <= c) return; ko[n] = c; her[n] = k; q.Enqueue(n, c + (gleich ? (O(n) - O(z)).Length() : 0)); }
            for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++) { if (dx == 0 && dy == 0 || x + dx < 0 || y + dy < 0 || x + dx >= w || y + dy >= h) continue; var n = k + dy * w + dx; if (F(n) && (dx == 0 || dy == 0 || F(k + dx) && F(k + dy * w))) { var p = O(n); Hin(n, (dx != 0 && dy != 0 ? 1.4142f : 1) * Z * (RaumBei(g, p.X, p.Y) == 0 ? 3 : Frei(g, p, Koerper + .18f) ? 1 : 1.6f)); } } if (st.TryGetValue(k, out var s)) Hin(s.K, 3.5f);
        }
        if (!ko.ContainsKey(z)) return null; var kette = new List<int> { z }; while (kette[^1] != a) kette.Add(her[kette[^1]]); kette.Reverse(); var r0 = new List<Stand> { von }; var stueck = new List<Vector2> { new(von.X, von.Y) }; var ge = von.Geschoss; void Fertig() { foreach (var p in Straffen(ge, stueck).Skip(1)) r0.Add(new(ge, p.X, p.Y)); }
        for (var i = 0; i < kette.Count; i++)
        {
            if (i > 0 && kette[i] / (w * h) != kette[i - 1] / (w * h)) { var t = st[kette[i - 1]].T; Fertig(); var rauf = kette[i] > kette[i - 1]; var e = t.Rauf * t.Tiefe * .499f * (rauf ? 1 : -1); r0.Add(new(t.Geschoss, (t.Mitte - e).X, (t.Mitte - e).Y, t.Id)); r0.Add(new(t.Geschoss, (t.Mitte + e).X, (t.Mitte + e).Y, t.Id)); ge = kette[i] / (w * h); stueck = [t.Mitte + e * 1.02f]; } stueck.Add(O(kette[i]));
        }
        stueck.Add(new(nach.X, nach.Y)); Fertig(); return r0;
    }
    List<Vector2> Straffen(int g, List<Vector2> l)
    {
        bool Sicht(Vector2 a, Vector2 b) { var n = Math.Max(1, (int)((b - a).Length() / .05f)); for (var i = 1; i < n; i++) if (!Frei(g, Vector2.Lerp(a, b, i / (float)n), Koerper + .02f)) return false; return true; } var r = new List<Vector2> { l[0] }; for (var i = 0; i < l.Count - 1;) { var j = Math.Min(l.Count - 1, i + 120); while (j > i + 1 && !Sicht(l[i], l[j])) j--; r.Add(l[j]); i = j; }
        for (var k = 0; k < 3; k++) { var n = new List<Vector2> { r[0] }; for (var i = 1; i + 1 < r.Count; i++) { Vector2 a = Vector2.Lerp(r[i], r[i - 1], MathF.Min(.25f, .5f / MathF.Max(.01f, (r[i] - r[i - 1]).Length()))), b = Vector2.Lerp(r[i], r[i + 1], MathF.Min(.25f, .5f / MathF.Max(.01f, (r[i] - r[i + 1]).Length()))); if (Sicht(a, b)) { n.Add(a); n.Add(b); } else n.Add(r[i]); } n.Add(r[^1]); r = n; } return r;
    }
    /// <summary>Bilder der Kamerafahrt über alle Punkte: gleichmäßiges Gehtempo, Blick in Gehrichtung, an jedem Punkt ein ruhiger Blick in den Raum.</summary>
    public List<FahrtBild> Fahrt(int rate, double halt = 2.5)
    {
        if (P.Punkte.Count < 2) throw new InvalidOperationException("Für eine Kamerafahrt brauchst du mindestens zwei Kamerapunkte."); if (rate is < 1 or > 60) throw new ArgumentException("Möglich sind 1 bis 60 Bilder je Sekunde."); var o = new List<Vector3>(); var bl = new List<float>(); var ne = new List<float>(); void Halt(RgPunkt q, Vector3 p) { for (var i = 0; i < halt * rate; i++) { o.Add(p); bl.Add((float)q.Blick); ne.Add((float)q.Neigung); } }
        Stand S(RgPunkt q) => new(Math.Clamp(q.Geschoss, 0, Plaene.Count - 1), (float)q.X, (float)q.Y); Halt(P.Punkte[0], Auge(S(P.Punkte[0]))); for (var i = 0; i + 1 < P.Punkte.Count; i++)
        {
            var w = Weg(S(P.Punkte[i]), S(P.Punkte[i + 1])) ?? throw new InvalidOperationException($"Von „{P.Punkte[i].Name}“ nach „{P.Punkte[i + 1].Name}“ gibt es keinen freien Weg. Prüfe Türen und Möbel."); var k = w.Select(Auge).ToList(); var len = new List<float> { 0 }; for (var j = 1; j < k.Count; j++) len.Add(len[^1] + (k[j] - k[j - 1]).Length()); var L = len[^1]; Vector3 Bei(float s) { s = Math.Clamp(s, 0, L); var j = 1; while (j < len.Count - 1 && len[j] < s) j++; return Vector3.Lerp(k[j - 1], k[j], len[j] - len[j - 1] < 1e-6f ? 1 : (s - len[j - 1]) / (len[j] - len[j - 1])); }
            var v = (float)P.Tempo; const float A = .8f; var an = MathF.Min(v * v / (2 * A), L / 2); var vm = MathF.Sqrt(2 * A * an); var T = L < .01f ? 0 : 2 * vm / A + (L - 2 * an) / vm; for (var f = 1; f <= T * rate; f++) { var t = f / (float)rate; var s = t < vm / A ? A * t * t / 2 : t > T - vm / A ? L - A * (T - t) * (T - t) / 2 : an + vm * (t - vm / A); o.Add(Bei(s)); Vector3 a = Bei(s - .15f), b = Bei(s + .9f); var d = new Vector2(b.X - a.X, b.Z - a.Z); bl.Add(d.Length() < .05f ? bl[^1] : Grad(d)); ne.Add(Math.Clamp((b.Y - a.Y) / MathF.Max(.2f, d.Length()) * 22, -18, 12) - 2); } Halt(P.Punkte[i + 1], Auge(S(P.Punkte[i + 1])));
        }
        if (o.Count > 60 * 60 * 20) throw new InvalidOperationException("Die Kamerafahrt ist länger als 20 Minuten."); for (var i = 1; i < bl.Count; i++) { while (bl[i] - bl[i - 1] > 180) bl[i] -= 360; while (bl[i] - bl[i - 1] < -180) bl[i] += 360; }
        var si = .45f * rate; var R = (int)(si * 3); float[] Glatt(List<float> x) { var g = Enumerable.Range(-R, 2 * R + 1).Select(j => MathF.Exp(-j * j / (2 * si * si))).ToArray(); var su = g.Sum(); return [.. Enumerable.Range(0, x.Count).AsParallel().AsOrdered().Select(i => { float s = 0; for (var j = -R; j <= R; j++) s += x[Math.Clamp(i + j, 0, x.Count - 1)] * g[j + R]; return s / su; })]; } var B = Glatt(bl); var N = Glatt(ne); return [.. o.Select((p, i) => new FahrtBild(p, B[i], N[i]))];
    }
}
