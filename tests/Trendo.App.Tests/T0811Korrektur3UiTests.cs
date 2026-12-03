using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0811 Korrektur 3 (Prüfrunde 3): Eine Baum-Aktion, die nicht die Person im Baum ausgelöst hat, verschiebt den Tastaturfokus nie – auch nicht im üblichen
/// Claude-Ablauf über die Brücke (Eintrag klicken, Menü, Feld setzen, OK). Der Fokus der Person kommt am Element zurück (auch im Texteditor ohne Namen, H1);
/// zum Baum gehört nur, was im Baum-Container liegt (H2/H3). Echte Brücke (TrendoMcp), echte Dateien; Papierkorb = Testordner.</summary>
[Collection("Claude")]
public class T0811Korrektur3_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static List<Button> Nodes(MainWindow w, string prefix) => [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true)];
    static Button Node(MainWindow w, string prefix, string rel) =>
        Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel) ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt");
    static void ClickAt(MainWindow w, Control c, RawInputModifiers m = RawInputModifiers.None)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle();
    }
    static void Key(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }
    static Control? Focused(MainWindow w) => w.FocusManager?.GetFocusedElement() as Control;
    static string Describe(Control? c) => c is null ? "nichts" : $"{c.GetType().Name} „{c.Name}“";
    static void Menu(MainWindow w, string name)
    {
        var host = w.GetLogicalDescendants().OfType<Control>().First(c => c.ContextMenu?.Items.OfType<MenuItem>().Any(m => m.Name == name) == true);
        host.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == name).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
    }
    static async Task<JsonObject> Call(TrendoMcp m, string tool, JsonObject? args = null)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args ?? [] } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Settle();
        return (await t)!["result"]!.AsObject();
    }
    static string Text(JsonObject r) => (string)r["content"]![0]!["text"]!;
    static async Task Ok(TrendoMcp m, string tool, JsonObject args) { var r = await Call(m, tool, args); Assert.False((bool)r["isError"]!, tool + ": " + Text(r)); }
    static JsonObject Ziel(string z) => new() { ["ziel"] = z };
    static JsonObject Feld(string z, string v) => new() { ["ziel"] = z, ["wert"] = v };
    static void WaitIdle(MainWindow w, string prefix) { for (var i = 0; i < 2000 && w.CodeTreeBusy(prefix); i++) { Thread.Sleep(10); Settle(); } }
    static string Project(string root, string name = "projekt")
    {
        var proj = Path.Combine(root, name); Directory.CreateDirectory(Path.Combine(proj, "src", "tools"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
        File.WriteAllText(Path.Combine(proj, "a.txt"), "A\n");
        File.WriteAllText(Path.Combine(proj, "b.txt"), "B\n");
        File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        File.WriteAllText(Path.Combine(proj, "src", "tools", "t.py"), "t = 1\n");
        return proj;
    }
    static string[] Files(string proj) => [.. Directory.EnumerateFiles(proj, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(proj, f).Replace('\\', '/')).Where(f => !f.StartsWith(".trendo", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

    /// <summary>Person tippt in „ce-new-name“; danach bedient Claude den Baum über die Brücke. Danach liegt der Fokus wieder in „ce-new-name“, Entf löscht nichts.</summary>
    static async Task ClaudeFlowKeepsFocus(string what, Func<MainWindow, TrendoMcp, Task> flow, Func<string, bool> done)
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.ClaudeConsentOverride = _ => Task.FromResult(true); // die Person stimmt Umbenennen/Anlegen/Verschieben zu
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, "code");
            var fremd = Find<TextBox>(w, "ce-new-name") ?? throw new InvalidOperationException("Feld ce-new-name fehlt");
            fremd.Focus(); Settle();
            Assert.True(Focused(w) is TextBox { Name: "ce-new-name" });
            await flow(w, m);
            Assert.True(done(proj), what + " nicht ausgeführt: " + w.CodeTreeMessage("ce"));
            Assert.True(Focused(w) is TextBox { Name: "ce-new-name" }, what + ": Fokus liegt auf " + Describe(Focused(w)) + " statt im Feld der Person");
            var vorher = Files(proj);
            Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal(vorher, Files(proj));
            Assert.True(Focused(w) is TextBox { Name: "ce-new-name" }, what + ": nach Entf liegt der Fokus auf " + Describe(Focused(w)));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K3 M: Claude benennt über die Brücke um (Eintrag, Menü, Feld, OK) – der Fokus bleibt im Feld der Person, Entf löscht nichts")]
    public Task Claude_rename_keeps_user_focus() => ClaudeFlowKeepsFocus("Umbenennen", async (w, m) =>
    {
        await Ok(m, "klicken", Ziel(Node(w, "ce", "b.txt").Name!));
        await Ok(m, "klicken", Ziel("ce-tree-rename"));
        Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
        await Ok(m, "feld_setzen", Feld("ce-tree-name", "bb.txt"));
        await Ok(m, "klicken", Ziel("ce-tree-name-ok"));
    }, proj => File.Exists(Path.Combine(proj, "bb.txt")) && !File.Exists(Path.Combine(proj, "b.txt")));

    [AvaloniaFact(DisplayName = "T-0811 K3 M: Claude legt über die Brücke eine neue Datei an – der Fokus bleibt im Feld der Person, Entf löscht nichts")]
    public Task Claude_new_file_keeps_user_focus() => ClaudeFlowKeepsFocus("Neue Datei", async (w, m) =>
    {
        await Ok(m, "klicken", Ziel(Node(w, "ce", "a.txt").Name!));
        await Ok(m, "klicken", Ziel("ce-tree-new-file"));
        Assert.Equal("datei", w.CodeTreeAsk("ce"));
        await Ok(m, "feld_setzen", Feld("ce-tree-name", "neu.txt"));
        await Ok(m, "klicken", Ziel("ce-tree-name-ok"));
    }, proj => File.Exists(Path.Combine(proj, "neu.txt")));

    [AvaloniaFact(DisplayName = "T-0811 K3 M: Claude verschiebt über die Brücke („Verschieben nach …“) – der Fokus bleibt im Feld der Person, Entf löscht nichts")]
    public Task Claude_move_keeps_user_focus() => ClaudeFlowKeepsFocus("Verschieben", async (w, m) =>
    {
        await Ok(m, "klicken", Ziel(Node(w, "ce", "b.txt").Name!));
        await Ok(m, "klicken", Ziel("ce-tree-move"));
        Assert.Equal("verschieben", w.CodeTreeAsk("ce"));
        await Ok(m, "feld_setzen", Feld("ce-tree-name", "src"));
        await Ok(m, "klicken", Ziel("ce-tree-name-ok"));
        WaitIdle(w, "ce");
    }, proj => File.Exists(Path.Combine(proj, "src", "b.txt")) && !File.Exists(Path.Combine(proj, "b.txt")));

    [AvaloniaFact(DisplayName = "T-0811 K3 M Gegenprobe: bedient die Person selbst mit der Tastatur (F2, tippen, Eingabe), kommt der Fokus auf den neuen Namen im Baum")]
    public void Keyboard_rename_still_focuses_tree()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "b.txt"));
            Assert.Same(Node(w, "ce", "b.txt"), Focused(w));
            Key(w, Avalonia.Input.Key.F2);
            Assert.True(Focused(w) is TextBox { Name: "ce-tree-name" }, "Rückfragefeld nicht fokussiert: " + Describe(Focused(w)));
            Find<TextBox>(w, "ce-tree-name")!.Text = "bb.txt"; Settle();
            Key(w, Avalonia.Input.Key.Enter);
            Assert.True(File.Exists(Path.Combine(proj, "bb.txt")), w.CodeTreeMessage("ce"));
            Assert.Same(Node(w, "ce", "bb.txt"), Focused(w));
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Shift);
            Assert.Equal(2, w.CodeTreeSelection("ce").Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K3 H1: Fokus im Texteditor (Eingabefläche ohne Namen) bleibt nach einem Umbenennen per Klick und nach Claudes Umbenennen dort")]
    public async Task Editor_focus_survives_rename()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "main.py")); // öffnet main.py im Editor
            static AvaloniaEdit.Editing.TextArea Area(MainWindow w) =>
                (w.GetLogicalDescendants().OfType<AvaloniaEdit.TextEditor>().FirstOrDefault(e => e.Name == "ce-editor" && e.IsEffectivelyVisible) ?? throw new InvalidOperationException("Editor fehlt")).TextArea;
            Area(w).Focus(); Settle();
            Assert.True(Focused(w) is AvaloniaEdit.Editing.TextArea);
            // 1) Umbenennen per Klick ohne Fokuswechsel (Rückfrage über das Menü)
            ClickAt(w, Node(w, "ce", "a.txt"));
            Menu(w, "ce-tree-rename");
            Area(w).Focus(); Settle();
            Find<TextBox>(w, "ce-tree-name")!.Text = "a2.txt"; Settle();
            Find<Button>(w, "ce-tree-name-ok")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "a2.txt")), w.CodeTreeMessage("ce"));
            Assert.True(Focused(w) is AvaloniaEdit.Editing.TextArea, "Klick: Fokus liegt auf " + Describe(Focused(w)) + " statt im Editor");
            // 2) Claude benennt über die Brücke um
            w.ClaudeConsentOverride = _ => Task.FromResult(true);
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, "code");
            await Ok(m, "klicken", Ziel(Node(w, "ce", "b.txt").Name!));
            await Ok(m, "klicken", Ziel("ce-tree-rename"));
            await Ok(m, "feld_setzen", Feld("ce-tree-name", "bb.txt"));
            await Ok(m, "klicken", Ziel("ce-tree-name-ok"));
            Assert.True(File.Exists(Path.Combine(proj, "bb.txt")), w.CodeTreeMessage("ce"));
            Assert.True(Focused(w) is AvaloniaEdit.Editing.TextArea, "Claude: Fokus liegt auf " + Describe(Focused(w)) + " statt im Editor");
            var vorher = Files(proj);
            Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal(vorher, Files(proj));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K3 H2/H3: ein Element mit Baum-Namen außerhalb des Baum-Containers zählt nicht als Baum – Umbenennen per Klick holt den Fokus nicht in den Baum")]
    public void Name_outside_container_is_not_tree()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "b.txt"));
            Menu(w, "ce-tree-rename");
            Find<TextBox>(w, "ce-tree-name")!.Text = "bb.txt"; Settle();
            // gleicher Namensanfang, aber außerhalb des Baums (z. B. ein gespiegeltes Feld in der Werkzeugleiste)
            var bar = Find<WrapPanel>(w, "ce-toolbar") ?? throw new InvalidOperationException("Werkzeugleiste fehlt");
            var fremd = new TextBox { Name = "ce-tree-spiegel", Width = 80 };
            bar.Children.Add(fremd); Settle();
            fremd.Focus(); Settle();
            Assert.Same(fremd, Focused(w));
            Find<Button>(w, "ce-tree-name-ok")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "bb.txt")), w.CodeTreeMessage("ce"));
            Assert.False(Focused(w) is Button { Tag: not null }, "Fokus in den Baum geholt: " + Describe(Focused(w)));
            var vorher = Files(proj);
            Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal(vorher, Files(proj));
        }
        finally { w.Close(); }
    }
}
