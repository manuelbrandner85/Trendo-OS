using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;

namespace Trendo.Core.DreiD;

/// <summary>T-0824b: Kartensätze einlesen und ausgeben (PNG, GLB, Unreal, Godot). Alle Ausgaben nehmen dieselben Karten, die Vorschau und Prüfung zeigen.</summary>
public static class MaterialAusgabe
{
    // ---------------- Einlesen ----------------

    public static readonly (string Rolle, string Name)[] Rollen = [("farbe", "Farbe"), ("normal", "Normalen (OpenGL)"), ("normaldx", "Normalen (DirectX)"), ("rauheit", "Rauheit"), ("metall", "Metall"), ("hoehe", "Höhe"), ("ao", "Verdeckung"), ("orm", "ORM")];

    static readonly (string Rolle, string[] Worte)[] Marken = [("orm", ["orm", "arm", "occlusionroughnessmetallic"]), ("normal", ["normal", "nor", "nrm", "normalgl", "normaldx", "n", "normalmap"]), ("rauheit", ["rauheit", "roughness", "rough", "r"]), ("metall", ["metall", "metallic", "metalness", "metal", "m"]), ("hoehe", ["hoehe", "höhe", "height", "displacement", "disp", "bump", "h"]), ("ao", ["ao", "ambientocclusion", "occlusion"]), ("farbe", ["farbe", "color", "colour", "albedo", "basecolor", "base", "diff", "diffuse", "col", "bc", "d"])];
    /// <summary>Erkennt die Karte am Dateinamen, wie ihn freie Materialsammlungen verwenden. Die letzte passende Wortmarke zählt, denn davor steht der Name des Materials („metal_plate_diff“). null = unbekannt.</summary>
    public static string? Rolle(string datei)
    {
        var name = Path.GetFileNameWithoutExtension(datei); var t = name.ToLowerInvariant().Split(['_', '-', ' ', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        var r = t.Reverse().Select(x => Marken.FirstOrDefault(m => m.Worte.Contains(x)).Rolle).FirstOrDefault(x => x is not null); return r == "normal" && (t.Any(x => x is "dx" or "directx" or "normaldx") || name.StartsWith("T_", StringComparison.Ordinal)) ? "normaldx" : r;
    }

    public static MatKarten AusKarten(IReadOnlyDictionary<string, RgbBild> b, MatProjekt p, int px = 0)
    {
        if (!b.TryGetValue("farbe", out var farbe)) throw new InvalidDataException("Die Farbkarte fehlt. Ihr Dateiname braucht „color“, „albedo“, „diff“ oder „farbe“.");
        foreach (var (r, x) in b) if (x.B != x.H) throw new InvalidDataException($"Die Karte „{Rollen.First(q => q.Rolle == r).Name}“ ist nicht quadratisch ({x.B} × {x.H}).");
        var n = px > 0 ? px : p.Px; var k = new MatKarten(n) { Cm = p.Cm }; Skaliert(farbe, n, "farbe").CopyTo(k.Farbe, 0);
        byte[]? Grau(string rolle, int kanal) => b.TryGetValue(rolle, out var x) ? Kanal(Skaliert(x, n), kanal) : b.TryGetValue("orm", out var o) && rolle != "hoehe" ? Kanal(Skaliert(o, n), rolle switch { "ao" => 0, "rauheit" => 1, _ => 2 }) : null;
        if (Grau("rauheit", 0) is { } r1) r1.CopyTo(k.Rauheit, 0); else { Array.Fill(k.Rauheit, (byte)179); k.Hinweise.Add("Keine Rauheitskarte: überall 0,7 angenommen."); }
        if (Grau("metall", 0) is { } m1) m1.CopyTo(k.Metall, 0);
        if (Grau("hoehe", 0) is { } h1) { for (var i = 0; i < h1.Length; i++) k.Hoehe[i] = h1[i] / 255f; k.ReliefMm = p.ReliefMm; k.Hinweise.Add("Die Höhe wurde mit 8 Bit gelesen."); } else { Array.Fill(k.Hoehe, .5f); k.Hinweise.Add("Keine Höhenkarte: Das Relief kommt nur aus den Normalen."); }
        if (b.TryGetValue("normal", out var nb)) Skaliert(nb, n, "normal").CopyTo(k.Normal, 0);
        else if (b.TryGetValue("normaldx", out var nd)) { var s = Skaliert(nd, n, "normal"); for (var i = 0; i < s.Length; i++) k.Normal[i] = i % 3 == 1 ? (byte)(255 - s[i]) : s[i]; }
        else { MaterialRechner.NormalAusHoehe(k); k.Hinweise.Add(k.ReliefMm > 0 ? "Keine Normalenkarte: aus der Höhe gerechnet." : "Keine Normalenkarte: Die Fläche ist glatt."); }
        if (Grau("ao", 0) is { } a1) a1.CopyTo(k.Ao, 0); else MaterialRechner.AoAusHoehe(k);
        return k;
    }
    static byte[] Kanal(byte[] rgb, int c) { var r = new byte[rgb.Length / 3]; for (var i = 0; i < r.Length; i++) r[i] = rgb[i * 3 + c]; return r; }

    static readonly double[] Gerade = [.. Enumerable.Range(0, 256).Select(i => (double)i)], Licht = [.. Enumerable.Range(0, 256).Select(i => (double)MaterialKern.ZuLinear(i / 255f))];
    /// <summary>Auf n × n bringen: verkleinern durch Mitteln, vergrößern bilinear über den Kachelrand. Farbe wird als Licht gemittelt (sonst wird sie zu dunkel), Normalen sind danach wieder einen lang.</summary>
    static byte[] Skaliert(RgbBild b, int n, string art = "")
    {
        if (b.B == n) return b.Px; var tab = art == "farbe" ? Licht : Gerade; var r = new byte[n * n * 3]; var q = (double)b.B / n; var fein = Math.Clamp((int)Math.Ceiling(q), 1, 8);
        Parallel.For(0, n, y =>
        {
            Span<double> v = stackalloc double[3];
            for (var x = 0; x < n; x++)
            {
                for (var c = 0; c < 3; c++)
                {
                    double s = 0;
                    for (var i = 0; i < fein * fein; i++)
                    {
                        double sx = (x + (i % fein + .5) / fein) * q - .5, sy = (y + (i / fein + .5) / fein) * q - .5; int x0 = (int)Math.Floor(sx), y0 = (int)Math.Floor(sy); double tx = sx - x0, ty = sy - y0; double L(int xx, int yy) => tab[b.Px[((yy + b.H) % b.H * b.B + (xx + b.B) % b.B) * 3 + c]];
                        s += (L(x0, y0) * (1 - tx) + L(x0 + 1, y0) * tx) * (1 - ty) + (L(x0, y0 + 1) * (1 - tx) + L(x0 + 1, y0 + 1) * tx) * ty;
                    }
                    v[c] = s / (fein * fein);
                }
                if (art == "normal") { double a = v[0] - 127.5, d = v[1] - 127.5, e = v[2] - 127.5, l = Math.Sqrt(a * a + d * d + e * e); if (l > 1) (v[0], v[1], v[2]) = (127.5 + a / l * 127.5, 127.5 + d / l * 127.5, 127.5 + e / l * 127.5); }
                for (var c = 0; c < 3; c++) r[(y * n + x) * 3 + c] = (byte)(art == "farbe" ? MaterialKern.ZuSrgb((float)v[c]) * 255 + .5f : v[c] + .5);
            }
        });
        return r;
    }

    // ---------------- Ausgeben ----------------

    /// <summary>Dateiname nur aus Buchstaben, Ziffern und Unterstrich, damit Unreal und Godot ihn annehmen.</summary>
    public static string Name(MatProjekt p)
    {
        var s = p.Name.Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("Ä", "Ae").Replace("Ö", "Oe").Replace("Ü", "Ue").Replace("ß", "ss"); var r = new StringBuilder();
        foreach (var c in s) if (char.IsAsciiLetterOrDigit(c)) r.Append(c); else if (r.Length > 0 && r[^1] != '_') r.Append('_');
        var t = r.ToString().Trim('_'); return t.Length == 0 ? "Material" : t;
    }

    public static string Herkunft(MatProjekt p, MatKarten k)
    {
        var de = CultureInfo.GetCultureInfo("de-DE"); var s = new StringBuilder($"Material: {p.Name}\nKachel: {p.Cm.ToString("0.##", de)} × {p.Cm.ToString("0.##", de)} cm, {k.N} × {k.N} Bildpunkte\nRelief: {k.ReliefMm.ToString("0.##", de)} mm zwischen Schwarz und Weiß der Höhenkarte\nFarbe ist sRGB, alle anderen Karten sind linear (Non-Color).\n");
        s.Append(p.Quelle switch { "foto" => "Quelle: eigenes Foto. " + MaterialFoto.Hinweis + "\n", "karten" => "Quelle: eingelesener Kartensatz. Es gilt die Lizenz des Satzes.\n", _ => "Quelle: in Trendo aus Schichten gerechnet, ohne fremde Bilder.\n" });
        s.Append("Herkunft und Lizenz laut Eintrag: ").Append(p.Herkunft.Trim().Length > 0 ? p.Herkunft.Trim() : p.Quelle == "ebenen" ? "eigenes Werk" : "nicht eingetragen, vor der Weitergabe klären").Append('\n'); foreach (var h in k.Hinweise) s.Append("Hinweis: ").Append(h).Append('\n');
        return s.ToString();
    }

    static byte[] Zip(IEnumerable<(string Name, Func<byte[]> Inhalt)> dateien)
    {
        using var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) foreach (var (n, inhalt) in dateien) { using var s = z.CreateEntry(n, n.EndsWith(".png", StringComparison.Ordinal) ? CompressionLevel.NoCompression : CompressionLevel.Optimal).Open(); s.Write(inhalt()); }
        return ms.ToArray();
    }
    static byte[] T(string s) => Encoding.UTF8.GetBytes(s);
    static byte[] Rgb(MatKarten k, byte[] p) => PngSchreiber.Bytes8(k.N, k.N, 3, p);
    static byte[] Grau(MatKarten k, byte[] p) => PngSchreiber.Bytes8(k.N, k.N, 1, p);

    public static byte[] PngSatz(MatProjekt p, MatKarten k)
    {
        var n = Name(p); return Zip([(n + "_farbe.png", () => Rgb(k, k.Farbe)), (n + "_normal_gl.png", () => Rgb(k, k.Normal)), (n + "_normal_dx.png", () => Rgb(k, k.NormalDx())), (n + "_rauheit.png", () => Grau(k, k.Rauheit)), (n + "_metall.png", () => Grau(k, k.Metall)), (n + "_hoehe.png", () => PngSchreiber.Grau16(k.N, k.N, k.Hoehe)), (n + "_ao.png", () => Grau(k, k.Ao)), ("HERKUNFT.txt", () => T(Herkunft(p, k)))]);
    }

    public static byte[] Unreal(MatProjekt p, MatKarten k)
    {
        var n = Name(p); return Zip([($"T_{n}_BC.png", () => Rgb(k, k.Farbe)), ($"T_{n}_N.png", () => Rgb(k, k.NormalDx())), ($"T_{n}_ORM.png", () => Rgb(k, k.Orm())), ($"T_{n}_H.png", () => PngSchreiber.Grau16(k.N, k.N, k.Hoehe)), ("HERKUNFT.txt", () => T(Herkunft(p, k))),
            ("LIESMICH.txt", () => T($"So kommt „{p.Name}“ in Unreal:\n1. Alle vier PNG in den Content Browser ziehen.\n2. T_{n}_ORM: sRGB aus, Kompression „Masks“. T_{n}_H: sRGB aus, Kompression „Grayscale“. T_{n}_N ist eine DirectX-Normalenkarte, sRGB aus.\n3. Im Material: BC an Base Color, N an Normal, ORM Rot an Ambient Occlusion, Grün an Roughness, Blau an Metallic.\n4. Eine Kachel ist {(p.Cm).ToString(CultureInfo.InvariantCulture)} Unreal-Einheiten (cm) groß.\n"))]);
    }

    public static byte[] Godot(MatProjekt p, MatKarten k)
    {
        var n = Name(p); var tile = (100 / p.Cm).ToString("0.######", CultureInfo.InvariantCulture);
        var tres = $"""
            [gd_resource type="ORMMaterial3D" load_steps=4 format=3]

            [ext_resource type="Texture2D" path="{n}_farbe.png" id="1"]
            [ext_resource type="Texture2D" path="{n}_normal_gl.png" id="2"]
            [ext_resource type="Texture2D" path="{n}_orm.png" id="3"]

            [resource]
            resource_name = "{n}"
            albedo_texture = ExtResource("1")
            orm_texture = ExtResource("3")
            normal_enabled = true
            normal_texture = ExtResource("2")
            uv1_scale = Vector3({tile}, {tile}, {tile})
            uv1_triplanar = true
            uv1_world_triplanar = true
            """.ReplaceLineEndings("\n") + "\n";
        return Zip([($"{n}/{n}_farbe.png", () => Rgb(k, k.Farbe)), ($"{n}/{n}_normal_gl.png", () => Rgb(k, k.Normal)), ($"{n}/{n}_orm.png", () => Rgb(k, k.Orm())), ($"{n}/{n}.tres", () => T(tres)), ($"{n}/HERKUNFT.txt", () => T(Herkunft(p, k))),
            ($"{n}/LIESMICH.txt", () => T($"Den Ordner „{n}“ in dein Godot-4-Projekt kopieren. „{n}.tres“ ist das Material im echten Maßstab (1 Einheit = 1 m, Projektion von drei Seiten).\n"))]);
    }

    /// <summary>GLB nach glTF 2.0: eine Platte in Kachelgröße (Meter) mit eingebetteten Karten. Verdeckung, Rauheit und Metall stecken in einem Bild.</summary>
    public static byte[] Glb(MatProjekt p, MatKarten k)
    {
        float h = (float)(p.Cm / 200); float[] pos = [-h, 0, h, h, 0, h, h, 0, -h, -h, 0, -h], nor = [0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], tan = [1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1], uv = [0, 1, 1, 1, 1, 0, 0, 0]; ushort[] idx = [0, 1, 2, 0, 2, 3];
        using var bin = new MemoryStream(); var views = new JsonArray(); int V(byte[] d, int? ziel = null) { while (bin.Length % 4 != 0) bin.WriteByte(0); var o = new JsonObject { ["buffer"] = 0, ["byteOffset"] = bin.Length, ["byteLength"] = d.Length }; if (ziel is { } z) o["target"] = z; bin.Write(d); views.Add(o); return views.Count - 1; }
        static byte[] F(float[] f) { var b = new byte[f.Length * 4]; for (var i = 0; i < f.Length; i++) BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(i * 4), f[i]); return b; }
        var ib = new byte[12]; for (var i = 0; i < 6; i++) BinaryPrimitives.WriteUInt16LittleEndian(ib.AsSpan(i * 2), idx[i]);
        JsonObject A(int view, int typ, int zahl, string art) => new() { ["bufferView"] = view, ["componentType"] = typ, ["count"] = zahl, ["type"] = art };
        var acc = new JsonArray(A(V(F(pos), 34962), 5126, 4, "VEC3").Mit("min", new JsonArray(-h, 0f, -h)).Mit("max", new JsonArray(h, 0f, h)), A(V(F(nor), 34962), 5126, 4, "VEC3"), A(V(F(tan), 34962), 5126, 4, "VEC4"), A(V(F(uv), 34962), 5126, 4, "VEC2"), A(V(ib, 34963), 5123, 6, "SCALAR"));
        JsonObject Bild(byte[] px) => new() { ["bufferView"] = V(Rgb(k, px)), ["mimeType"] = "image/png" }; var bilder = new JsonArray(Bild(k.Farbe), Bild(k.Normal), Bild(k.Orm())); JsonObject Tex(int i) => new() { ["index"] = i };
        var g = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Trendo OS", ["copyright"] = p.Herkunft.Trim().Length > 0 ? p.Herkunft.Trim() : p.Quelle == "ebenen" ? "Eigenes Werk" : "Lizenz nicht eingetragen" },
            ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(0) }), ["nodes"] = new JsonArray(new JsonObject { ["mesh"] = 0, ["name"] = Name(p) }),
            ["meshes"] = new JsonArray(new JsonObject { ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TANGENT"] = 2, ["TEXCOORD_0"] = 3 }, ["indices"] = 4, ["material"] = 0 }) }),
            ["materials"] = new JsonArray(new JsonObject { ["name"] = Name(p), ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = Tex(0), ["metallicRoughnessTexture"] = Tex(2), ["metallicFactor"] = 1, ["roughnessFactor"] = 1 }, ["normalTexture"] = Tex(1), ["occlusionTexture"] = Tex(2) }),
            ["textures"] = new JsonArray([.. Enumerable.Range(0, 3).Select(i => (JsonNode)new JsonObject { ["sampler"] = 0, ["source"] = i })]), ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }), ["images"] = bilder, ["accessors"] = acc, ["bufferViews"] = views,
        };
        g["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = bin.Length }); return GlbPacken(g, bin.ToArray());
    }
    static JsonObject Mit(this JsonObject o, string k, JsonNode v) { o[k] = v; return o; }

    public static byte[] GlbPacken(JsonObject gltf, byte[] bin)
    {
        var j = Encoding.UTF8.GetBytes(gltf.ToJsonString()); int jl = (j.Length + 3) & ~3, bl = (bin.Length + 3) & ~3, ges = 12 + 8 + jl + (bl > 0 ? 8 + bl : 0); var r = new byte[ges]; var s = r.AsSpan();
        BinaryPrimitives.WriteUInt32LittleEndian(s, 0x46546C67); BinaryPrimitives.WriteInt32LittleEndian(s[4..], 2); BinaryPrimitives.WriteInt32LittleEndian(s[8..], ges); BinaryPrimitives.WriteInt32LittleEndian(s[12..], jl); BinaryPrimitives.WriteUInt32LittleEndian(s[16..], 0x4E4F534A);
        j.CopyTo(s[20..]); s.Slice(20 + j.Length, jl - j.Length).Fill(0x20); if (bl == 0) return r; var o = 20 + jl; BinaryPrimitives.WriteInt32LittleEndian(s[o..], bl); BinaryPrimitives.WriteUInt32LittleEndian(s[(o + 4)..], 0x004E4942); bin.CopyTo(s[(o + 8)..]); return r;
    }
}

