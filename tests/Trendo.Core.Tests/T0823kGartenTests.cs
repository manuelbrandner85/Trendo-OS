using System.Text.Json.Nodes;
using Trendo.Core.Haus;
using static Trendo.Core.Wissen.TimelineKit;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k Garten: große Pflanzen im üblichen Beet, eigener Abstand je Pflanzung, Termin-Hinweise, Zählweise der Anbaupause (25) und Schilder im Plan (30).
/// Neue Felder werden über JSON gesetzt, damit der Test auch gegen den alten Stand übersetzt.</summary>
public class T0823kGartenTests
{
    static GartenBuch Beet(double b = 120, double t = 300) { var g = Garten.Neu(2027); g.Frost = "10.05."; Garten.Neues(g, "beet", b, t, "Beet 1"); return g; }
    static int Zahl(GartenBuch b, Pflanzung p) => Garten.Anzahl(Garten.Element(b, p.Beet)!, Garten.Pflanze(b, p.Pflanze)!, p.Laenge).Anzahl;
    static GartenBuch Mit(GartenBuch b, double reihe, double abstand) { var j = (JsonObject)JsonNode.Parse(Garten.Json(b).ToJsonString())!; foreach (var p in j.First(x => x.Key.Equals("pflanzungen", StringComparison.OrdinalIgnoreCase)).Value!.AsArray()) { var gross = p!.AsObject().ContainsKey("Laenge"); p[gross ? "Reihe" : "reihe"] = reihe; p[gross ? "Abstand" : "abstand"] = abstand; } return Garten.Lesen(j); }

    [Theory(DisplayName = "T-0823k 25: Gurke und Zucchini passen beim Setzen sofort in ein Beet 1,2 × 3 m")]
    [InlineData("gurke", 1)]
    [InlineData("zucchini", 2)]
    public void Passt_sofort(string id, int n) { var b = Beet(); Assert.Equal(n, Zahl(b, Garten.Setze(b, b.Aktiv, id))); Assert.Null(Garten.Problem(b)); }

    [Fact(DisplayName = "T-0823k 25: Passt nichts (Zuckermelone), nennt der Hinweis Bedarf, freie Maße und den Ausweg; mit eigenem Abstand passt sie, auch in Plan, Aufgaben und Folgejahr")]
    public void Melone()
    {
        var b = Beet(); var p = Garten.Setze(b, b.Aktiv, "melone"); Assert.Equal(0, Zahl(b, p)); var t = Assert.Single(Garten.Hinweise(b, 2027), h => h.Stufe == "warnung").Text;
        Assert.Contains("198 × 183 cm", t); Assert.Contains("120 × ", t); Assert.Contains("Samentüte", t); Assert.Contains("kleinere Abstände", t);
        b = Mit(b, 100, 60); Assert.DoesNotContain(Garten.Hinweise(b, 2027), h => h.Stufe == "warnung"); Assert.Equal(3, Garten.Plan(b).Prims.OfType<PCircle>().Count());
        b.Pflanzungen[0].Datum = "2027-05-20"; Assert.Contains("3 Pflanzen, Reihen 100 cm, in der Reihe 60 cm", Assert.Single(Garten.Termine(b, 2027), x => x.Art == "pflanzen").Info);
        Garten.FolgejahrPlanen(b); Assert.Equal(3, Garten.Plan(b).Prims.OfType<PCircle>().Count());
    }

    [Theory(DisplayName = "T-0823k 25: Unsinnige Abstände werden abgelehnt")]
    [InlineData(-1, 0)]
    [InlineData(0, 0.5)]
    [InlineData(1001, 0)]
    public void Abstand_grenzen(double r, double a) { var b = Beet(); Garten.Setze(b, b.Aktiv, "moehre"); Assert.ThrowsAny<Exception>(() => Mit(b, r, a)); }

