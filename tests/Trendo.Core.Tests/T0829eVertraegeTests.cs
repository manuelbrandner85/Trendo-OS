using System.Diagnostics;
using System.Text.Json.Nodes;
using Trendo.Core.Buero;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829e: Fristberechnung, Zeitstrahl und Kosten des Vertragsmanagers. Erfundene Verträge, fester Stichtag.</summary>
public class T0829eVertraegeTests
{
    static DateTime D(string s) => DateTime.ParseExact(s, "dd.MM.yyyy", null);
    static Vertrag V(string beginn, int laufzeit, int verl, int frist, string einheit, string zum = "") =>
        new() { Id = "a", Name = "Vertrag", Beginn = beginn, LaufzeitMonate = laufzeit, VerlaengerungMonate = verl, FristWert = frist, FristEinheit = einheit, KuendigungZum = zum };

    [Theory(DisplayName = "T-0829e Letzter Kündigungstag rückwärts vom Ende: Monate (kurze Monate, Schaltjahr), Wochen, Tage, Frist 0")]
    [InlineData("30.06.2027", 3, "monate", "31.03.2027")]
    [InlineData("28.02.2027", 1, "monate", "31.01.2027")]
    [InlineData("29.02.2028", 1, "monate", "31.01.2028")]
    [InlineData("28.02.2028", 1, "monate", "28.01.2028")]   // Schaltjahr: der 28. ist nicht der Monatsletzte
    [InlineData("31.03.2027", 1, "monate", "28.02.2027")]
    [InlineData("30.03.2027", 1, "monate", "28.02.2027")]
    [InlineData("31.03.2028", 1, "monate", "29.02.2028")]
    [InlineData("31.12.2026", 3, "monate", "30.09.2026")]
    [InlineData("28.02.2029", 12, "monate", "29.02.2028")]
    [InlineData("14.05.2027", 1, "monate", "14.04.2027")]
    [InlineData("01.03.2028", 1, "tage", "29.02.2028")]
    [InlineData("01.03.2027", 1, "tage", "28.02.2027")]
    [InlineData("10.01.2027", 14, "tage", "27.12.2026")]
    [InlineData("31.12.2026", 6, "wochen", "19.11.2026")]
    [InlineData("31.12.2026", 0, "monate", "31.12.2026")]
    public void KuendigenBis(string ende, int wert, string einheit, string erwartet) => Assert.Equal(D(erwartet), Vertraege.KuendigenBis(D(ende), wert, einheit));

    [Fact(DisplayName = "T-0829e Eigenschaft über vier Jahre: am letzten Kündigungstag reicht die Frist, einen Tag später nicht mehr")]
    public void KuendigenBis_Eigenschaft()
    {
        for (var e = D("01.01.2026"); e < D("01.01.2030"); e = e.AddDays(1))
            foreach (var n in new[] { 1, 2, 3, 6, 12 })
            {
                var b = Vertraege.KuendigenBis(e, n, "monate");
                Assert.True(b.AddMonths(n) <= e, $"{b:d} + {n} Monate liegt nach {e:d}"); Assert.True(b.AddDays(1).AddMonths(n) > e, $"{b:d} ist nicht der letzte Tag für {e:d}");
            }
    }

    [Theory(DisplayName = "T-0829e Ende der Mindestdauer: Tag vor dem Jahrestag; fehlt das Datum, der Monatsletzte")]
    [InlineData("15.03.2025", 24, "14.03.2027")]
    [InlineData("01.01.2026", 12, "31.12.2026")]
    [InlineData("29.02.2024", 12, "28.02.2025")]
    [InlineData("29.02.2024", 48, "28.02.2028")]
    [InlineData("31.01.2026", 1, "28.02.2026")]
    [InlineData("31.08.2026", 6, "28.02.2027")]
    [InlineData("01.03.2027", 12, "29.02.2028")]
    public void Ende(string beginn, int monate, string erwartet) => Assert.Equal(D(erwartet), Vertraege.LaufzeitEnde(D(beginn), monate));

