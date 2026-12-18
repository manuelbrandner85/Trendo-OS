using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.Core.Haus;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829dHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0830f: Claude-Brücke meldet Ablehnungen, Pflichtwerte in Markt und Betrieb, Zahlenleser im Alltag, an der Kasse und im POD-Studio.</summary>
public class T0830f_Ui
{
    static TextBox Feld(MainWindow w, string name) => w.GetVisualDescendants().OfType<TextBox>().Last(t => t.Name == name);
    static void Druecke(MainWindow w, string name) { Settle(); w.GetVisualDescendants().OfType<Button>().Last(b => b.Name == name).Press(); Settle(); }
    static string Texte(MainWindow w) => string.Join(" | ", w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text));

    static async Task<JsonObject> Setzen(Trendo.Core.TrendoMcp m, string ziel, JsonNode wert)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = "feld_setzen", ["arguments"] = new JsonObject { ["ziel"] = ziel, ["wert"] = wert } } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        return (await t)!["result"]!.AsObject();
    }

    [AvaloniaFact(DisplayName = "T-0830f Claude-Brücke „feld_setzen“: lehnt das Programm den Wert ab (-2.375, 12345.678), kommt die Ablehnung mit Satz zurück, nichts gilt als gesetzt")]
    public async Task Bruecke_meldet_ablehnung()
    {
        var (w, root) = Fenster();
        try
        {
            w.Show(MainWindow.HeizungKey); var d = w.ProgramNew(MainWindow.HeizungKey, "beispiel"); w.HzSetMode(d, 2); w.Show(MainWindow.HeizungKey); Settle();
            var name = w.GetVisualDescendants().OfType<TextBox>().First(t => t.Name?.StartsWith("hz-a-preis-") == true && t.IsEffectivelyVisible).Name!;
            var m = w.ClaudeBridgeForTest(root, MainWindow.HeizungKey); w.ClaudeConsentOverride = _ => Task.FromResult(true); // „Preis“ fragt wie im echten Lauf nach
            var vorher = MainWindow.HzBuchVon(d).Heizarten[0].PreisCt;
            foreach (var schlecht in new[] { "-2.375", "12345.678" })
            {
                var r = await Setzen(m, name, JsonNode.Parse(schlecht)!);
                Assert.True((bool)r["isError"]!, schlecht + ": " + r.ToJsonString());
                Assert.Contains("nicht übernommen", (string)r["content"]![0]!["text"]!);
                Assert.Equal(vorher, MainWindow.HzBuchVon(d).Heizarten[0].PreisCt);
            }
            // Werte, die ein Feld nimmt, gelten weiter als gesetzt: T0830e_Ui.Bruecke (Code-Editor, 1.250 / 2.375 / 0.125 / 1250)
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0830f Markt und Betrieb: Tarifpreis, Mitbewerberpreis und Testziel leer werden verlangt statt 0")]
    public void Pflichtwerte()
    {
        var (w, root) = Fenster();
        try
        {
            w.Show("biz-betrieb"); Settle();
            Feld(w, "op-t-name").Text = "Basis"; Druecke(w, "op-t-add");
            Assert.Empty(w.BizTiers.All()); Assert.Contains("eine Zahl eintragen", Texte(w));
            w.Show("biz-markt"); Settle();
            Feld(w, "mk-c-name").Text = "A"; Druecke(w, "mk-c-add"); Assert.Empty(w.Competitors.All());
            Feld(w, "mk-e-hyp").Text = "Hälfte kauft"; Druecke(w, "mk-e-add"); Assert.Empty(w.Experiments.All());
            Assert.Contains("eine Zahl eintragen", Texte(w));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0830f Alltag: Geld umrechnen und Einheiten lesen „0.5“ als 0,5; „1.085“ als Kurs wird sichtbar als 1085 gelesen")]
    public void Alltag()
    {
        var (w, root) = Fenster();
        try
        {
            w.Show("alltag-helfer"); Settle();
            Feld(w, "cur-amount").Text = "100"; Feld(w, "cur-rate").Text = "1,085"; Druecke(w, "cur-run");
            var a = w.GetVisualDescendants().OfType<TextBlock>().Last(t => t.Name == "unit-result").Text!; Assert.Contains("108,5", a); Assert.DoesNotContain("gelesen", a);
            Feld(w, "cur-rate").Text = "1.085"; Druecke(w, "cur-run");
            Assert.Contains("gelesen als 1085", w.GetVisualDescendants().OfType<TextBlock>().Last(t => t.Name == "unit-result").Text);
            Feld(w, "cur-amount").Text = "0.5"; Feld(w, "cur-rate").Text = "2"; Druecke(w, "cur-run");
            Assert.StartsWith("= 1", w.GetVisualDescendants().OfType<TextBlock>().Last(t => t.Name == "unit-result").Text); // vorher 0.5 → 5 → „= 10“
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0830f Kasse: Rabatt „0.5 €“ ist 0,50 €, „1.25,5“ wird abgelehnt")]
    public void Kasse()
    {
        Assert.Equal((0m, 0.5m), MainWindow.ParseDiscount("0.5 €"));
        Assert.Equal((12.5m, 0m), MainWindow.ParseDiscount("12,5 %"));
        Assert.Equal((0m, 1250m), MainWindow.ParseDiscount("1.250 €"));
        Assert.Throws<ArgumentException>(() => MainWindow.ParseDiscount("1.25,5 €"));
    }
}
