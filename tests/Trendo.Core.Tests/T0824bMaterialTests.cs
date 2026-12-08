using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.DreiD;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824b „Materialien &amp; Texturen“: Nahtlosigkeit, Normalenrichtung, Wertebereiche, Foto, Kartensatz, Exporte und feindliche Eingaben.</summary>
public class T0824b_Material
{
    public static TheoryData<string> Vorlagen => [.. MaterialKern.Vorlagen.Select(v => v.Id)];

    [Theory, MemberData(nameof(Vorlagen))]
    public void Vorlage_ist_nahtlos_und_plausibel(string id)
    {
        var p = MaterialKern.Vorlage(id); Assert.Null(MaterialKern.Problem(p)); var k = MaterialRechner.Rechnen(p, 1024);
        Assert.DoesNotContain(MaterialRechner.Pruefen(k), x => x.Gut == false);
        Assert.InRange(k.Hoehe.Min(), 0, .001f); Assert.InRange(k.Hoehe.Max(), .999f, 1.001f); Assert.True(k.ReliefMm > 0);
        Assert.Equal(k.Farbe, MaterialRechner.Rechnen(MaterialKern.Lesen(MaterialKern.Json(p)), 1024).Farbe); // gleiche Saat, gleiches Bild, auch nach Speichern und Laden
    }

    [Fact]
    public void Nahtpruefung_erkennt_eine_echte_naht()
    {
        const int n = 64; var verlauf = new byte[n * n]; var welle = new byte[n * n]; for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { verlauf[y * n + x] = (byte)(x * 3); welle[y * n + x] = (byte)(128 + 100 * Math.Sin(2 * Math.PI * x / n)); }
        Assert.True(MaterialRechner.Naht(verlauf, n, 1) > 10); Assert.True(MaterialRechner.Naht(welle, n, 1) < 1.5);
        var k = MaterialRechner.Rechnen(MaterialKern.Vorlage("putz"), 256); for (var y = 0; y < 256; y++) for (var x = 0; x < 256; x++) k.Farbe[(y * 256 + x) * 3] = (byte)(x / 2 + 60); Assert.Contains(MaterialRechner.Pruefen(k), x => x.Was == "Nahtlos" && x.Gut == false);
    }

    /// <summary>Unabhängig gerechnet: Steigung 1 mm je mm gibt 45°, also x = y = 0 bzw. ± 0,7071. OpenGL: Grün zeigt im Bild nach oben, DirectX nach unten.</summary>
    [Fact]
    public void Normalen_richtung_und_neigung()
    {
        const int n = 256; MatKarten Berg(bool quer) { var k = new MatKarten(n) { Cm = 25.6, ReliefMm = 128 }; for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { var t = quer ? x : y; k.Hoehe[y * n + x] = (t < n / 2 ? t : n - t) / (n / 2f); } MaterialRechner.NormalAusHoehe(k, default); return k; }
        var a = Berg(true); int L = (100 * n + 60) * 3, R = (100 * n + 200) * 3; // links steigt die Höhe nach rechts an: Normale zeigt nach links
        Assert.InRange(a.Normal[L] / 127.5 - 1, -.72, -.69); Assert.InRange(a.Normal[R] / 127.5 - 1, .69, .72); Assert.InRange(a.Normal[L + 1], 126, 129); Assert.InRange(a.Normal[L + 2] / 127.5 - 1, .69, .72);
        var b = Berg(false); var oben = (60 * n + 100) * 3; Assert.InRange(b.Normal[oben + 1] / 127.5 - 1, .69, .72); Assert.InRange(b.NormalDx()[oben + 1] / 127.5 - 1, -.72, -.69); // obere Hälfte fällt nach oben ab
        var flach = new MatKarten(16) { Cm = 10, ReliefMm = 0 }; MaterialRechner.NormalAusHoehe(flach, default); Assert.InRange(flach.Normal[0], 127, 128); Assert.Equal(255, flach.Normal[2]);
    }

    /// <summary>Verdeckung: ebene Fläche voll offen, tiefe schmale Rille dunkel.</summary>
    [Fact]
    public void Verdeckung_nur_in_vertiefungen()
    {
        const int n = 128; var k = new MatKarten(n) { Cm = 12.8, ReliefMm = 20 }; for (var i = 0; i < n * n; i++) k.Hoehe[i] = i % n is > 60 and < 66 ? 0 : 1; MaterialRechner.AoAusHoehe(k, default);
        Assert.True(k.Ao[50 * n + 10] > 245); Assert.True(k.Ao[50 * n + 63] < 150, k.Ao[50 * n + 63].ToString());
    }