    [Theory(DisplayName = "T-0829e Nächstes Ende: zum Laufzeitende, Monatsende, Quartalsende und jederzeit, mit und ohne Mindestdauer")]
    // unbefristet
    [InlineData("01.02.2020", 0, 1, "monate", "monatsende", "15.11.2026", "31.12.2026")]
    [InlineData("01.02.2020", 0, 1, "monate", "monatsende", "30.11.2026", "31.12.2026")]
    [InlineData("01.02.2020", 0, 1, "monate", "monatsende", "01.12.2026", "31.01.2027")]
    [InlineData("01.02.2020", 0, 1, "monate", "monatsende", "31.01.2028", "29.02.2028")]
    [InlineData("01.02.2020", 0, 6, "wochen", "quartalsende", "15.11.2026", "31.12.2026")]
    [InlineData("01.02.2020", 0, 6, "wochen", "quartalsende", "19.11.2026", "31.12.2026")]
    [InlineData("01.02.2020", 0, 6, "wochen", "quartalsende", "20.11.2026", "31.03.2027")]
    [InlineData("01.02.2020", 0, 3, "monate", "quartalsende", "31.03.2027", "30.06.2027")]
    [InlineData("01.02.2020", 0, 3, "monate", "quartalsende", "01.04.2027", "30.09.2027")]
    [InlineData("01.02.2020", 0, 14, "tage", "jederzeit", "15.11.2026", "29.11.2026")]
    [InlineData("01.02.2020", 0, 1, "monate", "jederzeit", "31.01.2027", "28.02.2027")]
    // mit Mindestdauer, danach jederzeit mit Frist
    [InlineData("01.02.2025", 24, 1, "monate", "jederzeit", "15.11.2026", "31.01.2027")]
    [InlineData("01.02.2025", 24, 1, "monate", "jederzeit", "15.03.2027", "15.04.2027")]
    [InlineData("15.02.2025", 24, 1, "monate", "monatsende", "15.11.2026", "28.02.2027")]
    [InlineData("15.02.2025", 24, 1, "monate", "quartalsende", "15.11.2026", "31.03.2027")]
    // Vertrag beginnt erst noch
    [InlineData("01.03.2027", 0, 1, "monate", "monatsende", "15.11.2026", "30.04.2027")]
    public void Termine(string beginn, int laufzeit, int frist, string einheit, string zum, string heute, string erwartet)
    {
        var v = V(beginn, laufzeit, 1, frist, einheit, zum); var e = Vertraege.NaechstesEnde(v, D(heute))!.Value;
        Assert.Equal(D(erwartet), e); Assert.True(Vertraege.KuendigenBis(e, frist, einheit) >= D(heute));
    }

    [Fact(DisplayName = "T-0829e Automatische Verlängerung: 12 Monate, Frist 3 Monate – verstrichene Frist nennt altes und neues Ende; zehn Jahre alter Vertrag mit Monatsverlängerung")]
    public void Verlaengerung()
    {
        var v = V("01.01.2025", 12, 12, 3, "monate");
        Assert.Null(Vertraege.Verpasst(v, D("30.09.2026"))); Assert.Equal(D("31.12.2026"), Vertraege.NaechstesEnde(v, D("30.09.2026")));
        Assert.Equal((D("31.12.2026"), D("30.09.2026"), D("31.12.2027")), Vertraege.Verpasst(v, D("01.10.2026")));
        Assert.Equal((D("31.12.2026"), D("30.09.2026"), D("31.12.2027")), Vertraege.Verpasst(v, D("31.12.2026")));
        Assert.Null(Vertraege.Verpasst(v, D("01.01.2027")));
        Assert.Equal(D("01.01.2026"), Vertraege.Zeitraum(v, D("15.11.2026"))); Assert.Equal(D("01.01.2027"), Vertraege.Zeitraum(v, D("01.01.2027")));
        var alt = V("31.01.2016", 24, 1, 1, "monate"); // Enden: jeweils Monatsende bzw. Tag vor dem 31.
        var e = Vertraege.NaechstesEnde(alt, D("15.11.2026"))!.Value; Assert.Equal(D("30.12.2026"), e);
        Assert.Equal(D("30.11.2026"), Vertraege.KuendigenBis(e, 1, "monate"));
        Assert.Null(Vertraege.Verpasst(V("01.01.2026", 12, 0, 1, "monate"), D("15.12.2026"))); // endet von selbst
    }

