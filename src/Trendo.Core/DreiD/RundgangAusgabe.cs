using System.Buffers.Binary;
using System.IO.Compression;
using System.Net;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;

namespace Trendo.Core.DreiD;

/// <summary>T-0824b: Ausgabe des Rundgangs aus derselben Szene wie die Ansicht: GLB (glTF 2.0) und eine HTML-Datei, die ohne Internet im Browser läuft.</summary>
public static class RundgangAusgabe
{
    const string Herkunft = "Gebäude aus eigenem Grundriss. Möbel, Böden und Programm: Trendo OS, eigene Arbeit.";

    /// <summary>Haus als GLB in Metern. Türblätter sind eigene Teile mit der Angel als Drehpunkt. <paramref name="moebel"/> entscheidet je Typ, ob das Möbel mitkommt.</summary>
    public static byte[] Glb(RgHaus h, Func<string, bool>? moebel = null, Func<string, float>? offen = null, CancellationToken ct = default)
    {
        using var bin = new MemoryStream(); JsonArray views = [], acc = [], bilder = [], tex = [], mat = [], meshes = [], nodes = [], szene = [];
        int V(byte[] d, int? ziel = null) { while (bin.Length % 4 != 0) bin.WriteByte(0); if (bin.Length + d.Length > 1_500_000_000) throw new InvalidOperationException("Das Modell ist zu groß für eine GLB-Datei."); var o = new JsonObject { ["buffer"] = 0, ["byteOffset"] = bin.Length, ["byteLength"] = d.Length }; if (ziel is { } z) o["target"] = z; bin.Write(d); views.Add(o); return views.Count - 1; }
        int A(int view, int typ, int zahl, string art, Vector3? lo = null, Vector3? hi = null) { var o = new JsonObject { ["bufferView"] = view, ["componentType"] = typ, ["count"] = zahl, ["type"] = art }; if (lo is { } a && hi is { } b) { o["min"] = new JsonArray(a.X, a.Y, a.Z); o["max"] = new JsonArray(b.X, b.Y, b.Z); } acc.Add(o); return acc.Count - 1; }
        static byte[] F(IEnumerable<float> f, int n) { var b = new byte[n * 4]; var i = 0; foreach (var v in f) BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(i++ * 4), v); return b; }
        var bildNr = new Dictionary<object, int>(ReferenceEqualityComparer.Instance); int Bild(object schluessel, Func<byte[]> png) { if (bildNr.TryGetValue(schluessel, out var i)) return i; bilder.Add(new JsonObject { ["bufferView"] = V(png()), ["mimeType"] = "image/png" }); tex.Add(new JsonObject { ["sampler"] = 0, ["source"] = bilder.Count - 1 }); return bildNr[schluessel] = tex.Count - 1; } static JsonObject T(int i) => new() { ["index"] = i };
        var matNr = new Dictionary<(string, Anstrich), int>(); int Material(string name, Anstrich a)
        {
            name = name.StartsWith("moebel:", StringComparison.Ordinal) ? "Möbel" : name; if (matNr.TryGetValue((name, a), out var i)) return i; var glas = name == "glas"; var pbr = new JsonObject { ["baseColorFactor"] = new JsonArray(a.Farbe.X, a.Farbe.Y, a.Farbe.Z, glas ? .15f : a.Deckung), ["metallicFactor"] = a.Metall, ["roughnessFactor"] = a.Rau }; var m = new JsonObject { ["name"] = name, ["pbrMetallicRoughness"] = pbr };
            if (h.Karten.TryGetValue(name, out var k)) { pbr["baseColorTexture"] = T(Bild(k.Farbe, () => PngSchreiber.Bytes8(k.N, k.N, 3, k.Farbe))); pbr["metallicRoughnessTexture"] = T(Bild(k.Rauheit, () => PngSchreiber.Bytes8(k.N, k.N, 3, k.Orm()))); pbr["metallicFactor"] = 1; pbr["roughnessFactor"] = 1; m["normalTexture"] = T(Bild(k.Normal, () => PngSchreiber.Bytes8(k.N, k.N, 3, k.Normal))); }
            else if (a.Bild is { } b) { pbr["baseColorTexture"] = T(Bild(b, () => PngSchreiber.Bytes8(b.W, b.H, 4, b.Rohbild))); if (a.Schnitt > 0) { m["alphaMode"] = "MASK"; m["alphaCutoff"] = a.Schnitt; } }
            if (a.Deckung < 1) { m["alphaMode"] = "BLEND"; m["doubleSided"] = true; } if (a.Leuchten != default) m["emissiveFactor"] = new JsonArray(a.Leuchten.X, a.Leuchten.Y, a.Leuchten.Z); mat.Add(m); return matNr[(name, a)] = mat.Count - 1;
        }
        JsonObject Teil(Netz3 n, Vector3 null0)
        {
            Vector3 lo = new(1e9f), hi = new(-1e9f); var p = new Vector3[n.P.Length]; for (var i = 0; i < p.Length; i++) { p[i] = n.P[i] - null0; lo = Vector3.Min(lo, p[i]); hi = Vector3.Max(hi, p[i]); } static IEnumerable<float> X(Vector3[] v) { foreach (var q in v) { yield return q.X; yield return q.Y; yield return q.Z; } }
            var ib = new byte[n.I.Length * 4]; for (var i = 0; i < n.I.Length; i++) BinaryPrimitives.WriteInt32LittleEndian(ib.AsSpan(i * 4), n.I[i]); var at = new JsonObject { ["POSITION"] = A(V(F(X(p), p.Length * 3), 34962), 5126, p.Length, "VEC3", lo, hi), ["NORMAL"] = A(V(F(X(n.N), p.Length * 3), 34962), 5126, p.Length, "VEC3") }; if (n.Uv is { } uv) at["TEXCOORD_0"] = A(V(F(uv.SelectMany(q => new[] { q.X, q.Y }), p.Length * 2), 34962), 5126, p.Length, "VEC2");
            return new() { ["attributes"] = at, ["indices"] = A(V(ib, 34963), 5125, n.I.Length, "SCALAR"), ["material"] = Material(n.Name, n.A) };
        }
        void Knoten(string name, IEnumerable<Netz3> netze, Vector3 ort = default) { var pr = new JsonArray(); foreach (var n in netze) { ct.ThrowIfCancellationRequested(); if (n.I.Length > 0) pr.Add(Teil(n, ort)); } if (pr.Count == 0) return; meshes.Add(new JsonObject { ["name"] = name, ["primitives"] = pr }); var k = new JsonObject { ["name"] = name, ["mesh"] = meshes.Count - 1 }; if (ort != default) k["translation"] = new JsonArray(ort.X, ort.Y, ort.Z); nodes.Add(k); szene.Add(nodes.Count - 1); }
        foreach (var g in h.Netze.Where(n => n.Name != "gelaende").GroupBy(n => n.Name)) { if (!g.Key.StartsWith("moebel:", StringComparison.Ordinal)) Knoten(g.Key, g); else if (moebel?.Invoke(g.Key[7..]) ?? true) Knoten(Arch.FurnitureCatalog.Get(g.Key[7..])?.Name ?? "Möbel", g); }
        foreach (var t in h.Tueren) { var w = offen?.Invoke(t.Id) ?? 0; var a = RgHaus.Blattlage(t, w).Angel; Knoten("Tür", RgHaus.TuerNetze(t, w), new(a.X, t.Boden, a.Y)); }
        var r = new JsonObject { ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Trendo OS", ["copyright"] = Herkunft }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["name"] = h.P.Name, ["nodes"] = szene }), ["nodes"] = nodes, ["meshes"] = meshes, ["materials"] = mat, ["accessors"] = acc, ["bufferViews"] = views };
        if (bilder.Count > 0) { r["images"] = bilder; r["textures"] = tex; r["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }); } if (nodes.Count == 0) throw new InvalidOperationException("Der Rundgang ist noch leer. Übernimm zuerst einen Grundriss."); r["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = bin.Length }); return MaterialAusgabe.GlbPacken(r, bin.ToArray());
    }

