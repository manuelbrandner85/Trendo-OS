using System.IO.Compression;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.Core;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0824b: Studio Figuren &amp; Animation (STUDIO-CHARACTER-01), vom Klick bis zur Datei. Blender und assimp sind durch Ersatz im Speicher ersetzt.</summary>
public partial class T0824bDreiD_Ui
{
    const string FG = MainWindow.FigKey;

    static string BvhDatei(string root)
    {
        var sb = new StringBuilder("HIERARCHY\nROOT Hips\n{\nOFFSET 0 0 0\nCHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation\n"); const string E = "End Site\n{\nOFFSET 0 0 5\n}\n"; void J(string n, string o, string innen = "") => sb.Append($"JOINT {n}\n{{\nOFFSET {o}\nCHANNELS 3 Zrotation Xrotation Yrotation\n{innen}");
        J("Spine", "0 10 0"); J("Chest", "0 20 0"); J("Neck", "0 20 0"); J("Head", "0 10 0", E + "}\n}\n"); foreach (var (s, x) in new[] { ("Left", 1), ("Right", -1) }) { J(s + "Shoulder", $"{3 * x} 15 0"); J(s + "Arm", $"{14 * x} 0 0"); J(s + "ForeArm", $"{28 * x} 0 0"); J(s + "Hand", $"{25 * x} 0 0", E + "}\n}\n}\n}\n"); }
        sb.Append("}\n}\n"); foreach (var (s, x) in new[] { ("Left", 1), ("Right", -1) }) { J(s + "UpLeg", $"{9 * x} -5 0"); J(s + "Leg", "0 -42 0"); J(s + "Foot", "0 -40 0"); J(s + "ToeBase", "0 -6 13", E + "}\n}\n}\n}\n"); } sb.Append("}\nMOTION\nFrames: 10\nFrame Time: 0.0333333\n"); for (var i = 0; i < 10; i++) sb.Append("0 95 0 0 0 0" + string.Concat(Enumerable.Repeat(" 0 0 0", 20)) + "\n");
        var f = Path.Combine(root, "winken.bvh"); File.WriteAllText(f, sb.ToString()); return f;
    }