/// <summary>T-0824b: schnelle eingebaute Vorschau (Kugel, Platte, eigenes Modell, 3 × 3 Kacheln) mit Studiolicht. Näherung ohne Schatten und Spiegelungen der Umgebung, nicht fotoreal; fotoreal rechnet Blender.</summary>
public static class MaterialVorschau
{
    public static readonly (string Id, string Name)[] Formen = [("kugel", "Kugel"), ("platte", "Platte"), ("modell", "Eigenes Modell"), ("kacheln", "3 × 3 Kacheln")];
    readonly record struct V3(float X, float Y, float Z)
    {
        public static V3 operator +(V3 a, V3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z); public static V3 operator -(V3 a, V3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z); public static V3 operator *(V3 a, float f) => new(a.X * f, a.Y * f, a.Z * f);
        public float Dot(V3 b) => X * b.X + Y * b.Y + Z * b.Z; public V3 Norm() { var l = MathF.Sqrt(Dot(this)); return l > 1e-9f ? this * (1 / l) : new(0, 0, 1); }
    }
    static readonly (V3 D, float Breit, float Kraft, V3 F)[] Lichter = [(new V3(-.55f, .62f, .56f).Norm(), .22f, 5.2f, new(1, .97f, .92f)), (new V3(.85f, .25f, .46f).Norm(), .3f, 1.5f, new(.86f, .93f, 1)), (new V3(.25f, .5f, -.83f).Norm(), .18f, 3f, new(1, 1, 1))];