    /// <summary>Szene für trendo_rundgang.py (Meter, Z oben). Möbel aus dem Katalog baut Blender fein nach, alles andere steckt in der GLB-Datei.</summary>
    public static JsonObject Szene(RgHaus h, (double Hoehe, double Richtung) sonne, IEnumerable<FahrtBild> kameras)
    {
        static double R(double v) => Math.Round(v, 5); var items = new JsonArray(); for (var g = 0; g < h.Plaene.Count; g++) foreach (var i in h.Plaene[g].Items.Where(i => ImKatalog(i.Type ?? ""))) items.Add(new JsonObject { ["type"] = i.Type, ["x"] = R(i.X / 100), ["y"] = R(-i.Y / 100), ["z"] = R(h.Plaene[g].Elevation / 100), ["w"] = R(i.W / 100), ["d"] = R(i.D / 100), ["h"] = R(h.Treppen.FirstOrDefault(t => t.Id == i.Id && t.Geschoss == g)?.Hub ?? Arch.FurnitureCatalog.Get(i.Type!)!.H / 100), ["rot"] = R(-i.Rot), ["mirror"] = i.Mirror });
        return new() { ["sonne"] = new JsonObject { ["hoehe"] = R(sonne.Hoehe), ["richtung"] = R(sonne.Richtung) }, ["nord"] = R(h.Nord), ["gelaende"] = R(h.Plaene[0].Elevation / 100 - .03), ["items"] = items, ["winkel"] = 1.0,
            ["lampen"] = new JsonArray([.. h.Raeume.Where(r => r.Lampe && r.Art != "balkon").Select(r => (JsonNode)new JsonObject { ["x"] = R(r.Mitte.X), ["y"] = R(-r.Mitte.Y), ["z"] = R(r.Boden + r.Hoehe), ["flaeche"] = R(r.Flaeche) })]),
            ["kameras"] = new JsonArray([.. kameras.Select(k => { var z = RgHaus.Kamera(k.Ort, k.Blick, k.Neigung).Ziel; return (JsonNode)new JsonArray(R(k.Ort.X), R(-k.Ort.Z), R(k.Ort.Y), R(z.X), R(-z.Z), R(z.Y)); })]) };
    }
    public static bool ImKatalog(string typ) => Arch.FurnitureCatalog.All.Any(c => c.Type == typ);

