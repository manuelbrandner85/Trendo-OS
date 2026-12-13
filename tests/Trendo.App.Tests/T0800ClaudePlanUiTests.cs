using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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

    // ───────────── Korrekturrunde 1 ─────────────

    static readonly System.Text.RegularExpressions.Regex Zugriff = new(@"(^|\p{L})_\p{L}");

    static async Task<System.Text.Json.Nodes.JsonObject> Call(TrendoMcp m, string tool, System.Text.Json.Nodes.JsonObject? args = null)
    {
        var t = m.HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = tool, ["arguments"] = args ?? [] } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Settle(); return (await t)!["result"]!.AsObject();
    }

    static void Open(MainWindow w, string key) { w.Show(key); Settle(); if (w.ProgramActive(key) is null) w.ProgramNew(key); w.Show(key); Settle(); }

    [AvaloniaFact(DisplayName = "T-0800 K1 (a): alle Programme – Plan-Weg und Brücke zeigen keine Beschriftung „Avalonia.…“ oder mit Zugriffs-„_“; jeder Menüeintrag bekommt mindestens dieselbe Warnung und Zustimmung wie der Knopf, den er spiegelt")]
    public async Task Alle_programme_menue_beschriftung_und_risiko()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        // T-0821k B2: Programme mit privaten Inhalten (ClaudeSensitivePages) fragen vor dem Öffnen – nur DIESER Frage zustimmen, alle anderen Warnungen bleiben geprüft
        w.ClaudeConsentOverride = q => Task.FromResult(q.Contains("mit privaten Inhalten öffnen", StringComparison.Ordinal));
        var folder = Path.Combine(Path.GetTempPath(), "trendo-t0800-k1-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(folder);
        var bad = new List<string>(); var menues = 0; var gespiegelt = 0;
        try
        {
            foreach (var key in MainWindow.Programs.Keys.ToList())
            {
                Open(w, key);
                // Plan-Weg
                var state = w.ClaudeReadPage(key)!;
                foreach (var b in state.Buttons)
                    if (b.Label.Contains("Avalonia.", StringComparison.Ordinal) || (b.Name.StartsWith("menu", StringComparison.Ordinal) && Zugriff.IsMatch(b.Label))) bad.Add($"{key} Plan {b.Name}: „{b.Label}“");
                // Brücke
                if (w.AssistLocalOnly(key)) continue; // T-0782: für Claude gesperrt
                var seite = await Call(w.ClaudeBridgeForTest(folder, key), "seite_lesen");
                if ((bool?)seite["isError"] == true) { bad.Add($"{key}: seite_lesen {seite["content"]![0]!["text"]}"); continue; }
                var items = System.Text.Json.Nodes.JsonNode.Parse((string)seite["content"]![0]!["text"]!)!["elemente"]!.AsArray().Select(x => x!.AsObject()).ToList();
                var knoepfe = items.Where(x => (string?)x["art"] == "knopf" && x["name"] is not null).GroupBy(x => (string)x["name"]!).ToDictionary(g => g.Key, g => (string)g.First()["text"]!);
                var undoable = w.ProgramActive(key) is not null;
                foreach (var mi in items.Where(x => (string?)x["art"] == "menue"))
                {
                    menues++;
                    var name = (string?)mi["name"] ?? ""; var text = (string)mi["text"]!;
                    if (text.Contains("Avalonia.", StringComparison.Ordinal) || Zugriff.IsMatch(text)) bad.Add($"{key} Brücke {name}: „{text}“");
                    if (name.StartsWith("menu-", StringComparison.Ordinal) && knoepfe.TryGetValue(name["menu-".Length..], out var bt))
                    {
                        gespiegelt++;
                        var bn = name["menu-".Length..];
                        if (ClaudeActions.Risky(bt, bn) && !ClaudeActions.Risky(text, name)) bad.Add($"{key} {name}: Knopf „{bt}“ warnt, Menü „{text}“ nicht");
                        if (ClaudeActions.NeedsConsent(bt, bn, undoable) && !ClaudeActions.NeedsConsent(text, name, undoable)) bad.Add($"{key} {name}: Knopf „{bt}“ fragt, Menü „{text}“ nicht");
                    }
                }
            }
            log.WriteLine($"{MainWindow.Programs.Count} Programme, {menues} Menüeinträge in der Brücke, davon {gespiegelt} mit gespiegeltem Knopf");
            Assert.True(menues > 0 && gespiegelt > 0, "Lauf ohne Menüeinträge – keine Aussage");
            Assert.True(bad.Count == 0, string.Join("\n", bad.Take(60)) + $"\n({bad.Count} Funde)");
        }
        finally { w.Close(); try { Directory.Delete(folder, true); } catch (IOException) { } }
    }

    [AvaloniaFact(DisplayName = "T-0800 K1: Beschriftung von Menüköpfen wie in der Hülle (Raster mit Kürzel), im Systemstil (MenuHeader) und mit Zugriffszeichen")]
    public void Menue_beschriftung_bausteine()
    {
        MenuItem M(object h) => new() { Header = h };
        Assert.Equal("Löschen", MainWindow.MenuLabel(M("Lö_schen")));
        Assert.Equal("A_B", MainWindow.MenuLabel(M("A__B")));
        Assert.Equal("Aufnahme laden …", MainWindow.MenuLabel(M(new AccessText { Text = "A_ufnahme laden …" })));
        var raster = new Grid(); raster.Children.Add(new AccessText { Text = "Lö_schen" }); raster.Children.Add(new TextBlock { Text = "Entf" });
        Assert.Equal("Löschen", MainWindow.MenuLabel(M(raster)));
        var sys = new Grid(); sys.Children.Add(new TextBlock { Text = "Speichern" }); sys.Children.Add(new TextBlock { Text = "Strg+S" });
        Assert.Equal("Speichern", MainWindow.MenuLabel(M(sys)));
        Assert.Equal("", MainWindow.MenuLabel(M(new Border())));
    }

    [AvaloniaFact(DisplayName = "T-0800 K1 (b): „Löschen“ aus der Menüleiste von „Schnitt“ läuft bei „ohne Klicks“ nicht von selbst")]
    public async Task Menueleiste_loeschen_nicht_selbst()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var calls = new List<IReadOnlyList<string>>();
        MainWindow.ClaudeStatusOverride = St; MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = Fake(calls, _ => "Ich lösche den Clip.\n[[trendo:klick | menu-prog-cmd-ve-delete]]");
        try
        {
            await Run(w.ClaudeCheck(true));
            Open(w, "schnitt");
            Assert.Contains(w.ActivePageRoot!.GetLogicalDescendants().OfType<MenuItem>(), m => m.Name == "menu-prog-cmd-ve-delete"); // Vorbedingung: den Eintrag gibt es
            w.ClaudeDockToggle(MainWindow.Programs["schnitt"].Studio); w.Show("schnitt"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("schnitt"); Settle();
            w.ClaudeNoClicks = true;
            var vorher = w.Core.Audit.ReadAll().Count(a => a.Action == "claude.bedient");
            await Run(w.ClaudeChatSend("Lösch den Clip")); Settle();
            log.WriteLine(Last(w));
            Assert.Equal(vorher, w.Core.Audit.ReadAll().Count(a => a.Action == "claude.bedient"));
            Assert.DoesNotContain("Im Programm erledigt", Last(w));
            if (w.ClaudePlanPending()) Assert.Contains("wirkt nach außen", w.Find<TextBlock>("claude-plan-step-0").Text);
        }
        finally { w.ClaudeNoClicks = false; End(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0800 K1 (c): Claude bekommt in Hülle-Programmen die echten Knöpfe – Menüeinträge verdrängen sie nicht")]
    [InlineData("ton", new[] { "au-insert", "au-foley-make", "prog-cmd-au-" })]
    [InlineData("schnitt", new[] { "ve-export-go", "ve-subs", "ve-add" })]
    [InlineData("pdf-werkstatt-programm", new[] { "pw-run-now", "prog-cmd-pw-" })]
    public void Prompt_mit_echten_knoepfen(string key, string[] erwartet)
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            Open(w, key);
            if (key == "pdf-werkstatt-programm") { var pdf = PdfWerkstatt_Ui.TextPdf(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"trendo-ui-k1-{Guid.NewGuid():N}.pdf"), "Eins"); w.PwAddFiles(w.ProgramActive(key)!, [pdf, pdf]); w.Show(key); } // T-0829e: ohne Datei ist „Ausführen“ gesperrt
            var state = w.ClaudeReadPage(key)!;
            var prompt = ClaudeActions.Prompt(state);
            var knoepfe = prompt[(prompt.IndexOf("\nKnöpfe: ", StringComparison.Ordinal) + 1)..];
            knoepfe = knoepfe[..knoepfe.IndexOf('\n')];
            log.WriteLine($"{state.Buttons.Count} Einträge: " + string.Join(", ", state.Buttons.Select(b => b.Name)));
            foreach (var n in erwartet) Assert.Contains(n, knoepfe);
            Assert.DoesNotContain("menu-prog-cmd-", knoepfe); // Menüleiste spiegelt nur die Knöpfe
        }
        finally { w.Close(); }
    }
}