    /// <summary>IEC 61966-2-1: sRGB 128 ist linear 0,2159; 0,5 linear ist sRGB 188.</summary>
    [Fact]
    public void Farbraum_und_raster()
    {
        Assert.Equal(.2159, MaterialKern.ZuLinear(128 / 255f), 3); Assert.Equal(188, MathF.Round(MaterialKern.ZuSrgb(.5f) * 255)); Assert.Equal(MaterialKern.ZuSrgb(.53f) * 255, 192, 0.6); // Eisen, Rotanteil
        var p = MaterialKern.Vorlage("ziegel"); var (x, y, mx, my) = MaterialKern.Raster(p, p.Ebenen[0]); Assert.Equal((8, 24), (x, y)); Assert.Equal(250, mx); Assert.Equal(83.33, my, 2); // 2000/252 ≈ 7,9; 2000/83 ≈ 24,1; gerade Zahl für den halben Versatz
        Assert.Equal(1, MaterialKern.Raster(new() { Cm = 1 }, MaterialKern.Neu("holz")).Y);
    }

    static RgbBild Foto(int w, int h, Func<double, double, double> f) { var px = new byte[w * h * 3]; for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { var v = (byte)Math.Clamp(f((double)x / w, (double)y / h), 0, 255); px[(y * w + x) * 3] = px[(y * w + x) * 3 + 1] = px[(y * w + x) * 3 + 2] = v; } return new(w, h, px); }

    [Fact]
    public void Foto_wird_entzerrt_ausgeglichen_und_nahtlos()
    {
        // Homographie: Trapez → Quadrat; die Ecken treffen genau, die Mitte liegt im Schnittpunkt der Diagonalen.
        (double, double)[] e = [(100, 50), (300, 50), (400, 350), (0, 350)]; var m = MaterialFoto.Homographie(e); var ziel = new[] { (0d, 0d), (1d, 0d), (1d, 1d), (0d, 1d) };
        for (var i = 0; i < 4; i++) { var q = MaterialFoto.Abbilden(m, ziel[i].Item1, ziel[i].Item2); Assert.Equal(e[i].Item1, q.Item1, 4); Assert.Equal(e[i].Item2, q.Item2, 4); }
        var mitte = MaterialFoto.Abbilden(m, .5, .5); Assert.Equal(200, mitte.Item1, 4); Assert.Equal(150, mitte.Item2, 4); // Diagonalen: x = 200, y = 150
        Assert.ThrowsAny<ArgumentException>(() => MaterialFoto.Homographie([(0, 0), (10, 10), (20, 20), (0, 10)]));
        // starker Helligkeitsverlauf im Foto: hinterher sind linke und rechte Hälfte gleich hell und die Kachel hat keine Naht
        var rnd = new Random(5); var rau = new double[64, 64]; for (var i = 0; i < 64; i++) for (var j = 0; j < 64; j++) rau[i, j] = rnd.NextDouble() * 40; var p = new MatProjekt { Quelle = "foto", Cm = 50 }; p.Foto.Licht = 1;
        var k = MaterialFoto.Rechnen(Foto(700, 700, (x, y) => 60 + 120 * x + rau[(int)(x * 63), (int)(y * 63)]), p, 512); double l = 0, r = 0; for (var y = 0; y < 512; y++) for (var x = 0; x < 256; x++) { l += k.Farbe[(y * 512 + x) * 3]; r += k.Farbe[(y * 512 + 256 + x) * 3]; }
        Assert.InRange(l / r, .93, 1.07); Assert.DoesNotContain(MaterialRechner.Pruefen(k), x => x.Was is "Nahtlos" or "Farbe" or "Normalen" && x.Gut == false); Assert.Contains(k.Hinweise, h => h.Contains("geschätzt"));
    }

