using System.Text.Json.Nodes;
using Trendo.Core.Haus;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k: Befunde der Gegenprüfung zu „Heizung &amp; Energie“ (R-W3 bis R-W6).</summary>
public class T0823k_Heizung
{
    static HzStand S(string d, double s) => new() { Datum = d, Stand = s };
    /// <summary>100 m² Wohnfläche. Neue Felder kommen über die Datei, damit der Test auch gegen den alten Stand läuft.</summary>
    static HzBuch Haus(params (string Energie, JsonObject Dazu)[] zaehler)
    {
        var b = new HzBuch { Wohnflaeche = 100, GradMittel = 3000, Gradtage = [new() { Jahr = 2023, Wert = 3000 }, new() { Jahr = 2024, Wert = 3000 }] };
        foreach (var (e, _) in zaehler) b.Zaehler.Add(new() { Id = "z" + b.Zaehler.Count, Name = "Z" + b.Zaehler.Count, Energie = e, Einheit = "kWh", KwhJeEinheit = 1, Staende = [S("2023-01-01", 0), S("2024-01-01", 10000), S("2025-01-01", 20000)] });
        var o = Heizung.Json(b); for (var i = 0; i < zaehler.Length; i++) foreach (var (k, v) in zaehler[i].Dazu) o["zaehler"]![i]![k] = v!.DeepClone();
        return Heizung.Lesen(o);
    }

    [Fact(DisplayName = "T-0823k R-W3: Warmwasser bei Wärmepumpe 32 × 100 m² × 0,30 = 960 kWh; Strom direkt 3.200 kWh")]
    public void Waermepumpe()
    {
        var b = Haus(("Strom", [])); Assert.Equal(960, Heizung.WarmwasserJahr(b, b.Zaehler[0]), 6);
        b = Haus(("Strom", new() { ["waermepumpe"] = false })); Assert.Equal(3200, Heizung.WarmwasserJahr(b, b.Zaehler[0]), 6);
    }

    [Fact(DisplayName = "T-0823k R-W4: Erdgas mit Heizwert 3.200 kWh, nur mit Brennwert-kWh × 1,11 = 3.552 kWh; Öl nie")]
    public void Brennwert()
    {
        var b = Haus(("Erdgas H", [])); Assert.Equal(3200, Heizung.WarmwasserJahr(b, b.Zaehler[0]), 6);
        b = Haus(("Erdgas H", new() { ["brennwert"] = true })); Assert.Equal(3552, Heizung.WarmwasserJahr(b, b.Zaehler[0]), 6);
        b = Haus(("Heizöl EL", new() { ["brennwert"] = true })); Assert.Equal(3200, Heizung.WarmwasserJahr(b, b.Zaehler[0]), 6);
    }

    [Fact(DisplayName = "T-0823k R-W5: zwei Heizungszähler mit je 10.000 kWh ziehen das Warmwasser zusammen nur einmal ab; gewählter Zähler gilt; eigener Wert auch nur einmal")]
    public void Warmwasser_einmal()
    {
        var b = Haus(("Heizöl EL", []), ("Brennholz", [])); Assert.Equal(3200, b.Zaehler.Sum(z => Heizung.WarmwasserJahr(b, z)), 6); Assert.Equal((20000 - 3200) * 0.9, Heizung.Nutzwaerme(b, true)!.Value, 6);
        b.WarmwasserKwh = 2500; Assert.Equal(2500, b.Zaehler.Sum(z => Heizung.WarmwasserJahr(b, z)), 6); Assert.Equal((20000 - 2500) * 0.9, Heizung.Nutzwaerme(b, true)!.Value, 6);
        var o = Heizung.Json(b); o["warmwasserZaehler"] = "z1"; b = Heizung.Lesen(o); Assert.Equal([0d, 2500d], b.Zaehler.Select(z => Heizung.WarmwasserJahr(b, z)));
    }

    [Fact(DisplayName = "T-0823k R-W5: Heizungstausch – alter Zähler 2023, neuer 2024: Jedes Jahr hat sein Warmwasser genau einmal")]
    public void Warmwasser_nach_tausch()
    {
        var b = Haus(("Heizöl EL", []), ("Fernwärme", [])); b.Gradtage[1].Wert = 1500; b.Zaehler[0].Staende.RemoveAt(2); b.Zaehler[1].Staende.RemoveAt(0);
        Assert.Equal(10000, Assert.Single(Heizung.Jahre(b, b.Zaehler[0])).Bereinigt!.Value, 6); Assert.Equal(6800 * 2 + 3200, Assert.Single(Heizung.Jahre(b, b.Zaehler[1])).Bereinigt!.Value, 6);
    }

    [Fact(DisplayName = "T-0823k R-W6: Ablesung immer am 31.12. – 2023 hat 365 und das Schaltjahr 2024 hat 366 erfasste Tage, beide sind bereinigt, kein Scheinjahr")]
    public void Silvester()
    {
        var b = Haus(("Heizöl EL", [])); var z = b.Zaehler[0]; z.Staende = [S("2022-12-31", 0), S("2023-12-31", 1000), S("2024-12-31", 2500)]; var j = Heizung.Jahre(b, z);
        Assert.Equal([(2023, 365, 1000d), (2024, 366, 1500d)], j.Select(x => (x.Jahr, x.Tage, Math.Round(x.Kwh, 6)))); Assert.All(j, x => Assert.NotNull(x.Bereinigt));
    }

    [Fact(DisplayName = "T-0823k R-W6: Stände am 31.12. und am 1.1. bleiben getrennt; Fehlermeldung nennt das eingetragene Datum; Jahr 9999 stürzt nicht ab")]
    public void Silvester_und_neujahr()
    {
        var z = new HzZaehler { Name = "Öl", Staende = [S("2023-01-01", 0), S("2023-12-31", 364), S("2024-01-01", 365)] }; Assert.Equal((365, 2), (Heizung.Monate(z, 2023).Tage, Heizung.Abschnitte(z).Teile.Count));
        z.Staende = [S("2023-01-01", 10), S("2023-12-31", 5)]; Assert.Contains("31.12.2023", Assert.Single(Heizung.Abschnitte(z).Fehler)); z.Staende = [S("9999-01-01", 1), S("9999-12-31", 5)]; Assert.Single(Heizung.Abschnitte(z).Teile);
    }

    [Fact(DisplayName = "T-0823k Heizung: Stände-CSV behält Brennwert und Stromart; ältere CSV ohne die Spalten geht weiter")]
    public void Csv()
    {
        var b = Haus(("Erdgas H", new() { ["brennwert"] = true }), ("Strom", new() { ["waermepumpe"] = false })); var n = new HzBuch(); Heizung.StaendeLesen(n, Heizung.StaendeCsv(b)); var o = Heizung.Json(n);
        Assert.True((bool)o["zaehler"]![0]!["brennwert"]!); Assert.False((bool)o["zaehler"]![1]!["waermepumpe"]!);
        n = new HzBuch(); Assert.Equal(1, Heizung.StaendeLesen(n, "Zähler;Energie;Datum;Stand\r\nA;Strom;2024-01-01;5\r\n").Neu); Assert.True((bool)Heizung.Json(n)["zaehler"]![0]!["waermepumpe"]!);
    }
}
