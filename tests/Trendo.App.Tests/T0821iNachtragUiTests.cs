using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821i Nachtrag (Sicherheitsprüfung von 06428c6a5): Befund 3 (Plan-Schritt prüft die falsche Seite) und Befund 4 (Lücken in „nur für die Person“).
/// Jeder Test war vor der Korrektur rot: Claude startete „Geräte lesen“ über den ersten Schritt und über einen Plan, öffnete die Ordnerwahl über einen
/// Knopf in der Seite und klickte nach einem Seitenwechsel im Plan den Hauptschritt eines anderen Programms.</summary>
public class T0821iNachtrag_Ui
{
    const string BK = MainWindow.BluetoothKey, DK = MainWindow.SpeicherKey;

    sealed class ZaehlBt : IBluetoothSystem
    {
        public int Lesen;
        public Task<BtLesung> LesenAsync(bool suchen, CancellationToken ct = default)
        {
            Lesen++;
            return Task.FromResult(new BtLesung([new BtGeraet { Id = "BTHENUM\\GERAET1", Name = "Kopfhörer Beispiel", Art = "Kopfhörer", Funk = "Classic", Gekoppelt = true, Verbunden = true }], "an", "läuft", []));
        }
        public Task<SysErgebnis> KoppelnAsync(string id, CancellationToken ct = default) => throw new InvalidOperationException("Test: nie koppeln");
        public Task<SysErgebnis> EntkoppelnAsync(string id, CancellationToken ct = default) => throw new InvalidOperationException("Test: nie entkoppeln");
    }