    [Fact(DisplayName = "T-0829e Alte Ordner laden unverändert: ohne „kuendigungZum“ rechnet jeder Vertrag wie bisher, Beträge und Kennungen bleiben")]
    public void Alte_Ordner()
    {
        var alt = JsonNode.Parse("""{"vertraege":[{"id":"v1","name":"Handy","anbieter":"Beispiel","anschrift":"","kategorie":"Handy & Internet","kundennummer":"K1","beginn":"2025-03-15","laufzeitMonate":24,"verlaengerungMonate":1,"fristWert":1,"fristEinheit":"monate","zumMonatsende":true,"kosten":29.99,"intervall":"monat","dokumente":["C:/x/y.pdf"],"gekuendigtZum":"","notiz":"n"},{"id":"v2","name":"Abo","beginn":"2026-03-10","laufzeitMonate":0,"fristWert":14,"fristEinheit":"tage","zumMonatsende":false}],"vorlaufTage":21}""");
        var o = VertragsOrdner.FromJson(alt); var heute = D("15.11.2026");
        Assert.Equal((2, 21, "v1", "v2", 29.99m), (o.Vertraege.Count, o.VorlaufTage, o.Vertraege[0].Id, o.Vertraege[1].Id, o.Vertraege[0].Kosten));
        Assert.Equal(("laufzeitende", "jederzeit"), (Vertraege.Termin(o.Vertraege[0]), Vertraege.Termin(o.Vertraege[1])));
        Assert.Equal(D("14.03.2027"), Vertraege.NaechstesEnde(o.Vertraege[0], heute)); Assert.Equal(D("29.11.2026"), Vertraege.NaechstesEnde(o.Vertraege[1], heute));
        Assert.Equal("C:/x/y.pdf", o.Vertraege[0].Dokumente.Single());
        o.Vertraege[1].ZumMonatsende = true; Assert.Equal("monatsende", Vertraege.Termin(o.Vertraege[1]));
    }

    [Fact(DisplayName = "T-0829e Beschädigte oder von Hand geänderte Ordner: fehlende Listen, doppelte Kennungen, riesige Werte – verständliche Meldung statt Absturz, nie eine endlose Rechnung")]
    public void Beschaedigt()
    {
        Assert.Empty(VertragsOrdner.FromJson(JsonNode.Parse("""{"vertraege":null}""")).Vertraege);
        Assert.Empty(VertragsOrdner.FromJson(JsonNode.Parse("""{"vertraege":"x"}""")).Vertraege);
        var o = VertragsOrdner.FromJson(JsonNode.Parse("""{"vorlaufTage":-5,"vertraege":[null,{"id":"a","name":null,"dokumente":null,"kosten":79228162514264337593543950335},{"id":"a","beginn":"2025-01-01"},{"beginn":"2025-01-01","fristEinheit":null}]}"""));
        Assert.Equal((3, 0), (o.Vertraege.Count, o.VorlaufTage)); Assert.Equal(3, o.Vertraege.Select(v => v.Id).Distinct().Count());
        Assert.True(Vertraege.Kosten(o.Vertraege, D("15.11.2026")).Jahr > 0);
        var t = Stopwatch.StartNew();
        foreach (var v in new[]
        {
            V("01.01.2025", int.MaxValue, 1, 1, "monate"), V("01.01.2025", 12, int.MaxValue, 1, "monate"), V("01.01.2025", 12, 1, int.MaxValue, "wochen"), V("01.01.2025", 0, 1, int.MaxValue, "monate", "quartalsende"),
            V("01.01.2025", -1, 1, 1, "monate"), V("01.01.2025", 12, 1, 1, "jahre"), V("01.01.9998", 24, 1, 1, "monate"), V("31.12.0001", 24, 1, 1, "monate"), V("nie", 1, 1, 1, "tage"),
        })
        {
            var s = Vertraege.Stand(v, D("15.11.2026")); Assert.Equal("grau", s.Ampel); Assert.Null(s.Ende); Assert.True(s.Text.Length > 10);
            Assert.Null(Vertraege.Verpasst(v, D("15.11.2026"))); Assert.Null(Vertraege.Zeitraum(v, D("15.11.2026")));
            Assert.Equal(12, Vertraege.KostenJahr([v], 2026).Count); Vertraege.Kalender([v], D("15.11.2026"), 2026, 11);
        }
        // ein Vertrag aus dem Jahr 1900 mit Verlängerung um einen Monat, hundertmal
        for (var i = 0; i < 100; i++) Assert.True(Vertraege.Stand(V("31.01.1900", 1, 1, 1200, "tage"), D("15.11.2026")).Ende > D("15.11.2026"));
        Assert.True(t.Elapsed < TimeSpan.FromSeconds(5), $"{t.Elapsed}");
    }

