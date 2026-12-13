using System.Text.Json.Nodes;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829f4: Doppelte Schlüssel – beim Laden gilt der letzte Wert, beim Schreiben lehnt Trendo sie ab.</summary>
public class T0829f4DoppelteTests
{
    static void Mit(string json, Action<string> tun)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "trendo-test-" + Guid.NewGuid().ToString("N"))).FullName; var p = Path.Combine(dir, "x.tdoc"); File.WriteAllText(p, json);
        try { tun(p); } finally { Directory.Delete(dir, true); }
    }

    [Theory(DisplayName = "T-0829f4 Laden: doppelte Schlüssel oben, verschachtelt, in Listen, in den Begleitdaten und anders geschrieben – der letzte Wert gilt, die Datei bleibt bytegleich, nach dem Speichern ist sie sauber")]
    [InlineData("""{"format":"tdoc","format":"tdoc","version":1,"studio":"x","title":"alt","title":"t","data":{"a":2}}""", """{"a":2}""")]
    [InlineData("""{"format":"tdoc","version":1,"studio":"x","title":"t","data":{"a":1,"b":[],"a":2}}""", """{"a":2,"b":[]}""")]
    [InlineData("""{"format":"tdoc","version":1,"studio":"x","title":"t","data":{"a":{"b":1,"b":{"c":1,"c":1.50}},"l":[[{"d":1,"d":null}],true]}}""", """{"a":{"b":{"c":1.50}},"l":[[{"d":null}],true]}""")]
    [InlineData("""{"format":"tdoc","version":1,"studio":"x","title":"t","data":{"a":1,"\u0061":"ä"},"meta":{"m":1,"m":2}}""", """{"a":"ä"}""")]
    [InlineData("""{"format":"tdoc","version":1,"studio":"x","title":"t","data":{"alt":1},"data":{"a":2}}""", """{"a":2}""")]
    public void Laden(string json, string soll) => Mit(json, p =>
    {
        var d = ProgramDocument.Load(p, "x"); Assert.True(JsonNode.DeepEquals(JsonNode.Parse(soll), d.Data), d.Data.ToJsonString()); Assert.Equal("t", d.Title); Assert.False(d.Dirty); Assert.Equal(json, File.ReadAllText(p));
        if (json.Contains("meta")) Assert.Equal(2, (int)d.Meta["m"]!);
        d.Edit("Neu", x => x["neu"] = 1); d.Save(p, keepVersion: false); Assert.Null(JsonDoppelt.Finden(File.ReadAllText(p))); Assert.True(ProgramDocument.Load(p).Data.ContainsKey("neu")); Assert.True(d.Undo()); Assert.True(JsonNode.DeepEquals(JsonNode.Parse(soll), d.Data));
    });

    [Theory(DisplayName = "T-0829f4 Laden: wirklich kaputte Dateien bleiben kaputt und melden sich auf Deutsch"), InlineData("""{"format":"tdoc","data":{"a":1,"a":2}"""), InlineData("""{"format":"tdoc","format":1,"data":{}}"""), InlineData("""{"format":"tdoc","data":1,"data":[1]}"""), InlineData("""{"format":"tdoc","data":{"a":1,"a":2,"\ud800":1}}""")]
    public void Kaputt(string json) => Mit(json, p => { var e = Assert.Throws<InvalidDataException>(() => ProgramDocument.Load(p)); Assert.StartsWith("Diese Datei ist keine", e.Message); Assert.Equal(json, File.ReadAllText(p)); });

    [Fact(DisplayName = "T-0829f4 Schreiben: Profi-Stufe, Claude-Werkzeug und Assistent lehnen doppelte Schlüssel auf Deutsch ab, das Dokument bleibt unverändert")]
    public async Task Schreiben()
    {
        var d = new ProgramDocument("x", "t", new JsonObject { ["a"] = new JsonObject { ["b"] = 1 }, ["text"] = "alt" }); var vor = d.Data.ToJsonString();
        void Nein<T>(Action tun) where T : Exception { var e = Assert.Throws<T>(tun); Assert.Contains("„c“ steht doppelt", e.Message); Assert.Equal(vor, d.Data.ToJsonString()); Assert.False(d.CanUndo); Assert.False(d.Dirty); }
        foreach (var j in new[] { """{"c":1,"c":2}""", """{"a":[{"c":1,"\u0063":2}]}""" }) Nein<InvalidDataException>(() => d.ReplaceData(j));
        JsonNode Wert() => JsonNode.Parse("""{"c":1,"c":2}""")!;
        Nein<ArgumentException>(() => d.Edit("x", x => DocPath.Set(x, "a", Wert()))); Nein<ArgumentException>(() => AssistChain.CheckEdit(d.Data, "neu", DocPath.Unwrap("""[{"c":1,"c":2}]""")));
        Nein<ArgumentException>(() => d.Edit("x", x => AssistChain.ApplyEdit(x, "a", """{"c":1,"c":2}""")));
        d.Edit("Text", x => AssistChain.ApplyEdit(x, "text", """{"c":1,"c":2}""")); Assert.Equal("""{"c":1,"c":2}""", (string?)d.Data["text"]); // ein Textfeld darf so einen Text enthalten

        var lief = 0; var mcp = new TrendoMcp([new("w", "", TrendoMcp.Schema(), _ => { lief++; return Task.FromResult(new McpResult("ok")); })]);
        foreach (var a in new[] { """{"pfad":"a","c":1,"c":2}""", """{"pfad":"a","wert":{"c":1,"c":2}}""" })
        {
            var r = await mcp.HandleAsync(JsonNode.Parse($$$"""{"id":1,"method":"tools/call","params":{"name":"w","arguments":{{{a}}}}}""")); Assert.Contains("„c“ steht doppelt", r!["result"]!["content"]![0]!["text"]!.GetValue<string>()); Assert.True((bool)r["result"]!["isError"]!);
        }
        Assert.Equal(0, lief);
    }
}
