using System.Diagnostics;
using Trendo.Core.Kreativ;
using Xunit;
using S = Trendo.Core.Kreativ.CiteKit.Source;
using Z = Trendo.Core.Kreativ.CiteKit.Quote;

namespace Trendo.Core.Tests;

/// <summary>T-0829f2: Befunde der Abnahme zu „Recherche mit Quellen“ – Doppelte, stille Kürzungen, KI und Zitate, Austauschformate, Zitierstile.</summary>
public class T0829f2QuellenTests
{
    static readonly HashSet<string> Nichts = [];
    static string F(S s, string style) => CiteKit.Plain(CiteKit.Format(s, style));
    static S RisRund(S s) { var (l, w) = CiteKit.ParseRis(CiteKit.Ris([s])); Assert.Empty(w); return Assert.Single(l); }
    static S BibRund(S s) { var (l, w) = CiteKit.ParseBibTex(CiteKit.BibTex([s])); Assert.Empty(w); return Assert.Single(l); }

    // ---------- 1 Doppelte ----------

    static readonly S Voll = new() { Id = "a", Kind = "artikel", Title = "Editorial", Authors = "Adam, Anna", Year = "2020", Journal = "Nature", Volume = "1", Pages = "1–2", Doi = "10.1234/a" };

    public static TheoryData<string, S> Widerspruch => new()
    {
        { "DOI", Voll with { Doi = "10.1234/b" } }, { "Jahr", Voll with { Doi = "", Year = "2021" } }, { "Autoren", Voll with { Doi = "", Authors = "Cohn, Carl" } }, { "Zeitschrift", Voll with { Doi = "", Journal = "Science" } },
        { "Band", Voll with { Doi = "", Volume = "99" } }, { "Seiten", Voll with { Doi = "", Pages = "7–8" } }, { "Jahr trotz gleicher DOI", Voll with { Year = "1999" } }, { "nur der Titel", new S { Title = "Editorial", Kind = "artikel" } },
    };

    [Theory(DisplayName = "T-0829f2 Doppelte: gleicher Titel reicht nicht – widersprüchliche DOI, Jahr, Autoren, Zeitschrift, Band oder Seiten sind verschiedene Quellen"), MemberData(nameof(Widerspruch))]
    public void Nicht_doppelt(string was, S b) { Assert.True(CiteKit.Duplicates([Voll, b with { Id = "b" }]).Count == 0, was); Assert.Empty(CiteKit.Duplicates([b with { Id = "b" }, Voll])); }

