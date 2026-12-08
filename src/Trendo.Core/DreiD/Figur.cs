using System.Numerics;

namespace Trendo.Core.DreiD;

/// <summary>Die Gelenke, mit denen Trendo arbeitet. Jedes Skelett wird darauf abgebildet, deshalb passen Bewegungen auf jede Figur.</summary>
public enum Rolle { Becken, Ruecken, Kopf, SchulterL, OberarmL, UnterarmL, HandL, OberschenkelL, UnterschenkelL, FussL, ZehenL, SchulterR, OberarmR, UnterarmR, HandR, OberschenkelR, UnterschenkelR, FussR, ZehenR }

/// <summary>Eine Haltung, unabhängig vom Skelett: Drehung je Gelenk gegenüber dem aufrechten Stand mit hängenden Armen (Grad: Beugen, Neigen, Drehen), Becken in Metern, Hände 0 offen bis 1 Faust.</summary>
public sealed class Pose
{
    public Quaternion[] Q { get; init; } = [.. Enumerable.Repeat(Quaternion.Identity, FigurKern.Rollen)]; public Vector3 Becken; public float FaustL = .25f, FaustR = .25f;
    public Pose Kopie() => new() { Q = [.. Q], Becken = Becken, FaustL = FaustL, FaustR = FaustR };
    public static Pose Mischen(Pose a, Pose b, float f) { var p = new Pose { Becken = Vector3.Lerp(a.Becken, b.Becken, f), FaustL = a.FaustL + (b.FaustL - a.FaustL) * f, FaustR = a.FaustR + (b.FaustR - a.FaustR) * f }; for (var i = 0; i < p.Q.Length; i++) p.Q[i] = Quaternion.Slerp(a.Q[i], b.Q[i], f); return p; }
}

public sealed record GelenkInfo(Rolle Rolle, string Name, string Beugen, string Neigen, string Drehen, (float Von, float Bis) B, (float Von, float Bis) N, (float Von, float Bis) D);

/// <summary>T-0824b: Figuren, Gelenke, Grenzen, Schwerpunkt. Maße in Metern, Y oben, Blick nach +Z, linke Seite der Figur bei +X.</summary>
public static class FigurKern
{
    public const int Rollen = 19;
    public const string GrenzQuelle = "Bewegungsumfang nach AAOS, Joint Motion: Method of Measuring and Recording (1965). Fußspitze heben unter Körpergewicht: 30 statt 20 Grad", MassenQuelle = "Teilmassen und Teilschwerpunkte nach Winter, Biomechanics and Motor Control of Human Movement, Tabelle 4.1 (Werte von Dempster)";
    public static bool Rechts(Rolle r) => r >= Rolle.SchulterR;
    public static Rolle Eltern(Rolle r) => r switch { Rolle.Becken => Rolle.Becken, Rolle.Ruecken => Rolle.Becken, Rolle.Kopf or Rolle.SchulterL or Rolle.SchulterR => Rolle.Ruecken, Rolle.OberschenkelL or Rolle.OberschenkelR => Rolle.Becken, _ => r - 1 };
    /// <summary>Gelenke mit Bedeutung der drei Werte und Grenzen in Grad. Neigen und Drehen zählen auf beiden Seiten gleich: plus heißt vom Körper weg beziehungsweise nach außen.</summary>
    public static readonly IReadOnlyList<GelenkInfo> Gelenke = Bauen();
    static List<GelenkInfo> Bauen()
    {
        var l = new List<GelenkInfo> { new(Rolle.Becken, "Becken", "Vor und zurück kippen", "Seitlich kippen", "Drehen", (-180, 180), (-180, 180), (-180, 180)), new(Rolle.Ruecken, "Rücken", "Vor und zurück beugen", "Seitlich neigen", "Drehen", (-30, 80), (-35, 35), (-45, 45)), new(Rolle.Kopf, "Kopf", "Nicken", "Seitlich neigen", "Drehen", (-45, 45), (-45, 45), (-60, 60)) };
        foreach (var (o, s) in new[] { (Rolle.SchulterL, "links"), (Rolle.SchulterR, "rechts") }) l.AddRange([new(o, "Schulter " + s, "Vor und zurück", "Heben", "Drehen", (-15, 15), (-10, 35), (-20, 20)), new(o + 1, "Oberarm " + s, "Nach vorn heben", "Zur Seite heben", "Nach außen drehen", (-60, 180), (-30, 180), (-70, 90)), new(o + 2, "Unterarm " + s, "Ellbogen beugen", "Seite", "Handfläche drehen", (0, 150), (0, 0), (-80, 80)),
            new(o + 3, "Hand " + s, "Nach vorn und hinten", "Beugen und strecken", "Drehen", (-30, 20), (-80, 70), (-8, 8)), new(o + 4, "Oberschenkel " + s, "Bein vor und zurück", "Zur Seite", "Nach außen drehen", (-30, 120), (-30, 45), (-45, 45)), new(o + 5, "Unterschenkel " + s, "Knie beugen", "Seite", "Drehen", (0, 145), (0, 0), (-10, 10)), new(o + 6, "Fuß " + s, "Fußspitze heben", "Kippen", "Nach außen drehen", (-50, 30), (-35, 15), (-15, 15)), new(o + 7, "Zehen " + s, "Zehen heben", "Seite", "Drehen", (-40, 70), (0, 0), (0, 0))]);
        return l;
    }
    public static GelenkInfo Info(Rolle r) => Gelenke[(int)r];
    // Vorzeichen: Beugen wirkt um X. Positiv heißt beim Rumpf nach vorn, bei Armen und Beinen Glied nach vorn heben, beim Knie Ferse nach hinten.
    static float VorzB(Rolle r) => r is Rolle.Becken or Rolle.Ruecken or Rolle.Kopf or Rolle.UnterschenkelL or Rolle.UnterschenkelR ? 1 : -1;
    static float Seite(Rolle r) => r <= Rolle.Kopf ? 1 : Rechts(r) ? -1 : 1;
    const float G = MathF.PI / 180;