    static V3 Umgebung(V3 d, float rau)
    {
        var t = Math.Clamp(d.Y * .5f + .5f, 0, 1); var c = new V3(.16f, .15f, .14f) * (1 - t) + new V3(.62f, .66f, .72f) * t;
        foreach (var (ld, breit, kraft, f) in Lichter) { float w = breit + rau * rau * 1.1f, a = MathF.Acos(Math.Clamp(d.Dot(ld), -1, 1)), g = Math.Clamp((w * 1.35f - a) / (w * .7f), 0, 1); c += f * (kraft * g * g * (3 - 2 * g) * (breit * breit) / (w * w)); }
        return c;
    }

    /// <summary>Licht an einem Punkt: n = Normale, v = Richtung zur Kamera, alles linear.</summary>
    static V3 Leuchten(V3 alb, float met, float rau, float ao, V3 n, V3 v)
    {
        var nv = MathF.Max(.02f, n.Dot(v)); var r = n * (2 * n.Dot(v)) - v; var diff = new V3(.16f, .155f, .15f) * (.5f - n.Y * .5f) + new V3(.5f, .53f, .58f) * (.5f + n.Y * .5f);
        foreach (var (ld, breit, kraft, f) in Lichter) diff += f * (kraft * breit * breit * 4.2f * MathF.Max(0, n.Dot(ld)));
        var f0 = new V3(.04f, .04f, .04f) * (1 - met) + alb * met; var fr = MathF.Pow(1 - nv, 5); var max = MathF.Max(1 - rau, .04f); V3 F(V3 b) => new(b.X + (MathF.Max(max, b.X) - b.X) * fr, b.Y + (MathF.Max(max, b.Y) - b.Y) * fr, b.Z + (MathF.Max(max, b.Z) - b.Z) * fr);
        var s = F(f0); var e = Umgebung(r, rau); return new((alb.X * (1 - met) * diff.X * (1 - s.X) + e.X * s.X) * ao, (alb.Y * (1 - met) * diff.Y * (1 - s.Y) + e.Y * s.Y) * ao, (alb.Z * (1 - met) * diff.Z * (1 - s.Z) + e.Z * s.Z) * ao);
    }
    static byte Ton(float c) { c = MathF.Max(0, c) * .78f; c = c * (2.51f * c + .03f) / (c * (2.43f * c + .59f) + .14f); return (byte)(MaterialKern.ZuSrgb(Math.Clamp(c, 0, 1)) * 255 + .5f); }