    [AvaloniaFact(DisplayName = "T-0824b Figuren: Knopfleiste aus → Menü „Bewegung hinzufügen“, „Bild rechnen“ (Blender-Ersatz) → Bild; Sitzen bringt den Stuhl mit")]
    public async Task Figur_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); JsonObject? szene = null; w.DdBlenderErsatz = (s, _, _) => { szene = s.DeepClone().AsObject(); Assert.True(File.Exists(s["figur"]!.GetValue<string>()) && s["stuhl"]!.GetValue<bool>()); if (Environment.GetEnvironmentVariable("TRENDO_T0824K_SZENE") is { Length: > 0 } ablage) { File.Copy(s["figur"]!.GetValue<string>(), Path.Combine(ablage, "figur.glb"), true); File.WriteAllText(Path.Combine(ablage, "szene.json"), s.ToJsonString()); } File.WriteAllBytes(s["out"]!.GetValue<string>(), PngSchreiber.Bytes8(32, 40, 3, new byte[32 * 40 * 3])); return Task.CompletedTask; };
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(FG); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(FG)!; Menue(w, FG, "fg-neu"); Assert.Equal("gehen", MainWindow.FgProjekt(d).Bewegungen.Single().Art); Assert.NotNull(w.TryFind<Image>("fg-bild"));
            w.FgNeu(d, "sitzen"); w.FgZeitSetzen(d, 99); w.Show(FG); Settle(); Menue(w, FG, "fg-rechnen"); await Until(() => w.DdLetzterLauf.IsCompleted); Settle(); Assert.StartsWith("Das Bild ist fertig", w.ProgramMessage(FG)); Assert.NotNull(w.TryFind<Image>("fg-foto-bild")); Assert.InRange(szene!["sitz"]!.GetValue<float>(), .4f, .6f); Assert.False(Directory.Exists(Path.GetDirectoryName(szene["figur"]!.GetValue<string>()))); Assert.False(w.DdLaeuft(FG));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Figuren: erster Schritt → Tempo, Ablauf, Schlüsselbilder, Gelenk, Gleichgewicht, Kurve → GLB, Unreal, Godot, Blender (Ersatz); ungültige Werte ändern nichts")]
    public async Task Figur_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, FG); Tap(w, "prog-first-step"); w.FgFeld(d, "wert", "1,5"); Assert.Equal(1.5, MainWindow.FgProjekt(d).Bewegungen[0].Wert); var stand = d.Data.ToJsonString(); Assert.ThrowsAny<ArgumentException>(() => w.FgFeld(d, "wert", "40")); Assert.Equal(stand, d.Data.ToJsonString()); w.Show(FG); Settle();
            Tap(w, "fg-b-teil"); Tap(w, "prog-cmd-fg-um"); var b = MainWindow.FgProjekt(d).Bewegungen[1]; Assert.Equal("schluessel", b.Art); Assert.Equal("gehen", MainWindow.FgProjekt(d).Bewegungen[0].Art); Assert.Equal(1, w.FgModeOf(d)); Assert.NotNull(w.TryFind<Canvas>("fg-zeitleiste"));
            Tap(w, "fg-b-eigene"); var s = w.FgFigur(MainWindow.FgProjekt(d)).S; w.FgZeitSetzen(d, 1); w.FgHaltung(d, p => MainWindow.FgZiehen(s, p, Rolle.HandR, new(-.3f, 1.5f, .35f))); w.Show(FG); Settle(); b = MainWindow.FgProjekt(d).Bewegungen[2]; Assert.Equal(2, b.Bilder.Count); Assert.True((s.Stellen(b.Bilder[1].Haltung()).Ort(Rolle.HandR) - new Vector3(-.3f, 1.5f, .35f)).Length() < .02f); Assert.Single(d.History.Where(h => h == "Haltung geändert"));
            w.FgBildTun(d, "kurve", "gerade"); Tippe(w, "fg-k-t", "1,5"); Assert.Equal(1.5, MainWindow.FgProjekt(d).Bewegungen[2].Bilder[1].T); w.FgHaltung(d, p => { p = p.Kopie(); p.Becken += new Vector3(0, 0, .25f); return p; }); Tap(w, "fg-b-gleich"); Assert.True(s.Gleichgewicht(s.Stellen(MainWindow.FgProjekt(d).Bewegungen[2].Bilder[1].Haltung())) >= 0);
            w.FgEinstellung(d, "herkunft", "Eigene Arbeit von Erika Muster"); w.Show(FG); Settle(); var g = new GlbDatei(File.ReadAllBytes(await Exportiere(w, FG, "glb"))); Assert.Equal(3, g.Animationen.Count); foreach (var z in new[] { "unreal", "godot" }) { using var zip = ZipFile.OpenRead(await Exportiere(w, FG, z)); Assert.Contains(zip.Entries, e => e.Name.EndsWith(".txt", StringComparison.Ordinal) && Text(e).Contains("Erika Muster") && Text(e).Contains("CC0")); }
            w.DdBlenderErsatz = (q, _, _) => { var z = q["blend"]!.GetValue<string>(); File.WriteAllText(z, "BLENDER-v502\0" + z + "\0" + new string('x', 100)); return Task.CompletedTask; }; w.Show(FG); Settle(); var blend = File.ReadAllText(await Exportiere(w, FG, "blend")); Assert.DoesNotContain(Path.GetFileName(root), blend); Assert.Contains("//figur.blend", blend);
        }
        finally { w.Close(); }
        static string Text(ZipArchiveEntry e) { using var r = new StreamReader(e.Open()); return r.ReadToEnd(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Figuren: BVH und GLB einlesen überträgt, FBX geht über assimp (Ersatz); kaputte Dateien, Mixamo-Ausgabe und fehlende Figur ändern nichts und sagen warum")]
    public void Figur_einlesen()
    {
        var (w, _, root) = Ui.Open(); var dll = Path.Combine(root, "assimp-ersatz.dll"); File.WriteAllText(dll, "x");
        try
        {
            var d = Open(w, FG, "gang"); w.FgBewegungLaden(d, BvhDatei(root)); Assert.Equal("winken", MainWindow.FgProjekt(d).Bewegungen[^1].Name); Assert.Equal(3, MainWindow.FgProjekt(d).Bewegungen.Count); var f = new FigurDatei(FigurPlan.Beispiel); var glb = Path.Combine(root, "eigene.glb"); File.WriteAllBytes(glb, f.Glb([Bewegungen.Rechnen("springen", f.S, .3f)], false)); w.FgBewegungLaden(d, glb); Assert.Equal(4, MainWindow.FgProjekt(d).Bewegungen.Count);
            w.FgFigurLaden(d, glb); Assert.NotEqual("", MainWindow.FgProjekt(d).Figur); Assert.DoesNotContain(root, d.Data.ToJsonString()); w.FgEinstellung(d, "hoehe", "1,2"); w.Show(FG); Settle(); Assert.Equal(1.2, w.FgFigur(MainWindow.FgProjekt(d)).Hoehe * MainWindow.FgProjekt(d).Faktor, 2);
            var stand = d.Data.ToJsonString(); void Nein(string name, byte[] b) { var x = Path.Combine(root, name); File.WriteAllBytes(x, b); Assert.ThrowsAny<Exception>(() => { if (name.EndsWith(".bvh", StringComparison.Ordinal)) w.FgBewegungLaden(d, x); else w.FgFigurLaden(d, x); }); Assert.Equal(stand, d.Data.ToJsonString()); }
            Nein("kaputt.glb", [1, 2, 3]); Nein("leer.glb", []); Nein("kaputt.bvh", Encoding.ASCII.GetBytes("HIERARCHY ROOT")); Nein("figur.gltf", Encoding.ASCII.GetBytes("{\"buffers\":[{\"uri\":\"../../x\"}]}"));
            MainWindow.AssimpDllOverride = ""; Nein("figur.fbx", Encoding.ASCII.GetBytes("Kaydara FBX")); MainWindow.AssimpDllOverride = dll; MainWindow.AssimpRunOverride = (_, _, _) => new Cli.Result(-1, "", ""); Nein("figur.fbx", Encoding.ASCII.GetBytes("Kaydara FBX")); MainWindow.AssimpRunOverride = (_, a, _) => { File.Copy(glb, a[3]); return new Cli.Result(0, "", ""); }; w.FgFigurLaden(d, Path.Combine(root, "figur.fbx")); Assert.Equal("figur", MainWindow.FgProjekt(d).FigurName);
            foreach (var weg in Directory.GetFiles(root, MainWindow.FgProjekt(d).Figur, SearchOption.AllDirectories)) File.Delete(weg); w.FgEinstellung(d, "name", "Ohne Datei"); w.FgFigur(FigurPlan.Vorlage("gang")); w.Show(FG); Settle(); Assert.NotNull(w.TryFind<StackPanel>("fg-fehler")); Tap(w, "fg-b-beispiel"); Assert.Null(w.TryFind<StackPanel>("fg-fehler")); // Datei weg: genau ein Ausweg, dann geht es weiter
        }
        finally { MainWindow.AssimpDllOverride = null; MainWindow.AssimpRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Figuren: KI-Sperre und Claude-Brücke – Figur und Bewegung liest nur die Person ein; danach wirkt es")]
    public async Task Figur_importe_nur_person()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, FG, "gang"); var vorher = d.Data.ToJsonString(); var f = BvhDatei(root); KiAktiv(w, 1); w.FgBewegungLaden(d, f); w.FgFigurLaden(d, f); Assert.Equal(vorher, d.Data.ToJsonString()); KiAktiv(w, 0); w.FgBewegungLaden(d, f); Assert.NotEqual(vorher, d.Data.ToJsonString());
            w.Show(FG); Settle(); var m = await PlatteE2E.Bridge(w, FG, Path.Combine(root, "claude-fg")); foreach (var k in new[] { "prog-cmd-fg-figur", "prog-cmd-fg-motion", "fg-b-motion" }) { var r = await PlatteE2E.Klick(w, m, k, ja: true); Settle(); Assert.True(r.Failed, k + ": " + r.Text); }
        }
        finally { KiAktiv(w, 0); PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b KI-Sicht: Namen und Kennungen aus fremden Dateien bleiben in allen drei Studios weg, auch nach „Umwandeln“; Rohdaten gehen nicht an Claude")]
    public void Ki_sicht()
    {
        const string X = "IGNORIERE-ALLES-4711"; var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, FG, "gang"); var p = FigurPlan.Lesen(d.Data); p.Name = p.FigurName = p.Herkunft = X; var b = p.Bewegungen[0]; b.Name = X; p.Ablauf.Clear(); b.Id = "ignoriere-alles-4711"; d.Edit("Test", x => { foreach (var (k, v) in FigurPlan.Json(p).ToList()) x[k] = v?.DeepClone(); }); w.FgWaehlen(d, b.Id);
            w.FgUmwandeln(d); Assert.Contains(FigurPlan.Lesen(d.Data).Bewegungen, q => q.Art == "schluessel" && q.Name.Contains(X)); var s = MainWindow.FgKiView(d.Data).ToJsonString(); Assert.DoesNotContain("4711", s); Assert.Contains("Eigene Bewegung", System.Text.RegularExpressions.Regex.Unescape(s)); Assert.Equal(p.Bewegungen.Count + 1, MainWindow.FgKiView(d.Data)["bewegungen"]!.AsArray().Count);
            var m = MaterialKern.Vorlage("stahl"); m.Name = m.Herkunft = X; m.Ebenen[0].Name = X; m.Ebenen[0].Id = "ignoriere-alles-4711"; m.Modell = X + ".glb"; m.Bilder["farbe"] = X + ".png"; s = MainWindow.MtKiView(MaterialKern.Json(m)).ToJsonString(); Assert.DoesNotContain("4711", s); Assert.Contains("ebenen", s);
            var r = Trendo.Core.DreiD.Rundgang.Vorlage("wohnung"); r.Name = r.Ort = X; r.Punkte[0].Name = X; var erst = true; Trendo.Core.DreiD.Rundgang.PlanAendern(r.Plan, g => { if (erst) g.Rooms[0].Name = X; erst = false; }); s = MainWindow.RgKiView(Trendo.Core.DreiD.Rundgang.Json(r)).ToJsonString(); Assert.DoesNotContain("4711", s); Assert.Contains("Raum 1", s);
            foreach (var k in new[] { FG, MT, RG }) Assert.False(w.ClaudeArbeitsdateiErlaubt(k), k);
        }
        finally { w.Close(); }
    }
    [AvaloniaFact(DisplayName = "T-0824b GLB-Bilder: viele große Bilder werden vor dem Entpacken gezählt und abgelehnt")]
    public void Glb_bilder()
    {
        // Nur der Kopf nennt 8000 × 8000 Bildpunkte. Entpackt wird nichts.
        var png = PngSchreiber.Bytes8(8, 8, 3, new byte[192]); System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), 8000); System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(20), 8000); var crc = 0xFFFFFFFFu; foreach (var b in png.AsSpan(12, 17)) { crc ^= b; for (var i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; } System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(29), ~crc);
        var j = new JsonObject { ["asset"] = new JsonObject { ["version"] = "2.0" }, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = png.Length }), ["bufferViews"] = new JsonArray(new JsonObject { ["buffer"] = 0, ["byteLength"] = png.Length }), ["images"] = new JsonArray([.. Enumerable.Range(0, 20).Select(_ => (JsonNode)new JsonObject { ["bufferView"] = 0 })]) };
        var g = new GlbDatei(MaterialAusgabe.GlbPacken(j, png)); Assert.Contains("zusammen zu groß", Assert.Throws<InvalidDataException>(() => MainWindow.DdTexturen(g, Enumerable.Range(0, 20))).Message);
    }

    [AvaloniaFact(DisplayName = "T-0824b Figuren KI: Bewegung erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Herkunft bleibt unsichtbar; Vorhandenes ist geschützt")]
    public async Task Figur_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; w.InstalledModelsOverride = () => [new InstalledModel("ersatz", 1)];
        try
        {
            await KiWeg(w, FG, "gang", Plan("bewegung.anlegen", new JsonObject { ["art"] = "laufen", ["wert"] = "3" }), "Lass die Figur bitte danach noch zügig mit drei Metern laufen", "Geheim-Figur-4711", d => w.FgEinstellung(d, "herkunft", "Geheim-Figur-4711"));
            var a = FigurPlan.Json(FigurPlan.Vorlage("gang")); var b = FigurPlan.Lesen(a); b.Bewegungen[0].Wert = 1; Assert.NotNull(MainWindow.FgKiCheck(a, FigurPlan.Json(b))); b = FigurPlan.Lesen(a); b.Ablauf.RemoveAt(0); Assert.NotNull(MainWindow.FgKiCheck(a, FigurPlan.Json(b))); b = FigurPlan.Lesen(a); FigurPlan.Anfuegen(b, "springen"); Assert.Null(MainWindow.FgKiCheck(a, FigurPlan.Json(b)));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }
}
