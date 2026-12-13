using System.Text.Json.Nodes;
using Trendo.Core.Buero;
using Trendo.Core.Business;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829e2 (W6, W8, Kleinigkeiten): beschädigte Vertragsordner werden gemeldet statt geleert, nichts wird gekürzt, Beträge nicht umgedeutet.</summary>
public class T0829e2VertraegeTests
{
    static JsonObject J(string s) => JsonNode.Parse(s)!.AsObject();

    [Theory(DisplayName = "W6: Ein falscher Wert im Vertragsordner wird gemeldet (Vertrag und Angabe genannt) – nie ein leerer Ordner")]
    [InlineData("""{"ordner":{"vertraege":[{"id":"a","name":"Handy"},{"id":"b","name":"Strom","kosten":"zwölf"}]}}""", "Vertrag 2", "kosten")]
    [InlineData("""{"ordner":{"vertraege":[{"id":"a","laufzeitMonate":1.5}]}}""", "Vertrag 1", "laufzeitMonate")]
    [InlineData("""{"ordner":{"vertraege":[{"id":"a","dokumente":"x.pdf"}]}}""", "Vertrag 1", "dokumente")]
    [InlineData("""{"ordner":{"vertraege":[{"id":"a","dokumente":[5]}]}}""", "Vertrag 1", "dokumente")]
    [InlineData("""{"ordner":{"vertraege":[{"id":"a","kosten":-5}]}}""", "Vertrag 1", "kosten")]
    [InlineData("""{"ordner":{"vertraege":[{"id":"a","kosten":79228162514264337593543950335}]}}""", "Vertrag 1", "kosten")]
    [InlineData("""{"ordner":{"vertraege":["Handy"]}}""", "Vertrag 1", "")]
    [InlineData("""{"ordner":{"vertraege":"x"}}""", "vertraege", "")]
    [InlineData("""{"ordner":[1,2]}""", "Vertragsordner", "")]
    [InlineData("""{"ordner":{"vertraege":[],"vorlaufTage":"bald"}}""", "vorlaufTage", "")]
    public void Beschaedigt(string daten, string wo, string angabe)
    {
        var e = Assert.Throws<BizDatenException>(() => VertragsOrdner.DatenPruefen(J(daten))); Assert.Contains(wo, e.Message); Assert.Contains(angabe, e.Message); Assert.DoesNotContain("$", e.Message);
        Assert.Throws<BizDatenException>(() => VertragsOrdner.Streng(J(daten)["ordner"])); // damit ändert auch die Oberfläche nie einen beschädigten Ordner
    }

    [Fact(DisplayName = "W6: Gute und ältere Ordner bleiben gültig; 2.500 Verträge kommen vollständig zurück")]
    public void Gut()
    {
        foreach (var s in new[] { """{}""", """{"ordner":{}}""", """{"ordner":{"vertraege":null}}""", """{"ordner":{"vertraege":[null,{"id":"a","name":null}]}}""" }) VertragsOrdner.DatenPruefen(J(s));
        var o = new VertragsOrdner(); for (var i = 0; i < 2500; i++) o.Vertraege.Add(new Vertrag { Id = "v" + i, Name = "Vertrag " + i, Kosten = i });
        var zurueck = VertragsOrdner.FromJson(o.ToJson()); Assert.Equal(2500, zurueck.Vertraege.Count); Assert.Equal("v2499", zurueck.Vertraege[^1].Id); Assert.Equal(2500, VertragsOrdner.Streng(o.ToJson()).Vertraege.Count);
    }

    [Theory(DisplayName = "Beträge: gängige Schreibweisen richtig, unklare abgelehnt statt still umgedeutet")]
    [InlineData("12,50", "12.5")] [InlineData("12.50", "12.5")] [InlineData("12 €", "12")] [InlineData("1.234,50", "1234.5")] [InlineData("1.234", "1234")] [InlineData("1.234.567", "1234567")] [InlineData("12,5", "12.5")] [InlineData("0", "0")] [InlineData("12,", "12")]
    [InlineData("12.5555", null)] [InlineData("1.2.3", null)] [InlineData("12,555", null)] [InlineData("1.23.456", null)] [InlineData("12.34,5", null)] [InlineData("1,2,3", null)] [InlineData("-5", null)] [InlineData("12.", null)] [InlineData("0.123", null)] [InlineData("", null)] [InlineData("zwölf", null)] [InlineData("100.000.001", null)]
    public void Betrag(string s, string? soll) => Assert.Equal(soll is null ? null : decimal.Parse(soll, System.Globalization.CultureInfo.InvariantCulture), Vertraege.Betrag(s));

    [Fact(DisplayName = "Monatskosten kaufmännisch gerundet: 1,50 € im Jahr sind 0,13 € im Monat")]
    public void Runden()
    {
        Assert.Equal(0.13m, Vertraege.ProMonat(new() { Kosten = 1.50m, Intervall = "jahr" })); Assert.Equal(0.38m, Vertraege.ProMonat(new() { Kosten = 2.25m, Intervall = "halbjahr" }));
    }

    [Fact(DisplayName = "W8: Ampeltext, Kalender und Kündigungsschreiben – klar, dass die Kündigung bis zum Termin beim Anbieter sein muss; der Kunde widerruft selbst")]
    public void Texte()
    {
        var v = new Vertrag { Id = "a", Name = "Handy", Anbieter = "Beispiel Mobil", Beginn = "2025-01-01", LaufzeitMonate = 24, FristWert = 1, FristEinheit = "monate" }; var heute = new DateTime(2026, 11, 15);
        var s = Vertraege.Stand(v, heute); Assert.Equal("Die Kündigung muss bis 30.11.2026 (in 15 Tagen) beim Anbieter sein – dann endet er am 31.12.2026", s.Text);
        var ics = Vertraege.Ics([v], heute).Replace("\r\n ", ""); Assert.Contains("SUMMARY:Kündigung muss heute beim Anbieter sein: Handy", ics);
        var brief = Vertraege.Kuendigung(v, heute).Body; Assert.Contains("Hiermit widerrufe ich", brief); Assert.DoesNotContain("widerrufen Sie", brief);
    }
}