    [Theory(DisplayName = "T-0823k 25: Feldsalat, Knoblauch, Grünkohl und Rosenkohl sagen, dass der US-Termin nur das Frühjahr nennt; mit eigenem Pflanztag ist der Hinweis weg")]
    [InlineData("feldsalat")]
    [InlineData("knoblauch")]
    [InlineData("gruenkohl")]
    [InlineData("rosenkohl")]
    public void Termin_hinweis(string id)
    {
        var b = Beet(); var p = Garten.Setze(b, b.Aktiv, id); Assert.Contains(Garten.Hinweise(b, 2027), h => h.Text.Contains("nur das Frühjahr") && h.Text.Contains("Samentüte"));
        p.Datum = "2027-09-01"; Assert.DoesNotContain(Garten.Hinweise(b, 2027), h => h.Text.Contains("Frühjahr"));
    }

    /// <summary>Schilder sind die dunklen, fast deckenden Rechtecke. Keins darf einen Pflanzpunkt schneiden (Bäume ausgenommen).</summary>
    static void Pruefe(GartenBuch b, bool alleNamen)
    {
        var s = Garten.Plan(b).Prims; var schilder = s.OfType<PRect>().Where(r => r.Fill == "#15130F").ToList(); var punkte = s.OfType<PCircle>().Where(c => c.Fill == "#6FA35C").ToList();
        foreach (var r in schilder)
            foreach (var c in punkte)
            {
                double dx = Math.Max(0, Math.Max(r.X - c.Cx, c.Cx - r.X - r.W)), dy = Math.Max(0, Math.Max(r.Y - c.Cy, c.Cy - r.Y - r.H));
                Assert.True(dx * dx + dy * dy >= c.R * c.R - 0.01, $"Schild bei {r.X:0},{r.Y:0} verdeckt Pflanze bei {c.Cx:0},{c.Cy:0}");
            }
        if (alleNamen) foreach (var p in b.Pflanzungen.Where(p => p.Jahr == b.Jahr)) Assert.Contains(s.OfType<PText>(), t => t.Text == Garten.Pflanze(b, p.Pflanze)!.Name);
    }

    [Fact(DisplayName = "T-0823k 30: Im Beispielplan verdeckt kein Schild eine Pflanze, jeder Name steht ganz da")]
    public void Schilder_beispiel() { var b = Garten.BeispielBuch(2027); Pruefe(b, true); }

    [Fact(DisplayName = "T-0823k 30: Auch bei 600 zufälligen Streifen verdeckt kein Schild eine Pflanze und jeder Punkt bleibt in seinem Beet")]
    public void Schilder_zufall()
    {
        var z = new Random(823); var alle = GartenKatalog.Alle.ToList();
        for (var i = 0; i < 200; i++)
        {
            double kurz = z.Next(40, 200), lang = z.Next(200, 600); var quer = z.Next(2) == 0; var b = Garten.Neu(2027); (b.Breite, b.Tiefe) = i % 10 == 0 ? (4000, 4000) : (800, 800); var e = Garten.Neues(b, "beet", quer ? lang : kurz, quer ? kurz : lang);
            for (var k = 0; k < 3; k++) { double ab = k * lang / 3, len = lang / 3 * (0.4 + 0.6 * z.NextDouble()); b.Pflanzungen.Add(new() { Id = "p" + k, Beet = e.Id, Jahr = 2027, Pflanze = alle[z.Next(alle.Count)].Id, Ab = ab, Laenge = Math.Max(5, len) }); }
            Assert.Null(Garten.Problem(b)); Pruefe(b, false); var beet = Garten.Plan(b).Hits[e.Id];
            Assert.All(Garten.Plan(b).Prims.OfType<PCircle>(), c => Assert.True(c.Cx > beet.Item1 && c.Cx < beet.Item1 + beet.Item3 && c.Cy > beet.Item2 && c.Cy < beet.Item2 + beet.Item4));
        }
    }
}
