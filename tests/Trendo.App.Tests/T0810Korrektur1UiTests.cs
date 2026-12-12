using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0810 Korrektur 1 (Gegenprüfung): S1 „Ja, endgültig löschen“ nur für die angezeigte Frage, M1 Zustimmungstext mit der tatsächlichen Menge,
/// H1 Projektwechsel/Schließen während eines Hintergrund-Auftrags, H2 Fehler nach der Fehlerbehandlung, H3 Speichern während des Verschiebens,
/// H4 Ziehen zwischen zwei Trendo-Bäumen. Echte Dateien, echte Maus-/Tastenereignisse im Headless-Fenster. Ersetzt: Papierkorb („kein Papierkorb“ über
/// RecycleBinCheck wie T-0806), Claude (MCP-Brücke, Zustimmung nachgebildet), Dauer großer Kopien (Bremse vor jeder Datei, kopiert wird echt).</summary>
[Collection("Claude")]
public class T0810Korrektur1_Ui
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
    static void Menu(MainWindow w, string container, string item)
    {
        var c = w.GetLogicalDescendants().OfType<Control>().First(x => x.Name == container);
        c.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == item).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
    }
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
    static void DropOn(MainWindow w, Control target, IDataTransfer dt, RawInputModifiers mods = RawInputModifiers.None)
    {
        target.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, target);
        foreach (var t in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop }) { w.DragDrop(p, t, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle(); }
    }
    static void WaitIdle(MainWindow w, string prefix) { for (var i = 0; i < 2000 && w.CodeTreeBusy(prefix); i++) { Thread.Sleep(10); Settle(); } Assert.False(w.CodeTreeBusy(prefix)); Settle(); }
    static IEnumerable<string> Reste(string dir) => Directory.EnumerateFileSystemEntries(dir, ".trendo-kopie-*", SearchOption.AllDirectories);

    [AvaloniaFact(DisplayName = "T-0810 K1 S1-A: Endgültig-Frage für a+b abgebrochen, dann main.py einzeln endgültig – nur main.py weg, a und b bleiben")]
    public void S1_A_cancelled_question_does_not_leak()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeFiles.RecycleBinCheck = _ => false; // Laufwerk ohne Papierkorb
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Node(w, "ce", "b.txt").Focus(); Settle(); Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal("endgueltig", w.CodeTreeAsk("ce"));
            Assert.Contains("„a.txt“", w.CodeTreeMessage("ce")); Assert.Contains("„b.txt“", w.CodeTreeMessage("ce"));
            Find<Button>(w, "ce-tree-nuke-no")!.Press(); Settle();
            Assert.Null(w.CodeTreeAsk("ce"));
            ClickAt(w, Node(w, "ce", "main.py"));
            Node(w, "ce", "main.py").Focus(); Settle(); Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal("endgueltig", w.CodeTreeAsk("ce"));
            Assert.Contains("main.py", w.CodeTreeMessage("ce"));
            Find<Button>(w, "ce-tree-nuke-yes")!.Press(); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "main.py")), w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")), "a.txt wurde ohne Bestätigung endgültig gelöscht");
            Assert.True(File.Exists(Path.Combine(proj, "b.txt")), "b.txt wurde ohne Bestätigung endgültig gelöscht");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K1 S1-B: „Verschieben nach …“ für a+b offen, dann main.py einzeln endgültig – nur main.py weg")]
    public void S1_B_move_question_does_not_leak()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeFiles.RecycleBinCheck = _ => false;
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Menu(w, "ce-explorer", "ce-tree-move");
            Assert.Equal("verschieben", w.CodeTreeAsk("ce"));
            ClickAt(w, Node(w, "ce", "main.py"));
            Node(w, "ce", "main.py").Focus(); Settle(); Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal("endgueltig", w.CodeTreeAsk("ce"));
            Find<Button>(w, "ce-tree-nuke-yes")!.Press(); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "main.py")), w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "b.txt")), "a/b wurden ohne Bestätigung endgültig gelöscht");
            // mehrere: die Frage nennt alle, „Ja“ löscht genau diese
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Node(w, "ce", "b.txt").Focus(); Settle(); Key(w, Avalonia.Input.Key.Delete);
            Find<Button>(w, "ce-tree-nuke-yes")!.Press(); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "a.txt")) || File.Exists(Path.Combine(proj, "b.txt")), w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "src", "hilfe.py")));
        }
        finally { w.Close(); }
    }

    static async Task<System.Text.Json.Nodes.JsonObject> Call(TrendoMcp m, string tool, System.Text.Json.Nodes.JsonObject? args = null)
    {
        var t = m.HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = tool, ["arguments"] = args ?? [] } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Settle();
        return (await t)!["result"]!.AsObject();
    }
    static bool Failed(System.Text.Json.Nodes.JsonObject r) => (bool)r["isError"]!;
    static System.Text.Json.Nodes.JsonObject Ziel(string z) => new() { ["ziel"] = z };

    [AvaloniaFact(DisplayName = "T-0810 K1 M1: Zustimmung nennt die tatsächliche Menge – Löschen von 2 markierten, „Ersetzen“ mit „Für alle übernehmen“ nennt alle gleichnamigen")]
    public async Task M1_consent_names_amount()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        foreach (var n in new[] { "a.txt", "b.txt", "main.py" }) File.WriteAllText(Path.Combine(proj, "src", n), "ALT");
        try
        {
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.Show(key); Settle();
            var asks = new List<string>(); var yes = false;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var m = w.ClaudeBridgeForTest(Directory.CreateDirectory(Path.Combine(root, "bruecke")).FullName, key);
            await Call(m, "seite_lesen");
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select"))));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "a.txt, b.txt" })));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select-ok"))));
            Assert.True(Failed(await Call(m, "klicken", Ziel("ca-tree-delete"))));
            Assert.Contains("2 Einträge im Projekt löschen", asks[^1]); Assert.Contains("„a.txt“", asks[^1]); Assert.Contains("„b.txt“", asks[^1]);
            Assert.DoesNotContain("eine Datei", asks[^1]);
            // Ablegen von drei gleichnamigen: die Person hakt „Für alle übernehmen“ an, Claude soll „Ersetzen“ drücken
            DropOn(w, Node(w, "ca", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt"), Path.Combine(proj, "main.py")));
            WaitAsk(w, "ca", "konflikt");
            ClickAt(w, Find<CheckBox>(w, "ca-tree-conflict-all")!);
            Assert.True(Failed(await Call(m, "klicken", Ziel("ca-tree-conflict-replace"))));
            Assert.Contains("3 gleichnamige Einträge im Projekt ersetzen", asks[^1]); Assert.Contains("„main.py“", asks[^1]);
            Assert.Equal("ALT", File.ReadAllText(Path.Combine(proj, "src", "b.txt")));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K1 H1: Projektwechsel während des Kopierens – Auftrag abgebrochen, keine halbe Kopie, Meldung nennt das alte Projekt; Schließen ebenso")]
    public void H1_switch_and_close_cancel_job()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root); var other = Project(root, "anderes");
        var pak = Directory.CreateDirectory(Path.Combine(proj, "pak")).FullName;
        for (var i = 0; i < 8; i++) File.WriteAllText(Path.Combine(pak, $"p{i}.txt"), "p");
        using var gate = new SemaphoreSlim(0);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeProgressDelay = TimeSpan.Zero;
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            DropOn(w, Node(w, "ce", "src"), Inner(pak), RawInputModifiers.Control);
            Assert.True(w.CodeTreeBusy("ce"));
            gate.Release(2);
            for (var i = 0; i < 300 && !w.CodeTreeProgressText("ce").Contains("Kopiere 2 von", StringComparison.Ordinal); i++) { Thread.Sleep(10); Settle(); }
            _ = Task.Delay(300).ContinueWith(_ => gate.Release(100)); // der Hintergrund-Faden kommt erst nach dem Abbrechen wieder an die Prüfung
            w.CodeOpenFolder(other); w.Show("code"); Settle();
            Assert.False(w.CodeTreeBusy("ce"));
            Assert.False(Directory.Exists(Path.Combine(proj, "src", "pak")), "halbe Kopie im alten Projekt");
            Assert.Empty(Reste(proj));
            Assert.Contains("im Projekt „projekt“ wurde abgebrochen, weil ein anderes Projekt geöffnet wurde", w.CodeTreeMessage("ce"));
            for (var i = 0; i < 20; i++) { Thread.Sleep(10); Settle(); } // die Fortsetzung des alten Auftrags läuft – sie darf am neuen Projekt nichts ändern
            Assert.Contains("im Projekt „projekt“", w.CodeTreeMessage("ce"));
            Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(other, "src")).Where(f => !f.EndsWith("hilfe.py", StringComparison.Ordinal)));
            Assert.Null(w.CodeTreeLastError);
            // Schließen während eines Auftrags: abgebrochen, keine Reste
            using var gate2 = new SemaphoreSlim(0);
            w.CodeTreeCopyPace = _ => gate2.Wait(TimeSpan.FromSeconds(20));
            var pak2 = Directory.CreateDirectory(Path.Combine(other, "pak2")).FullName;
            for (var i = 0; i < 5; i++) File.WriteAllText(Path.Combine(pak2, $"q{i}.txt"), "q");
            w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(pak2), RawInputModifiers.Control);
            Assert.True(w.CodeTreeBusy("ce"));
            gate2.Release(1);
            _ = Task.Delay(300).ContinueWith(_ => gate2.Release(100));
            w.Close(); Settle();
            Assert.False(Directory.Exists(Path.Combine(other, "src", "pak2"))); Assert.Empty(Reste(other));
        }
        finally { w.CodeTreeCopyPace = null; gate.Release(100); if (w.IsVisible) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K1 H2: Fehler nach der Fehlerbehandlung eines Hintergrund-Auftrags geht nicht still verloren – Meldung, Protokoll, Auftrag beendet")]
    public void H2_error_after_finish_is_shown()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeFinishProbe = () => throw new InvalidOperationException("Probe beim Abschließen");
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt")));
            w.CodeTreeFinishProbe = null;
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")));
            Assert.Equal("Probe beim Abschließen", w.CodeTreeLastError?.Message);
            Assert.Contains("Beim Abschließen ist etwas schiefgegangen (Probe beim Abschließen)", w.CodeTreeMessage("ce"));
            Assert.Contains("Was tun", w.CodeTreeMessage("ce"));
            Assert.False(w.CodeTreeBusy("ce"));
        }
        finally { w.CodeTreeFinishProbe = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K1 H3: Speichern einer Datei, die gerade verschoben wird, wird abgewiesen – sie entsteht nicht am alten Platz neu")]
    public void H3_save_blocked_while_moving()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        using var gate = new SemaphoreSlim(0);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "b.txt")); // öffnet b.txt
            w.CodeTreeProgressDelay = TimeSpan.Zero;
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt")));
            Assert.True(w.CodeTreeBusy("ce"));
            w.CodeEditorForTests!.Document.Text = "neu"; Settle();
            w.CodeSave();
            Assert.Contains("wird gerade verschoben", w.CodeOutput);
            Assert.Equal("B\n", File.ReadAllText(Path.Combine(proj, "b.txt")));
            gate.Release(100); WaitIdle(w, "ce");
            // b.txt hat jetzt ungespeicherte Änderungen – der Auftrag verschiebt es nicht mehr (Prüfung vor jedem Eintrag), nichts geht verloren
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")));
            Assert.Equal("B\n", File.ReadAllText(Path.Combine(proj, "b.txt"))); Assert.False(File.Exists(Path.Combine(proj, "src", "b.txt")));
            Assert.Contains("ungespeicherte", w.CodeTreeMessage("ce"));
            Assert.Equal("neu", w.CodeEditorForTests!.Document.Text);
        }
        finally { w.CodeTreeCopyPace = null; gate.Release(100); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K1 H4: Ziehen vom Code-Editor in den Baum von „Code mit KI“ – der Quell-Baum meldet nicht „ein anderes Programm hat verschoben“")]
    public void H4_drop_in_other_tree_is_not_other_program()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root); var zweit = Project(root, "zweit");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, zweit); w.Show(key); Settle();
            w.CodeTreeDragBegins(); // Ziehen beginnt im Code-Editor („ce“)
            var a = Path.Combine(proj, "a.txt");
            DropOn(w, Node(w, "ca", "src"), Inner(a)); // abgelegt im anderen Trendo-Baum (anderes Projekt = kopieren)
            Assert.True(File.Exists(Path.Combine(zweit, "src", "a.txt")), w.CodeTreeMessage("ca"));
            w.Show("code"); Settle();
            var before = w.CodeTreeMessage("ce");
            w.CodeTreeAfterDrag("ce", [a], DragDropEffects.Move);
            Assert.DoesNotContain("anderes Programm", w.CodeTreeMessage("ce"));
            Assert.Equal(before, w.CodeTreeMessage("ce"));
            // ohne Ablegen in einem Trendo-Baum bleibt die ehrliche Meldung
            w.CodeTreeDragBegins();
            w.CodeTreeAfterDrag("ce", [a], DragDropEffects.Copy);
            Assert.Contains("in ein anderes Programm kopiert", w.CodeTreeMessage("ce"));
        }
        finally { w.Close(); }
    }
}
