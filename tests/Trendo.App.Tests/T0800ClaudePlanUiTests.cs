using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0800 Teil B (6): Der Plan-Weg ([[trendo:klick | …]] im Claude-Chat → „Ausführen“) kennt die Einträge eines Überlauf-Menüs
/// („Mehr ▾“ im App-Baukasten) wie die MCP-Brücke seit T-0799 K3 – mit derselben Sperr-Regel (nur unter bedienbarem Öffner, T-0799 M1) und
/// derselben Vorsicht vor „Veröffentlichen“ (nie ohne ausdrückliches „Ausführen – ich bin einverstanden“). Claude ist nachgebildet.</summary>
[Collection("Claude")]
public class T0800ClaudePlanUi(ITestOutputHelper log)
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

    /// <summary>App-Baukasten mit Vorlage „Einkaufsliste“ und offenem Claude-Bereich.</summary>
    static async Task<MainWindow> Baukasten(MainWindow w)
    {
        w.Width = 1600; w.Height = 1000;
        MainWindow.ClaudeStatusOverride = St; MainWindow.ClaudeStepDelay = 0;
        await Run(w.ClaudeCheck(true));
        w.Show("baukasten"); Settle();
        w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-tpl-einkaufsliste").Press(); Settle();
        w.ClaudeDockToggle("X-03"); w.Show("baukasten"); Settle();
        if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
        w.Show("baukasten"); Settle();
        return w;
    }

    static Button Mehr(MainWindow w) => w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-mehr");
    static string Last(MainWindow w) => w.ClaudeChatCurrent()!.Messages[^1].Text;

    [AvaloniaFact(DisplayName = "T-0800 (6): Plan-Weg sieht „Mehr ▾ → Ordner mit fertiger Seite“, Claude bekommt den Eintrag mit, „Ausführen“ löst ihn aus (fertige Seite geschrieben, Ordner geöffnet)")]
    public async Task Plan_fuehrt_ueberlauf_eintrag_aus()
    {
        var (w, l, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, _ => "Ich öffne den Ordner mit der fertigen Seite.\n[[trendo:klick | builder-folder]]");
        try
        {
            await Baukasten(w);
            var state = w.ClaudeReadPage("baukasten")!;
            Assert.Contains(state.Buttons, b => b.Name == "builder-folder" && b.Label == "Ordner mit fertiger Seite");
            Assert.Contains(state.Buttons, b => b.Name == "builder-veroeffentlichen" && b.Label == "Veröffentlichen …");
            await Run(w.ClaudeChatSend("Zeig mir den Ordner mit der fertigen Seite"));
            Assert.Contains("builder-folder „Ordner mit fertiger Seite“", calls[0][1]); // Claude kennt den Eintrag
            Assert.True(w.ClaudePlanPending());
            Assert.Contains("„Ordner mit fertiger Seite“ klicken", w.Find<TextBlock>("claude-plan-step-0").Text);
            var vorher = l.Opened.Count;
            w.Find<Button>("claude-plan-run").Press(); await Run(Task.Delay(100)); Settle();
            log.WriteLine(Last(w));
            Assert.Contains("Im Programm erledigt", Last(w));
            Assert.DoesNotContain("Nicht möglich", Last(w));
            var geoeffnet = Assert.Single(l.Opened.Skip(vorher));
            Assert.Equal("fertig", Path.GetFileName(Path.TrimEndingDirectorySeparator(geoeffnet)));
            Assert.True(Directory.EnumerateFiles(geoeffnet, "*.html", SearchOption.AllDirectories).Any(), "fertige Seite fehlt in " + geoeffnet);
        }
        finally { End(w); }
    }

    [AvaloniaFact(DisplayName = "T-0800 (6): „Veröffentlichen …“ im Plan – als „wirkt nach außen“ markiert, läuft auch „ohne Klicks“ nie von selbst; „Nein“ veröffentlicht nichts")]
    public async Task Plan_veroeffentlichen_fragt()
    {
        var (w, l, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, n => n == 1
            ? "Gegenprobe ohne Wirkung nach außen.\n[[trendo:klick | builder-view-desk]]"
            : "Ich veröffentliche die Seite.\n[[trendo:klick | builder-veroeffentlichen]]");
        try
        {
            await Baukasten(w);
            w.ClaudeNoClicks = true;
            // Gegenprobe: ein harmloser Schritt läuft „ohne Klicks“ sofort – der Plan-Weg ist also wirklich im Selbstlauf
            await Run(w.ClaudeChatSend("Zeig die Bildschirm-Ansicht")); Settle();
            var selbstlauf = !w.ClaudePlanPending();
            log.WriteLine($"Gegenprobe Selbstlauf: {selbstlauf} – {Last(w)}");
            await Run(w.ClaudeChatSend("Veröffentliche die Seite")); Settle();
            Assert.True(w.ClaudePlanPending(), "Veröffentlichen darf nie ohne Freigabe laufen: " + Last(w));
            Assert.Contains("„Veröffentlichen …“ klicken", w.Find<TextBlock>("claude-plan-step-0").Text);
            Assert.Contains("wirkt nach außen", w.Find<TextBlock>("claude-plan-step-0").Text);
            Assert.Equal("Ausführen – ich bin einverstanden", w.Find<Button>("claude-plan-run").Content);
            w.Find<Button>("claude-plan-no").Press(); Settle();
            Assert.False(w.ClaudePlanPending());
            Assert.Null(w.BuilderPublishResult);
            Assert.Contains("Nicht ausgeführt", Last(w));
            Assert.True(selbstlauf, "Gegenprobe: der harmlose Plan lief nicht von selbst – die Prüfung oben hätte keine Aussage");
        }
        finally { w.ClaudeNoClicks = false; End(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0800 (6): gesperrter oder unsichtbarer Öffner „Mehr“ – der Eintrag fehlt im Plan-Weg, Claude-Schritte darauf fallen weg; wird der Öffner nach dem Plan gesperrt, läuft der Schritt nicht")]
    [InlineData("gesperrt")]
    [InlineData("unsichtbar")]
    public async Task Plan_respektiert_gesperrten_oeffner(string fall)
    {
        var (w, l, _) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeRunOverride = Fake(calls, _ => "Ich öffne den Ordner.\n[[trendo:klick | builder-folder]]");
        void Sperren() { if (fall == "gesperrt") Mehr(w).IsEnabled = false; else Mehr(w).IsVisible = false; Settle(); }
        try
        {
            await Baukasten(w);
            // a) erst gesperrt, dann gefragt: der Eintrag ist nicht zu sehen, der Schritt fällt weg, kein Plan
            Sperren();
            var state = w.ClaudeReadPage("baukasten")!;
            Assert.DoesNotContain(state.Buttons, b => b.Name is "builder-folder" or "builder-veroeffentlichen");
            await Run(w.ClaudeChatSend("Zeig mir den Ordner")); Settle();
            Assert.DoesNotContain("builder-folder", calls[0][1]);
            Assert.False(w.ClaudePlanPending());
            // b) Plan entsteht bei bedienbarem Öffner, danach wird er gesperrt: „Ausführen“ findet den Eintrag nicht mehr
            w.Show("baukasten"); Settle();
            Assert.True(Mehr(w).IsEffectivelyEnabled && Mehr(w).IsEffectivelyVisible);
            await Run(w.ClaudeChatSend("Und jetzt?")); Settle();
            Assert.True(w.ClaudePlanPending());
            Sperren();
            var vorher = l.Opened.Count;
            w.Find<Button>("claude-plan-run").Press(); await Run(Task.Delay(100)); Settle();
            log.WriteLine(Last(w));
            Assert.Contains("Nicht möglich", Last(w));
            Assert.Equal(vorher, l.Opened.Count);
        }
        finally { End(w); }
    }
}
