using System.Text.Json.Nodes;
using Trendo.Core.Entwickeln.Spielserver;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825c „Spiele-Server &amp; Bestenlisten“: Dokument, Grenzen und das exportierte Projekt. Der Server selbst wird in Trendo.App.Tests geprüft.</summary>
public class T0825cSpielserverTests
{
    const string Boese = "Ä \"q\" 'x' ${a} </script> 😀 `b`";

    [Fact(DisplayName = "T-0825c Spiele-Server: Vorlagen und neue Listen sind gültig; Kennungen bleiben eindeutig")]
    public void Listen()
    {
        var b = SpielserverPlan.Beispiel(); Assert.Null(SpielserverPlan.Problem(b)); var x = SpielserverPlan.Neu(b, "Größte Münzen!", true); var y = SpielserverPlan.Neu(b, "Größte Münzen!", false); Assert.Equal("groesste-muenzen", x.Id); Assert.Equal("groesste-muenzen-2", y.Id); Assert.False(y.Hoeher); Assert.Null(SpielserverPlan.Problem(b)); SpielserverPlan.Neu(b, "😀", true); Assert.Null(SpielserverPlan.Problem(b));
        while (b.Listen.Count < 20) SpielserverPlan.Neu(b, "Liste", true); Assert.Throws<InvalidOperationException>(() => SpielserverPlan.Neu(b, "Liste", true)); Assert.Equal(b.Listen.Count, SpielserverPlan.Lesen(SpielserverPlan.Json(b)).Listen.Count);
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Kaputte Dokumente werden abgelehnt, nicht leer geöffnet")]
    public void Kaputt()
    {
        void Nein(Action<GsBuch> f) { var b = SpielserverPlan.Beispiel(); f(b); Assert.NotNull(SpielserverPlan.Problem(b)); Assert.Throws<InvalidDataException>(() => SpielserverPlan.Lesen(SpielserverPlan.Json(b))); }
        Nein(b => b.V = 2); Nein(b => b.Listen[0].Id = "../x"); Nein(b => b.Listen[1].Id = b.Listen[0].Id); Nein(b => b.Listen[0].Max = -5); Nein(b => b.Listen[0].Modus = "x"); Nein(b => b.Port = 80); Nein(b => b.Zeitzone = "Mond/Krater"); Nein(b => b.Webseiten = ["*"]); Nein(b => b.Webseiten = ["https://a.de/pfad"]); Nein(b => b.Kennung = "../../x"); Nein(b => b.Name = ""); Nein(b => b.RaumSpieler = 999); Nein(b => b.Listen[0].MinSekunden = -1); Nein(b => b.GesperrteWoerter = ["a"]); Nein(b => b.Listen[0] = null!);
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Hinweise nennen fehlende Grenzen")]
    public void Hinweise() { var b = SpielserverPlan.Beispiel(); Assert.Empty(SpielserverPlan.Hinweise(b)); b.Listen[0].JeSekunde = 0; b.Listen[1].Min = 0; b.Webseiten = ["http://a.de"]; Assert.Equal(3, SpielserverPlan.Hinweise(b).Count); }

    [Fact(DisplayName = "T-0825c Spiele-Server: Das Projekt enthält Server, Spiel und Anbindungen, aber keine Schlüssel, Notizen oder Platzhalter")]
    public void Projekt()
    {
        var b = SpielserverPlan.Beispiel(); b.Name = Boese; b.Notiz = "GEHEIM-77"; b.Kennung = "abcdef0123456789"; var p = SpielserverPlan.Projekt(b).ToDictionary(x => x.Pfad, x => x.Text); Assert.Equal(11, p.Count); Assert.All(p.Values, t => { Assert.DoesNotContain("GEHEIM-77", t); Assert.DoesNotContain(b.Kennung, t); Assert.DoesNotContain("__PORT__", t); Assert.DoesNotContain("__LISTE__", t); Assert.DoesNotContain("__ADRESSE__", t); Assert.DoesNotContain("__NAME__", t); Assert.DoesNotContain("\r", t); });
        Assert.Contains("daten/", p[".gitignore"]); var j = JsonNode.Parse(p["server.json"])!; Assert.Equal(Boese, (string)j["name"]!); Assert.False((bool)j["hinterWebserver"]!); Assert.DoesNotContain("</script> 😀", p["www/index.html"]); Assert.Contains("\"127.0.0.1\"", p["Program.cs"]); Assert.Throws<InvalidOperationException>(() => SpielserverPlan.Projekt(new GsBuch()));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Auftrag außerhalb des Studios erzeugt geprüfte Einstellungen")]
    public void Adapter_listen()
    {
        T0824cAdapter.Lauf("STUDIO-GAMESERVER-01", "listen: Punkte, Schnellste Zeit", "server.json", s => { var l = JsonNode.Parse(s)!["listen"]!.AsArray(); Assert.True((bool)l[0]!["hoeher"]!); Assert.False((bool)l[1]!["hoeher"]!); });
        Assert.NotEmpty(new SpielserverListenAdapter().Validate(new Dictionary<string, string> { ["listen"] = new string('x', 41) }));
    }
}
