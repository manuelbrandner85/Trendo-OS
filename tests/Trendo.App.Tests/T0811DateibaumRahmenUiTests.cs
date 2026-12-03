using Avalonia;
using Avalonia.Automation;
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

/// <summary>T-0811: Dateibaum Stufe 3 (Code-Editor, Code mit KI) – Auswahlrahmen mit der Maus (mit/ohne Strg, Mitscrollen am Rand, Rahmen vs. Ziehen
/// eines Eintrags, Klick ins Leere), Tastatur-Auswahl (Pfeile, Umschalt, Strg, Strg+Leertaste, Pos1/Ende, Bild auf/ab, rechts/links, Eingabe, Esc, F2, Entf),
/// Fokus folgt dem Scrollen, Bereichsauswahl für Claude ohne Zustimmung (Löschen weiter nur mit), Automatisierungs-Eigenschaften für Bildschirmleser,
/// Mac-Stil. Echte Maus- und Tastenereignisse im Headless-Fenster, echte Dateien im Testordner. Ersetzt sind: der Papierkorb (Testordner „.Papierkorb“
/// bzw. „kein Papierkorb“ über <c>RecycleBinCheck</c>) und Claude (MCP-Brücke direkt, Zustimmung nachgebildet).</summary>
[Collection("Claude")]
public class T0811DateibaumRahmen_Ui
{
    static readonly Color Gold = Color.Parse("#F5B83D");
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static List<Button> Nodes(MainWindow w, string prefix) => [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true)];
    static Button Node(MainWindow w, string prefix, string rel) =>
        Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt; da: " + string.Join(", ", Nodes(w, prefix).Select(b => ToolTip.GetTip(b) as string)));
    static Button? TryNode(MainWindow w, string prefix, string rel) => Nodes(w, prefix).FirstOrDefault(b => ToolTip.GetTip(b) as string == rel);
    static List<string> Shown(MainWindow w, string prefix) => [.. Nodes(w, prefix).Select(b => (string)ToolTip.GetTip(b)!)];
    static string[] Rel(string proj, IEnumerable<string> paths) => [.. paths.Select(p => Path.GetRelativePath(proj, p).Replace('\\', '/'))];

    static void ClickAt(MainWindow w, Control c, RawInputModifiers m = RawInputModifiers.None)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Settle();
    }
    static void Key(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }
    static Control? Focused(MainWindow w) => w.FocusManager?.GetFocusedElement() as Control;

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

    /// <summary>Punkt im leeren Bereich unter dem letzten Eintrag (Fensterkoordinaten).</summary>
    static Point Below(MainWindow w, string prefix)
    {
        var last = Nodes(w, prefix)[^1];
        var p = last.TranslatePoint(new Point(40, last.Bounds.Height + 16), w)!.Value; // Korrektur 1: im freien Streifen unter dem letzten Eintrag
        var host = w.GetLogicalDescendants().OfType<Control>().First(c => c.Name == (prefix == "ce" ? "ce-explorer" : "ca-tree-card"));
        var hb = host.TranslatePoint(new Point(0, 0), w)!.Value;
        Assert.True(p.Y < hb.Y + host.Bounds.Height - 4, "kein leerer Bereich unter dem letzten Eintrag");
        return p;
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
    static Color BorderOf(Button b) => b.BorderBrush is ISolidColorBrush sb ? sb.Color : default;

    [AvaloniaFact(DisplayName = "T-0811 Punkt 1: Rahmen im leeren Bereich aufziehen markiert alle berührten Einträge (Dunkel-Gold, halbtransparent); mit Strg dazu/umschalten; öffnet nichts")]
    public void Band_with_and_without_ctrl()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); // wählt und öffnet a.txt (wie bisher)
            var opened = w.CodeActiveFile;
            Assert.Equal(["src", "a.txt", "b.txt", "main.py"], Shown(w, "ce"));
            // ohne Strg: von unterhalb des letzten Eintrags hinauf bis „b.txt“
            var seen = false; Border? band = null;
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "b.txt")), whileDown: () =>
            {
                band = Find<Border>(w, "ce-tree-band"); seen = band is not null && w.CodeTreeBandShown("ce");
                Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce"))); // schon beim Ziehen markiert
            });
            Assert.True(seen, "Rahmen war beim Ziehen nicht zu sehen");
            var fill = Assert.IsAssignableFrom<ISolidColorBrush>(band!.Background).Color;
            Assert.True(fill.A is > 0 and < 255 && fill.R > fill.B, "Rahmen nicht halbtransparent Dunkel-Gold: " + fill);
            Assert.Equal(Gold, Assert.IsAssignableFrom<ISolidColorBrush>(band.BorderBrush).Color);
            Assert.False(w.CodeTreeBandShown("ce"));
            Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.Equal(Gold, BorderOf(Node(w, "ce", "b.txt"))); Assert.Equal(Gold, BorderOf(Node(w, "ce", "main.py")));
            Assert.NotEqual(Gold, BorderOf(Node(w, "ce", "a.txt")));
            Assert.Equal("2 markiert", w.CodeTreeCountText("ce"));
            Assert.Equal(opened, w.CodeActiveFile); // der Rahmen öffnet nichts
            // mit Strg über schon Markiertes: schaltet es weg (Korrektur 1: Rahmen nur noch aus der Baumfläche, nicht von der Überschrift)
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "main.py")), RawInputModifiers.Control);
            Assert.Equal(["b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.NotEqual(Gold, BorderOf(Node(w, "ce", "main.py")));
            Assert.Equal("1 markiert", w.CodeTreeCountText("ce"));
            // mit Strg bis „src“: Neues kommt dazu, schon Markiertes (b.txt) fällt weg
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "src")), RawInputModifiers.Control);
            Assert.Equal(["src", "a.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.Equal("3 markiert", w.CodeTreeCountText("ce"));
            // ohne Strg: ersetzt die Auswahl
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "a.txt")));
            Assert.Equal(["a.txt", "b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            // Code mit KI: derselbe Rahmen
            var d = w.ProgramNew("code-ki-programm"); w.CodeAiOpenFolder(d, proj); w.Show("code-ki-programm"); Settle();
            Band(w, Below(w, "ca"), Center(w, Node(w, "ca", "a.txt")));
            Assert.Equal(["a.txt", "b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ca")));
            Assert.Equal("3 markiert", w.CodeTreeCountText("ca"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 1: Ziehen, das auf einem Eintrag beginnt, bleibt Ziehen/Ablegen (kein Rahmen); Klick ohne Bewegung ins Leere hebt die Auswahl auf")]
    public void Band_versus_drag_and_empty_click()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt")); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            // Ziehen beginnt auf „b.txt“: das bestehende Ziehen startet, kein Rahmen, Auswahl bleibt
            var node = Node(w, "ce", "b.txt"); var p = Center(w, node);
            w.MouseMove(p); w.MouseDown(p, MouseButton.Left); Settle();
            w.MouseMove(p + new Point(10, 40), RawInputModifiers.LeftMouseButton); Settle();
            Assert.False(w.CodeTreeBandShown("ce"), "Rahmen statt Ziehen");
            w.MouseUp(p + new Point(10, 40), MouseButton.Left); Settle();
            Assert.Equal(("ce", Path.Combine(proj, "b.txt")), w.CodeTreeDragStarted);
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            // Rahmen im Leeren startet kein Ziehen
            var before = w.CodeTreeDragStarted; w.CodeTreeDragBegins();
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "main.py")));
            Assert.Equal(before, w.CodeTreeDragStarted);
            Assert.Equal(["main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            // Klick ohne Bewegung ins Leere: Auswahl aufgehoben, nichts mehr golden, Statuszeile leer
            var below = Below(w, "ce");
            w.MouseMove(below); w.MouseDown(below, MouseButton.Left); w.MouseUp(below, MouseButton.Left); Settle();
            Assert.Empty(w.CodeTreeSelection("ce"));
            Assert.All(Shown(w, "ce"), r => Assert.NotEqual(Gold, BorderOf(Node(w, "ce", r))));
            Assert.Equal("", w.CodeTreeCountText("ce"));
            Assert.Equal("Nichts markiert", Find<TextBlock>(w, "ce-tree-count")?.Text); // Korrektur 1 (H5): die Zeile sagt es an, bis neu gezeichnet wird
            // ein kleiner Wackler (unter der Schwelle) gilt noch als Klick
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "a.txt")));
            below = Below(w, "ce");
            w.MouseMove(below); w.MouseDown(below, MouseButton.Left); w.MouseMove(below + new Point(2, 1), RawInputModifiers.LeftMouseButton); w.MouseUp(below + new Point(2, 1), MouseButton.Left); Settle();
            Assert.Empty(w.CodeTreeSelection("ce"));
            // danach wie gewohnt: Klick auf einen Eintrag wählt und öffnet ihn
            ClickAt(w, Node(w, "ce", "main.py"));
            Assert.Equal([Path.Combine(proj, "main.py")], w.CodeTreeSelection("ce"));
            Assert.Equal(Path.Combine(proj, "main.py"), w.CodeActiveFile);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 1: Rahmen an den unteren Rand ziehen scrollt den Baum mit und markiert, was dabei sichtbar wird")]
    public void Band_auto_scroll()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 70);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var sv = Node(w, "ce", "a.txt").FindAncestorOfType<ScrollViewer>()!;
            Assert.True(sv.Extent.Height > sv.Viewport.Height + 200, "Baum ist nicht länger als die Ansicht");
            Assert.Equal(0, sv.Offset.Y);
            // Korrektur 1: Rahmen nur aus der Baumfläche – ans Ende scrollen, im freien Streifen unter dem letzten Eintrag beginnen
            sv.Offset = new Vector(0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height)); Settle(); w.UpdateLayout(); Settle();
            var endOff = sv.Offset.Y;
            Assert.True(endOff > 200);
            var hidden = Nodes(w, "ce").First(b => b.TranslatePoint(new Point(0, 0), sv)!.Value.Y < -40);
            var hiddenRel = (string)ToolTip.GetTip(hidden)!;
            var svTop = sv.TranslatePoint(new Point(0, 0), w)!.Value;
            var start = Below(w, "ce");
            Assert.True(start.Y < svTop.Y + sv.Viewport.Height, "Streifen nicht sichtbar");
            var top = new Point(svTop.X + 60, svTop.Y + 2);
            var bottom = new Point(svTop.X + 60, svTop.Y + sv.Viewport.Height - 3);
            double upOff = -1;
            Band(w, start, top, whileDown: () =>
            {
                Assert.True(w.CodeTreeBandShown("ce"));
                                for (var i = 0; i < 60 && !w.CodeTreeSelection("ce").Any(x => x.EndsWith(hiddenRel, StringComparison.OrdinalIgnoreCase)); i++)
                { w.MouseMove(top, RawInputModifiers.LeftMouseButton); Thread.Sleep(20); Settle(); }
                upOff = sv.Offset.Y;
                var sel = Rel(proj, w.CodeTreeSelection("ce"));
                Assert.Contains(hiddenRel, sel);
                Assert.Equal("main.py", sel[^1]); // bis zum Anfang des Rahmens (letzter Eintrag)
                var all = Shown(w, "ce"); var k = all.IndexOf(sel[0]);
                Assert.Equal(all.Skip(k).Take(sel.Length), sel); // lückenlos in Baum-Reihenfolge
                for (var i = 0; i < 10; i++) { w.MouseMove(bottom, RawInputModifiers.LeftMouseButton); Thread.Sleep(20); Settle(); } // und wieder nach unten
            });
            Assert.True(upOff < endOff, "nicht nach oben mitgescrollt");
            Assert.True(sv.Offset.Y > upOff, "nicht nach unten mitgescrollt");
            var shownAll = Shown(w, "ce");
            Assert.Contains(hiddenRel, shownAll);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 2: Pfeile bewegen Fokus und Auswahl, Umschalt erweitert/verkleinert vom Anker, Strg bewegt nur den Fokus, Strg+Leertaste schaltet um, Pos1/Ende, Esc")]
    public void Keys_focus_range_toggle()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        string P(string rel) => Path.Combine(proj, rel.Replace('/', Path.DirectorySeparatorChar));
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            ClickAt(w, Node(w, "ce", "a.txt"));
            Node(w, "ce", "a.txt").Focus(); Settle();
            Assert.Equal(P("a.txt"), w.CodeTreeFocus("ce"));
            Key(w, Avalonia.Input.Key.Down);
            Assert.Equal(P("b.txt"), w.CodeTreeFocus("ce"));
            Assert.Equal([P("b.txt")], w.CodeTreeSelection("ce"));
            Assert.Same(Node(w, "ce", "b.txt"), Focused(w)); // Tastatur-Fokus liegt auf dem Eintrag
            Assert.True(Node(w, "ce", "b.txt").Classes.Contains("ct-fokus"), "kein sichtbarer Fokusrahmen");
            Assert.False(Node(w, "ce", "a.txt").Classes.Contains("ct-fokus"));
            Assert.NotEqual(default, BorderOf(Node(w, "ce", "b.txt")));
            // Umschalt: Bereich vom Anker (b.txt) aus, erweitern und verkleinern
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift);
            Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Shift);
            Assert.Equal(["b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            Key(w, Avalonia.Input.Key.Up, RawInputModifiers.Shift);
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.Equal("2 markiert", w.CodeTreeCountText("ce"));
            // Strg+Pfeil: nur der Fokus wandert, die Markierung bleibt; Fokusrahmen getrennt von der Markierung
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control);
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control);
            Assert.Equal(P("main.py"), w.CodeTreeFocus("ce"));
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.True(Node(w, "ce", "main.py").Classes.Contains("ct-fokus"));
            Assert.False(Node(w, "ce", "main.py").Classes.Contains("ct-markiert"));
            Assert.NotEqual(Gold, BorderOf(Node(w, "ce", "main.py")));
            // Strg+Leertaste schaltet den fokussierten Eintrag um
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Control);
            Assert.Equal(["a.txt", "b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Assert.True(Node(w, "ce", "main.py").Classes.Contains("ct-markiert") && Node(w, "ce", "main.py").Classes.Contains("ct-fokus"));
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Control);
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            // Pos1 / Ende, Umschalt+Pos1 / Umschalt+Ende
            Key(w, Avalonia.Input.Key.Home);
            Assert.Equal(P("src"), w.CodeTreeFocus("ce")); Assert.Equal([P("src")], w.CodeTreeSelection("ce"));
            Key(w, Avalonia.Input.Key.End, RawInputModifiers.Shift);
            Assert.Equal(Shown(w, "ce"), Rel(proj, w.CodeTreeSelection("ce")));
            Key(w, Avalonia.Input.Key.End);
            Assert.Equal([P("main.py")], w.CodeTreeSelection("ce"));
            Key(w, Avalonia.Input.Key.Home, RawInputModifiers.Shift);
            Assert.Equal(Shown(w, "ce"), Rel(proj, w.CodeTreeSelection("ce")));
            Assert.Equal(P("src"), w.CodeTreeFocus("ce"));
            // Bild ab/auf (wenige Einträge: bis ans Ende bzw. an den Anfang)
            Key(w, Avalonia.Input.Key.PageDown);
            Assert.Equal(P("main.py"), w.CodeTreeFocus("ce"));
            Key(w, Avalonia.Input.Key.PageUp, RawInputModifiers.Shift);
            Assert.Equal(Shown(w, "ce"), Rel(proj, w.CodeTreeSelection("ce")));
            // Esc: erst die Mehrfachauswahl weg (der fokussierte bleibt gewählt), dann ganz
            Key(w, Avalonia.Input.Key.Escape);
            Assert.Single(w.CodeTreeSelection("ce"));
            Key(w, Avalonia.Input.Key.Escape);
            Assert.Empty(w.CodeTreeSelection("ce"));
            Assert.Equal(P("src"), w.CodeTreeFocus("ce")); // der Fokus bleibt
            // Pfeil nach Esc: wählt wieder von dort aus
            Key(w, Avalonia.Input.Key.Down);
            Assert.Equal([P("a.txt")], w.CodeTreeSelection("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 2: Pfeil rechts/links klappt auf/zu bzw. springt zum ersten Eintrag/Eltern-Ordner, Eingabe öffnet bzw. klappt; Fokus bleibt nach dem Neuzeichnen")]
    public void Keys_right_left_enter()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        string P(string rel) => Path.Combine(proj, rel.Replace('/', Path.DirectorySeparatorChar));
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Assert.Null(TryNode(w, "ce", Path.Combine("src", "hilfe.py")));
            Node(w, "ce", "src").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Right); // zu → auf
            Assert.NotNull(TryNode(w, "ce", Path.Combine("src", "hilfe.py")));
            Assert.Equal(P("src"), w.CodeTreeFocus("ce"));
            Assert.Same(Node(w, "ce", "src"), Focused(w)); // neuer Knopf nach dem Neuzeichnen hat den Fokus
            Key(w, Avalonia.Input.Key.Right); // auf → erster Eintrag darin
            Assert.Equal(P("src/tools"), w.CodeTreeFocus("ce"));
            Key(w, Avalonia.Input.Key.Left); // Unterordner zu → Eltern-Ordner
            Assert.Equal(P("src"), w.CodeTreeFocus("ce"));
            Key(w, Avalonia.Input.Key.Down); Key(w, Avalonia.Input.Key.Down);
            Assert.Equal(P("src/hilfe.py"), w.CodeTreeFocus("ce")); // über den zugeklappten Unterordner hinweg
            Key(w, Avalonia.Input.Key.Left); // Datei → Eltern-Ordner
            Assert.Equal(P("src"), w.CodeTreeFocus("ce"));
            Key(w, Avalonia.Input.Key.Left); // auf → zu
            Assert.Null(TryNode(w, "ce", Path.Combine("src", "hilfe.py")));
            Assert.Same(Node(w, "ce", "src"), Focused(w));
            // Eingabe auf einem Ordner klappt auf und wieder zu
            Key(w, Avalonia.Input.Key.Enter);
            Assert.NotNull(TryNode(w, "ce", Path.Combine("src", "hilfe.py")));
            Key(w, Avalonia.Input.Key.Enter);
            Assert.Null(TryNode(w, "ce", Path.Combine("src", "hilfe.py")));
            // Eingabe auf einer Datei öffnet sie (beim Öffnen des Projekts ist main.py schon offen)
            var before = w.CodeActiveFile;
            Assert.Equal(P("main.py"), before);
            Key(w, Avalonia.Input.Key.Down); Key(w, Avalonia.Input.Key.Down);
            Assert.Equal(P("b.txt"), w.CodeTreeFocus("ce"));
            Assert.Equal(before, w.CodeActiveFile); // Pfeile allein öffnen nichts
            Key(w, Avalonia.Input.Key.Enter);
            Assert.Equal(P("b.txt"), w.CodeActiveFile);
            // „Code mit KI“: dieselben Tasten
            var d = w.ProgramNew("code-ki-programm"); w.CodeAiOpenFolder(d, proj); w.Show("code-ki-programm"); Settle();
            Node(w, "ca", "src").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Right);
            Assert.NotNull(TryNode(w, "ca", Path.Combine("src", "hilfe.py")));
            Key(w, Avalonia.Input.Key.Right); Key(w, Avalonia.Input.Key.Down);
            Assert.Equal(P("src/hilfe.py"), w.CodeTreeFocus("ca"));
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift);
            Assert.Equal(["src/hilfe.py", "a.txt"], Rel(proj, w.CodeTreeSelection("ca")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 2: Entf = Papierkorb für die Auswahl (ohne Papierkorb mit Rückfrage), F2 nur bei einem Eintrag")]
    public void Keys_delete_and_f2()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        string P(string rel) => Path.Combine(proj, rel.Replace('/', Path.DirectorySeparatorChar));
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift); // a.txt + b.txt
            Assert.Equal(["a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            Key(w, Avalonia.Input.Key.F2); // mehrere: kein Umbenennen
            Assert.Null(w.CodeTreeAsk("ce"));
            // ohne Papierkorb: Rückfrage, nichts gelöscht
            w.CodeTreeFiles.RecycleBinCheck = _ => false;
            Key(w, Avalonia.Input.Key.Delete);
            Assert.Equal("endgueltig", w.CodeTreeAsk("ce"));
            Assert.True(File.Exists(P("a.txt")) && File.Exists(P("b.txt")));
            Assert.Contains("Was tun", w.CodeTreeMessage("ce"));
            Find<Button>(w, "ce-tree-nuke-no")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.True(File.Exists(P("a.txt")) && File.Exists(P("b.txt")));
            // mit Papierkorb: beide in den Papierkorb, ein Rückgängig-Schritt
            w.CodeTreeFiles.RecycleBinCheck = null;
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Shift);
            Key(w, Avalonia.Input.Key.Delete);
            Assert.False(File.Exists(P("a.txt")) || File.Exists(P("b.txt")), w.CodeTreeMessage("ce"));
            Assert.Equal("Löschen von 2 Einträgen", w.CodeTreeUndoLabel(proj));
            // F2 bei einem Eintrag: Umbenennen-Feld; Esc im Feld bricht ab
            Node(w, "ce", "main.py").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Up); Key(w, Avalonia.Input.Key.Down); // Fokus und Auswahl per Tastatur auf main.py
            Assert.Equal([P("main.py")], w.CodeTreeSelection("ce"));
            Key(w, Avalonia.Input.Key.F2);
            Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
            Assert.Equal("ce-tree-name", Focused(w)?.Name);
            Key(w, Avalonia.Input.Key.Escape);
            Assert.Null(w.CodeTreeAsk("ce"));
            Assert.True(File.Exists(P("main.py")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 2: Fokus folgt dem Scrollen – Ende, Bild ab und Pfeile halten den fokussierten Eintrag sichtbar")]
    public void Focus_stays_visible()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root, extra: 70);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var sv = Node(w, "ce", "a.txt").FindAncestorOfType<ScrollViewer>()!;
            bool Visible(string rel) { var b = Node(w, "ce", rel); var y = b.TranslatePoint(new Point(0, 0), sv)!.Value.Y; return y >= -0.5 && y + b.Bounds.Height <= sv.Viewport.Height + 0.5; }
            string Rf() => Path.GetRelativePath(proj, w.CodeTreeFocus("ce")!);
            Node(w, "ce", "src").Focus(); Settle();
            Key(w, Avalonia.Input.Key.End);
            Assert.Equal("main.py", Rf());
            Assert.True(sv.Offset.Y > 0); Assert.True(Visible("main.py"), "Ende: nicht sichtbar");
            Key(w, Avalonia.Input.Key.Home);
            Assert.True(Visible("src"), "Pos1: nicht sichtbar");
            var shown = Shown(w, "ce");
            Key(w, Avalonia.Input.Key.PageDown);
            var i1 = shown.IndexOf(Rf());
            Assert.True(i1 > 3, "Bild ab ging nur " + i1 + " weiter");
            Assert.True(Visible(Rf()));
            Key(w, Avalonia.Input.Key.PageDown);
            var i2 = shown.IndexOf(Rf());
            Assert.True(i2 > i1); Assert.True(Visible(Rf()), "Bild ab: nicht sichtbar");
            for (var i = 0; i < 25; i++) Key(w, Avalonia.Input.Key.Down);
            Assert.True(Visible(Rf()), "Pfeil: nicht sichtbar");
            Key(w, Avalonia.Input.Key.PageUp);
            Assert.True(shown.IndexOf(Rf()) < i2 + 25); Assert.True(Visible(Rf()));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 3: Claude markiert einen Bereich („src/hilfe.py bis b.txt“) ohne Zustimmung – Löschen danach weiter nur mit Zustimmung")]
    public async Task Claude_range_select()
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
            Assert.Contains("ca-tree-select-range", Text(await Call(m, "seite_lesen")));
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select-range"))));
            Assert.Equal("bereich", w.CodeTreeAsk("ca"));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "src/hilfe.py bis b.txt" })));
            var r = await Call(m, "klicken", Ziel("ca-tree-select-ok"));
            Assert.False(Failed(r), Text(r)); Assert.Empty(asks);
            Assert.Equal(["src/hilfe.py", "a.txt", "b.txt"], Rel(proj, w.CodeTreeSelection("ca"))); // „src“ wurde dafür aufgeklappt
            Assert.NotNull(TryNode(w, "ca", Path.Combine("src", "hilfe.py")));
            Assert.Contains("3 Einträge markiert", w.CodeTreeMessage("ca"));
            Assert.Equal("3 markiert", w.CodeTreeCountText("ca"));
            // falsche Eingabe: verständliche Meldung, Auswahl bleibt
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-select-range"))));
            Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = "ca-tree-name", ["wert"] = "nur-eins.txt" })));
            await Call(m, "klicken", Ziel("ca-tree-select-ok"));
            Assert.Contains("Was tun", w.CodeTreeMessage("ca"));
            Assert.Equal(3, w.CodeTreeSelection("ca").Count);
            Assert.False(Failed(await Call(m, "klicken", Ziel("ca-tree-name-cancel"))));
            // Löschen der markierten: ohne Ja bleibt alles; Zustimmungstext nennt die Anzahl
            r = await Call(m, "klicken", Ziel("ca-tree-delete"));
            Assert.True(Failed(r), "Löschen lief ohne Zustimmung: " + Text(r)); Assert.Single(asks);
            Assert.Contains("3 Einträge", asks[0]);
            Assert.True(File.Exists(Path.Combine(proj, "a.txt")) && File.Exists(Path.Combine(proj, "b.txt")) && File.Exists(Path.Combine(proj, "src", "hilfe.py")));
            yes = true; r = await Call(m, "klicken", Ziel("ca-tree-delete"));
            Assert.False(Failed(r), Text(r));
            Assert.False(File.Exists(Path.Combine(proj, "a.txt")) || File.Exists(Path.Combine(proj, "b.txt")), w.CodeTreeMessage("ca"));
            Assert.True(ClaudeActions.NeedsConsent("Löschen", "ca-tree-delete", false)); Assert.False(ClaudeActions.NeedsConsent("Markieren", "ca-tree-select-ok", false));
            Assert.False(ClaudeActions.NeedsConsent("Bereich markieren …", "ca-tree-select-range", false));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 4: Bildschirmleser – Name, Art, Zustand (markiert/fokussiert), Position je Eintrag; Baum meldet die Anzahl; Statuszeile „2 markiert“")]
    public void Automation_properties()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var a = Node(w, "ce", "a.txt"); var src = Node(w, "ce", "src");
            Assert.Equal("a.txt, Datei", AutomationProperties.GetName(a));
            Assert.Equal("src, Ordner, zugeklappt", AutomationProperties.GetName(src));
            Assert.Equal(2, AutomationProperties.GetPositionInSet(a)); Assert.Equal(4, AutomationProperties.GetSizeOfSet(a));
            Assert.Equal("Dateibaum", AutomationProperties.GetName(w.Find<Border>("ce-explorer")));
            ClickAt(w, a); ClickAt(w, Node(w, "ce", "b.txt"), RawInputModifiers.Control);
            Assert.Equal("markiert", AutomationProperties.GetItemStatus(Node(w, "ce", "a.txt")));
            Assert.Equal("markiert, fokussiert", AutomationProperties.GetItemStatus(Node(w, "ce", "b.txt")));
            Assert.Equal("", AutomationProperties.GetItemStatus(Node(w, "ce", "main.py")) ?? "");
            Assert.Equal("2 markiert", AutomationProperties.GetItemStatus(w.Find<Border>("ce-explorer")));
            var count = Find<TextBlock>(w, "ce-tree-count")!;
            Assert.Equal("2 markiert", count.Text);
            Assert.Equal(Avalonia.Automation.AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(count));
            // Fokus allein (Strg+Pfeil) heißt „fokussiert“
            Node(w, "ce", "b.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Control);
            Assert.Equal("fokussiert", AutomationProperties.GetItemStatus(Node(w, "ce", "main.py")));
            Assert.Equal("markiert", AutomationProperties.GetItemStatus(Node(w, "ce", "b.txt")));
            // Name im Automatisierungsbaum (wie ihn ein Bildschirmleser bekommt)
            var peer = Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(Node(w, "ce", "main.py"));
            Assert.Equal("main.py, Datei", peer.GetName());
            Key(w, Avalonia.Input.Key.Escape); Key(w, Avalonia.Input.Key.Escape);
            Assert.Equal("Nichts markiert", AutomationProperties.GetItemStatus(w.Find<Border>("ce-explorer")));
        }
        finally { w.Close(); }
    }

    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    [AvaloniaFact(DisplayName = "T-0811 Punkt 5: Mac-Stil – ⌘+Pfeil bewegt nur den Fokus, ⌘+Leertaste schaltet um, ⌘ beim Rahmen schaltet um; Windows-Stil: Windows-Taste nicht")]
    public void Mac_cmd_keys()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w = Switch(w, "mac"); Assert.Equal("mac", MainWindow.StyleNow);
            var proj = Project(root, "p-mac");
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Down); // b.txt gewählt
            Key(w, Avalonia.Input.Key.Down, RawInputModifiers.Meta);
            Assert.Equal(Path.Combine(proj, "main.py"), w.CodeTreeFocus("ce"));
            Assert.Equal([Path.Combine(proj, "b.txt")], w.CodeTreeSelection("ce"));
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Meta);
            Assert.Equal(["b.txt", "main.py"], Rel(proj, w.CodeTreeSelection("ce")));
            Band(w, Below(w, "ce"), Center(w, Node(w, "ce", "main.py")), RawInputModifiers.Meta); // ⌘ beim Rahmen schaltet um (Korrektur 1: aus der Baumfläche)
            Assert.Equal(["b.txt"], Rel(proj, w.CodeTreeSelection("ce")));
            w = Switch(w, "windows");
            var proj2 = Project(root, "p-win");
            w.CodeOpenFolder(proj2); w.Show("code"); Settle();
            Node(w, "ce", "a.txt").Focus(); Settle();
            Key(w, Avalonia.Input.Key.Down);
            Key(w, Avalonia.Input.Key.Space, RawInputModifiers.Meta); // Windows-Taste + Leertaste: keine Umschaltung
            Assert.Equal([Path.Combine(proj2, "b.txt")], w.CodeTreeSelection("ce"));
        }
        finally { if (MainWindow.StyleNow != "windows") w = Switch(w, "windows"); w.Close(); }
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
}
