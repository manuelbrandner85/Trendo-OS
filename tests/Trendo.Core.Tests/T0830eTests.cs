using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830e: Zahlen aus KI- und Claude-Antworten. JSON schreibt mit Dezimalpunkt – 1.250 ist 1,25 und darf nie still zu 1250 werden.</summary>
public class T0830eTests
{
    static readonly AssistAction Variante = new("variante", "Variante anlegen", ["variante"], [new AssistParam("stunden", "Stunden"), new AssistParam("kurs", "Kurs")]);

    public static TheoryData<string, decimal> Zahlen => new() { { "1.250", 1.25m }, { "0.125", 0.125m }, { "2.375", 2.375m }, { "1250", 1250m }, { "-2.375", -2.375m }, { "1.5e3", 1500m }, { "12.50", 12.5m } };

    [Theory(DisplayName = "T-0830e Programm-Assistent: JSON-Zahl aus der KI behält ihren Wert"), MemberData(nameof(Zahlen))]
    public void Assistent(string json, decimal soll)
    {
        var p = AssistPlanner.FromKi("x", """{"steps":[{"action":"variante","args":{"stunden":""" + json + ""","kurs":""" + json + """}}]}""", [Variante]);
        Assert.Equal(soll, Finance.ParseAmount(p.Steps[0].Args["stunden"])); Assert.Equal(soll, Finance.ParseAmount(p.Steps[0].Args["kurs"]));
        Assert.DoesNotContain("als Zahl", p.Steps[0].Text);
    }

    [Theory(DisplayName = "T-0830e Inhalt ändern (Claude im Programm): JSON-Zahl behält ihren Wert"), MemberData(nameof(Zahlen))]
    public void Inhalt(string json, decimal soll)
    {
        var p = AssistChain.FromKi("x", """{"steps":[{"action":"dokument.setzen","args":{"pfad":"menge","wert":""" + json + """}}]}""", []);
        var doc = JsonNode.Parse("""{"menge":1.0}""")!.AsObject(); AssistChain.ApplyEdit(doc, "menge", p.Steps[0].Args["wert"]); // T-0830f: als Zahl ins Dokument
        Assert.Equal(soll, doc["menge"]!.GetValue<decimal>());
    }

    [Theory(DisplayName = "T-0830e Studio-Abläufe (Geld, Modell, Spiele …): JSON-Zahl aus dem KI-Vorschlag behält ihren Wert"), MemberData(nameof(Zahlen))]
    public void Ablauf(string json, decimal soll)
    {
        var r = StudioWorkflow.ReadSuggestion("""Vorschlag: {"actionId":"x","parameters":{"stunden":""" + json + """}}""");
        Assert.NotNull(r); Assert.Equal(soll, Finance.ParseAmount(r.Value.Parameters["stunden"]));
    }

    [Fact(DisplayName = "T-0830e Modell-Adapter: Maße 2.375 / 1.250 / 0.125 aus der KI sind Zentimeter mit Komma, nicht 2375 cm (über 500 abgelehnt)")]
    public void Modell()
    {
        var r = StudioWorkflow.ReadSuggestion("""{"actionId":"modell.bauen","parameters":{"name":"Kiste","form":"Würfel","breite":2.375,"tiefe":1.250,"hoehe":0.125,"farbe":"Blau"}}""")!.Value;
        Assert.Empty(new ModelPromptAdapter().Validate(r.Parameters));
        Assert.Equal(2.375m, Finance.ParseAmount(r.Parameters["breite"]));
    }

    [Fact(DisplayName = "T-0830e „1.250“ als Zeichenkette bleibt deutsch gelesen (1250); die Vorschau zeigt den Wert eindeutig")]
    public void Zeichenkette()
    {
        var p = AssistPlanner.FromKi("x", """{"steps":[{"action":"variante","args":{"stunden":"1.250"}}]}""", [Variante]);
        Assert.Equal("1.250", p.Steps[0].Args["stunden"]); Assert.Equal(1250m, Finance.ParseAmount(p.Steps[0].Args["stunden"]));
        Assert.Contains("1.250 (als Zahl: 1250)", p.Steps[0].Text);
        Assert.Equal("1.250", StudioWorkflow.ReadSuggestion("""{"actionId":"x","parameters":{"stunden":"1.250"}}""")!.Value.Parameters["stunden"]);
    }

    [Fact(DisplayName = "T-0830e Zahlen aus JSON: Text, den Zahlenfelder, Beträge und Punkt-Leser gleich verstehen")]
    public void Text()
    {
        Assert.Equal("1.25", Finance.JsonText((JsonValue)JsonNode.Parse("1.250")!)); Assert.Equal("2,375", Finance.JsonText((JsonValue)JsonNode.Parse("2.375")!));
        Assert.Equal("0.125", Finance.JsonText((JsonValue)JsonNode.Parse("0.125")!)); Assert.Equal("1250", Finance.JsonText((JsonValue)JsonNode.Parse("1250")!));
        Assert.Equal("1.250", Finance.JsonText((JsonValue)JsonNode.Parse("\"1.250\"")!));
        Assert.Equal(2.375, double.Parse(Finance.JsonZahl("2.375").Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture));
    }
}
