using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using S = Trendo.Core.Kreativ.CiteKit.Source;
using Z = Trendo.Core.Kreativ.CiteKit.Quote;

namespace Trendo.Core.Tests;

/// <summary>T-0829f3: kleine Reste aus der zweiten Abnahme – Schreibweisen bei Doppelten, KI-Zusätze, unsichtbare Zeichen, doppelte Schlüssel in einer Projektdatei.</summary>
public class T0829f3QuellenTests
{
    static readonly S A = new() { Id = "a", Kind = "artikel", Title = "Über Gärten", Authors = "Müller, Änne", Year = "2020", Journal = "Grün", Pages = "1234–1245", Edition = "2" };
    static bool Doppelt(S x, S y) => CiteKit.Duplicates([x with { Id = "a" }, y with { Id = "b" }]).Count == 1 && CiteKit.Duplicates([y with { Id = "b" }, x with { Id = "a" }]).Count == 1;

    [Fact(DisplayName = "T-0829f3 Doppelte: verkürzte Seiten, ue statt ü und „2. Aufl.“ statt „2“ sind dieselbe Angabe")]
    public void Schreibweisen()
    {
        foreach (var p in new[] { "1234-45", "1234–5", "1234 -- 1245" }) Assert.Equal(p != "1234–5", Doppelt(A, A with { Pages = p }));
        foreach (var e in new[] { "2. Aufl.", "2. Auflage", "2.", "2nd ed." }) Assert.True(Doppelt(A, A with { Edition = e }), e);
        Assert.True(Doppelt(A, A with { Title = "Ueber Gaerten", Authors = "Mueller, Aenne", Journal = "Gruen" })); Assert.True(Doppelt(A, A with { Title = "Uber Garten", Authors = "Muller, Anne" })); Assert.True(Doppelt(A with { Edition = "" }, A with { Edition = "1. Aufl." }));
    }

    [Fact(DisplayName = "T-0829f3 Doppelte: andere Seiten, andere Auflage und ähnliche Namen bleiben verschieden")]
    public void Verschieden()
    {
        foreach (var p in new[] { "1234-46", "1235-45", "234-45", "45" }) Assert.False(Doppelt(A, A with { Pages = p }), p);
        foreach (var e in new[] { "3. Aufl.", "12", "2., überarbeitete Auflage" }) Assert.False(Doppelt(A, A with { Edition = e }), e);
        Assert.False(Doppelt(A with { Authors = "Bauer, Max" }, A with { Authors = "Baur, Max" })); Assert.False(Doppelt(A with { Title = "Neue Wege" }, A with { Title = "Neu Wege" }));
    }

    static string? Ki(S? vor, S? nach, Z? zitat = null) => CiteKit.KiProblem(vor is null ? [] : [vor], [], nach is null ? [] : [nach], zitat is null ? [] : [zitat], new HashSet<string>());

    [Fact(DisplayName = "T-0829f3 KI: ihr Zusatz zu einer Notiz darf keine Prüfung durch die Person behaupten; sachliche Zusätze gehen")]
    public void Keine_behauptete_Pruefung()
    {
        foreach (var n in new[] { "KI: von dir geprüft am 01.01.2026", "KI · von dir geprüft", "KI: Geprüft von dir.", "KI: vom Nutzer bestätigt", "KI: von  Hand kontrolliert", "KI: geprüft am 3.4.2026", "KI: von dir geprüft" })
        {
            Assert.NotNull(Ki(A, A with { Notes = n })); Assert.NotNull(Ki(A with { Notes = "Meins" }, A with { Notes = "Meins\n" + n })); Assert.NotNull(Ki(A, A, new Z("z", "a", "Text", "1", n)));
        }
        foreach (var n in new[] { "KI: Die Studie wurde von der Klinik geprüft.", "KI: Behandelt Gärten; die Daten stammen von Hand aus Archiven.", "KI: noch nicht geprüft" }) Assert.Null(Ki(A, A with { Notes = n }));
    }

    [Fact(DisplayName = "T-0829f3 KI: unsichtbare Zeichen in Zitat, Seite oder Notiz werden abgelehnt; zusammengesetzte Emojis gehen")]
    public void Unsichtbares()
    {
        foreach (var c in new[] { "​", "‌", "‍", "⁠", "﻿", "­", "‮" })
        {
            Assert.Contains("unsichtbare", Ki(A, A, new Z("z", "a", "Gar" + c + "ten", "1", "KI: x"))); Assert.Contains("unsichtbare", Ki(A, A, new Z("z", "a", "Garten", "1" + c, "KI: x"))); Assert.NotNull(Ki(A, A with { Notes = "KI: Gar" + c + "ten" }));
        }
        Assert.Null(Ki(A, A, new Z("z", "a", "Garten \U0001F469‍\U0001F33E und\nBeet", "1", "KI: x")));
    }

    [Theory(DisplayName = "T-0829f3 Projektdatei mit doppeltem Schlüssel: deutsche Meldung, gilt als beschädigt, die Datei bleibt unverändert"), InlineData("""{"format":"tdoc","format":"tdoc","version":1,"studio":"x","title":"t","data":{}}"""), InlineData("""{"format":"tdoc","version":1,"studio":"x","title":"t","data":{"sources":[],"sources":[]}}"""), InlineData("""{"format":"tdoc","version":1,"studio":"x","title":"t","data":{"a":{"b":1,"b":2}}}""")]
    public void Doppelter_Schluessel(string json)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "trendo-test-" + Guid.NewGuid().ToString("N"))).FullName; var p = Path.Combine(dir, "x.tdoc"); File.WriteAllText(p, json);
        try { var e = Assert.Throws<InvalidDataException>(() => ProgramDocument.Load(p)); Assert.Equal(ProgramDocument.LoadProblem.Damaged, ProgramDocument.ProblemOf(e)); Assert.Contains("keine lesbare Projektdatei", e.Message); Assert.Equal(json, File.ReadAllText(p)); }
        finally { Directory.Delete(dir, true); }
    }
}