    static readonly float[] Lin = [.. Enumerable.Range(0, 256).Select(i => MaterialKern.ZuLinear(i / 255f))];
    readonly record struct P(V3 Alb, V3 N, float Rau, float Met, float Ao);
    static P Lesen(MatKarten k, float u, float v)
    {
        u -= MathF.Floor(u); v -= MathF.Floor(v); int x = Math.Min(k.N - 1, (int)(u * k.N)), y = Math.Min(k.N - 1, (int)(v * k.N)), i = y * k.N + x, j = i * 3;
        return new(new(Lin[k.Farbe[j]], Lin[k.Farbe[j + 1]], Lin[k.Farbe[j + 2]]), new(k.Normal[j] / 127.5f - 1, k.Normal[j + 1] / 127.5f - 1, k.Normal[j + 2] / 127.5f - 1), k.Rauheit[i] / 255f, k.Metall[i] / 255f, k.Ao[i] / 255f);
    }

    /// <summary>RGB-Bild g × g. modellCm = größte Kante des Modells in cm, drehung in Grad.</summary>
    public static byte[] Bild(MatKarten k, string form, int g, Mesh? modell = null, double modellCm = 30, double drehung = 30, CancellationToken ct = default)
    {
        var px = new byte[g * g * 3]; const int AA = 2; var cm = (float)k.Cm; V3[]? mn = null, mp = null; var w = g * AA;
        if (form == "modell") { if (modell is null || modell.Triangles == 0) throw new InvalidOperationException("Lade zuerst ein eigenes Modell."); (mp, mn) = Raster(modell, w, (float)modellCm, (float)(drehung * Math.PI / 180), ct); }
        Parallel.For(0, g, new ParallelOptions { CancellationToken = ct }, y =>
        {
            for (var x = 0; x < g; x++)
            {
                V3 s = default; for (var a = 0; a < AA * AA; a++) { float fx = (x + (a % AA + .5f) / AA) / g * 2 - 1, fy = 1 - (y + (a / AA + .5f) / AA) / g * 2; s += Punkt(fx, fy, (y * AA + a / AA) * w + x * AA + a % AA); }
                s *= 1f / (AA * AA); var j = (y * g + x) * 3; px[j] = Ton(s.X); px[j + 1] = Ton(s.Y); px[j + 2] = Ton(s.Z);
            }
        });
        return px;
        V3 Grund(float fy) { var t = .05f + .03f * fy; return new(t * 1.05f, t, t * .95f); }
        V3 Punkt(float fx, float fy, int mi)
        {
            if (form == "kacheln") { var q = Lesen(k, (fx * .5f + .5f) * 3, (.5f - fy * .5f) * 3); return Leuchten(q.Alb, q.Met, q.Rau, q.Ao, q.N.Norm(), new(0, 0, 1)); }
            if (form == "modell")
            {
                var n = mn![mi]; if (n == default) return Grund(fy); var o = mp![mi]; // Projektion von drei Seiten, kein UV nötig
                float ax = MathF.Pow(MathF.Abs(n.X), 4), ay = MathF.Pow(MathF.Abs(n.Y), 4), az = MathF.Pow(MathF.Abs(n.Z), 4), sum = ax + ay + az; var a = Lesen(k, o.Z / cm, -o.Y / cm); var b = Lesen(k, o.X / cm, o.Z / cm); var c = Lesen(k, o.X / cm, -o.Y / cm); V3 M(V3 p, V3 q, V3 r) => (p * ax + q * ay + r * az) * (1 / sum); float S(float p, float q, float r) => (p * ax + q * ay + r * az) / sum;
                var nn = (n + M(new(0, a.N.Y, a.N.X), new(b.N.X, 0, -b.N.Y), new(c.N.X, c.N.Y, 0))).Norm(); float cs = MathF.Cos((float)(drehung * Math.PI / 180)), sn = MathF.Sin((float)(drehung * Math.PI / 180)); return Leuchten(M(a.Alb, b.Alb, c.Alb), S(a.Met, b.Met, c.Met), S(a.Rau, b.Rau, c.Rau), S(a.Ao, b.Ao, c.Ao), Dreh(nn, cs, sn), new(0, 0, 1));
            }
            if (form == "platte")
            {
                // Platte in Kachelgröße, schräg von vorn
                V3 auge = new(0, 1.35f, 2.75f), vor = (new V3(0, -.06f, 0) - auge).Norm(), re = new(1, 0, 0), ho = new(0, -vor.Z, vor.Y); var d = (vor * 2.05f + re * fx + ho * fy).Norm(); var t = -auge.Y / d.Y; if (d.Y >= 0 || t <= 0) return Grund(fy);
                var p = auge + d * t; float c = MathF.Cos(.45f), sn = MathF.Sin(.45f), u = p.X * c + p.Z * sn, v = -p.X * sn + p.Z * c; if (MathF.Abs(u) > .9f || MathF.Abs(v) > .9f) return Grund(fy);
                var q = Lesen(k, u / 1.8f + .5f, v / 1.8f + .5f); var n = new V3(q.N.X * c + q.N.Y * sn, q.N.Z, q.N.X * sn - q.N.Y * c).Norm(); return Leuchten(q.Alb, q.Met, q.Rau, q.Ao, n, d * -1);
            }
            {
                var r = fx * fx + fy * fy; const float R = .88f; if (r > R * R) return Grund(fy); // Kugel: zwei Kacheln um den Umfang
                var n = new V3(fx / R, fy / R, MathF.Sqrt(R * R - r) / R); float lon = MathF.Atan2(n.X, n.Z) + (float)(drehung * Math.PI / 180), lat = MathF.Asin(Math.Clamp(n.Y, -1, 1)); var q = Lesen(k, lon / MathF.PI, .5f - lat / MathF.PI); var te = new V3(n.Z, 0, -n.X).Norm(); var bi = new V3(n.Y * te.Z, n.Z * te.X - n.X * te.Z, -n.Y * te.X);
                return Leuchten(q.Alb, q.Met, q.Rau, q.Ao, (te * q.N.X + bi * q.N.Y + n * q.N.Z).Norm(), new(0, 0, 1));
            }
        }
    }
    static V3 Dreh(V3 p, float c, float s) { var x = p.X * c + p.Z * s; var z = -p.X * s + p.Z * c; const float kc = .94f, ks = .342f; return new(x, p.Y * kc - z * ks, p.Y * ks + z * kc); }

