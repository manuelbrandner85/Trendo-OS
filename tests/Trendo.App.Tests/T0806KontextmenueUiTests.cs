using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0806 (T-0775 N1/N2): Rechtsklick im Brief und Kontextmenü im Dateibaum (Code-Editor, Code mit KI) – echte Rechtsklicks im Fenster
/// (Avalonia Headless), echte Dateien im Testordner, dieselben Befehle wie Menüleiste und Tastenkürzel, Claude erreicht die Einträge.
/// Ersetzt sind nur: Claude (nachgebildete Antwort) und die Fensterdarstellung (headless).</summary>
[Collection("Claude")]
public class T0806Kontextmenue_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    static async Task Run(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } await t; }
    static T Get<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);

    /// <summary>Echter Rechtsklick (Maus rechts runter/hoch) auf das Element; gibt das geöffnete Menü zurück.</summary>
    static ContextMenu RightClick(MainWindow w, Control c)
    {
        c.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, c);
        var hit = w.InputHitTest(p) as Visual;
        Assert.True(hit is not null && (hit == c || hit.GetVisualAncestors().Contains(c)), $"{c.Name}: an der Stelle liegt {hit?.GetType().Name} {(hit as Control)?.Name}");
        w.MouseMove(p); w.MouseDown(p, MouseButton.Right); w.MouseUp(p, MouseButton.Right); Settle();
        var menu = c.GetSelfAndLogicalAncestors().OfType<Control>().Select(a => a.ContextMenu).FirstOrDefault(m => m is not null) ?? throw new InvalidOperationException("kein Rechtsklick-Menü an " + c.Name);
        Assert.True(menu.IsOpen, "Rechtsklick hat das Menü an " + c.Name + " nicht geöffnet");
        return menu;
    }
    static MenuItem Item(ContextMenu m, string name) => m.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == name) ?? throw new InvalidOperationException($"{name} fehlt; da: " + string.Join(", ", m.Items.OfType<MenuItem>().Select(x => x.Name)));
    static void Click(ContextMenu m, string name) { var mi = Item(m, name); Assert.True(mi.IsEnabled, name + " ist gesperrt"); mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); m.Close(); Settle(); }
    static string Keys(MenuItem mi) => (mi.Header as Grid)?.Children.OfType<TextBlock>().FirstOrDefault(t => t.Name == "menu-keys")?.Text ?? "";

    static void Letter(MainWindow w) { w.Show("brief"); Settle(); w.Find<Button>("letter-wiz-tab-3").Press(); Settle(); }

    /// <summary>Kleines echtes Hunspell-Wörterbuch an der Stelle, an der Trendo das LibreOffice-Wörterbuch sucht (das deutsche Wörterbuch fehlt auf diesem PC).</summary>
    static void MiniDictionary(string root)
    {
        var dst = Path.Combine(root, "werkzeuge", "libreoffice", "App", "libreoffice", "share", "extensions", "dict-de"); Directory.CreateDirectory(dst);
        File.WriteAllText(Path.Combine(dst, "de_DE_frami.aff"), "SET UTF-8\nTRY esianrtolcdugmphbyfvkwzäöüßESIANRTOLCDUGMPHBYFVKWZÄÖÜ\n");
        var words = new[] { "Vielen", "Danke", "Dank", "für", "Ihre", "Mühe", "Hallo", "Welt", "Grüße", "Kündigung", "zum", "Monat", "vom" };
        File.WriteAllText(Path.Combine(dst, "de_DE_frami.dic"), words.Length + "\n" + string.Join("\n", words) + "\n");
    }

    [AvaloniaFact(DisplayName = "T-0806 N1: Rechtsklick im Brief – Ausschneiden/Kopieren gesperrt ohne Markierung, Einfügen gesperrt bei leerer Zwischenablage; Kopieren, Alles markieren, Einfügen wirken wie Strg+C/A/V; gleiche Befehle wie die Menüleiste")]
    public async Task Letter_menu_clipboard()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Letter(w);
            var body = Get<TextBox>(w, "letter-body");
            body.Text = "Hallo Welt"; Settle();
            await w.Clipboard!.ClearAsync(); Settle();
            var m = RightClick(w, body);
            await Run(Task.Delay(50)); Settle(); // Zwischenablage wird beim Öffnen gelesen
            m = body.ContextMenu!;
            Assert.False(Item(m, "letter-body-ctx-edit-cut").IsEnabled, "Ausschneiden ohne Markierung muss gesperrt sein");
            Assert.False(Item(m, "letter-body-ctx-edit-copy").IsEnabled, "Kopieren ohne Markierung muss gesperrt sein");
            Assert.False(Item(m, "letter-body-ctx-edit-paste").IsEnabled, "Einfügen bei leerer Zwischenablage muss gesperrt sein");
            Assert.True(Item(m, "letter-body-ctx-edit-selectall").IsEnabled);
            Assert.True(Item(m, "letter-body-ctx-check").IsVisible); // fachlich: Brief prüfen
            Assert.Equal("Strg+C", Keys(Item(m, "letter-body-ctx-edit-copy"))); Assert.Equal("Strg+A", Keys(Item(m, "letter-body-ctx-edit-selectall")));
            m.Close(); Settle();

            // echter Rechtsklick setzt die Schreibmarke an die Klickstelle (wie in Word) und hebt eine Markierung außerhalb auf
            body.SelectionStart = 6; body.SelectionEnd = 10; Settle();
            m = RightClick(w, body);
            Assert.Equal(body.SelectionStart, body.SelectionEnd); Assert.InRange(body.CaretIndex, 1, 6); // Klick bei ~40 px liegt in „Hallo“
            m.Close(); Settle();
            body.SelectionStart = 6; body.SelectionEnd = 10; Settle(); // „Welt“
            body.Focus(); body.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = Control.ContextRequestedEvent }); Settle(); // Menütaste: Markierung bleibt
            m = body.ContextMenu!; Assert.True(m.IsOpen);
            Assert.Equal("Welt", body.SelectedText);
            Click(m, "letter-body-ctx-edit-copy");
            await Run(Task.Delay(100)); Settle();
            Assert.Equal("Welt", await w.Clipboard!.TryGetTextAsync());
            m = RightClick(w, body); await Run(Task.Delay(50)); Settle();
            Assert.True(Item(body.ContextMenu!, "letter-body-ctx-edit-paste").IsEnabled, "Einfügen mit Text in der Zwischenablage");
            Click(body.ContextMenu!, "letter-body-ctx-edit-selectall");
            Assert.Equal("Hallo Welt", body.SelectedText);
            body.SelectionStart = body.SelectionEnd = body.CaretIndex = body.Text!.Length; Settle();
            body.ContextMenu!.Open(body); Settle(); await Run(Task.Delay(50)); Settle();
            Click(body.ContextMenu!, "letter-body-ctx-edit-paste");
            await Run(Task.Delay(50)); Settle();
            Assert.Equal("Hallo WeltWelt", body.Text); Assert.Equal("Hallo WeltWelt", w.Letter.Body); // im Brief angekommen
            // Menüleiste „Bearbeiten“ des Briefs: dieselben Befehle (gleiche Kennungen) wie im Rechtsklick
            var menu = w.GetLogicalDescendants().OfType<MenuItem>().Concat(w.GetVisualDescendants().OfType<MenuItem>()).Select(x => x.Name).Where(n => n is not null).ToHashSet();
            foreach (var id in new[] { "edit-cut", "edit-copy", "edit-paste", "edit-selectall" })
                Assert.Contains("menu-" + id, menu);
            // auch andere Felder (Gruß) haben das Menü, ohne Rechtschreibung
            var rec = Get<TextBox>(w, "letter-closing");
            Assert.NotNull(rec.ContextMenu); Assert.Null(rec.ContextFlyout);
            Assert.Contains(rec.ContextMenu!.Items.OfType<MenuItem>(), x => x.Name == "letter-closing-ctx-edit-copy");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 N1: Rechtschreibvorschläge im Rechtsklick (nur das Wort an der Stelle) und „Zum Wörterbuch hinzufügen“ – derselbe Weg wie die Prüfleiste; Claude erreicht den Vorschlag als Eintrag")]
    public async Task Letter_menu_spelling_and_claude()
    {
        var (w, _, root) = Ui.Open();
        MiniDictionary(root);
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = (args, _, line, _) =>
        {
            calls.Add(args);
            var text = "Ich korrigiere das Wort.\n[[trendo:klick | letter-body-ctx-spell-Dankee-7-0]]";
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            Letter(w);
            var body = Get<TextBox>(w, "letter-body");
            body.Text = "Vielen Dankee für Ihre Mühe. Dankee!"; Settle();
            body.CaretIndex = 9; Settle(); // in „Dankee“
            var args = new ContextRequestedEventArgs { RoutedEvent = Control.ContextRequestedEvent }; // Menütaste (ohne Mausposition): Wort an der Schreibmarke
            body.RaiseEvent(args); Settle();
            var m = body.ContextMenu!;
            Assert.True(m.IsOpen);
            var s0 = Item(m, "letter-body-ctx-spell-Dankee-7-0");
            Assert.Equal("Danke", MainWindow.MenuLabel(s0));
            Click(m, "letter-body-ctx-spell-Dankee-7-0");
            Assert.Equal("Vielen Danke für Ihre Mühe. Dankee!", body.Text); // nur die Stelle, nicht alle
            Assert.Equal(body.Text, w.Letter.Body);
            // „Zum Wörterbuch hinzufügen“
            body.Text = "Grüße vom Trendoteam"; body.CaretIndex = 12; Settle();
            body.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = Control.ContextRequestedEvent }); Settle();
            Click(body.ContextMenu!, "letter-body-ctx-spell-own-Trendoteam");
            Assert.Contains("Trendoteam", File.ReadAllText(Path.Combine(root, "text", "eigene-woerter.txt")));
            body.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = Control.ContextRequestedEvent }); Settle();
            Assert.False(body.ContextMenu!.Items.OfType<MenuItem>().Any(x => x.Name == "letter-body-ctx-spell-own-Trendoteam"), // jetzt bekannt
                $"Schreibmarke {body.CaretIndex} in „{body.Text}“, Einträge: " + string.Join(", ", body.ContextMenu!.Items.OfType<MenuItem>().Select(MainWindow.MenuLabel)));
            body.ContextMenu!.Close(); Settle();

            // Claude: liest den Eintrag mit der Seite und bedient ihn – erst nach „Ausführen“
            body.Text = "Vielen Dankee für Ihre Mühe."; body.CaretIndex = 9; Settle();
            await Run(w.ClaudeCheck(true));
            Assert.True(w.ClaudeBelongs("brief"), "Claude gehört nicht zum Brief");
            var page = w.ClaudeReadPage("brief")!;
            Assert.Contains(page.Buttons, b => b.Name == "letter-body-ctx-spell-Dankee-7-0" && b.Label == "Danke");
            Assert.False(page.Buttons.Any(b => b.Name == "letter-body-ctx-edit-copy"), $"gesperrt (keine Markierung) = für Claude tabu; Markierung {body.SelectionStart}–{body.SelectionEnd}, Eintrag aktiv: {Item(body.ContextMenu!, "letter-body-ctx-edit-copy").IsEnabled}");
            w.ClaudeDockToggle(w.ClaudeStudioOf("brief")); w.Show("brief"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("brief"); Settle();
            // neben dem Claude-Bereich ist die Seite schmal: Vorschau und Schreiben wechseln sich ab – zum Schreiben umschalten
            if (!w.Find<TextBox>("letter-body").IsEffectivelyVisible && w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "letter-preview-toggle" && b.IsEffectivelyVisible) is { } tg) { tg.Press(); Settle(); }
            var body2 = w.Find<TextBox>("letter-body"); Assert.True(body2.IsEffectivelyVisible, "Brieftext nicht sichtbar");
            body2.CaretIndex = 9; Settle(); // Seite wurde neu aufgebaut: Schreibmarke wieder in „Dankee“
            await Run(w.ClaudeChatSend("Korrigier den Tippfehler im Text"));
            Assert.Contains("letter-body-ctx-spell-Dankee-7-0", calls[0][1]);
            Assert.True(w.ClaudePlanPending());
            Assert.Equal("Vielen Dankee für Ihre Mühe.", w.Letter.Body); // noch nichts geändert
            await Run(w.ClaudeRunPlan()); Settle();
            Assert.Equal("Vielen Danke für Ihre Mühe.", w.Letter.Body);
            Assert.Contains("Im Programm erledigt", w.ClaudeChatCurrent()!.Messages[^1].Text);
        }
        finally { MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }

    static string Project(string root)
    {
        var proj = Path.Combine(root, "projekt"); Directory.CreateDirectory(Path.Combine(proj, "src"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
        File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        return proj;
    }
    static Button Node(MainWindow w, string prefix, string name) =>
        w.GetLogicalDescendants().OfType<Button>().First(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == name);

    [AvaloniaFact(DisplayName = "T-0806 N2: Code-Editor – Rechtsklick im Dateibaum: Neue Datei, Neuer Ordner, Umbenennen (F2), Löschen in den Papierkorb (Entf), Pfad kopieren, Im Explorer zeigen; offene Reiter folgen")]
    public void Code_editor_tree_menu()
    {
        var (w, launcher, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            // Neue Datei im Ordner „src“ (Ordner aufklappen nicht nötig – Rechtsklick auf den Ordner)
            var m = RightClick(w, Node(w, "ce", "src"));
            Assert.Equal(Path.Combine(proj, "src"), w.CodeTreeSelected("ce"));
            Assert.Equal("F2", Keys(Item(m, "ce-tree-rename"))); Assert.Equal("Entf", Keys(Item(m, "ce-tree-delete")));
            Assert.False(Item(m, "ce-tree-open").IsEnabled); // Ordner: „Öffnen“ gesperrt
            Click(m, "ce-tree-new-file");
            Assert.Equal("datei", w.CodeTreeAsk("ce"));
            Get<TextBox>(w, "ce-tree-name").Text = "neu.py"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "src", "neu.py")), w.CodeTreeMessage("ce"));
            Assert.Equal(Path.Combine(proj, "src", "neu.py"), w.CodeActiveFile); // gleich geöffnet
            // Neuer Ordner auf der leeren Fläche = im Projekt
            m = RightClick(w, Node(w, "ce", "main.py")); Click(m, "ce-tree-new-folder");
            Get<TextBox>(w, "ce-tree-name").Text = "tests"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            Assert.True(Directory.Exists(Path.Combine(proj, "tests")));
            // Ungültiger Name und Kollision: verständlich mit „Was tun“, nichts angelegt
            m = RightClick(w, Node(w, "ce", "main.py")); Click(m, "ce-tree-new-file");
            Get<TextBox>(w, "ce-tree-name").Text = "con.py"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            Assert.Contains("Was tun:", w.CodeTreeMessage("ce")); Assert.Equal("datei", w.CodeTreeAsk("ce")); Assert.False(File.Exists(Path.Combine(proj, "con.py")));
            Assert.Contains("Was tun:", Get<TextBlock>(w, "ce-tree-msg").Text);
            Get<TextBox>(w, "ce-tree-name").Text = "main.py"; Get<Button>(w, "ce-tree-name-ok").Press(); Settle();
            Assert.Contains("gibt es", w.CodeTreeMessage("ce")); Assert.Contains("main (2).py", w.CodeTreeMessage("ce"));
            Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(proj, "main.py")));
            Get<Button>(w, "ce-tree-name-cancel").Press(); Settle(); Assert.Null(w.CodeTreeAsk("ce"));

            // Umbenennen mit F2 (Knoten im Baum gewählt) – der offene Reiter folgt
            w.CodeOpenFile(Path.Combine(proj, "main.py")); w.Show("code"); Settle();
            var node = Node(w, "ce", "main.py"); node.Focus(); Settle();
            Assert.Equal(Path.Combine(proj, "main.py"), w.CodeTreeSelected("ce"));
            w.KeyPress(Key.F2, RawInputModifiers.None, PhysicalKey.F2, null); Settle();
            Assert.Equal("umbenennen", w.CodeTreeAsk("ce"));
            var nameBox = Get<TextBox>(w, "ce-tree-name"); Assert.Equal("main.py", nameBox.Text);
            nameBox.Text = "start.py"; nameBox.Focus(); w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "start.py")), w.CodeTreeMessage("ce")); Assert.False(File.Exists(Path.Combine(proj, "main.py")));
            Assert.Contains(Path.Combine(proj, "start.py"), w.CodeOpenFiles); Assert.DoesNotContain(Path.Combine(proj, "main.py"), w.CodeOpenFiles);

            // Pfad kopieren, relativer Pfad, Im Explorer zeigen
            m = RightClick(w, Node(w, "ce", "start.py"));
            Assert.Equal("Im Explorer zeigen", MainWindow.MenuLabel(Item(m, "ce-tree-reveal")));
            Click(m, "ce-tree-copy-path"); Assert.Equal(Path.Combine(proj, "start.py"), w.LastClipboardText);
            m = RightClick(w, Node(w, "ce", "start.py")); Click(m, "ce-tree-copy-rel"); Assert.Equal("start.py", w.LastClipboardText);
            m = RightClick(w, Node(w, "ce", "start.py")); Click(m, "ce-tree-reveal"); Assert.Contains(proj, launcher.Opened);

            // Ungespeicherte Änderung: Löschen wird abgelehnt, die Datei bleibt
            w.CodeEditorForTests!.Document.Text = "geändert"; Settle();
            m = RightClick(w, Node(w, "ce", "start.py")); Click(m, "ce-tree-delete");
            Assert.Contains("ungespeicherte", w.CodeTreeMessage("ce")); Assert.True(File.Exists(Path.Combine(proj, "start.py")));
            w.CodeSave(); w.Show("code"); Settle();
            // Löschen mit Entf: in den Papierkorb (Testmodus: „.Papierkorb“ im Testordner), Reiter schließt sich
            Node(w, "ce", "start.py").Focus(); Settle();
            w.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null); Settle();
            Assert.False(File.Exists(Path.Combine(proj, "start.py")), w.CodeTreeMessage("ce"));
            Assert.Contains("liegt im Papierkorb", w.CodeTreeMessage("ce"));
            Assert.True(File.Exists(Path.Combine(root, ".Papierkorb", "start.py")));
            Assert.DoesNotContain(Path.Combine(proj, "start.py"), w.CodeOpenFiles);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "code.tree.delete");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 N2: Löschen nie still endgültig – ohne Papierkorb fragt Trendo („Ja, endgültig löschen“), Abbrechen lässt alles stehen")]
    public void Tree_delete_without_bin_asks()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeFiles.RecycleBinCheck = _ => false; // Laufwerk ohne Papierkorb (Netz, USB)
            var m = RightClick(w, Node(w, "ce", "src")); Click(m, "ce-tree-delete");
            Assert.Equal("endgueltig", w.CodeTreeAsk("ce")); Assert.True(Directory.Exists(Path.Combine(proj, "src")));
            Assert.Contains("Was tun:", w.CodeTreeMessage("ce"));
            Get<Button>(w, "ce-tree-nuke-no").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "src", "hilfe.py"))); Assert.Contains("nichts gelöscht", w.CodeTreeMessage("ce"));
            m = RightClick(w, Node(w, "ce", "src")); Click(m, "ce-tree-delete");
            Get<Button>(w, "ce-tree-nuke-yes").Press(); Settle();
            Assert.False(Directory.Exists(Path.Combine(proj, "src"))); Assert.Contains("endgültig gelöscht", w.CodeTreeMessage("ce"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 N2: Kein Ausbruch über eine Junction im Projekt – Neue Datei darin wird abgewiesen, außerhalb entsteht nichts")]
    public void Tree_no_escape_via_junction()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root); var outside = Path.Combine(root, "draussen"); Directory.CreateDirectory(outside);
        var link = Path.Combine(proj, "verknuepft");
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{outside}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
                p.WaitForExit(15000);
            }
            else Directory.CreateSymbolicLink(link, outside);
            if (!Directory.Exists(link)) Assert.Skip("BLOCKIERT – Verknüpfung (Junction) ließ sich nicht anlegen");
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            var m = RightClick(w, Node(w, "ce", "verknuepft")); Click(m, "ce-tree-new-file");
            Assert.Null(w.CodeTreeAsk("ce")); // schon die Rückfrage wird abgewiesen
            Assert.Contains("Verknüpfung", w.CodeTreeMessage("ce")); Assert.Contains("Was tun:", w.CodeTreeMessage("ce"));
            m = RightClick(w, Node(w, "ce", "verknuepft")); Click(m, "ce-tree-new-folder");
            Assert.Null(w.CodeTreeAsk("ce")); Assert.Contains("Verknüpfung", w.CodeTreeMessage("ce"));
            Assert.False(File.Exists(Path.Combine(outside, "eingeschleust.txt")));
        }
        finally { try { if (Directory.Exists(link)) Directory.Delete(link); } catch (IOException) { } w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 N2: Code mit KI – derselbe Dateibaum-Rechtsklick: Umbenennen der offenen Datei, Neue Datei; Claude erreicht die Einträge und legt per Plan eine Datei an")]
    public async Task Code_ai_tree_menu_and_claude()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        string plan = "";
        MainWindow.ClaudeRunOverride = (args, _, line, _) =>
        {
            calls.Add(args);
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text = plan } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = plan, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.CodeAiOpenFile(d, Path.Combine(proj, "main.py")); w.Show(key); Settle();
            var m = RightClick(w, Node(w, "ca", "main.py"));
            Assert.Equal(Path.Combine(proj, "main.py"), w.CodeTreeSelected("ca"));
            Click(m, "ca-tree-rename");
            Get<TextBox>(w, "ca-tree-name").Text = "app.py"; Get<Button>(w, "ca-tree-name-ok").Press(); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "app.py")), w.CodeTreeMessage("ca"));
            Assert.Equal(Path.Combine(proj, "app.py"), w.ProgramActive(key)!.Text("file")); // die offene Datei folgt
            Assert.Equal("print('Hallo')\n", Get<AvaloniaEdit.TextEditor>(w, "ca-editor").Document.Text);

            // Claude: Einträge des Baums stehen auf der Seite; Plan „Knoten wählen → Neue Datei → Name → Anlegen“
            await Run(w.ClaudeCheck(true));
            var state = w.ClaudeReadPage(key)!;
            foreach (var n in new[] { "ca-tree-new-file", "ca-tree-new-folder", "ca-tree-rename", "ca-tree-delete", "ca-tree-copy-path", "ca-tree-reveal" })
                Assert.Contains(state.Buttons, b => b.Name == n);
            var srcNode = Node(w, "ca", "src").Name!;
            // Plan-Weg: Claude kennt nur, was beim Lesen auf der Seite steht – das Namensfeld erscheint erst nach „Neue Datei …“, also zwei Runden
            plan = $"Ich wähle den Ordner und lege eine neue Datei an.\n[[trendo:klick | {srcNode}]]\n[[trendo:klick | ca-tree-new-file]]";
            w.ClaudeDockToggle(w.ClaudeStudioOf(key)); w.Show(key); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show(key); Settle();
            await Run(w.ClaudeChatSend("Leg in src eine Datei werkzeug.py an"));
            Assert.True(w.ClaudePlanPending(), w.ClaudeChatCurrent()?.Messages[^1].Text);
            Assert.False(File.Exists(Path.Combine(proj, "src", "werkzeug.py")));
            await Run(w.ClaudeRunPlan()); Settle();
            Assert.Equal("datei", w.CodeTreeAsk("ca")); Assert.Equal(Path.Combine(proj, "src"), w.CodeTreeSelected("ca"));
            plan = "Jetzt der Name.\n[[trendo:feld | ca-tree-name | werkzeug.py]]\n[[trendo:klick | ca-tree-name-ok]]";
            await Run(w.ClaudeChatSend("Name werkzeug.py"));
            Assert.Contains("ca-tree-name", calls[^1][1]); Assert.True(w.ClaudePlanPending(), w.ClaudeChatCurrent()?.Messages[^1].Text);
            await Run(w.ClaudeRunPlan()); Settle();
            Assert.True(File.Exists(Path.Combine(proj, "src", "werkzeug.py")), w.ClaudeChatCurrent()!.Messages[^1].Text + " / " + w.CodeTreeMessage("ca"));
        }
        finally { MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }
    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    [AvaloniaFact(DisplayName = "T-0806 Punkt 3: Rechtsklick-Menüs im Systemstil – Windows (Ecken 8, „Löschen“, „Im Explorer zeigen“, Strg+C), Mac (Ecken 6, „In den Papierkorb legen“, „Im Finder zeigen“, ⌘C), GNOME (Ecken 12, „In den Papierkorb verschieben“, „Im Dateimanager zeigen“); Hintergrund bleibt dunkel, kein Blau")]
    public void Menus_in_system_style()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        var proj = Project(root);
        try
        {
            foreach (var (style, radius, del, reveal, copy) in new[]
            {
                ("windows", 8.0, "Löschen", "Im Explorer zeigen", "Strg+C"),
                ("mac", 6.0, "In den Papierkorb legen", "Im Finder zeigen", "⌘C"),
                ("linux", 12.0, "In den Papierkorb verschieben", "Im Dateimanager zeigen", "Strg+C"),
            })
            {
                w = Switch(w, style); Assert.Equal(style, MainWindow.StyleNow);
                w.CodeOpenFolder(proj); w.Show("code"); Settle();
                var m = RightClick(w, Node(w, "ce", "main.py"));
                Assert.Equal(del, MainWindow.MenuLabel(Item(m, "ce-tree-delete")));
                Assert.Equal(reveal, MainWindow.MenuLabel(Item(m, "ce-tree-reveal")));
                Assert.Equal(style == "mac" ? "⌘⌫" : "Entf", Keys(Item(m, "ce-tree-delete")));
                Assert.Equal(radius, m.CornerRadius.TopLeft);
                var bg = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(m.Background).Color;
                Assert.False(bg.B > bg.R + 40 && bg.B > bg.G + 20, $"{style}: Menü-Hintergrund blau ({bg})");
                Assert.True(bg.R < 128 && bg.G < 128 && bg.B < 128, $"{style}: Menü-Hintergrund nicht dunkel ({bg})");
                m.Close(); Settle();
                Letter(w);
                var body = Get<TextBox>(w, "letter-body"); body.Text = "Hallo"; Settle();
                body.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = Control.ContextRequestedEvent }); Settle();
                Assert.Equal(copy, Keys(Item(body.ContextMenu!, "letter-body-ctx-edit-copy")));
                Assert.Equal(radius, body.ContextMenu!.CornerRadius.TopLeft);
                body.ContextMenu!.Close(); Settle();
            }
        }
        finally { try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.Close(); }
    }

    // ---------- Gegenprüfung (Korrekturrunde) ----------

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

    [AvaloniaFact(DisplayName = "T-0806 Gegenprüfung M1: Claude über die Brücke – Löschen und Umbenennen im Dateibaum (Code mit KI und Code-Editor) fragen in Windows-, Mac- und GNOME-Stil immer nach; ohne Ja bleibt die Datei; die Meldung nennt das Ergebnis")]
    public async Task M1_bridge_tree_ops_need_consent()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            foreach (var style in new[] { "windows", "mac", "linux" })
            {
                w = Switch(w, style); Assert.Equal(style, MainWindow.StyleNow);
                foreach (var prefix in new[] { "ca", "ce" })
                {
                    var proj = Path.Combine(root, $"m1-{style}-{prefix}"); Directory.CreateDirectory(Path.Combine(proj, "src"));
                    File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n");
                    string page;
                    if (prefix == "ca") { page = "code-ki-programm"; var d = w.ProgramNew(page); w.CodeAiOpenFolder(d, proj); }
                    else { page = "code"; w.CodeOpenFolder(proj); }
                    w.Show(page); Settle();
                    var asks = new List<string>(); var yes = false;
                    w.ClaudeConsentOverride = what => { asks.Add(what); return Task.FromResult(yes); };
                    var folder = Path.Combine(root, "bruecke-" + style + prefix); Directory.CreateDirectory(folder);
                    var m = w.ClaudeBridgeForTest(folder, page);
                    var node = Node(w, prefix, "main.py").Name!;
                    Assert.False(Failed(await Call(m, "klicken", Ziel(node))), "Knoten wählen");
                    Assert.Equal(Path.Combine(proj, "main.py"), w.CodeTreeSelected(prefix));
                    // Löschen ohne Ja: abgelehnt, eine Rückfrage, Datei bleibt
                    var r = await Call(m, "klicken", Ziel(prefix + "-tree-delete"));
                    Assert.True(Failed(r), $"{style}/{prefix}: Löschen lief ohne Zustimmung: " + Text(r));
                    Assert.Single(asks); Assert.True(File.Exists(Path.Combine(proj, "main.py")));
                    // Umbenennen ohne Ja: abgelehnt
                    r = await Call(m, "klicken", Ziel(prefix + "-tree-rename"));
                    Assert.True(Failed(r), $"{style}/{prefix}: Umbenennen lief ohne Zustimmung"); Assert.Equal(2, asks.Count); Assert.Null(w.CodeTreeAsk(prefix));
                    // Umbenennen mit Ja, aber „Umbenennen“ bestätigen ohne Ja: Datei bleibt, wie sie war
                    yes = true; Assert.False(Failed(await Call(m, "klicken", Ziel(prefix + "-tree-rename")))); Assert.Equal("umbenennen", w.CodeTreeAsk(prefix));
                    Assert.False(Failed(await Call(m, "feld_setzen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = prefix + "-tree-name", ["wert"] = "start.py" })));
                    yes = false; r = await Call(m, "klicken", Ziel(prefix + "-tree-name-ok"));
                    Assert.True(Failed(r)); Assert.Equal(4, asks.Count); Assert.True(File.Exists(Path.Combine(proj, "main.py"))); Assert.False(File.Exists(Path.Combine(proj, "start.py")));
                    w.Show(page); Settle();
                    // Löschen mit Ja: in den Papierkorb, die Meldung sagt das (nicht „Geöffnet: main.py“)
                    yes = true; Assert.False(Failed(await Call(m, "klicken", Ziel(Node(w, prefix, "main.py").Name!))));
                    r = await Call(m, "klicken", Ziel(prefix + "-tree-delete"));
                    Assert.False(Failed(r), Text(r)); Assert.False(File.Exists(Path.Combine(proj, "main.py")));
                    Assert.Equal(5, asks.Count);
                    if (prefix == "ca") { Assert.Contains("Papierkorb", Text(r)); Assert.DoesNotContain("Geöffnet", Text(r)); }
                    else Assert.Contains("Papierkorb", w.CodeOutput);
                    w.ClaudeConsentOverride = null;
                }
            }
        }
        finally { try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 Gegenprüfung S1: Claude-Plan auf einen Rechtschreibvorschlag – wandert die Schreibmarke vor „Ausführen“ auf ein anderes Wort, wird nichts ersetzt (Eintrag gehört zu Wort und Stelle)")]
    public async Task S1_spell_plan_bound_to_word()
    {
        var (w, _, root) = Ui.Open();
        MiniDictionary(root);
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = (args, _, line, _) =>
        {
            var text = "Ich korrigiere „Dankee“.\n[[trendo:klick | letter-body-ctx-spell-Dankee-7-0]]";
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            Letter(w);
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf("brief")); w.Show("brief"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("brief"); Settle();
            if (!w.Find<TextBox>("letter-body").IsEffectivelyVisible && w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "letter-preview-toggle" && b.IsEffectivelyVisible) is { } tg) { tg.Press(); Settle(); }
            var body = w.Find<TextBox>("letter-body");
            body.Text = "Vielen Dankee für Ihre Mühee."; body.CaretIndex = 9; Settle();
            await Run(w.ClaudeChatSend("Korrigier den Tippfehler"));
            Assert.True(w.ClaudePlanPending());
            body = w.Find<TextBox>("letter-body");
            body.CaretIndex = body.Text!.IndexOf("Mühee", StringComparison.Ordinal) + 2; Settle(); // die Person setzt die Marke in „Mühee“
            await Run(w.ClaudeRunPlan()); Settle();
            Assert.Equal("Vielen Dankee für Ihre Mühee.", w.Letter.Body); // weder „Mühee“ noch sonst etwas ersetzt
            Assert.Contains("Nicht möglich", w.ClaudeChatCurrent()!.Messages[^1].Text);
        }
        finally { MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 Gegenprüfung S2: Vorschlag aus dem Menü, aber der Text hat sich inzwischen verschoben – nichts ersetzen (nie alle Stellen), Meldung mit „Was tun“")]
    public void S2_stale_position_replaces_nothing()
    {
        var (w, _, root) = Ui.Open();
        MiniDictionary(root);
        try
        {
            Letter(w);
            var body = Get<TextBox>(w, "letter-body");
            body.Text = "Dankee und Dankee"; body.CaretIndex = 13; Settle(); // zweites „Dankee“
            body.RaiseEvent(new ContextRequestedEventArgs { RoutedEvent = Control.ContextRequestedEvent }); Settle();
            var item = Item(body.ContextMenu!, "letter-body-ctx-spell-Dankee-11-0");
            body.Text = "1 Dankee und Dankee"; // vor dem Klick verschoben (Menü noch offen)
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.Equal("1 Dankee und Dankee", body.Text); Assert.Equal("1 Dankee und Dankee", w.Letter.Body);
            Assert.Contains("Was tun", w.LetterMessage);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0806 Gegenprüfung H4: Schreibgeschützte Datei endgültig löschen – Meldung „schreibgeschützt“ mit „Was tun“, nicht „in einem anderen Programm offen“")]
    public void H4_readonly_message()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root); var f = Path.Combine(proj, "main.py");
        try
        {
            File.SetAttributes(f, FileAttributes.ReadOnly);
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeTreeFiles.RecycleBinCheck = _ => false;
            var m = RightClick(w, Node(w, "ce", "main.py")); Click(m, "ce-tree-delete");
            Get<Button>(w, "ce-tree-nuke-yes").Press(); Settle();
            Assert.True(File.Exists(f));
            Assert.Contains("schreibgeschützt", w.CodeTreeMessage("ce")); Assert.Contains("Was tun", w.CodeTreeMessage("ce"));
            Assert.DoesNotContain("anderen Programm", w.CodeTreeMessage("ce"));
        }
        finally { if (File.Exists(f)) File.SetAttributes(f, FileAttributes.Normal); w.Close(); }
    }
}
