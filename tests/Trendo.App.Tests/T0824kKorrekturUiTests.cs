using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Klang;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;
using RgKern = Trendo.Core.DreiD.Rundgang;
using A11y = Trendo.Core.Sys.A11y;

namespace Trendo.App.Tests;

/// <summary>T-0824k Korrekturrunde „3D &amp; Spiele“ in der Oberfläche: je behobenem Fehler ein Test, der auf dem Stand davor fehlschlug.</summary>
[Collection("Claude")]
public class T0824kKorrektur_Ui
{
    const string FG = MainWindow.FigKey, MT = MainWindow.MatKey, RG = MainWindow.RgKey, SK = MainWindow.KlangKey, BG = MainWindow.BrettKey, PG = MainWindow.PixelKey, MO = MainWindow.ModsKey;
    static object? Feld(object o, string name) => o.GetType().GetProperty(name)?.GetValue(o);
    static string[] Zwischen(MainWindow w) { var d = Path.Combine(w.Core.DataRoot, "cache", "dreid"); return Directory.Exists(d) ? Directory.GetDirectories(d) : []; }
    static void Blend(MainWindow w) => w.DdBlenderErsatz = (s, _, _) => { foreach (var k in new[] { "blend", "out" }) if (s[k] is { } z) File.WriteAllText(z.GetValue<string>(), "BLENDER-v502\0" + new string('x', 100)); return Task.CompletedTask; };

    // ---------------- 1: Mixamo ----------------

    [AvaloniaTheory(DisplayName = "T-0824k 1: eine Mixamo-Bewegung auf der Beispielfigur gibt kein Export einzeln aus, auch nicht umgewandelt oder nach Speichern und Laden")]
    [InlineData("glb"), InlineData("bvh"), InlineData("fbx"), InlineData("dae")]
    public async Task Mixamo_je_format(string art)
    {
        var (w, _, root) = Ui.Open(); var dll = Path.Combine(root, "assimp-ersatz.dll"); File.WriteAllText(dll, "x"); Blend(w);
        try
        {
            var f = new FigurDatei(FigurPlan.Beispiel); var g = Bewegungen.Rechnen("gehen", f.S, 1.3f); var glb = f.Glb([new() { Name = "mixamo.com", Bilder = g.Bilder, Weg = g.Weg }], false); var datei = Path.Combine(root, "lauf." + art);
            MainWindow.AssimpDllOverride = dll; MainWindow.AssimpRunOverride = (_, a, _) => { File.WriteAllBytes(a[3], glb); return new Cli.Result(0, "", ""); };
            if (art == "glb") File.WriteAllBytes(datei, glb); else if (art == "bvh") File.WriteAllText(datei, BvhMixamo()); else File.WriteAllText(datei, "Kaydara FBX mixamorig:Hips");
            var d = Open(w, FG, "leer"); w.FgBewegungLaden(d, datei); Assert.Single(MainWindow.FgProjekt(d).Bewegungen); await Gesperrt(w);
            w.FgWaehlen(d, MainWindow.FgProjekt(d).Bewegungen[0].Id); w.FgUmwandeln(d); var id = MainWindow.FgProjekt(d).Bewegungen[0].Id; d.Edit("Original weg", x => x["bewegungen"]!.AsArray().RemoveAt(0)); Assert.Equal("schluessel", Assert.Single(MainWindow.FgProjekt(d).Bewegungen).Art); Assert.NotEqual(id, MainWindow.FgProjekt(d).Bewegungen[0].Id); await Gesperrt(w);
            var t = Path.Combine(root, "figur.tdoc"); d.Save(t); var neu = ProgramDocument.Load(t, d.Studio); d.Edit("Neu geladen", x => { x.Clear(); foreach (var (k, v) in neu.Data) x[k] = v?.DeepClone(); }); await Gesperrt(w);
        }
        finally { MainWindow.AssimpDllOverride = null; MainWindow.AssimpRunOverride = null; w.Close(); }
        static async Task Gesperrt(MainWindow w)
        {
            foreach (var x in new[] { "glb", "blend", "unreal", "godot" }) { w.Show(FG); Settle(); Tap(w, "prog-export-" + x); await Until(() => !w.ProgramMessage(FG).StartsWith("Wird exportiert", StringComparison.Ordinal), 30000, () => x + ": " + w.ProgramMessage(FG)); Assert.True(w.ProgramMessage(FG).Contains("Mixamo", StringComparison.Ordinal) && !w.ProgramMessage(FG).StartsWith("Exportiert", StringComparison.Ordinal), x + ": " + w.ProgramMessage(FG)); }
        }
    }
    static string BvhMixamo()
    {
        var sb = new StringBuilder("HIERARCHY\nROOT mixamorig:Hips\n{\nOFFSET 0 0 0\nCHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation\n"); const string E = "End Site\n{\nOFFSET 0 0 5\n}\n"; void J(string n, string o, string innen = "") => sb.Append($"JOINT mixamorig:{n}\n{{\nOFFSET {o}\nCHANNELS 3 Zrotation Xrotation Yrotation\n{innen}");
        J("Spine", "0 10 0"); J("Chest", "0 20 0"); J("Neck", "0 20 0"); J("Head", "0 10 0", E + "}\n}\n"); foreach (var (s, x) in new[] { ("Left", 1), ("Right", -1) }) { J(s + "Shoulder", $"{3 * x} 15 0"); J(s + "Arm", $"{14 * x} 0 0"); J(s + "ForeArm", $"{28 * x} 0 0"); J(s + "Hand", $"{25 * x} 0 0", E + "}\n}\n}\n}\n"); }
        sb.Append("}\n}\n"); foreach (var (s, x) in new[] { ("Left", 1), ("Right", -1) }) { J(s + "UpLeg", $"{9 * x} -5 0"); J(s + "Leg", "0 -42 0"); J(s + "Foot", "0 -40 0"); J(s + "ToeBase", "0 -6 13", E + "}\n}\n}\n}\n"); } sb.Append("}\nMOTION\nFrames: 10\nFrame Time: 0.0333333\n"); for (var i = 0; i < 10; i++) sb.Append("0 95 0 0 0 0" + string.Concat(Enumerable.Repeat(" 0 0 0", 20)) + "\n"); return sb.ToString();
    }

