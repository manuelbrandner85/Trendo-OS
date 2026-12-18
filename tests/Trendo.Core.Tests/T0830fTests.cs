using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830f: „Inhalt im Dokument ändern“ trägt JSON-Zahlen als Zahl ein; alle Zahlenleser auf KI- und Tipp-Wegen folgen derselben Regel wie <see cref="Finance.ParseAmount"/>.</summary>
public class T0830fTests
{
    public static TheoryData<string, decimal> Werte => new() { { "2.375", 2.375m }, { "-2.375", -2.375m }, { "999.999", 999.999m }, { "1.250", 1.25m }, { "0.5", 0.5m }, { "12345.678", 12345.678m }, { "1e-3", 0.001m } };

    [Theory(DisplayName = "T-0830f Inhalt ändern: JSON-Zahl der KI landet als Zahl mit ihrem Wert im Feld {\"preis\":1.0}"), MemberData(nameof(Werte))]
    public void Inhalt_aendern(string json, decimal soll)
    {
        var plan = AssistChain.FromKi("x", """{"steps":[{"action":"dokument.setzen","args":{"pfad":"preis","wert":""" + json + """}}]}""", []);
        var step = Assert.Single(plan.Steps);
        var doc = JsonNode.Parse("""{"preis":1.0}""")!.AsObject();
        AssistChain.ApplyEdit(doc, step.Args["pfad"], step.Args["wert"]); // vorher: „KI wollte Text eintragen“
        Assert.Equal(System.Text.Json.JsonValueKind.Number, doc["preis"]!.GetValueKind());
        Assert.Equal(soll, doc["preis"]!.GetValue<decimal>());
        Assert.DoesNotContain("als Zahl", step.Text); // die Vorschau behauptet keine deutsche Lesart, die nicht gilt
    }

    public static TheoryData<string, decimal?> Pod => new() { { "0.5", 0.5m }, { "1.25", 1.25m }, { "29.99", 29.99m }, { "29,99", 29.99m }, { "1.250", 1250m }, { "1.250,50", 1250.5m }, { "12,50 €", 12.5m }, { "zwölf", null }, { "1.25,5", null }, { "-3", null } };

    [Theory(DisplayName = "T-0830f POD-Preis: Beträge nach der Regel von ParseAmount, Punkt mit zwei Stellen ist Dezimalpunkt, Unlesbares abgelehnt"), MemberData(nameof(Pod))]
    public void Pod_preis(string text, decimal? soll) => Assert.Equal(soll, PodPriceAdapter.Number(new Dictionary<string, string> { ["preis"] = text }, "preis"));

    [Theory(DisplayName = "T-0830f POD-Preis über den KI-Vorschlag: JSON-Zahl behält ihren Wert"), MemberData(nameof(Werte))]
    public void Pod_ki(string json, decimal soll)
    {
        var r = StudioWorkflow.ReadSuggestion("""{"actionId":"pod.preis","parameters":{"preis":""" + json + """}}""")!.Value;
        Assert.Equal(soll < 0 ? null : soll, PodPriceAdapter.Number(r.Parameters, "preis"));
    }

    [Theory(DisplayName = "T-0830f Tabelle (KI-Zellen): „1.25“ ist 1,25, „1.250“ ist 1250, „1.25,5“ ist keine Zahl")]
    [InlineData("1.25", "1.25"), InlineData("0.5", "0.5"), InlineData("1.250", "1250"), InlineData("1.234,5", "1234.5"), InlineData("12,5", "12.5"), InlineData("1.25,5", null), InlineData("abc", null)]
    public void Tabelle(string text, string? soll)
    {
        var ok = SheetPromptAdapter.TryNumber(text, out var v);
        Assert.Equal(soll is not null, ok); if (soll is not null) Assert.Equal(decimal.Parse(soll, System.Globalization.CultureInfo.InvariantCulture), v);
        Assert.False(SheetFormat.TryNumber("1.25,5", out _)); Assert.True(SheetFormat.TryNumber("1.234,5", out var d) && d == 1234.5);
    }

    [Theory(DisplayName = "T-0830f ParseAmount: Tausenderpunkte nur in Dreiergruppen, auch mit Komma")]
    [InlineData("1.25,5"), InlineData("12.3,45"), InlineData("1,23.5")]
    public void Dreiergruppen(string s) { Assert.Throws<FormatException>(() => Finance.ParseAmount(s)); Assert.False(Finance.TryParseAmount(s, out _)); }
}
