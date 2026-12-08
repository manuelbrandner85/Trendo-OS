using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.DreiD;

/// <summary>T-0824b: liest eine GLB-Datei (glTF 2.0) mit Skelett. Fremde Dateien gelten als feindlich: nur eingebettete Daten, feste Grenzen, jede Länge geprüft. Beim Schreiben bleiben alle Originaldaten erhalten.</summary>
public sealed class GlbDatei
{
    public const int MaxBytes = 200 * 1024 * 1024, MaxKnoten = 20000, MaxGelenke = 1000, MaxPunkte = 3_000_000, MaxBilder = 256, MaxHaeute = 256, MaxTeile = 20_000, MaxKurven = 200_000, MaxEintraege = 3_000_000;
    /// <summary>Speicher, den eine Datei beim Lesen insgesamt anlegen darf. Jede Zahlenreihe, jedes Bild und jedes Netz zählt vor dem Anlegen.</summary>
    public const long MaxSpeicher = 512L * 1024 * 1024; long _frei; readonly CancellationToken _ct; readonly Dictionary<(int, int), (float[] W, int N)> _reihen = []; readonly Dictionary<(int, int), byte[]> _bilder = [];
    void Belegen(long bytes) { if (bytes > _frei) throw Kaputt("Die Datei braucht beim Lesen zu viel Speicher. Verkleinere Bilder, Netze oder Bewegungen."); _frei -= bytes; }
    public JsonObject Json { get; } public byte[] Bin { get; }
    public sealed record Knoten(string Name, int Eltern, Vector3 T, Quaternion R, Vector3 S, int Netz, int Haut);
    public sealed record Teil(string Name, int Knoten, int Haut, int Material, Vector3[] P, Vector3[] N, Vector2[]? Uv, int[] I, int[]? Gelenke, float[]? Gewichte, bool MehrAlsVier);
    public sealed record Haut(int[] Gelenke, Matrix4x4[] Invers);
    public sealed record Stoff(string Name, Vector3 Farbe, float Rau, float Metall, float Schnitt, int Bild);
    public sealed record Kurve(int Knoten, string Pfad, float[] Zeiten, float[] Werte, string Art);
    public sealed record Animation(string Name, List<Kurve> Kurven) { public float Dauer => Kurven.Count == 0 ? 0 : Kurven.Max(k => k.Zeiten.Length == 0 ? 0 : k.Zeiten[^1]); }
    public List<Knoten> K { get; } = []; public List<Teil> Teile { get; } = []; public List<Haut> Haeute { get; } = []; public List<Stoff> Stoffe { get; } = []; public List<byte[]> Bilder { get; } = []; public List<Animation> Animationen { get; } = [];
    /// <summary>Knoten so geordnet, dass Eltern vor Kindern kommen.</summary>
    public int[] Reihe { get; } public int Dreiecke => Teile.Sum(t => t.I.Length / 3);