    /// <summary>Modell (Z nach oben wie in den anderen 3D-Studios) mit Tiefenpuffer zeichnen. Liefert je Punkt Ort in cm und Normale im Modellraum.</summary>
    static (V3[] Ort, V3[] Normale) Raster(Mesh m, int w, float cm, float winkel, CancellationToken ct)
    {
        double x0 = 1e30, y0 = 1e30, z0 = 1e30, x1 = -1e30, y1 = -1e30, z1 = -1e30; foreach (var v in m.V) { x0 = Math.Min(x0, v.X); x1 = Math.Max(x1, v.X); y0 = Math.Min(y0, v.Y); y1 = Math.Max(y1, v.Y); z0 = Math.Min(z0, v.Z); z1 = Math.Max(z1, v.Z); }
        var f = cm / Math.Max(1e-9, Math.Max(x1 - x0, Math.Max(y1 - y0, z1 - z0))); var ort = new V3[m.V.Count]; for (var i = 0; i < ort.Length; i++) { var v = m.V[i]; ort[i] = new((float)((v.X - (x0 + x1) / 2) * f), (float)((v.Z - (z0 + z1) / 2) * f), (float)(-(v.Y - (y0 + y1) / 2) * f)); }
        var sammel = new Dictionary<(int, int, int), V3>(); (int, int, int) K(V3 p) => ((int)MathF.Round(p.X / cm * 20000), (int)MathF.Round(p.Y / cm * 20000), (int)MathF.Round(p.Z / cm * 20000)); V3 Fl(int t) { V3 a = ort[m.I[t]], b = ort[m.I[t + 1]] - a, c = ort[m.I[t + 2]] - a; return new(b.Y * c.Z - b.Z * c.Y, b.Z * c.X - b.X * c.Z, b.X * c.Y - b.Y * c.X); }
        for (var t = 0; t + 2 < m.I.Count; t += 3) { var n = Fl(t); for (var i = 0; i < 3; i++) { var key = K(ort[m.I[t + i]]); sammel[key] = sammel.GetValueOrDefault(key) + n; } }
        var p = new V3[w * w]; var nn = new V3[w * w]; var tiefe = new float[w * w]; Array.Fill(tiefe, float.MinValue); float c = MathF.Cos(winkel), s = MathF.Sin(winkel), zoom = w * .5f / (cm * .78f);
        for (var t = 0; t + 2 < m.I.Count; t += 3)
        {
            if ((t & 0xFFF) == 0) ct.ThrowIfCancellationRequested(); var fl = Fl(t).Norm(); var a = new V3[3]; var b = new V3[3]; var n = new V3[3]; for (var i = 0; i < 3; i++) { a[i] = ort[m.I[t + i]]; var d = Dreh(a[i], c, s); b[i] = new(w * .5f + d.X * zoom, w * .5f - d.Y * zoom, d.Z); var g = sammel[K(a[i])].Norm(); n[i] = g.Dot(fl) > .6f ? g : fl; } // Kanten über etwa 50° bleiben hart
            var det = (b[1].X - b[0].X) * (b[2].Y - b[0].Y) - (b[2].X - b[0].X) * (b[1].Y - b[0].Y); if (MathF.Abs(det) < 1e-9f) continue; int ax = Math.Max(0, (int)MathF.Min(b[0].X, MathF.Min(b[1].X, b[2].X))), bx = Math.Min(w - 1, (int)MathF.Max(b[0].X, MathF.Max(b[1].X, b[2].X)) + 1), ay = Math.Max(0, (int)MathF.Min(b[0].Y, MathF.Min(b[1].Y, b[2].Y))), by = Math.Min(w - 1, (int)MathF.Max(b[0].Y, MathF.Max(b[1].Y, b[2].Y)) + 1);
            for (var y = ay; y <= by; y++) for (var x = ax; x <= bx; x++)
                {
                    float qx = x + .5f, qy = y + .5f, w1 = ((qx - b[0].X) * (b[2].Y - b[0].Y) - (b[2].X - b[0].X) * (qy - b[0].Y)) / det, w2 = ((b[1].X - b[0].X) * (qy - b[0].Y) - (qx - b[0].X) * (b[1].Y - b[0].Y)) / det, w0 = 1 - w1 - w2; if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                    var z = b[0].Z * w0 + b[1].Z * w1 + b[2].Z * w2; var i = y * w + x; if (z <= tiefe[i]) continue; tiefe[i] = z; p[i] = a[0] * w0 + a[1] * w1 + a[2] * w2; var q = (n[0] * w0 + n[1] * w1 + n[2] * w2).Norm(); nn[i] = Dreh(q, c, s).Z < 0 ? q * -1 : q;
                }
        }
        return (p, nn);
    }
}