    static ProgramDocument Open(MainWindow w, string key)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert);
        w.Show(key); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
        return w.ProgramActive(key)!;
    }

    static async Task<JsonObject> Ruf(TrendoMcp m, string tool, JsonObject args)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Assert.True(t.IsCompleted, tool + ": Schritt endete nicht"); Settle();
        return (await t)!["result"]!.AsObject();
    }
    static bool Fehl(JsonObject r) => (bool)r["isError"]!;
    static string Txt(JsonObject r) => (string)r["content"]![0]!["text"]!;
    static async Task Pump(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } await t; }
    static async Task Warten(int ms) { for (var i = 0; i < ms / 20; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Settle(); }

    static string Antwort = "";
    static void ClaudeErsatz()
    {
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeRunOverride = (args, dir, line, _) =>
        {
            static string J(object o) => System.Text.Json.JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text = Antwort } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = Antwort, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
    }
    static void ClaudeErsatzAus() { MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; MainWindow.ClaudeStepDelay = 350; }

    [AvaloniaFact(DisplayName = "T-0821i Nachtrag 4: „Geräte lesen“ (nur für die Person) – Claude erreicht es weder über den ersten Schritt noch über einen Plan noch als KI-Schritt direkt; nichts gelesen")]
    public async Task Erster_schritt_plan_und_aktion()
    {
        var (w, _, root) = Ui.Open();
        var bt = new ZaehlBt(); MainWindow.BluetoothSystemOverride = bt;
        w.ClaudeConsentOverride = _ => Task.FromResult(true); // die Person sagt zu allem Ja – nur die Regel darf ablehnen
        ClaudeErsatz(); MainWindow.ClaudeStepDelay = 0;
        try
        {
            var d = Open(w, BK); var vorher = d.Data.ToJsonString();
            Assert.NotNull(w.Find<Button>("prog-first-step"));
            // a) erster Schritt über die Brücke
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "nachtrag-a"), BK);
            var r = await Ruf(m, "klicken", new JsonObject { ["ziel"] = "prog-first-step" });
            await Warten(200);
            Assert.True(Fehl(r), "erster Schritt lief über „klicken“: " + Txt(r));
            Assert.Contains("nur die Person", Txt(r));
            Assert.Equal(0, bt.Lesen);
            // b) derselbe Knopf als Plan im Chat
            await Pump(w.ClaudeCheck(true));
            w.ClaudeDockToggle(MainWindow.Programs[BK].Studio); Settle();
            Antwort = "Ich lese die Geräte.\n[[trendo:klick | prog-first-step]]";
            await Pump(w.ClaudeChatSend("Lies die Geräte"));
            Assert.True(w.ClaudePlanPending(), "Plan fehlt: " + w.ClaudeChatCurrent()!.Messages[^1].Text);
            await Pump(w.ClaudeRunPlan());
            await Warten(200);
            Assert.Equal(0, bt.Lesen);
            Assert.Contains("nur die Person", w.ClaudeChatCurrent()!.Messages[^1].Text);
            // c) jeder andere Weg zur Aktion: als KI-Schritt direkt aufgerufen – die Aktion selbst lehnt ab und der Wächter meldet es
            var grund = await w.KiSchrittAusfuehren(BK, () => _ = w.BtLesen(w.ProgramActive(BK)!, false));
            await Warten(200);
            Assert.NotNull(grund); Assert.Contains("nur die Person", grund);
            Assert.Equal(0, bt.Lesen);
            Assert.Equal(vorher, w.ProgramActive(BK)!.Data.ToJsonString());
            Assert.True(w.Core.Audit.ReadAll().Count(a => a.Action == "claude.nur-person") >= 3);
            // Gegenprobe: die Person selbst liest
            await w.BtLesen(w.ProgramActive(BK)!, false); Settle();
            Assert.Equal(1, bt.Lesen);
        }
        finally { MainWindow.BluetoothSystemOverride = null; ClaudeErsatzAus(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821i Nachtrag 4: Knopf in der Seite („Ordner einlesen …“ in Speicher aufräumen) – Claude öffnet die Ordnerwahl nicht")]
    public async Task Seitenknopf_abgelehnt()
    {
        var (w, _, root) = Ui.Open();
        var gewaehlt = 0;
        MainWindow.FolderPickOverride = _ => { gewaehlt++; return null; };
        w.ClaudeConsentOverride = _ => Task.FromResult(true);
        try
        {
            var d = Open(w, DK); var vorher = d.Data.ToJsonString();
            Assert.NotNull(w.Find<Button>("dc-ordner-knopf"));
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "nachtrag-b"), DK);
            var r = await Ruf(m, "klicken", new JsonObject { ["ziel"] = "dc-ordner-knopf" });
            await Warten(200);
            Assert.True(Fehl(r), "Seitenknopf lief: " + Txt(r));
            Assert.Contains("nur die Person", Txt(r));
            Assert.Equal(0, gewaehlt);
            Assert.Equal(vorher, w.ProgramActive(DK)!.Data.ToJsonString());
            // Gegenprobe: die Person klickt denselben Knopf
            RealClick(w, w.Find<Button>("dc-ordner-knopf")); await Warten(200);
            Assert.Equal(1, gewaehlt);
        }
        finally { MainWindow.FolderPickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821i Nachtrag 3: Plan eines anderen Programms – wechselt während des Plans die Seite, endet er; der Hauptschritt der neuen Seite wird nicht geklickt")]
    public async Task Plan_endet_bei_seitenwechsel()
    {
        var (w, _, _) = Ui.Open();
        var bt = new ZaehlBt(); MainWindow.BluetoothSystemOverride = bt;
        w.ClaudeConsentOverride = _ => Task.FromResult(true);
        ClaudeErsatz();
        try
        {
            await Pump(w.ClaudeCheck(true));
            // Bluetooth mit Geräteliste (die Person hat gelesen) – dort ist der Hauptschritt „Geräte lesen“
            var bd = Open(w, BK); await w.BtLesen(bd, false); Settle(); Assert.Equal(1, bt.Lesen);
            var vorher = w.ProgramActive(BK)!.Data.ToJsonString();
            // ein freies Programm mit Titel und Hauptschritt
            var frei = MainWindow.Programs.Keys.First(k => MainWindow.Programs[k].Studio == "SPEC-01" && MainWindow.Programs[k].Ribbon.SelectMany(g => g.Cmds).Any(c => c.Primary && !c.NurPerson && !c.NoKi));
            Open(w, frei);
            w.ProgramBand = false; w.Show(frei); Settle(); // Standard seit T-0822: nur Menüleiste, Hauptschritt „prog-next“ in der Kopfzeile
            Assert.NotNull(w.Find<Button>("prog-next"));
            w.ClaudeDockToggle(MainWindow.Programs[frei].Studio); Settle();
            Antwort = "Ich trage den Titel ein und mache weiter.\n[[trendo:feld | prog-title | Neuer Titel]]\n[[trendo:klick | prog-next]]";
            await Pump(w.ClaudeChatSend("Titel und weiter"));
            Assert.True(w.ClaudePlanPending(), "Plan fehlt: " + w.ClaudeChatCurrent()!.Messages[^1].Text);
            MainWindow.ClaudeStepDelay = 400;
            // während Claude den ersten Schritt zeigt, wechselt die Person zu Bluetooth
            _ = Task.Run(async () => { await Task.Delay(120); await Dispatcher.UIThread.InvokeAsync(() => w.Show(BK)); });
            await Pump(w.ClaudeRunPlan());
            await Warten(300);
            Assert.Equal(BK, w.CurrentView);
            Assert.Equal(1, bt.Lesen); // „Geräte lesen“ lief nicht noch einmal
            Assert.Equal(vorher, w.ProgramActive(BK)!.Data.ToJsonString());
            Assert.Contains("Seite wurde gewechselt", w.ClaudeChatCurrent()!.Messages[^1].Text);
        }
        finally { w.ProgramBand = true; MainWindow.BluetoothSystemOverride = null; ClaudeErsatzAus(); w.Close(); }
    }
}
