using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830g: „Inhalt ändern“ unterscheidet JSON-Zahl und Zeichenkette; der Bank-CSV-Import nennt übersprungene Zeilen.</summary>
public class T0830gTests
{
    static (AssistStep Step, JsonObject Doc) Lauf(string wertJson, string dok = """{"preis":1.0,"titel":"alt"}""", string pfad = "preis")
    {
        var plan = AssistChain.FromKi("x", """{"steps":[{"action":"dokument.setzen","args":{"pfad":""" + "\"" + pfad + "\"" + ""","wert":""" + wertJson + """}}]}""", []);
        var step = Assert.Single(plan.Steps);
        return (step, JsonNode.Parse(dok)!.AsObject());
    }
    static void Anwenden(AssistStep s, JsonObject d) => AssistChain.ApplyEdit(d, s.Args["pfad"], s.Args["wert"], s.Args.ContainsKey(AssistChain.WertIstText));

    [Theory(DisplayName = "T-0830g Inhalt ändern: Zeichenkette in einem Zahlenfeld nach der Trendo-Regel, Vorschau zeigt den gelesenen Wert")]
    [InlineData("1.250", 1250, "„1.250“ → 1250"), InlineData("1.000", 1000, "„1.000“ → 1000"), InlineData("12.500", 12500, "„12.500“ → 12500"), InlineData("1.500,00", 1500, "„1.500,00“ → 1500"), InlineData("12,5", 12.5, "„12,5“ → 12,5")]
    public void Zeichenkette(string text, double soll, string vorschau)
    {
        var (s, d) = Lauf("\"" + text + "\"");
        Assert.Contains(vorschau, s.Text);
        Anwenden(s, d);
        Assert.Equal((decimal)soll, d["preis"]!.GetValue<decimal>()); // vorher: JSON gelesen, „1.250“ = 1,25
    }

    [Theory(DisplayName = "T-0830g Inhalt ändern: mehrdeutige Zeichenkette in einem Zahlenfeld wird abgelehnt, nicht geraten")]
    [InlineData("1.25,5"), InlineData("1,23.5"), InlineData("12..5")]
    public void Mehrdeutig(string text)
    {
        var (s, d) = Lauf("\"" + text + "\"");
        Assert.Contains("keine eindeutige Zahl", s.Text);
        var e = Assert.Throws<ArgumentException>(() => Anwenden(s, d)); Assert.Contains("keine eindeutige Zahl", e.Message);
        Assert.Equal(1.0m, d["preis"]!.GetValue<decimal>());
    }

    [Theory(DisplayName = "T-0830g Inhalt ändern: JSON-Zahlen unverändert wie in T-0830f")]
    [InlineData("1.250", 1.25), InlineData("2.375", 2.375), InlineData("-2.375", -2.375), InlineData("1e-3", 0.001)]
    public void Zahl(string json, double soll)
    {
        var (s, d) = Lauf(json);
        Assert.False(s.Args.ContainsKey(AssistChain.WertIstText)); Assert.DoesNotContain("→", s.Text);
        Anwenden(s, d); Assert.Equal((decimal)soll, d["preis"]!.GetValue<decimal>());
    }

    [Fact(DisplayName = "T-0830g Inhalt ändern: Zeichenkette in einem Textfeld bleibt Text")]
    public void Textfeld()
    {
        var (s, d) = Lauf("\"1.250\"", pfad: "titel");
        Anwenden(s, d); Assert.Equal("1.250", d["titel"]!.GetValue<string>());
        var (s2, d2) = Lauf("\"Neuer Titel\"", pfad: "titel");
        Assert.Contains("Neuer Titel", s2.Text); Assert.DoesNotContain("→", s2.Text); Anwenden(s2, d2); Assert.Equal("Neuer Titel", d2["titel"]!.GetValue<string>());
    }

    [Fact(DisplayName = "T-0830g Bank-CSV: unlesbare Zeilen werden mit Anzahl und Zeilennummer gemeldet, nicht still übersprungen")]
    public void Csv()
    {
        var r = Finance.ImportCsvGeprueft("Buchungstag;Verwendungszweck;Betrag\n01.02.2026;Miete;-1.234\n\n02.02.2026;Kaputt;viel\nSaldo;;100\n03.02.2026;Kaffee;-3,50\n04.02.2026;Komisch;1.25,5");
        Assert.Equal(2, r.Eintraege.Count);
        Assert.Equal([4, 5, 7], r.Uebersprungen);
        Assert.Equal("3 Zeilen ohne lesbares Datum oder Betrag übersprungen (Zeile 4, 5, 7), z. B. Saldo- oder Fußzeilen.", r.Hinweis);
        Assert.Null(Finance.ImportCsvGeprueft("Datum;Betrag\n01.02.2026;5").Hinweis);
        Assert.Equal(2, Finance.ImportCsv("Buchungstag;Verwendungszweck;Betrag\n01.02.2026;Miete;-1.234\n02.02.2026;Kaputt;viel\n03.02.2026;Kaffee;-3,50").Count); // alte Schnittstelle bleibt
        Assert.Throws<InvalidDataException>(() => Finance.ImportCsvGeprueft("Text;Betrag\nx;5"));
    }
}
