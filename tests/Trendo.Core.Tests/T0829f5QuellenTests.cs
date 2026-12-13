using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using S = Trendo.Core.Kreativ.CiteKit.Source;
using Z = Trendo.Core.Kreativ.CiteKit.Quote;

namespace Trendo.Core.Tests;

/// <summary>T-0829f5: Die KI nimmt der Person keine Schlagwörter und Sammlungen weg; Kennungen ohne Leerzeichen; Fehler in Projektdaten auf Deutsch.</summary>
public class T0829f5QuellenTests
{
    static readonly S A = new() { Id = "a", Title = "Gärten", Tags = "Boden\nWasser", Collections = "Einleitung" };
    static string? Ki(S? vor, S? nach, Z? zitat = null) => CiteKit.KiProblem(vor is null ? [] : [vor], [], nach is null ? [] : [nach], zitat is null ? [] : [zitat], new HashSet<string>());

    [Fact(DisplayName = "T-0829f5 KI: Schlagwörter und Sammlungen ergänzen geht, leeren, kürzen und umbenennen nicht")]
    public void Ordnen()
    {
        foreach (var n in new[] { A with { Tags = "" }, A with { Tags = "Boden" }, A with { Tags = "boden\nWasser" }, A with { Tags = "Boden Wasser" }, A with { Collections = "" }, A with { Collections = "Schluss" }, A with { Tags = "", Collections = "" } }) Assert.Contains("Schlagwörter und Sammlungen", Ki(A, n));
        foreach (var n in new[] { A with { Tags = "Wasser\nBoden" }, A with { Tags = "Boden\nWasser\nKlima" }, A with { Collections = "Einleitung\nSchluss" } }) Assert.Null(Ki(A, n));
        Assert.Contains("nur du selbst", Ki(A, null)); Assert.Null(Ki(A with { Tags = "", Collections = "" }, null)); Assert.NotNull(Ki(A with { Origin = "KI · Vorschlag" }, null)); // T-0829f6: einsortiert ist einsortiert, gleich welche Herkunft
        Assert.NotNull(CiteKit.KiSammlungen(["Eins", "Zwei"], ["Eins"])); Assert.Null(CiteKit.KiSammlungen(["Eins"], ["Neu", "Eins"])); Assert.NotNull(CiteKit.KiSammlungen(["Eins"], null)); Assert.Null(CiteKit.KiSammlungen([], null));
    }

    [Fact(DisplayName = "T-0829f5 KI: neue Kennungen mit Leerzeichen oder unsichtbaren Zeichen werden abgelehnt; vorhandene bleiben gültig")]
    public void Kennungen()
    {
        var neu = new S { Title = "Neu", Origin = "KI" };
        foreach (var id in new[] { "a ", " a", "a b", "a ", "a\t", "a\n", "a​", "­a", " " }) { Assert.Contains("Leerzeichen", CiteKit.KiProblem([A], [], [A, neu with { Id = id }], [], new HashSet<string>())); Assert.Contains("Leerzeichen", Ki(A, A, new Z(id, "a", "Text", "1", "KI: x"))); }
        Assert.Null(CiteKit.KiProblem([A], [], [A, neu with { Id = "q-müller_2.1" }], [], new HashSet<string>())); var alt = A with { Id = "alt 1" }; Assert.Null(Ki(alt, alt with { Tags = alt.Tags + "\nNeu" })); Assert.Null(Ki(alt, alt, new Z("z1", "alt 1", "Text", "1", "KI: x")));
    }

    [Theory(DisplayName = "T-0829f5 Projektdaten: ungültiges JSON nennt Zeile und Stelle auf Deutsch, ohne Text von .NET"),
     InlineData("{kaputt", 1, 2), InlineData("{\"a\":1,}", 1, 8), InlineData("{\n  \"a\": \"ÄÖÜ\" 5\n}", 2, 14), InlineData("{\r\n \"a\": 1\r\n \"b\": 2\r\n}", 3, 2), InlineData("{\"a\": \"\U0001F33E\" x}", 1, 11)]
    public void Json_fehler(string json, int zeile, int stelle)
    {
        var d = new ProgramDocument("STUDIO-CITE-01", "Test", new() { ["a"] = 1 }); var e = Assert.Throws<InvalidDataException>(() => d.ReplaceData(json));
        Assert.Contains($"Zeile {zeile}, Stelle {stelle}", e.Message); foreach (var englisch in new[] { "LineNumber", "BytePosition", "invalid", "Expected", "Path:" }) Assert.DoesNotContain(englisch, e.Message); Assert.Equal(1, (int)d.Data["a"]!);
    }

    [Theory(DisplayName = "T-0829f5 Projektdaten: leer oder abgeschnitten sagt, dass das Ende fehlt"), InlineData(""), InlineData("   "), InlineData("{\"a\": 1"), InlineData("{\"a\": \"x")]
    public void Json_ende(string json)
    {
        var e = Assert.Throws<InvalidDataException>(() => new ProgramDocument("X", "Test").ReplaceData(json)); Assert.Matches("leer|Ende|Zeile 1", e.Message); Assert.DoesNotContain("LineNumber", e.Message);
    }
}