    /// <summary>Grad → Drehung: erst Drehen um die Längsachse, dann Neigen, dann Beugen.</summary>
    public static Quaternion AusGrad(Rolle r, Vector3 bnd) => Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitX, bnd.X * G * VorzB(r)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, bnd.Y * G * Seite(r)) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, bnd.Z * G * Seite(r)));
    public static Vector3 InGrad(Rolle r, Quaternion q)
    {
        q = Quaternion.Normalize(q); var x = Vector3.Transform(Vector3.UnitX, q); var y = Vector3.Transform(Vector3.UnitY, q); var z = Vector3.Transform(Vector3.UnitZ, q); // Spalten von R = Rx(a)·Rz(b)·Ry(c): R01 = -sin b, R11 = cos a cos b, R21 = sin a cos b, R00 = cos b cos c, R02 = cos b sin c
        float b = MathF.Asin(Math.Clamp(-y.X, -1, 1)), a, c; if (MathF.Abs(y.X) > .99999f) { a = MathF.Atan2(-z.Y, z.Z); c = 0; } else { a = MathF.Atan2(y.Z, y.Y); c = MathF.Atan2(z.X, x.X); }
        // Zweite gleichwertige Zerlegung, wenn sie besser in die Grenzen passt (Arm seitlich über die Waagrechte)
        var e = new Vector3(a / G * VorzB(r), b / G * Seite(r), c / G * Seite(r)); var e2 = new Vector3(Um(a / G + 180) * VorzB(r), Um(180 - b / G) * Seite(r), Um(c / G + 180) * Seite(r)); return Ueber(r, e2) + .01f < Ueber(r, e) ? e2 : e;
    }
    static float Um(float g) => g - 360 * MathF.Round(g / 360);
    static float Aus(float v, (float Von, float Bis) g) => v < g.Von ? g.Von - v : v > g.Bis ? v - g.Bis : 0;
    /// <summary>Um wie viel Grad liegt das Gelenk außerhalb seiner Grenzen?</summary>
    public static float Ueber(Rolle r, Vector3 e) { var g = Info(r); return Aus(e.X, g.B) + Aus(e.Y, g.N) + Aus(e.Z, g.D); }
    public static Vector3 Begrenzen(Rolle r, Vector3 e) { var g = Info(r); return new(Math.Clamp(e.X, g.B.Von, g.B.Bis), Math.Clamp(e.Y, g.N.Von, g.N.Bis), Math.Clamp(e.Z, g.D.Von, g.D.Bis)); }
    public static Pose Begrenzen(Pose p) { var q = p.Kopie(); for (var i = 1; i < Rollen; i++) { var e = InGrad((Rolle)i, p.Q[i]); if (Ueber((Rolle)i, e) > .05f) q.Q[i] = AusGrad((Rolle)i, Begrenzen((Rolle)i, e)); } return q; }

    public static Quaternion Bogen(Vector3 a, Vector3 b)
    {
        a = Vector3.Normalize(a); b = Vector3.Normalize(b); var d = Vector3.Dot(a, b); if (d > .999999f) return Quaternion.Identity; if (d < -.99999f) { var ax = Vector3.Cross(a, MathF.Abs(a.X) < .9f ? Vector3.UnitX : Vector3.UnitZ); return Quaternion.CreateFromAxisAngle(Vector3.Normalize(ax), MathF.PI); }
        var c = Vector3.Cross(a, b); return Quaternion.Normalize(new(c, 1 + d));
    }
}

