using System.Globalization;
using System.IO.Compression;
using System.Numerics;
using System.Text;

namespace Trendo.Core.DreiD;

/// <summary>Eine Figur aus einer GLB-Datei: Skelett, Haut, Prüfung und Ausgabe mit Bewegungen.</summary>
public sealed class FigurDatei
{
    public GlbDatei D { get; } public Skelett S { get; } public int[] G { get; } public bool Mixamo { get; } public float Hoehe { get; } public string Herkunft { get; } readonly Matrix4x4[] _ruhe; readonly int[] _knotenZuGelenk;
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public FigurDatei(byte[] b, IReadOnlyDictionary<string, string>? zuordnung = null, float faktor = 0, CancellationToken ct = default, bool mixamo = false)
    {
        D = new(b, ct: ct); if (D.Haeute.Count == 0) throw new InvalidDataException("Die Datei hat kein Skelett. Trendo braucht eine Figur mit Gelenken und Gewichten."); var gel = D.Haeute.SelectMany(h => h.Gelenke).ToHashSet(); void Grenze() { if (gel.Count > GlbDatei.MaxGelenke) throw new InvalidDataException($"Die Figur hat mehr als {GlbDatei.MaxGelenke} Gelenke."); } Grenze();
        // Eltern der Gelenke, die selbst kein Gelenk sind, gehören nur dazu, wenn sie zwischen Gelenken liegen
        foreach (var g in gel.ToList()) { var l = new List<int>(); for (var e = D.K[g].Eltern; e >= 0; e = D.K[e].Eltern) { if (gel.Contains(e)) { gel.UnionWith(l); Grenze(); break; } l.Add(e); } }
        var folge = D.Reihe.Where(gel.Contains).ToArray(); G = folge; _knotenZuGelenk = new int[D.K.Count]; Array.Fill(_knotenZuGelenk, -1); for (var i = 0; i < G.Length; i++) _knotenZuGelenk[G[i]] = i;
        _ruhe = D.Welt(); var el = G.Select(k => { for (var e = D.K[k].Eltern; e >= 0; e = D.K[e].Eltern) if (_knotenZuGelenk[e] >= 0) return _knotenZuGelenk[e]; return -1; }).ToArray(); var ru = G.Select(k => _ruhe[k].Translation).ToArray(); var rq = G.Select(k => Drehung(_ruhe[k])).ToArray(); var na = G.Select(k => D.K[k].Name).ToArray();
        var pk = Punkte(_ruhe); if (pk.Count == 0) throw new InvalidDataException("Die Datei enthält keine Figur mit Gewichten."); var vor = new Skelett(na, el, ru, rq, 1, zuordnung, pk); var h = vor.Brauchbar ? pk.Select(p => Vector3.Transform(p, vor.Basis).Y).Aggregate((Lo: float.MaxValue, Hi: float.MinValue), (a, y) => (MathF.Min(a.Lo, y), MathF.Max(a.Hi, y))) : (pk.Min(p => p.Y), pk.Max(p => p.Y)); Hoehe = h.Item2 - h.Item1;
        S = faktor is 0 or 1 ? vor : new Skelett(na, el, ru, rq, faktor, zuordnung, pk); Mixamo = mixamo || D.Mixamo; Herkunft = D.Json["asset"]?["copyright"] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var c) ? (c.Length > 300 ? c[..300] : c) : "";
    }

    public static Quaternion Drehung(Matrix4x4 m)
    {
        Vector3 x = new(m.M11, m.M12, m.M13), y = new(m.M21, m.M22, m.M23), z = new(m.M31, m.M32, m.M33); if (x.LengthSquared() < 1e-16f || y.LengthSquared() < 1e-16f || z.LengthSquared() < 1e-16f) return Quaternion.Identity; x = Vector3.Normalize(x); y = Vector3.Normalize(y - x * Vector3.Dot(x, y)); z = Vector3.Cross(x, y);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    static Vector3 Haut(GlbDatei.Teil t, Matrix4x4[] m, int i, Vector3 p, bool richtung) { Vector3 r = default; float s = 0; for (var k = i * 4; k < i * 4 + 4; k++) { var w = t.Gewichte![k]; if (w <= 0) continue; r += (richtung ? Vector3.TransformNormal(p, m[t.Gelenke![k]]) : Vector3.Transform(p, m[t.Gelenke![k]])) * w; s += w; } return s > 1e-6f ? r / s : p; }
    Matrix4x4[] Bindung(int haut, Matrix4x4[] welt) { var h = D.Haeute[haut]; return [.. h.Gelenke.Select((k, i) => h.Invers[i] * welt[k])]; }
    List<Vector3> Punkte(Matrix4x4[] welt) { var l = new List<Vector3>(); foreach (var t in D.Teile) { if (t.Haut < 0) continue; var m = Bindung(t.Haut, welt); for (var i = 0; i < t.P.Length; i++) l.Add(Haut(t, m, i, t.P[i], false)); } return l; }

    /// <summary>Lokale Lage aller Knoten für eine Haltung. <paramref name="weg"/> ist der Vorwärtsweg in Metern.</summary>
    public (Vector3 T, Quaternion R)[] Lage(Pose p, Vector3 weg = default, bool wurzel = true)
    {
        var st = S.Stellen(p); var l = D.K.Select(k => (k.T, k.R)).ToArray(); var bi = Quaternion.Inverse(S.Basis); var w = new Matrix4x4[D.K.Count]; var wq = new Quaternion[D.K.Count]; var b = S.Von[0][0]; var wu = wurzel && S.Wurzel >= 0 ? S.Wurzel : b; var wegD = Vector3.Transform(weg, bi) / S.Faktor;
        foreach (var k in D.Reihe)
        {
            var kn = D.K[k]; var e = kn.Eltern; var j = _knotenZuGelenk[k]; if (j >= 0 && !st.D[j].IsIdentity || j == b) { var ziel = Quaternion.Normalize(bi * st.D[j] * S.Basis * S.RuheQ[j]); l[k].R = Quaternion.Normalize(e < 0 ? ziel : Quaternion.Inverse(wq[e]) * ziel); } else if (j >= 0) { l[k].R = Quaternion.Normalize(e < 0 ? S.RuheQ[j] : Quaternion.Inverse(wq[e]) * S.RuheQ[j]); }
            if (j == b) { var o = Vector3.Transform(st.P[j] + new Vector3(0, S.Boden, 0), bi) / S.Faktor + wegD; if (e >= 0 && Matrix4x4.Invert(w[e], out var inv)) o = Vector3.Transform(o, inv); l[k].T = o; } else if (j == wu && weg != default) { var o = _ruhe[k].Translation + wegD; if (e >= 0 && Matrix4x4.Invert(w[e], out var inv)) o = Vector3.Transform(o, inv); l[k].T = o; }
            var lo = GlbDatei.Lokal(l[k].T, l[k].R, kn.S); w[k] = e < 0 ? lo : lo * w[e]; wq[k] = Drehung(w[k]);
        }
        return l;
    }

    /// <summary>Die Figur in einer Haltung als Netze in Trendos Achsen, Sohle auf 0.</summary>
    public List<Netz3> Netze(Pose? p, Func<int, Textur?>? bild = null, Vector3 weg = default)
    {
        var welt = p is null || !S.Brauchbar ? _ruhe : D.Welt(Lage(p, weg)); var zu = Matrix4x4.CreateScale(S.Faktor) * Matrix4x4.CreateFromQuaternion(S.Basis) * Matrix4x4.CreateTranslation(0, -S.Boden, 0); var l = new Netz3[D.Teile.Count];
        Parallel.For(0, l.Length, x =>
        {
            var t = D.Teile[x]; var P = new Vector3[t.P.Length]; var N = new Vector3[t.P.Length]; if (t.Haut >= 0) { var m = Bindung(t.Haut, welt).Select(q => q * zu).ToArray(); for (var i = 0; i < P.Length; i++) { P[i] = Haut(t, m, i, t.P[i], false); N[i] = Haut(t, m, i, t.N[i], true); } } else { var m = welt[t.Knoten] * zu; for (var i = 0; i < P.Length; i++) { P[i] = Vector3.Transform(t.P[i], m); N[i] = Vector3.TransformNormal(t.N[i], m); } }
            var s = t.Material >= 0 ? D.Stoffe[t.Material] : new("", new(.6f), .7f, 0, 0, -1); l[x] = new() { Name = t.Name, P = P, N = N, Uv = t.Uv, I = t.I, A = new(s.Farbe, s.Bild >= 0 ? bild?.Invoke(s.Bild) : null, s.Schnitt, Math.Clamp(s.Rau, .15f, 1), s.Metall) };
        }); return [.. l];
    }

    /// <summary>Prüft Maßstab, Stand, Ausrichtung, Namen, Gewichte und Lizenz. Gut = null heißt Hinweis.</summary>
    public List<(string Was, bool? Gut, string Text)> Pruefen()
    {
        var l = new List<(string, bool?, string)>(); var h = Hoehe * S.Faktor; l.Add(("Maßstab", h is >= .4f and <= 2.6f, h is >= .4f and <= 2.6f ? string.Create(De, $"{h:0.00} m groß.") : string.Create(De, $"Die Figur ist {h:0.##} m groß. Stelle den Maßstab richtig.")));
        l.Add(("Gelenke", S.Brauchbar, S.Brauchbar ? $"{G.Length} Gelenke, alle nötigen erkannt." : "Nicht erkannt: " + string.Join(", ", S.Fehlt) + ". Ordne sie von Hand zu.")); var dop = S.Namen.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToList(); l.Add(("Namen", dop.Count == 0, dop.Count == 0 ? "Jedes Gelenk hat einen eigenen Namen." : $"Doppelt vorhanden: {string.Join(", ", dop.Take(3))}."));
        if (S.Brauchbar) { l.Add(("Ausrichtung", S.Basis.W > .9999f, S.Basis.W > .9999f ? "Steht aufrecht und schaut nach vorn." : "Steht in der Datei anders. Trendo richtet die Figur beim Export auf.")); var bo = S.Boden; l.Add(("Stand", MathF.Abs(bo) < .02f, MathF.Abs(bo) < .02f ? "Die Sohlen stehen auf dem Boden." : string.Create(De, $"Die Sohlen liegen {MathF.Abs(bo) * 100:0.#} cm {(bo > 0 ? "über" : "unter")} dem Nullpunkt."))); }
        int ohne = 0, schief = 0, ges = 0; foreach (var t in D.Teile) { if (t.Gewichte is null) continue; for (var i = 0; i < t.P.Length; i++) { ges++; var s = t.Gewichte[i * 4] + t.Gewichte[i * 4 + 1] + t.Gewichte[i * 4 + 2] + t.Gewichte[i * 4 + 3]; if (s < .01f) ohne++; else if (MathF.Abs(s - 1) > .02f) schief++; } } var mehr = D.Teile.Any(t => t.MehrAlsVier);
        l.Add(("Gewichte", ohne == 0 && schief == 0, ohne > 0 ? $"{ohne.ToString("N0", De)} {(ohne == 1 ? "Punkt hängt" : "Punkte hängen")} an keinem Gelenk." : schief > 0 && !mehr ? $"{schief.ToString("N0", De)} {(schief == 1 ? "Punkt hat" : "Punkte haben")} falsche Summen. Die Vorschau gleicht das aus." : $"{ges.ToString("N0", De)} Punkte, alle gebunden.")); if (mehr) l.Add(("Einflüsse", null, "Manche Punkte hängen an mehr als vier Gelenken. Die Vorschau nutzt die ersten vier."));
        var fest = D.Teile.Count(t => t.Haut < 0); if (fest > 0) l.Add(("Feste Teile", null, $"{fest} {(fest == 1 ? "Teil bewegt" : "Teile bewegen")} sich nicht mit dem Skelett.")); var sk = G.Any(k => MathF.Abs(D.K[k].S.X - D.K[k].S.Y) > .001f * MathF.Abs(D.K[k].S.X) || MathF.Abs(D.K[k].S.X - D.K[k].S.Z) > .001f * MathF.Abs(D.K[k].S.X)); if (sk) l.Add(("Verzerrung", false, "Ein Gelenk ist ungleichmäßig skaliert."));
        l.Add(("Lizenz", Mixamo ? false : Herkunft.Length > 0 ? true : null, Mixamo ? "Mixamo-Figur: Sie darf nur im fertigen Spiel weitergegeben werden. Der Export ist hier gesperrt, nutze „Spiele bauen“." : Herkunft.Length > 0 ? Herkunft : "In der Datei steht keine Lizenz. Kläre sie, bevor du die Figur weitergibst.")); return l;
    }

    /// <summary>T-0824m: Die Person hat noch nicht gesagt, woher die eingelesene Figur stammt.</summary>
    public bool Offen { get; set; }
    public const string FigurOffen = "Die Figur ist eingelesen. Wähl unter „Figur“ zuerst, woher sie stammt.";
    public const string MixamoFigur = "Mixamo-Figuren darf Trendo nicht einzeln ausgeben. Nutze sie im fertigen Spiel über „Spiele bauen“.";
    /// <summary>GLB mit allen Bewegungen. Mixamo-Bewegungen und solche ohne Angabe der Herkunft sind gesperrt. Vorwärtsweg liegt auf dem Wurzelgelenk, sonst auf dem Becken.</summary>
    public byte[] Glb(IReadOnlyList<Ablauf> ab, bool amPlatz, bool alteBehalten = false, bool godot = false)
    {
        if (Mixamo) throw new InvalidOperationException(MixamoFigur); if (Offen) throw new InvalidOperationException(FigurOffen); for (var i = 0; i < ab.Count; i++) if (ab[i].Quelle.Length > 0) throw new InvalidOperationException(ab[i].Quelle == "mixamo" ? $"Bewegung {i + 1} in der Liste stammt von Mixamo. Solche Bewegungen darf Trendo nicht einzeln ausgeben. Lösch sie hier für die Ausgabe und nutze sie im fertigen Spiel über „Spiele bauen“." : $"Bewegung {i + 1} in der Liste ist eingelesen. Wähl unter „Bewegung“ zuerst, woher sie stammt."); if (ab.Count > 0 && !S.Brauchbar) throw new InvalidOperationException("Der Figur fehlen Gelenke: " + string.Join(", ", S.Fehlt) + ".");
        var neu = new List<(string, float[], List<(int, string, float[])>)>(); var namen = new HashSet<string>(); foreach (var a in ab)
        {
            var n = a.Bilder.Count; var la = new (Vector3 T, Quaternion R)[n][]; Parallel.For(0, n, i => la[i] = Lage(a.Bilder[i], amPlatz || a.Weg.Count != n ? default : a.Weg[i])); var kv = new List<(int, string, float[])>(); foreach (var k in G)
            {
                var r = new float[n * 4]; var t = new float[n * 3]; Quaternion vor = la[0][k].R; bool dr = false, dt = false; for (var i = 0; i < n; i++) { var q = la[i][k].R; if (Quaternion.Dot(q, vor) < 0) q = -q; vor = q; (r[i * 4], r[i * 4 + 1], r[i * 4 + 2], r[i * 4 + 3]) = (q.X, q.Y, q.Z, q.W); var p = la[i][k].T; (t[i * 3], t[i * 3 + 1], t[i * 3 + 2]) = (p.X, p.Y, p.Z); dr |= MathF.Abs(Quaternion.Dot(q, D.K[k].R)) < .9999999f; dt |= (p - D.K[k].T).LengthSquared() > 1e-10f * MathF.Max(1e-6f, p.LengthSquared()); }
                if (dr) kv.Add((k, "rotation", r)); if (dt && (k == G[S.Von[0][0]] || S.Wurzel >= 0 && k == G[S.Wurzel])) kv.Add((k, "translation", t));
            }
            var b = a.Name.Trim(); if (b.Length == 0) b = "Bewegung"; if (godot && a.Schleife) b += "-loop"; var e = b; for (var i = 2; !namen.Add(e); i++) e = $"{b} {i}"; if (kv.Count > 0) neu.Add((e, [.. Enumerable.Range(0, n).Select(i => i / a.Rate)], kv));
        }
        return D.Schreiben(neu, alteBehalten, S.Faktor, S.Basis.W > .9999f ? null : S.Basis);
    }

    public string Lizenztext(string herkunft) => $"Figur: {(Herkunft.Length == 0 && herkunft.Length == 0 ? "Lizenz nicht angegeben. Bitte vor der Weitergabe klären." : string.Join(Environment.NewLine + "Angabe: ", new[] { Herkunft, herkunft }.Where(h => h.Length > 0).Distinct()))}{Environment.NewLine}Bewegungen: mit Trendo OS erstellt. Für eingelesene Bewegungen gilt die Lizenz ihrer Quelle.{Environment.NewLine}";
    public byte[] Paket(string ziel, string name, IReadOnlyList<Ablauf> ab, bool amPlatz, string herkunft)
    {
        using var m = new MemoryStream(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true))
        {
            void Datei(string n, byte[] b) { var e = z.CreateEntry(n, CompressionLevel.Optimal); e.LastWriteTime = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero); using var s = e.Open(); s.Write(b); } Datei(name + ".glb", Glb(ab, amPlatz, false, ziel == "godot")); Datei("LIZENZ.txt", Encoding.UTF8.GetBytes(Lizenztext(herkunft)));
            Datei("LIESMICH.txt", Encoding.UTF8.GetBytes(ziel == "godot" ? $"Godot 4: Lege {name}.glb in den Projektordner. Godot liest Figur, Skelett und Bewegungen ein. Namen mit „-loop“ laufen als Schleife.\r\n" : $"Unreal Engine 5: Ziehe {name}.glb in den Content Browser und importiere sie als Skeletal Mesh mit Animationen. {(amPlatz ? "Die Bewegungen laufen am Platz." : "Der Vorwärtsweg liegt auf dem Wurzelgelenk. Schalte in der Animation „EnableRootMotion“ ein.")}\r\n"));
        }
        return m.ToArray();
    }
}
