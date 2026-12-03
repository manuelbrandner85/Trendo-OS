using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0812: Dateibaum Stufe 4 – Restpunkte aus T-0811. Rahmen auch rechts neben dem Namen eines Eintrags (mit/ohne Strg, Mitscrollen), Abgrenzung zu
/// Ziehen, Klick, Aufklappen und Umbenennen-Feld (Punkt 1); Strg+Umschalt+Pfeil/Pos1/Ende/Bild nimmt den Bereich zur Auswahl dazu (Punkt 2); „Bereich markieren …“
/// über mehr als 800 Einträge nennt die Grenze – auch Claude über die Brücke (Punkt 3); Fokus-Restfälle H-a/H-b/H-c mit echten Fokus-Ereignissen (Punkt 4).
/// Echte Maus- und Tastenereignisse im Headless-Fenster, echte Dateien im Testordner, echte Brücke (TrendoMcp). Ersetzt: Claude selbst (Brücke direkt,
/// Zustimmung nachgebildet) und der Bildschirm (Headless).</summary>
[Collection("Claude")]
public class T0812DateibaumRest_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static List<Button> Nodes(MainWindow w, string prefix) => [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true)];
    static Button Node(MainWindow w, string prefix, string rel) =>
        Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt; da: " + string.Join(", ", Nodes(w, prefix).Select(b => ToolTip.GetTip(b) as string)));
    static List<string> Shown(MainWindow w, string prefix) => [.. Nodes(w, prefix).Select(b => (string)ToolTip.GetTip(b)!)];
    static string[] Rel(string proj, IEnumerable<string> paths) => [.. paths.Select(p => Path.GetRelativePath(proj, p).Replace('\\', '/'))];
    static string[] Sorted(string proj, IEnumerable<string> paths) => [.. Rel(proj, paths).Order(StringComparer.Ordinal)];
    static Control? Focused(MainWindow w) => w.FocusManager?.GetFocusedElement() as Control;
    static string Describe(Control? c) => c is null ? "nichts" : $"{c.GetType().Name} „{c.Name}“";

    static void ClickAt(MainWindow w, Control c, RawInputModifiers m = RawInputModifiers.None)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle();
    }
    static void ClickPoint(MainWindow w, Point p, RawInputModifiers m = RawInputModifiers.None) { w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle(); }
    static void Key(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }

    /// <summary>Punkt im freien Bereich rechts neben dem Namen eines Eintrags (Fensterkoordinaten): 30 Bildpunkte hinter dem Namen – links von einer Bildlaufleiste.</summary>
    static Point Beside(MainWindow w, Button node)
    {
        node.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var name = (Control)node.Content!;
        var right = name.TranslatePoint(new Point(name.Bounds.Width, 0), node)!.Value.X;
        var x = right + 30;
        Assert.True(x < node.Bounds.Width - 24, $"kein freier Bereich neben dem Namen (Name bis {right}, Zeile {node.Bounds.Width})");
        return node.TranslatePoint(new Point(x, node.Bounds.Height / 2), w)!.Value;
    }
    static void Band(MainWindow w, Point from, Point to, RawInputModifiers m = RawInputModifiers.None, Action? whileDown = null)
    {
        w.MouseMove(from, m); w.MouseDown(from, MouseButton.Left, m); Settle();
        var mid = new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2);
        w.MouseMove(mid, m | RawInputModifiers.LeftMouseButton); Settle();
        w.MouseMove(to, m | RawInputModifiers.LeftMouseButton); Settle();
        whileDown?.Invoke();
        w.MouseUp(to, MouseButton.Left, m); Settle();
    }

    static string Project(string root, string name = "projekt", int extra = 0)
    {
        var proj = Path.Combine(root, name); Directory.CreateDirectory(Path.Combine(proj, "src", "tools"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
        File.WriteAllText(Path.Combine(proj, "a.txt"), "A\n");
        File.WriteAllText(Path.Combine(proj, "b.txt"), "B\n");
        File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        File.WriteAllText(Path.Combine(proj, "src", "tools", "t.py"), "t = 1\n");
        for (var i = 0; i < extra; i++) File.WriteAllText(Path.Combine(proj, $"f{i:00}.txt"), "f\n");
        return proj;
    }
    static string[] Files(string proj) => [.. Directory.EnumerateFiles(proj, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(proj, f).Replace('\\', '/')).Where(f => !f.StartsWith(".trendo", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

    static async Task<JsonObject> Call(TrendoMcp m, string tool, JsonObject? args = null)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args ?? [] } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Settle();
        return (await t)!["result"]!.AsObject();
    }
    static string Text(JsonObject r) => (string)r["content"]![0]!["text"]!;
    /// <summary>Text der Antwort, wie Claude ihn liest (JSON-Escapes wie \u00E4 aufgelöst; die Seite kann gekürzt und damit kein vollständiges JSON sein).</summary>
    static string Plain(JsonObject r) => System.Text.RegularExpressions.Regex.Unescape(Text(r));
    static async Task Ok(TrendoMcp m, string tool, JsonObject args) { var r = await Call(m, tool, args); Assert.False((bool)r["isError"]!, tool + ": " + Text(r)); }
    static JsonObject Ziel(string z) => new() { ["ziel"] = z };
    static JsonObject Feld(string z, string v) => new() { ["ziel"] = z, ["wert"] = v };

    // ───────────── Punkt 1: Rahmen rechts neben dem Namen ─────────────

    [AvaloniaFact(DisplayName = "T-0812 Punkt 1: Rahmen rechts neben dem Namen aufziehen – ohne Strg ersetzt er, mit Strg schaltet er um (auch bei Einzelauswahl); öffnet nichts, startet kein Ziehen; auch in Code mit KI")]
    public void Band_beside_name_with_and_without_ctrl()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); // wählt und öffnet a.txt
            var opened = w.CodeActiveFile; var dragBefore = w.CodeTreeDragStarted; w.CodeTreeDragBegins();
            Assert.Equal(["src", "a.txt", "b.txt", "main.py"], Shown(w, "ce"));
            var seen = false;
            Band(w, Beside(w, Node(w, "ce", "b.txt")), Beside(w, Node(w, "ce", "main.py")), whileDown: () =>
            {
                seen = w.CodeTreeBandShown("ce");
                Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce"))); // schon beim Ziehen markiert
            });
            Assert.True(seen, "Rahmen neben dem Namen war beim Ziehen nicht zu sehen");
            Assert.False(w.CodeTreeBandShown("ce"));
            Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.Equal("2 markiert", w.CodeTreeCountText("ce"));
            Assert.Equal(opened, w.CodeActiveFile); // der Rahmen öffnet nichts (auch nicht die Zeile, auf der er begann)
            Assert.Equal(dragBefore, w.CodeTreeDragStarted); // und startet kein Ziehen
            // mit Strg: schon Markiertes (b.txt) fällt weg, Neues (a.txt) kommt dazu
            Band(w, Beside(w, Node(w, "ce", "a.txt")), Beside(w, Node(w, "ce", "b.txt")), RawInputModifiers.Control);
            Assert.Equal(["a.txt", "main.py"], Sorted(proj, w.CodeTreeSelection("ce")));
            // mit Strg bei Einzelauswahl: die gewählte Datei bleibt dabei (der Druck auf die Zeile darf sie nicht vorher ersetzen)
            ClickAt(w, Node(w, "ce", "main.py"));
            Assert.Equal(["main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Band(w, Beside(w, Node(w, "ce", "a.txt")), Beside(w, Node(w, "ce", "b.txt")), RawInputModifiers.Control);
            Assert.Equal(["a.txt", "b.txt", "main.py"], Sorted(proj, w.CodeTreeSelection("ce")));
            // ohne Strg von unten nach oben: ersetzt; Anker unten, Fokus oben
            Band(w, Beside(w, Node(w, "ce", "main.py")), Beside(w, Node(w, "ce", "src")));
            Assert.Equal(["a.txt", "b.txt", "main.py", "src"], Sorted(proj, w.CodeTreeSelection("ce")));
            Assert.Equal(Path.Combine(proj, "src"), w.CodeTreeFocus("ce"));
            Assert.Contains("src", Shown(w, "ce")); Assert.DoesNotContain("src" + Path.DirectorySeparatorChar + "hilfe.py", Shown(w, "ce")); // nichts aufgeklappt
            // Code mit KI: derselbe Rahmen neben dem Namen
            var d = w.ProgramNew("code-ki-programm"); w.CodeAiOpenFolder(d, proj); w.Show("code-ki-programm"); Settle();
            Band(w, Beside(w, Node(w, "ca", "a.txt")), Beside(w, Node(w, "ca", "main.py")));
            Assert.Equal(["a.txt", "b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ca")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0812 Punkt 1: in einem langen Baum beginnt der Rahmen neben einem Namen oben und scrollt am unteren Rand mit (ohne ans Ende scrollen zu müssen)")]
    public void Band_beside_name_auto_scroll()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 70);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var sv = Node(w, "ce", "a.txt").FindAncestorOfType<ScrollViewer>()!;
            Assert.True(sv.Extent.Height > sv.Viewport.Height + 200, "Baum ist nicht länger als die Ansicht");
            Assert.Equal(0, sv.Offset.Y);
            var svTop = sv.TranslatePoint(new Point(0, 0), w)!.Value;
            var start = Beside(w, Node(w, "ce", "a.txt"));
            Assert.Equal(0, sv.Offset.Y);
            var bottom = new Point(start.X, svTop.Y + sv.Viewport.Height - 3);
            Band(w, start, bottom, whileDown: () =>
            {
                Assert.True(w.CodeTreeBandShown("ce"));
                for (var i = 0; i < 80 && sv.Offset.Y < 150; i++) { w.MouseMove(bottom, RawInputModifiers.LeftMouseButton); Thread.Sleep(10); Settle(); }
            });
            Assert.True(sv.Offset.Y >= 150, "nicht mitgescrollt: " + sv.Offset.Y);
            var sel = Rel(proj, w.CodeTreeSelection("ce"));
            Assert.Contains("a.txt", sel); Assert.Contains("f20.txt", sel); // lückenlos vom Anfang des Rahmens bis weit unter die erste Ansicht
            var shown = Shown(w, "ce"); var i0 = shown.IndexOf("a.txt");
            Assert.Equal(shown.Skip(i0).Take(sel.Length).ToArray(), sel); // in Baum-Reihenfolge, ohne Lücke
            Assert.Null(w.CodeTreeDragStarted);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0812 Punkt 1: Abgrenzung – Klick neben dem Namen wählt/öffnet wie bisher, Wackler = Klick, Ziehen auf dem Namen bleibt Ziehen, Ordner klappt auf, Umbenennen-Feld startet keinen Rahmen")]
    public void Beside_name_versus_click_drag_expand_rename()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            // Klick ohne Bewegung neben dem Namen: wie ein Klick auf den Eintrag (wählen und öffnen)
            ClickPoint(w, Beside(w, Node(w, "ce", "b.txt")));
            Assert.Equal([Path.Combine(proj, "b.txt")], w.CodeTreeSelection("ce"));
            Assert.Equal(Path.Combine(proj, "b.txt"), w.CodeActiveFile);
            Assert.False(w.CodeTreeBandShown("ce"));
            // kleiner Wackler (unter 4 Bildpunkten) neben dem Namen: Klick
            var p = Beside(w, Node(w, "ce", "main.py"));
            w.MouseMove(p); w.MouseDown(p, MouseButton.Left); w.MouseMove(p + new Point(2, 1), RawInputModifiers.LeftMouseButton); w.MouseUp(p + new Point(2, 1), MouseButton.Left); Settle();
            Assert.Equal([Path.Combine(proj, "main.py")], w.CodeTreeSelection("ce"));
            Assert.Equal(Path.Combine(proj, "main.py"), w.CodeActiveFile);
            // Ordner: Klick neben dem Namen klappt auf wie ein Klick auf den Namen
            ClickPoint(w, Beside(w, Node(w, "ce", "src")));
            Assert.Contains(Path.Combine("src", "hilfe.py"), Shown(w, "ce"));
            // Ziehen, das auf dem Namen beginnt: bleibt Ziehen und Ablegen, kein Rahmen
            ClickAt(w, Node(w, "ce", "a.txt")); w.CodeTreeDragBegins();
            var on = Center(w, Node(w, "ce", "a.txt"));
            w.MouseMove(on); w.MouseDown(on, MouseButton.Left); Settle();
            w.MouseMove(on + new Point(10, 30), RawInputModifiers.LeftMouseButton); Settle();
            Assert.False(w.CodeTreeBandShown("ce"), "Rahmen statt Ziehen");
            w.MouseUp(on + new Point(10, 30), MouseButton.Left); Settle();
            Assert.Equal(("ce", Path.Combine(proj, "a.txt")), w.CodeTreeDragStarted);
            // Umbenennen-Feld: Drücken und Ziehen darin startet keinen Rahmen und ändert die Auswahl nicht
            ClickAt(w, Node(w, "ce", "b.txt"));
            Key(w, Avalonia.Input.Key.F2);
            var tb = Find<TextBox>(w, "ce-tree-name") ?? throw new InvalidOperationException("Umbenennen-Feld fehlt");
            var tp = tb.TranslatePoint(new Point(tb.Bounds.Width - 6, tb.Bounds.Height / 2), w)!.Value;
            w.MouseMove(tp); w.MouseDown(tp, MouseButton.Left); Settle();
            w.MouseMove(tp + new Point(0, 60), RawInputModifiers.LeftMouseButton); Settle();
            Assert.False(w.CodeTreeBandShown("ce"), "Rahmen aus dem Umbenennen-Feld");
            w.MouseUp(tp + new Point(0, 60), MouseButton.Left); Settle();
            Assert.Equal([Path.Combine(proj, "b.txt")], w.CodeTreeSelection("ce"));
            Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
        }
        finally { w.Close(); }
    }

    // ───────────── Punkt 2: Strg+Umschalt nimmt den Bereich dazu ─────────────

    [AvaloniaFact(DisplayName = "T-0812 Punkt 2: Strg+Umschalt+Pfeil/Pos1/Ende/Bild nimmt den Bereich vom Anker zur Auswahl dazu, die übrige Auswahl bleibt; Umschalt allein ersetzt weiter")]
    public void Ctrl_shift_keys_add_range()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 6);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Assert.Equal(["src", "a.txt", "b.txt", "f00.txt", "f01.txt", "f02.txt", "f03.txt", "f04.txt", "f05.txt", "main.py"], Shown(w, "ce"));
            ClickAt(w, Node(w, "ce", "a.txt"));
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control); Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control); // Fokus auf f00, Auswahl bleibt a.txt
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Control); // f00 dazu, Anker f00
            Assert.Equal(["a.txt", "f00.txt"], Sorted(proj, w.CodeTreeSelection("ce")));
            const RawInputModifiers cs = RawInputModifiers.Control | RawInputModifiers.Shift;
            Key(w, Avalonia.Input.Key.Down, cs); Key(w, Avalonia.Input.Key.Down, cs);
            Assert.Equal(["a.txt", "f00.txt", "f01.txt", "f02.txt"], Sorted(proj, w.CodeTreeSelection("ce")));
            Assert.Equal(Path.Combine(proj, "f02.txt"), w.CodeTreeFocus("ce"));
            Assert.Same(Node(w, "ce", "f02.txt"), Focused(w));
            Key(w, Avalonia.Input.Key.Up, cs); // Bereich kleiner – a.txt bleibt
            Assert.Equal(["a.txt", "f00.txt", "f01.txt"], Sorted(proj, w.CodeTreeSelection("ce")));
            Key(w, Avalonia.Input.Key.End, cs);
            Assert.Equal(["a.txt", "f00.txt", "f01.txt", "f02.txt", "f03.txt", "f04.txt", "f05.txt", "main.py"], Sorted(proj, w.CodeTreeSelection("ce")));
            Assert.Equal("8 markiert", w.CodeTreeCountText("ce"));
            Key(w, Avalonia.Input.Key.Home, cs); // vom Anker f00 nach oben; der Teil unter dem Anker fällt weg, a.txt (Grundauswahl) bleibt
            Assert.Equal(["a.txt", "b.txt", "f00.txt", "src"], Sorted(proj, w.CodeTreeSelection("ce")));
            Key(w, Avalonia.Input.Key.PageDown, cs);
            var sel = Sorted(proj, w.CodeTreeSelection("ce"));
            Assert.Contains("a.txt", sel); Assert.Contains("f00.txt", sel); Assert.Contains("f01.txt", sel);
            Assert.DoesNotContain("src", sel); // Bereich jetzt vom Anker nach unten
            // eine neue Grundauswahl (Strg+Leertaste) – danach gilt sie: Strg+Umschalt nimmt von dort dazu
            ClickAt(w, Node(w, "ce", "b.txt"));
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control); Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control); Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control);
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Control); // f02 dazu
            Key(w, Avalonia.Input.Key.Up, cs);
            Assert.Equal(["b.txt", "f01.txt", "f02.txt"], Sorted(proj, w.CodeTreeSelection("ce")));
            // Umschalt allein: ersetzt die Auswahl durch den Bereich vom Anker (wie bisher)
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift); Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift);
            Assert.Equal(["f02.txt", "f03.txt"], Sorted(proj, w.CodeTreeSelection("ce")));
            // nichts auf der Platte geändert
            Assert.Equal(11, Files(proj).Length); // main, a, b, hilfe, t, f00–f05
        }
        finally { w.Close(); }
    }

    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    [AvaloniaFact(DisplayName = "T-0812 Punkt 2: Mac-Stil – ⌘+Umschalt+Pfeil nimmt den Bereich dazu; Windows-Stil: Windows-Taste+Umschalt nicht")]
    public void Mac_cmd_shift_adds_range()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w = Switch(w, "mac"); Assert.Equal("mac", MainWindow.StyleNow);
            var proj = Project(root, "p-mac");
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "src"));
            Key(w, Avalonia.Input.Key.Left); // src zu (falls offen)
            ClickAt(w, Node(w, "ce", "a.txt"));
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Meta); // Fokus b.txt
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Meta); // Fokus main.py
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Meta);
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Meta | RawInputModifiers.Shift);
            Assert.Equal(["a.txt", "b.txt", "main.py"], Sorted(proj, w.CodeTreeSelection("ce")));
            w = Switch(w, "windows");
            var proj2 = Project(root, "p-win");
            w.CodeOpenFolder(proj2); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt"));
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Meta | RawInputModifiers.Shift); // Windows-Taste: nicht unsere Taste
            Assert.Equal([Path.Combine(proj2, "a.txt")], w.CodeTreeSelection("ce"));
        }
        finally { if (MainWindow.StyleNow != "windows") w = Switch(w, "windows"); w.Close(); }
    }

    // ───────────── Punkt 3: Grenze 800 klar nennen ─────────────

    [AvaloniaFact(DisplayName = "T-0812 Punkt 3: „Bereich markieren …“ über mehr als 800 Einträge – Claude bekommt über die Brücke die Grenze („nur die ersten 800 von …“), nichts still gekürzt; Hinweis unter dem Baum, „Alle markieren“ nennt die Grenze")]
    public async Task Claude_range_beyond_800_names_limit()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 820);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Assert.Equal(800, Nodes(w, "ce").Count);
            // Hinweis unter dem Baum (Code-Editor zeigte bisher gar keinen): wie viele fehlen
            var more = Find<TextBlock>(w, "ce-tree-more") ?? throw new InvalidOperationException("kein Hinweis auf weitere Einträge im Code-Editor");
            Assert.Contains("24 weitere", more.Text);
            Assert.Contains("nur die ersten 800", more.Text);
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, "code");
            await Ok(m, "klicken", Ziel(Node(w, "ce", "a.txt").Name!));
            await Ok(m, "klicken", Ziel("ce-tree-select-range"));
            await Ok(m, "feld_setzen", Feld("ce-tree-name", "a.txt bis main.py"));
            var done = await Call(m, "klicken", Ziel("ce-tree-select-ok"));
            Assert.Contains("nur die ersten 800 von 824 sichtbaren Einträgen", Plain(done)); // schon die Antwort auf den Klick nennt die Grenze
            var page = Plain(await Call(m, "seite_lesen")); // und das Lesen der Seite – auch wenn die Liste der 800 Einträge gekürzt wird
            Assert.Contains("nur die ersten 800 von 824 sichtbaren Einträgen", page); // Claude liest die Grenze
            Assert.Contains("„main.py“ liegt dahinter", page); // main.py ist der letzte der 824 sichtbaren Einträge
            Assert.Contains("nichts markiert", w.CodeTreeMessage("ce"));
            Assert.Equal([Path.Combine(proj, "a.txt")], w.CodeTreeSelection("ce")); // nicht still bis 800 gekürzt
            // innerhalb der Grenze: wie bisher
            await Ok(m, "klicken", Ziel("ce-tree-select-range"));
            await Ok(m, "feld_setzen", Feld("ce-tree-name", "a.txt bis f05.txt"));
            await Ok(m, "klicken", Ziel("ce-tree-select-ok"));
            Assert.Equal(8, w.CodeTreeSelection("ce").Count);
            // „Alle markieren“ markiert nur die gezeichneten – und sagt es
            Assert.Contains("8 Einträge markiert", Plain(await Call(m, "seite_lesen")));
            await Ok(m, "klicken", Ziel("ce-tree-select-all"));
            Assert.Equal(800, w.CodeTreeSelection("ce").Count);
            Assert.Contains("nur die ersten 800 von 824", w.CodeTreeMessage("ce"));
            Assert.Contains("nur die ersten 800 von 824", Plain(await Call(m, "seite_lesen")));
            // Code mit KI: der Hinweis behauptet nicht mehr, der Code-Editor zeige alle (er zeigt auch höchstens 800)
            var d = w.ProgramNew("code-ki-programm"); w.CodeAiOpenFolder(d, proj); w.Show("code-ki-programm"); Settle();
            var caMore = Find<TextBlock>(w, "ca-tree-more") ?? throw new InvalidOperationException("kein Hinweis in Code mit KI");
            Assert.DoesNotContain("im Code-Editor alle", caMore.Text);
            Assert.Contains("nur die ersten 800", caMore.Text);
        }
        finally { w.Close(); }
    }

    // ───────────── Punkt 4: Fokus-Restfälle ─────────────

    [AvaloniaFact(DisplayName = "T-0812 Punkt 4 H-a: Wechselt Claude in ein anderes Dokument, landet der gemerkte Fokus nicht im gleichnamigen Feld des neuen Dokuments – Tippen ändert es nicht; bei demselben Dokument kommt er zurück")]
    public async Task Claude_opens_other_file_focus_not_in_new_document()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            const string key = "code-ki-programm";
            var d1 = w.ProgramNew(key); var d2 = w.ProgramNew(key); // zwei Dokumente, d2 ist offen
            w.Show(key); Settle();
            Assert.Same(d2, w.ProgramActive(key));
            TextBox Title() => Find<TextBox>(w, "prog-title") ?? throw new InvalidOperationException("Titelfeld fehlt");
            var t2 = Title();
            t2.Focus(); Settle();
            Assert.Same(t2, Focused(w));
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, key);
            var i1 = w.ProgramDocs(key).IndexOf(d1);
            await Ok(m, "klicken", Ziel("prog-tab-" + i1)); // Claude wechselt in das andere Dokument – die Seite wird neu gebaut
            Assert.Same(d1, w.ProgramActive(key));
            var t1 = Title();
            Assert.NotSame(t2, t1); // neues, gleichnamiges Feld
            Assert.False(Focused(w) is TextBox { Name: "prog-title" }, "Fokus im gleichnamigen Feld des neuen Dokuments: " + Describe(Focused(w)));
            Assert.False(Focused(w) is Button, "Fokus auf einem Knopf, den die Person nicht gewählt hat: " + Describe(Focused(w)));
            var t1Text = t1.Text;
            w.KeyTextInput("x"); Settle();
            Assert.Equal(t1Text, Title().Text);
            // Gegenprobe: dasselbe Dokument (Claude klickt den Reiter des offenen Dokuments, die Seite wird neu gebaut) – der Fokus kommt ins Titelfeld zurück
            Title().Focus(); Settle();
            await Ok(m, "klicken", Ziel("prog-tab-" + i1));
            Assert.Same(d1, w.ProgramActive(key));
            Assert.True(Focused(w) is TextBox { Name: "prog-title" }, "Gegenprobe: Fokus liegt auf " + Describe(Focused(w)));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0812 Punkt 4 H-b: Klickt die Person während Claude auf Zustimmung wartet in ein Feld, bleibt der Fokus danach dort (nicht im alten Feld, nicht auf einem Knopf)")]
    public async Task Person_focus_during_consent_wait_wins()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "main.py"));
            static AvaloniaEdit.Editing.TextArea Area(MainWindow w) =>
                (w.GetLogicalDescendants().OfType<AvaloniaEdit.TextEditor>().FirstOrDefault(e => e.Name == "ce-editor" && e.IsEffectivelyVisible) ?? throw new InvalidOperationException("Editor fehlt")).TextArea;
            Area(w).Focus(); Settle(); // die Person schreibt im Editor
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, "code");
            var clicked = false;
            w.ClaudeConsentOverride = _ =>
            {
                // während Claude wartet, klickt die Person mit der Maus in das Namensfeld oben
                var feld = Find<TextBox>(w, "ce-new-name") ?? throw new InvalidOperationException("Feld ce-new-name fehlt");
                ClickAt(w, feld); clicked = Focused(w) is TextBox { Name: "ce-new-name" };
                return Task.FromResult(true);
            };
            await Ok(m, "klicken", Ziel(Node(w, "ce", "b.txt").Name!)); // öffnet b.txt (anderes Dokument, ohne Zustimmung)
            Area(w).Focus(); Settle();
            await Ok(m, "klicken", Ziel("ce-tree-rename"));
            await Ok(m, "feld_setzen", Feld("ce-tree-name", "bb.txt"));
            await Ok(m, "klicken", Ziel("ce-tree-name-ok")); // fragt um Zustimmung
            Assert.True(clicked, "Klick der Person während der Wartezeit kam nicht an");
            Assert.True(File.Exists(Path.Combine(proj, "bb.txt")), w.CodeTreeMessage("ce"));
            Assert.True(Focused(w) is TextBox { Name: "ce-new-name" }, "Fokus liegt auf " + Describe(Focused(w)) + " statt im Feld, in das die Person geklickt hat");
            w.KeyTextInput("x"); Settle();
            Assert.Equal("x", Find<TextBox>(w, "ce-new-name")!.Text);
            var vorher = Files(proj);
            Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal(vorher, Files(proj));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0812 Korrektur 1: Echte Zustimmungskarte im Claude-Bereich – „Ja, machen“ per Mausklick bzw. Tab+Eingabe; danach steht der Fokus wieder im Editor bzw. im Baum (nicht „nichts“)")]
    public async Task Real_consent_card_gives_focus_back()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var proj = Project(root);
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        try
        {
            var check = w.ClaudeCheck(true); while (!check.IsCompleted) { Settle(); await Task.Delay(20); } await check;
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.ClaudeDockToggle(w.ClaudeStudioOf("code")); w.Show("code"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("code"); Settle();
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, "code", withDock: true); // Rückfragen kommen als echte Karte im Claude-Bereich, keine nachgebildete Zustimmung
            var answered = new HashSet<Button>();
            // Ein Claude-Schritt über die echte Brücke; erscheint die Zustimmungskarte, beantwortet die Person sie selbst (answer).
            async Task<JsonObject> Step(string tool, JsonObject args, Action<Button> answer)
            {
                var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } });
                for (var i = 0; i < 2000 && !t.IsCompleted; i++)
                {
                    Settle(); await Task.Delay(2);
                    if (w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "claude-consent-yes" && b.IsEffectivelyVisible) is { } yes && answered.Add(yes)) answer(yes);
                }
                if (!t.IsCompleted)
                {
                    w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "claude-consent-no")?.Press();
                    for (var i = 0; i < 200 && !t.IsCompleted; i++) { Settle(); await Task.Delay(5); }
                    Assert.Fail(tool + ": Schritt endete nicht (Antwort der Person kam nicht an)");
                }
                Settle();
                var r = (await t)!["result"]!.AsObject();
                Assert.False((bool)r["isError"]!, tool + ": " + Text(r));
                return r;
            }
            void Mouse(Button yes) => ClickAt(w, yes); // echter Mausklick: der Knopf bekommt den Fokus, die Karte verschwindet danach
            void TabEnter(Button yes) { yes.Focus(NavigationMethod.Tab); Settle(); Assert.Same(yes, Focused(w)); Key(w, Avalonia.Input.Key.Enter); }
            static AvaloniaEdit.Editing.TextArea Area(MainWindow w) =>
                (w.GetLogicalDescendants().OfType<AvaloniaEdit.TextEditor>().FirstOrDefault(e => e.Name == "ce-editor" && e.IsEffectivelyVisible) ?? throw new InvalidOperationException("Editor fehlt")).TextArea;

            // 1) Die Person schreibt im Editor; Claude benennt a.txt um; jede Rückfrage beantwortet die Person mit der Maus
            ClickAt(w, Node(w, "ce", "main.py"));
            Area(w).Focus(); Settle();
            await Step("klicken", Ziel(Node(w, "ce", "a.txt").Name!), Mouse);
            Area(w).Focus(); Settle();
            await Step("klicken", Ziel("ce-tree-rename"), Mouse);
            Assert.True(Focused(w) is AvaloniaEdit.Editing.TextArea, "Maus (Umbenennen): Fokus liegt auf " + Describe(Focused(w)) + " statt im Editor");
            await Step("feld_setzen", Feld("ce-tree-name", "a2.txt"), Mouse);
            await Step("klicken", Ziel("ce-tree-name-ok"), Mouse);
            Assert.True(File.Exists(Path.Combine(proj, "a2.txt")), w.CodeTreeMessage("ce"));
            Assert.True(answered.Count >= 1, "keine Zustimmungskarte erschienen");
            Assert.True(Focused(w) is AvaloniaEdit.Editing.TextArea, "Maus: Fokus liegt auf " + Describe(Focused(w)) + " statt im Editor");
            var n1 = answered.Count;

            // 2) Die Person steht im Baum auf b.txt; Claude benennt um; die Person bestätigt mit Tab auf „Ja, machen“ und Eingabe
            ClickAt(w, Node(w, "ce", "b.txt"));
            Assert.Same(Node(w, "ce", "b.txt"), Focused(w));
            await Step("klicken", Ziel("ce-tree-rename"), TabEnter);
            await Step("feld_setzen", Feld("ce-tree-name", "bb.txt"), TabEnter);
            await Step("klicken", Ziel("ce-tree-name-ok"), TabEnter);
            Assert.True(File.Exists(Path.Combine(proj, "bb.txt")), w.CodeTreeMessage("ce"));
            Assert.True(answered.Count > n1, "keine Zustimmungskarte erschienen (Tab+Eingabe)");
            Assert.True(Focused(w) is Button { Name: { } n } && n.StartsWith("ce-node-", StringComparison.Ordinal), "Tab+Eingabe: Fokus liegt auf " + Describe(Focused(w)) + " statt im Baum");
            var sel = w.CodeTreeSelection("ce").ToArray();
            Key(w, Avalonia.Input.Key.Down);
            Assert.NotEqual(sel, w.CodeTreeSelection("ce").ToArray()); // Pfeiltasten wirken sofort im Baum
        }
        finally { MainWindow.ClaudeStatusOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0812 Punkt 4 H-c: Klickt Claude im Baum, während die Person im Baum steht, behält die Person den Tastaturfokus im Baum – Pfeiltasten wirken sofort")]
    public async Task Claude_click_in_tree_keeps_person_tree_focus()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "b.txt"));
            Assert.Same(Node(w, "ce", "b.txt"), Focused(w));
            var folder = Path.Combine(root, "bruecke"); Directory.CreateDirectory(folder);
            var m = w.ClaudeBridgeForTest(folder, "code");
            await Ok(m, "klicken", Ziel(Node(w, "ce", "src").Name!)); // Claude klappt „src“ auf (Baum wird neu gezeichnet)
            Assert.Contains(Path.Combine("src", "hilfe.py"), Shown(w, "ce"));
            Assert.Equal([Path.Combine(proj, "src")], w.CodeTreeSelection("ce")); // Claudes Auswahl bleibt stehen
            Assert.True(Focused(w) is Button { Tag: not null } fb && fb.Name!.StartsWith("ce-node-", StringComparison.Ordinal), "Fokus nicht im Baum: " + Describe(Focused(w)));
            Assert.Same(Node(w, "ce", "b.txt"), Focused(w)); // dort, wo die Person war
            Key(w, Avalonia.Input.Key.Down);
            Assert.Equal([Path.Combine(proj, "main.py")], w.CodeTreeSelection("ce"));
            Assert.Same(Node(w, "ce", "main.py"), Focused(w));
            // Claude öffnet eine Datei per Klick im Baum: Fokus bleibt im Baum (ein Baum ist kein Dokumentfeld)
            await Ok(m, "klicken", Ziel(Node(w, "ce", "a.txt").Name!));
            Assert.Equal(Path.Combine(proj, "a.txt"), w.CodeActiveFile);
            Assert.Same(Node(w, "ce", "main.py"), Focused(w));
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Shift);
            Assert.Equal(2, w.CodeTreeSelection("ce").Count);
        }
        finally { w.Close(); }
    }
}