/// <summary>Körpermaße einer Figur im aufrechten Stand, in Metern.</summary>
public sealed record Masse(float Huefte, float Hueftbreite, float Ober, float Unter, float Knoechel, float Ferse, float Ballen, float BallenHoch, float Zehe, float Fussbreite);

/// <summary>Skelett einer Datei, zugeordnet zu Trendos Gelenken.</summary>
public sealed class Skelett
{
    public IReadOnlyList<string> Namen { get; } public IReadOnlyList<int> Eltern { get; } public Vector3[] Ruhe { get; } public Quaternion[] RuheQ { get; }
    /// <summary>Je Rolle die Gelenke (Rücken und Kopf können mehrere haben), leer = fehlt.</summary>
    public int[][] Von { get; } = [.. Enumerable.Range(0, FigurKern.Rollen).Select(_ => Array.Empty<int>())];
    public List<int>[] Finger { get; } = [[], []]; public Quaternion Basis { get; private set; } = Quaternion.Identity; public float Faktor { get; } public Quaternion[] Stand { get; } public Masse M { get; private set; } = null!; public List<string> Fehlt { get; } = [];
    public Vector3 BeckenRuhe { get; private set; } public float Boden { get; private set; } readonly Quaternion[] _n; readonly int[] _rolle; public int Wurzel { get; private set; } = -1;
    public bool Brauchbar => Fehlt.Count == 0;

