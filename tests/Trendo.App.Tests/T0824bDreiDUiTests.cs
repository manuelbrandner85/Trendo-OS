using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0824b „3D“: gemeinsame Helfer und Studio Materialien &amp; Texturen (STUDIO-MATERIAL-01), vom Klick bis zur Datei.
/// Blender ist durch einen Ersatz im Speicher ersetzt. Echtlauf der lokalen KI nur mit TRENDO_T0824B_ECHT=&lt;Ordner&gt;.</summary>
[Collection("Claude")]
public partial class T0824bDreiD_Ui
{
    const string MT = MainWindow.MatKey;

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Texte = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Texte.AddRange(messages.Select(m => m.Content)); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000, string? was = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), was ?? "Bedingung nicht erreicht"); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level); w.Show(key); Settle();
        if (w.ProgramActive(key) is null) RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); else { w.ProgramNew(key, tpl); w.Show(key); }
        Settle(); return w.ProgramActive(key)!;
    }

    static async Task<string> Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); if (key == RG && name == "html") { await Until(() => w.TryFind<Button>("rg-namen-mit") is not null, 10000); Tap(w, "rg-namen-mit"); } // T-0824k: fragt nach den Raumnamen
        await Until(() => w.ProgramMessage(key).StartsWith("Exportiert:", StringComparison.Ordinal) && w.ProgramMessage(key).Contains("." + (name switch { "png" or "unreal" or "godot" => "zip", "blend" => "blend", "bild" => "png", _ => name.Split('-')[0] }), StringComparison.Ordinal), 60000, name + ": " + w.ProgramMessage(key)); Settle();
        var f = w.ProgramMessage(key)["Exportiert: ".Length..].Trim(); Assert.True(File.Exists(f) && new FileInfo(f).Length > 20, f); return f;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key, StringComparison.Ordinal));
        bool Da() => NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen";
        w.Find<TextBox>("auftrag-prompt").Text = prompt; Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !Da(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Da(), $"Phase {w.AssistLast?.Phase}: {w.AssistLast?.Message}"); Assert.False(NoPlan(), "kein Plan: " + w.AssistLastKiAnswer);
        return w.AssistLast!.Value.Phase;
    }

    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.False(w.ActivePageRoot!.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "prog-ribbon") is { IsEffectivelyVisible: true }, "Knopfleiste ist sichtbar");
        Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine Menüleiste");
        var e = ((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => Flat(t.Items)).FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"„{befehl}“ fehlt im Menü");
        Assert.True(e.Enabled?.Invoke() ?? true, e.Label); e.Run!(); Settle();
    }

    /// <summary>KI-Weg: Vorschau ändert nichts, „Ja, behalten“ ist ein Schritt, Rückgängig stellt genau zurück.</summary>
    static async Task KiWeg(MainWindow w, string key, string tpl, string plan, string prompt, string geheim, Action<ProgramDocument> vor)
    {
        var ki = new FixedKi(_ => plan); w.KiBackendsOverride = () => [ki]; var d = Open(w, key, tpl); vor(d); w.Show(key); Settle(); var vorher = d.Data.ToJsonString(); var hist = d.History.Count; Assert.Contains(geheim, vorher);
        Assert.Equal("vorschau", await Ask(w, key, prompt)); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.DoesNotContain(ki.Texte, t => t.Contains(geheim));
        Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
        Assert.Equal(hist + 1, d.History.Count); Assert.NotEqual(vorher, d.Data.ToJsonString()); Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(key)!.Data.ToJsonString());
    }

    static string Bild(string root, string name, int w = 400, int h = 400) { var px = new byte[w * h * 3]; var r = new Random(3); for (var i = 0; i < px.Length; i += 3) px[i] = px[i + 1] = px[i + 2] = (byte)r.Next(90, 160); var f = Path.Combine(root, name); File.WriteAllBytes(f, PngSchreiber.Bytes8(w, h, 3, px)); return f; }
    static void KiAktiv(MainWindow w, int n) => typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(w, n);

    // ===================================================================== Materialien & Texturen

    [AvaloniaFact(DisplayName = "T-0824b Materialien: Knopfleiste aus → Menü „Schicht hinzufügen“, „Fotoreal rechnen“ (Blender-Ersatz) → Bild")]
    public async Task Material_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); JsonObject? szene = null; w.DdBlenderErsatz = (s, p, _) => { szene = s.DeepClone().AsObject(); Assert.True(File.Exists(s["karten"]!["hoehe"]!.GetValue<string>())); File.WriteAllBytes(s["out"]!.GetValue<string>(), PngSchreiber.Bytes8(32, 20, 3, new byte[32 * 20 * 3])); return Task.CompletedTask; };
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(MT); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(MT)!;
            Menue(w, MT, "mt-neu"); Assert.Single(MainWindow.MtProjekt(d).Ebenen); Assert.NotNull(w.TryFind<Image>("mt-bild"));
            Menue(w, MT, "mt-rechnen"); await Until(() => w.DdLetzterLauf.IsCompleted); Settle(); Assert.StartsWith("Das Bild ist fertig", w.ProgramMessage(MT)); Assert.NotNull(w.TryFind<Image>("mt-foto-bild")); Assert.Equal("wand", szene!["form"]!.GetValue<string>()); Assert.False(w.DdLaeuft(MT));
            Assert.False(Directory.Exists(Path.GetDirectoryName(szene["karten"]!["farbe"]!.GetValue<string>()))); // eigener Zwischenordner ist weg
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Materialien: erster Schritt → Farbe, Maß, Schmutz → ungültige Eingabe ändert nichts → PNG, GLB, Unreal, Godot, Blender (Ersatz) → Kartensatz wieder einlesen")]
    public async Task Material_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MT); Tap(w, "prog-first-step"); Assert.Equal("ziegel", MainWindow.MtProjekt(d).Ebenen.Single().Art); w.MtEinstellung(d, "px", "512"); w.Show(MT); Settle();
            Tippe(w, "mt-f-farbe", "#7A4A3A"); Assert.Equal("#7A4A3A", MainWindow.MtProjekt(d).Ebenen[0].Farbe); Tippe(w, "mt-f-farbe", "rot"); Assert.Equal("#7A4A3A", MainWindow.MtProjekt(d).Ebenen[0].Farbe);
            Tippe(w, "mt-f-farbe", "#7A4A3A"); // T-0833: Der abgelehnte Text bleibt stehen (T-0829a2), bis die Person ihn berichtigt – sonst läuft kein Befehl
            Tippe(w, "mt-f-g", "0"); Assert.Equal(240, MainWindow.MtProjekt(d).Ebenen[0].Groesse); Tippe(w, "mt-f-g", "240"); // berichtigt, sonst wartet der Export auf eine gültige Größe
            Tap(w, "mt-add"); Assert.Equal("schmutz", MainWindow.MtProjekt(d).Ebenen[1].Art); Tap(w, "prog-cmd-mt-kopie"); Assert.Equal(3, MainWindow.MtProjekt(d).Ebenen.Count); Tap(w, "prog-cmd-mt-weg"); Assert.Equal(2, MainWindow.MtProjekt(d).Ebenen.Count);
            w.MtEinstellung(d, "herkunft", "Eigene Arbeit, CC0"); w.Show(MT); Settle(); var zip = await Exportiere(w, MT, "png"); var dir = Path.Combine(root, "karten"); ZipFile.ExtractToDirectory(zip, dir); Assert.Contains(Directory.GetFiles(dir, "*.txt"), f => File.ReadAllText(f).Contains("CC0"));
            Assert.Equal("glTF", Encoding.ASCII.GetString(File.ReadAllBytes(await Exportiere(w, MT, "glb")), 0, 4)); await Exportiere(w, MT, "unreal"); await Exportiere(w, MT, "godot");
            w.DdBlenderErsatz = (s, _, _) => { var z = s["blend"]!.GetValue<string>(); File.WriteAllText(z, "BLENDER-v502\0" + z + "\0" + new string('x', 100)); return Task.CompletedTask; }; w.Show(MT); Settle(); var blend = File.ReadAllText(await Exportiere(w, MT, "blend")); Assert.DoesNotContain(Path.GetFileName(root), blend); Assert.Contains("//material.blend", blend);
            var vorher = w.MtKarten(MainWindow.MtProjekt(d)).K!; var d2 = Open(w, MT); w.MtKartenLaden(d2, Directory.GetFiles(dir, "*.png")); var q = MainWindow.MtProjekt(d2); Assert.Equal("karten", q.Quelle); Assert.True(q.Bilder.Count >= 6); Assert.DoesNotContain(root, d2.Data.ToJsonString()); Assert.Equal(1024, w.MtKarten(q).K!.N); Assert.NotNull(vorher);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Materialien: Foto einlesen lässt Schichten stehen, Ecken per Feld, unmögliche Ecken und kaputte, riesige oder falsche Dateien ändern nichts")]
    public void Material_foto_und_feindliche_dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MT, "putz"); var schichten = MainWindow.MtProjekt(d).Ebenen.Count; w.MtFotoLaden(d, Bild(root, "wand.png")); w.Show(MT); Settle(); var p = MainWindow.MtProjekt(d); Assert.Equal("foto", p.Quelle); Assert.Equal(schichten, p.Ebenen.Count); Assert.NotNull(w.TryFind<Canvas>("mt-ecken"));
            Tippe(w, "mt-ecke-x", "10"); Assert.Equal(.1, MainWindow.MtProjekt(d).Foto.Ecken[0].X, 3); Assert.NotNull(w.MtKarten(MainWindow.MtProjekt(d)).K);
            var stand = d.Data.ToJsonString(); Assert.ThrowsAny<ArgumentException>(() => { w.MtEckeSetzen(d, 0, 1, 1); }); Assert.Equal(stand, d.Data.ToJsonString());
            void Nein(string name, byte[] b, bool modell = false) { var f = Path.Combine(root, name); File.WriteAllBytes(f, b); Assert.ThrowsAny<Exception>(() => { if (modell) w.MtModellLaden(d, f); else w.MtFotoLaden(d, f); }); Assert.Equal(stand, d.Data.ToJsonString()); }
            Nein("kaputt.png", [1, 2, 3, 4]); Nein("leer.jpg", []); Nein("text.txt", Encoding.UTF8.GetBytes("hallo"));
            var riese = PngSchreiber.Bytes8(32, 32, 3, new byte[32 * 32 * 3]); riese[16] = 0; riese[17] = 1; riese[18] = 134; riese[19] = 160; riese[20] = 0; riese[21] = 1; riese[22] = 134; riese[23] = 160; Nein("riese.png", riese); // Kopf behauptet 100000 × 100000
            Nein("kaputt.glb", Encoding.ASCII.GetBytes("glTF kaputt"), true); Nein("leer.obj", Encoding.ASCII.GetBytes("# leer\n"), true);
            Assert.ThrowsAny<Exception>(() => w.MtKartenLaden(d, [Bild(root, "x_roughness.png")])); Assert.Equal(stand, d.Data.ToJsonString()); // ohne Farbe kein Kartensatz
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Blender: Fehler und Abbruch setzen den Lauf zurück, es bleibt kein Bild; ohne Blender steht genau ein nächster Schritt da")]
    public async Task Material_fehler_und_abbruch()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MT, "stoff"); w.DdBlenderErsatz = (_, _, _) => throw new System.ComponentModel.Win32Exception(5); Tap(w, "prog-cmd-mt-rechnen"); await Until(() => w.DdLetzterLauf.IsCompleted); Settle(); Assert.False(w.DdLaeuft(MT)); Assert.Null(w.MtFotoDatei(d)); Assert.NotEqual("", w.ProgramMessage(MT));
            w.DdBlenderErsatz = async (_, p, ct) => { p.Report(.5); await Task.Delay(Timeout.Infinite, ct); }; Tap(w, "prog-cmd-mt-rechnen"); await Until(() => w.TryFind<ProgressBar>("mt-fortschritt") is { Value: > 49 }, 20000); Tap(w, "mt-abbrechen"); await Until(() => w.DdLetzterLauf.IsCompleted); Settle();
            Assert.StartsWith("Abgebrochen", w.ProgramMessage(MT)); Assert.False(w.DdLaeuft(MT)); Assert.Null(w.TryFind<ProgressBar>("mt-fortschritt")); Assert.Null(w.MtFotoDatei(d));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Materialien: KI-Sperre und Claude-Brücke – Foto, Karten und Modell liest nur die Person ein; danach wirkt es")]
    public async Task Material_importe_nur_person()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MT, "putz"); var vorher = d.Data.ToJsonString(); var f = Bild(root, "wand_color.png"); KiAktiv(w, 1); w.MtFotoLaden(d, f); w.MtKartenLaden(d, [f]); w.MtModellLaden(d, f); Assert.Equal(vorher, d.Data.ToJsonString()); KiAktiv(w, 0); w.MtFotoLaden(d, f); Assert.NotEqual(vorher, d.Data.ToJsonString());
            w.MtSetMode(d, 1); w.Show(MT); Settle(); var m = await PlatteE2E.Bridge(w, MT, Path.Combine(root, "claude-mt")); foreach (var k in new[] { "prog-cmd-mt-foto", "prog-cmd-mt-karten", "prog-cmd-mt-modell", "mt-b-foto" }) { var r = await PlatteE2E.Klick(w, m, k, ja: true); Settle(); Assert.True(r.Failed, k + ": " + r.Text); }
        }
        finally { KiAktiv(w, 0); PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Materialien KI: Schicht erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Herkunft bleibt unsichtbar; Vorhandenes ist geschützt")]
    public async Task Material_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; w.InstalledModelsOverride = () => [new InstalledModel("ersatz", 1)];
        try
        {
            await KiWeg(w, MT, "stahl", Plan("schicht.anlegen", new JsonObject { ["art"] = "flecken", ["farbe"] = "#665544" }), "Füg bitte auf dem Stahl noch eine Schicht braune Flecken hinzu", "Geheim-Quelle-4711", d => w.MtEinstellung(d, "herkunft", "Geheim-Quelle-4711"));
            var a = MaterialKern.Json(MaterialKern.Vorlage("stahl")); var b = MaterialKern.Lesen(a); b.Ebenen[0].Farbe = "#112233"; Assert.NotNull(MainWindow.MtKiCheck(a, MaterialKern.Json(b))); b = MaterialKern.Lesen(a); b.Ebenen.RemoveAt(0); Assert.NotNull(MainWindow.MtKiCheck(a, MaterialKern.Json(b))); b = MaterialKern.Lesen(a); MaterialKern.Anfuegen(b, "schmutz"); Assert.Null(MainWindow.MtKiCheck(a, MaterialKern.Json(b)));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }
}