    /// <summary>Nennt die Datei irgendwo Mixamo (Gelenke, Bewegungen, Haut, Programm)? Umbenannte Dateien erkennt das nicht.</summary>
    public bool Mixamo => _mixamo ??= Json.ToJsonString().Contains("mixamo", StringComparison.OrdinalIgnoreCase); bool? _mixamo;
    static InvalidDataException Kaputt(string s) => new(s);
    public GlbDatei(byte[] b, long speicher = MaxSpeicher, CancellationToken ct = default)
    {
        _frei = speicher; _ct = ct; if (b.Length > MaxBytes) throw Kaputt("Die Datei ist größer als 200 MB."); if (b.Length < 28 || BinaryPrimitives.ReadUInt32LittleEndian(b) != 0x46546C67) throw Kaputt("Das ist keine GLB-Datei.");
        if (BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(4)) != 2) throw Kaputt("Nur glTF 2.0 wird gelesen."); var ges = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(8)); if (ges > b.Length || ges < 28) throw Kaputt("Die GLB-Datei ist abgeschnitten.");
        var jl = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(12)); if (BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(16)) != 0x4E4F534A || jl > ges - 20 || jl > 64 * 1024 * 1024) throw Kaputt("Die GLB-Datei ist beschädigt.");
        if (b.AsSpan(20, (int)jl).Count((byte)',') > MaxEintraege) throw Kaputt("Die Beschreibung in der GLB-Datei ist zu umfangreich.");
        try { Json = JsonNode.Parse(b.AsSpan(20, (int)jl), null, new JsonDocumentOptions { MaxDepth = 64 }) as JsonObject ?? throw Kaputt("Die GLB-Datei ist beschädigt."); } catch (JsonException) { throw Kaputt("Die Beschreibung in der GLB-Datei ist beschädigt."); }
        Bin = []; var o = 20 + (long)jl; if (o + 8 <= ges) { var bl = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan((int)o)); if (BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan((int)o + 4)) == 0x004E4942) { if (o + 8 + bl > ges) throw Kaputt("Die GLB-Datei ist abgeschnitten."); Bin = b.AsSpan((int)o + 8, (int)bl).ToArray(); } }
        try { Reihe = Lesen(); } catch (Exception ex) when (ex is InvalidOperationException or FormatException or IndexOutOfRangeException or ArgumentException or OverflowException or InvalidCastException) { throw Kaputt("Die GLB-Datei ist beschädigt."); }
        _reihen.Clear(); _bilder.Clear();
    }

    static JsonArray Arr(JsonNode? n) => n as JsonArray ?? [];
    static int Z(JsonNode? n, int ohne = -1) => n is null ? ohne : n.GetValue<JsonElement>() is var e && e.TryGetInt32(out var i) ? i : checked((int)e.GetDouble());
    static float F(JsonNode? n, float ohne = 0) { if (n is null) return ohne; var v = (float)n.GetValue<JsonElement>().GetDouble(); return float.IsFinite(v) ? v : throw Kaputt("Die GLB-Datei enthält ungültige Zahlen."); }
    static string S(JsonNode? n, string ohne = "") { var s = n is null ? ohne : n.GetValue<string>(); s = new string([.. s.Where(c => !char.IsControl(c))]); return s.Length > 120 ? s[..120] : s; }
    static Vector3 V3(JsonNode? n, Vector3 ohne) => n is JsonArray { Count: 3 } a ? new(F(a[0]), F(a[1]), F(a[2])) : ohne;
    static int Bereich(int i, int n, string was) => i >= 0 && i < n ? i : throw Kaputt($"Die GLB-Datei verweist auf {was}, die es nicht gibt.");

    int[] Lesen()
    {
        var noetig = Arr(Json["extensionsRequired"]).Select(x => S(x)).Where(x => x is not ("KHR_materials_unlit" or "KHR_texture_transform" or "KHR_mesh_quantization" or "KHR_materials_emissive_strength")).ToList(); if (noetig.Count > 0) throw Kaputt($"Die Datei ist besonders gepackt ({noetig[0]}). Exportiere sie ohne Kompression als GLB.");
        foreach (var x in Arr(Json["buffers"])) if (x?["uri"] is not null) throw Kaputt("Die Datei verweist auf andere Dateien. Nimm eine GLB-Datei, in der alles enthalten ist."); if (Arr(Json["buffers"]).Count > 1) throw Kaputt("Die GLB-Datei hat mehr als einen Datenblock.");
        var kn = Arr(Json["nodes"]); if (kn.Count > MaxKnoten) throw Kaputt("Die Datei hat zu viele Knoten."); var el = new int[kn.Count]; Array.Fill(el, -1);
        for (var i = 0; i < kn.Count; i++) foreach (var c in Arr(kn[i]?["children"])) { var k = Bereich(Z(c), kn.Count, "Knoten"); if (el[k] >= 0 || k == i) throw Kaputt("Der Aufbau der Knoten ist ungültig."); el[k] = i; }
        for (var i = 0; i < kn.Count; i++)
        {
            var n = kn[i] as JsonObject ?? throw Kaputt("Die GLB-Datei ist beschädigt."); var t = V3(n["translation"], default); var s = V3(n["scale"], Vector3.One); var r = n["rotation"] is JsonArray { Count: 4 } q ? Quaternion.Normalize(new(F(q[0]), F(q[1]), F(q[2]), F(q[3], 1))) : Quaternion.Identity; if (!float.IsFinite(r.W)) r = Quaternion.Identity;
            if (n["matrix"] is JsonArray { Count: 16 } m && !Matrix4x4.Decompose(Mat([.. m.Select(x => F(x))], 0), out s, out r, out t)) throw Kaputt($"Der Knoten „{S(n["name"])}“ ist verzerrt."); K.Add(new(S(n["name"], "Knoten " + i), el[i], t, r, s, Z(n["mesh"]), Z(n["skin"])));
        }
        var reihe = new List<int>(kn.Count); var kinder = Enumerable.Range(0, kn.Count).ToLookup(i => el[i]); var st = new Stack<int>(kinder[-1].Reverse()); while (st.Count > 0) { var i = st.Pop(); reihe.Add(i); foreach (var c in kinder[i].Reverse()) st.Push(c); }
        if (reihe.Count != kn.Count) throw Kaputt("Die Knoten hängen im Kreis zusammen.");
        if (Arr(Json["skins"]).Count > MaxHaeute) throw Kaputt("Die Datei hat zu viele Skelette."); if (Arr(Json["images"]).Count > MaxBilder) throw Kaputt($"Die Datei hat mehr als {MaxBilder} Bilder."); if (Arr(Json["animations"]).Sum(a => (long)Arr(a?["channels"]).Count) > MaxKurven) throw Kaputt("Die Datei hat zu viele Bewegungskurven.");
        foreach (var x in Arr(Json["skins"]))
        {
            var g = Arr(x?["joints"]).Select(j => Bereich(Z(j), kn.Count, "Gelenke")).ToArray(); if (g.Length is 0 or > MaxGelenke) throw Kaputt("Das Skelett hat keine oder zu viele Gelenke."); Belegen(g.Length * 68L); var inv = new Matrix4x4[g.Length]; Array.Fill(inv, Matrix4x4.Identity);
            if (x!["inverseBindMatrices"] is { } ib) { var w = Werte(Z(ib), 16, out var n); if (n < g.Length) throw Kaputt("Dem Skelett fehlen Bindedaten."); for (var i = 0; i < g.Length; i++) inv[i] = Mat(w, i * 16); }
            Haeute.Add(new(g, inv));
        }
        foreach (var x in Arr(Json["images"]))
        {
            if (x?["uri"] is { } u) { var s = u.GetValue<string>(); var i = s.IndexOf(";base64,", StringComparison.Ordinal); if (!s.StartsWith("data:image/", StringComparison.Ordinal) || i < 0 || i > 40) throw Kaputt("Die Datei verweist auf andere Dateien. Nimm eine GLB-Datei, in der alles enthalten ist."); Belegen(s.Length * 3L); Bilder.Add(Convert.FromBase64String(s[(i + 8)..])); }
            else { var (a, n, _) = Sicht(Z(x?["bufferView"])); if (!_bilder.TryGetValue((a, n), out var q)) { Belegen(n); _bilder[(a, n)] = q = Bin.AsSpan(a, n).ToArray(); } Bilder.Add(q); }
        }
        var tex = Arr(Json["textures"]);
        foreach (var x in Arr(Json["materials"]))
        {
            var p = x?["pbrMetallicRoughness"]; var f = p?["baseColorFactor"] is JsonArray { Count: 4 } a ? new Vector3(F(a[0]), F(a[1]), F(a[2])) : Vector3.One; var ti = Z(p?["baseColorTexture"]?["index"]); var bi = ti >= 0 && ti < tex.Count ? Z(tex[ti]?["source"]) : -1;
            Stoffe.Add(new(S(x?["name"]), f, F(p?["roughnessFactor"], 1), F(p?["metallicFactor"], 1), S(x?["alphaMode"]) is "MASK" or "BLEND" ? F(x?["alphaCutoff"], .5f) : 0, bi < Bilder.Count ? bi : -1));
        }
        var netze = Arr(Json["meshes"]); long punkte = 0; // Netze mal Knoten zählt vorab und ganz, auch Einträge, die später übersprungen werden
        if (K.Sum(k => k.Netz >= 0 && k.Netz < netze.Count ? (long)Arr(netze[k.Netz]?["primitives"]).Count : 0) > MaxTeile) throw Kaputt("Die Datei hat zu viele Teile.");
        for (var i = 0; i < K.Count; i++)
        {
            _ct.ThrowIfCancellationRequested(); if (K[i].Netz < 0) continue; var m = netze[Bereich(K[i].Netz, netze.Count, "Netze")]; if (K[i].Haut >= 0) Bereich(K[i].Haut, Haeute.Count, "Skelette");
            foreach (var pr in Arr(m?["primitives"]))
            {
                if (Z(pr?["mode"], 4) != 4 || pr?["attributes"] is not JsonObject at || at["POSITION"] is null) continue; _ct.ThrowIfCancellationRequested(); var po = Werte(Z(at["POSITION"]), 3, out var n); if ((punkte += n) > MaxPunkte) throw Kaputt("Die Datei hat mehr als drei Millionen Punkte."); Belegen(200 + n * 24L); var P = new Vector3[n]; for (var v = 0; v < n; v++) P[v] = new(po[v * 3], po[v * 3 + 1], po[v * 3 + 2]);
                int[] ix; if (pr["indices"] is { } q) { var w = Werte(Z(q), 1, out var c); Belegen(c * 4L); ix = new int[c - c % 3]; for (var v = 0; v < ix.Length; v++) ix[v] = Bereich((int)w[v], n, "Punkte"); } else { Belegen(n * 4L); ix = [.. Enumerable.Range(0, n - n % 3)]; }
                var N = new Vector3[n]; if (at["NORMAL"] is { } no) { var w = Werte(Z(no), 3, out var c); if (c != n) throw Kaputt("Die Normalen passen nicht zu den Punkten."); for (var v = 0; v < n; v++) N[v] = new(w[v * 3], w[v * 3 + 1], w[v * 3 + 2]); } else { for (var v = 0; v < ix.Length; v += 3) { var k = Vector3.Cross(P[ix[v + 1]] - P[ix[v]], P[ix[v + 2]] - P[ix[v]]); N[ix[v]] += k; N[ix[v + 1]] += k; N[ix[v + 2]] += k; } for (var v = 0; v < n; v++) N[v] = N[v].LengthSquared() > 1e-20f ? Vector3.Normalize(N[v]) : Vector3.UnitY; }
                Vector2[]? uv = null; if (at["TEXCOORD_0"] is { } te) { var w = Werte(Z(te), 2, out var c); if (c != n) throw Kaputt("Die Bildkoordinaten passen nicht zu den Punkten."); Belegen(n * 8L); uv = new Vector2[n]; for (var v = 0; v < n; v++) uv[v] = new(w[v * 2], w[v * 2 + 1]); }
                int[]? g = null; float[]? ge = null; if (K[i].Haut >= 0 && at["JOINTS_0"] is { } jo && at["WEIGHTS_0"] is { } we) { var w = Werte(Z(jo), 4, out var c); ge = Werte(Z(we), 4, out var c2); if (c != n || c2 != n) throw Kaputt("Die Gewichte passen nicht zu den Punkten."); Belegen(n * 16L); var max = Haeute[K[i].Haut].Gelenke.Length; g = [.. w.Select(x => Bereich((int)x, max, "Gelenke"))]; }
                var mi = Z(pr["material"]); Teile.Add(new(S(m?["name"]), i, g is null ? -1 : K[i].Haut, mi < Stoffe.Count ? mi : -1, P, N, uv, ix, g, ge, at["JOINTS_1"] is not null));
            }
        }
        var geprueft = new HashSet<int>(); foreach (var x in Arr(Json["animations"]).Take(500))
        {
            var sa = Arr(x?["samplers"]); var l = new List<Kurve>(); foreach (var c in Arr(x?["channels"]))
            {
                var pf = S(c?["target"]?["path"]); if (pf is not ("rotation" or "translation" or "scale") || c!["target"]!["node"] is null) continue; var s = sa[Bereich(Z(c["sampler"]), sa.Count, "Kurven")]; var zt = Werte(Z(s?["input"]), 1, out var nz); var w = Werte(Z(s?["output"]), pf == "rotation" ? 4 : 3, out var nw); var art = S(s?["interpolation"], "LINEAR");
                if (nz == 0 || nw != nz * (art == "CUBICSPLINE" ? 3 : 1)) throw Kaputt("Eine Bewegung in der Datei ist unvollständig."); if (geprueft.Add(Z(s?["input"]))) for (var i = 1; i < nz; i++) if (zt[i] < zt[i - 1]) throw Kaputt("Eine Bewegung in der Datei hat ungültige Zeiten."); l.Add(new(Bereich(Z(c["target"]!["node"]), K.Count, "Knoten"), pf, zt, w, art));
            }
            if (l.Count > 0) Animationen.Add(new(S(x?["name"], "Bewegung " + (Animationen.Count + 1)), l));
        }
        return [.. reihe];
    }

    (int Ab, int Laenge, int Schritt) Sicht(int i)
    {
        var v = Arr(Json["bufferViews"]); var x = v[Bereich(i, v.Count, "Datenblöcke")]; int a = Z(x?["byteOffset"], 0), n = Z(x?["byteLength"], 0); if (a < 0 || n < 0 || (long)a + n > Bin.Length) throw Kaputt("Die GLB-Datei verweist hinter ihr Ende."); return (a, n, Z(x?["byteStride"], 0));
    }

    /// <summary>Eine Zahlenreihe. Mehrere Verweise auf dieselbe Reihe bekommen dasselbe Feld, niemand ändert es.</summary>
    float[] Werte(int i, int teile, out int anzahl) { if (!_reihen.TryGetValue((i, teile), out var r)) { var w = Holen(i, teile, out var n); _reihen[(i, teile)] = r = (w, n); } anzahl = r.N; return r.W; }
    float[] Holen(int i, int teile, out int anzahl)
    {
        var l = Arr(Json["accessors"]); _ct.ThrowIfCancellationRequested(); var a = l[Bereich(i, l.Count, "Zahlenreihen")] as JsonObject ?? throw Kaputt("Die GLB-Datei ist beschädigt: Eine Zahlenreihe ist leer."); if (a["sparse"] is not null) throw Kaputt("Die Datei nutzt lückenhafte Zahlenreihen. Exportiere sie neu als GLB."); anzahl = Z(a["count"], 0); var ty = S(a["type"]) switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT4" => 16, _ => 0 }; if (ty < teile || anzahl < 0 || anzahl > 20_000_000) throw Kaputt("Eine Zahlenreihe in der Datei hat die falsche Form.");
        var ct = Z(a["componentType"]); var gr = ct switch { 5120 or 5121 => 1, 5122 or 5123 => 2, 5125 or 5126 => 4, _ => throw Kaputt("Eine Zahlenreihe hat ein unbekanntes Format.") }; var norm = a["normalized"]?.GetValue<bool>() == true; if (a["bufferView"] is null) throw Kaputt("Eine Zahlenreihe in der Datei hat keine Daten.");
        var (ab, len, sch) = Sicht(Z(a["bufferView"])); var of = Z(a["byteOffset"], 0); if (sch == 0) sch = ty * gr; if (of < 0 || sch < ty * gr || anzahl > 0 && of + (long)(anzahl - 1) * sch + ty * gr > len) throw Kaputt("Die GLB-Datei verweist hinter ihr Ende.");
        Belegen(anzahl * 4L * teile); var r = new float[anzahl * teile]; for (var k = 0; k < anzahl; k++) for (var c = 0; c < teile; c++)
        {
            var s = Bin.AsSpan(ab + of + k * sch + c * gr); var v = ct switch { 5126 => BinaryPrimitives.ReadSingleLittleEndian(s), 5125 => BinaryPrimitives.ReadUInt32LittleEndian(s), 5123 => norm ? BinaryPrimitives.ReadUInt16LittleEndian(s) / 65535f : BinaryPrimitives.ReadUInt16LittleEndian(s), 5122 => norm ? Math.Max(-1, BinaryPrimitives.ReadInt16LittleEndian(s) / 32767f) : BinaryPrimitives.ReadInt16LittleEndian(s), 5121 => norm ? s[0] / 255f : s[0], _ => norm ? Math.Max(-1, (sbyte)s[0] / 127f) : (sbyte)s[0] };
            r[k * teile + c] = float.IsFinite(v) ? v : throw Kaputt("Die GLB-Datei enthält ungültige Zahlen.");
        }
        // Große Indizes verlieren in float Genauigkeit erst über 16 Millionen; so viele Punkte sind nicht erlaubt.
        return r;
    }
    static Matrix4x4 Mat(float[] w, int o) => new(w[o], w[o + 1], w[o + 2], w[o + 3], w[o + 4], w[o + 5], w[o + 6], w[o + 7], w[o + 8], w[o + 9], w[o + 10], w[o + 11], w[o + 12], w[o + 13], w[o + 14], w[o + 15]);

    public static Matrix4x4 Lokal(Vector3 t, Quaternion r, Vector3 s) => Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromQuaternion(r) * Matrix4x4.CreateTranslation(t);
    /// <summary>Lage aller Knoten im Raum. Ohne Angabe gilt die Ruhelage.</summary>
    public Matrix4x4[] Welt(IReadOnlyList<(Vector3 T, Quaternion R)>? lage = null) { var w = new Matrix4x4[K.Count]; foreach (var i in Reihe) { var k = K[i]; var l = Lokal(lage?[i].T ?? k.T, lage?[i].R ?? k.R, k.S); w[i] = k.Eltern < 0 ? l : l * w[k.Eltern]; } return w; }

    /// <summary>Werte einer Animation zum Zeitpunkt t, übrige Knoten in Ruhelage.</summary>
    public (Vector3 T, Quaternion R)[] Abspielen(Animation a, float t)
    {
        var l = K.Select(k => (k.T, k.R)).ToArray(); foreach (var k in a.Kurven)
        {
            if (k.Pfad == "scale") continue; var n = k.Pfad == "rotation" ? 4 : 3; int i = Array.BinarySearch(k.Zeiten, t); if (i < 0) i = ~i - 1; var j = Math.Clamp(i + 1, 0, k.Zeiten.Length - 1); i = Math.Clamp(i, 0, k.Zeiten.Length - 1); var d = k.Zeiten[j] - k.Zeiten[i]; var f = d <= 0 || k.Art == "STEP" ? 0 : Math.Clamp((t - k.Zeiten[i]) / d, 0, 1);
            Vector4 W(int q, int teil) { var o = (k.Art == "CUBICSPLINE" ? q * 3 + teil : q) * n; return new(k.Werte[o], k.Werte[o + 1], k.Werte[o + 2], n == 4 ? k.Werte[o + 3] : 0); }
            Vector4 v; if (k.Art == "CUBICSPLINE") { float f2 = f * f, f3 = f2 * f; v = W(i, 1) * (2 * f3 - 3 * f2 + 1) + W(i, 2) * (d * (f3 - 2 * f2 + f)) + W(j, 1) * (3 * f2 - 2 * f3) + W(j, 0) * (d * (f3 - f2)); } else if (n == 3) v = Vector4.Lerp(W(i, 1), W(j, 1), f); else { Vector4 x = W(i, 1), y = W(j, 1); var q = Quaternion.Slerp(Quaternion.Normalize(new(x.X, x.Y, x.Z, x.W)), Quaternion.Normalize(new(y.X, y.Y, y.Z, y.W)), f); v = new(q.X, q.Y, q.Z, q.W); }
            if (n == 3) l[k.Knoten].T = new(v.X, v.Y, v.Z); else { var q = Quaternion.Normalize(new(v.X, v.Y, v.Z, v.W)); if (float.IsFinite(q.W)) l[k.Knoten].R = q; }
        }
        return l;
    }

    /// <summary>Schreibt die Datei mit neuen Bewegungen. Netz, Skelett, Bilder und Lizenzangaben bleiben unverändert.</summary>
    public byte[] Schreiben(IReadOnlyList<(string Name, float[] Zeiten, List<(int Knoten, string Pfad, float[] Werte)> Kurven)> neu, bool alteBehalten, float faktor = 1, Quaternion? drehung = null, string? copyright = null)
    {
        var j = (JsonObject)Json.DeepClone(); using var bin = new MemoryStream(); bin.Write(Bin); JsonArray L(string n) { if (j[n] is JsonArray a) return a; var x = new JsonArray(); j[n] = x; return x; } var bv = L("bufferViews"); var ac = L("accessors"); var an = alteBehalten ? L("animations") : []; if (!alteBehalten) { j.Remove("animations"); if (neu.Count > 0) j["animations"] = an; }
        int Reihe(float[] w, int teile, bool grenzen)
        {
            while (bin.Length % 4 != 0) bin.WriteByte(0); var ab = bin.Length; var b = new byte[w.Length * 4]; for (var i = 0; i < w.Length; i++) BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(i * 4), w[i]); bin.Write(b); bv.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = ab, ["byteLength"] = b.Length });
            var a = new JsonObject { ["bufferView"] = bv.Count - 1, ["componentType"] = 5126, ["count"] = w.Length / teile, ["type"] = teile == 1 ? "SCALAR" : "VEC" + teile }; if (grenzen) { a["min"] = new JsonArray(w.Min()); a["max"] = new JsonArray(w.Max()); } ac.Add(a); return ac.Count - 1;
        }
        foreach (var (name, zeiten, kurven) in neu)
        {
            var zt = Reihe(zeiten, 1, true); JsonArray sa = [], ch = []; foreach (var (kn, pf, w) in kurven) { sa.Add(new JsonObject { ["input"] = zt, ["output"] = Reihe(w, pf == "rotation" ? 4 : 3, false), ["interpolation"] = "LINEAR" }); ch.Add(new JsonObject { ["sampler"] = sa.Count - 1, ["target"] = new JsonObject { ["node"] = kn, ["path"] = pf } }); }
            an.Add(new JsonObject { ["name"] = name, ["samplers"] = sa, ["channels"] = ch });
        }
        if (faktor != 1 || drehung is { IsIdentity: false })
        {
            var kn = L("nodes"); var wurzeln = new JsonArray([.. Enumerable.Range(0, K.Count).Where(i => K[i].Eltern < 0).Select(i => (JsonNode)i)]); var q = drehung ?? Quaternion.Identity; kn.Add(new JsonObject { ["name"] = "Trendo_Massstab", ["children"] = wurzeln, ["scale"] = new JsonArray(faktor, faktor, faktor), ["rotation"] = new JsonArray(q.X, q.Y, q.Z, q.W) }); j["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(kn.Count - 1) }); j["scene"] = 0;
        }
        if (copyright is { Length: > 0 }) { if (j["asset"] is not JsonObject x) j["asset"] = x = new JsonObject { ["version"] = "2.0" }; if (S(x["copyright"]).Length == 0) x["copyright"] = copyright; }
        while (bin.Length % 4 != 0) bin.WriteByte(0); j["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = bin.Length }); return MaterialAusgabe.GlbPacken(j, bin.ToArray());
    }
}
