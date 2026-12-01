using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0802 Teil B: Claude-Plan-Rest – (1) Knopf mit gesperrter/ausgeblendeter Elternfläche ist für Plan-Weg, Seitenlesen und Brücke „nicht
/// bedienbar“ statt „erledigt“; (2) mehr als 100 Knöpfe: jeder bleibt für Claude erreichbar, ohne dass der Prompt explodiert. Claude ist nachgebildet.</summary>
[Collection("Claude")]
public class T0802ClaudePlanUi(ITestOutputHelper log)
{
    static Task<ClaudeCode.Status> St() => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
    static async Task Run(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } await t; }
    static void Settle() { for (var i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs(); }
    static string J(object o) => JsonSerializer.Serialize(o);

    static Func<IReadOnlyList<string>, string, Action<string>, CancellationToken, Task<int>> Fake(List<IReadOnlyList<string>> calls, Func<int, string> answer) => (args, _, line, _) =>
    {
        calls.Add(args);
        var text = answer(calls.Count);
        line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
        line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
        line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
        return Task.FromResult(0);
    };
    static void End(MainWindow w) { MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    static string Last(MainWindow w) => w.ClaudeChatCurrent()!.Messages[^1].Text;

    static async Task Baukasten(MainWindow w)
    {
        w.Width = 1600; w.Height = 1000;
        MainWindow.ClaudeStatusOverride = St; MainWindow.ClaudeStepDelay = 0;
        await Run(w.ClaudeCheck(true));
        w.Show("baukasten"); Settle();
        w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-tpl-einkaufsliste").Press(); Settle();
        w.ClaudeDockToggle("X-03"); w.Show("baukasten"); Settle();
        if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
        w.Show("baukasten"); Settle();
    }

    static Panel Leiste(MainWindow w) => w.ActivePageRoot!.GetLogicalDescendants().OfType<Panel>().First(p => p.Name == "builder-toolbar");

    static async Task<System.Text.Json.Nodes.JsonObject> Klicken(MainWindow w, string ziel)
    {
        var folder = Path.Combine(Path.GetTempPath(), "trendo-t0802-b-" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(folder);
        try
        {
            var t = w.ClaudeBridgeForTest(folder, "baukasten").HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call",
                ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = "klicken", ["arguments"] = new System.Text.Json.Nodes.JsonObject { ["ziel"] = ziel } } });
            for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
            Settle(); return (await t)!["result"]!.AsObject();
        }
        finally { try { Directory.Delete(folder, true); } catch (IOException) { } }
    }

    [AvaloniaTheory(DisplayName = "T-0802 B1: Knopf selbst bedienbar, Elternfläche ausgeblendet oder gesperrt – Plan meldet „nicht bedienbar“ statt „erledigt“, gesperrt fehlt er im Seitenlesen, die Brücke lehnt ab")]
    [InlineData("ausgeblendet")]
    [InlineData("gesperrt")]
    public async Task Elternflaeche_gesperrt(string fall)
    {
        var (w, _, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, _ => "Ich drücke den Knopf.\n[[trendo:klick | t0802-knopf]]");
        try
        {
            await Baukasten(w);
            var gedrueckt = 0;
            var knopf = new Button { Name = "t0802-knopf", Content = "Test-Knopf" }; knopf.Click += (_, _) => gedrueckt++;
            var huelle = new StackPanel { Name = "t0802-huelle", Children = { knopf } };
            Leiste(w).Children.Add(huelle); Settle();
            Assert.Contains(w.ClaudeReadPage("baukasten")!.Buttons, b => b.Name == "t0802-knopf"); // Vorbedingung: bedienbar sichtbar
            await Run(w.ClaudeChatSend("Drück den Test-Knopf")); Settle();
            Assert.True(w.ClaudePlanPending());
            // jetzt nur die Elternfläche sperren bzw. ausblenden – der Knopf selbst bleibt IsEnabled/IsVisible
            if (fall == "gesperrt") huelle.IsEnabled = false; else huelle.IsVisible = false;
            Settle();
            Assert.True(knopf.IsEnabled && knopf.IsVisible);
            w.Find<Button>("claude-plan-run").Press(); await Run(Task.Delay(100)); Settle();
            log.WriteLine(Last(w));
            Assert.Equal(0, gedrueckt);
            Assert.Contains("nicht bedienbar", Last(w));
            Assert.DoesNotContain("- „Test-Knopf“ klicken\n", Last(w).Split("⚠")[0]); // nicht unter „erledigt“
            // gesperrt: auch nicht in der Liste; ausgeblendet: bleibt gelistet (Claude könnte erst den Bereich öffnen), ausführbar ist es aber nicht
            if (fall == "gesperrt") Assert.DoesNotContain(w.ClaudeReadPage("baukasten")!.Buttons, b => b.Name == "t0802-knopf");
            var r = await Klicken(w, "t0802-knopf");
            Assert.True((bool?)r["isError"] == true, r.ToJsonString());
            Assert.Equal(0, gedrueckt);
            // wieder frei: geht
            huelle.IsEnabled = true; huelle.IsVisible = true;
            if (huelle.Parent is Panel alt && !ReferenceEquals(alt, Leiste(w))) { alt.Children.Remove(huelle); Leiste(w).Children.Add(huelle); } // Seite wurde nach dem Plan neu aufgebaut
            Settle();
            Assert.False((bool?)(await Klicken(w, "t0802-knopf"))["isError"] == true);
            Assert.Equal(1, gedrueckt);
        }
        finally { End(w); }
    }

    [AvaloniaFact(DisplayName = "T-0802 B2: 150 Knöpfe auf der Seite – jeder steht im Prompt (über 100 kompakt nur mit Namen) und ist per Plan ausführbar")]
    public async Task Hundertfuenfzig_knoepfe()
    {
        var (w, _, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, _ => "Ich drücke den letzten.\n[[trendo:klick | t0802-k-149]]");
        try
        {
            await Baukasten(w);
            var gedrueckt = new List<int>();
            var feld = new WrapPanel { Name = "t0802-viele" };
            for (var i = 0; i < 150; i++) { var k = i; var b = new Button { Name = $"t0802-k-{i}", Content = $"Knopf {i}" }; b.Click += (_, _) => gedrueckt.Add(k); feld.Children.Add(b); }
            Leiste(w).Children.Add(feld); Settle();
            var state = w.ClaudeReadPage("baukasten")!;
            log.WriteLine($"{state.Buttons.Count} Knöpfe auf der Seite");
            Assert.True(state.Buttons.Count > ClaudeActions.MaxPromptButtons + 40);
            var prompt = ClaudeActions.Prompt(state);
            log.WriteLine($"Prompt {prompt.Length} Zeichen");
            // Korrekturrunde 1 (K4b): mit Wortgrenze – „t0802-k-14“ steckt sonst in „t0802-k-140“
            for (var i = 0; i < 150; i++) Assert.Matches($@"(?<![\w-])t0802-k-{i}(?![\w-])", prompt);
            Assert.Contains("Weitere Knöpfe (", prompt);
            Assert.True(prompt.Length < 20_000, $"Prompt {prompt.Length} Zeichen"); // keine Explosion
            await Run(w.ClaudeChatSend("Drück den letzten Knopf")); Settle();
            Assert.Contains("t0802-k-149", calls[0][1]);
            Assert.True(w.ClaudePlanPending());
            w.Find<Button>("claude-plan-run").Press(); await Run(Task.Delay(100)); Settle();
            Assert.Equal([149], gedrueckt);
            Assert.Contains("Im Programm erledigt", Last(w));
        }
        finally { End(w); }
    }

    // ───────────── Korrekturrunde 1 ─────────────

    [AvaloniaFact(DisplayName = "T-0802 K-M1: Knopf in eingeklapptem Bereich (Expander) – gelistet, aber „nicht bedienbar“; Plan „aufklappen, dann drücken“ geht; Brücke ebenso")]
    public async Task Eingeklappter_bereich()
    {
        var (w, _, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, n => n == 1 ? "Ich drücke den Knopf.\n[[trendo:klick | t0802-exp-knopf]]"
            : "Erst aufklappen, dann drücken.\n[[trendo:klick | t0802-exp]]\n[[trendo:klick | t0802-exp-knopf]]");
        try
        {
            await Baukasten(w);
            var gedrueckt = 0;
            var knopf = new Button { Name = "t0802-exp-knopf", Content = "Im Bereich" }; knopf.Click += (_, _) => gedrueckt++;
            var exp = new Expander { Name = "t0802-exp", Header = "Mehr Einstellungen", IsExpanded = false, Content = new StackPanel { Children = { knopf } } };
            Leiste(w).Children.Add(exp); Settle();
            Assert.True(knopf.IsVisible && knopf.IsEnabled && !exp.IsExpanded);
            Assert.False(MainWindow.ClaudeBedienbar(knopf)); // eingeklappt = nicht sichtbar
            var state = w.ClaudeReadPage("baukasten")!;
            Assert.Contains(state.Buttons, b => b.Name == "t0802-exp-knopf"); // gelistet: Claude kann den Bereich aufklappen
            Assert.Contains(state.Buttons, b => b.Name == "t0802-exp" && b.Label.StartsWith("Aufklappen"));
            // Brücke: eingeklappt nicht bedienbar
            Assert.True((bool?)(await Klicken(w, "t0802-exp-knopf"))["isError"] == true);
            Assert.Equal(0, gedrueckt);
            // Plan nur mit dem Knopf: nicht bedienbar
            await Run(w.ClaudeChatSend("Drück den Knopf im Bereich")); Settle();
            w.Find<Button>("claude-plan-run").Press(); await Run(Task.Delay(100)); Settle();
            log.WriteLine(Last(w));
            Assert.Contains("nicht bedienbar", Last(w)); Assert.Equal(0, gedrueckt);
            // Plan: erst aufklappen, dann drücken
            if (exp.Parent is Panel alt && !ReferenceEquals(alt, Leiste(w))) { alt.Children.Remove(exp); Leiste(w).Children.Add(exp); Settle(); } // Seite neu aufgebaut
            await Run(w.ClaudeChatSend("Dann klapp ihn auf")); Settle();
            w.Find<Button>("claude-plan-run").Press(); await Run(Task.Delay(200)); Settle();
            log.WriteLine(Last(w));
            Assert.True(exp.IsExpanded);
            Assert.Equal(1, gedrueckt);
            Assert.DoesNotContain("nicht bedienbar", Last(w));
        }
        finally { End(w); }
    }

    [AvaloniaFact(DisplayName = "T-0802 K1: wird der Knopf während der Anzeige-Pause ausgeblendet, prüft der Plan direkt vor dem Klick erneut – „nicht bedienbar“, nichts gedrückt")]
    public async Task Pruefung_direkt_vor_dem_klick()
    {
        var (w, _, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, _ => "Ich drücke den Knopf.\n[[trendo:klick | t0802-k1-knopf]]");
        try
        {
            await Baukasten(w);
            var gedrueckt = 0;
            var knopf = new Button { Name = "t0802-k1-knopf", Content = "Test-Knopf" }; knopf.Click += (_, _) => gedrueckt++;
            var huelle = new StackPanel { Name = "t0802-k1-huelle", Children = { knopf } };
            Leiste(w).Children.Add(huelle); Settle();
            await Run(w.ClaudeChatSend("Drück den Knopf")); Settle();
            Assert.True(w.ClaudePlanPending());
            MainWindow.ClaudeStepDelay = 1500; // Anzeige-Pause, in der sich die Seite ändert
            w.Find<Button>("claude-plan-run").Press();
            for (var i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } // Plan steht in der Pause
            Assert.True(MainWindow.ClaudeBedienbar(knopf)); // Prüfung vor der Pause war bestanden
            huelle.IsVisible = false;
            for (var i = 0; i < 150 && !Last(w).Contains("Im Programm erledigt"); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
            log.WriteLine(Last(w));
            Assert.Equal(0, gedrueckt);
            Assert.Contains("nicht bedienbar", Last(w));
        }
        finally { End(w); }
    }
}
