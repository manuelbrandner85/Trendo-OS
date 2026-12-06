using System.Text.Json.Nodes;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821i (offener Punkt aus T-0821c): Ein KI-Plan mit einem unbekannten oder falsch geschriebenen Feld („behaltens“ statt „behalten“)
/// fiel bisher still heraus – die Sicherung legte dann 5 statt 12 Stände an. Jetzt meldet die gemeinsame Prüfung
/// <see cref="AssistPlanner.FromKi"/> jedes unbekannte Feld unter „Nicht verstanden“, mit Vorschlag, und übernimmt den Wert nicht.</summary>
public class T0821iKiFelder
{
    // Wie „Sicherungsauftrag anlegen“ (MainWindow.Datensicherung.cs, SbKiAuftrag)
    static readonly AssistAction Auftrag = new("auftrag.anlegen", "Sicherungsauftrag anlegen", ["sicherung anlegen"],
        [new AssistParam("name", "Kurzer Name des Auftrags"), new AssistParam("quellen", "Ordner", Multiline: true),
         new AssistParam("format", "zip oder ordner", Required: false, Default: "zip"), new AssistParam("behalten", "Wie viele letzte Stände behalten (1–99)", Required: false, Default: "5"),
         new AssistParam("erinnern", "Erinnern alle … Tage (0 = aus)", Required: false, Default: "7")]);

    static string Antwort(JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = "auftrag.anlegen", ["args"] = args }) }.ToJsonString();

    [Fact(DisplayName = "T-0821i KI-Felder: „behaltens“ statt „behalten“ wird gemeldet (mit Vorschlag) und nicht still verworfen")]
    public void Tippfehler_wird_gemeldet()
    {
        var plan = AssistPlanner.FromKi("Fotos jeden Monat, 12 Stände", Antwort(new JsonObject { ["name"] = "Fotos", ["quellen"] = "Bilder", ["behaltens"] = "12" }), [Auftrag]);
        var meldung = Assert.Single(plan.Unclear);
        Assert.Contains("„behaltens“", meldung);
        Assert.Contains("„behalten“", meldung); // Vorschlag: das echte Feld
        Assert.Contains("nicht übernommen", meldung);
        var schritt = Assert.Single(plan.Steps);
        Assert.False(schritt.Args.ContainsKey("behaltens"));
        Assert.Equal("Fotos", schritt.Args["name"]); // bekannte Felder bleiben
    }

    [Fact(DisplayName = "T-0821i KI-Felder: ganz fremdes Feld wird ohne Vorschlag gemeldet")]
    public void Fremdes_feld_ohne_vorschlag()
    {
        var plan = AssistPlanner.FromKi("x", Antwort(new JsonObject { ["name"] = "Fotos", ["quellen"] = "Bilder", ["wolkenspeicher"] = "ja" }), [Auftrag]);
        var meldung = Assert.Single(plan.Unclear);
        Assert.Contains("„wolkenspeicher“", meldung);
        Assert.DoesNotContain("gemeint", meldung);
    }

    [Fact(DisplayName = "T-0821i KI-Felder: Gegenprobe – nur bekannte Felder, nichts unter „Nicht verstanden“")]
    public void Bekannte_felder_bleiben_still()
    {
        var plan = AssistPlanner.FromKi("x", Antwort(new JsonObject { ["name"] = "Fotos", ["quellen"] = "Bilder", ["behalten"] = "12", ["erinnern"] = "30" }), [Auftrag]);
        Assert.Empty(plan.Unclear);
        Assert.Equal("12", Assert.Single(plan.Steps).Args["behalten"]);
    }

    [Fact(DisplayName = "T-0821i KI-Felder: dieselbe Prüfung im Ketten-Weg (AssistChain.FromKi)")]
    public void Kette_meldet_auch()
    {
        var plan = AssistChain.FromKi("x", Antwort(new JsonObject { ["name"] = "Fotos", ["quellen"] = "Bilder", ["Behalten"] = "12" }), [Auftrag]);
        Assert.Contains(plan.Unclear, u => u.Contains("„Behalten“") && u.Contains("„behalten“"));
    }
}
