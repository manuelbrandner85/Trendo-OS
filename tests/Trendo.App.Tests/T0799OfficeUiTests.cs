using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0799 Office- und Oberflächen-Restpunkte: goldene Hauptaktion je Systemseite (Befund T-0764), Werkzeugleiste des App-Baukastens bei 1600 px (Befund T-0765).</summary>
public class T0799OfficeUi(ITestOutputHelper log)
{
    static void Settle() { for (var i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs(); }

    static List<Button> Gold(MainWindow w) => [.. w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && MainWindow.IsGold(b))];

    /// <summary>Systemseiten aus T-0763 (Alles prüfen, Leistung, Rückfall, Reparieren, Ressourcen) und T-0764 (Programme pflegen/starten/prüfen/extern, Geräte).</summary>
    public static readonly string[] Systemseiten = ["prog-pflege", "prog-start", "prog-pruefen", "prog-extern", "qual-check", "qual-leistung", "qual-rueckfall", "heilung", "ressourcen", "geraete"];

    [AvaloniaFact(DisplayName = "T-0799 P2: „Pflegen“ hat genau eine goldene Hauptaktion („Nach Updates schauen“); die anderen Knöpfe sind normal und funktionieren")]
    public void Pflegen_ein_goldener_knopf()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("prog-pflege"); Settle();
            var g = Gold(w);
            log.WriteLine("golden: " + string.Join(", ", g.Select(b => b.Name)));
            Assert.Equal(["upd-check"], g.Select(b => b.Name));
            // Funktion unverändert: „Zurücksetzen …“ fragt nach (normaler Stil), die Rückfrage hat wieder genau eine goldene Antwort
            var reset = w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "reset-ask");
            Assert.False(MainWindow.IsGold(reset));
            reset.Press(); Settle();
            Assert.Contains(w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>(), b => b.Name == "reset-yes");
            Assert.True(Gold(w).Count <= 1, string.Join(", ", Gold(w).Select(b => b.Name)));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0799 P2: Systemseiten aus T-0763/T-0764 zeigen höchstens eine goldene Hauptaktion")]
    public void Systemseiten_hoechstens_ein_goldener_knopf()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var bad = new List<string>();
        try
        {
            foreach (var key in Systemseiten)
            {
                w.Show(key); Settle();
                var g = Gold(w);
                log.WriteLine($"{key}: {g.Count} golden ({string.Join(", ", g.Select(b => b.Name ?? b.Content?.ToString()))})");
                if (g.Count > 1) bad.Add($"{key}: {string.Join(", ", g.Select(b => b.Name ?? b.Content?.ToString()))}");
            }
            Assert.True(bad.Count == 0, string.Join(" | ", bad));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0799 P3: App-Baukasten bei 1600 px – Werkzeugleiste einzeilig (gleiche Oberkante), alle Befehle erreichbar; schmal bricht sie sauber um, nichts abgeschnitten")]
    public void Baukasten_leiste_einzeilig()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("baukasten"); Settle();
            w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-tpl-einkaufsliste").Press(); Settle();
            w.UpdateLayout(); Settle();
            var bar = w.ActivePageRoot!.GetLogicalDescendants().OfType<Panel>().First(p => p.Name == "builder-toolbar");
            var items = bar.Children.Where(c => c.IsVisible && c.Bounds.Width > 1 && c is not Border).ToList();
            foreach (var c in items) log.WriteLine($"{c.Name}: x={c.Bounds.X:0} y={c.Bounds.Y:0} b={c.Bounds.Width:0}");
            log.WriteLine($"Leiste {bar.Bounds.Width:0} px breit");
            Assert.Single(items.Select(c => Math.Round(c.Bounds.Y)).Distinct());
            Assert.All(items, c => Assert.True(c.Bounds.Right <= bar.Bounds.Width + 0.5, $"{c.Name} abgeschnitten"));
            foreach (var n in new[] { "builder-view-phone", "builder-view-desk", "builder-undo", "builder-redo", "builder-preview", "builder-export", "builder-mehr" })
                Assert.Contains(w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>(), b => b.Name == n && b.IsEffectivelyVisible);
            // Überlauf „Mehr“: die seltenen Befehle bleiben erreichbar
            var mehr = w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-mehr");
            var menu = Assert.IsType<MenuFlyout>(mehr.Flyout);
            Assert.Equal(["builder-folder", "builder-veroeffentlichen"], menu.Items.OfType<MenuItem>().Select(m => m.Name));
            // schmal: sauber umbrechen, nichts abgeschnitten
            w.Width = 1100; w.UpdateLayout(); Settle();
            Assert.All(bar.Children.Where(c => c.IsVisible && c is not Border), c => Assert.True(c.Bounds.Right <= bar.Bounds.Width + 0.5, $"{c.Name} abgeschnitten bei 1100 px"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0799 K3: Claude-Steuerung findet „Ordner mit fertiger Seite“ und „Veröffentlichen …“ im Überlauf „Mehr“ über Name und Beschriftung")]
    public async Task Claude_findet_ueberlauf()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var folder = Path.Combine(Path.GetTempPath(), "trendo-t0799-k3-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(folder);
        try
        {
            var gefragt = new List<string>();
            w.ClaudeConsentOverride = q => { gefragt.Add(q); return Task.FromResult(false); }; // nichts wirklich veröffentlichen
            w.Show("baukasten"); Settle();
            w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "builder-tpl-einkaufsliste").Press(); Settle();
            var m = w.ClaudeBridgeForTest(folder, "baukasten");
            async Task<System.Text.Json.Nodes.JsonObject> Call(string tool, System.Text.Json.Nodes.JsonObject? args = null)
            {
                var t = m.HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = tool, ["arguments"] = args ?? [] } });
                for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
                Settle(); return (await t)!["result"]!.AsObject();
            }
            var seite = (string)(await Call("seite_lesen"))["content"]![0]!["text"]!;
            Assert.Contains("builder-folder", seite); Assert.Contains("builder-veroeffentlichen", seite);
            foreach (var ziel in new[] { "builder-veroeffentlichen", "Veröffentlichen …" })
            {
                var r = await Call("klicken", new System.Text.Json.Nodes.JsonObject { ["ziel"] = ziel });
                var text = (string)r["content"]![0]!["text"]!;
                log.WriteLine($"{ziel}: {text[..Math.Min(160, text.Length)]}");
                Assert.DoesNotContain("gibt es auf der Seite nicht", text);
            }
            Assert.NotEmpty(gefragt); // gefunden und – weil es nach außen geht – zuerst gefragt
        }
        finally { w.Close(); try { Directory.Delete(folder, true); } catch (IOException) { } }
    }
}
