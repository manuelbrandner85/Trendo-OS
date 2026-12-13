using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830d: Webadressen ohne „https:“, Zahlen mit Leerzeichen zwischen den Tausendern, „1.234“ in Geldfeldern, Stoffbedarf bei Zwischenwerten.</summary>
public class T0830dTests
{
    [Theory(DisplayName = "T-0830d (K1) Eine Webadresse ohne „https:“ ist in Adressfeldern gewöhnlicher Text und bleibt in der Datei, wie sie war")]
    [InlineData("url")] [InlineData("link")] [InlineData("website")] [InlineData("adresse")] [InlineData("webseite")] [InlineData("shopUrl")]
    public void Webadresse(string feld)
    {
        foreach (var s in new[] { "//cdn.beispiel.de/a.js", "//cdn.beispiel.de/bild.png", "//beispiel.de", "//www.beispiel.de:8080/x?y=1#z" })
        {
            var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => o[feld] = s); Assert.Empty(d.Gesperrt); Assert.Equal(s, d.Text(feld));
            Assert.NotNull(Fremdpfad.Grund(s)); Assert.False(Fremdpfad.Da(s)); // als Datei öffnet Trendo sie weiterhin nicht
        }
    }

    [Theory(DisplayName = "T-0830d (K1) Ein Netzpfad bleibt auch in einem Adressfeld gesperrt, und eine Webadresse in einem Dateifeld ebenso")]
    [InlineData("url", @"\\server\share\a.png")] [InlineData("link", "//server/share")] [InlineData("link", "//server/share/a.png")] [InlineData("url", "//10.0.0.5/c$/a.png")] [InlineData("url", "//server.firma.de/c$/a.png")] [InlineData("website", "file://server.firma.de/share")] [InlineData("url", "///server.firma.de/x")] [InlineData("url", @"//server.firma.de\share")] [InlineData("link", "//?/UNC/server.de/x")] [InlineData("bild", "//cdn.beispiel.de/a.png")]
    public void Netzpfad(string feld, string s) { var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => o[feld] = s); Assert.Single(d.Gesperrt); }

    [Theory(DisplayName = "T-0830d (K2) Leerzeichen zwischen Tausendern stören nicht, auch geschützte und schmale")]
    [InlineData("1 234,56", 1234.56)] [InlineData("1\u00A0234,56", 1234.56)] [InlineData("1\u202F234,56", 1234.56)] [InlineData("1\u2009234\u2009567", 1234567)] [InlineData("-12 500", -12500)] [InlineData("1’234.50", 1234.5)]
    public void Abstand(string s, double soll)
    {
        Assert.Equal(Zahltext.Ergebnis.Zahl, Zahltext.Lies(s, out var v)); Assert.Equal(soll, v, 9); Assert.Equal((decimal)soll, Finance.ParseAmount(s)); if (soll > 0 && soll < 100000) Assert.Equal((decimal)soll, Vertraege.Betrag(s));
    }

    [Theory(DisplayName = "T-0830d (K2) „3 5“ und andere Reste bleiben keine Zahl")]
    [InlineData("3 5")] [InlineData("1 23")] [InlineData("1234 567 8")]
    public void Kein_Abstand(string s) => Assert.Equal(Zahltext.Ergebnis.KeineZahl, Zahltext.Lies(s, out _));

    [Theory(DisplayName = "T-0830d (K3) „1.234“ ist als Geldbetrag überall 1234, nie 1,23; Dezimalpunkte bleiben Dezimalpunkte")]
    [InlineData("1.234", 1234)] [InlineData("1.234 €", 1234)] [InlineData("-12.500", -12500)] [InlineData("1.234.567", 1234567)] [InlineData("1.234,5", 1234.5)] [InlineData("12.50", 12.5)] [InlineData("0.125", 0.125)] [InlineData("1234.567", 1234.567)] [InlineData("1,234.50", 1234.5)] [InlineData("12,5", 12.5)]
    public void Geld(string s, double soll) { Assert.Equal((decimal)soll, Finance.ParseAmount(s)); Assert.True(BizJson.TryBetrag(s, out var v)); Assert.Equal((decimal)soll, v); }

    [Fact(DisplayName = "T-0830d (K3) Bankdatei: „1.234“ und „1 234,56“ kommen als Tausender an, keine Zeile fehlt")]
    public void Bankdatei()
    {
        var l = Finance.ImportCsv("Buchungstag;Verwendungszweck;Betrag\n01.02.2026;Miete;-1.234\n02.02.2026;Honorar;1 234,56\n03.02.2026;Kaffee;-3,50\n04.02.2026;Hosting;-12.50");
        Assert.Equal([-1234m, 1234.56m, -3.5m, -12.5m], l.Select(e => e.Amount));
    }

    [Fact(DisplayName = "T-0830d (W2, K3) Verträge und Rechnungen lesen Beträge gleich")]
    public void Gleich() { foreach (var s in new[] { "1.234", "1.234,50", "12,50", "12.50", "1 234,56", "0,99" }) Assert.Equal(Finance.ParseAmount(s), Vertraege.Betrag(s)); }

    [Theory(DisplayName = "T-0830d Verträge und PDF-Werkstatt prüfen Netzpfade je Datei selbst: das Dokument kommt dort unverändert an, überall sonst gesperrt")]
    [InlineData("STUDIO-CONTRACTS-01", true)] [InlineData("STUDIO-PDFTOOLS-01", true)] [InlineData("STUDIO-CITE-01", false)]
    public void Selbst(string studio, bool selbst)
    {
        const string netz = @"\\server\freigabe\a.pdf"; var d = new ProgramDocument(studio, "T", new JsonObject()); d.Edit("x", o => o["datei"] = netz);
        Assert.Equal(selbst ? 0 : 1, d.Gesperrt.Count); Assert.Equal(selbst ? netz : Fremdpfad.Marke + netz, d.Text("datei"));
    }
}
