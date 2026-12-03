using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0811 Korrektur 2 (Prüfrunde 2): Der Baum holt sich den Tastaturfokus nur zurück, wenn er ihn vorher hatte (M-neu-1: kein Fokusraub beim
/// Umbenennen per Klick, Entf im fremden Feld löscht nichts) – und dann auch nach Strg+Z und nach „Verschieben nach …“ (H-neu-1).
/// Echte Maus-/Tastenereignisse im Headless-Fenster, echte Dateien; Papierkorb = Testordner.</summary>
[Collection("Claude")]
public class T0811Korrektur2_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static List<Button> Nodes(MainWindow w, string prefix) => [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true)];
    static Button Node(MainWindow w, string prefix, string rel) =>
        Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel) ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt");
    static string[] Rel(string proj, IEnumerable<string> paths) => [.. paths.Select(p => Path.GetRelativePath(proj, p).Replace('\\', '/'))];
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

    [AvaloniaFact(DisplayName = "T-0811 K2 M-neu-1: Umbenennen per Klick (z. B. Claude), während ein fremdes Feld den Fokus hat – der Fokus bleibt dort, Entf löscht nichts")]
    public void Rename_by_click_keeps_foreign_focus()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt"));
            Menu(w, "ce-tree-rename");
            Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
            Find<TextBox>(w, "ce-tree-name")!.Text = "a2.txt"; Settle();
            var fremd = Find<TextBox>(w, "ce-new-name") ?? throw new InvalidOperationException("Feld ce-new-name fehlt");
            fremd.Focus(); Settle();
            Assert.Same(fremd, Focused(w));
            Find<Button>(w, "ce-tree-name-ok")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); // Klick ohne Fokuswechsel, wie über die Bedienung von Claude
            Assert.True(File.Exists(Path.Combine(proj, "a2.txt")), "nicht umbenannt: " + w.CodeTreeMessage("ce"));
            // die Seite wird beim Neuzeichnen neu gebaut – das fremde Feld (gleicher Name) muss den Fokus behalten, nicht der Baum
            Assert.True(Focused(w) is TextBox { Name: "ce-new-name" }, "Fokus geraubt, liegt auf " + Describe(Focused(w)));
            Key(w, Avalonia.Input.Key.Delete);
            Assert.True(File.Exists(Path.Combine(proj, "a2.txt")), "Entf im fremden Feld hat die Datei gelöscht");
            Assert.True(Focused(w) is TextBox { Name: "ce-new-name" }, "Fokus nach Entf auf " + Describe(Focused(w)));
            // Gegenprobe: Umbenennen mit Eingabe im Rückfragefeld bringt den Fokus weiter in den Baum zurück (Korrektur 1, M2)
            Node(w, "ce", "b.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.F2);
            var tb = Find<TextBox>(w, "ce-tree-name")!; tb.Text = "b2.txt"; tb.Focus(); Settle();
            Key(w, Avalonia.Input.Key.Enter);
            Assert.True(File.Exists(Path.Combine(proj, "b2.txt")));
            Assert.Same(Node(w, "ce", "b2.txt"), Focused(w));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K2 H-neu-1: Entf, dann Strg+Z – der Tastaturfokus bleibt im Baum, Umschalt+Pfeil wirkt")]
    public void Undo_keeps_tree_focus()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "b.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Delete);
            Assert.False(File.Exists(Path.Combine(proj, "b.txt")), w.CodeTreeMessage("ce"));
            Key(w, Avalonia.Input.Key.Z, RawInputModifiers.Control);
            Assert.True(File.Exists(Path.Combine(proj, "b.txt")), "nicht wiederhergestellt: " + w.CodeTreeMessage("ce"));
            Assert.True(Focused(w) is Button { Tag: not null } fb && Nodes(w, "ce").Contains(fb), "kein Eintrag fokussiert, sondern " + Describe(Focused(w)));
            var vorher = w.CodeTreeSelection("ce").Count;
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Shift);
            Assert.Equal(2, w.CodeTreeSelection("ce").Count);
            Assert.NotEqual(2, vorher);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K2 H-neu-1: zwei Einträge per Eingabe im Rückfragefeld verschieben – danach ist ein Eintrag fokussiert, ein Pfeil wirkt")]
    public void Move_two_by_enter_keeps_tree_focus()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt"));
            ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            Menu(w, "ce-tree-move");
            Assert.Equal("verschieben", w.CodeTreeAsk("ce"));
            var tb = Find<TextBox>(w, "ce-tree-name")!; tb.Text = "src"; tb.Focus(); Settle();
            Key(w, Avalonia.Input.Key.Enter);
            for (var i = 0; i < 2000 && w.CodeTreeBusy("ce"); i++) { Thread.Sleep(10); Settle(); }
            Assert.True(File.Exists(Path.Combine(proj, "src", "a.txt")) && File.Exists(Path.Combine(proj, "src", "b.txt")), "nicht verschoben: " + w.CodeTreeMessage("ce"));
            Assert.True(Focused(w) is Button { Tag: not null } fb && Nodes(w, "ce").Contains(fb), "kein Eintrag fokussiert, sondern " + Describe(Focused(w)));
            var start = w.CodeTreeFocus("ce");
            Key(w, Avalonia.Input.Key.Up);
            Assert.Single(w.CodeTreeSelection("ce"));
            Assert.NotEqual(start, w.CodeTreeFocus("ce"));
        }
        finally { w.Close(); }
    }
}