    static readonly Lazy<string> Seite = new(() => { using var s = typeof(RundgangAusgabe).Assembly.GetManifestResourceStream("Trendo.Core.DreiD.rundgang.html")!; using var r = new StreamReader(s); return r.ReadToEnd(); });

    /// <summary>Ein Eckpunkt belegt 28 Byte: Ort (3 × int16) und Raum, Normale, Farbe mit Deckung, Texturort, Himmelsanteil/Lampen/Bild/Leuchten.</summary>
    sealed class Puffer(float mass)
    {
        public readonly MemoryStream Ecken = new(), Index = new(); public int Zahl, Indizes;
        public void Ecke(Vector3 p, int raum, Vector3 n, Vector3 f, float deckung, Vector2 uv, float himmel, float lampe, int bild, float leuchten)
        {
            Span<byte> b = stackalloc byte[28]; for (var i = 0; i < 3; i++) BinaryPrimitives.WriteInt16LittleEndian(b[(i * 2)..], (short)Math.Clamp(MathF.Round(p[i] * mass), -32767, 32767)); BinaryPrimitives.WriteInt16LittleEndian(b[6..], (short)raum); for (var i = 0; i < 3; i++) b[8 + i] = (byte)(sbyte)Math.Clamp(MathF.Round(n[i] * 127), -127, 127);
            for (var i = 0; i < 3; i++) b[12 + i] = B(MathF.Sqrt(MathF.Max(0, f[i]))); b[15] = B(deckung); BinaryPrimitives.WriteSingleLittleEndian(b[16..], uv.X); BinaryPrimitives.WriteSingleLittleEndian(b[20..], uv.Y); b[24] = B(MathF.Sqrt(himmel)); b[25] = B(MathF.Sqrt(lampe)); b[26] = (byte)(bild + 1); b[27] = B(leuchten); Ecken.Write(b); Zahl++; if (Zahl > 4_000_000) throw new InvalidOperationException("Das Haus hat zu viele Einzelteile für eine HTML-Datei. Nimm einige Möbel heraus.");
        }
        static byte B(float v) => (byte)Math.Clamp(MathF.Round(v * 255), 0, 255); public void I(int i) { Span<byte> b = stackalloc byte[4]; BinaryPrimitives.WriteInt32LittleEndian(b, i); Index.Write(b); Indizes++; }
    }

