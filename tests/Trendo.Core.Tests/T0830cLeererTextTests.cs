using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830c: „null“ in einem Textfeld ist ein leerer Text. Alles andere („null“ als Liste, Zahl, Kennung, Art) bleibt ein Schaden.</summary>
public class T0830cLeererText_Tests
{
    [Fact(DisplayName = "T-0830c Quiz und Kurs: null in Titel, Frage, Antwort, Erklärung öffnet als leer; der übrige Inhalt bleibt ganz")]
    public void Quiz_und_Kurs()
    {
        var q = Quiz.Lesen(JsonNode.Parse("""{"titel":null,"beschreibung":null,"fragen":[{"id":"a","typ":"auswahl","text":null,"erklaerung":null,"antworten":[{"text":null,"richtig":true},{"text":"B"}],"paare":[{"links":null,"rechts":"r"}]}]}"""));
        Assert.Equal("", q.Titel); Assert.Equal("", q.Beschreibung); var f = Assert.Single(q.Fragen); Assert.Equal("", f.Text); Assert.Equal("", f.Erklaerung); Assert.Equal(["", "B"], f.Antworten.Select(a => a.Text)); Assert.True(f.Antworten[0].Richtig); Assert.Equal("", f.Paare[0].Links); _ = QuizKit.Pruefen(q);
        var k = Kurs.Lesen(JsonNode.Parse("""{"titel":null,"kapitel":[{"id":"k","titel":null,"lektionen":[{"id":"l","titel":"L","bloecke":[{"id":"b","art":"text","text":null}]}]}],"lernende":[{"id":"x","name":null}]}"""));
        Assert.Equal("", k.Titel); Assert.Equal("", k.Kapitel[0].Titel); Assert.Equal("L", k.Kapitel[0].Lektionen[0].Titel); Assert.Equal("", k.Kapitel[0].Lektionen[0].Bloecke[0].Text); Assert.Equal("", k.Lernende[0].Name);
    }

    [Theory(DisplayName = "T-0830c Gegenprobe: null als Liste, Eintrag, Kennung oder Art gilt weiter als beschädigt")]
    [InlineData("""{"fragen":null}""")] [InlineData("""{"fragen":[null]}""")] [InlineData("""{"fragen":[{"id":null,"typ":"auswahl"}]}""")] [InlineData("""{"fragen":[{"id":"a","typ":null}]}""")] [InlineData("""{"fragen":[{"id":"a","antworten":null}]}""")] [InlineData("""{"fragen":[{"id":"a","punkte":null}]}""")]
    public void Schaden(string json) => Assert.Throws<BizDatenException>(() => Quiz.Lesen(JsonNode.Parse(json)));

    public sealed class Probe { public string Name { get; set; } = "Vorgabe"; public string? Frei { get; set; } = "x"; public int Zahl { get; set; } = 1; public List<string> Liste { get; set; } = []; public Probe? Kind { get; set; } }
    [Fact(DisplayName = "T-0830c Business-Daten: null im Textfeld wird leer, ein Feld, das leer sein darf, bleibt null, eine Zahl bleibt streng")]
    public void Biz()
    {
        var p = BizJson.From<Probe>(JsonNode.Parse("""{"name":null,"frei":null,"kind":{"name":null}}""")); Assert.Equal("", p.Name); Assert.Null(p.Frei); Assert.Equal("", p.Kind!.Name); Assert.Equal("Vorgabe", BizJson.From<Probe>(JsonNode.Parse("{}")).Name); Assert.Equal("A", BizJson.Clone(new Probe { Name = "A" }).Name);
        Assert.Throws<BizDatenException>(() => BizJson.From<Probe>(JsonNode.Parse("""{"zahl":null}""")));
    }
}
