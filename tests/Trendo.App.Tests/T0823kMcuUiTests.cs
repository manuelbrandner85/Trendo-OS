using System.ComponentModel;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core.Programs;
using Trendo.Core;
using Trendo.Core.Technik.Mcu;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823k Mikrocontroller in der Oberfläche: Automatik mit Zugangsdaten (16), Programm startet nicht (17), Einlesen als neues Dokument (18), Monitor und Plan-Karte (29), Kontrast der Pins (30).</summary>
[Collection("Claude")]
public class T0823kMcu_Ui
{
    const string MK = MainWindow.McuKey;
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static async Task Until(Func<bool> ok, string was) { for (var i = 0; i < 500 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), was); }
    static ProgramDocument Open(MainWindow w, string key, string tpl) { w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert); w.Show(key); var d = w.ProgramNew(key, tpl); w.Show(key); Settle(); return d; }
    static void Tick(MainWindow w) { typeof(MainWindow).GetMethod("McTick", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(w, [null, EventArgs.Empty]); Settle(); }

    /// <summary>Wie ein arduino-cli, das Windows nicht startet oder das viel ausgibt.</summary>
    sealed class Cli(bool startet = true, int zeilen = 0) : IMcuSystem
    {
        public int Hochgeladen;
        public async Task<CliAntwort> LaufAsync(IReadOnlyList<string> args, TimeSpan zeit, Action<string>? zeile = null, CancellationToken ct = default)
        {
            await Task.Yield(); if (!startet) throw new Win32Exception(193);
            if (args.Contains("upload")) Hochgeladen++;
            if (args[0] == "monitor") { await Task.Run(() => { for (var i = 1; i <= zeilen; i++) zeile?.Invoke("Zeile " + i); }, CancellationToken.None); await Task.Delay(Timeout.Infinite, ct).ContinueWith(_ => { }, TaskScheduler.Default); return new(-1, "", ""); }
            return new(0, args.Contains("core") ? """{"platforms":[{"id":"arduino:avr","installed_version":"1.8.6"},{"id":"esp32:esp32","installed_version":"3.0.0"}]}""" : args[0] == "board" ? """{"detected_ports":[{"port":{"address":"COM7","protocol":"serial"},"matching_boards":[{"name":"Arduino Uno","fqbn":"arduino:avr:uno"}]}]}"""
                : """{"success":true,"builder_result":{"executable_sections_size":[{"name":"text","size":924,"max_size":32256}]}}""", "");
        }
    }

    [AvaloniaFact(DisplayName = "T-0823k 16: Mit Passwort im Text sichert die Automatik die gesäuberte Fassung, der Editor bleibt; ein Rückgängig-Schritt; beim Verlassen wird auch der Editor sauber")]
    public void Automatik_sichert_gesaeubert()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MK, "esp32"); Tap(w, "prog-cmd-mc-v-code"); var ed = w.Find<AvaloniaEdit.TextEditor>("mc-editor"); var n = d.History.Count;
            var text = "// wichtige Arbeit\nchar pass[] = \"geheim123\";\n"; ed.Document.Text = text; Tick(w);
            Assert.Contains("wichtige Arbeit", MainWindow.McProjekt(d).Code); Assert.DoesNotContain("geheim123", d.Data.ToJsonString()); Assert.Equal(text, ed.Document.Text); Assert.Equal(n + 1, d.History.Count);
            Tick(w); w.Show(MK); Settle(); Assert.Equal(text, w.Find<AvaloniaEdit.TextEditor>("mc-editor").Document.Text); Assert.Equal(n + 1, d.History.Count);
            Tap(w, "prog-cmd-mc-v-pins"); Assert.DoesNotContain("geheim123", ed.Document.Text); Assert.Equal(n + 1, d.History.Count); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("erkannte Zugangsdaten"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k: Board wechseln erzeugt den Sketch neu; der alte Editortext überschreibt ihn danach nicht")]
    public void Editor_ueberschreibt_neuen_sketch_nicht()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MK, "beispiel"); Tap(w, "prog-cmd-mc-v-code"); Tap(w, "prog-cmd-mc-v-pins"); w.McBoard(d, "esp32"); w.Show(MK); Settle(); Assert.Contains("ESP32", MainWindow.McProjekt(d).Code);
            w.McTeilFeld(d, "name", "Neu"); Assert.Contains("ESP32", MainWindow.McProjekt(d).Code); Tap(w, "prog-cmd-mc-v-code"); Assert.Equal(MainWindow.McProjekt(d).Code, w.Find<AvaloniaEdit.TextEditor>("mc-editor").Document.Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 17: Startet arduino-cli nicht, kommt bei „Übersetzen“ und „Boards suchen“ ein Satz statt „Wird übersetzt …“")]
    public async Task Programm_startet_nicht()
    {
        var (w, _, _) = Ui.Open(); MainWindow.McuSystemOverride = new Cli(startet: false);
        try
        {
            var d = Open(w, MK, "beispiel");
            foreach (var lauf in new Func<Task>[] { () => w.McUebersetzen(d), () => w.McSuchen(d) })
            {
                var e = await Record.ExceptionAsync(lauf); Settle(); Assert.Null(e); Assert.False(w.GtBusy(MK)); var m = w.ProgramMessage(MK); Assert.DoesNotContain("Wird übersetzt", m); Assert.DoesNotContain("Suche angeschlossene", m); Assert.DoesNotContain("Win32", m); Assert.True(m.Length > 10, m);
            }
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 18: .ino einlesen öffnet ein neues Dokument, das offene Projekt bleibt unverändert")]
    public void Einlesen_als_neues_dokument()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MK, "beispiel"); var vorher = d.Data.ToJsonString(); int n = d.History.Count, docs = w.ProgramDocs(MK).Count; var ino = Path.Combine(root, "Blinker.ino"); File.WriteAllText(ino, "void setup(){}\nvoid loop(){}\n");
            w.McImport(d, ino); w.Show(MK); Settle(); var neu = w.ProgramActive(MK)!;
            Assert.Equal((vorher, n), (d.Data.ToJsonString(), d.History.Count)); Assert.NotSame(d, neu); Assert.Equal(docs + 1, w.ProgramDocs(MK).Count); Assert.Equal("Blinker", neu.Title); Assert.Contains("void loop", MainWindow.McProjekt(neu).Code);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 29: 20.000 Monitor-Zeilen auf einmal ändern die Anzeige nur wenige Male, die letzten 300 stehen da")]
    public async Task Monitor_gebuendelt()
    {
        var (w, _, _) = Ui.Open(); MainWindow.McuSystemOverride = new Cli(zeilen: 20_000);
        try
        {
            var d = Open(w, MK, "beispiel"); await w.McSuchen(d); Settle(); Assert.True(w.McMonitorPlan(d)); Settle(); var n = 0; var start = w.GtPlanAusfuehren(MK); await Until(() => start.IsCompleted, "Start");
            w.Find<SelectableTextBlock>("mc-monitor-text").PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) n++; };
            await Until(() => w.McMonitorZeilen.LastOrDefault() == "Zeile 20000", "letzte Zeile fehlt"); Assert.Equal(300, w.McMonitorZeilen.Count); Assert.InRange(n, 0, 60); w.McMonitorStopp();
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 29: Die Vorschau zum Hochladen gilt nur für ihr Dokument und ihren Stand")]
    public async Task Vorschau_gilt_nur_fuer_ihren_stand()
    {
        var (w, _, _) = Ui.Open(); var cli = new Cli(); MainWindow.McuSystemOverride = cli;
        try
        {
            var d = Open(w, MK, "beispiel"); await w.McSuchen(d); Settle(); Assert.True(w.McHochladenPlan(d)); Settle(); Assert.NotNull(w.TryFind<Button>("mc-plan-ja"));
            Open(w, MK, "leer"); Assert.Null(w.TryFind<Button>("mc-plan-ja")); await w.GtPlanAusfuehren(MK); Assert.Equal(0, cli.Hochgeladen);
            w.ProgramDocs(MK).Remove(w.ProgramActive(MK)!); w.Show(MK); Settle(); Assert.Same(d, w.ProgramActive(MK)); Assert.NotNull(w.TryFind<Button>("mc-plan-ja"));
            w.McTeilFeld(d, "name", "Andere LED"); w.Show(MK); Settle(); Assert.Null(w.TryFind<Button>("mc-plan-ja")); await w.GtPlanAusfuehren(MK); Assert.Equal(0, cli.Hochgeladen); Assert.Contains("noch einmal", w.ProgramMessage(MK));
            Assert.True(w.McHochladenPlan(d)); await w.GtPlanAusfuehren(MK); Assert.Equal(1, cli.Hochgeladen);
        }
        finally { MainWindow.McuSystemOverride = null; w.Close(); }
    }

    internal static double Kontrast(Color a, Color b)
    {
        static double L(Color c) { double F(byte x) { var v = x / 255.0; return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); } return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B); }
        double x = L(a), y = L(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    [AvaloniaFact(DisplayName = "T-0823k 30: Belegte Pins haben dunkle Schrift auf Gold mit Kontrast ab 4,5:1")]
    public void Belegte_pins_lesbar()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MK, "beispiel");
            foreach (var pin in MainWindow.McProjekt(d).Teile.SelectMany(t => t.Pins.Values))
            {
                var b = w.Find<Button>("mc-pin-" + pin); Color g = ((ISolidColorBrush)b.Background!).Color, s = ((ISolidColorBrush)((TextBlock)b.Content!).Foreground!).Color;
                Assert.True(Kontrast(g, s) >= 4.5, $"{pin}: {Kontrast(g, s):0.0}"); Assert.True(Kontrast(s, Colors.White) > Kontrast(g, Colors.White), "Schrift ist heller als der Grund");
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 29: Garten und Renovieren lesen nur CSV oder TXT bis 2 MB ein")]
    public void Listen_nur_begrenzt()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var g = Open(w, MainWindow.GartenKey, "leer"); var r = Open(w, MainWindow.RenoKey, "leer"); string gross = Path.Combine(root, "a.csv"), exe = Path.Combine(root, "a.exe"); File.WriteAllText(gross, new string(' ', 2_100_000)); File.WriteAllText(exe, "Name;Länge\n");
            foreach (var f in new[] { gross, exe }) { Assert.ThrowsAny<Exception>(() => w.GaEinlesen(g, f)); Assert.ThrowsAny<Exception>(() => w.ReEinlesen(r, f)); }
            Assert.Contains("größer", Assert.ThrowsAny<Exception>(() => w.GaEinlesen(g, gross)).Message); Assert.Contains("Endung", Assert.ThrowsAny<Exception>(() => w.ReEinlesen(r, exe)).Message);
        }
        finally { w.Close(); }
    }
}
