using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0810: Dateibaum Stufe 2 (Code-Editor, Code mit KI) – Mehrfachauswahl mit echten Strg-/Umschalt-Klicks und Tasten im Headless-Fenster,
/// Ziehen mehrerer Einträge, Inhalt beim Ziehen nach außen, Fortschritt mit Abbrechen, Rechtsklick-Auswahlregel, „Für alle übernehmen“, Fehler mitten drin,
/// Claude mit Zustimmung, Mac-Stil. Echte Dateien im Testordner. Ersetzt sind: das Ziehen selbst (beim echten Ziehen übernimmt Windows/OLE den Weg
/// zwischen Start und Ablegen – hier liefern DragEnter/DragOver/Drop des Fensters genau den Inhalt, den der Baum beim Ziehen mitgegeben hat), der
/// Papierkorb (Testordner „.Papierkorb“; der echte Windows-Papierkorb im Kerntest), Claude (MCP-Brücke direkt, Zustimmung nachgebildet) und die Dauer
/// großer Kopien (die Bremse <see cref="MainWindow.CodeTreeCopyPace"/> hält vor jeder Datei an – kopiert wird echt).</summary>
[Collection("Claude")]
public class T0810DateibaumStufe2_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    /// <summary>T-0826g: Die Konfliktfrage entsteht nach einer Hintergrund-Prüfung (Task.Run); unter Volllast dauert das länger als Settle(). Wartet höchstens 30 s.</summary>
    static void WaitAsk(MainWindow w, string prefix, string ask) { for (var i = 0; i < 3000 && w.CodeTreeAsk(prefix) != ask; i++) { Thread.Sleep(10); Settle(); } Assert.Equal(ask, w.CodeTreeAsk(prefix)); }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static Button Node(MainWindow w, string prefix, string rel) =>
        w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt; da: " + string.Join(", ", w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true).Select(b => ToolTip.GetTip(b) as string)));
    static void Unfold(MainWindow w, string prefix, string rel) { var b = Node(w, prefix, rel); if (((b.Content as TextBlock)?.Text ?? "").Contains('▸')) { b.Press(); Settle(); } }

    /// <summary>Echter Klick mit der Maus, optional mit gedrückter Zusatztaste (Strg, Umschalt, ⌘).</summary>
    static void ClickAt(MainWindow w, Control c, RawInputModifiers m = RawInputModifiers.None)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle();
    }
    static void Key(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }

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

    static void StartDrag(MainWindow w, Button node)
    {
        node.BringIntoView(); Settle();
        var p = Center(w, node);
        w.MouseMove(p); w.MouseDown(p, MouseButton.Left); Settle();
        w.MouseMove(p + new Point(12, 6), RawInputModifiers.LeftMouseButton); Settle();
        w.MouseUp(p + new Point(12, 6), MouseButton.Left); Settle();
    }

    static void DropOn(MainWindow w, Control target, IDataTransfer dt, RawInputModifiers mods = RawInputModifiers.None)
    {
        target.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, target);
        w.DragDrop(p, RawDragEventType.DragEnter, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle();
        w.DragDrop(p, RawDragEventType.DragOver, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle();
        w.DragDrop(p, RawDragEventType.Drop, dt, DragDropEffects.Copy | DragDropEffects.Move, mods); Settle();
    }
    static DataTransfer Inner(params string[] paths) { var dt = new DataTransfer(); dt.Add(DataTransferItem.CreateText(MainWindow.CodeTreeDragText(paths))); return dt; }
    static Color BorderOf(Button b) => Assert.IsAssignableFrom<ISolidColorBrush>(b.BorderBrush).Color;
    static void WaitIdle(MainWindow w, string prefix)
    {
        for (var i = 0; i < 2000 && w.CodeTreeBusy(prefix); i++) { Thread.Sleep(10); Settle(); }
        Assert.False(w.CodeTreeBusy(prefix), "Der Auftrag im Hintergrund wurde nicht fertig: " + w.CodeTreeProgressText(prefix));
        Settle();
    }
    static void WaitFor(Func<bool> cond, string what) { for (var i = 0; i < 2000 && !cond(); i++) { Thread.Sleep(10); Settle(); } Assert.True(cond(), what); }
    static IEnumerable<string> Reste(string proj) => Directory.EnumerateFileSystemEntries(proj, ".trendo-kopie-*", SearchOption.AllDirectories);

    [AvaloniaFact(DisplayName = "T-0810 Punkt 1: Strg+Klick schaltet um (öffnet nichts), Umschalt+Klick wählt den Bereich, Strg+A alles; Markierung Dunkel-Gold; Klick ohne Taste = wieder nur einer")]
    public void Ctrl_shift_click_and_select_all()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); // ohne Taste: wählt und öffnet (wie bisher)
            Assert.Equal([Path.Combine(proj, "a.txt")], w.CodeTreeSelection("ce"));
            var opened = w.CodeActiveFile;
            ClickAt(w, Node(w, "ce", "main.py"), RawInputModifiers.Control);
            Assert.Equal(opened, w.CodeActiveFile); // Strg+Klick öffnet nichts
            Assert.Equal([Path.Combine(proj, "a.txt"), Path.Combine(proj, "main.py")], w.CodeTreeSelection("ce"));
            Assert.Equal(Color.Parse("#F5B83D"), BorderOf(Node(w, "ce", "main.py"))); Assert.Equal(Color.Parse("#F5B83D"), BorderOf(Node(w, "ce", "a.txt")));
            Assert.NotEqual(Color.Parse("#F5B83D"), Node(w, "ce", "b.txt").BorderBrush is ISolidColorBrush sb ? sb.Color : default);
            // Strg+Klick auf Markiertes nimmt es weg
            ClickAt(w, Node(w, "ce", "a.txt"), RawInputModifiers.Control);
            Assert.Equal([Path.Combine(proj, "main.py")], w.CodeTreeSelection("ce"));
            // Umschalt+Klick: Bereich vom Anker bis hier (Reihenfolge im Baum)
            ClickAt(w, Node(w, "ce", "a.txt"), RawInputModifiers.Control);
            ClickAt(w, Node(w, "ce", "src"), RawInputModifiers.Shift);
            var shown = w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("ce-node-", StringComparison.Ordinal) == true).Select(b => (string)ToolTip.GetTip(b)!).ToList();
            var i0 = shown.IndexOf("a.txt"); var i1 = shown.IndexOf("src");
            Assert.Equal(shown.Skip(Math.Min(i0, i1)).Take(Math.Abs(i1 - i0) + 1).Select(r => Path.Combine(proj, r)).OrderBy(x => x), w.CodeTreeSelection("ce").OrderBy(x => x));
            // Strg+A im Baum: alles Sichtbare
            Node(w, "ce", "main.py").Focus(); Settle();
            Key(w, Avalonia.Input.Key.A, RawInputModifiers.Control);
            Assert.Equal(shown.Count, w.CodeTreeSelection("ce").Count);
            Assert.All(shown, r => Assert.Equal(Color.Parse("#F5B83D"), BorderOf(Node(w, "ce", r))));
            Key(w, Avalonia.Input.Key.Escape);
            Assert.Single(w.CodeTreeSelection("ce"));
            Assert.NotEqual(Color.Parse("#F5B83D"), Node(w, "ce", "b.txt").BorderBrush is ISolidColorBrush eb ? eb.Color : default);
            // Esc hebt die Mehrfachauswahl auf; Klick ohne Taste = wieder nur einer
            ClickAt(w, Node(w, "ce", "b.txt"));
            Assert.Equal([Path.Combine(proj, "b.txt")], w.CodeTreeSelection("ce"));
            Assert.NotEqual(Color.Parse("#F5B83D"), Node(w, "ce", "main.py").BorderBrush is ISolidColorBrush mb ? mb.Color : default);
            // Menü: Umbenennen nur für einen Eintrag, Löschen/Verschieben mit Anzahl
            ClickAt(w, Node(w, "ce", "a.txt"), RawInputModifiers.Control);
            var m = RightClick(w, Node(w, "ce", "a.txt"));
            Assert.False(Item(m, "ce-tree-rename").IsEnabled);
            Assert.Contains("(2)", Item(m, "ce-tree-delete").Header?.ToString() + string.Concat((Item(m, "ce-tree-delete").Header as Grid)?.Children.OfType<TextBlock>().Select(t => t.Text) ?? []));
            m.Close(); Settle();
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 1: Rechtsklick auf Markiertes lässt die Auswahl stehen, auf einen anderen Eintrag setzt sie auf ihn; Pfad kopieren nimmt alle")]
    public void Right_click_selection_rule()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            var m = RightClick(w, Node(w, "ce", "a.txt"));
            Assert.Equal(2, w.CodeTreeSelection("ce").Count);
            Click(m, "ce-tree-copy-rel");
            Assert.Equal("a.txt" + Environment.NewLine + "b.txt", w.LastClipboardText);
            m = RightClick(w, Node(w, "ce", "main.py"));
            Assert.Equal([Path.Combine(proj, "main.py")], w.CodeTreeSelection("ce"));
            Assert.True(Item(m, "ce-tree-rename").IsEnabled);
            m.Close(); Settle();
            Assert.NotEqual(Color.Parse("#F5B83D"), Node(w, "ce", "a.txt").BorderBrush is ISolidColorBrush ab ? ab.Color : default);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 1+2: mehrere ziehen – Inhalt hat alle Pfade (Eltern + Kind nur einmal) und die Dateien für den Explorer (Vorgabe Kopieren); Ablegen verschiebt alle als EIN Rückgängig-Schritt")]
    public void Drag_many_and_out_data()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Unfold(w, "ce", "src");
            ClickAt(w, Node(w, "ce", "main.py")); ClickAt(w, Node(w, "ce", "a.txt"), RawInputModifiers.Control);
            ClickAt(w, Node(w, "ce", "src"), RawInputModifiers.Control); ClickAt(w, Node(w, "ce", Path.Combine("src", "hilfe.py")), RawInputModifiers.Control);
            Assert.Equal(4, w.CodeTreeSelection("ce").Count);
            StartDrag(w, Node(w, "ce", "a.txt"));
            var dt = w.CodeTreeDragData ?? throw new InvalidOperationException("kein Ziehen begonnen");
            var expect = new[] { Path.Combine(proj, "main.py"), Path.Combine(proj, "a.txt"), Path.Combine(proj, "src") }; // „src/hilfe.py“ steckt in „src“
            Assert.Equal(MainWindow.CodeTreeDragText(expect), dt.TryGetText());
            // für andere Programme: die Dateien (Explorer/Desktop) …
            var files = dt.TryGetFiles()?.Select(f => f.TryGetLocalPath()).ToList() ?? [];
            Assert.Equal(expect, files);
            // … und „Kopieren“ als Vorgabe (Preferred DropEffect = 1), damit dort kopiert und die Quelle nie gelöscht wird
            var eff = dt.Items.SelectMany(i => i.Formats.Select(f => (i, f))).FirstOrDefault(x => x.f.Identifier.Contains("Preferred DropEffect", StringComparison.Ordinal));
            Assert.NotNull(eff.f);
            Assert.Equal(new byte[] { 1, 0, 0, 0 }, eff.i.TryGetRaw(eff.f) as byte[]);
            Assert.All(expect, p => Assert.True(File.Exists(p) || Directory.Exists(p), "Quelle fehlt nach dem Ziehen: " + p));
            // mit genau diesem Inhalt im Baum ablegen: alle verschoben
            w.Show("code"); Settle();
            Directory.CreateDirectory(Path.Combine(proj, "ziel")); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "ziel"), dt);
            Assert.True(File.Exists(Path.Combine(proj, "ziel", "main.py")) && File.Exists(Path.Combine(proj, "ziel", "a.txt")) && File.Exists(Path.Combine(proj, "ziel", "src", "hilfe.py")), w.CodeTreeMessage("ce"));
            Assert.Contains("3 Elemente verschoben nach „ziel“", w.CodeTreeMessage("ce"));
            Assert.Equal("Verschieben von 3 Elementen nach „ziel“", w.CodeTreeUndoLabel(proj));
            Node(w, "ce", "ziel").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Z, RawInputModifiers.Control);
            Assert.True(File.Exists(Path.Combine(proj, "main.py")) && File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "src", "hilfe.py")), w.CodeTreeMessage("ce"));
            Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(proj, "ziel")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 3: großer Ordner – Fortschritt sichtbar (Einträge, Bytes, Datei), Oberfläche bleibt bedienbar, „Abbrechen“ hinterlässt keine halbe Kopie; kleine Aktion ohne Fortschritt")]
    public void Progress_and_cancel_copy()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        var pak = Directory.CreateDirectory(Path.Combine(root, "draussen", "pak")).FullName;
        for (var i = 0; i < 12; i++) File.WriteAllText(Path.Combine(pak, $"f{i:00}.txt"), new string('x', 2000));
        using var gate = new SemaphoreSlim(0);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            // klein: fertig vor der Schwelle – kein Fortschritt, sofort erledigt
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt")), RawInputModifiers.Control);
            Assert.False(w.CodeTreeBusy("ce")); Assert.Null(Find<Border>(w, "ce-tree-progress"));
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")), w.CodeTreeMessage("ce"));
            // groß (gebremst): Fortschritt mit Abbrechen
            w.CodeTreeProgressDelay = TimeSpan.FromMilliseconds(50);
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            var outer = new DataTransfer(); outer.Add(DataTransferItem.CreateFile(StorageFolder(pak))); // Ordner aus dem Explorer
            DropOn(w, Node(w, "ce", "src"), outer);
            Assert.True(w.CodeTreeBusy("ce"), "Fortschritt nicht sichtbar: " + w.CodeTreeMessage("ce")); // das Ablegen ist zurückgekehrt, kopiert wird im Hintergrund
            gate.Release(3);
            WaitFor(() => w.CodeTreeProgressText("ce").Contains("Kopiere 3 von", StringComparison.Ordinal), "Fortschritt zählt nicht: " + w.CodeTreeProgressText("ce"));
            Settle();
            var panel = Find<Border>(w, "ce-tree-progress"); Assert.NotNull(panel);
            Assert.Contains("von 13 Einträgen", w.CodeTreeProgressText("ce")); // „pak“ + 12 Dateien
            Assert.Contains("KB", w.CodeTreeProgressText("ce"));
            // bedienbar: eine zweite Aktion wird verständlich abgewiesen statt zu hängen
            Node(w, "ce", "main.py").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Delete);
            Assert.True(File.Exists(Path.Combine(proj, "main.py")));
            Assert.Contains("Gerade wird noch kopiert", w.CodeTreeMessage("ce"));
            ClickAt(w, Find<Button>(w, "ce-tree-progress-cancel")!);
            gate.Release(100);
            WaitIdle(w, "ce");
            Assert.False(Directory.Exists(Path.Combine(proj, "src", "pak")), "halbe Kopie blieb liegen");
            Assert.Empty(Reste(proj));
            Assert.Equal(12, Directory.GetFiles(pak).Length);
            Assert.StartsWith("Abgebrochen – es wurde nichts kopiert", w.CodeTreeMessage("ce"));
            Assert.Null(Find<Border>(w, "ce-tree-progress"));
        }
        finally { w.CodeTreeCopyPace = null; gate.Release(100); w.Close(); }
    }

    static IStorageItem StorageFolder(string path)
    {
        var t = typeof(IStorageFile).Assembly.GetType("Avalonia.Platform.Storage.FileIO.BclStorageFolder", throwOnError: true)!;
        return (IStorageItem)Activator.CreateInstance(t, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, [new DirectoryInfo(path)], null)!;
    }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 3: Verschieben mehrerer abbrechen – schon Verschobenes bleibt (ehrlich gemeldet, EIN Rückgängig-Schritt), der Rest bleibt am alten Platz")]
    public void Cancel_move_honest()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        for (var i = 0; i < 3; i++) File.WriteAllText(Path.Combine(proj, $"z{i}.txt"), "z" + i);
        using var gate = new SemaphoreSlim(0);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeProgressDelay = TimeSpan.Zero;
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            var names = new[] { "a.txt", "b.txt", "z0.txt", "z1.txt", "z2.txt" };
            DropOn(w, Node(w, "ce", "src"), Inner([.. names.Select(n => Path.Combine(proj, n))]));
            Assert.True(w.CodeTreeBusy("ce"));
            gate.Release(2);
            WaitFor(() => File.Exists(Path.Combine(proj, "src", "b.txt")), "zweiter Eintrag nicht verschoben");
            ClickAt(w, Find<Button>(w, "ce-tree-progress-cancel")!);
            gate.Release(100);
            WaitIdle(w, "ce");
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")) && File.Exists(Path.Combine(proj, "src", "b.txt")));
            Assert.All(names.Skip(2), n => Assert.True(File.Exists(Path.Combine(proj, n)) && !File.Exists(Path.Combine(proj, "src", n)), n));
            var msg = w.CodeTreeMessage("ce");
            Assert.Contains("Abgebrochen. Schon erledigt: 2 von 5 verschoben", msg); Assert.Contains("3 Einträge blieben unverändert", msg);
            w.CodeTreeCopyPace = null;
            Node(w, "ce", "src").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Z, RawInputModifiers.Control);
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "b.txt")), w.CodeTreeMessage("ce"));
        }
        finally { w.CodeTreeCopyPace = null; gate.Release(100); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 1: Kollision bei mehreren – „Für alle übernehmen“ + „Beide behalten“ fragt nur einmal; ein Rückgängig-Schritt")]
    public void Conflict_for_all()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        File.WriteAllText(Path.Combine(proj, "src", "a.txt"), "ALT-A"); File.WriteAllText(Path.Combine(proj, "src", "b.txt"), "ALT-B");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt"), Path.Combine(proj, "main.py")));
            WaitAsk(w, "ce", "konflikt");
            var all = Find<CheckBox>(w, "ce-tree-conflict-all") ?? throw new InvalidOperationException("„Für alle übernehmen“ fehlt");
            Assert.Equal("Für alle übernehmen", all.Content);
            ClickAt(w, all);
            Assert.True(all.IsChecked);
            ClickAt(w, Find<Button>(w, "ce-tree-conflict-both")!);
            Assert.Null(w.CodeTreeAsk("ce"));
            Assert.Equal("ALT-A", File.ReadAllText(Path.Combine(proj, "src", "a.txt"))); Assert.Equal("A\n", File.ReadAllText(Path.Combine(proj, "src", "a (2).txt")));
            Assert.Equal("ALT-B", File.ReadAllText(Path.Combine(proj, "src", "b.txt"))); Assert.Equal("B\n", File.ReadAllText(Path.Combine(proj, "src", "b (2).txt")));
            Assert.True(File.Exists(Path.Combine(proj, "src", "main.py")));
            Assert.Equal("Verschieben von 3 Elementen nach „src“", w.CodeTreeUndoLabel(proj));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 1: Fehler mitten drin – erledigt Bleibt ein Schritt, Meldung sagt ehrlich, was schon geschah; Mehrfach-Löschen in den Papierkorb als ein Schritt")]
    public void Error_midway_and_delete_many()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        File.WriteAllText(Path.Combine(proj, "c.txt"), "C\n");
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            using (new FileStream(Path.Combine(proj, "b.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) // „in einem anderen Programm offen“
                DropOn(w, Node(w, "ce", "src"), Inner(Path.Combine(proj, "a.txt"), Path.Combine(proj, "b.txt"), Path.Combine(proj, "c.txt")), RawInputModifiers.Control);
            var msg = w.CodeTreeMessage("ce");
            Assert.Contains("Bei „b.txt“ ging es nicht weiter", msg); Assert.Contains("Schon erledigt: „a.txt“ kopiert nach „src“", msg); Assert.Contains("Was tun", msg);
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt"))); Assert.False(File.Exists(Path.Combine(proj, "src", "b.txt"))); Assert.False(File.Exists(Path.Combine(proj, "src", "c.txt")));
            Assert.Empty(Reste(proj));
            // mehrere löschen: ein Schritt, Rückgängig holt alle
            w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "c.txt"), RawInputModifiers.Control);
            Node(w, "ce", "c.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Delete);
            Assert.False(File.Exists(Path.Combine(proj, "a.txt")) || File.Exists(Path.Combine(proj, "c.txt")), w.CodeTreeMessage("ce"));
            Assert.Contains("2 Einträge liegen im Papierkorb", w.CodeTreeMessage("ce"));
            Assert.Equal("Löschen von 2 Einträgen", w.CodeTreeUndoLabel(proj));
            Node(w, "ce", "main.py").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Z, RawInputModifiers.Control);
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "c.txt")), w.CodeTreeMessage("ce"));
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

    [AvaloniaFact(DisplayName = "T-0810 Punkt 4: Claude markiert mehrere über „Mehrere markieren …“ (ohne Zustimmung, ändert nichts), Löschen aller und Abbrechen eines laufenden Kopierens nur mit Zustimmung")]
    public async Task Claude_multi_needs_consent()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        var pak = Directory.CreateDirectory(Path.Combine(proj, "pak")).FullName;
        for (var i = 0; i < 6; i++) File.WriteAllText(Path.Combine(pak, $"p{i}.txt"), "p");
        using var gate = new SemaphoreSlim(0);
        try
        {
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.Show(key); Settle();
            var asks = new List<string>(); var yes = false;
            w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, key);
            var page = Text(await Call(m, "seite_lesen"));
            foreach (var n in new[] { "ca-tree-select", "ca-tree-select-all" }) Assert.Contains(n, page);
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select"))));
            Assert.Equal("markieren", w.CodeTreeAsk("ca"));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "a.txt, src/hilfe.py" })));
            var r = await Call(m, "klicken", Ziel("ca-tree-select-ok"));
            Assert.False(Failed(r), Text(r)); Assert.Empty(asks);
            Assert.Equal([Path.Combine(proj, "a.txt"), Path.Combine(proj, "src", "hilfe.py")], w.CodeTreeSelection("ca"));
            // Löschen aller Markierten: ohne Ja bleibt alles
            r = await Call(m, "klicken", Ziel("ca-tree-delete"));
            Assert.True(Failed(r), "Löschen lief ohne Zustimmung: " + Text(r)); Assert.Single(asks);
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "src", "hilfe.py")));
            yes = true; r = await Call(m, "klicken", Ziel("ca-tree-delete"));
            Assert.False(Failed(r), Text(r));
            Assert.False(File.Exists(Path.Combine(proj, "a.txt")) || File.Exists(Path.Combine(proj, "src", "hilfe.py")), w.CodeTreeMessage("ca"));
            Assert.Equal("Löschen von 2 Einträgen", w.CodeTreeUndoLabel(proj));
            // laufendes Kopieren abbrechen: nur mit Zustimmung
            w.CodeTreeProgressDelay = TimeSpan.Zero;
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            Assert.False(Failed(await Call(m, "klicken", Ziel(Node(w, "ca", "pak").Name!))));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-copy-to"))));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "src" })));
            r = await Call(m, "klicken", Ziel("ca-tree-name-ok"));
            Assert.False(Failed(r), Text(r));
            Assert.True(w.CodeTreeBusy("ca"), w.CodeTreeMessage("ca"));
            gate.Release(1);
            yes = false; var before = asks.Count;
            r = await Call(m, "klicken", Ziel("ca-tree-progress-cancel"));
            Assert.True(Failed(r), "Abbrechen lief ohne Zustimmung: " + Text(r)); Assert.Equal(before + 1, asks.Count);
            Assert.Contains("abbrechen", asks[^1], StringComparison.OrdinalIgnoreCase);
            Assert.True(w.CodeTreeBusy("ca"));
            yes = true; r = await Call(m, "klicken", Ziel("ca-tree-progress-cancel"));
            Assert.False(Failed(r), Text(r));
            gate.Release(100);
            WaitIdle(w, "ca");
            Assert.False(Directory.Exists(Path.Combine(proj, "src", "pak"))); Assert.Empty(Reste(proj));
            Assert.Contains("Abgebrochen", w.CodeTreeMessage("ca"));
        }
        finally { w.ClaudeConsentOverride = null; w.CodeTreeCopyPace = null; gate.Release(100); w.Close(); }
    }

    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    [AvaloniaFact(DisplayName = "T-0810 Punkt 5: Mac-Stil – ⌘-Klick schaltet um, ⌘A markiert alles; Windows-Stil: ⌘ (Windows-Taste) schaltet nicht um")]
    public void Mac_cmd_click()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w = Switch(w, "mac"); Assert.Equal("mac", MainWindow.StyleNow);
            var proj = Project(root, "p-mac");
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Meta);
            Assert.Equal(2, w.CodeTreeSelection("ce").Count);
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.A, RawInputModifiers.Meta);
            Assert.True(w.CodeTreeSelection("ce").Count >= 4);
            w = Switch(w, "windows");
            var proj2 = Project(root, "p-win");
            w.CodeOpenFolder(proj2); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Meta);
            Assert.Single(w.CodeTreeSelection("ce"));
        }
        finally { if (MainWindow.StyleNow != "windows") w = Switch(w, "windows"); w.Close(); }
    }
}
