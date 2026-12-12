using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0810 Korrektur 2 (Prüfrunde 2): M1-Rest Zustimmung zu „Ja, endgültig löschen“ mit Anzahl und Namen, H6 veraltete Endgültig-Frage schließt keine
/// andere Frage, H7 „Alle markieren“ gibt „Löschen“ sofort frei (auch für Claude, beide Bäume), H9 Speichern sperrt auch das Ziel beim Ersetzen und
/// „Alles speichern“ speichert die übrigen. Echte Dateien, Headless-Fenster; ersetzt: Papierkorb („kein Papierkorb“ bzw. Testordner), Claude (MCP-Brücke,
/// Zustimmung nachgebildet), Dauer (Bremse vor jedem Eintrag).</summary>
[Collection("Claude")]
public class T0810Korrektur2_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    /// <summary>T-0826g: Die Konfliktfrage entsteht nach einer Hintergrund-Prüfung (Task.Run); unter Volllast dauert das länger als Settle(). Wartet höchstens 30 s.</summary>
    static void WaitAsk(MainWindow w, string prefix, string ask) { for (var i = 0; i < 3000 && w.CodeTreeAsk(prefix) != ask; i++) { Thread.Sleep(10); Settle(); } Assert.Equal(ask, w.CodeTreeAsk(prefix)); }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static Button Node(MainWindow w, string prefix, string rel) =>
        w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt");
    static void ClickAt(MainWindow w, Control c, RawInputModifiers m = RawInputModifiers.None)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle();
    }
    static void Key(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }
    static string Project(string root, string name = "projekt")
    {
        var proj = Path.Combine(root, name); Directory.CreateDirectory(Path.Combine(proj, "src"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
        File.WriteAllText(Path.Combine(proj, "a.txt"), "A\n");
        File.WriteAllText(Path.Combine(proj, "b.txt"), "B\n");
        File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        return proj;
    }
    static DataTransfer Inner(params string[] paths) { var dt = new DataTransfer(); dt.Add(DataTransferItem.CreateText(MainWindow.CodeTreeDragText(paths))); return dt; }
    static void DropOn(MainWindow w, Control target, IDataTransfer dt)
    {
        target.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, target);
        foreach (var t in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop }) { w.DragDrop(p, t, dt, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None); Settle(); }
    }
    static void WaitIdle(MainWindow w, string prefix) { for (var i = 0; i < 2000 && w.CodeTreeBusy(prefix); i++) { Thread.Sleep(10); Settle(); } Assert.False(w.CodeTreeBusy(prefix)); Settle(); }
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

    [AvaloniaFact(DisplayName = "T-0810 K2 M1-Rest: Zustimmung zu „Ja, endgültig löschen“ nennt alle 3 Einträge und „endgültig … nicht rückgängig“; ohne Ja bleibt alles")]
    public async Task Nuke_consent_names_all()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.Show(key); Settle();
            w.CodeTreeFiles.RecycleBinCheck = _ => false; // Laufwerk ohne Papierkorb
            var asks = new List<string>(); var yes = true;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var m = w.ClaudeBridgeForTest(Directory.CreateDirectory(Path.Combine(root, "bruecke")).FullName, key);
            await Call(m, "seite_lesen");
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select"))));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "a.txt, b.txt, main.py" })));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select-ok"))));
            var r = await Call(m, "klicken", Ziel("ca-tree-delete"));
            Assert.False(Failed(r), Text(r));
            Assert.Equal("endgueltig", w.CodeTreeAsk("ca"));
            yes = false;
            r = await Call(m, "klicken", Ziel("ca-tree-nuke-yes"));
            Assert.True(Failed(r), "endgültig gelöscht ohne Zustimmung: " + Text(r));
            var t = asks[^1];
            Assert.Contains("3 Einträge im Projekt endgültig löschen", t);
            foreach (var n in new[] { "„a.txt“", "„b.txt“", "„main.py“" }) Assert.Contains(n, t);
            Assert.Contains("nicht rückgängig", t);
            Assert.DoesNotContain("eine Datei", t);
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "b.txt")) && File.Exists(Path.Combine(proj, "main.py")));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K2 H6: ein veralteter „Ja, endgültig löschen“-Knopf schließt eine inzwischen offene Kollisionsfrage nicht und löscht nichts")]
    public void Stale_nuke_keeps_other_question()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        File.WriteAllText(Path.Combine(proj, "src", "a.txt"), "ALT");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeFiles.RecycleBinCheck = _ => false;
            ClickAt(w, Node(w, "ce", "b.txt"));
            Node(w, "ce", "b.txt").Focus(); Settle(); Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal("endgueltig", w.CodeTreeAsk("ce"));
            var staleYes = Find<Button>(w, "ce-tree-nuke-yes")!; // Knopf der alten Frage (z. B. noch unter dem Zeiger)
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt")));
            WaitAsk(w, "ce", "konflikt");
            staleYes.Press(); Settle();
            WaitAsk(w, "ce", "konflikt");
            Assert.True(File.Exists(Path.Combine(proj, "b.txt")) && File.Exists(Path.Combine(proj, "a.txt")));
            Assert.Equal("ALT", File.ReadAllText(Path.Combine(proj, "src", "a.txt")));
            Find<Button>(w, "ce-tree-conflict-cancel")!.Press(); Settle();
            Assert.Null(w.CodeTreeAsk("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K2 H7: Claude – „Alle markieren“, dann „Löschen“ (mit Zustimmung) wirkt in beiden Bäumen; vorher nichts gesperrt")]
    public async Task Select_all_then_delete_both_trees()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root); var zweit = Project(root, "zweit");
        try
        {
            var asks = new List<string>();
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(true); };
            // Code-Editor („ce“)
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var mc = w.ClaudeBridgeForTest(Directory.CreateDirectory(Path.Combine(root, "bruecke-ce")).FullName, "code");
            await Call(mc, "seite_lesen");
            var r = await Call(mc, "klicken", Ziel("ce-tree-select-all"));
            Assert.False(Failed(r), Text(r));
            r = await Call(mc, "klicken", Ziel("ce-tree-delete"));
            Assert.False(Failed(r), "ce: " + Text(r));
            Assert.Contains("Einträge im Projekt löschen", asks[^1]);
            Assert.False(File.Exists(Path.Combine(proj, "a.txt")) || File.Exists(Path.Combine(proj, "main.py")) || Directory.Exists(Path.Combine(proj, "src")), w.CodeTreeMessage("ce"));
            // Code mit KI („ca“)
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, zweit); w.Show(key); Settle();
            var ma = w.ClaudeBridgeForTest(Directory.CreateDirectory(Path.Combine(root, "bruecke-ca")).FullName, key);
            await Call(ma, "seite_lesen");
            r = await Call(ma, "klicken", Ziel("ca-tree-select-all"));
            Assert.False(Failed(r), Text(r));
            r = await Call(ma, "klicken", Ziel("ca-tree-delete"));
            Assert.False(Failed(r), "ca: " + Text(r));
            Assert.False(File.Exists(Path.Combine(zweit, "a.txt")) || File.Exists(Path.Combine(zweit, "b.txt")), w.CodeTreeMessage("ca"));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K2 H9: Speichern sperrt auch die Datei, die gerade ersetzt wird; „Alles speichern“ speichert die übrigen und nennt die gesperrte")]
    public void Save_blocks_replace_target_and_saves_rest()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        Directory.CreateDirectory(Path.Combine(proj, "x")); Directory.CreateDirectory(Path.Combine(proj, "y"));
        File.WriteAllText(Path.Combine(proj, "x", "a.txt"), "ALT"); File.WriteAllText(Path.Combine(proj, "y", "a.txt"), "NEU");
        using var gate = new SemaphoreSlim(0);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            // offen: zuerst x/a.txt (wird gleich ersetzt), dann b.txt
            w.CodeOpenFile(Path.Combine(proj, "x", "a.txt")); w.Show("code"); Settle();
            w.CodeOpenFile(Path.Combine(proj, "b.txt")); w.Show("code"); Settle();
            Node(w, "ce", "y").Press(); Settle(); // aufklappen
            w.CodeTreeProgressDelay = TimeSpan.Zero;
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            DropOn(w, Node(w, "ce", "x"), Inner(Path.Combine(proj, "y", "a.txt")));
            WaitAsk(w, "ce", "konflikt");
            Find<Button>(w, "ce-tree-conflict-replace")!.Press(); Settle();
            Assert.True(w.CodeTreeBusy("ce"));
            // beide offenen Dateien ändern (b.txt ist aktiv), dann x/a.txt
            w.CodeEditorForTests!.Document.Text = "B neu"; Settle();
            w.CodeOpenFile(Path.Combine(proj, "x", "a.txt")); w.Show("code"); Settle();
            Assert.Equal("ALT", w.CodeEditorForTests!.Document.Text);
            w.CodeEditorForTests!.Document.Text = "von Hand"; Settle();
            w.CodeSave(all: true);
            Assert.Contains("„a.txt“ wird gerade", w.CodeOutput); Assert.Contains("übrigen Dateien sind gespeichert", w.CodeOutput);
            Assert.Equal("B neu", File.ReadAllText(Path.Combine(proj, "b.txt")));
            gate.Release(100); WaitIdle(w, "ce");
            Assert.Equal("NEU", File.ReadAllText(Path.Combine(proj, "x", "a.txt")));
            // die Änderungen an der ersetzten Datei gehen nicht verloren: sie bleiben unter neuem Namen offen und lassen sich speichern
            Assert.Equal(Path.Combine(proj, "x", "a (2).txt"), w.CodeActiveFile);
            Assert.Equal("von Hand", w.CodeEditorForTests!.Document.Text);
            w.CodeSave();
            Assert.Equal("von Hand", File.ReadAllText(Path.Combine(proj, "x", "a (2).txt")));
            Assert.Equal("NEU", File.ReadAllText(Path.Combine(proj, "x", "a.txt")));
        }
        finally { w.CodeTreeCopyPace = null; gate.Release(100); w.Close(); }
    }
}
