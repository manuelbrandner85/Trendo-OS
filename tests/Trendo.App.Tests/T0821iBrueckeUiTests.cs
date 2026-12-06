using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821i: Sicherheitsprüfung von T-0821a, mittlere Befunde 1 und 2 – je mit Test, der vor der Korrektur rot war.
/// <list type="number">
/// <item>„Nur für die Person“ (<see cref="ProgramCmd.NurPerson"/>) und „nur die Sicht“ (<see cref="ProgramSpec.KiNurSicht"/>) gelten auch, wenn Claude
/// „klicken“ nutzt: Knopf, Menüeintrag, Überlauf-Kopie ohne Namen, Spiegel im Windows-Stil, Hauptschritt <c>prog-next</c> – und im Plan-Weg.</item>
/// <item>Zustimmung für die richtige Seite: <c>BridgeDone</c>/<c>BridgePage</c> geben den Inhalt einer privaten offenen Seite ohne Zustimmung nicht zurück.</item>
/// </list></summary>
public class T0821iBruecke_Ui
{
    const string DK = MainWindow.SpeicherKey, AK = MainWindow.AutostartKey;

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
    static async Task Pump(Task t) { while (!t.IsCompleted) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } await t; }

    [AvaloniaFact(DisplayName = "T-0821i Befund 1: „klicken“ auf einen „nur für die Person“-Befehl – als Knopf, als Menüeintrag (ohne Knopfleiste) und als Hauptschritt – lehnt die Brücke ab; nichts ändert sich")]
    public async Task Klicken_noki_abgelehnt()
    {
        var (w, _, root) = Ui.Open();
        var gefragt = new List<string>();
        w.ClaudeConsentOverride = f => { gefragt.Add(f); return Task.FromResult(true); }; // die Person sagt zu allem Ja – nur die neue Regel darf ablehnen
        try
        {
            var d = Open(w, DK);
            var vorher = d.Data.ToJsonString();
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke-i1"), DK);

            // a) Knopf der Knopfleiste
            var r = await Ruf(m, "klicken", new JsonObject { ["ziel"] = "prog-cmd-dc-kategorien" });
            Assert.True(Fehl(r), "dc-kategorien lief über „klicken“: " + Txt(r));
            Assert.Contains("startet nur die Person selbst", Txt(r));
            // dieselbe Regel über die Beschriftung
            r = await Ruf(m, "klicken", new JsonObject { ["ziel"] = "Sichere Kategorien prüfen" });
            Assert.True(Fehl(r), "Beschriftung lief über „klicken“: " + Txt(r));

            // b) ohne Knopfleiste (Standard seit T-0822): Menüeintrag und Hauptschritt
            w.ProgramBand = false; w.Show(DK); Settle();
            var eintrag = w.ActiveMenuBar()!.GetLogicalDescendants().OfType<MenuItem>().First(x => x.Name == "menu-prog-cmd-dc-kategorien");
            Assert.NotNull(w.ClaudeNurPerson(DK, eintrag));
            r = await Ruf(m, "klicken", new JsonObject { ["ziel"] = "menu-prog-cmd-dc-kategorien" });
            Assert.True(Fehl(r), "Menüeintrag lief über „klicken“: " + Txt(r));
            Assert.Contains("startet nur die Person selbst", Txt(r));
            // Überlauf-Kopie ohne Namen: dieselbe Kennung über das Menü-Etikett
            Assert.NotNull(w.ClaudeNurPerson(DK, new MenuItem { Header = "Kopie", Tag = eintrag.Tag }));

            Assert.Equal(vorher, w.ProgramActive(DK)!.Data.ToJsonString());
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "claude.nur-person");
        }
        finally { w.ProgramBand = true; w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821i Befund 1: Hauptschritt „prog-next“ und Spiegel im Windows-Stil führen auf ihren Befehl zurück – bei jedem Programm, dessen Hauptbefehl nur für die Person ist")]
    public void Hauptschritt_und_spiegel()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var geprueft = new List<string>();
            foreach (var spec in MainWindow.Programs.Values.Where(s => s.Templates.Any(t => t.Id == "leer")).OrderBy(s => s.Key, StringComparer.Ordinal))
            {
                var haupt = spec.Ribbon.SelectMany(g => g.Cmds).FirstOrDefault(c => c.Primary);
                if (haupt is not { NurPerson: true }) continue;
                // Knopfleiste an: der Knopf selbst und ein Spiegel im Windows-Stil (Systemmenü) auf ihn
                w.ProgramBand = true; Open(w, spec.Key);
                var knopf = w.Find<Button>("prog-cmd-" + haupt.Name);
                Assert.NotNull(w.ClaudeNurPerson(spec.Key, knopf));
                Assert.NotNull(w.ClaudeNurPerson(spec.Key, new MenuItem { Name = "menu-zz-spiegel", Tag = new MainWindow.OsSpiegel(knopf) }));
                // Knopfleiste aus: der Hauptschritt in der Kopfzeile
                w.ProgramBand = false; w.Show(spec.Key); Settle();
                var next = w.Find<Button>("prog-next");
                Assert.True(w.ClaudeNurPerson(spec.Key, next) is not null, $"{spec.Key}: prog-next („{haupt.Label}“) gilt nicht als „nur für die Person“");
                geprueft.Add(spec.Key);
                w.ProgramClose(spec.Key, 0);
            }
            Assert.NotEmpty(geprueft); // der Test prüft wirklich etwas
            // Gegenprobe: gewöhnliche Knöpfe bleiben frei
            w.ProgramBand = true; Open(w, DK);
            Assert.Null(w.ClaudeNurPerson(DK, null, "dc-tab-plan"));
            Assert.Null(w.ClaudeNurPerson("kein-programm", null, "prog-save"));
        }
        finally { w.ProgramBand = true; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821i Befund 1: bei „nur die Sicht“ (Speicher aufräumen) lehnt „klicken“ Speichern, Speichern unter und Exporte ab – Claude nutzt „exportieren“/„speichern“ mit der geschwärzten Sicht")]
    public async Task Klicken_nur_sicht_speichern_export_abgelehnt()
    {
        var (w, _, root) = Ui.Open();
        w.ClaudeConsentOverride = _ => Task.FromResult(true);
        var gewaehlt = new List<string>();
        w.PickOverride = r => { gewaehlt.Add(r.Field); return Task.FromResult<string[]?>([Path.Combine(root, "roh-" + r.Field + ".x")]); };
        try
        {
            var d = Open(w, DK);
            Assert.True(MainWindow.Programs[DK].KiNurSicht);
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke-i2"), DK);
            foreach (var ziel in new[] { "prog-export-csv", "prog-save", "prog-saveas" })
            {
                Assert.NotNull(w.TryFind<Control>(ziel));
                var r = await Ruf(m, "klicken", new JsonObject { ["ziel"] = ziel });
                Assert.True(Fehl(r), ziel + " lief über „klicken“: " + Txt(r));
                Assert.Contains("ungeschwärzten Daten", Txt(r));
            }
            // ohne Knopfleiste: dieselben Einträge im Menü „Datei“
            w.ProgramBand = false; w.Show(DK); Settle();
            foreach (var x in w.ActiveMenuBar()!.GetLogicalDescendants().OfType<MenuItem>().Where(x => x.Name is "menu-prog-save" or "menu-prog-saveas" || x.Name?.StartsWith("menu-prog-export-", StringComparison.Ordinal) == true))
                Assert.NotNull(w.ClaudeNurPerson(DK, x));
            Assert.Empty(gewaehlt); // keine Dateiauswahl, nichts geschrieben
            Assert.Null(w.ProgramActive(DK)!.Path);
            Assert.Empty(Directory.EnumerateFiles(root, "roh-*", SearchOption.AllDirectories));
            // Gegenprobe: das Werkzeug „exportieren“ schreibt weiter die geschwärzte Sicht
            var ok = await Ruf(m, "exportieren", new JsonObject { ["programm"] = DK, ["format"] = "csv", ["datei"] = "bericht.csv" });
            Assert.False(Fehl(ok), Txt(ok));
        }
        finally { w.ProgramBand = true; w.ClaudeConsentOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821i Befund 1: Plan-Weg – ein [[trendo:klick]] auf einen „nur für die Person“-Befehl läuft nie ohne Klick (ClaudePlanSafe) und wird auch nach „Ausführen“ abgelehnt")]
    public async Task Plan_weg_noki_abgelehnt()
    {
        var (w, _, _) = Ui.Open();
        var answer = "";
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = (args, dir, line, _) =>
        {
            static string J(object o) => System.Text.Json.JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text = answer } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = answer, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            await Pump(w.ClaudeCheck(true));
            var d = Open(w, DK); var vorher = d.Data.ToJsonString();
            var state = w.ClaudeReadPage(DK)!;
            var steps = ClaudeActions.Parse("[[trendo:klick | prog-cmd-dc-kategorien]]", state);
            Assert.Single(steps);
            Assert.False(w.ClaudePlanSafe(DK, state, steps));

            w.ClaudeDockToggle(MainWindow.Programs[DK].Studio); Settle();
            answer = "Ich prüfe die Kategorien.\n[[trendo:klick | prog-cmd-dc-kategorien]]";
            await Pump(w.ClaudeChatSend("Prüf die sicheren Kategorien"));
            await Pump(w.ClaudeRunPlan());
            Assert.Equal(vorher, w.ProgramActive(DK)!.Data.ToJsonString());
            Assert.Contains("startet nur die Person selbst", w.ClaudeChatCurrent()!.Messages[^1].Text);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "claude.nur-person" && a.Detail.Contains("dc-kategorien", StringComparison.Ordinal));
        }
        finally { MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; MainWindow.ClaudeStepDelay = 350; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821i Befund 2: Werkzeug für ein freies Programm, während eine private Seite offen ist – der Seiteninhalt geht ohne Zustimmung nicht zurück (BridgeDone, seite_lesen)")]
    public async Task Private_offene_seite_wird_zurueckgehalten()
    {
        var (w, _, root) = Ui.Open();
        var f = new FakeAutostartI();
        MainWindow.AutostartSystemOverride = () => f;
        var gefragt = new List<string>();
        w.ClaudeConsentOverride = q => { gefragt.Add(q); return Task.FromResult(false); }; // die Person sagt Nein
        try
        {
            Assert.Contains(AK, MainWindow.ClaudeSensitivePages);
            var key = MainWindow.Programs.Keys.OrderBy(k => k, StringComparer.Ordinal).First(k => !MainWindow.ClaudeSensitivePages.Contains(k) && !MainWindow.ClaudeBlockedPages.Contains(k) && !w.AssistLocalOnly(k)
                && MainWindow.Programs[k].KiView is null && MainWindow.Programs[k].Templates.Any(t => t.Id == "leer"));
            Open(w, key);
            var a = Open(w, AK); await w.AsEinlesen(a); Settle();
            Assert.Contains(w.GetLogicalTexts(), t => t.Contains("geheimprogramm", StringComparison.OrdinalIgnoreCase)); // die Person sieht die Liste
            var status = MainWindow.Programs[AK].Status?.Invoke(a); var meldung = w.ProgramMessage(AK);
            Assert.False(string.IsNullOrEmpty(status) && string.IsNullOrEmpty(meldung)); // es gibt etwas, das nicht hinausgehen darf

            // a) Der Claude-Bereich gehört zu „Autostart aufräumen“ (ohne Zustimmung), die Person hat ein freies Programm vorn:
            //    ein Schritt auf der freien Seite fragt nicht – die Antwort darf aber Meldung und Status von Autostart nicht mitliefern
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke-i3"), AK);
            w.Show(key); Settle();
            var r = await Ruf(m, "feld_setzen", new JsonObject { ["ziel"] = "prog-title", ["wert"] = "Neuer Titel" });
            if (!string.IsNullOrEmpty(status)) Assert.DoesNotContain(status, Txt(r));
            if (!string.IsNullOrEmpty(meldung)) Assert.DoesNotContain(meldung, Txt(r));
            Assert.Contains("private Inhalte", Txt(r));
            Assert.Contains(w.Core.Audit.ReadAll(), x => x.Action == "claude.bruecke.zurueckgehalten" && x.Detail == AK);
            var s = await Ruf(m, "seite_lesen", new JsonObject());
            Assert.Contains("private Inhalte", Txt(s));

            // b) Claude arbeitet im freien Programm, die Person hat „Autostart aufräumen“ vorn: die Seite wird nicht ohne Zustimmung gelesen
            var m2 = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke-i3b"), key);
            w.Show(AK); Settle();
            var s2 = await Ruf(m2, "seite_lesen", new JsonObject());
            Assert.DoesNotContain("geheimprogramm", Txt(s2), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, f.Schreibzugriffe);
        }
        finally { MainWindow.AutostartSystemOverride = null; w.ClaudeConsentOverride = null; w.Close(); }
    }

    sealed class FakeAutostartI : IAutostartSystem
    {
        public int Schreibzugriffe { get; private set; }
        public IReadOnlyList<AutostartRoh> Lesen() => [new(Autostart.QHkcuRun, "Geheimprogramm", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Tools\geheimprogramm.exe", @"C:\Tools\geheimprogramm.exe", null, true)];
        public SignatureInfo Signatur(string datei) => new(SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => true;
        public byte[]? Freigabe(string bereich, string name) => null;
        public void FreigabeSetzen(string bereich, string name, byte[]? wert) => Schreibzugriffe++;
    }
}
