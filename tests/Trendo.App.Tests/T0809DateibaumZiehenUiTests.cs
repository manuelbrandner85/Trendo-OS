using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0809: Dateibaum (Code-Editor, Code mit KI) – Ziehen und Ablegen, Ablegen von außen, Kollision, Rückgängig/Wiederholen, Claude-Zustimmung,
/// Systemstile. Echte Maus- und Ablege-Ereignisse im Headless-Fenster, echte Dateien im Testordner. Ersetzt sind: das Ziehen selbst (das Betriebssystem
/// übernimmt es beim echten Ziehen; hier liefern DragEnter/DragOver/Drop des Fensters denselben Inhalt, den der Baum beim Ziehen mitgibt), der Papierkorb
/// (Testordner „.Papierkorb“; der echte Windows-Papierkorb ist im Kerntest geprüft) und Claude (MCP-Brücke direkt, Zustimmung nachgebildet).</summary>
[Collection("Claude")]
public class T0809DateibaumZiehen_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    /// <summary>T-0826g: Die Konfliktfrage entsteht nach einer Hintergrund-Prüfung (Task.Run); unter Volllast dauert das länger als Settle(). Wartet höchstens 30 s.</summary>
    static void WaitAsk(MainWindow w, string prefix, string ask) { for (var i = 0; i < 3000 && w.CodeTreeAsk(prefix) != ask; i++) { Thread.Sleep(10); Settle(); } Assert.Equal(ask, w.CodeTreeAsk(prefix)); }
    static T Get<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static Button Node(MainWindow w, string prefix, string rel) =>
        w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt; da: " + string.Join(", ", w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true).Select(b => ToolTip.GetTip(b) as string)) + " / Seite " + w.CurrentView);

    /// <summary>Zugeklappten Ordner im Baum aufklappen (echter Klick auf den Knoten).</summary>
    static void Unfold(MainWindow w, string prefix, string rel)
    {
        var b = Node(w, prefix, rel);
        if (((b.Content as TextBlock)?.Text ?? "").Contains('▸')) { b.Press(); Settle(); }
    }

    static ContextMenu RightClick(MainWindow w, Control c)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p); w.MouseDown(p, MouseButton.Right); w.MouseUp(p, MouseButton.Right); Settle();
        var menu = c.GetSelfAndLogicalAncestors().OfType<Control>().Select(a => a.ContextMenu).FirstOrDefault(m => m is not null) ?? throw new InvalidOperationException("kein Rechtsklick-Menü an " + c.Name);
        Assert.True(menu.IsOpen, "Rechtsklick hat das Menü nicht geöffnet");
        return menu;
    }
    static MenuItem Item(ContextMenu m, string name) => m.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == name) ?? throw new InvalidOperationException($"{name} fehlt; da: " + string.Join(", ", m.Items.OfType<MenuItem>().Select(x => x.Name)));
    static void Click(ContextMenu m, string name) { var mi = Item(m, name); Assert.True(mi.IsEnabled, name + " ist gesperrt"); mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); m.Close(); Settle(); }
    static string Keys(MenuItem mi) => (mi.Header as Grid)?.Children.OfType<TextBlock>().FirstOrDefault(t => t.Name == "menu-keys")?.Text ?? "";

    static string Project(string root, string name = "projekt")
    {
        var proj = Path.Combine(root, name); Directory.CreateDirectory(Path.Combine(proj, "src", "tools"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
        File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        File.WriteAllText(Path.Combine(proj, "src", "tools", "t.py"), "t = 1\n");
        return proj;
    }

    /// <summary>Echtes Ziehen beginnen: linke Taste auf dem Knoten, dann ein paar Bildpunkte bewegen – der Baum startet das Ziehen mit seinem Inhalt.</summary>
    static void StartDrag(MainWindow w, Button node)
    {
        node.BringIntoView(); Settle();
        var p = Center(w, node);
        w.MouseMove(p); w.MouseDown(p, MouseButton.Left); Settle();
        w.MouseMove(p + new Point(12, 6), RawInputModifiers.LeftMouseButton); Settle();
        w.MouseUp(p + new Point(12, 6), MouseButton.Left); Settle();
    }

    /// <summary>Ablegen an der Mitte von <paramref name="target"/>: DragEnter → DragOver → (Prüfung) → Drop, echte Ereignisse des Fensters.</summary>
    static void DropOn(MainWindow w, Control target, IDataTransfer dt, RawInputModifiers mods = RawInputModifiers.None, Action? whileOver = null, bool drop = true, Control? at = null)
    {
        target.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, at ?? target);
        var hit = w.InputHitTest(p) as Visual;
        Assert.True(hit is not null && (hit == target || hit.GetVisualAncestors().Contains(target)), $"{target.Name}: an der Ablegestelle liegt {hit?.GetType().Name} {(hit as Control)?.Name}");
        w.DragDrop(p, RawDragEventType.DragEnter, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle();
        w.DragDrop(p, RawDragEventType.DragOver, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle();
        whileOver?.Invoke();
        if (drop) { w.DragDrop(p, RawDragEventType.Drop, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle(); }
        else { w.DragDrop(p, RawDragEventType.DragLeave, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle(); }
    }
    static DataTransfer Inner(params string[] paths) { var dt = new DataTransfer(); dt.Add(DataTransferItem.CreateText(MainWindow.CodeTreeDragText(paths))); return dt; }
    static DataTransfer Outer(params string[] paths) { var dt = new DataTransfer(); foreach (var f in paths) dt.Add(DataTransferItem.CreateFile(BueroAusbau_Ui.LocalFile(f))); return dt; }
    static Color BorderOf(Button b) => Assert.IsAssignableFrom<ISolidColorBrush>(b.BorderBrush).Color;

    [AvaloniaFact(DisplayName = "T-0809 Punkt 1: Code-Editor – Knoten mit der Maus ziehen, auf Ordner ablegen = verschieben (Markierung Dunkel-Gold), mit Strg = kopieren; Ordner in eigenen Unterordner: rote Markierung, Hinweis mit „Was tun“, nichts passiert")]
    public void Drag_move_copy_and_forbidden()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Unfold(w, "ce", "src"); Unfold(w, "ce", Path.Combine("src", "tools"));
            // Ziehen beginnt mit echter Maus (Taste unten, Bewegung) – der Baum gibt den Pfad mit
            StartDrag(w, Node(w, "ce", "main.py"));
            Assert.Equal(("ce", Path.Combine(proj, "main.py")), w.CodeTreeDragStarted);
            w.Show("code"); Settle();
            // Ablegen auf „src“: Markierung am Zielordner in Dunkel-Gold, dann verschoben
            var srcNode = Node(w, "ce", "src"); var srcName = srcNode.Name!;
            DropOn(w, srcNode, Inner(Path.Combine(proj, "main.py")), whileOver: () =>
            {
                Assert.Equal((srcName, true), w.CodeTreeDropMark("ce"));
                Assert.Equal(Color.Parse("#F5B83D"), BorderOf(srcNode));
                Assert.Equal("", w.CodeTreeDropHintText("ce"));
            });
            Assert.Null(w.CodeTreeDropMark("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "src", "main.py")), w.CodeTreeMessage("ce")); Assert.False(File.Exists(Path.Combine(proj, "main.py")));
            Assert.Contains("verschoben nach „src“", w.CodeTreeMessage("ce"));
            // Ablegen auf eine Datei = in ihren Ordner; mit Strg kopieren (Original bleibt)
            DropOn(w, Node(w, "ce", Path.Combine("src", "tools", "t.py")), Inner(Path.Combine(proj, "src", "hilfe.py")), RawInputModifiers.Control);
            Assert.True(File.Exists(Path.Combine(proj, "src", "tools", "hilfe.py")), w.CodeTreeMessage("ce")); Assert.True(File.Exists(Path.Combine(proj, "src", "hilfe.py")));
            Assert.Contains("kopiert", w.CodeTreeMessage("ce"));
            // Ordner auf eigenen Unterordner: verboten, rot markiert, verständlicher Hinweis
            var tools = Node(w, "ce", Path.Combine("src", "tools"));
            DropOn(w, tools, Inner(Path.Combine(proj, "src")), whileOver: () =>
            {
                Assert.Equal((tools.Name!, false), w.CodeTreeDropMark("ce"));
                Assert.Contains("in sich selbst", w.CodeTreeDropHintText("ce")); Assert.Contains("Was tun:", w.CodeTreeDropHintText("ce"));
                Assert.Equal(Color.Parse("#FCA5A5"), BorderOf(tools));
            });
            Assert.True(Directory.Exists(Path.Combine(proj, "src", "tools"))); Assert.False(Directory.Exists(Path.Combine(proj, "src", "tools", "src")));
            Assert.Contains("in sich selbst", w.CodeTreeMessage("ce")); Assert.Contains("Was tun:", Get<TextBlock>(w, "ce-tree-msg").Text);
            // Ablegen neben die Knoten (Kopfzeile des Baums, kein Knoten) = oberste Ebene des Projekts
            var head = w.Find<Border>("ce-explorer").GetLogicalDescendants().OfType<TextBlock>().First(t => t.Text == "PROJEKT");
            DropOn(w, w.Find<Border>("ce-explorer"), at: head, dt: Inner(Path.Combine(proj, "src", "main.py")), whileOver: () => Assert.Equal(("ce-explorer", true), w.CodeTreeDropMark("ce")));
            Assert.True(File.Exists(Path.Combine(proj, "main.py")), w.CodeTreeMessage("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Punkt 1: Kollision beim Ablegen – nie still überschreiben: „Beide behalten“ = „main (2).py“, „Ersetzen“ = Altes in den Papierkorb, „Abbrechen“ = nichts")]
    public void Conflict_choices()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        File.WriteAllText(Path.Combine(proj, "src", "main.py"), "ALT\n");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "main.py")), RawInputModifiers.Control);
            WaitAsk(w, "ce", "konflikt"); Assert.Contains("gibt es in „src“ schon", w.CodeTreeMessage("ce"));
            Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py")));
            Get<Button>(w, "ce-tree-conflict-both").Press(); Settle();
            Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(proj, "src", "main (2).py"))); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py")));
            // Abbrechen: nichts passiert
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "main.py")));
            Get<Button>(w, "ce-tree-conflict-cancel").Press(); Settle();
            Assert.Null(w.CodeTreeAsk("ce")); Assert.Contains("Abgebrochen", w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "main.py"))); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py")));
            // Ersetzen: das Alte kommt in den Papierkorb (Testordner), das Neue nimmt den Platz ein
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "main.py")));
            Get<Button>(w, "ce-tree-conflict-replace").Press(); Settle();
            Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(proj, "src", "main.py"))); Assert.False(File.Exists(Path.Combine(proj, "main.py")));
            Assert.Contains("Papierkorb", w.CodeTreeMessage("ce"));
            Assert.Contains(Directory.GetFiles(Path.Combine(root, ".Papierkorb")), f => File.ReadAllText(f) == "ALT\n");
            // Rückgängig (Strg+Z mit Fokus im Baum): verschoben zurück, das Alte zurück aus dem Papierkorb
            Node(w, "ce", "src").Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.True(File.ReadAllText(Path.Combine(proj, "src", "main.py")) == "ALT\n", w.CodeTreeMessage("ce")); Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(proj, "main.py")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Punkt 2: Dateien aus dem Explorer in den Baum ziehen = in den Zielordner kopieren (Original bleibt), gleiche Kollisionsregel; Code mit KI genauso")]
    public void Drop_from_explorer()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        var ext = Path.Combine(root, "explorer"); Directory.CreateDirectory(ext);
        var a = Path.Combine(ext, "notiz.txt"); File.WriteAllText(a, "von außen");
        var b = Path.Combine(ext, "bild.png"); File.WriteAllBytes(b, [0x89, 0x50, 0x4E, 0x47]);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Outer(a, b), whileOver: () => Assert.Equal(true, w.CodeTreeDropMark("ce")?.Ok));
            Assert.True(File.Exists(Path.Combine(proj, "src", "notiz.txt")), w.CodeTreeMessage("ce")); Assert.Equal("von außen", File.ReadAllText(Path.Combine(proj, "src", "notiz.txt")));
            Assert.True(File.Exists(Path.Combine(proj, "src", "bild.png"))); Assert.True(File.Exists(a)); Assert.True(File.Exists(b));
            Assert.Contains("2 Elemente kopiert nach „src“", w.CodeTreeMessage("ce"));
            // noch einmal: Kollision fragt
            DropOn(w, Node(w, "ce", "src"), Outer(a));
            WaitAsk(w, "ce", "konflikt");
            Get<Button>(w, "ce-tree-conflict-both").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "src", "notiz (2).txt")));
            // Rückgängig legt die Kopie in den Papierkorb, das Original von außen bleibt
            Node(w, "ce", "src").Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "src", "notiz (2).txt")), w.CodeTreeMessage("ce")); Assert.True(File.Exists(a));

            // Code mit KI: derselbe Weg
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.Show(key); Settle();
            Unfold(w, "ca", "src");
            DropOn(w, Node(w, "ca", Path.Combine("src", "tools")), Outer(a));
            Assert.True(File.Exists(Path.Combine(proj, "src", "tools", "notiz.txt")), w.CodeTreeMessage("ca"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Punkt 3: Rückgängig/Wiederholen – Kontextmenü „Rückgängig: …“ mit Namen, Strg+Z/Strg+Y im Baum (nicht im Editor-Dokument); Neue Datei, Umbenennen, Verschieben, Löschen (aus dem Papierkorb zurück); außerhalb geändert = verständliche Meldung")]
    public void Undo_redo_menu_and_keys()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Unfold(w, "ce", "src");
            var m = RightClick(w, Node(w, "ce", "main.py"));
            Assert.False(Item(m, "ce-tree-undo").IsEnabled); Assert.Equal("Strg+Z", Keys(Item(m, "ce-tree-undo"))); Assert.Equal("Strg+Y", Keys(Item(m, "ce-tree-redo")));
            Click(m, "ce-tree-new-file");
            Get<TextBox>(w, "ce-tree-name").Text = "neu.py"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "neu.py")));
            m = RightClick(w, Node(w, "ce", "main.py")); Click(m, "ce-tree-rename");
            Get<TextBox>(w, "ce-tree-name").Text = "start.py"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            m = RightClick(w, Node(w, "ce", "start.py"));
            Assert.Equal("Rückgängig: Umbenennen von „main.py“ in „start.py“", MainWindow.MenuLabel(Item(m, "ce-tree-undo")));
            Click(m, "ce-tree-undo");
            Assert.True(File.Exists(Path.Combine(proj, "main.py")), w.CodeTreeMessage("ce")); Assert.False(File.Exists(Path.Combine(proj, "start.py")));
            Assert.Contains("Rückgängig: Umbenennen", w.CodeTreeMessage("ce"));
            m = RightClick(w, Node(w, "ce", "main.py"));
            Assert.Equal("Wiederholen: Umbenennen von „main.py“ in „start.py“", MainWindow.MenuLabel(Item(m, "ce-tree-redo")));
            m.Close(); Settle();
            // Strg+Y mit Fokus im Baum
            Node(w, "ce", "main.py").Focus(); Settle();
            w.KeyPress(Key.Y, RawInputModifiers.Control, PhysicalKey.Y, "y"); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "start.py")), w.CodeTreeMessage("ce"));
            // Verschieben per Ablegen, dann Strg+Z – der offene Reiter folgt
            w.CodeOpenFile(Path.Combine(proj, "start.py")); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "start.py")));
            Assert.True(File.Exists(Path.Combine(proj, "src", "start.py"))); Assert.Contains(Path.Combine(proj, "src", "start.py"), w.CodeOpenFiles);
            Node(w, "ce", "src").Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "start.py")), w.CodeTreeMessage("ce")); Assert.Contains(Path.Combine(proj, "start.py"), w.CodeOpenFiles);
            // Strg+Z im Editor-Dokument bleibt beim Dokument (der Baum nimmt nichts zurück)
            var label = w.CodeTreeUndoLabel(proj);
            var ed = w.CodeEditorForTests!; ed.Document.Insert(0, "# x\n"); ed.Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.Equal(label, w.CodeTreeUndoLabel(proj)); Assert.True(File.Exists(Path.Combine(proj, "start.py")));
            w.CodeSave(); w.Show("code"); Settle();
            // Löschen (Papierkorb) und zurückholen
            Node(w, "ce", Path.Combine("src", "hilfe.py")).Focus(); Settle();
            w.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "src", "hilfe.py")));
            m = RightClick(w, Node(w, "ce", "src"));
            Assert.Equal("Rückgängig: Löschen von „hilfe.py“", MainWindow.MenuLabel(Item(m, "ce-tree-undo")));
            Click(m, "ce-tree-undo");
            Assert.Equal("x = 1\n", File.ReadAllText(Path.Combine(proj, "src", "hilfe.py")));
            // außerhalb geändert: nicht blind, verständliche Meldung
            DropOn(w, Node(w, "ce", Path.Combine("src", "tools")), Inner(Path.Combine(proj, "src", "hilfe.py")));
            File.WriteAllText(Path.Combine(proj, "src", "tools", "hilfe.py"), "von außen geändert, länger\n");
            Node(w, "ce", "src").Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.Contains("inzwischen verändert", w.CodeTreeMessage("ce")); Assert.Contains("Was tun:", w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "src", "tools", "hilfe.py"))); Assert.False(File.Exists(Path.Combine(proj, "src", "hilfe.py")));
            // Neue Datei rückgängig (unverändert, leer): weg
            while (w.CodeTreeUndoLabel(proj) is { } l && !l.StartsWith("Neue Datei", StringComparison.Ordinal)) { Node(w, "ce", "src").Focus(); Settle(); w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle(); }
            Node(w, "ce", "src").Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "neu.py")), w.CodeTreeMessage("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Punkt 3: Rückgängig ohne Papierkorb fragt erst („Ja, endgültig löschen“), Abbrechen lässt alles; ungespeicherte Änderungen halten Verschieben an")]
    public void Undo_without_bin_asks_and_unsaved()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "main.py")), RawInputModifiers.Control); // Kopie
            Assert.True(File.Exists(Path.Combine(proj, "src", "main.py")));
            w.CodeTreeFiles.RecycleBinCheck = _ => false;
            var m = RightClick(w, Node(w, "ce", "src")); Click(m, "ce-tree-undo");
            Assert.Equal("undo-endgueltig", w.CodeTreeAsk("ce")); Assert.Contains("endgültig", w.CodeTreeMessage("ce")); Assert.Contains("Was tun:", w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "src", "main.py")));
            Get<Button>(w, "ce-tree-undo-nuke-no").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "src", "main.py"))); Assert.Contains("nichts geändert", w.CodeTreeMessage("ce"));
            m = RightClick(w, Node(w, "ce", "src")); Click(m, "ce-tree-undo");
            Get<Button>(w, "ce-tree-undo-nuke-yes").Press(); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "src", "main.py")), w.CodeTreeMessage("ce")); Assert.True(File.Exists(Path.Combine(proj, "main.py")));
            w.CodeTreeFiles.RecycleBinCheck = null;
            // ungespeicherte Änderung: Verschieben wird abgelehnt, die Datei bleibt
            w.CodeOpenFile(Path.Combine(proj, "main.py")); w.Show("code"); Settle();
            w.CodeEditorForTests!.Document.Text = "geändert"; Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "main.py")));
            Assert.Contains("ungespeicherte", w.CodeTreeMessage("ce")); Assert.True(File.Exists(Path.Combine(proj, "main.py")));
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
    static string Text(System.Text.Json.Nodes.JsonObject r) => (string)r["content"]![0]!["text"]!;
    static bool Failed(System.Text.Json.Nodes.JsonObject r) => (bool)r["isError"]!;
    static System.Text.Json.Nodes.JsonObject Ziel(string z) => new() { ["ziel"] = z };

    [AvaloniaFact(DisplayName = "T-0809 Punkt 4: Claude über die Brücke – „Verschieben nach …“ als benannter Weg; Bestätigen, Rückgängig, Wiederholen und Ersetzen nur mit Zustimmung, ohne Ja bleibt alles")]
    public async Task Claude_move_undo_need_consent()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.Show(key); Settle();
            var asks = new List<string>(); var yes = false;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, key);
            var page = Text(await Call(m, "seite_lesen"));
            foreach (var n in new[] { "ca-tree-move", "ca-tree-copy-to", "ca-tree-undo", "ca-tree-redo" }) Assert.Contains(n, page);
            Assert.False(Failed(await Call(m, "klicken", Ziel(Node(w, "ca", "main.py").Name!))));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-move")))); // öffnet nur die Rückfrage
            Assert.Equal("verschieben", w.CodeTreeAsk("ca")); Assert.Empty(asks);
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "src/tools" })));
            var r = await Call(m, "klicken", Ziel("ca-tree-name-ok"));
            Assert.True(Failed(r), "Verschieben lief ohne Zustimmung: " + Text(r)); Assert.Single(asks);
            Assert.True(File.Exists(Path.Combine(proj, "main.py")));
            yes = true; r = await Call(m, "klicken", Ziel("ca-tree-name-ok"));
            Assert.False(Failed(r), Text(r)); Assert.True(File.Exists(Path.Combine(proj, "src", "tools", "main.py")), w.CodeTreeMessage("ca"));
            Assert.Contains("verschoben", Text(r));
            // Rückgängig ohne Ja: abgelehnt
            yes = false; r = await Call(m, "klicken", Ziel("ca-tree-undo"));
            Assert.True(Failed(r)); Assert.True(File.Exists(Path.Combine(proj, "src", "tools", "main.py")));
            Assert.Contains(asks, a => a.Contains("zurücknehmen", StringComparison.Ordinal));
            yes = true; r = await Call(m, "klicken", Ziel("ca-tree-undo"));
            Assert.False(Failed(r), Text(r)); Assert.True(File.Exists(Path.Combine(proj, "main.py")));
            yes = false; Assert.True(Failed(await Call(m, "klicken", Ziel("ca-tree-redo")))); Assert.True(File.Exists(Path.Combine(proj, "main.py")));
            // Kollision: „Ersetzen“ nur mit Zustimmung
            File.WriteAllText(Path.Combine(proj, "src", "main.py"), "ALT\n");
            Assert.False(Failed(await Call(m, "klicken", Ziel(Node(w, "ca", "main.py").Name!))));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-copy-to"))));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "src" })));
            yes = true; Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-name-ok"))));
            WaitAsk(w, "ca", "konflikt");
            yes = false; Assert.True(Failed(await Call(m, "klicken", Ziel("ca-tree-conflict-replace"))));
            Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py")));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-conflict-cancel")))); // Abbrechen braucht keine Zustimmung
            Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py"))); Assert.Null(w.CodeTreeAsk("ca"));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    [AvaloniaFact(DisplayName = "T-0809 Punkt 5: Windows, Mac, GNOME – gleiche Funktion: Ziehen verschiebt, Kopieren mit Strg (Mac auch ⌥), Rückgängig mit Strg+Z bzw. ⌘Z; Beschriftung und Kürzel wie im System („Widerrufen“ ⌘Z, Wiederholen Strg+Y / ⇧⌘Z / Strg+Umschalt+Z)")]
    public void Styles_same_function()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            foreach (var (style, undo, undoKey, redoKey, copyMod, cmdMod) in new[]
            {
                ("windows", "Rückgängig", "Strg+Z", "Strg+Y", RawInputModifiers.Control, RawInputModifiers.Control),
                ("mac", "Widerrufen", "⌘Z", "⇧⌘Z", RawInputModifiers.Alt, RawInputModifiers.Meta),
                ("linux", "Rückgängig", "Strg+Z", "Strg+Umschalt+Z", RawInputModifiers.Control, RawInputModifiers.Control),
            })
            {
                w = Switch(w, style); Assert.Equal(style, MainWindow.StyleNow);
                var proj = Project(root, "p-" + style);
                w.CodeOpenFolder(proj); w.Show("code"); Settle();
                Unfold(w, "ce", "src");
                DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "main.py")));
                Assert.True(File.Exists(Path.Combine(proj, "src", "main.py")), style + ": " + w.CodeTreeMessage("ce"));
                DropOn(w, Node(w, "ce", Path.Combine("src", "tools")), Inner(Path.Combine(proj, "src", "hilfe.py")), copyMod);
                Assert.True(File.Exists(Path.Combine(proj, "src", "hilfe.py")), style + ": Original weg"); Assert.True(File.Exists(Path.Combine(proj, "src", "tools", "hilfe.py")));
                var m = RightClick(w, Node(w, "ce", "src"));
                Assert.StartsWith(undo + ": Kopieren von „hilfe.py“", MainWindow.MenuLabel(Item(m, "ce-tree-undo")));
                Assert.Equal(undoKey, Keys(Item(m, "ce-tree-undo"))); Assert.Equal(redoKey, Keys(Item(m, "ce-tree-redo")));
                m.Close(); Settle();
                Node(w, "ce", "src").Focus(); Settle();
                w.KeyPress(Key.Z, cmdMod, PhysicalKey.Z, "z"); Settle();
                Assert.False(File.Exists(Path.Combine(proj, "src", "tools", "hilfe.py")), style + ": " + w.CodeTreeMessage("ce"));
                Node(w, "ce", "src").Focus(); Settle();
                w.KeyPress(Key.Z, cmdMod, PhysicalKey.Z, "z"); Settle();
                Assert.True(File.Exists(Path.Combine(proj, "main.py")), style + ": " + w.CodeTreeMessage("ce"));
            }
        }
        finally { try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.Close(); }
    }

    // ---------- Gegenprüfung (Korrekturrunde) ----------

    [AvaloniaFact(DisplayName = "T-0809 Gegenprüfung S2: Strg+Z bei offener Kollisionsfrage – erst wie „Abbrechen“, das schon Verschobene wird ein eigener Schritt und genau dieser wird zurückgenommen (nicht ein älterer); eine neue Aktion schließt die Frage ebenso ab")]
    public void S2_open_conflict_closes_first()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        File.WriteAllText(Path.Combine(proj, "a.txt"), "a"); File.WriteAllText(Path.Combine(proj, "b.txt"), "b-neu");
        File.WriteAllText(Path.Combine(proj, "src", "b.txt"), "b-alt");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            // älterer Schritt: Umbenennen
            var m = RightClick(w, Node(w, "ce", "main.py")); Click(m, "ce-tree-rename");
            Get<TextBox>(w, "ce-tree-name").Text = "start.py"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            // zwei Dateien ziehen: a.txt wird verschoben, b.txt stößt auf die Kollisionsfrage
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt")));
            WaitAsk(w, "ce", "konflikt"); Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")));
            Node(w, "ce", "src").Focus(); Settle();
            w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z"); Settle();
            Assert.Null(w.CodeTreeAsk("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")), "Strg+Z hat nicht das halb erledigte Verschieben zurückgenommen: " + w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "start.py")), "Strg+Z hat einen älteren Schritt zurückgenommen");
            Assert.Equal("b-alt", File.ReadAllText(Path.Combine(proj, "src", "b.txt"))); Assert.True(File.Exists(Path.Combine(proj, "b.txt")));
            Assert.Equal("Umbenennen von „main.py“ in „start.py“", w.CodeTreeUndoLabel(proj));
            // neue Aktion bei offener Frage: Erledigtes wird zuerst als Schritt gespeichert
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt")));
            WaitAsk(w, "ce", "konflikt");
            m = RightClick(w, Node(w, "ce", "start.py")); Click(m, "ce-tree-new-file");
            Assert.Equal("datei", w.CodeTreeAsk("ce"));
            Assert.Equal("Verschieben von „a.txt“ nach „src“", w.CodeTreeUndoLabel(proj));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Gegenprüfung H3: aus dem Explorer gezogen entscheidet die Herkunft – eine Datei, die im Projekt liegt, wird kopiert, nicht verschoben")]
    public void H3_explorer_origin_copies()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Outer(Path.Combine(proj, "main.py")));
            Assert.True(File.Exists(Path.Combine(proj, "src", "main.py")), w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "main.py")), "Ablegen aus dem Explorer hat verschoben statt kopiert");
            Assert.Contains("kopiert", w.CodeTreeMessage("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Gegenprüfung H4: Meldung nach „Ersetzen“ sagt „liegt im Papierkorb“ nur, wenn das Ersetzte wirklich dort liegt")]
    public void H4_replaced_message_honest()
    {
        var bin = Path.Combine(Path.GetTempPath(), "trendo-t0809-h4-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(bin);
        try
        {
            var t = Path.Combine(bin, "a.txt"); File.WriteAllText(t, "alt");
            var ok = MainWindow.CodeTreeDoneMessage([new CodeTreeOps.Moved(@"x\a.txt", @"p\src\a.txt", false, @"p\src\a.txt", t)], "src");
            Assert.Contains("liegt im Papierkorb", ok);
            var weg = MainWindow.CodeTreeDoneMessage([new CodeTreeOps.Moved(@"x\a.txt", @"p\src\a.txt", false, @"p\src\a.txt", null)], "src");
            Assert.DoesNotContain("liegt im Papierkorb", weg); Assert.Contains("nicht im Papierkorb", weg);
            File.Delete(t);
            var geleert = MainWindow.CodeTreeDoneMessage([new CodeTreeOps.Moved(@"x\a.txt", @"p\src\a.txt", false, @"p\src\a.txt", t)], "src");
            Assert.DoesNotContain("liegt im Papierkorb", geleert);
        }
        finally { Directory.Delete(bin, true); }
    }

    // ---------- Korrekturrunde 2 ----------

    [AvaloniaFact(DisplayName = "T-0809 Korrekturrunde 2 M1: bei offener Kollisionsfrage wirkt Entf bzw. F2 auf die gewählte Datei – nicht auf das zuletzt Abgelegte")]
    public void K2_M1_selection_survives_open_question()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        File.WriteAllText(Path.Combine(proj, "a.txt"), "a"); File.WriteAllText(Path.Combine(proj, "b.txt"), "b-neu");
        File.WriteAllText(Path.Combine(proj, "src", "b.txt"), "b-alt"); File.WriteAllText(Path.Combine(proj, "wichtig.txt"), "wichtig");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt")));
            WaitAsk(w, "ce", "konflikt");
            // F2 auf „wichtig.txt“: die Rückfrage nennt „wichtig.txt“
            Node(w, "ce", "wichtig.txt").Focus(); Settle();
            Assert.Equal(Path.Combine(proj, "wichtig.txt"), w.CodeTreeSelected("ce"));
            w.KeyPress(Key.F2, RawInputModifiers.None, PhysicalKey.F2, null); Settle();
            Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
            Assert.Equal("wichtig.txt", Get<TextBox>(w, "ce-tree-name").Text);
            Get<Button>(w, "ce-tree-name-cancel").Press(); Settle();
            // noch einmal mit offener Frage: Entf löscht genau „wichtig.txt“
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "b.txt")));
            WaitAsk(w, "ce", "konflikt");
            File.WriteAllText(Path.Combine(proj, "c.txt"), "c");
            w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "c.txt"), Path.Combine(proj, "b.txt")));
            WaitAsk(w, "ce", "konflikt"); Assert.True(File.Exists(Path.Combine(proj, "src", "c.txt")));
            Node(w, "ce", "wichtig.txt").Focus(); Settle();
            w.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "wichtig.txt")), "gewählte Datei nicht gelöscht: " + w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(proj, "src", "c.txt")), "das zuletzt Abgelegte wurde gelöscht");
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0809 Korrekturrunde 2 H2: echte Pfade werden je Ziehvorgang nur einmal geprüft – wiederholtes DragOver über demselben Ziel fragt das Dateisystem nicht erneut")]
    public void K2_H2_realpath_cached_per_drag()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var target = Node(w, "ce", "src"); target.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
            var p = Center(w, target); var dt = Inner(Path.Combine(proj, "main.py"));
            w.DragDrop(p, RawDragEventType.DragEnter, dt, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None); Settle();
            w.DragDrop(p, RawDragEventType.DragOver, dt, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None); Settle();
            var after1 = CodeTreeOps.RealPathCalls;
            for (var i = 0; i < 10; i++) { w.DragDrop(p, RawDragEventType.DragOver, dt, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None); Settle(); }
            Assert.Equal(after1, CodeTreeOps.RealPathCalls);
            w.DragDrop(p, RawDragEventType.DragLeave, dt, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None); Settle();
        }
        finally { w.Close(); }
    }
}
