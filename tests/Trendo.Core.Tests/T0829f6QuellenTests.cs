using Trendo.Core.Kreativ;
using Xunit;
using S = Trendo.Core.Kreativ.CiteKit.Source;
using Z = Trendo.Core.Kreativ.CiteKit.Quote;

namespace Trendo.Core.Tests;

/// <summary>T-0829f6: Die KI kommt auch in zwei Schritten nicht an eine Quelle, mit der die Person arbeitet.</summary>
public class T0829f6QuellenTests
{
    static readonly S A = new() { Id = "a", Title = "Gärten", Authors = "Muster, Erika", Year = "2020" };
    static readonly S B = new() { Id = "b", Title = "Böden" };
    static string? Ki(S[] vor, Z[] zvor, S[] nach, Z[] znach) => CiteKit.KiProblem(vor, zvor, nach, znach, new HashSet<string>());

    [Theory(DisplayName = "T-0829f6 KI: Quellen mit Schlagwort, Sammlung, Zitat, Notiz oder Anhang entfernt sie nie – gleich, welche Herkunft dasteht")]
    [InlineData("")] [InlineData("KI · Vorschlag")] [InlineData("KI")] [InlineData("Crossref · abgerufen am 01.12.2026 + KI · Ort ergänzt")]
    public void Nie_entfernen(string herkunft)
    {
        var a = A with { Origin = herkunft }; var fremd = new Z("z", "a", "Text", "1", "KI: gefunden");
        foreach (var s in new[] { a with { Tags = "Boden" }, a with { Collections = "Einleitung" }, a with { Notes = "Meine Notiz" }, a with { Notes = "KI: Zusatz" }, a with { Files = "a.pdf" } }) Assert.NotNull(Ki([s, B], [], [B], []));
        Assert.NotNull(Ki([a, B], [fremd], [B], [])); Assert.NotNull(Ki([a, B], [fremd with { Note = "" }], [B], [])); Assert.Null(Ki([a, B], [], [B], []));
        // dieselbe Kennung zweimal (alte Datei): die sortierte verschwindet nicht hinter der anderen
        Assert.NotNull(Ki([a, a with { Title = "Zweite", Tags = "Boden" }], [], [a], []));
    }

    [Fact(DisplayName = "T-0829f6 KI: Eine vorhandene Herkunft schreibt sie nicht um, sie hängt nur „+ KI · …“ an; ohne neue Angabe ändert sie die Herkunft gar nicht")]
    public void Herkunft_bleibt()
    {
        string? Nach(string alt, string neu, bool angabe) => Ki([A with { Origin = alt }], [], [A with { Origin = neu, Place = angabe ? "Berlin" : "" }], []);
        const string netz = "Crossref · abgerufen am 01.12.2026";
        foreach (var alt in new[] { netz, "Datei „a.bib“ · eingelesen am 01.12.2026", "KI · von dir geprüft am 01.12.2026", "KI · Vorschlag · danach von Hand geändert", "Aus der Bibliothek" })
        {
            Assert.NotNull(Nach(alt, "KI · Vorschlag", true)); Assert.NotNull(Nach(alt, "KI · Vorschlag", false)); Assert.NotNull(Nach(alt, "", false)); Assert.NotNull(Nach(alt, alt + " + KI · Ort", false)); Assert.Null(Nach(alt, alt + " + KI · Ort ergänzt", true));
        }
        Assert.NotNull(Nach("", "KI · Vorschlag", false)); Assert.Null(Nach("", "KI · Ort ergänzt", true)); // ohne Änderung wäre die Kennzeichnung falsch
        Assert.Null(Nach("KI · Vorschlag", "KI · neuer Vorschlag", true)); Assert.Null(Nach("KI · Vorschlag", "KI · Vorschlag", true));
    }

    [Fact(DisplayName = "T-0829f6 KI: Ausgefüllte Angaben der Person leert sie nicht, auch nicht mit Kennzeichnung; eigene Vorschläge darf sie leeren")]
    public void Nicht_leeren()
    {
        foreach (var n in new[] { A with { Title = "" }, A with { Authors = " " }, A with { Year = "" } }) Assert.NotNull(Ki([A], [], [n with { Origin = "KI · Korrektur" }], []));
        Assert.Null(Ki([A], [], [A with { Year = "2021", Origin = "KI · Jahr berichtigt" }], [])); var ki = A with { Origin = "KI · Vorschlag" }; Assert.Null(Ki([ki], [], [ki with { Year = "" }], []));
        // zweistufig: Steht nach der ersten Änderung „KI ·“ da, leert sie eine einsortierte Quelle trotzdem nicht
        foreach (var s in new[] { ki with { Tags = "Boden" }, ki with { Collections = "Einleitung" }, ki with { Notes = "KI: Zusatz" } }) { Assert.NotNull(Ki([s], [], [s with { Title = "" }], [])); Assert.Null(Ki([s], [], [s with { Title = "Gärten heute" }], [])); }
        var z = new Z("z", "a", "Text", "1", "Meins"); Assert.NotNull(Ki([ki], [z], [ki with { Title = "" }], [z]));
    }
}