    // ---------------- 2: Claude ----------------

    [AvaloniaTheory(DisplayName = "T-0824k 2: Claude speichert und exportiert in den Spiele- und 3D-Studios; die fremde Datei wird nur mit Ja ersetzt, Exporte bekommen einen freien Namen")]
    [InlineData(PG, "huepfen", "html"), InlineData(MO, "beispiel", "paket"), InlineData(MT, "dielen", "glb"), InlineData(FG, "gang", "glb"), InlineData(SK, "beispiel", "paket"), InlineData(BG, "beispiel", "csv")]
    public async Task Claude_sichert(string key, string vorlage, string format)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, key, vorlage); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "claude-k")); var r = await PlatteE2E.Rufe(w, m, "speichern", [], ja: false); Assert.False(r.Failed, r.Text); Assert.Equal("", r.Karte); Assert.True(File.Exists(d.Path), r.Text); Assert.DoesNotContain(root, r.Text); // neue Datei: ohne Frage
            r = await PlatteE2E.Rufe(w, m, "speichern", [], ja: false); Assert.False(r.Failed, r.Text); // die eigene Datei des Laufs
            var orte = new HashSet<string>(); for (var i = 0; i < 2; i++) { r = await PlatteE2E.Rufe(w, m, "exportieren", new JsonObject { ["format"] = format, ["datei"] = "von-claude" }, ja: false); Assert.False(r.Failed, r.Text); Assert.StartsWith("Exportiert:", r.Text); Assert.DoesNotContain(root, r.Text); Assert.True(orte.Add(r.Text), "gleicher Name zweimal"); }
            Assert.True(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories).Length >= 2);
            var fremd = Path.Combine(root, "fremd.tdoc"); d.Save(fremd); d.Edit("Titel", x => x["_probe"] = 1); d.Undo(); var alt = File.ReadAllBytes(fremd); r = await PlatteE2E.Rufe(w, m, "speichern", [], ja: false); Assert.True(r.Failed, r.Text); Assert.Contains("fremd.tdoc", r.Karte); Assert.Equal(alt, File.ReadAllBytes(fremd)); r = await PlatteE2E.Rufe(w, m, "speichern", [], ja: true); Assert.False(r.Failed, r.Text);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 2: die Mixamo-Sperre gilt auch für Claude, der Rundgang bleibt geschützt")]
    public async Task Claude_grenzen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, FG, "leer"); var f = Path.Combine(root, "x.bvh"); File.WriteAllText(f, BvhMixamo()); w.FgBewegungLaden(d, f); w.Show(FG); Settle(); var m = await PlatteE2E.Bridge(w, FG, Path.Combine(root, "claude-k"));
            foreach (var x in new[] { "glb", "unreal", "godot" }) { var r = await PlatteE2E.Rufe(w, m, "exportieren", new JsonObject { ["format"] = x, ["datei"] = "von-claude" }, ja: true); Assert.True(r.Failed, r.Text); Assert.Contains("Mixamo", r.Text); } Assert.Empty(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories));
            var h = Open(w, RG, "wohnung"); m = await PlatteE2E.Bridge(w, RG, Path.Combine(root, "claude-r")); var q = await PlatteE2E.Rufe(w, m, "exportieren", new JsonObject { ["format"] = "html", ["datei"] = "haus" }, ja: true); Assert.True(q.Failed, q.Text); q = await PlatteE2E.Rufe(w, m, "speichern", [], ja: true); Assert.True(h.Path is null, "Claude hat die Wohnung gespeichert");
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------------- 3, 4, 22, 23: Läufe ----------------

    [AvaloniaTheory(DisplayName = "T-0824k 3: Dokument oder Trendo schließen bricht den Blender-Lauf ab")]
    [InlineData(true), InlineData(false)]
    public async Task Schliessen_bricht_ab(bool dokument)
    {
        var (w, _, _) = Ui.Open(); var ab = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var da = false; w.DdBlenderErsatz = async (_, _, ct) => { da = true; using var r = ct.Register(() => ab.TrySetResult()); await Task.Delay(Timeout.Infinite, ct); }; var zu = false;
        try { Open(w, MT, "dielen"); Tap(w, "prog-cmd-mt-rechnen"); await Until(() => da); if (dokument) w.ProgramClose(MT, 0); else { zu = true; w.Close(); } await Until(() => ab.Task.IsCompleted && w.DdLetzterLauf.IsCompleted, 5000, () => "Der Lauf ging weiter"); }
        finally { if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 4: fertige Berechnungen holen die Person nicht auf ihre Seite zurück")]
    public async Task Kein_Zurueckspringen()
    {
        var (w, _, _) = Ui.Open(); var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); w.DdBlenderErsatz = async (s, _, _) => { await weiter.Task; File.WriteAllBytes(s["out"]!.GetValue<string>(), PngSchreiber.Bytes8(32, 20, 3, new byte[32 * 20 * 3])); }; w.SkTonOverride = _ => { };
        try
        {
            Open(w, MT, "dielen"); Tap(w, "prog-cmd-mt-rechnen"); w.Show("projects"); Settle(); weiter.SetResult(); await Until(() => w.DdLetzterLauf.IsCompleted); Settle(); Assert.Equal("projects", w.CurrentView); Assert.StartsWith("Das Bild ist fertig", w.ProgramMessage(MT));
            var b = Open(w, BG, "beispiel"); var t = w.BgSimulieren(b); w.Show("projects"); await Until(() => t.IsCompleted); Settle(); Assert.Equal("projects", w.CurrentView); Assert.Contains("Partien gerechnet", w.ProgramMessage(BG));
            var k = Open(w, SK, "beispiel"); t = w.SkLive(k); w.Show("projects"); await Until(() => t.IsCompleted); Settle(); Assert.Equal("projects", w.CurrentView); Assert.Null(w.SkMotor);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 22/23: .blend-Export zeigt Fortschritt und „Abbrechen“; ein zweiter Start legt keinen Ordner an; danach ist nichts übrig")]
    public async Task Blend_abbrechen()
    {
        var (w, _, root) = Ui.Open(); var da = false; w.DdBlenderErsatz = async (_, _, ct) => { da = true; await Task.Delay(8000, ct); throw new InvalidOperationException("nicht abgebrochen"); };
        try
        {
            Open(w, MT, "dielen"); Tap(w, "prog-export-blend"); await Until(() => da); w.Show(MT); Settle(); Assert.Single(Zwischen(w)); Tap(w, "prog-cmd-mt-rechnen"); await Until(() => w.DdLetzterLauf.IsCompleted); Assert.Single(Zwischen(w)); Assert.NotNull(w.TryFind<Button>("mt-abbrechen")); Tap(w, "mt-abbrechen");
            await Until(() => w.ProgramMessage(MT).StartsWith("Abgebrochen", StringComparison.Ordinal), 5000, () => w.ProgramMessage(MT)); Assert.Empty(Zwischen(w)); Assert.Empty(Directory.GetFiles(root, "*.blend", SearchOption.AllDirectories));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 7: Einlesen läuft im Hintergrund und lässt sich abbrechen")]
    public async Task Einlesen_abbrechen()
    {
        var (w, _, root) = Ui.Open(); var dll = Path.Combine(root, "assimp-ersatz.dll"); File.WriteAllText(dll, "x"); using var los = new ManualResetEventSlim(); var drin = false;
        try
        {
            MainWindow.AssimpDllOverride = dll; MainWindow.AssimpRunOverride = (_, a, _) => { drin = true; los.Wait(4000); File.WriteAllBytes(a[3], FigurPlan.Beispiel); return new Cli.Result(0, "", ""); }; var f = Path.Combine(root, "figur.fbx"); File.WriteAllText(f, "Kaydara FBX"); var d = Open(w, FG, "gang"); var vor = d.Data.ToJsonString(); w.PickOverride = _ => Task.FromResult<string[]?>([f]);
            Tap(w, "fg-b-figur"); await Until(() => drin); w.Show(FG); Settle(); Assert.True(w.DdLaeuft(FG), "Das Einlesen hielt die Oberfläche an"); Tap(w, "fg-abbrechen"); los.Set(); await Until(() => w.DdLetzterLauf.IsCompleted); Assert.StartsWith("Abgebrochen", w.ProgramMessage(FG)); Assert.Equal(vor, d.Data.ToJsonString());
        }
        finally { los.Set(); MainWindow.AssimpDllOverride = null; MainWindow.AssimpRunOverride = null; w.Close(); }
    }

    // ---------------- 5, 6, 24: Spielklang ----------------

    static void Mikro(MainWindow w) => w.MicInputOverride = () => ["-re", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=44100:duration=600"];

    [AvaloniaFact(DisplayName = "T-0824k 5: Seite verlassen beendet die Aufnahme und legt sie ins Dokument, in dem sie begann; die Höchstdauer beendet sie von selbst; Schließen schaltet das Mikrofon aus")]
    public async Task Aufnahme_endet()
    {
        if (Cli.Find("ffmpeg") is null) { Assert.Skip("FFmpeg fehlt auf diesem PC."); return; }
        var (w, _, _) = Ui.Open(); var zu = false;
        try
        {
            Mikro(w); var a = Open(w, SK, "beispiel"); w.SkAufnehmen(a); Assert.Contains("höchstens 10 Minuten", w.ProgramMessage(SK)); await Task.Delay(1200); w.ProgramNew(SK, "leer"); var b = w.ProgramActive(SK)!; Assert.NotSame(a, b); w.Show("projects");
            await Until(() => MainWindow.SkBuch(a).Klaenge.Any(k => k.Lizenz == "eigen"), 8000, () => w.ProgramMessage(SK)); Assert.DoesNotContain(MainWindow.SkBuch(b).Klaenge, k => k.Lizenz == "eigen"); Assert.Equal("projects", w.CurrentView); Assert.False((bool)Feld(w, "SkNimmtAuf")!);
            w.Show(SK); Settle(); typeof(MainWindow).GetProperty("SkAufnahmeMax")!.SetValue(w, 1); w.SkAufnehmen(b); await Until(() => MainWindow.SkBuch(b).Klaenge.Any(k => k.Lizenz == "eigen"), 10000, () => w.ProgramMessage(SK)); Assert.InRange(MainWindow.SkBuch(b).Klaenge.Last().Laenge, .5, 1.6);
            typeof(MainWindow).GetProperty("SkAufnahmeMax")!.SetValue(w, 600); w.SkAufnehmen(b); await Task.Delay(600); zu = true; w.Close(); Assert.False((bool)Feld(w, "SkNimmtAuf")!);
        }
        finally { if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 6: „Anhören“ endet beim Verlassen der Seite")]
    public async Task Anhoeren_endet()
    {
        var (w, _, _) = Ui.Open(); w.SkTonOverride = _ => { };
        try { var d = Open(w, SK, "beispiel"); w.SkAnhoeren(d); Assert.Equal(true, Feld(w, "SkHoert")); w.Show("projects"); await Until(() => Equals(false, Feld(w, "SkHoert")), 3000); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 24: eine beschädigte FLAC-Datei wird abgelehnt, es bleibt keine Teildatei")]
    public async Task Flac_kaputt()
    {
        if (Cli.Find("ffmpeg") is not { } ff) { Assert.Skip("FFmpeg fehlt auf diesem PC."); return; }
        var (w, _, root) = Ui.Open();
        try
        {
            var gut = Path.Combine(root, "gut.flac"); Assert.True(Cli.Run(ff, ["-y", "-f", "lavfi", "-i", "anoisesrc=duration=3:sample_rate=44100", gut], root, 60000).Ok); var by = File.ReadAllBytes(gut); for (var i = by.Length / 2; i < by.Length / 2 + 3000; i++) by[i] = 0x55; var f = Path.Combine(root, "kaputt.flac"); File.WriteAllBytes(f, by);
            var d = Open(w, SK, "leer"); var da = f; w.PickOverride = _ => Task.FromResult<string[]?>([da]); BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-datei"); await Until(() => w.ProgramMessage(SK).Contains("kaputt", StringComparison.Ordinal), 20000, () => w.ProgramMessage(SK)); Assert.Contains("unvollständig", w.ProgramMessage(SK)); Assert.Empty(MainWindow.SkBuch(d).Klaenge); Assert.Empty(Directory.GetFiles(root, "kaputt*.wav", SearchOption.AllDirectories));
            da = gut; w.Show(SK); Settle(); BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-datei"); await Until(() => MainWindow.SkBuch(d).Klaenge.Count == 1, 20000, () => w.ProgramMessage(SK)); Assert.Equal(3, MainWindow.SkBuch(d).Klaenge[0].Laenge, 1);
        }
        finally { w.Close(); }
    }

    // ---------------- 26, 27: Rundgang ----------------

    [AvaloniaFact(DisplayName = "T-0824k 26: vor dem Browser-Export fragt Trendo nach Ort und Raumnamen; „Abbrechen“ schreibt nichts, „Ohne“ lässt sie weg, „Mit“ nimmt sie auf")]
    public async Task Html_fragt()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, RG, "wohnung"); d.Edit("Namen", x => { var p = RgKern.Lesen(x); p.Name = "Bei-Erika"; p.Ort = "Musterstadt"; p.Punkte[0].Name = "Eriks-Sofa"; var eins = true; RgKern.PlanAendern(p.Plan, g => { if (eins) g.Rooms[0].Name = "Kinderzimmer-Muster"; eins = false; }); foreach (var (k, v) in RgKern.Json(p).ToList()) x[k] = v?.DeepClone(); }); string[] namen = ["Bei-Erika", "Musterstadt", "Eriks-Sofa", "Kinderzimmer-Muster"];
            async Task<string?> Aus(string knopf) { w.Show(RG); Settle(); Tap(w, "prog-export-html"); await Until(() => w.TryFind<Button>(knopf) is not null, 8000, () => "Keine Frage: " + w.ProgramMessage(RG)); Tap(w, knopf); await Until(() => w.ProgramMessage(RG).StartsWith("Exportiert", StringComparison.Ordinal) || w.ProgramMessage(RG).StartsWith("Abgebrochen", StringComparison.Ordinal), 30000, () => w.ProgramMessage(RG)); Assert.Null(w.TryFind<Button>(knopf)); return w.ProgramMessage(RG).StartsWith("Exportiert: ", StringComparison.Ordinal) ? File.ReadAllText(w.ProgramMessage(RG)["Exportiert: ".Length..].Trim()) : null; }
            Assert.Null(await Aus("rg-namen-nein")); Assert.Empty(Directory.GetFiles(root, "*.html", SearchOption.AllDirectories)); var ohne = await Aus("rg-namen-ohne"); Assert.All(namen, n => Assert.DoesNotContain(n, ohne!)); Assert.Contains("Raum 1", ohne!); var mit = await Aus("rg-namen-mit"); Assert.All(namen, n => Assert.Contains(n, mit!));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 27: verschiedene Nordrichtungen der Geschosse: Trendo fragt, die Wahl gilt für alle und ist ein Rückgängig-Schritt")]
    public void Nord_fragt()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, RG, "haus"); Assert.Null(w.TryFind<Button>("rg-nord-0")); d.Edit("Nord", x => { var p = RgKern.Lesen(x); var n = 0; RgKern.PlanAendern(p.Plan, g => g.North = n++ == 0 ? 30 : 120); foreach (var (k, v) in RgKern.Json(p).ToList()) x[k] = v?.DeepClone(); }); Assert.True(RgKern.Geschosse(MainWindow.RgProjektVon(d)).Count > 1); w.Show(RG); Settle();
            Assert.NotNull(w.TryFind<Button>("rg-nord-1")); Assert.Contains("30", w.Find<Button>("rg-nord-0").Content!.ToString()); Tap(w, "rg-nord-0"); Assert.All(RgKern.Geschosse(MainWindow.RgProjektVon(d)), g => Assert.Equal(30, g.North)); Assert.Null(w.TryFind<Button>("rg-nord-0")); d.Undo(); Assert.Equal(2, RgKern.Geschosse(MainWindow.RgProjektVon(d)).Select(g => g.North).Distinct().Count());
        }
        finally { w.Close(); }
    }

    // ---------------- 28, 30, 31, 32: Ansichten ----------------

    [AvaloniaFact(DisplayName = "T-0824k 28: lange Namen in der Pixel-Liste stehen gekürzt in einer Zeile mit Tooltip, gleich aussehende tragen eine Nummer")]
    public void Pixel_liste()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PG, "huepfen"); const string lang = "Ein sehr langer Bildname für links"; d.Edit("Namen", x => { var s = PixelSpiel.Aus(x); s.Bilder[0].Name = lang + " A"; s.Bilder[1].Name = lang + " B"; foreach (var (k, v) in s.Json().ToList()) x[k] = v?.DeepClone(); }); w.PgS(d).Modus = 0; w.Show(PG); Settle();
            var l = w.Find<ListBox>("pg-bilder"); l.ScrollIntoView(0); Settle(); var z = l.GetVisualDescendants().OfType<ListBoxItem>().ToList(); Assert.Equal([lang + " A", lang + " B"], z.Take(2).Select(i => ToolTip.GetTip(i) as string)); Assert.Equal(2, z.Take(2).Select(i => AutomationProperties.GetName(i)).Distinct().Count());
            for (var i = 0; i < 2; i++) { var t = z[i].GetVisualDescendants().OfType<TextBlock>().ToList(); var n = t.Single(x => x.Text!.StartsWith(lang, StringComparison.Ordinal)); Assert.Equal(TextTrimming.CharacterEllipsis, n.TextTrimming); Assert.Single(n.TextLayout.TextLines); Assert.True(n.TextLayout.TextLines[0].HasCollapsed, "nicht gekürzt"); Assert.Contains(t, x => x.Text == $"Nr. {i + 1}"); }
            d.Edit("Kronen", x => { var s = PixelSpiel.Aus(x); (s.Bilder[0].Name, s.Bilder[1].Name, s.Bilder[2].Name, s.Bilder[3].Name) = ("Baumkrone oben links", "Baumkrone oben rechts", "Baumkrone unten links", "Ast"); foreach (var (k, v) in s.Json().ToList()) x[k] = v?.DeepClone(); }); w.Show(PG); Settle(); l = w.Find<ListBox>("pg-bilder"); l.ScrollIntoView(0); Settle();
            Assert.Equal(["Nr. 1", "Nr. 2", "Nr. 3", null], l.GetVisualDescendants().OfType<ListBoxItem>().Take(4).Select(i => i.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text!.StartsWith("Nr. ", StringComparison.Ordinal))?.Text));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 29: der Stuhl steht auf vier Beinen, die Lehne sitzt zwischen zwei durchgehenden Pfosten")]
    public void Stuhl_gebaut()
    {
        using var q = Avalonia.Platform.AssetLoader.Open(new Uri("avares://TrendoOS/Assets/moebel/stuhl.glb")); using var ms = new MemoryStream(); q.CopyTo(ms); var b = ms.ToArray(); var g = JsonNode.Parse(b.AsSpan(20, BitConverter.ToInt32(b, 12)))!;
        // Grenzen je Bauteil in Metern, Y oben
        var t = g["nodes"]!.AsArray().Where(n => n!["mesh"] is not null).ToDictionary(n => n!["name"]!.GetValue<string>(), n => { var o = n!["translation"]?.AsArray().Select(x => x!.GetValue<double>()).ToArray() ?? [0, 0, 0]; var a = g["accessors"]![g["meshes"]![n["mesh"]!.GetValue<int>()]!["primitives"]![0]!["attributes"]!["POSITION"]!.GetValue<int>()]!; double[] W(string k) => [.. a[k]!.AsArray().Select((x, i) => x!.GetValue<double>() + o[i])]; return (Min: W("min"), Max: W("max")); });
        var pfosten = t.Where(x => x.Key.StartsWith("Pfosten", StringComparison.Ordinal)).Select(x => x.Value).ToList(); Assert.Equal(2, pfosten.Count); Assert.All(pfosten, p => { Assert.Equal(0, p.Min[1], .002); Assert.Equal(.9, p.Max[1], .002); });
        Assert.Equal(4, t.Values.Count(x => x.Min[1] < .002)); var innen = pfosten.Max(p => p.Min[0]); Assert.All(t.Where(x => x.Key.StartsWith("Lehne", StringComparison.Ordinal)), x => Assert.InRange(x.Value.Max[0], innen - .001, innen + .01)); // nur der Zapfen steckt im Pfosten
        Assert.InRange(t["Polster"].Min[1] - t["Sitz"].Max[1], -.002, .001); Assert.InRange(t["Polster"].Max[1], .505, .515);
    }

    [AvaloniaFact(DisplayName = "T-0824k 30: Zeichenwerkzeuge stehen nur in „Zeichnen“ und „Karte“, auch im Menü")]
    public void Pixel_werkzeuge()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PG, "huepfen"); for (var m = 0; m < MainWindow.PgModes.Length; m++) { w.PgS(d).Modus = m; w.Show(PG); Settle(); var menue = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> t } && t.Any(x => x.Title == "Werkzeuge"); var leiste = w.GetVisualDescendants().OfType<Button>().Any(b => b.IsEffectivelyVisible && b.Name is { } n && n.Contains("pg-w-", StringComparison.Ordinal)); Assert.Equal((m <= 1, m <= 1), (menue, leiste)); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824k 31: „Hinzufügen“ bei Mods zeigt einen Platzhalter; ohne weitere Mods steht dort, warum")]
    public void Mods_hinzufuegen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MO, "beispiel"); Assert.Equal("Mod auswählen …", w.Find<ComboBox>("mo-braucht").PlaceholderText);
            d.Edit("Nur einer", x => { var l = x["mods"]!.AsArray(); while (l.Count > 1) l.RemoveAt(1); l[0]!["braucht"] = new JsonArray(); }); w.Show(MO); Settle(); Assert.Null(w.TryFind<ComboBox>("mo-braucht")); Assert.Contains(w.GetLogicalTexts(), t => t.Contains("keinen anderen Mod", StringComparison.Ordinal));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0824k 32: Platzhalter im KI-Feld und in Feldern hat in jedem Stil mindestens 4,5:1, auch mit Fokus")]
    [InlineData("trendo", "dunkel"), InlineData("windows", "dunkel"), InlineData("mac", "dunkel"), InlineData("gnome", "dunkel"), InlineData("daw", "dunkel"), InlineData("trendo", "hell"), InlineData("windows", "hell"), InlineData("mac", "hell"), InlineData("gnome", "hell"), InlineData("daw", "hell"), InlineData("trendo", "kontrast"), InlineData("windows", "kontrast"), InlineData("mac", "kontrast"), InlineData("gnome", "kontrast"), InlineData("daw", "kontrast")]
    public void Platzhalter_kontrast(string stil, string design)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); var s = UserSettings.Load(root); (s.SetupDone, s.Style, s.Theme) = (true, stil, design); s.Save(root); var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1000 };
        try
        {
            w.Show(); Settle(); w.Show(PG); w.ProgramNew(PG, "huepfen"); w.Show(PG); Settle(); var t = w.Find<TextBox>("auftrag-prompt"); var schlecht = new List<string>();
            foreach (var fokus in new[] { false, true }) { if (fokus) t.Focus(); else w.Focus(); Settle(); w.UpdateLayout(); Assert.Equal(fokus, t.IsFocused); var k = Kontrast(t); if (k.Wert < 4.5) schlecht.Add($"{stil}/{design}{(fokus ? " mit Fokus" : "")}: {k.Text}"); if (Environment.GetEnvironmentVariable("TRENDO_T0824K_KONTRAST") is { Length: > 0 } f) File.AppendAllText(f, $"{stil}/{design}{(fokus ? " mit Fokus" : "")}: {k.Text}\n"); }
            Assert.True(schlecht.Count == 0, string.Join("; ", schlecht));
        }
        finally { w.Close(); s.Style = "trendo"; s.Theme = "dunkel"; s.Save(root); new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")).Close(); }
    }
    /// <summary>Echte Farben: Schrift mit Deckkraft über allen Flächen dahinter.</summary>
    static (double Wert, string Text) Kontrast(TextBox t)
    {
        var p = t.GetVisualDescendants().OfType<TextBlock>().Single(x => x.IsEffectivelyVisible && x.Text?.Length > 0 && t.PlaceholderText!.StartsWith(x.Text[..5], StringComparison.Ordinal)); var weg = p.GetVisualAncestors().OfType<Avalonia.Visual>().ToList(); weg.Reverse(); var c = Colors.Black;
        static Color Ueber(Color unten, Color oben, double a) { a *= oben.A / 255.0; byte M(byte u, byte o) => (byte)Math.Round(u + (o - u) * a); return Color.FromRgb(M(unten.R, oben.R), M(unten.G, oben.G), M(unten.B, oben.B)); }
        static IEnumerable<IBrush?> Flaechen(Avalonia.Visual v) => v switch { Border b => [b.Background], Panel q => [q.Background], Avalonia.Controls.Presenters.ContentPresenter q => [q.Background], Window f => [f.Background], _ => [] };
        foreach (var v in weg) { foreach (var f in Flaechen(v)) if (f is ISolidColorBrush b) c = Ueber(c, b.Color, b.Opacity); else if (f is IGradientBrush g) c = Ueber(c, g.GradientStops[0].Color, g.Opacity); if (v is TextBox) foreach (var r in v.GetVisualDescendants().OfType<Border>().Where(b => b.Name == "PART_BorderElement")) if (!weg.Contains(r) && r.Background is ISolidColorBrush b) c = Ueber(c, b.Color, b.Opacity * r.Opacity); }
        var o = p.Opacity; foreach (var v in weg.SkipWhile(v => v is not TextBox)) o *= v.Opacity; var s = Ueber(c, ((ISolidColorBrush)p.Foreground!).Color, o * p.Foreground.Opacity); static string H(Color x) => $"#{x.R:X2}{x.G:X2}{x.B:X2}"; var k = A11y.Contrast(H(s), H(c)); return (k, $"{H(s)} auf {H(c)} = {k:0.00}:1 (Deckkraft {o:0.##})");
    }
}
