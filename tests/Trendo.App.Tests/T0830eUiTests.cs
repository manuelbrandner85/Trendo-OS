using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829dHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0830e: Markt und Betrieb machen Unlesbares nicht mehr still zu 0; „Erlös“ und „kW“ gut lesbar im hellen Design; Claude trägt JSON-Zahlen richtig ein.</summary>
public class T0830e_Ui
{
    static TextBox Feld(MainWindow w, string name) => w.GetVisualDescendants().OfType<TextBox>().Last(t => t.Name == name);
    static void Druecke(MainWindow w, string name) { Settle(); w.GetVisualDescendants().OfType<Button>().Last(b => b.Name == name).Press(); Settle(); }

    [AvaloniaFact(DisplayName = "T-0830e Markt: unlesbarer Preis, Testziel und Ergebnis werden abgelehnt statt 0; „50 %“ ist 50; leer bleibt 0")]
    public void Markt()
    {
        var (w, root) = Fenster();
        try
        {
            w.Show("biz-markt"); Settle();
            Feld(w, "mk-c-name").Text = "A"; Feld(w, "mk-c-price").Text = "zehn"; Druecke(w, "mk-c-add");
            Assert.Empty(w.Competitors.All()); Assert.Equal("zehn", Feld(w, "mk-c-price").Text); // nichts übernommen, Text bleibt stehen
            Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("keine Zahl") == true);
            Feld(w, "mk-c-price").Text = "12,50 €"; Druecke(w, "mk-c-add");
            Assert.Equal(12.5, Assert.Single(w.Competitors.All()).Price);
            Feld(w, "mk-e-hyp").Text = "Hälfte kauft"; Feld(w, "mk-e-target").Text = "5O %"; Druecke(w, "mk-e-add");
            Assert.Empty(w.Experiments.All());
            Feld(w, "mk-e-target").Text = "50 %"; Druecke(w, "mk-e-add");
            Assert.Equal(50, Assert.Single(w.Experiments.All()).Target);
            Feld(w, "mk-e-res-0").Text = "viel"; Druecke(w, "mk-e-save-0");
            Assert.Null(w.Experiments.All()[0].Result);
            Feld(w, "mk-e-res-0").Text = "55 %"; Druecke(w, "mk-e-save-0");
            Assert.Equal(55, w.Experiments.All()[0].Result);
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0830e Betrieb: Tarifpreis, Kontaktwert, Kosten und Bestand nie still 0")]
    public void Betrieb()
    {
        var (w, root) = Fenster();
        try
        {
            w.Show("biz-betrieb"); Settle();
            Feld(w, "op-t-name").Text = "Basis"; Feld(w, "op-t-price").Text = "9,9,9"; Druecke(w, "op-t-add");
            Assert.Empty(w.BizTiers.All());
            Feld(w, "op-t-price").Text = "9,90"; Druecke(w, "op-t-add"); Assert.Equal(9.9, Assert.Single(w.BizTiers.All()).PriceMonth);
            Feld(w, "op-c-name").Text = "Anna"; Feld(w, "op-c-value").Text = "viel"; Druecke(w, "op-c-add");
            Assert.Empty(w.BizContacts.All());
            Feld(w, "op-c-value").Text = ""; Druecke(w, "op-c-add"); Assert.Equal(0, Assert.Single(w.BizContacts.All()).Value);
            Feld(w, "op-p-name").Text = "Tasse"; Feld(w, "op-p-cost").Text = "3"; Feld(w, "op-p-price").Text = "8"; Feld(w, "op-p-stock").Text = "zwölf"; Druecke(w, "op-p-add");
            Assert.Empty(w.BizProducts.All());
            Feld(w, "op-p-stock").Text = "12"; Druecke(w, "op-p-add"); Assert.Equal(12, Assert.Single(w.BizProducts.All()).Stock);
        }
        finally { Zu(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0830e Kontrast: „Erlös“ (Preise) und „kW“ (Heizung) mindestens 4,5:1 in allen vier Stilen")]
    [InlineData("trendo", "hell"), InlineData("windows", "hell"), InlineData("mac", "hell"), InlineData("linux", "hell"), InlineData("trendo", "dunkel"), InlineData("windows", "dunkel")]
    public void Kontrast(string stil, string design)
    {
        var (w, root) = Fenster(stil, design);
        try
        {
            var schlecht = new List<string>();
            foreach (var key in new[] { MainWindow.PreisKey, MainWindow.HeizungKey })
            {
                w.Show(key); w.ProgramNew(key, "beispiel"); w.Show(key); Settle();
                Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && (t.Text == "Erlös" || t.Text?.EndsWith(" kW") == true));
                schlecht.AddRange(Kontraste(w).Where(x => x.StartsWith("„Erlös“") || x.Contains(" kW“")));
            }
            Assert.True(schlecht.Count == 0, string.Join("\n", schlecht));
        }
        finally { Zu(w, root, stil, design); }
    }

    [AvaloniaFact(DisplayName = "T-0830e Claude-Brücke „feld_setzen“: JSON-Zahl 1.250 kommt als 1,25 an, nicht als 1250")]
    public async Task Bruecke()
    {
        var (w, root) = Fenster();
        try
        {
            w.Show("cnc"); Settle(); RealClick(w, w.GetVisualDescendants().OfType<Button>().Last(b => b.Name == "prog-tpl-leer" && b.IsEffectivelyVisible)); Settle();
            var m = w.ClaudeBridgeForTest(root, "cnc");
            foreach (var (json, soll) in new[] { ("1.250", 1.25m), ("2.375", 2.375m), ("0.125", 0.125m), ("1250", 1250m) })
            {
                var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = "feld_setzen", ["arguments"] = new JsonObject { ["ziel"] = "cnc-editor", ["wert"] = JsonNode.Parse(json) } } });
                for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
                Assert.False((bool)(await t)!["result"]!["isError"]!);
                Assert.Equal(soll, Trendo.Core.Finance.ParseAmount(Feld(w, "cnc-editor").Text!));
            }
        }
        finally { Zu(w, root); }
    }
}