    /// <param name="ruhe">Lage der Gelenke in der Ruhelage.</param><param name="sohle">Tiefster Punkt der Figur, wenn bekannt.</param>
    public Skelett(IReadOnlyList<string> namen, IReadOnlyList<int> eltern, Vector3[] ruhe, Quaternion[] ruheQ, float faktor = 1, IReadOnlyDictionary<string, string>? zuordnung = null, IReadOnlyList<Vector3>? punkte = null)
    {
        Namen = namen; Eltern = eltern; Ruhe = [.. ruhe.Select(p => p * faktor)]; RuheQ = ruheQ; Faktor = faktor; Stand = new Quaternion[namen.Count]; _n = new Quaternion[FigurKern.Rollen]; _rolle = new int[namen.Count]; Array.Fill(_rolle, -1); Zuordnen(zuordnung);
        foreach (var r in new[] { Rolle.Becken, Rolle.Ruecken, Rolle.Kopf, Rolle.OberarmL, Rolle.UnterarmL, Rolle.HandL, Rolle.OberschenkelL, Rolle.UnterschenkelL, Rolle.FussL, Rolle.OberarmR, Rolle.UnterarmR, Rolle.HandR, Rolle.OberschenkelR, Rolle.UnterschenkelR, Rolle.FussR }) if (Von[(int)r].Length == 0) Fehlt.Add(FigurKern.Info(r).Name);
        Array.Fill(_n, Quaternion.Identity); if (Fehlt.Count > 0) return;
        Vector3 hoch = P(Rolle.Kopf) - P(Rolle.Becken), links = P(Rolle.OberschenkelL) - P(Rolle.OberschenkelR); if (hoch.LengthSquared() < 1e-9f || links.LengthSquared() < 1e-9f || Vector3.Cross(links, hoch).LengthSquared() < 1e-12f) { Fehlt.Add("Aufrechte Ruhelage"); return; }
        // Basis: Datei → Trendo (Y oben, +X links). Auf ganze Achsen gerundet, wenn die Figur nur leicht schief steht.
        Vector3 Achse(Vector3 v) { v = Vector3.Normalize(v); var a = Vector3.Abs(v); var m = a.X > a.Y && a.X > a.Z ? Vector3.UnitX * MathF.Sign(v.X) : a.Y > a.Z ? Vector3.UnitY * MathF.Sign(v.Y) : Vector3.UnitZ * MathF.Sign(v.Z); return Vector3.Dot(m, v) > .9f ? m : v; }
        var y = Achse(hoch); var x = Vector3.Normalize(links - y * Vector3.Dot(links, y)); x = Achse(x); x = Vector3.Normalize(x - y * Vector3.Dot(x, y)); var z = Vector3.Cross(x, y); Basis = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(x.X, y.X, z.X, 0, x.Y, y.Y, z.Y, 0, x.Z, y.Z, z.Z, 0, 0, 0, 0, 1)));
        Quaternion Glied(Rolle a, Rolle b) => FigurKern.Bogen(T(P(b) - P(a)), -Vector3.UnitY);
        foreach (var s in new[] { 0, 8 }) { _n[(int)Rolle.OberarmL + s] = Glied(Rolle.OberarmL + s, Rolle.UnterarmL + s); _n[(int)Rolle.UnterarmL + s] = _n[(int)Rolle.HandL + s] = Glied(Rolle.UnterarmL + s, Rolle.HandL + s); _n[(int)Rolle.OberschenkelL + s] = Glied(Rolle.OberschenkelL + s, Rolle.UnterschenkelL + s); _n[(int)Rolle.UnterschenkelL + s] = Glied(Rolle.UnterschenkelL + s, Rolle.FussL + s); }
        BeckenRuhe = T(P(Rolle.Becken)); Vector3 hl = T(P(Rolle.OberschenkelL)), hr = T(P(Rolle.OberschenkelR)), fl = T(P(Rolle.FussL)); float ober = (P(Rolle.UnterschenkelL) - P(Rolle.OberschenkelL)).Length(), unter = (P(Rolle.FussL) - P(Rolle.UnterschenkelL)).Length();
        var pk = punkte?.Select(p => T(p * faktor)).ToList(); Boden = pk is { Count: > 0 } ? pk.Min(p => p.Y) : MathF.Min(fl.Y, Von[(int)Rolle.ZehenL].Length > 0 ? T(P(Rolle.ZehenL)).Y : fl.Y) - (ober + unter) * .035f; var bal = Von[(int)Rolle.ZehenL].Length > 0 ? T(P(Rolle.ZehenL)) : fl + new Vector3(0, -(fl.Y - Boden) * .65f, (ober + unter) * .16f);
        var nah = pk?.Where(p => p.Y < Boden + (fl.Y - Boden) * 1.1f && p.X * MathF.Sign(fl.X) > 0).ToList(); var bein = ober + unter; float ferse = nah is { Count: > 8 } ? Math.Clamp(nah.Min(p => p.Z) - fl.Z, -bein * .12f, -bein * .03f) : -bein * .06f, zehe = nah is { Count: > 8 } ? Math.Clamp(nah.Max(p => p.Z) - fl.Z, bein * .14f, bein * .3f) : bein * .22f, br = nah is { Count: > 8 } ? Math.Clamp(nah.Max(p => p.X) - nah.Min(p => p.X), bein * .06f, bein * .18f) : bein * .1f;
        M = new(hl.Y - Boden, MathF.Abs(hl.X - hr.X), ober, unter, fl.Y - Boden, ferse, Math.Clamp(bal.Z - fl.Z, bein * .08f, zehe), MathF.Max(.001f, bal.Y - Boden), zehe, br); Stellung0 = Stellen(new Pose());
    }
    Vector3 P(Rolle r) => Ruhe[Von[(int)r][0]]; Vector3 T(Vector3 v) => Vector3.Transform(v, Basis);

    static string Rein(string n) { var i = n.LastIndexOf(':'); if (i >= 0) n = n[(i + 1)..]; return n.ToLowerInvariant().Replace("mixamorig", ""); }
    static (string Kern, int Seite) Teilen(string n)
    {
        n = Rein(n); var s = 0; foreach (var (w, v) in new[] { ("left", 1), ("right", 2), ("links", 1), ("rechts", 2) }) if (n.Contains(w)) { s = v; n = n.Replace(w, ""); break; }
        if (s == 0) { var m = System.Text.RegularExpressions.Regex.Match(n, @"(^|[ ._\-])([lr])($|[ ._\-])"); if (m.Success) { s = m.Groups[2].Value == "l" ? 1 : 2; n = n.Remove(m.Groups[2].Index, 1); } else if (n.Length > 1 && n[0] is 'l' or 'r' && System.Text.RegularExpressions.Regex.IsMatch(n, "^[lr](shoulder|clavicle|collar|arm|upperarm|uparm|forearm|lowarm|hand|thigh|upleg|hip|leg|shin|calf|knee|foot|ankle|toe|elbow|wrist)")) { s = n[0] == 'l' ? 1 : 2; n = n[1..]; } }
        return (new string([.. n.Where(char.IsLetter)]).Replace("bip", "").Replace("def", "").Replace("org", "").Replace("jbip", "").Replace("jnt", "").Replace("joint", "").Replace("bone", ""), s);
    }

    void Zuordnen(IReadOnlyDictionary<string, string>? von)
    {
        var n = Namen.Count; var t = Namen.Select(Teilen).ToArray(); bool Hilfe(int i) { var r = Rein(Namen[i]); return r.Contains("twist") || r.Contains("ik_") || r.StartsWith("ik") || r.EndsWith("_end") || r.Contains("roll") || r.Contains("corrective") || r.Contains("pole") || r.Contains("target"); }
        int Finde(int seite, params string[] w) { foreach (var k in w) for (var i = 0; i < n; i++) if (_rolle[i] < 0 && t[i].Seite == seite && t[i].Kern == k && !Hilfe(i)) return i; return -1; }
        void Setze(Rolle r, params int[] i) { if (i.Length == 0 || i.Any(x => x < 0) || Von[(int)r].Length > 0) return; Von[(int)r] = i; foreach (var x in i) _rolle[x] = (int)r; }
        int Nr(string name) { for (var i = 0; i < n; i++) if (Namen[i] == name) return i; return -1; }
        if (von is not null) foreach (var (k, v) in von) if (Enum.TryParse<Rolle>(k, out var r) && Enum.IsDefined(r) && Nr(v) is var i and >= 0 && _rolle[i] < 0) Setze(r, i);
        Setze(Rolle.Becken, Finde(0, "hips", "pelvis", "hip", "becken", "huefte", "chips")); foreach (var s in new[] { 1, 2 })
        {
            var o = s == 1 ? 0 : 8; Setze(Rolle.OberarmL + o, Finde(s, "upperarm", "uparm", "oberarm", "armupper", "arm", "shldr")); Setze(Rolle.UnterarmL + o, Finde(s, "lowerarm", "forearm", "lowarm", "unterarm", "armlower", "elbow")); Setze(Rolle.HandL + o, Finde(s, "hand", "wrist")); Setze(Rolle.SchulterL + o, Finde(s, "clavicle", "shoulder", "collar", "schulter", "schluesselbein"));
            Setze(Rolle.OberschenkelL + o, Finde(s, "thigh", "upleg", "upperleg", "oberschenkel", "legupper", "hip")); Setze(Rolle.UnterschenkelL + o, Finde(s, "calf", "shin", "lowerleg", "lowleg", "leg", "knee", "unterschenkel", "leglower")); Setze(Rolle.FussL + o, Finde(s, "foot", "ankle", "fuss")); Setze(Rolle.ZehenL + o, Finde(s, "ball", "toebase", "toe", "toes", "zehen"));
            // Manche Skelette nennen das Schlüsselbein „Shoulder“ und den Oberarm ebenfalls „Shoulder“ (BVH): dann zählt die Lage in der Kette.
            if (Von[(int)Rolle.OberarmL + o].Length == 0 && Von[(int)Rolle.UnterarmL + o] is [var u]) { var e = Eltern[u]; if (e >= 0) { if (_rolle[e] == (int)Rolle.SchulterL + o) { _rolle[e] = -1; Von[(int)Rolle.SchulterL + o] = []; } if (_rolle[e] < 0) { Setze(Rolle.OberarmL + o, e); var c = Eltern[e]; if (c >= 0 && t[c].Seite == s && _rolle[c] < 0) Setze(Rolle.SchulterL + o, c); } } }
        }
        Setze(Rolle.Kopf, Finde(0, "head", "kopf")); if (Von[(int)Rolle.Becken] is not [var b] || Von[(int)Rolle.Kopf] is not [var h]) return;
        var kette = new List<int>(); for (var i = Eltern[h]; i >= 0 && i != b; i = Eltern[i]) kette.Insert(0, i); var arm = Von[(int)Rolle.OberarmL]; var brust = -1; if (arm.Length > 0) { for (var i = Eltern[arm[0]]; i >= 0; i = Eltern[i]) if (kette.Contains(i)) { brust = kette.IndexOf(i); break; } } if (brust < 0) brust = Math.Max(0, kette.Count - 2);
        var rue = kette.Take(brust + 1).Where(i => _rolle[i] < 0).ToArray(); if (Von[(int)Rolle.Ruecken].Length == 0) Setze(Rolle.Ruecken, rue); var hals = kette.Skip(brust + 1).Where(i => _rolle[i] < 0).ToArray(); if (hals.Length > 0) { Von[(int)Rolle.Kopf] = [.. hals, h]; foreach (var i in hals) _rolle[i] = (int)Rolle.Kopf; }
        for (var i = 0; i < n; i++) if (_rolle[i] < 0) { var r = Rein(Namen[i]); if (System.Text.RegularExpressions.Regex.IsMatch(r, "thumb|index|middle|ring|pinky|finger")) { var e = Eltern[i]; while (e >= 0 && _rolle[e] != (int)Rolle.HandL && _rolle[e] != (int)Rolle.HandR) e = Eltern[e]; if (e >= 0) Finger[_rolle[e] == (int)Rolle.HandL ? 0 : 1].Add(i); } }
        for (var i = Eltern[b]; i >= 0; i = Eltern[i]) Wurzel = i;
    }

    /// <summary>Lage aller Gelenke in Trendos Achsen.</summary>
    public sealed record Stellung(Vector3[] P, Quaternion[] D, Vector3[] Rp, Quaternion[] Rq)
    {
        public Vector3 Ort(Rolle r) => Rp[(int)r];
    }
    public Stellung Stellung0 { get; private set; } = null!;

    /// <summary>Ort eines Gelenks in der Haltung, in der die Datei gespeichert ist (oft mit abgespreizten Armen). Passt zu <see cref="FigurDatei.Netze"/> ohne Haltung.</summary>
    public Vector3 RuheOrt(Rolle r) { while (Von[(int)r].Length == 0 && r != Rolle.Becken) r = FigurKern.Eltern(r); return T(Ruhe[Von[(int)r][^1]]) - new Vector3(0, Boden, 0); }

    /// <summary>Rechnet eine Haltung in Gelenklagen um. D ist die Drehung jedes Gelenks gegenüber der Ruhelage, in Trendos Achsen.</summary>
    public Stellung Stellen(Pose p, Vector3 wurzel = default)
    {
        var n = Namen.Count; var rq = new Quaternion[FigurKern.Rollen]; for (var i = 0; i < rq.Length; i++) rq[i] = i == 0 ? p.Q[0] : Quaternion.Normalize(rq[(int)FigurKern.Eltern((Rolle)i)] * p.Q[i]); var D = new Quaternion[n]; var P = new Vector3[n]; var b = Von[0][0]; var fertig = new bool[n];
        for (var i = 0; i < n; i++) Rechne(i);
        void Rechne(int i)
        {
            if (fertig[i]) return; fertig[i] = true; var e = Eltern[i]; if (e >= 0) Rechne(e); var ro = _rolle[i];
            if (i == b) { D[i] = rq[0]; P[i] = BeckenRuhe - new Vector3(0, Boden, 0) + p.Becken + wurzel; return; }
            P[i] = e < 0 || !Unter(e, b) ? T(Ruhe[i]) - new Vector3(0, Boden, 0) + wurzel : P[e] + Vector3.Transform(T(Ruhe[i] - Ruhe[e]), D[e]);
            if (ro < 0) { D[i] = e >= 0 ? D[e] : Quaternion.Identity; var s = Finger[0].Contains(i) ? 0 : Finger[1].Contains(i) ? 1 : -1; if (s >= 0) D[i] = Quaternion.Normalize(D[e] * FingerDreh(i, s, s == 0 ? p.FaustL : p.FaustR)); return; }
            var v = Von[ro]; if (v.Length > 1) { var k = Array.IndexOf(v, i) + 1; D[i] = Quaternion.Normalize(rq[(int)FigurKern.Eltern((Rolle)ro)] * Quaternion.Slerp(Quaternion.Identity, p.Q[ro].W < 0 ? -p.Q[ro] : p.Q[ro], (float)k / v.Length)); } else D[i] = Quaternion.Normalize(rq[ro] * _n[ro]);
        }
        var rp = new Vector3[FigurKern.Rollen]; for (var r = 0; r < rp.Length; r++) rp[r] = Von[r].Length > 0 ? P[Von[r][^1]] : rp[(int)FigurKern.Eltern((Rolle)r)]; return new(P, D, rp, rq);
    }
    bool Unter(int i, int b) { for (; i >= 0; i = Eltern[i]) if (i == b) return true; return false; }
    Quaternion FingerDreh(int i, int s, float faust)
    {
        // Achse quer zum Finger in der Handfläche; im Stand zeigt die Handfläche zum Körper
        var hand = (int)(s == 0 ? Rolle.HandL : Rolle.HandR); var kind = -1; for (var k = 0; k < Namen.Count; k++) if (Eltern[k] == i) { kind = k; break; } var r = kind >= 0 ? T(Ruhe[kind] - Ruhe[i]) : T(Ruhe[i] - Ruhe[Eltern[i]]); if (r.LengthSquared() < 1e-12f) return Quaternion.Identity; var zurueck = Quaternion.Inverse(_n[hand]); var innen = Vector3.Transform(s == 0 ? -Vector3.UnitX : Vector3.UnitX, zurueck); var ax = Vector3.Cross(r, innen); if (ax.LengthSquared() < 1e-12f) return Quaternion.Identity;
        return Quaternion.CreateFromAxisAngle(Vector3.Normalize(ax), (Rein(Namen[i]).Contains("thumb") ? 26 : 78) * MathF.PI / 180 * Math.Clamp(faust, 0, 1));
    }

    /// <summary>Haltung aus den tatsächlichen Gelenklagen einer fremden Bewegung zurückrechnen.</summary>
    public Pose Ablesen(Vector3[] lage, Quaternion[] dreh)
    {
        var p = new Pose(); var rq = new Quaternion[FigurKern.Rollen]; for (var r = 0; r < rq.Length; r++)
        {
            var el = (int)FigurKern.Eltern((Rolle)r); if (Von[r].Length == 0) { rq[r] = rq[el]; continue; } var i = Von[r][^1]; var d = Basis * Quaternion.Normalize(dreh[i] * Quaternion.Inverse(RuheQ[i])) * Quaternion.Inverse(Basis); rq[r] = Quaternion.Normalize(d * Quaternion.Inverse(_n[r])); p.Q[r] = r == 0 ? rq[0] : Quaternion.Normalize(Quaternion.Inverse(rq[el]) * rq[r]); if (p.Q[r].W < 0) p.Q[r] = -p.Q[r];
        }
        p.Becken = T(lage[Von[0][0]] * Faktor) - BeckenRuhe; return p;
    }

    static readonly (Rolle A, Rolle B, float Masse, float Ort)[] Teile = [(Rolle.OberarmL, Rolle.UnterarmL, .028f, .436f), (Rolle.UnterarmL, Rolle.HandL, .016f, .430f), (Rolle.OberschenkelL, Rolle.UnterschenkelL, .100f, .433f), (Rolle.UnterschenkelL, Rolle.FussL, .0465f, .433f)];
    /// <summary>Körperschwerpunkt aus 14 Körperteilen.</summary>
    public Vector3 Schwerpunkt(Stellung s)
    {
        Vector3 v = default; float m = 0; void Dazu(Vector3 p, float g) { v += p * g; m += g; } foreach (var o in new[] { 0, 8 }) { foreach (var (a, b, g, f) in Teile) Dazu(Vector3.Lerp(s.Ort(a + o), s.Ort(b + o), f), g); Dazu(s.Ort(Rolle.HandL + o) + Vector3.Transform(new(0, -M.Ober * .18f, 0), s.Rq[(int)Rolle.HandL + o]), .006f); var f0 = s.Ort(Rolle.FussL + o); Dazu(f0 + Vector3.Transform(new(0, -M.Knoechel * .6f, (M.Ferse + M.Zehe) / 2), s.Rq[(int)Rolle.FussL + o]), .0145f); }
        var hm = (s.Ort(Rolle.OberschenkelL) + s.Ort(Rolle.OberschenkelR)) / 2; var sm = (s.Ort(Rolle.OberarmL) + s.Ort(Rolle.OberarmR)) / 2; Dazu(Vector3.Lerp(sm, hm, .5f), .497f); Dazu(s.Ort(Rolle.Kopf) + Vector3.Transform(new(0, M.Ober * .16f, M.Ober * .04f), s.Rq[(int)Rolle.Kopf]), .081f); return v / m;
    }

    /// <summary>Ecken der Sohle: Ferse, Ballen, Zehe, je innen und außen.</summary>
    public Vector3[] Sohle(Stellung s, bool rechts)
    {
        var o = rechts ? 8 : 0; var f = s.Ort(Rolle.FussL + o); var q = s.Rq[(int)Rolle.FussL + o]; var b = f + Vector3.Transform(new(0, M.BallenHoch - M.Knoechel, M.Ballen), q); var qz = s.Rq[(int)Rolle.ZehenL + o]; var w = M.Fussbreite * .38f; var l = new Vector3[6];
        for (var i = 0; i < 2; i++) { var x = i == 0 ? -w : w; l[i] = f + Vector3.Transform(new(x * .75f, -M.Knoechel, M.Ferse), q); l[2 + i] = b + Vector3.Transform(new(x, -M.BallenHoch, 0), qz); l[4 + i] = b + Vector3.Transform(new(x * .8f, -M.BallenHoch, M.Zehe - M.Ballen), qz); } return l;
    }

    /// <summary>Abstand des Schwerpunkts zum Rand der Stützfläche in Metern: positiv = darüber, negativ = daneben. Null Füße am Boden: kein Wert.</summary>
    public float? Gleichgewicht(Stellung s, float hoehe = .03f)
    {
        var pk = Sohle(s, false).Concat(Sohle(s, true)).Where(p => p.Y < hoehe).Select(p => new Vector2(p.X, p.Z)).ToList(); if (pk.Count < 3) return null; var h = Huelle(pk); if (h.Count < 3) return null; var c = Schwerpunkt(s); var q = new Vector2(c.X, c.Z); var m = float.MaxValue;
        for (var i = 0; i < h.Count; i++) { var a = h[i]; var d = h[(i + 1) % h.Count] - a; var l = d.Length(); if (l > 1e-6f) m = MathF.Min(m, (d.X * (q.Y - a.Y) - d.Y * (q.X - a.X)) / l); } return m;
    }
    public static List<Vector2> Huelle(List<Vector2> p)
    {
        p = [.. p.Distinct().OrderBy(v => v.X).ThenBy(v => v.Y)]; if (p.Count < 3) return p; static float K(Vector2 a, Vector2 b, Vector2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); List<Vector2> Halb(IEnumerable<Vector2> q) { var h = new List<Vector2>(); foreach (var v in q) { while (h.Count > 1 && K(h[^2], h[^1], v) <= 1e-9f) h.RemoveAt(h.Count - 1); h.Add(v); } h.RemoveAt(h.Count - 1); return h; }
        return [.. Halb(p), .. Halb(p.AsEnumerable().Reverse())];
    }

    /// <summary>Zielgelenk (Knöchel oder Handgelenk) an einen Ort bringen; Knie zeigt nach vorn, Ellbogen nach hinten außen. Rückgabe: Abstand, der nicht erreichbar war.</summary>
    public float Greifen(Pose p, Rolle ende, Vector3 ziel, Vector3? pol = null, Quaternion? enddrehung = null)
    {
        var unter = ende - 1; var ober = ende - 2; var bein = ende is Rolle.FussL or Rolle.FussR; var s = Stellen(p); var a = s.Ort(ober); float l1 = (s.Ort(unter) - a).Length(), l2 = (s.Ort(ende) - s.Ort(unter)).Length(); var d = ziel - a; var w = d.Length(); if (w < 1e-5f) return w; var l = Math.Clamp(w, MathF.Abs(l1 - l2) + .002f, (l1 + l2) * .9995f); var r = d / w;
        var eq = s.Rq[(int)FigurKern.Eltern(ober)]; var po = pol ?? (bein ? Vector3.Transform(new(0, 0, 1), Quaternion.Slerp(s.Rq[0], enddrehung ?? s.Rq[0], .5f)) : Vector3.Transform(new(FigurKern.Rechts(ende) ? -.35f : .35f, -.25f, -1), s.Rq[(int)Rolle.Ruecken]));
        var quer = po - r * Vector3.Dot(po, r); if (quer.LengthSquared() < 1e-6f) { quer = Vector3.Transform(Vector3.UnitY, s.Rq[0]); quer -= r * Vector3.Dot(quer, r); } quer = Vector3.Normalize(quer); var c = Math.Clamp((l1 * l1 + l * l - l2 * l2) / (2 * l1 * l), -1, 1); var knie = r * (c * l1) + quer * (MathF.Sqrt(1 - c * c) * l1); var zweit = r * l - knie;
        // Längsachse des Glieds ist -Y, Beugeachse X. Beim Bein zeigt das Knie zur Beugeseite (+Z), beim Arm der Ellbogen nach hinten (-Z).
        Quaternion Lage(Vector3 ab) { var y = -Vector3.Normalize(ab); var z = bein ? quer : -quer; var x = Vector3.Normalize(Vector3.Cross(y, z)); z = Vector3.Cross(x, y); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))); }
        var qo = Lage(knie); var qu = Lage(zweit); var alt = s.Rq[(int)ende]; p.Q[(int)ober] = Fest(Quaternion.Inverse(eq) * qo); p.Q[(int)unter] = Fest(Quaternion.Inverse(qo) * qu); if (enddrehung is { } e)
        {
            var q = Fest(Quaternion.Inverse(qu) * e); if (!bein) { var tw = Fest(new(0, q.Y, 0, q.W + 1e-7f)); p.Q[(int)unter] = Fest(p.Q[(int)unter] * tw); q = Fest(Quaternion.Inverse(tw) * q); } p.Q[(int)ende] = q; // Die Hand dreht sich über den Unterarm
        }
        else if (bein) p.Q[(int)ende] = Fest(Quaternion.Inverse(qu) * alt);
        return MathF.Abs(w - l) < .004f ? 0 : MathF.Abs(w - l);
    }
    static Quaternion Fest(Quaternion q) { q = Quaternion.Normalize(q); return q.W < 0 ? -q : q; }

    /// <summary>Verschiebt das Becken, bis der Schwerpunkt über der Mitte der Füße liegt. Die Füße bleiben stehen.</summary>
    public Pose Ausgleichen(Pose p)
    {
        p = p.Kopie(); var s = Stellen(p); Vector3 fl = s.Ort(Rolle.FussL), fr = s.Ort(Rolle.FussR); Quaternion ql = s.Rq[(int)Rolle.FussL], qr = s.Rq[(int)Rolle.FussR]; var mitte = new[] { false, true }.SelectMany(r => Sohle(s, r)).Where(v => v.Y < MathF.Min(Sohle(s, false).Min(x => x.Y), Sohle(s, true).Min(x => x.Y)) + .03f).ToList(); var z = mitte.Aggregate(Vector3.Zero, (a, v) => a + v) / mitte.Count;
        for (var i = 0; i < 12; i++) { var c = Schwerpunkt(Stellen(p)); var d = new Vector3(z.X - c.X, 0, z.Z - c.Z); if (d.Length() < .002f) break; p.Becken += d; for (var k = 0; k < 40; k++) { var t = Stellen(p); if ((fl - t.Ort(Rolle.OberschenkelL)).Length() < (M.Ober + M.Unter) * .995f && (fr - t.Ort(Rolle.OberschenkelR)).Length() < (M.Ober + M.Unter) * .995f) break; p.Becken.Y -= (M.Ober + M.Unter) * .004f; } Greifen(p, Rolle.FussL, fl, null, ql); Greifen(p, Rolle.FussR, fr, null, qr); } return p;
    }
}
