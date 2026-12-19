using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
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

/// <summary>T-0811 Korrektur 1 (Gegenprüfung): Tasten auf Knöpfen/Feldern der Rückfrage bleiben bei ihnen (M1), Fokus und Anker nach Umbenennen,
/// Löschen und Tab (M2), Tempo je Taste bei 800 Einträgen (M3), Beschriftungen sind keine leere Fläche (H1), Eingabe behält die Mehrfachauswahl (H2),
/// Bereich nach Namen nur über Sichtbares (H4), Auswahl-Muster und Ansage „Nichts markiert“ für Bildschirmleser (H5), Leertaste je Baum (H6).
/// Echte Maus-/Tastenereignisse im Headless-Fenster, echte Dateien; Papierkorb = Testordner.</summary>
[Collection("Claude")]
public class T0811Korrektur1_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static List<Button> Nodes(MainWindow w, string prefix) => [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true)];
    static Button Node(MainWindow w, string prefix, string rel) =>
        Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel) ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt");
    static Button? TryNode(MainWindow w, string prefix, string rel) => Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel);
    static string[] Rel(string proj, IEnumerable<string> paths) => [.. paths.Select(p => Path.GetRelativePath(proj, p).Replace('\\', '/'))];
    static void ClickAt(MainWindow w, Control c, RawInputModifiers m = RawInputModifiers.None)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle();
    }
    static void Key(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }
    static Control? Focused(MainWindow w) => w.FocusManager?.GetFocusedElement() as Control;
    static void Menu(MainWindow w, string name)
    {
        var host = w.GetLogicalDescendants().OfType<Control>().First(c => c.ContextMenu?.Items.OfType<MenuItem>().Any(m => m.Name == name) == true);
        host.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == name).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
    }
    static string Project(string root, string name = "projekt", int extra = 0)
    {
        var proj = Path.Combine(root, name); Directory.CreateDirectory(Path.Combine(proj, "src", "tools"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
        File.WriteAllText(Path.Combine(proj, "a.txt"), "A\n");
        File.WriteAllText(Path.Combine(proj, "b.txt"), "B\n");
        File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        File.WriteAllText(Path.Combine(proj, "src", "tools", "t.py"), "t = 1\n");
        for (var i = 0; i < extra; i++) File.WriteAllText(Path.Combine(proj, $"f{i:000}.txt"), "f\n");
        return proj;
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 M1: Eingabe auf „Umbenennen“ (nach Tab) benennt um – der Baum fängt die Taste nicht ab")]
    public void M1_enter_on_rename_button()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.F2);
            Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
            Find<TextBox>(w, "ce-tree-name")!.Text = "neu.txt"; Settle();
            Find<Button>(w, "ce-tree-name-ok")!.Focus(); Settle();
            Key(w, Avalonia.Input.Key.Enter);
            Assert.True(File.Exists(Path.Combine(proj, "neu.txt")), "nicht umbenannt: " + w.CodeTreeMessage("ce"));
            Assert.False(File.Exists(Path.Combine(proj, "a.txt")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 M1: Eingabe auf „Abbrechen“ beim Fortschritt bricht das Kopieren ab – keine halbe Kopie")]
    public void M1_enter_on_progress_cancel()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        var pak = Directory.CreateDirectory(Path.Combine(proj, "pak")).FullName;
        for (var i = 0; i < 6; i++) File.WriteAllText(Path.Combine(pak, $"p{i}.txt"), "p");
        using var gate = new SemaphoreSlim(0);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeProgressDelay = TimeSpan.Zero;
            w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
            ClickAt(w, Node(w, "ce", "pak"));
            Menu(w, "ce-tree-copy-to");
            Find<TextBox>(w, "ce-tree-name")!.Text = "src"; Settle();
            Find<Button>(w, "ce-tree-name-ok")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            for (var i = 0; i < 200 && Find<Button>(w, "ce-tree-progress-cancel") is null; i++) { Thread.Sleep(10); Settle(); }
            var cancel = Find<Button>(w, "ce-tree-progress-cancel") ?? throw new InvalidOperationException("kein Fortschritt: " + w.CodeTreeMessage("ce"));
            cancel.Focus(); Settle();
            Key(w, Avalonia.Input.Key.Enter);
            gate.Release(100);
            for (var i = 0; i < 2000 && w.CodeTreeBusy("ce"); i++) { Thread.Sleep(10); Settle(); }
            Assert.False(w.CodeTreeBusy("ce"));
            Assert.Contains("bgebrochen", w.CodeTreeMessage("ce"));
            Assert.False(Directory.Exists(Path.Combine(proj, "src", "pak")) && Directory.GetFiles(Path.Combine(proj, "src", "pak")).Length == 6, "fertig kopiert statt abgebrochen");
            Assert.Empty(Directory.EnumerateFileSystemEntries(proj, ".trendo-kopie-*", SearchOption.AllDirectories));
        }
        finally { gate.Release(100); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 M2: nach dem Umbenennen zeigen Fokus und Anker auf den neuen Namen, der Tastaturfokus ist zurück im Baum")]
    public void M2_rename_then_shift_arrow()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.F2);
            var tb = Find<TextBox>(w, "ce-tree-name")!; tb.Text = "a2.txt"; Settle();
            tb.Focus(); Settle();
            Key(w, Avalonia.Input.Key.Enter);
            Assert.True(File.Exists(Path.Combine(proj, "a2.txt")));
            Assert.Equal(Path.Combine(proj, "a2.txt"), w.CodeTreeFocus("ce"));
            Assert.Same(Node(w, "ce", "a2.txt"), Focused(w));
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift);
            Assert.Equal(["a2.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 M2: nach Entf liegt der Fokus auf dem Nachbarn (Tastaturfokus im Baum), Pfeile gehen weiter")]
    public void M2_delete_focus_neighbor()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "b.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Delete);
            Assert.False(File.Exists(Path.Combine(proj, "b.txt")), w.CodeTreeMessage("ce"));
            Assert.Equal(Path.Combine(proj, "main.py"), w.CodeTreeFocus("ce")); // der nächste
            Assert.Same(Node(w, "ce", "main.py"), Focused(w));
            Key(w, Avalonia.Input.Key.Up);
            Assert.Equal([Path.Combine(proj, "a.txt")], w.CodeTreeSelection("ce"));
            // letzter Eintrag gelöscht: Fokus auf den vorigen
            Node(w, "ce", "main.py").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal(Path.Combine(proj, "a.txt"), w.CodeTreeFocus("ce"));
            Assert.Same(Node(w, "ce", "a.txt"), Focused(w));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 M2: Tab auf einen Eintrag setzt den Anker – Umschalt+Pfeil geht von dort aus")]
    public void M2_tab_sets_anchor()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt"));
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Tab); Key(w, Avalonia.Input.Key.Tab);
            Assert.Same(Node(w, "ce", "main.py"), Focused(w));
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Shift);
            Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            // Umschalt+Klick nutzt weiter den Anker vor dem Klick, Strg+Klick die bisherige Auswahl (T-0810 unverändert)
            ClickAt(w, Node(w, "ce", "a.txt"));
            ClickAt(w, Node(w, "ce", "main.py"), RawInputModifiers.Shift);
            Assert.Equal(["a.txt", "b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            ClickAt(w, Node(w, "ce", "src"));
            ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Assert.Equal(["src", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
        }
        finally { w.Close(); }
    }

    [System.Runtime.InteropServices.DllImport("kernel32")] static extern IntPtr GetCurrentThread();
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool GetThreadTimes(IntPtr faden, out long start, out long ende, out long kern, out long nutzer);
    /// <summary>Bisherige Rechenzeit des laufenden Fadens in ms (Windows); anderswo die Wanduhr, also höchstens strenger.</summary>
    static double UiFadenzeit() => OperatingSystem.IsWindows() && GetThreadTimes(GetCurrentThread(), out _, out _, out var kern, out var nutzer)
        ? (kern + nutzer) / 1e4 : System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

    [AvaloniaFact(DisplayName = "T-0811 K1 M3: bei 800 Einträgen braucht eine Pfeiltaste (auch mit Umschalt, Strg, Strg+Leertaste) im Mittel unter 15 ms")]
    public void M3_speed_800()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 820);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Assert.Equal(800, Nodes(w, "ce").Count);
            Node(w, "ce", "a.txt").Focus(); Settle();
            for (var i = 0; i < 5; i++) Key(w, Avalonia.Input.Key.Down); // Aufwärmen
            double Mess(Key k, RawInputModifiers m, int n)
            {
                // Rechenzeit des UI-Fadens statt Wanduhr (wie T-0829c6/T-0833b): auf dem geteilten GitHub-Rechner maß die Uhr fremde Last mit
                // (Release 0.9.153: Pfeil 19,7 ms, dieselbe Taste mit Umschalt 2,2 ms). Grenze unverändert 15 ms; echtes Hängen fängt die Wanduhr nach 60 s.
                var uhr = System.Diagnostics.Stopwatch.StartNew(); var rechen = 0.0;
                for (var i = 0; i < n; i++)
                {
                    var ab = UiFadenzeit();
                    w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null);
                    Dispatcher.UIThread.RunJobs(); w.UpdateLayout();
                    rechen += UiFadenzeit() - ab;
                    Settle();
                }
                Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(60), $"hängt: {n} Tasten brauchten {uhr.Elapsed.TotalSeconds:0} s");
                return rechen / n;
            }
            var down = Mess(Avalonia.Input.Key.Down, RawInputModifiers.None, 30);
            var shift = Mess(Avalonia.Input.Key.Down, RawInputModifiers.Shift, 30);
            var ctrl = Mess(Avalonia.Input.Key.Up, RawInputModifiers.Control, 20);
            var space = Mess(Avalonia.Input.Key.Space, RawInputModifiers.Control, 20);
            var text = $"Pfeil {down:0.0} ms, Umschalt+Pfeil {shift:0.0} ms, Strg+Pfeil {ctrl:0.0} ms, Strg+Leertaste {space:0.0} ms (Mittel je Taste, 800 Einträge)";
            if (Environment.GetEnvironmentVariable("TRENDO_T0811_MESS") is { Length: > 0 } f) File.WriteAllText(f, text + Environment.NewLine);
            Assert.True(down < 15 && shift < 15 && ctrl < 15 && space < 15, text);
            Assert.Equal(31, w.CodeTreeSelection("ce").Count); // Umschalt-Bereich plus umgeschaltete
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 H1: Klick auf Überschrift, Meldung oder Statuszeile hebt die Auswahl nicht auf und startet keinen Rahmen")]
    public void H1_labels_are_not_empty_area()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.A, RawInputModifiers.Control); // setzt die Meldung „4 Einträge markiert.“
            w.Show("code"); Settle();
            var before = w.CodeTreeSelection("ce").ToList();
            Assert.Equal(4, before.Count);
            var header = w.GetLogicalDescendants().OfType<TextBlock>().First(t => t.Text == "PROJEKT");
            var msg = Find<TextBlock>(w, "ce-tree-msg") ?? throw new InvalidOperationException("keine Meldung");
            var count = Find<TextBlock>(w, "ce-tree-count") ?? throw new InvalidOperationException("keine Statuszeile");
            foreach (var t in new Control[] { header, msg, count })
            {
                var p = Center(w, t);
                w.MouseMove(p); w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle();
                Assert.Equal(before, w.CodeTreeSelection("ce"));
            }
            var hp = Center(w, header);
            w.MouseMove(hp); w.MouseDown(hp, MouseButton.Left); Settle();
            w.MouseMove(Center(w, Node(w, "ce", "b.txt")), RawInputModifiers.LeftMouseButton); Settle();
            Assert.False(w.CodeTreeBandShown("ce"), "Rahmen auf der Überschrift");
            w.MouseUp(Center(w, Node(w, "ce", "b.txt")), MouseButton.Left); Settle();
            Assert.Equal(before, w.CodeTreeSelection("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 H2: Eingabe bei Mehrfachauswahl öffnet den fokussierten Eintrag und behält die Auswahl")]
    public void H2_enter_keeps_selection()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift);
            Key(w, Avalonia.Input.Key.Enter);
            Assert.Equal(Path.Combine(proj, "b.txt"), w.CodeActiveFile);
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 H4: „Bereich markieren …“ nimmt nur, was der Baum zeigt – liegt das Ende jenseits der 800 gezeigten, sagt Trendo es und markiert nichts")]
    public void H4_range_only_visible()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 820);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Assert.Null(TryNode(w, "ce", "f810.txt")); // nicht gezeichnet
            ClickAt(w, Node(w, "ce", "a.txt"));
            Menu(w, "ce-tree-select-range");
            Find<TextBox>(w, "ce-tree-name")!.Text = "a.txt bis f810.txt"; Settle();
            Find<Button>(w, "ce-tree-select-ok")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Contains("nicht zu sehen", w.CodeTreeMessage("ce"));
            Assert.Contains("Was tun", w.CodeTreeMessage("ce"));
            Assert.Equal([Path.Combine(proj, "a.txt")], w.CodeTreeSelection("ce"));
            Find<TextBox>(w, "ce-tree-name")!.Text = "a.txt bis f005.txt"; Settle();
            Find<Button>(w, "ce-tree-select-ok")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(8, w.CodeTreeSelection("ce").Count); // a.txt, b.txt, f000–f005
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 H5: Einträge haben das Auswahl-Muster (markiert?, wählen, dazu, weg) und eine Ebene; „Nichts markiert“ wird angesagt")]
    public void H5_selection_pattern_and_announcement()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            var pa = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(Node(w, "ce", "a.txt")));
            var pm = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(Node(w, "ce", "main.py")));
            Assert.True(pa.IsSelected); Assert.False(pm.IsSelected);
            pm.AddToSelection(); Settle();
            Assert.Equal(["a.txt", "b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            pa.RemoveFromSelection(); Settle();
            Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            pm.Select(); Settle();
            Assert.Equal(["main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.True(Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(Node(w, "ce", "main.py"))).IsSelected);
            Assert.Equal("Ebene 1", AutomationProperties.GetHelpText(Node(w, "ce", "a.txt")));
            // Ansage: aus „2 markiert“ wird beim Aufheben „Nichts markiert“ (die Zeile bleibt dafür sichtbar)
            ClickAt(w, Node(w, "ce", "a.txt"), RawInputModifiers.Control);
            Assert.Equal("2 markiert", Find<TextBlock>(w, "ce-tree-count")!.Text);
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Escape); Key(w, Avalonia.Input.Key.Escape);
            var line = Find<TextBlock>(w, "ce-tree-count") ?? throw new InvalidOperationException("Statuszeile verschwunden – keine Ansage");
            Assert.Equal("Nichts markiert", line.Text);
            Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(line));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 K1 H6: Strg+Leertaste in einem Baum verschluckt nicht die Leertaste im anderen Baum")]
    public void H6_space_flag_per_tree()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            w.KeyPress(Avalonia.Input.Key.Space, RawInputModifiers.Control, PhysicalKey.None, null); Settle(); // Loslassen kommt im Code-Editor nicht mehr an
            var d = w.ProgramNew("code-ki-programm"); w.CodeAiOpenFolder(d, proj); w.Show("code-ki-programm"); Settle();
            Node(w, "ca", "src").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Space); // Leertaste auf dem Ordner = Klick: aufklappen
            Assert.NotNull(TryNode(w, "ca", Path.Combine("src", "hilfe.py")));
        }
        finally { w.Close(); }
    }
}