    [Fact]
    public void Kartensatz_rollen_und_ausgabe()
    {
        Assert.Equal("farbe", MaterialAusgabe.Rolle("Bricks_Color.png")); Assert.Equal("normal", MaterialAusgabe.Rolle("Bricks_NormalGL.png")); Assert.Equal("normaldx", MaterialAusgabe.Rolle("Bricks_NormalDX.jpg")); Assert.Equal("rauheit", MaterialAusgabe.Rolle("wall_roughness_2k.png")); Assert.Equal("metall", MaterialAusgabe.Rolle("x_metallic.png")); Assert.Equal("hoehe", MaterialAusgabe.Rolle("x_Displacement.png")); Assert.Equal("ao", MaterialAusgabe.Rolle("x_AmbientOcclusion.png")); Assert.Equal("orm", MaterialAusgabe.Rolle("T_x_ORM.png")); Assert.Null(MaterialAusgabe.Rolle("liesmich.png"));
        var p = MaterialKern.Vorlage("stahl"); var k = MaterialRechner.Rechnen(p, 256); byte[] Dreifach(byte[] a) => [.. a.SelectMany(x => new[] { x, x, x })];
        var zurueck = MaterialAusgabe.AusKarten(new Dictionary<string, RgbBild> { ["farbe"] = new(256, 256, k.Farbe), ["normaldx"] = new(256, 256, k.NormalDx()), ["orm"] = new(256, 256, k.Orm()) }, p, 256);
        Assert.Equal(k.Farbe, zurueck.Farbe); Assert.Equal(k.Normal, zurueck.Normal); Assert.Equal(k.Rauheit, zurueck.Rauheit); Assert.Equal(k.Metall, zurueck.Metall); // DirectX und ORM kommen unverändert zurück
        Assert.ThrowsAny<Exception>(() => MaterialAusgabe.AusKarten(new Dictionary<string, RgbBild> { ["rauheit"] = new(256, 256, Dreifach(k.Rauheit)) }, p, 64));
    }