    [Fact(DisplayName = "T-0829e Kosten je Monat: Zahlweise ab Beginn, Monatsletzter, festes Ende, einmalig nur einmal; abgelaufene Verträge zählen nicht mehr als laufend")]
    public void KostenJahr()
    {
        var list = new List<Vertrag>
        {
            new() { Id = "m", Name = "Monat", Beginn = "2026-03-31", Kosten = 10m, Intervall = "monat" }, new() { Id = "q", Name = "Quartal", Beginn = "2025-02-15", Kosten = 30m, Intervall = "quartal" },
            new() { Id = "j", Name = "Jahr", Beginn = "2020-07-01", Kosten = 120m, Intervall = "jahr" }, new() { Id = "e", Name = "Einmal", Beginn = "2026-05-05", Kosten = 500m, Intervall = "einmalig" },
            new() { Id = "g", Name = "Gekündigt", Beginn = "2026-01-01", Kosten = 5m, Intervall = "monat", GekuendigtZum = "2026-02-28" },
            new() { Id = "f", Name = "Fest", Beginn = "2025-06-01", LaufzeitMonate = 12, VerlaengerungMonate = 0, Kosten = 7m, Intervall = "monat" },
        };
        var m = Vertraege.KostenJahr(list, 2026).Select(x => x.Betrag).ToArray();
        Assert.Equal([12m, 42m, 17m, 17m, 547m, 10m, 130m, 40m, 10m, 10m, 40m, 10m], m);
        Assert.Equal("Einmal", Vertraege.KostenJahr(list, 2026)[4].Posten[0].Name);
        Assert.Equal(D("30.04.2026"), Vertraege.Zahltage(list[0], D("01.04.2026"), D("30.04.2026")).Single());
        Assert.False(Vertraege.Laeuft(list[5], D("15.11.2026"))); Assert.True(Vertraege.Laeuft(list[5], D("31.05.2026")));
        Assert.Equal(30m, Vertraege.Kosten(list, D("15.11.2026")).Monat); // 10 + 30/3 + 120/12
    }

    [Fact(DisplayName = "T-0829e Fristenkalender: Kündigungstag, Vertragsende und Zahlungen des Monats, sortiert; Suche findet Dokumentnamen; CSV entschärft Formeln")]
    public void Kalender_Suche_Csv()
    {
        var v = V("01.01.2025", 24, 1, 1, "monate"); v.Name = "Handy"; v.Kosten = 20m; v.Dokumente.Add("C:/ordner/Rechnung Mai.pdf");
        var g = V("01.01.2025", 12, 12, 1, "monate"); g.Id = "b"; g.Name = "=1+1"; g.GekuendigtZum = "2026-11-20";
        var l = Vertraege.Kalender([v, g], D("15.11.2026"), 2026, 11);
        Assert.Equal([("zahlung", "01.11.2026"), ("ende", "20.11.2026"), ("kuendigen", "30.11.2026")], l.Select(x => (x.Art, x.Tag.ToString("dd.MM.yyyy"))));
        Assert.True(Vertraege.Passt(v, "mai HANDY")); Assert.False(Vertraege.Passt(v, "juni")); Assert.True(Vertraege.Passt(v, " "));
        Assert.Contains("\"'=1+1\"", Vertraege.Csv([g], D("15.11.2026")));
        Assert.All(Vertraege.Kategorien, k => Assert.InRange(Vertraege.Sonderkuendigung(new Vertrag { Kategorie = k }).Count, 2, 4));
    }

    [Fact(DisplayName = "T-0829e Prüfpunkte zur Sonderkündigung: jede Kategorie hat welche, sie passen zur Kategorie und versprechen nichts")]
    public void Sonderkuendigung()
    {
        foreach (var k in Vertraege.Kategorien.Append("unbekannt")) { var l = Vertraege.Sonderkuendigung(new Vertrag { Kategorie = k }); Assert.NotEmpty(l); Assert.DoesNotContain(l, t => t.Contains("garantiert", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(t)); }
        Assert.NotEqual(Vertraege.Sonderkuendigung(new Vertrag { Kategorie = "Strom & Gas" }), Vertraege.Sonderkuendigung(new Vertrag { Kategorie = "Wohnen & Miete" }));
    }
}
