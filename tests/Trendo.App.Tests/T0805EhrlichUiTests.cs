using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0805 (Oberfläche): ehrliche Meldung bei unvollständiger Ausgabe (nie „✕ Exit 0“), Claude-Prompt verweist nur mit offener Brücke auf „seite_lesen“.
/// Claude und das Testprogramm sind nachgebildet.</summary>
[Collection("Claude")]
public class T0805Ehrlich_Ui(ITestOutputHelper log)
{
    static async Task Run(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } await t; }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); b.Press(); Settle(); }
    static void WaitFor(Func<bool> done) { for (var i = 0; i < 600 && !done(); i++) { Thread.Sleep(15); Settle(); } }

    [AvaloniaFact(DisplayName = "T-0805 P2: Code mit KI – Exit 0 mit unvollständiger Ausgabe zeigt den echten Grund, nie „✕ Exit 0“")]
    public void Unvollstaendig_nie_exit0()
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root);
        var proj = Path.Combine(root, "projekt"); Directory.CreateDirectory(proj);
        File.WriteAllText(Path.Combine(proj, "rechner.py"), "def addiere(a, b):\n    return a + b\n");
        File.WriteAllText(Path.Combine(proj, "test_rechner.py"), "import unittest\n");
        MainWindow.FolderPickOverride = _ => proj;
        MainWindow.CodeAiRunOverride = (_, _, _, _) => new Cli.Result(0, "Ran 1 test\nOK", Cli.IncompleteText, true); // T-0802: Unterprogramm hält die Ausgabe offen
        try
        {
            const string K = "code-ki-programm";
            w.Show(K); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
            Tap(w, "ca-open-big"); WaitFor(() => w.ProgramActive(K)!.Text("root") == proj);
            Tap(w, "ca-test-run"); Tap(w, "ca-test-run"); // zweiter Klick: „Ja, jetzt ausführen“
            WaitFor(() => w.ProgramMessage(K).StartsWith("✕", StringComparison.Ordinal) || w.ProgramMessage(K).StartsWith("✓", StringComparison.Ordinal));
            var msg = w.ProgramMessage(K); var outText = w.Find<SelectableTextBlock>("ca-output").Text ?? "";
            log.WriteLine(msg);
            Assert.StartsWith("✕", msg);
            Assert.DoesNotContain("Exit 0", msg);
            Assert.Contains("unvollständig", msg);
            Assert.DoesNotContain("✕ Exit 0", outText);
        }
        finally { MainWindow.FolderPickOverride = null; MainWindow.CodeAiRunOverride = null; w.Close(); }
    }

    static Task<ClaudeCode.Status> St() => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
    static string J(object o) => JsonSerializer.Serialize(o);
    static Func<IReadOnlyList<string>, string, Action<string>, CancellationToken, Task<int>> Fake(List<IReadOnlyList<string>> calls) => (args, _, line, _) =>
    {
        calls.Add(args);
        line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
        line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text = "Erledigt." } } } }));
        line(J(new { type = "result", subtype = "success", is_error = false, result = "Erledigt.", session_id = "s1", num_turns = 1 }));
        return Task.FromResult(0);
    };

    [AvaloniaFact(DisplayName = "T-0805 P3: ohne Trendo-Brücke („ohne Klicks“ aus) verweist der Claude-Prompt nicht auf das Werkzeug „seite_lesen“ (vorher nur abhängig vom Limit)")]
    public async Task Prompt_ohne_bruecke_ohne_seite_lesen()
    {
        var (w, _, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeStatusOverride = St; MainWindow.ClaudeStepDelay = 0; MainWindow.ClaudeRunOverride = Fake(calls);
        try
        {
            w.Width = 1600; w.Height = 1000;
            await Run(w.ClaudeCheck(true));
            w.ClaudeNoClicks = false; // die Brücke (und damit „seite_lesen“) öffnet nur bei „ohne Klicks“
            w.Show("baukasten"); Settle();
            w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-tpl-einkaufsliste").Press(); Settle();
            w.ClaudeDockToggle("X-03"); w.Show("baukasten"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("baukasten"); Settle();
            var leiste = w.ActivePageRoot!.GetLogicalDescendants().OfType<Panel>().First(p => p.Name == "builder-toolbar");
            var feld = new WrapPanel { Name = "t0805-viele" };
            for (var i = 0; i < 520; i++) feld.Children.Add(new Button { Name = $"t0805-k-{i}", Content = $"Knopf {i}" }); // über 400: Hinweis auf die übrigen
            leiste.Children.Add(feld); Settle();
            await Run(w.ClaudeChatSend("Was steht hier?")); Settle();
            var prompt = calls[0][1];
            log.WriteLine(prompt.Length + " Zeichen");
            Assert.Contains("Weitere Knöpfe (", prompt);
            Assert.DoesNotContain("seite_lesen", prompt);
            Assert.Contains("hier nicht aufgeführt", prompt);
        }
        finally { MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }
}