    [Fact]
    public void Exporte_enthalten_alles_und_nennen_die_herkunft()
    {
        var p = MaterialKern.Vorlage("fliesen"); p.Px = 512; p.Herkunft = "Eigene Arbeit, CC0"; var k = MaterialRechner.Rechnen(p, 512);
        Dictionary<string, byte[]> Z(byte[] b) { using var z = new ZipArchive(new MemoryStream(b)); return z.Entries.ToDictionary(e => e.FullName, e => { using var s = e.Open(); using var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); }); }
        foreach (var (b, n) in new[] { (Z(MaterialAusgabe.PngSatz(p, k)), 7), (Z(MaterialAusgabe.Unreal(p, k)), 3), (Z(MaterialAusgabe.Godot(p, k)), 3) })
        {
            Assert.True(b.Keys.Count(x => x.EndsWith(".png", StringComparison.Ordinal)) >= n); Assert.Contains(b, x => Encoding.UTF8.GetString(x.Value).Contains("Eigene Arbeit, CC0")); Assert.All(b.Where(x => x.Key.EndsWith(".png", StringComparison.Ordinal)), x => Assert.Equal(512, x.Value[18] * 256 + x.Value[19])); // PNG-Breite
        }
        var tres = Encoding.UTF8.GetString(Z(MaterialAusgabe.Godot(p, k)).Single(x => x.Key.EndsWith(".tres", StringComparison.Ordinal)).Value); Assert.Contains("ORMMaterial3D", tres);
        var glb = MaterialAusgabe.Glb(p, k); Assert.Equal("glTF", Encoding.ASCII.GetString(glb, 0, 4)); Assert.Equal(glb.Length, BitConverter.ToInt32(glb, 8)); var j = JsonNode.Parse(Encoding.UTF8.GetString(glb, 20, BitConverter.ToInt32(glb, 12)))!; Assert.Null(j["images"]![0]!["uri"]); Assert.Contains("CC0", j["asset"]!["copyright"]!.GetValue<string>());
        Assert.NotNull(j["materials"]![0]!["pbrMetallicRoughness"]!["metallicRoughnessTexture"]);
    }

    [Fact]
    public void Feindliche_dokumente_werden_abgelehnt()
    {
        void Nein(Action<JsonObject> f) { var d = MaterialKern.Json(MaterialKern.Vorlage("ziegel")); f(d); Assert.Throws<InvalidDataException>(() => MaterialKern.Lesen(d)); }
        Nein(d => d["cm"] = 1e9); Nein(d => d["px"] = 65536); Nein(d => d["ebenen"] = null); Nein(d => d["ebenen"]!.AsArray().Add(null)); Nein(d => d["bilder"] = new JsonObject { ["farbe"] = "..\\geheim.png" }); Nein(d => d["bilder"] = new JsonObject { ["farbe"] = "C:/x.png" }); Nein(d => d["modell"] = "../x.glb");
        Nein(d => d["ebenen"]![0]!["farbe"] = "rot"); Nein(d => d["ebenen"]![0]!["art"] = "lava"); Nein(d => d["ebenen"]![1]!["id"] = d["ebenen"]![0]!["id"]!.GetValue<string>()); Nein(d => d["cm"] = "viel"); Nein(d => d["ebenen"]![0]!["groesse"] = 0);
        var p = new MatProjekt(); for (var i = 0; i < MaterialKern.MaxEbenen; i++) MaterialKern.Anfuegen(p, "flecken"); Assert.Throws<InvalidOperationException>(() => MaterialKern.Anfuegen(p, "flecken"));
    }

    [Fact]
    public void Abbruch_wirkt() { using var c = new CancellationTokenSource(); c.Cancel(); Assert.ThrowsAny<OperationCanceledException>(() => MaterialRechner.Rechnen(MaterialKern.Vorlage("ziegel"), 512, c.Token)); }

    [Fact]
    public void Vorschau_zeigt_jede_form()
    {
        var k = MaterialRechner.Rechnen(MaterialKern.Vorlage("ziegel"), 256); foreach (var f in new[] { "kugel", "platte", "kacheln" }) { var b = MaterialVorschau.Bild(k, f, 96); Assert.Equal(96 * 96 * 3, b.Length); Assert.True(b.Distinct().Count() > 40, f); }
    }

    [Fact]
    public void Blender_fortschritt_und_pfad_im_blend()
    {
        var l = new BlenderLauf.Leser(); Assert.Equal(.3, l.Zeile("TRENDO_FORTSCHRITT 0.3")); Assert.Null(l.Zeile("Fra:1 | Sample 10/100")); l.Zeile("TRENDO_PHASE final"); Assert.Equal(.42, l.Zeile("TRENDO_BILD 1/4")!.Value, 3); Assert.Equal(.71, l.Zeile("TRENDO_BILD 3/4")!.Value, 3); Assert.Null(l.Zeile("TRENDO_FORTSCHRITT viel"));
        var pfad = @"C:\Daten\Erika Muster\cache"; var b = Encoding.UTF8.GetBytes("BLENDER\0" + pfad + "\\material.blend\0rest\0" + pfad.Replace('\\', '/') + "/farbe.png\0ende"); var lang = b.Length; Assert.Equal(2, BlenderLauf.PfadeEntfernen(b, pfad, "material.blend")); var t = Encoding.UTF8.GetString(b); Assert.Equal(lang, b.Length); Assert.DoesNotContain("Erika", t); Assert.Contains("//material.blend\0", t); Assert.EndsWith("\0ende", t); Assert.Contains("rest", t);
    }

    [Fact]
    public void Adapter_karten()
    {
        var ad = PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-MATERIAL-01"); Assert.False(ad.CanPerformSideEffect); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["art"] = "lava" })); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["art"] = "ziegel", ["farbe"] = "rot" }));
        var b = T0824bAdapterLauf.Datei("STUDIO-MATERIAL-01", "Art: putz\nFarbe: #B0A090\nKachel: 60", ".zip"); using var z = new ZipArchive(new MemoryStream(b)); Assert.True(z.Entries.Count(e => e.Name.EndsWith(".png", StringComparison.Ordinal)) >= 7);
    }
}

/// <summary>T-0824b: ein Auftrag über den Auftragsweg bis zur geprüften Datei, offline.</summary>
static class T0824bAdapterLauf
{
    public static byte[] Datei(string studio, string prompt, string endung)
    {
        var all = PromptActions.CreateDefault(); var root = Directory.CreateTempSubdirectory("t0824b-adapter-").FullName;
        try
        {
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true); var project = core.Projects.Create("probe", "Probe").Id; var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var done = wf.Los(project, wf.Start(new StudioPromptRequest("t0824b-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null)), ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            return File.ReadAllBytes(core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(endung, StringComparison.Ordinal)).RelativePath));
        }
        finally { Directory.Delete(root, true); }
    }
}
