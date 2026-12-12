using Trendo.Core;
using Trendo.Core.Shell;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0828c: Regeln des Startbildschirm-Editors ohne Oberfläche.</summary>
public class T0828cDesktopRulesTests
{
    static List<DesktopItem> Items(params string[] ids) => [.. ids.Select(i => new DesktopItem(i))];

    [Fact(DisplayName = "Desktop-Regeln: automatische Anordnung füllt wie bisher Zeile für Zeile (Trendo) bzw. Spalte für Spalte (Windows, Mac, GNOME)")]
    public void Fluss()
    {
        var h = DesktopRules.Arrange(Items("a", "b", "c", "d"), null, 3, 7, false, true, true);
        Assert.Equal(new DesktopCell(0, 1, 1), h["d"]); Assert.Equal(new DesktopCell(2, 0, 1), h["c"]);
        var v = DesktopRules.Arrange([new("pc", Fixed: true), .. Items("a", "b")], null, 5, 2, true, true, true);
        Assert.Equal(new DesktopCell(0, 0, 1), v["pc"]); Assert.Equal(new DesktopCell(1, 0, 1), v["b"]);
    }

    [Fact(DisplayName = "Desktop-Regeln: freie Plätze werden geklemmt, belegte Felder weichen aus, große Symbole überdecken nichts, kaputte Angaben schaden nicht")]
    public void Plaetze()
    {
        var p = new Dictionary<string, double[]> { ["a"] = [1, 1], ["b"] = [1, 1], ["c"] = [99, -5], ["d"] = [double.NaN, 1], ["e"] = [3] };
        var r = DesktopRules.Arrange([.. Items("a", "b", "c", "d", "e"), new("gross", true)], p, 4, 4, true, false, true);
        Assert.Equal(new DesktopCell(1, 1, 1), r["a"]); Assert.NotEqual(r["a"], r["b"]); Assert.Equal(new DesktopCell(3, 0, 1), r["c"]);
        var felder = r.Values.SelectMany(c => from x in Enumerable.Range(0, c.Span) from y in Enumerable.Range(0, c.Span) select (c.Col + x, c.Row + y)).ToList();
        Assert.Equal(6, r.Count); Assert.Equal(felder.Count, felder.Distinct().Count());
        Assert.Equal(1.3, DesktopRules.Arrange(Items("a"), new Dictionary<string, double[]> { ["a"] = [1.3, 0.4] }, 4, 4, false, false, false)["a"].Col);
        Assert.Equal(40, DesktopRules.Arrange([.. Enumerable.Range(0, 40).Select(i => new DesktopItem("i" + i))], Enumerable.Range(0, 40).ToDictionary(i => "i" + i, _ => new[] { 0.0, 0 }), 3, 3, true, false, true).Count); // Fläche voll: nichts geht verloren
    }

    [Fact(DisplayName = "Desktop-Regeln: Ordner – anlegen, zusammenlegen, herausnehmen; leere Ordner verschwinden, nie Ordner im Ordner, nichts doppelt")]
    public void Ordner()
    {
        List<string> icons = ["a", "b", "c", "d"]; var look = new DesktopLook();
        var f = DesktopRules.Group(icons, look, ["b", "c"])!; Assert.Equal(["a", f.Id, "d"], icons); Assert.True(DesktopRules.On(icons, look, "c"));
        var g = DesktopRules.Group(icons, look, [f.Id, "d"], f.Id, " Meine  Sachen ")!; Assert.Equal(["a", g.Id], icons); Assert.Equal(["b", "c", "d"], g.Items); Assert.Equal("Meine Sachen", g.Name); Assert.Single(look.Folders);
        DesktopRules.Add(icons, look, "c", 0); Assert.Equal(["c", "a", g.Id], icons); Assert.Equal(["b", "d"], g.Items);
        DesktopRules.TakeOut(icons, look, g.Id, "b"); DesktopRules.TakeOut(icons, look, g.Id, "d"); Assert.Empty(look.Folders); Assert.Equal(["c", "a", "d", "b"], icons.OrderBy(i => i == "d" ? 2 : i == "b" ? 3 : i == "c" ? 0 : 1));
        var k = DesktopRules.Group(icons, look, ["a", "b"])!; DesktopRules.Remove(icons, look, [k.Id]); Assert.False(DesktopRules.On(icons, look, "a")); Assert.Empty(look.Folders);
    }

    [Fact(DisplayName = "Desktop-Regeln: Umbenennen kürzt und säubert, leerer Name stellt den Programmnamen her, Entfernen räumt die Angaben auf")]
    public void Namen()
    {
        List<string> icons = ["a"]; var look = new DesktopLook(); look.Large.Add("a"); look.Places["mac"] = new() { ["a"] = [1, 1] };
        DesktopRules.Rename(look, "a", "  Ä  ö\n" + new string('x', 60), "Alt"); Assert.Equal(DesktopRules.MaxName, look.Names["a"].Length); Assert.StartsWith("Ä ö x", look.Names["a"]);
        DesktopRules.Rename(look, "a", " ", "Alt"); Assert.Empty(look.Names); DesktopRules.Rename(look, "a", "Neu", "Alt");
        DesktopRules.Remove(icons, look, ["a"]); Assert.Empty(look.Names); Assert.Empty(look.Large); Assert.Empty(look.Places["mac"]);
        Assert.False(char.IsHighSurrogate(DesktopRules.CleanName(new string('x', 39) + "😀")[^1]));
    }

    [Fact(DisplayName = "Desktop-Regeln: alte settings.json ohne die neuen Felder zeigt den bisherigen Desktop; von Hand beschädigte Werte werden repariert")]
    public void Laden()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-desk-" + Guid.NewGuid().ToString("N") + " Übergröße"); Directory.CreateDirectory(root);
        try
        {
            new UserSettings { DesktopIcons = ["CORE-05"] }.Save(root); var file = Directory.EnumerateFiles(root, "settings.json", SearchOption.AllDirectories).Single();
            var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject(); json.Remove("DesktopLook"); File.WriteAllText(file, json.ToJsonString());
            var s = UserSettings.Load(root); Assert.Equal(["CORE-05"], s.DesktopIcons); Assert.True(s.DesktopLook is { Auto: true, Grid: true, Labels: true, Size: "mittel" }); Assert.Equal(1, s.DesktopLook.Factor());
            json["DesktopLook"] = System.Text.Json.Nodes.JsonNode.Parse("""{"Size":"riesig","Folders":[null,{"Id":"x","Items":null},{"Id":"ordner:1","Name":" ","Items":["a","a","ordner:2"]}],"Names":null,"Large":null,"Places":{"mac":null}}"""); json["DesktopIcons"] = null; File.WriteAllText(file, json.ToJsonString());
            s = UserSettings.Load(root); Assert.Empty(s.DesktopIcons); Assert.Equal("mittel", s.DesktopLook.Size); Assert.Equal(["a"], Assert.Single(s.DesktopLook.Folders).Items); Assert.Empty(s.DesktopLook.Places); Assert.NotNull(s.DesktopLook.Names);
        }
        finally { Directory.Delete(root, true); }
    }
}
