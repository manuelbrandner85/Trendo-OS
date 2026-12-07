using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Technik.Holz;
using Trendo.Core.Technik.Mcu;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823b „Elektronik &amp; Werkstatt“: Mikrocontroller (STUDIO-MCU-01) und Werkstatt &amp; Holzbau (STUDIO-WOODWORK-01) als Programme der Hülle, vom Klick bis zur Datei.
/// arduino-cli ist durch einen Ersatz im Speicher ersetzt: Kein Test lädt etwas auf ein Board oder öffnet einen Anschluss. Echtlauf der lokalen KI nur mit TRENDO_T0823B_ECHT=&lt;Ordner&gt;.</summary>
[Collection("Claude")]
public class T0823bTechnik_Ui
{
    const string MK = MainWindow.McuKey, HK = MainWindow.HolzKey;
    const string Passwort = "Geheim-Probe-4711";

    /// <summary>arduino-cli im Speicher: merkt sich jeden Aufruf und was beim Übersetzen im Arbeitsordner lag.</summary>
    internal sealed class FakeCli : IMcuSystem
    {
        public readonly List<string> Aufrufe = [];
        public string GeheimDatei = "";
        public bool PaketFehlt, SketchFehler;
        public async Task<CliAntwort> LaufAsync(IReadOnlyList<string> args, TimeSpan zeit, Action<string>? zeile = null, CancellationToken ct = default)
        {
            var a = args.SkipWhile(x => x == "--additional-urls" || x.StartsWith("http", StringComparison.Ordinal)).ToList(); Aufrufe.Add(string.Join(' ', a.Take(2)));
            switch (a[0])
            {
                case "core" when a[1] == "list": return new(0, PaketFehlt ? """{"platforms":[]}""" : """{"platforms":[{"id":"arduino:avr","installed_version":"1.8.6"},{"id":"esp32:esp32","installed_version":"3.0.0"}]}""", "");
                case "compile":
                    var ordner = a[^1]; var h = Path.Combine(ordner, McuGeheim.Datei); GeheimDatei = File.Exists(h) ? File.ReadAllText(h) : "";
                    return SketchFehler ? new(1, """{"success":false,"compiler_err":"Probe.ino:3:5: error: 'lde' was not declared in this scope"}""", "")
                        : new(0, """{"success":true,"builder_result":{"executable_sections_size":[{"name":"text","size":924,"max_size":32256},{"name":"data","size":9,"max_size":2048}]}}""", "");
                case "board": return new(0, """{"detected_ports":[{"port":{"address":"COM7","protocol":"serial"},"matching_boards":[{"name":"Arduino Uno","fqbn":"arduino:avr:uno"}]}]}""", "");
                case "monitor":
                    zeile?.Invoke("Wert 512"); await Task.Delay(Timeout.Infinite, ct).ContinueWith(_ => { }, TaskScheduler.Default);
                    return new(-1, "", "abgebrochen");
                default: return new(0, "", "");
            }
        }
    }

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Texte = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Texte.AddRange(messages.Select(m => m.Content)); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000, string? was = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), was ?? "Bedingung nicht erreicht"); }
    static async Task Fertig(MainWindow w) { await Until(() => w.GtLetzterLauf.IsCompleted); Settle(); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level); w.Show(key); Settle();
        if (w.ProgramActive(key) is null) RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); else { w.ProgramNew(key, tpl); w.Show(key); }
        Settle(); return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); Settle(); var m = w.ProgramMessage(key);
        Assert.True(m.StartsWith("Exportiert:", StringComparison.Ordinal), name + ": " + m); var f = m["Exportiert: ".Length..].Trim(); Assert.True(File.Exists(f) && new FileInfo(f).Length > 20, f); return f;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key, StringComparison.Ordinal));
        bool Da() => NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen";
        w.Find<TextBox>("auftrag-prompt").Text = prompt; Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !Da(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Da(), $"Phase {w.AssistLast?.Phase}: {w.AssistLast?.Message}"); Assert.False(NoPlan(), "kein Plan: " + w.AssistLastKiAnswer);
        return w.AssistLast!.Value.Phase;
    }

    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.False(w.ActivePageRoot!.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "prog-ribbon") is { IsEffectivelyVisible: true }, "Knopfleiste ist sichtbar");
        Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine Menüleiste");
        var e = ((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => Flat(t.Items)).FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"„{befehl}“ fehlt im Menü");
        Assert.True(e.Enabled?.Invoke() ?? true, e.Label); e.Run!(); Settle();
    }

    // ===================================================================== Menü ohne Knopfleiste

    [AvaloniaFact(DisplayName = "T-0823b Holzbau: Knopfleiste aus → Menü „Möbel hinzufügen“, „Zuschnitt berechnen“ → geprüfter Plan")]
    public void Holz_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(HK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(HK)!;
            Menue(w, HK, "hb-moebel"); Assert.Equal(7, MainWindow.HbProjekt(d).Teile.Where(t => t.L < 1900).Sum(t => t.Anzahl)); // 2 Seiten + oben + unten + 3 Böden
            Menue(w, HK, "hb-zuschnitt"); Assert.StartsWith("Plan geprüft:", w.ProgramMessage(HK)); Assert.Equal(1, w.HbModeOf(d)); Assert.NotNull(w.TryFind<Canvas>("hb-tafel"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823b Mikrocontroller: Knopfleiste aus → Menü „Bauteil hinzufügen“, „Sketch aus Pinplan“, „Übersetzen“ (Ersatz)")]
    public async Task Mcu_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var cli = new FakeCli(); MainWindow.McuSystemOverride = cli;
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(MK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(MK)!;
            Menue(w, MK, "mc-teil"); Assert.Single(MainWindow.McProjekt(d).Teile);
            Menue(w, MK, "mc-sketch"); Assert.Contains("void setup()", MainWindow.McProjekt(d).Code);
            Menue(w, MK, "mc-uebersetzen"); await Fertig(w);
            Assert.StartsWith("Übersetzt: 924 von", w.ProgramMessage(MK)); Assert.Contains("compile --fqbn", cli.Aufrufe);
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    // ===================================================================== Klick bis Datei

    [AvaloniaFact(DisplayName = "T-0823b Holzbau: erster Schritt → Maß ändern → Reste → Verbindung → Einkauf → PDF, CSV, Einkauf, DXF → CSV-Import in neues Werkstück")]
    public void Holz_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, HK); Tap(w, "prog-first-step"); var n = MainWindow.HbProjekt(d).Teile.Sum(t => t.Anzahl); Assert.True(n >= 7);
            Tap(w, "hb-item-0"); Tippe(w, "hb-f-name", "Seite lang"); Assert.Equal("Seite lang", MainWindow.HbProjekt(d).Teile[0].Name);
            Tippe(w, "hb-f-l", "abc"); Assert.Equal(1800, MainWindow.HbProjekt(d).Teile[0].L); // Unsinn ändert nichts
            Tap(w, "prog-cmd-hb-zuschnitt"); Tippe(w, "hb-e-blatt", "4"); Assert.Equal(4, MainWindow.HbProjekt(d).Saegeblatt); Assert.NotNull(w.TryFind<StackPanel>("hb-schnitte"));
            Tippe(w, "hb-l-0-p", "19,90"); Assert.Equal(19.90m, MainWindow.HbProjekt(d).Lager[0].Preis);
            Tap(w, "prog-cmd-hb-verb"); Assert.NotNull(w.TryFind<StackPanel>("hb-bohrmass")); Assert.NotNull(w.TryFind<StackPanel>("hb-quellen"));
            Tap(w, "prog-cmd-hb-v-einkauf"); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("19,90") || x.Contains("39,80") || x.Contains("59,70"));
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(Exportiere(w, HK, "pdf")), 0, 5));
            Assert.Contains("ENTITIES", File.ReadAllText(Exportiere(w, HK, "dxf"))); Exportiere(w, HK, "einkauf");
            var csv = Exportiere(w, HK, "csv"); var kopie = Path.Combine(root, "stueck.csv"); File.Copy(csv, kopie);
            var d2 = Open(w, HK); w.HbImport(d2, kopie); Assert.Equal(n, MainWindow.HbProjekt(d2).Teile.Sum(t => t.Anzahl)); Assert.Equal("Seite lang", MainWindow.HbProjekt(d2).Teile[0].Name);
            w.HbZuschnitt(d2); w.HbReste(d2); Assert.Contains(MainWindow.HbProjekt(d2).Lager, l => l.Rest);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823b Mikrocontroller: erster Schritt → doppelter Pin wird rot gemeldet → anderer Pin → Sketch → Ordner, PDF, CSV, ZIP → .ino wieder einlesen")]
    public void Mcu_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MK); Tap(w, "prog-first-step"); Tap(w, "mc-neu-add"); var p = MainWindow.McProjekt(d); Assert.Equal(2, p.Teile.Count);
            string pin = p.Teile[0].Pins.Values.Single(), zweiter = p.Teile[1].Pins.Values.Single(); Assert.NotEqual(pin, zweiter);
            Tap(w, "mc-item-1"); Tap(w, "mc-pin-" + pin); Assert.Contains(Mcu.Pruefen(MainWindow.McProjekt(d)), x => x.Fehler && x.Pin == pin); Assert.Contains(w.GetLogicalTexts(), x => x.StartsWith("Pins (", StringComparison.Ordinal));
            Tap(w, "mc-pin-" + zweiter); Assert.DoesNotContain(Mcu.Pruefen(MainWindow.McProjekt(d)), x => x.Fehler);
            Tap(w, "prog-cmd-mc-sketch"); Assert.NotNull(w.TryFind<Control>("mc-editor"));
            var ino = Exportiere(w, MK, "ordner"); Assert.Equal(".ino", Path.GetExtension(ino)); Assert.Equal(Path.GetFileNameWithoutExtension(ino), Path.GetFileName(Path.GetDirectoryName(ino)));
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(Exportiere(w, MK, "pdf")), 0, 5)); Assert.Contains(pin, File.ReadAllText(Exportiere(w, MK, "csv")));
            using (var z = ZipFile.OpenRead(Exportiere(w, MK, "zip"))) Assert.Contains(z.Entries, e => e.FullName.EndsWith(".ino", StringComparison.Ordinal));
            var vorher = MainWindow.McProjekt(d); var d2 = Open(w, MK); w.McImport(d2, ino); var nachher = MainWindow.McProjekt(w.ProgramActive(MK)!); Assert.Empty(MainWindow.McProjekt(d2).Teile); // T-0823k: kommt als neues Dokument
            Assert.Equal(vorher.Code, nachher.Code); Assert.Equal(vorher.Teile.Select(t => t.Pins.Values.Single()), nachher.Teile.Select(t => t.Pins.Values.Single()));
        }
        finally { w.Close(); }
    }

    // ===================================================================== Board: nur mit Ja

    [AvaloniaFact(DisplayName = "T-0823b Mikrocontroller: Hochladen und Monitor zeigen erst eine Vorschau; „Nein“ ruft nichts auf, „Ja“ lädt (Ersatz); Monitor liest mit und stoppt; Protokoll ohne Anschluss")]
    public async Task Mcu_hochladen_nur_nach_ja()
    {
        var (w, _, _) = Ui.Open(); var cli = new FakeCli(); MainWindow.McuSystemOverride = cli;
        try
        {
            var d = Open(w, MK, "beispiel"); Tap(w, "prog-cmd-mc-suchen"); await Fertig(w); Assert.Equal("1 Anschluss gefunden.", w.ProgramMessage(MK));
            Tap(w, "prog-cmd-mc-hochladen"); Assert.NotNull(w.GtPlan(MK)); Tap(w, "mc-plan-nein"); Assert.Null(w.GtPlan(MK)); Assert.DoesNotContain(cli.Aufrufe, a => a.StartsWith("upload", StringComparison.Ordinal));
            Tap(w, "prog-cmd-mc-hochladen"); Tap(w, "mc-plan-ja"); await Until(() => cli.Aufrufe.Any(a => a.StartsWith("upload", StringComparison.Ordinal)), was: w.ProgramMessage(MK));
            await Until(() => w.ProgramMessage(MK).Contains("läuft auf dem"), was: w.ProgramMessage(MK)); Settle();
            Tap(w, "prog-cmd-mc-monitor"); Assert.False(w.McMonitorLaeuft); Tap(w, "mc-plan-ja"); await Until(() => w.McMonitorZeilen.Contains("Wert 512")); Assert.True(w.McMonitorLaeuft);
            Settle(); Tap(w, "prog-cmd-mc-stopp"); Assert.False(w.McMonitorLaeuft);
            Assert.DoesNotContain(w.Core.Audit.ReadAll(), a => a.Detail.Contains("COM7") || a.Detail.Contains("Wert 512")); Assert.DoesNotContain("COM7", d.Data.ToJsonString());
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823b Mikrocontroller: Fehler im Sketch, fehlendes Board-Paket und fehlendes arduino-cli werden ehrlich gemeldet")]
    public async Task Mcu_fehler_ehrlich()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MK, "beispiel"); Tap(w, "prog-cmd-mc-uebersetzen"); Assert.Contains("kein arduino-cli", w.ProgramMessage(MK));
            var cli = new FakeCli { PaketFehlt = true }; MainWindow.McuSystemOverride = cli; Tap(w, "prog-cmd-mc-uebersetzen"); await Fertig(w);
            Assert.Contains("Board-Paket", w.ProgramMessage(MK)); Assert.DoesNotContain(cli.Aufrufe, a => a.StartsWith("compile", StringComparison.Ordinal));
            cli.PaketFehlt = false; cli.SketchFehler = true; Tap(w, "prog-cmd-mc-uebersetzen"); await Fertig(w);
            Assert.Equal("Der Sketch hat Fehler.", w.ProgramMessage(MK)); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("'lde' was not declared"));
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823b Zugangsdaten: getipptes WLAN-Passwort kommt nie in Dokument, Export, KI-Sicht oder Protokoll; nur der Übersetzer bekommt es")]
    public async Task Mcu_zugangsdaten_bleiben_draussen()
    {
        var (w, _, root) = Ui.Open(); var cli = new FakeCli(); MainWindow.McuSystemOverride = cli;
        try
        {
            var d = Open(w, MK, "esp32"); Tap(w, "prog-cmd-mc-v-code"); var ed = w.Find<AvaloniaEdit.TextEditor>("mc-editor");
            ed.Document.Text = "#include <WiFi.h>\nconst char* password = \"" + Passwort + "\";\nvoid setup() { WiFi.begin(\"Netz\", password); }\nvoid loop() {}\n";
            Tap(w, "prog-cmd-mc-v-board"); Assert.DoesNotContain(Passwort, d.Data.ToJsonString()); Assert.Contains("SECRET_", MainWindow.McProjekt(d).Code); Assert.DoesNotContain(Passwort, ed.Document.Text);
            w.Find<TextBox>("mc-g-secret-pass").Text = Passwort; Settle(); Tap(w, "prog-cmd-mc-uebersetzen"); await Fertig(w); Assert.Contains(Passwort, cli.GeheimDatei);
            foreach (var x in new[] { "ordner", "csv", "pdf", "zip" })
            {
                var f = Exportiere(w, MK, x); var dateien = x == "ordner" ? Directory.GetFiles(Path.GetDirectoryName(f)!) : [f]; if (x == "zip") { var z = Path.Combine(root, "zip"); ZipFile.ExtractToDirectory(f, z); dateien = Directory.GetFiles(z, "*", SearchOption.AllDirectories); }
                Assert.All(dateien, g => Assert.DoesNotContain(Passwort, Encoding.Latin1.GetString(File.ReadAllBytes(g))));
            }
            Assert.DoesNotContain(Passwort, MainWindow.McKiView(d.Data).ToJsonString()); Assert.DoesNotContain(w.Core.Audit.ReadAll(), a => a.Detail.Contains(Passwort));
            w.ProgramSave(MK); Settle();
            foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) { using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); using var r = new StreamReader(s, Encoding.Latin1); Assert.False(r.ReadToEnd().Contains(Passwort), f); }
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    // ===================================================================== Rechte

    [AvaloniaFact(DisplayName = "T-0823b Rechte: Kinderprofil darf nicht hochladen, mitlesen oder Pakete laden – Satz, Protokoll „rbac.denied“, kein Aufruf")]
    public async Task Kind_kein_eingriff()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { ProgramBand = true };
        w.Show(); Settle(); var cli = new FakeCli(); MainWindow.McuSystemOverride = cli;
        try
        {
            var d = Open(w, MK, "beispiel", UserLevel.Einfach); await w.McSuchen(d); cli.Aufrufe.Clear();
            Assert.False(w.McHochladenPlan(d)); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(MK));
            Assert.False(w.McMonitorPlan(d)); Assert.False(w.McPaketPlan(d)); w.McBibliothek(d, "Servo", true); Assert.False(w.McBibPlan(d));
            Assert.Null(w.GtPlan(MK)); Assert.Empty(cli.Aufrufe); Assert.True(w.Core.Audit.ReadAll().Count(a => a.Action == "rbac.denied") >= 4);
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823b KI-Sperre: Während Claude oder die KI bedient, lösen Übersetzen, Suchen, Hochladen, Monitor, „Ja“ und beide Importe nichts aus; danach wirkt es für die Person")]
    public async Task Ki_loest_nichts_aus()
    {
        var (w, _, root) = Ui.Open(); var cli = new FakeCli(); MainWindow.McuSystemOverride = cli; var feld = typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        try
        {
            Assert.True(ClaudeActions.DiskEffect("mc-plan-ja"));
            var d = Open(w, MK, "beispiel"); await w.McSuchen(d); Assert.True(w.McHochladenPlan(d)); cli.Aufrufe.Clear(); var vorher = d.Data.ToJsonString();
            var ino = Path.Combine(root, "Probe", "Probe.ino"); Directory.CreateDirectory(Path.GetDirectoryName(ino)!); File.WriteAllText(ino, "void setup(){}\nvoid loop(){}\n"); var csv = Path.Combine(root, "t.csv"); File.WriteAllText(csv, "Name;Länge;Breite;Dicke\nBrett;500;200;18\n");
            var h = Open(w, HK); feld.SetValue(w, 1);
            await w.GtPlanAusfuehren(MK); await w.McUebersetzen(d); await w.McSuchen(d); Assert.False(w.McHochladenPlan(d)); Assert.False(w.McMonitorPlan(d)); Assert.False(w.McPaketPlan(d)); w.McImport(d, ino); w.HbImport(h, csv); Settle();
            Assert.Empty(cli.Aufrufe); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Empty(MainWindow.HbProjekt(h).Teile); Assert.NotNull(w.GtPlan(MK));
            feld.SetValue(w, 0); w.HbImport(h, csv); Assert.Single(MainWindow.HbProjekt(h).Teile); await w.GtPlanAusfuehren(MK); Assert.Contains(cli.Aufrufe, a => a.StartsWith("upload", StringComparison.Ordinal));
        }
        finally { feld.SetValue(w, 0); MainWindow.McuSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823b Claude-Weg Ende zu Ende: Claude klickt über die echte Brücke „Ja“ beim Hochladen, „Übersetzen“, „Boards suchen“ (auch den Seitenknopf) und die Importe – nichts davon läuft")]
    public async Task Claude_loest_board_nicht_aus()
    {
        var (w, _, root) = Ui.Open(); var cli = new FakeCli(); MainWindow.McuSystemOverride = cli;
        try
        {
            var d = Open(w, MK, "beispiel"); await w.McSuchen(d); Assert.True(w.McHochladenPlan(d)); w.Show(MK); Settle(); cli.Aufrufe.Clear();
            var m = await PlatteE2E.Bridge(w, MK, Path.Combine(root, "claude-mc")); await PlatteE2E.Klick(w, m, "mc-plan-ja", ja: true); Settle(); Assert.NotNull(w.GtPlan(MK));
            foreach (var k in new[] { "prog-cmd-mc-uebersetzen", "prog-cmd-mc-suchen", "mc-b-suchen", "prog-cmd-mc-hochladen", "prog-cmd-mc-monitor", "prog-cmd-mc-paket", "prog-cmd-mc-einrichten", "prog-cmd-mc-import" }) { var r = await PlatteE2E.Klick(w, m, k, ja: true); Settle(); Assert.True(r.Failed, k + ": " + r.Text); }
            Assert.Empty(cli.Aufrufe);
            Open(w, HK); m = await PlatteE2E.Bridge(w, HK, Path.Combine(root, "claude-hb")); var imp = await PlatteE2E.Klick(w, m, "prog-cmd-hb-import", ja: true); Assert.True(imp.Failed, imp.Text);
        }
        finally { PlatteE2E.End(); MainWindow.McuSystemOverride = null; w.Close(); }
    }

    // ===================================================================== KI-Fachaktionen

    [AvaloniaFact(DisplayName = "T-0823b KI: Möbel und Bauteile erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; KI sieht weder Notiz noch Code; Vorhandenes ist geschützt")]
    public async Task Ki_vorschau_ja_rueckgaengig()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; w.InstalledModelsOverride = () => [new InstalledModel("ersatz", 1)];
        try
        {
            foreach (var (key, tpl, plan, prompt) in new[] { (HK, "tisch", Plan("moebel.anlegen", new JsonObject { ["art"] = "kasten", ["breite"] = "500", ["hoehe"] = "300", ["tiefe"] = "300" }), "Leg einen Kasten an: 50 cm breit, 30 hoch, 30 tief"), (MK, "beispiel", Plan("bauteile.anlegen", new JsonObject { ["teile"] = "led, servo" }), "Leg noch eine LED und einen Servo an") })
            {
                var ki = new FixedKi(_ => plan); w.KiBackendsOverride = () => [ki]; var d = Open(w, key, tpl); var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
                Assert.Equal("vorschau", await Ask(w, key, prompt)); Assert.Equal(vorher, d.Data.ToJsonString());
                Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
                Assert.Equal(hist + 1, d.History.Count); Assert.NotEqual(vorher, d.Data.ToJsonString());
                if (key == MK) Assert.DoesNotContain(ki.Texte, t => t.Contains("void setup()"));
                Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(key)!.Data.ToJsonString());
            }
            var a = Holz.Vorlage("tisch"); var q = Holz.Lesen(a); q.Teile[0].L = 5; Assert.NotNull(MainWindow.HbKiCheck(a, Holz.Json(q)));
            var m = Mcu.Beispiel(); var r = Mcu.Lesen(m); r.Code = "void setup(){} void loop(){}"; Assert.NotNull(MainWindow.McKiCheck(m, Mcu.Json(r)));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    // ===================================================================== Echtlauf

    [AvaloniaFact(DisplayName = "T-0823b ECHT: lokale KI (Ollama) in beiden Studios – nur mit TRENDO_T0823B_ECHT")]
    public async Task Real_local_ki()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0823B_ECHT") is not { Length: > 0 } ordner) { Assert.Skip("Echtlauf nur mit TRENDO_T0823B_ECHT=<Ordner> (braucht Ollama mit Modell)."); return; }
        Directory.CreateDirectory(ordner); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var log = new StringBuilder(); void L(string s) => log.AppendLine(s);
        async Task Lauf(string key, string titel, ProgramDocument d, string prompt, Action pruefe)
        {
            L(""); L("## " + titel); var vorher = d.Data.ToJsonString(); var hist = d.History.Count; var seen = w.Core.Audit.ReadAll().Count; var sw = System.Diagnostics.Stopwatch.StartNew();
            var ph = await Ask(w, key, prompt, 900_000); L($"- Auftrag: {prompt}"); L($"- Phase nach {sw.Elapsed.TotalSeconds:F0} s: {ph} – {w.AssistLast?.Message}"); L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`");
            Assert.Equal("vorschau", ph); Assert.Equal(vorher, d.Data.ToJsonString()); Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} – {w.ProgramMessage(key)}"); Assert.True(w.AssistLast.Value.Phase == "fertig", w.AssistLast.Value.Message); Assert.Equal(hist + 1, d.History.Count); pruefe();
            Tap(w, "assist-undo"); var zurueck = vorher == w.ProgramActive(key)!.Data.ToJsonString(); L($"- Rückgängig: Dokument wie vorher = {zurueck}"); Assert.True(zurueck);
            foreach (var a in w.Core.Audit.ReadAll().Skip(seen).Where(a => a.Action.StartsWith("ki.", StringComparison.Ordinal) || a.Action.StartsWith("assist.", StringComparison.Ordinal))) L($"  - Protokoll: {a.Action} {a.Detail}");
        }
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()]; Ui.UseRealModels(w); _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            L("# T-0823b ECHT: Elektronik & Werkstatt mit lokaler KI"); L($"Datum: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}"); L($"Ollama 127.0.0.1:11434 · Modell {w.KiModelChoice.Model}. Bedienung über die Oberfläche, Fenster headless. Claude nicht beteiligt, kein Board, kein Anschluss.");
            var h = Open(w, HK);
            await Lauf(HK, "Werkstatt & Holzbau: moebel.anlegen", h, "Plane ein Regal, 80 cm breit, 1,80 m hoch, 30 cm tief, mit 4 Böden aus Buche Leimholz.", () =>
            {
                var p = MainWindow.HbProjekt(h); var (b, t, hoch) = Holz.Aussen(p); var plan = Saege.Rechnen(p); L($"- Ergebnis: {p.Teile.Sum(x => x.Anzahl)} Stücke, außen {b} × {t} × {hoch} mm, Material {p.Teile[0].Material}, Zuschnitt geprüft: {Saege.Pruefen(p, plan).Count == 0} ({plan.Tafeln.Count} Platten)");
                Assert.Equal((800, 300, 1800), (b, t, hoch)); Assert.Empty(Saege.Pruefen(p, plan));
            });
            var m = Open(w, MK);
            await Lauf(MK, "Mikrocontroller: bauteile.anlegen", m, "Ich möchte an einem ESP32 zwei LEDs und einen Taster anschließen.", () =>
            {
                var p = MainWindow.McProjekt(m); L($"- Ergebnis: {p.Board}, {string.Join("; ", p.Teile.Select(t => t.Art + " an " + string.Join("/", t.Pins.Values)))}, Fehler: {Mcu.Pruefen(p).Count(x => x.Fehler)}");
                Assert.Equal("esp32", p.Board); Assert.Equal(2, p.Teile.Count(t => t.Art == "led")); Assert.Single(p.Teile, t => t.Art == "taster"); Assert.DoesNotContain(Mcu.Pruefen(p), x => x.Fehler);
            });
            L(""); L("Ergebnis: bestanden.");
        }
        catch (Exception ex) { L(""); L("FEHLER: " + ex.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(ordner, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>").Replace(Environment.MachineName, "<pc>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close();
        }
    }
}
