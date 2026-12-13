using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829f4: Doppelte Schlüssel in vier Programmen – Profi-Stufe und Claude-Werkzeug lehnen ab, eine Datei aus 0.9.149 öffnet sich.</summary>
[Collection("Claude")]
public class T0829f4_Ui
{
    static async Task<JsonObject> Ruf(TrendoMcp m, string args)
    {
        var t = m.HandleAsync(JsonNode.Parse($$$"""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"dokument_setzen","arguments":{{{args}}}}}"""));
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        return (await t)!["result"]!.AsObject();
    }
    static T In<T>(Button host, string name) where T : Control => ((Control)((Flyout)host.Flyout!).Content!).GetLogicalDescendants().OfType<T>().First(c => c.Name == name);

    [AvaloniaTheory(DisplayName = "T-0829f4 Doppelte Schlüssel: Profi-Stufe und Claude werden auf Deutsch abgelehnt, nichts ändert sich; eine Datei aus 0.9.149 öffnet sich, bleibt bytegleich und ist nach dem Speichern sauber")]
    [InlineData(MainWindow.QuizKey), InlineData(MainWindow.CvKey), InlineData("quellen-programm"), InlineData("bild-ki-programm")]
    public async Task Vier_programme(string key)
    {
        var (w, _, root) = Ui.Open(); var ordner = Directory.CreateDirectory(Path.Combine(root, "f4")).FullName;
        try
        {
            var m = w.ClaudeBridgeForTest(ordner); var d = w.ProgramNew(key, MainWindow.Programs[key].Templates.First(t => t.Id != "leer").Id); w.Show(key); w.ProgramSetLevel(UserLevel.Profi, key); Settle();
            var vor = d.Data.ToJsonString(); var schritte = d.History.Count; var feld = d.Data.First().Key;
            void Unveraendert(string meldung) { Assert.Contains("steht doppelt", meldung); Assert.Equal(vor, d.Data.ToJsonString()); Assert.Equal(schritte, d.History.Count); }

            foreach (var json in new[] { $$"""{"{{feld}}":1,{{vor[1..]}}""", vor[..^1] + ""","neu":[{"x":1,"x":2}]}""" })
            {
                var b = w.Find<Button>("prog-data"); In<TextBox>(b, "prog-data-text").Text = json; In<Button>(b, "prog-data-apply").Press(); Settle(); Unveraendert(w.ProgramMessage(key)!);
            }
            foreach (var args in new[] { """{"pfad":"neu","wert":{"x":1,"x":2}}""", """{"pfad":"neu","wert":"{\"x\":1,\"x\":2}"}""", """{"pfad":"neu","wert":"[{\"x\":1,\"x\":2}]"}""", """{"pfad":"neu","wert":1,"wert":2}""" })
            {
                var r = await Ruf(m, args); Assert.True((bool)r["isError"]!); Unveraendert((string)r["content"]![0]!["text"]!);
            }

            // Datei wie aus 0.9.149: oben und verschachtelt doppelt, der letzte Wert ist der richtige
            var f = Path.Combine(ordner, "alt.tdoc"); var wurzel = JsonNode.Parse(d.Serialize())!.AsObject(); var daten = wurzel["data"]!.AsObject(); daten["zusatz"] = new JsonObject { ["x"] = 2 }; var soll = daten.ToJsonString();
            wurzel["data"] = "@@"; File.WriteAllText(f, wurzel.ToJsonString().Replace("\"@@\"", $$"""{"{{feld}}":"falsch",{{soll[1..]}}""").Replace("\"zusatz\":{", "\"zusatz\":{\"x\":1,")); var bytes = File.ReadAllBytes(f);
            var neu = w.ProgramOpen(key, f); w.Show(key); Settle(); Assert.Null(JsonDoppelt.Finden(neu.Data)); Assert.Equal(2, (int)neu.Data["zusatz"]!["x"]!); Assert.NotEqual("falsch", neu.Data[feld]!.ToJsonString().Trim('"')); Assert.Equal(d.Data[feld]!.ToJsonString(), neu.Data[feld]!.ToJsonString());
            Assert.Equal(bytes, File.ReadAllBytes(f)); Assert.NotNull(w.TryFind<Button>("prog-data"));
            neu.Set("bemerkung", "neu"); neu.Save(f, keepVersion: false); Assert.Null(JsonDoppelt.Finden(File.ReadAllText(f))); Assert.Equal("neu", ProgramDocument.Load(f).Text("bemerkung"));
        }
        finally { w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); }
    }
}
