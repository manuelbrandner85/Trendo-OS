using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0808 Punkt 4/5: Knöpfe mit Wirkung auf der Platte – Claude (MCP-Brücke und Plan-Weg) braucht die Zustimmung, ohne Ja bleibt auf der Platte
/// alles, wie es war; mit Ja wirkt der Knopf; der eigene Klick des Nutzers wirkt wie bisher ohne Rückfrage.
/// Echt: Fenster (headless), Knöpfe, Dateien im Testordner, Kopieren/Verschieben von Trendo. Ersetzt: Claude (Brücke im Test bzw. nachgebildete Antwort),
/// der Windows-Papierkorb (Videoexport: Testordner „Papierkorb“ statt <c>RecycleBin.Move</c>; Dateien: Testmodus-Papierkorb im Datenordner).</summary>
[Collection("Claude")]
public class T0808ZustimmungPlatte_Ui
{
    static async Task<System.Text.Json.Nodes.JsonObject> Call(TrendoMcp m, string tool, System.Text.Json.Nodes.JsonObject? args = null)
    {
        var t = m.HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = tool, ["arguments"] = args ?? [] } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Settle();
        return (await t)!["result"]!.AsObject();
    }
    static string Text(System.Text.Json.Nodes.JsonObject r) => (string)r["content"]![0]!["text"]!;
    static bool Failed(System.Text.Json.Nodes.JsonObject r) => (bool)r["isError"]!;
    static System.Text.Json.Nodes.JsonObject Ziel(string z) => new() { ["ziel"] = z };
    static async Task Run(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } await t; }
    static void WaitFor(Func<bool> done) { for (var i = 0; i < 400 && !done(); i++) { Thread.Sleep(15); Settle(); } }
    static void Click(MainWindow w, string name) { var b = V<Button>(w, name); b.BringIntoView(); Settle(); RealClick(w, V<Button>(w, name)); }

    /// <summary>Videoschnitt mit einem fertigen Export in „Meine Exporte“; Papierkorb = Testordner (Datei wird echt verschoben).</summary>
    static async Task<string> VideoWithExport(MainWindow w, string root)
    {
        var bin = Path.Combine(root, "Papierkorb"); Directory.CreateDirectory(bin);
        w.ExportRecycleOverride = p => File.Move(p, Path.Combine(bin, Path.GetFileName(p)), overwrite: true);
        var src = Path.Combine(root, "a.mp4"); File.WriteAllBytes(src, [1]);
        w.Show("schnitt"); Settle();
        if (w.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "prog-tpl-leer" && b.IsEffectivelyVisible)) { RealClick(w, V<Button>(w, "prog-tpl-leer")); w.EditAdd(src, length: 4, audio: true); }
        w.Show("schnitt"); Settle();
        w.ExportAsyncOverride = (p, f, prog, ct) => { File.WriteAllText(f, "mp4"); return Task.FromResult(f); };
        Click(w, "prog-cmd-ve-export-bg");
        for (var i = 0; i < 200 && w.EditExporting; i++) { await Task.Delay(10); Settle(); }
        w.Show("schnitt"); Settle();
        return w.EditExports().Single().FullName;
    }

    [AvaloniaFact(DisplayName = "T-0808 Videoschnitt: „🗑“ bei Meine Exporte – Claude über die Brücke nur mit Ja („Claude möchte ein exportiertes Video in den Papierkorb legen – erlauben?“); ohne Ja bleibt die Datei; der eigene Klick löscht ohne Rückfrage")]
    public async Task Video_export_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; Directory.CreateDirectory(root);
        try
        {
            var file = await VideoWithExport(w, root);
            var asks = new List<string>(); var yes = false;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), "schnitt");
            var r = await Call(m, "klicken", Ziel("ve-exp-del-0"));
            Assert.True(Failed(r), "Claude hat ohne Zustimmung gelöscht: " + Text(r));
            Assert.True(File.Exists(file), "Datei ohne Zustimmung weg");
            var ask = Assert.Single(asks); Assert.Contains("ein exportiertes Video in den Papierkorb legen", ask);
            yes = true; w.Show("schnitt"); Settle();
            r = await Call(m, "klicken", Ziel("ve-exp-del-0"));
            Assert.False(Failed(r), Text(r)); Assert.False(File.Exists(file)); Assert.True(File.Exists(Path.Combine(root, "Papierkorb", Path.GetFileName(file))));
            Assert.Equal(2, asks.Count);
            // der Nutzer selbst: wie bisher, keine Rückfrage
            w.ClaudeConsentOverride = what => throw new InvalidOperationException("eigener Klick darf nicht fragen: " + what);
            var file2 = await VideoWithExport(w, root);
            Click(w, "ve-exp-del-0"); Settle();
            Assert.False(File.Exists(file2));
        }
        finally { w.ClaudeConsentOverride = null; w.ExportRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Fotos ordnen: „Einsortieren …“ fragt in der Oberfläche nur nach, „Ja, 3 Fotos kopieren“ (photos-apply-yes) braucht Claudes Zustimmung – eine Rückfrage je Vorgang; ohne Ja entsteht im Ziel nichts; eigener Klick wie bisher")]
    public async Task Photos_apply()
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root);
        var src = Path.Combine(root, "quelle"); var dst = Path.Combine(root, "ziel"); Directory.CreateDirectory(src);
        for (var i = 0; i < 3; i++) { var f = Path.Combine(src, $"p{i}.jpg"); File.WriteAllBytes(f, [(byte)i, 1, 2]); File.SetLastWriteTime(f, new DateTime(2026, 1 + i, 5)); }
        MainWindow.FolderPickOverride = title => title.Contains("aus") ? src : dst;
        const string K = "fotos-verwalten-programm";
        try
        {
            w.Show(K); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
            w.Find<Button>("photos-source").Press(); WaitFor(() => w.ProgramActive(K)!.Text("source") == src);
            w.Find<Button>("photos-target").Press(); WaitFor(() => w.ProgramActive(K)!.Text("target") == dst);
            var t = w.PhotosScan(w.ProgramActive(K)!); WaitFor(() => t.IsCompleted); w.Show(K); Settle();
            var asks = new List<string>(); var yes = false;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), K);
            // erster Klick: nur die Nachfrage der Oberfläche – keine Rückfrage an Claude, nichts auf der Platte
            Assert.False(Failed(await Call(m, "klicken", Ziel("photos-apply")))); w.Show(K); Settle();
            Assert.Empty(asks); Assert.False(Directory.Exists(dst));
            Assert.StartsWith("Ja, 3 Fotos kopieren", w.Find<Button>("photos-apply-yes").Content?.ToString());
            Assert.True(Failed(await Call(m, "klicken", Ziel("photos-apply-yes"))), "Einsortieren lief ohne Zustimmung");
            Assert.Contains("Fotos in Ordner verschieben oder kopieren", Assert.Single(asks));
            Assert.False(Directory.Exists(dst) && Directory.EnumerateFiles(dst, "*", SearchOption.AllDirectories).Any(), "ohne Ja wurde einsortiert");
            yes = true; w.Show(K); Settle();
            Assert.False(Failed(await Call(m, "klicken", Ziel("photos-apply-yes")))); Settle();
            Assert.Equal(3, Directory.EnumerateFiles(dst, "*.jpg", SearchOption.AllDirectories).Count());
            Assert.Equal(2, asks.Count); // eine abgelehnte, eine erteilte Rückfrage – keine doppelte je Vorgang
            // der Nutzer selbst: zwei Klicks wie bisher, keine Rückfrage an Claude
            w.ClaudeConsentOverride = what => throw new InvalidOperationException("eigener Klick darf nicht fragen: " + what);
            Directory.Delete(dst, true);
            t = w.PhotosScan(w.ProgramActive(K)!); WaitFor(() => t.IsCompleted); w.Show(K); Settle();
            w.Find<Button>("photos-apply").Press(); Settle(); w.Find<Button>("photos-apply-yes").Press(); Settle();
            Assert.Equal(3, Directory.EnumerateFiles(dst, "*.jpg", SearchOption.AllDirectories).Count());
        }
        finally { MainWindow.FolderPickOverride = null; w.ClaudeConsentOverride = null; w.Close(); }
    }

    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    [AvaloniaFact(DisplayName = "T-0808 Dateien (Windows, Mac, GNOME): Claude darf ausschneiden; Einfügen (auch über die Beschriftung „Einfügen“ im „⋯“/„☰“-Menü) und In den Papierkorb nur mit Ja; ohne Ja bleibt alles; eigene Klicks wie bisher")]
    public async Task Dateien_paste_and_delete()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            foreach (var (style, cut, paste, trash) in new[] { ("windows", "fb-cut", "fb-paste", "fb-delete"), ("mac", "Ausschneiden", "Einfügen", "fb-mi-trash"), ("linux", "fb-mi-cut", "fb-mi-paste", "In den Papierkorb verschieben") })
            {
                w = Switch(w, style); Assert.Equal(style, MainWindow.StyleNow);
                w.Show("dateien"); Settle();
                var home = w.Files.Home; var docs = w.Files.KnownFolders().First(k => k.Id == "dokumente").Path;
                var f = Path.Combine(home, $"Rechnung-{style}.txt"); File.WriteAllText(f, "Betrag 12,50");
                w.FilesGo(home); Settle(); w.FilesSelected = f; w.Show("dateien"); Settle();
                var asks = new List<string>(); var yes = false;
                w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
                var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke-" + style), "dateien");
                Assert.False(Failed(await Call(m, "klicken", Ziel(cut))), style + ": Ausschneiden"); Assert.Empty(asks); // merkt nur vor
                w.FilesGo(docs); Settle();
                var r = await Call(m, "klicken", Ziel(paste));
                Assert.True(Failed(r), $"{style}: Einfügen (Verschieben) lief ohne Zustimmung: " + Text(r));
                Assert.True(File.Exists(f)); Assert.False(File.Exists(Path.Combine(docs, Path.GetFileName(f))));
                Assert.Contains("verschieben oder kopieren", Assert.Single(asks));
                yes = true; w.Show("dateien"); Settle();
                Assert.False(Failed(await Call(m, "klicken", Ziel(paste))), style + ": Einfügen mit Ja");
                var moved = Path.Combine(docs, Path.GetFileName(f));
                Assert.False(File.Exists(f)); Assert.True(File.Exists(moved));
                yes = false; w.FilesSelected = moved; w.Show("dateien"); Settle();
                Assert.True(Failed(await Call(m, "klicken", Ziel(trash))), style + ": Löschen ohne Ja"); Assert.True(File.Exists(moved));
                Assert.Contains("in den Papierkorb legen", asks[^1]);
                yes = true; w.FilesSelected = moved; w.Show("dateien"); Settle();
                Assert.False(Failed(await Call(m, "klicken", Ziel(trash)))); Assert.False(File.Exists(moved)); Assert.Contains("Papierkorb", w.FilesMessage);
                Assert.Equal(4, asks.Count);
                // der Nutzer selbst
                w.ClaudeConsentOverride = what => throw new InvalidOperationException("eigener Klick darf nicht fragen: " + what);
                var g = Path.Combine(docs, $"Brief-{style}.txt"); File.WriteAllText(g, "x");
                w.FilesGo(docs); Settle(); w.FilesSelected = g; w.Show("dateien"); Settle();
                w.FilesTrash(); Settle();
                Assert.False(File.Exists(g));
                w.ClaudeConsentOverride = null;
            }
        }
        finally { try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Korrektur M1/S4: Menüeintrag ohne Namen fragt immer („keine feste Kennung“); Spiegel-Eintrag im Systemmenü (OsSpiegel) eines Plattenknopfs fragt wie der Knopf – ohne Ja passiert nichts")]
    public async Task Unnamed_and_mirror_menu_items_ask()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w = Switch(w, "mac");
            w.Show("dateien"); Settle();
            var a = Path.Combine(root, "a.txt"); var b = Path.Combine(root, "b.txt"); File.WriteAllText(a, "a"); File.WriteAllText(b, "b");
            w.FilesGo(root); Settle(); w.FilesSelected = b; w.Show("dateien"); Settle(); // „In den Papierkorb“ ist nur mit Auswahl frei
            var more = V<Button>(w, "fb-more"); var flyout = (MenuFlyout)more.Flyout!;
            var unnamed = new MenuItem { Header = "Testeintrag ohne Namen" }; unnamed.Click += (_, _) => File.Delete(a);
            var mirror = new MenuItem { Name = "menu-zz-test", Header = "Spiegel", Tag = new MainWindow.OsSpiegel(V<Button>(w, "fb-delete")) }; mirror.Click += (_, _) => File.Delete(b);
            flyout.Items.Add(unnamed); flyout.Items.Add(mirror); Settle();
            var asks = new List<string>();
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(false); };
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), "dateien");
            Assert.True(Failed(await Call(m, "klicken", Ziel("Testeintrag ohne Namen")))); Assert.True(File.Exists(a));
            Assert.Contains("keine feste Kennung", Assert.Single(asks));
            Assert.True(Failed(await Call(m, "klicken", Ziel("menu-zz-test")))); Assert.True(File.Exists(b));
            Assert.Contains("in den Papierkorb legen", asks[^1]);
        }
        finally { try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Korrektur M2: Alltag › Dateien „Viele Dateien umbenennen“ – Claude nur mit Ja; ohne Ja bleiben die Namen; eigener Klick auf „Rückgängig“ wie bisher")]
    public async Task Alltag_ren_apply()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var dir = Path.Combine(w.Files.Home, "urlaub"); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "a.jpg"), "a"); File.WriteAllText(Path.Combine(dir, "b.jpg"), "b");
            w.Show("alltag-dateien"); Settle();
            w.Find<TextBox>("ren-folder").Text = dir; w.Find<TextBox>("ren-pattern").Text = "Urlaub_{n:000}";
            var asks = new List<string>(); var yes = false;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), "alltag-dateien");
            var r = await Call(m, "klicken", Ziel("ren-apply"));
            Assert.True(Failed(r), "Umbenennen lief ohne Zustimmung: " + Text(r));
            Assert.True(File.Exists(Path.Combine(dir, "a.jpg"))); Assert.False(File.Exists(Path.Combine(dir, "Urlaub_001.jpg")));
            Assert.Contains("viele Dateien auf einmal umbenennen", Assert.Single(asks));
            yes = true;
            Assert.False(Failed(await Call(m, "klicken", Ziel("ren-apply"))));
            Assert.True(File.Exists(Path.Combine(dir, "Urlaub_001.jpg"))); Assert.False(File.Exists(Path.Combine(dir, "a.jpg")));
            w.ClaudeConsentOverride = what => throw new InvalidOperationException("eigener Klick darf nicht fragen: " + what);
            w.Find<Button>("ren-undo").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(dir, "a.jpg")));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Korrektur H1: MCP-Werkzeug „exportieren“ überschreibt keine vorhandene Datei – zweiter Export bekommt „name (2)“")]
    public async Task Export_tool_never_overwrites()
    {
        var (w, _, root) = Ui.Open();
        var folder = Path.Combine(root, "export-projekt"); Directory.CreateDirectory(folder);
        try
        {
            const string GK = "spiele-programm";
            w.Show(GK); Settle();
            var m = w.ClaudeBridgeForTest(folder, GK, "chat-1");
            Assert.False(Failed(await Call(m, "programm_oeffnen", new System.Text.Json.Nodes.JsonObject { ["programm"] = GK, ["vorlage"] = "retro-plattform", ["neu"] = true })));
            var first = Path.Combine(folder, "bibel.md"); File.WriteAllText(first, "MEINE NOTIZEN");
            var r = await Call(m, "exportieren", new System.Text.Json.Nodes.JsonObject { ["format"] = "bible", ["datei"] = "bibel.md" });
            Assert.False(Failed(r), Text(r));
            Assert.Equal("MEINE NOTIZEN", File.ReadAllText(first)); // vorhandene Datei unverändert
            Assert.True(File.Exists(Path.Combine(folder, "bibel (2).md")), "kein freier Name: " + string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName)));
            Assert.Contains("bibel (2).md", Text(r));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Plan-Weg: Claude plant „🗑“ bei Meine Exporte – auch im Modus „ohne Klicks“ erst die Plan-Karte mit „⚠ ändert Dateien: …“; vor „Ausführen“ bleibt die Datei, danach liegt sie im Papierkorb")]
    public async Task Plan_needs_run_click()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; Directory.CreateDirectory(root);
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = (args, _, line, _) =>
        {
            var text = "Ich räume die Exporte auf.\n[[trendo:klick | ve-exp-del-0]]";
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            var file = await VideoWithExport(w, root);
            w.ClaudeNoClicks = true; // „Claude ohne Klicks“: sichere Pläne liefen sofort – dieser nicht
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf("schnitt")); w.Show("schnitt"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("schnitt"); Settle();
            await Run(w.ClaudeChatSend("Lösch den Export")); Settle();
            Assert.True(File.Exists(file), "Plan lief ohne „Ausführen“");
            Assert.True(w.ClaudePlanPending(), "keine Plan-Karte");
            var step = w.GetLogicalDescendants().OfType<TextBlock>().First(t => t.Name == "claude-plan-step-0");
            Assert.Contains("⚠ ändert Dateien: ein exportiertes Video in den Papierkorb legen", step.Text);
            Assert.Contains("einverstanden", w.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "claude-plan-run").Content?.ToString());
            await Run(w.ClaudeRunPlan()); Settle();
            Assert.False(File.Exists(file));
        }
        finally { w.ClaudeNoClicks = false; MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.ExportRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Punkt 5: Zustimmungskarte im Claude-Bereich sagt in Alltagswörtern, was auf der Platte passiert („Claude möchte … – erlauben?“), Ja/Nein wie bisher")]
    public async Task Consent_card_text()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; Directory.CreateDirectory(root);
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        try
        {
            var file = await VideoWithExport(w, root);
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf("schnitt")); w.Show("schnitt"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("schnitt"); Settle();
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), "schnitt", withDock: true);
            var t = Call(m, "klicken", Ziel("ve-exp-del-0"));
            TextBlock? card = null;
            for (var i = 0; i < 300 && card is null; i++) { Settle(); await Task.Delay(5); card = w.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Name == "claude-consent-text"); }
            Assert.NotNull(card);
            Assert.StartsWith("⚠ Claude möchte ein exportiertes Video in den Papierkorb legen", card!.Text);
            Assert.Contains("– erlauben?", card.Text);
            w.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "claude-consent-no").Press();
            var r = await t;
            Assert.True(Failed(r)); Assert.True(File.Exists(file));
        }
        finally { MainWindow.ClaudeStatusOverride = null; w.ExportRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Runde 2 (H1): Menüeintrag ohne Namen – allgemeiner Kartentext ohne „Das ändert Dateien auf deinem PC.“, Nein lässt alles stehen")]
    public async Task Unnamed_item_general_card()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; Directory.CreateDirectory(root);
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        try
        {
            await VideoWithExport(w, root);
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf("schnitt")); w.Show("schnitt"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("schnitt"); Settle();
            // ein Aufklapp-Menü mit einem Eintrag ohne Namen auf der offenen Seite (wie sie im Mac-/GNOME-Stil vorkommen)
            var a = Path.Combine(root, "a.txt"); File.WriteAllText(a, "a");
            var unnamed = new MenuItem { Header = "Testeintrag ohne Namen" }; unnamed.Click += (_, _) => File.Delete(a);
            var host = (Panel)V<Button>(w, "ve-exp-del-0").Parent!;
            host.Children.Add(new Button { Name = "t0808-mehr", Content = "⋯", Flyout = new MenuFlyout { Items = { unnamed } } }); Settle();
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), "schnitt", withDock: true);
            var t = Call(m, "klicken", Ziel("Testeintrag ohne Namen"));
            TextBlock? card = null;
            for (var i = 0; i < 300 && card is null; i++) { Settle(); await Task.Delay(5); card = w.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Name == "claude-consent-text"); }
            Assert.True(card is not null, "keine Karte: " + (t.IsCompleted ? Text(await t) : "läuft"));
            Assert.Contains("keine feste Kennung", card!.Text);
            Assert.DoesNotContain("Das ändert Dateien auf deinem PC", card.Text);
            w.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "claude-consent-no").Press();
            Assert.True(Failed(await t)); Assert.True(File.Exists(a));
        }
        finally { MainWindow.ClaudeStatusOverride = null; w.ExportRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0808 Runde 2 (H1): Trendo Musik „⋯“ – Untereinträge von Playlist/Album/Arbeitsbereich haben feste Namen (ms-menu-<n>-<menü>-<id>), kein unbenannter Eintrag")]
    public async Task Music_collection_items_named()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var f = Path.Combine(root, "lied.mp3"); File.WriteAllBytes(f, "ID3"u8.ToArray());
            new SongLibrary(root).Add(new MusicSong { Title = "Sommer", Style = "pop", Lyrics = "x", Seconds = 30, File = f });
            var pl = w.MusicColl.Create(MusicCollections.Playlist, "Lieblinge"); w.MusicColl.Create(MusicCollections.Workspace, "Projekt A");
            w.MusicStudioProMode(true); w.Show("musik-studio"); for (var i = 0; i < 8; i++) { Settle(); await Task.Delay(10); }
            var flyout = (MenuFlyout)w.Find<Button>("ms-menu-0").Flyout!;
            static IEnumerable<MenuItem> All(IEnumerable<object> items) => items.OfType<MenuItem>().SelectMany(m => new[] { m }.Concat(All(m.Items.Cast<object>())));
            var all = All(flyout.Items.Cast<object>()).ToList();
            Assert.Contains(all, m => m.Name == $"ms-menu-0-playlist-{pl.Id}" || (m.Name ?? "").EndsWith("-" + pl.Id, StringComparison.Ordinal));
            var ohne = all.Where(m => string.IsNullOrEmpty(m.Name)).Select(m => m.Header?.ToString()).ToList();
            Assert.True(ohne.Count == 0, "ohne Namen: " + string.Join(", ", ohne));
        }
        finally { w.Close(); }
    }
}