    [Fact(DisplayName = "T-0829f2 Doppelte: dieselbe Quelle in anderer Schreibweise oder mit Lücken wird erkannt; kein Dritter verkettet zwei verschiedene")]
    public void Doppelt_und_keine_Kette()
    {
        foreach (var b in new[] { Voll with { Authors = "Anna Adam", Doi = "https://doi.org/10.1234/A" }, Voll with { Authors = "Adam, A.", Pages = "1-2", Doi = "" }, Voll with { Volume = "", Pages = "", Journal = "", Doi = "" }, new S { Title = "Ganz anders geschrieben", Doi = "10.1234/a" } })
            Assert.Equal(["a", "b"], Assert.Single(CiteKit.Duplicates([Voll, b with { Id = "b" }])).Select(x => x.Id));
        // „mitte“ passt zu beiden, die beiden widersprechen sich
        S x = new() { Id = "x", Title = "Jahresbericht", Authors = "{Amt}", Year = "2020" }, y = x with { Id = "y", Year = "2021" }, mitte = x with { Id = "m", Year = "" };
        foreach (var g in new[] { new[] { x, mitte, y }, [mitte, x, y], [y, x, mitte] }.SelectMany(l => CiteKit.Duplicates(l))) Assert.False(g.Any(s => s.Id == "x") && g.Any(s => s.Id == "y"));
        var viele = Enumerable.Range(0, 5000).Select(i => Voll with { Id = "v" + i, Doi = "10.1234/" + i, Pages = "" }).ToList(); var sw = Stopwatch.StartNew(); Assert.Empty(CiteKit.Duplicates(viele)); Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), sw.Elapsed.ToString());
    }

    // ---------- 3 KI ----------

    static readonly S Buch = new() { Id = "b", Kind = "buch", Title = "Gärten", Authors = "Muster, Erika", Year = "2024" };
    static readonly Z Meins = new("z", "b", "Ein guter Boden braucht Zeit.", "12", "Für die Einleitung");
    static string? Ki(S[] vor, Z[] zVor, S[] nach, Z[] zNach, IReadOnlySet<string>? own = null) => CiteKit.KiProblem(vor, zVor, nach, zNach, own ?? Nichts);

    [Fact(DisplayName = "T-0829f2 KI: Zitate der Person sind unantastbar – Wortlaut, Seite, Notiz, Löschen; neue KI-Zitate brauchen das ganze Kennwort „KI“")]
    public void Zitate_der_Person()
    {
        foreach (var q in new[] { Meins with { Text = "Erfunden", Note = "KI: anders" }, Meins with { Page = "99", Note = "KI" }, Meins with { Note = "KI: anders" }, Meins with { Note = "KIT-Archiv, Karlsruhe" }, Meins with { SourceId = "x", Note = "KI" } }) Assert.NotNull(Ki([Buch], [Meins], [Buch], [q]));
        Assert.NotNull(Ki([Buch], [Meins], [Buch], [])); Assert.NotNull(Ki([Buch], [Meins with { Note = "" }], [Buch], [])); Assert.NotNull(Ki([Buch], [Meins], [], [Meins]));
        foreach (var n in new[] { "KIT-Archiv", "KInderbuch-Kapitel", "KI-frei, von Hand", "KIosk", "", "ki: klein", "Hinweis der KI" }) Assert.NotNull(Ki([Buch], [Meins], [Buch], [Meins, new("n", "b", "Neu", "", n)]));
        foreach (var n in new[] { "KI", "KI: Vorschlag", "KI · ungeprüft", "KI – ungeprüft" }) { Z neu = new("n", "b", "Neu", "", n); Assert.Null(Ki([Buch], [Meins], [Buch], [Meins, neu])); Assert.Null(Ki([Buch], [Meins, neu], [Buch], [Meins])); }
        Assert.NotNull(Ki([Buch], [Meins], [Buch], [Meins, new("n", "gibtesnicht", "Neu", "", "KI")]));
    }

    [Fact(DisplayName = "T-0829f2 KI: Quellen mit Notizen, Anhängen oder Zitaten der Person löscht sie nicht; Einträge ohne all das schon")]
    public void Loeschen()
    {
        foreach (var s in new[] { Buch with { Notes = "Meine Notiz" }, Buch with { Files = @"C:\a.pdf" }, Buch with { Notes = "KI: x\nvon mir" } }) Assert.NotNull(Ki([s], [], [], []));
        Assert.NotNull(Ki([Buch], [Meins], [], [])); Assert.Null(Ki([Buch], [], [], [])); Assert.NotNull(Ki([Buch with { Notes = "KI: x" }], [], [], [])); // T-0829f6: Quellen mit Notiz nie
    }

    [Fact(DisplayName = "T-0829f2 KI: Kein Importstand ohne Kennzeichen zurück; doppelte Kennungen und unsichere Adressen werden abgelehnt")]
    public void Importstand_und_Kennungen()
    {
        var import = Buch with { Origin = "Datei „a.bib“ · eingelesen am 01.12.2026" }; var geaendert = import with { Title = "Von mir berichtigt", Origin = CiteKit.Edited(import.Origin) }; var own = new HashSet<string> { CiteKit.OwnKey(import) };
        Assert.Null(Ki([], [], [import], [], own)); Assert.NotNull(Ki([geaendert], [], [import], [], own));
        Assert.NotNull(Ki([Buch], [], [Buch, Buch with { Title = "Zwilling", Origin = "KI" }], [])); Assert.NotNull(Ki([Buch], [Meins], [Buch], [Meins, Meins]));
        Assert.NotNull(Ki([Buch], [], [Buch, new S { Id = "n", Title = "X", Url = @"\\server\frei", Origin = "KI" }], []));
        // was die Person an einem KI-Eintrag geändert hat, überschreibt die KI nicht unbemerkt
        var ki = Buch with { Origin = CiteKit.Edited("KI · Vorschlag") }; Assert.NotNull(Ki([ki], [], [ki with { Year = "1999" }], []));
    }

    [Theory(DisplayName = "T-0829f2 KI: eine Herkunft, die „geprüft“ oder einen Abruf vortäuscht, fällt in jeder Schreibweise auf")]
    [InlineData("KI · von dir gepru\u0308ft am 01.12.2026")] [InlineData("KI · von dir ge\u00ADprüft")] [InlineData("KI · von dir bestätigt")] [InlineData("KI · Crossref · abgerufen am 01.12.2026")] [InlineData("KI-frei, von Hand eingetragen")]
    [InlineData("KI \u202Etfürpeg")] [InlineData("KI · ｇｅｐｒüｆｔ")] [InlineData("KI\nCrossref")] [InlineData("KIT-Archiv")] [InlineData("KI · ge\u200Bprüft")] [InlineData("KI · eingelesen am 01.12.2026")]
    public void Herkunft_gefaelscht(string o) { Assert.NotNull(Ki([Buch], [], [Buch, new S { Id = "n", Title = "X", Origin = o }], [])); Assert.NotNull(Ki([Buch], [], [Buch with { Year = "1999", Origin = o }], [])); }

    // ---------- 6, 10 fremde Dateien ----------

    [Fact(DisplayName = "T-0829f2 BibTeX: hunderttausende offene „@comment{“, Klammern und Leerzeichen sind in Sekunden gelesen; die Hinweisliste bleibt kurz")]
    public void Bomben()
    {
        foreach (var t in new[] { string.Concat(Enumerable.Repeat("@comment{\n", 60_000)), string.Concat(Enumerable.Repeat("@comment{\n", 400_000)), string.Concat(Enumerable.Repeat("@comment(\n", 400_000)), string.Concat(Enumerable.Repeat("@preamble{\"\n", 300_000)), string.Concat(Enumerable.Repeat("@book{a, title = {\n", 200_000)), string.Concat(Enumerable.Repeat("@book{a, title = \"\n", 200_000)), "@book{a, author={A" + new string(' ', 80_000) + "}}" })
        {
            var sw = Stopwatch.StartNew(); var (_, w) = CiteKit.ParseBibTex(t + "\n@book{gut, title={Ein gutes Buch}}"); Assert.True(sw.Elapsed < TimeSpan.FromSeconds(8), t[..14] + " " + sw.Elapsed); Assert.True(w.Count <= 101, w.Count + " Hinweise");
        }
        Assert.Contains(CiteKit.ParseBibTex(string.Concat(Enumerable.Repeat("@comment{\n", 60_000)) + "\n@book{gut, title={Ein gutes Buch}}").Sources, s => s.Title == "Ein gutes Buch");
        Assert.True(CiteKit.ParseRis(string.Concat(Enumerable.Repeat("ER  - \n", 300_000))).Warnings.Count <= 101);
        // geschlossene Kommentare dürfen Einträge enthalten
        Assert.Equal("Echt", Assert.Single(CiteKit.ParseBibTex("@comment{\n@book{weg, title={Auskommentiert}}\n}\n@book{da, title={Echt}}").Sources).Title);
    }

    [Fact(DisplayName = "T-0829f2 RIS und BibTeX über 5000 Einträge: kein leerer Eintrag, die ausgelassene Zahl wird genannt")]
    public void Ueber_5000()
    {
        var (l, w) = CiteKit.ParseRis(string.Concat(Enumerable.Range(0, 6000).Select(i => $"TY  - BOOK\r\nTI  - T{i}\r\nER  - \r\n"))); Assert.Equal(5000, l.Count); Assert.All(l, s => Assert.NotEqual("", s.Title)); Assert.Contains("1.000", Assert.Single(w)); Assert.Contains("nicht übernommen", w[0]);
        (l, w) = CiteKit.ParseBibTex(string.Concat(Enumerable.Range(0, 6000).Select(i => $"@book{{k{i}, title={{T{i}}}}}\n"))); Assert.Equal(5000, l.Count); Assert.Contains("1.000", Assert.Single(w));
        Assert.Empty(CiteKit.ParseRis(string.Concat(Enumerable.Range(0, 5000).Select(i => $"TY  - BOOK\r\nTI  - T{i}\r\nER  - \r\n"))).Warnings);
    }

    // ---------- 7 Rundreise ----------

    [Theory(DisplayName = "T-0829f2 Rundreise: Seiten, Jahr, Notizen und Schlagwörter kommen über RIS und BibTeX vollständig zurück")]
    [InlineData("12–15, 20–22", "2020", "Eins\n\nZwei", "a, b\nc;d")] [InlineData("12–15", "o. J.", "Herkunft: steht im Vorwort", "x")] [InlineData("7", "2020a", "Herkunft: A\nHerkunft: B", "{Klammer")] [InlineData("S1–S4, 9", "um 1900", "Zeile", "q")] [InlineData("e12", "", "", "")]
    public void Rundreise(string seiten, string jahr, string notiz, string tags)
    {
        foreach (var origin in new[] { "", "Crossref · geholt" })
        {
            var s = new S { Kind = "artikel", Title = "T", Pages = seiten, Year = jahr, Notes = notiz, Tags = tags, Origin = origin };
            foreach (var (was, b) in new[] { ("RIS", RisRund(s)), ("BibTeX", BibRund(s)) }) Assert.True((seiten, jahr, notiz, tags, origin) == (b.Pages, b.Year, b.Notes, b.Tags, b.Origin), was + ": " + b);
        }
    }

    [Fact(DisplayName = "T-0829f2 lange Texte: eine Notiz mit 300 000 Zeichen kommt über BibTeX und RIS ganz zurück; was nicht passt, wird genannt")]
    public void Lang()
    {
        var lang = string.Join(' ', Enumerable.Range(0, 40_000).Select(i => "Satz" + i)); var s = new S { Title = "T", Notes = lang, Tags = new string('t', 200) };
        Assert.Equal((lang, s.Tags), (RisRund(s).Notes, RisRund(s).Tags)); Assert.Equal((lang, s.Tags), (BibRund(s).Notes, BibRund(s).Tags));
        var (l, w) = CiteKit.ParseRis("TY  - BOOK\nTI  - T\n" + string.Concat(Enumerable.Repeat("noch eine ganze Zeile\n", 150_000)) + "ER  - \n"); Assert.Single(l); Assert.Contains("zu lang", Assert.Single(w));
    }

    // ---------- 8, 9 Stile ----------

    [Theory(DisplayName = "T-0829f2 „et al.“, „u. a.“ und „und andere“ sind in keiner Schreibweise und keinem Stil eine Person")]
    [InlineData("Müller, Ä.; et al.")] [InlineData("Müller, Ä. et al.")] [InlineData("Müller, Ä., et al.")] [InlineData("Müller, Ä.; u. a.")] [InlineData("Müller, Ä.; u.a.")] [InlineData("Müller, Ä. u. a.")] [InlineData("Müller, Ä.; und andere")] [InlineData("Müller, Ä.; {et al.}")] [InlineData("Müller, Ä.; et al")] [InlineData("Müller, Ä.; and others")]
    public void Und_andere(string a)
    {
        var s = new S { Title = "T", Authors = a, Year = "2020", Publisher = "V" };
        Assert.Equal("Müller, Ä., et al. (2020). T. V.", F(s, "apa")); Assert.StartsWith("Müller, Ä. et al. (2020)", F(s, "harvard")); Assert.StartsWith("MÜLLER, Ä., u. a., 2020", F(s, "din"));
        Assert.Equal("(Müller et al., 2020)", CiteKit.InText(s, "apa")); Assert.Equal("(Müller et al. 2020)", CiteKit.InText(s, "harvard")); Assert.Equal("(MÜLLER u. a. 2020)", CiteKit.InText(s, "din"));
        Assert.Contains("author = {Müller, Ä. and others}", CiteKit.BibTex([s])); Assert.Equal(F(s, "apa"), F(RisRund(s), "apa"));
    }

    [Fact(DisplayName = "T-0829f2 APA: Punkt nach Einrichtungen, Einzelautor vor mehreren, „o. J.-a/b“, Adresse bei Buch und Beitrag ohne DOI")]
    public void Apa()
    {
        var amt = new S { Id = "1", Title = "Statistik", Authors = "{Statistisches Bundesamt}", Year = "2019", Publisher = "Destatis" };
        Assert.Equal("Statistisches Bundesamt. (2019). Statistik. Destatis.", F(amt, "apa")); Assert.Equal("Statistisches Bundesamt (Hrsg.). (2019). Statistik. Destatis.", F(amt with { Authors = "", Editors = amt.Authors }, "apa")); Assert.StartsWith("Muster, E. (2019).", F(amt with { Authors = "Muster, Erika" }, "apa"));
        S E(string id, string a, string y, string t = "T") => new() { Id = id, Authors = a, Year = y, Title = t, Publisher = "V" };
        Assert.Equal(["4", "2", "1", "3"], CiteKit.Sorted([E("1", "Muster, Erika; Adam, Anna", "2001"), E("2", "Muster, Erika", "2020"), E("3", "Muster, Erika; Beispiel, Max", "1999"), E("4", "Muster, Erika", "o. J.")]).Select(s => s.Id));
        var d = CiteKit.Distinct([E("1", "Muster, Erika", "o. J.", "B"), E("2", "Muster, Erika", "", "A")]); Assert.Equal(["o. J.-b", "o. J.-a"], d.Select(s => s.Year)); Assert.Equal("Muster, E. (o. J.-b). B. V.", F(d[0], "apa")); Assert.DoesNotContain(CiteKit.Missing(d[0], "apa"), m => m.Contains("Jahr"));
        foreach (var k in new[] { "buch", "beitrag" }) foreach (var st in new[] { "apa", "harvard", "din" })
        {
            var s = amt with { Kind = k, Journal = k == "beitrag" ? "Band" : "", Url = "https://example.org/b", Accessed = "2026-11-03" }; Assert.Contains("https://example.org/b", F(s, st)); Assert.DoesNotContain("https://example.org/b", F(s with { Doi = "10.1234/x" }, st));
        }
    }
}
