using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.Core.Programs;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823i: Querprüfung der sieben Technik-Studios nach dem Zusammenführen – Menüleiste, private Seiten, Geheimnisfelder über die echte Claude-Brücke.</summary>
[Collection("Claude")]
public class T0823iQuerpruefung_Ui
{
    static readonly string[] Neu = [MainWindow.HeimKey, MainWindow.HeizungKey, MainWindow.NetzplanKey, MainWindow.McuKey, MainWindow.HolzKey, MainWindow.GartenKey, MainWindow.RenoKey];
    const string Geheim = "Nur-Fuer-Den-Test-4711";

    static async Task<string> Ruf(TrendoMcp m, string tool, JsonObject args)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Assert.True(t.IsCompleted, tool + ": Schritt endete nicht"); Settle();
        return (string)(await t)!["result"]!["content"]![0]!["text"]!;
    }

    static ProgramDocument Open(MainWindow w, string key, string vorlage = "beispiel")
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Profi);
        w.Show(key); var d = w.ProgramNew(key, vorlage); w.Show(key); Settle(); return d;
    }

    [AvaloniaFact(DisplayName = "T-0823i: alle sieben Technik-Studios sind Hüllen-Programme (also in T-0822 „alle Hüllen-Programme“ enthalten); ab Werk ist kein Befehl der Knopfleiste sichtbar, jeder steht im Menü")]
    public void Menueleiste_aller_sieben()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramBand = false;
            foreach (var key in Neu)
            {
                Assert.True(MainWindow.Programs.ContainsKey(key), key);
                Open(w, key, MainWindow.Programs[key].Templates[0].Id);
                var menue = ((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => ProgramMenu.Flat(t.Items)).Select(i => i.Id).ToHashSet();
                foreach (var c in MainWindow.Programs[key].Ribbon.SelectMany(g => g.Item2))
                {
                    Assert.True(menue.Any(m => m == c.Name || m.EndsWith("-" + c.Name, StringComparison.Ordinal)), $"{key}: „{c.Label}“ ({c.Name}) fehlt im Menü");
                    Assert.DoesNotContain(w.GetLogicalDescendants().OfType<Button>(), b => b.Name == "prog-cmd-" + c.Name && b.IsEffectivelyVisible);
                }
            }
        }
        finally { w.ProgramBand = true; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823i: Heimautomation, Heizung, Netzplan und Mikrocontroller sind private Seiten – ohne Zustimmung gibt die Claude-Brücke weder Adressen noch Gerätenamen heraus")]
    public async Task Private_seiten_ohne_zustimmung()
    {
        var (w, _, root) = Ui.Open(); w.ClaudeConsentOverride = _ => Task.FromResult(false);
        try
        {
            foreach (var key in Neu.Take(4))
            {
                Assert.Contains(key, MainWindow.ClaudeSensitivePages);
                Assert.True(MainWindow.Programs[key] is { KiNurSicht: true, KiView: not null }, key); Assert.False(w.ClaudeArbeitsdateiErlaubt(key), key);
                Open(w, key);
                var r = await Ruf(w.ClaudeBridgeForTest(Path.Combine(root, "b-" + key), key), "seite_lesen", []);
                Assert.StartsWith("Nicht bestätigt", r); Assert.DoesNotContain("\"elemente\"", r);
            }
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823i: Auch mit Zustimmung liest und füllt Claude keine Zugangsdaten – Token der Heimautomation, WLAN-Passwort des Mikrocontrollers")]
    public async Task Geheimnisfelder_bleiben_zu()
    {
        var (w, _, root) = Ui.Open(); w.ClaudeConsentOverride = _ => Task.FromResult(true);
        try
        {
            async Task Pruefe(string key, string feld)
            {
                w.Find<TextBox>(feld).Text = Geheim; Settle();
                var m = w.ClaudeBridgeForTest(Path.Combine(root, "g-" + key), key);
                var r = await Ruf(m, "programm_oeffnen", new JsonObject { ["programm"] = key });
                r = await Ruf(m, "seite_lesen", []);
                Assert.Contains("\"elemente\"", r); Assert.DoesNotContain(Geheim, r); Assert.DoesNotContain(feld, r);
                await Ruf(m, "feld_setzen", new JsonObject { ["ziel"] = feld, ["wert"] = "von-claude" });
                Assert.Equal(Geheim, w.Find<TextBox>(feld).Text);
            }
            Open(w, MainWindow.HeimKey); w.Find<Button>("prog-cmd-hs-v-3").Press(); Settle();
            await Pruefe(MainWindow.HeimKey, "hs-v-geheim");
            Open(w, MainWindow.McuKey, "esp32"); w.Find<Button>("prog-cmd-mc-v-code").Press(); Settle();
            w.Find<AvaloniaEdit.TextEditor>("mc-editor").Document.Text = "const char* password = \"" + Geheim + "\";\nvoid setup() {}\nvoid loop() {}\n";
            w.Find<Button>("prog-cmd-mc-v-board").Press(); Settle();
            await Pruefe(MainWindow.McuKey, "mc-g-secret-pass");
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823i Terminbuchung: Claude sieht die Tage mit Namen und kann einen anderen Tag wählen")]
    public async Task Claude_waehlt_tag()
    {
        var (w, _, root) = Ui.Open(); MainWindow.BookingNowOverride = () => new DateTime(2026, 12, 7, 0, 30, 0);
        try
        {
            Open(w, MainWindow.BookingKey);
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "tb"), MainWindow.BookingKey);
            var r = await Ruf(m, "auswaehlen", new JsonObject { ["ziel"] = "bk-week", ["eintrag"] = "Donnerstag 10.12.: 14 freie Zeiten" });
            Assert.True(w.Find<ListBoxItem>("bk-day-3").IsSelected, r);
            Assert.NotNull(w.TryFind<Button>("bk-slot-3-0"));
        }
        finally { MainWindow.BookingNowOverride = null; w.Close(); }
    }
}