    /// <summary>Rundgang als eine HTML-Datei: alles eingebettet, kein Nachladen, keine Verbindung nach außen.</summary>
    /// <param name="ohneNamen">Lässt Titel, Ort und die Namen von Räumen und Kamerapunkten weg. Grundriss und Sonnenlauf bleiben.</param>
    public static string Html(RgHaus h, CancellationToken ct = default, bool ohneNamen = false)
    {
        if (h.Raeume.Count == 0) throw new InvalidOperationException("Der Rundgang ist noch leer. Übernimm zuerst einen Grundriss."); var weit = h.Netze.SelectMany(n => n.P).Max(p => MathF.Max(MathF.Abs(p.X), MathF.Max(MathF.Abs(p.Y), MathF.Abs(p.Z)))) + .1f; var mass = 32767 / weit; var puf = new Puffer(mass); var bilder = h.Karten.Keys.ToList(); var nulls = new float[h.Raeume.Count];
        var lampen = h.Raeume.ToDictionary(r => r.Nr, r => new Lampe3(new(r.Mitte.X, r.Boden + r.Hoehe - .25f, r.Mitte.Y), RgHaus.Lampenlicht(r), r.Nr));
        void Netz(Netz3 n, float fein, Func<Vector3, Vector3, int>? raum = null)
        {
            ct.ThrowIfCancellationRequested(); var p = n.P.ToList(); var no = n.N.ToList(); var uv = n.Uv?.ToList() ?? [.. new Vector2[p.Count]]; var mitte = new Dictionary<(int, int), int>(); var bau = raum is null && n.Name != "gelaende" && !n.Name.StartsWith("moebel:", StringComparison.Ordinal); var ra = new List<int>(p.Select(_ => -1)); var ix = new List<int>(); int M(int a, int b) { var k = a < b ? (a, b) : (b, a); if (mitte.TryGetValue(k, out var m)) return m; p.Add((p[a] + p[b]) / 2); no.Add(Vector3.Normalize(no[a] + no[b])); uv.Add((uv[a] + uv[b]) / 2); ra.Add(ra[a]); return mitte[k] = p.Count - 1; }
            void D(int a, int b, int c, int t) { float x = (p[a] - p[b]).LengthSquared(), y = (p[b] - p[c]).LengthSquared(), z = (p[c] - p[a]).LengthSquared(); if (t == 0 || MathF.Max(x, MathF.Max(y, z)) <= fein * fein) { ix.Add(a); ix.Add(b); ix.Add(c); return; } if (x >= y && x >= z) { var m = M(a, b); D(a, m, c, t - 1); D(m, b, c, t - 1); } else if (y >= z) { var m = M(b, c); D(a, b, m, t - 1); D(a, m, c, t - 1); } else { var m = M(c, a); D(a, b, m, t - 1); D(m, b, c, t - 1); } }
            for (var i = 0; i + 2 < n.I.Length; i += 3) { int a = n.I[i], b = n.I[i + 1], c = n.I[i + 2]; if (bau) { var m = (p[a] + p[b] + p[c]) / 3; var r = h.RaumVon(m + no[a] * .06f); if (r < 0) r = h.RaumVon(m + no[a] * .2f); ra[a] = ra[b] = ra[c] = Math.Max(0, r); } D(a, b, c, fein > 100 ? 0 : 18); } var start = puf.Zahl; var bild = bilder.IndexOf(n.Name); var f = n.A.Farbe; if (bild < 0 && n.A.Bild is { } t0) { var q = t0.Lesen(.5f, .5f, t0.Stufen - 1); f *= new Vector3(q.X, q.Y, q.Z); }
            for (var i = 0; i < p.Count; i++)
            {
                var q = p[i] + no[i] * .06f; var r = bau ? ra[i] : raum?.Invoke(p[i], no[i]) ?? h.RaumVon(q); if (r < 0) r = h.RaumVon(p[i] + no[i] * .2f); var hi = h.Himmelsanteil(q, r, nulls); var la = 0f; if (r > 0 && lampen.TryGetValue(r, out var l)) { var d = l.Ort - p[i]; var d2 = MathF.Max(.04f, d.LengthSquared()); la = l.Licht.X * (MathF.Max(0, Vector3.Dot(d / MathF.Sqrt(d2), no[i])) / d2 + .05f); }
                puf.Ecke(p[i], Math.Max(0, r), no[i], f, n.A.Deckung, uv[i], hi, MathF.Min(1, la / 2), bild, n.A.Leuchten != default ? 1 : 0);
            }
            foreach (var i in ix) puf.I(start + i);
        }
        foreach (var n in h.Netze.Where(n => n.A.Deckung >= 1)) Netz(n, n.Name == "gelaende" ? 1000 : n.Name.StartsWith("boden:", StringComparison.Ordinal) ? .18f : n.Name.StartsWith("moebel:", StringComparison.Ordinal) ? 1000 : .45f); var fest = puf.Indizes; foreach (var n in h.Netze.Where(n => n.A.Deckung < 1)) Netz(n, 1000); var klar = puf.Indizes;
        JsonArray Z(params double[] v) => new([.. v.Select(x => (JsonNode)Math.Round(x, 4))]); var tueren = new JsonArray(); foreach (var t in h.Tueren) { var s = puf.Indizes; int R(Vector3 p, Vector3 no) { var v = Vector2.Dot(new(no.X, no.Z), t.Quer) < 0 ? -1 : 1; var q = t.Mitte + t.Quer * v * (t.Dicke / 2 + .15f); return Math.Max(0, h.RaumBei(t.Geschoss, q.X, q.Y)); } foreach (var n in RgHaus.TuerNetze(t, 0)) Netz(n, 1000, R); var (a, b0) = RgHaus.Blattlage(t, 0); var b1 = RgHaus.Blattlage(t, .5f).Blatt; tueren.Add(new JsonObject { ["id"] = t.Id, ["g"] = t.Geschoss, ["m"] = Z(t.Mitte.X, t.Mitte.Y), ["a"] = Z(a.X, a.Y), ["d"] = b0.X * b1.Y - b0.Y * b1.X > 0 ? 1 : -1, ["s"] = s, ["n"] = puf.Indizes - s }); }
        var sonne = new JsonArray(); for (var i = 0; i < 144; i++) { var so = Rundgang.Sonne(h.P, i / 6.0); var (s, hi) = RgHaus.Tageslicht(so.Hoehe); var v = Rundgang.ZurSonne(so, h.Nord); sonne.Add(Z(v.X, v.Y, v.Z, s.X, s.Y, s.Z, hi.X, hi.Y, hi.Z)); }
        var d = new JsonObject
        {
            ["name"] = ohneNamen ? "Rundgang" : h.P.Name, ["ort"] = ohneNamen ? "" : h.P.Ort, ["datum"] = DateOnly.ParseExact(h.P.Datum, "yyyy-MM-dd").ToString("dd.MM.yyyy"), ["uhr"] = h.P.Uhr, ["auge"] = h.P.Auge, ["mass"] = 1 / mass, ["fest"] = fest, ["klar"] = klar, ["licht"] = h.Raeume.Any(r => r.Lampe), ["sonne"] = sonne, ["tueren"] = tueren,
            ["boden"] = Z([.. h.Plaene.Select(p => p.Elevation / 100)]), ["wand"] = Z([.. h.Plaene.Select((_, g) => (double)h.Wandhoehe(g))]), ["raeume"] = new JsonArray([.. h.Raeume.Select(r => (JsonNode)new JsonObject { ["n"] = ohneNamen ? $"Raum {r.Nr}" : r.Name, ["g"] = r.Geschoss, ["a"] = r.Art == "balkon" ? 1 : 0, ["o"] = Math.Round(h.Oberflaeche(r), 3), ["l"] = Math.Round(RgHaus.Lampenlicht(r).X, 4), ["m"] = Z(r.Mitte.X, r.Mitte.Y), ["e"] = new JsonArray([.. r.Ecken.Select(e => (JsonNode)Z(e.X, e.Y))]) })]),
            ["fenster"] = new JsonArray([.. h.Fenster.Where(f => f.Raum > 0).Select(f => (JsonNode)Z(f.Raum, f.Mitte.X, f.Unten + f.Hoehe / 2, f.Mitte.Y, f.NachInnen.X, f.NachInnen.Y, f.Breite * f.Hoehe, h.Gardine(f) ? .6 : 1))]),
            ["dunkel"] = new JsonArray([.. h.Dunkel.Select(x => (JsonNode)Z(x.Raum, x.Von, h.Fenster.Any(f => f.Raum == x.Von) ? 1 : 0))]), ["bloecke"] = new JsonArray([.. h.Bloecke.Select(b => { var z = Z(b.Geschoss, b.Mitte.X, b.Mitte.Y, b.A.X, b.A.Y, b.Ha, b.Hb); z.Add(b.Tuer is null ? -1 : h.Tueren.FindIndex(t => t.Id == b.Tuer)); return (JsonNode)z; })]), ["treppen"] = new JsonArray([.. h.Treppen.Select(t => (JsonNode)Z(t.Geschoss, t.Mitte.X, t.Mitte.Y, t.Seite.X, t.Seite.Y, t.Rauf.X, t.Rauf.Y, t.Breite, t.Tiefe, t.Hub))]),
            ["punkte"] = new JsonArray([.. (h.P.Punkte.Count > 0 ? h.P.Punkte : [Start(h)]).Select((p, i) => (JsonNode)new JsonObject { ["n"] = ohneNamen ? $"Blick {i + 1}" : p.Name, ["g"] = Math.Clamp(p.Geschoss, 0, h.Plaene.Count - 1), ["x"] = p.X, ["y"] = p.Y, ["b"] = p.Blick, ["k"] = p.Neigung })]),
            ["bilder"] = new JsonArray([.. bilder.Select(n => { var k = h.Karten[n]; return (JsonNode)("data:image/png;base64," + Convert.ToBase64String(PngSchreiber.Bytes8(k.N, k.N, 3, k.Farbe))); })]), ["kante"] = bilder.Count > 0 ? h.Karten[bilder[0]].N : 1, ["ecken"] = Packen(puf.Ecken), ["index"] = Packen(puf.Index),
        };
        ct.ThrowIfCancellationRequested(); return Seite.Value.Replace("@@TITEL@@", WebUtility.HtmlEncode(ohneNamen ? "Rundgang" : h.P.Name)).Replace("@@HERKUNFT@@", WebUtility.HtmlEncode(Herkunft)).Replace("@@DATEN@@", d.ToJsonString());
    }
    static RgPunkt Start(RgHaus h) { var r = h.Raeume[0]; var (x, y, b) = h.BesterBlick(r); return new() { Name = r.Name, Geschoss = r.Geschoss, X = x, Y = y, Blick = b, Neigung = -4 }; }
    static string Packen(MemoryStream m) { using var z = new MemoryStream(); using (var g = new GZipStream(z, CompressionLevel.SmallestSize, true)) { m.Position = 0; m.CopyTo(g); } return Convert.ToBase64String(z.ToArray()); }
}
