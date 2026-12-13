using System.Diagnostics;
using System.Text;
using Trendo.Core.Kreativ;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829f: fachliche Regeln für „Recherche mit Quellen“ (Herausgeber, Sammelband, Rundlauf, Grenzen, Herkunft) und „Bilder mit KI“ (Nachweis, Fortschritt, Startwert).</summary>
public class T0829fQuellenBilderTests
{
    static readonly CiteKit.Source Band = new() { Id = "b", Kind = "buch", Editors = "Muster, Erika; Beispiel, Max", Title = "Gärten im Wandel", Year = "2024", Publisher = "Grünverlag", Place = "Musterstadt" };
    static readonly CiteKit.Source Kapitel = new() { Id = "k", Kind = "beitrag", Authors = "Muster, Erika", Editors = "Beispiel, Max", Title = "Wasser im Beet", Journal = "Gärten im Wandel", Year = "2024", Edition = "2", Pages = "12–34", Publisher = "Grünverlag", Place = "Musterstadt" };

    static string F(CiteKit.Source s, string style) => CiteKit.Plain(CiteKit.Format(s, style));

    // ---------- Zitieren ----------

    [Fact(DisplayName = "Buch nur mit Herausgebern: in allen drei Stilen als „Hrsg.“ ausgewiesen, auch im Beleg")]
    public void Herausgeber()
    {
        Assert.Equal("Muster, E., & Beispiel, M. (Hrsg.). (2024). Gärten im Wandel. Grünverlag.", F(Band, "apa"));
        Assert.Equal("Muster, E. und Beispiel, M. (Hrsg.) (2024) Gärten im Wandel. Musterstadt: Grünverlag.", F(Band, "harvard"));
        Assert.StartsWith("MUSTER, Erika und Max BEISPIEL, Hrsg., 2024. Gärten im Wandel.", F(Band, "din"));
        Assert.Equal("(Muster & Beispiel, 2024)", CiteKit.InText(Band, "apa"));
        Assert.DoesNotContain(CiteKit.Missing(Band, "din"), m => m.Contains("Autor"));
    }

    [Fact(DisplayName = "Beitrag im Sammelband: Autor, Herausgeber, Band und Seiten stehen an der richtigen Stelle")]
    public void Sammelband()
    {
        Assert.Equal("Muster, E. (2024). Wasser im Beet. In M. Beispiel (Hrsg.), Gärten im Wandel (2. Aufl., S. 12–34). Grünverlag.", F(Kapitel, "apa"));
        Assert.Equal("Muster, E. (2024) „Wasser im Beet“, in Beispiel, M. (Hrsg.) Gärten im Wandel. 2. Aufl. Musterstadt: Grünverlag, S. 12–34.", F(Kapitel, "harvard"));
        Assert.Equal("MUSTER, Erika, 2024. Wasser im Beet. In: Max BEISPIEL, Hrsg. Gärten im Wandel. 2. Aufl. Musterstadt: Grünverlag, S. 12–34.", F(Kapitel, "din"));
        Assert.Contains("*Gärten im Wandel*", CiteKit.Format(Kapitel, "apa"));
        Assert.Empty(CiteKit.Missing(Kapitel, "din"));
        Assert.Contains("Herausgeber", CiteKit.Missing(Kapitel with { Editors = "" }, "apa"));
    }

    [Fact(DisplayName = "Gekürzte Autorenliste („and others“) ist keine Person namens „others“")]
    public void Und_andere()
    {
        var (s, _) = CiteKit.ParseBibTex("@book{a, author={Muster, Erika and others}, title={T}, year=2024, publisher={V}}");
        Assert.DoesNotContain("thers", s[0].Authors);
        Assert.Contains("et al.", F(s[0], "apa")); Assert.Equal("(Muster et al., 2024)", CiteKit.InText(s[0], "apa"));
        Assert.Contains("Muster, Erika and others", CiteKit.BibTex(s));
        Assert.DoesNotContain("ET AL", F(s[0], "din"));
    }

    [Fact(DisplayName = "Sternchen im Titel bleibt ein Sternchen und wird nicht kursiv geschaltet")]
    public void Sternchen()
    {
        var s = Band with { Title = "Autor*innen im Garten" };
        Assert.Contains("Autor*innen im Garten", F(s, "apa"));
        var spans = CiteKit.Spans(CiteKit.Format(s, "apa"));
        Assert.Contains(spans, x => x.Italic && x.Text == "Autor*innen im Garten"); Assert.Contains(spans, x => !x.Italic && x.Text.Contains("Grünverlag"));
    }

    [Fact(DisplayName = "Gleiche Person, gleiches Jahr: 2024a und 2024b – gespeicherte Angaben bleiben unverändert")]
    public void Jahr_mit_Buchstaben()
    {
        var a = new CiteKit.Source { Id = "1", Kind = "buch", Authors = "Muster, Erika", Title = "Zwiebeln", Year = "2024" }; var b = a with { Id = "2", Title = "Anbau" }; var c = a with { Id = "3", Authors = "Beispiel, Max" };
        var d = CiteKit.Distinct([a, b, c]);
        Assert.Equal(["2024b", "2024a", "2024"], d.Select(x => x.Year)); Assert.Equal("2024", a.Year);
        Assert.Equal("(Muster, 2024a)", CiteKit.InText(d[1], "apa"));
    }

    // ---------- Rundlauf ----------

    static object Key(CiteKit.Source s) => (s.Kind, s.Authors, s.Editors, s.Title, s.Year, s.Publisher, s.Place, s.Edition, s.Journal, s.Volume, s.Issue, s.Pages, s.Url, s.Doi, s.Accessed, s.Tags, s.Notes, s.Origin);

    public static TheoryData<string> Schwierig => ["Äpfel, Öl & Übermaß – 100 % größer", "Pfad C:\\Garten\\Neu {Entwurf}", "a_b#c$d ~ e^2", "Striche -- und --- hier", "Œuvre, Čapek, Łódź, naïve, Ærø", "„Zitat“ und “Quote”", "Autor*innen"];

    [Theory(DisplayName = "BibTeX und RIS: schwierige Zeichen kommen im Rundlauf unverändert zurück"), MemberData(nameof(Schwierig))]
    public void Rundlauf(string title)
    {
        CiteKit.Source[] src =
        [
            Kapitel with { Title = title, Tags = "Garten\nWasser & Boden", Notes = title + "\nZweite Zeile", Origin = "Crossref · geholt am 01.02.2026" },
            new() { Id = "w", Kind = "webseite", Authors = "{Amt für Grün, Abteilung 3}", Title = title, Year = "2025", Url = "https://example.org/a_b?x=1&y=%20#z", Accessed = "2026-11-03" },
            Band with { Title = title, Doi = "10.1234/ab_c(2024)1" },
        ];
        foreach (var back in new[] { CiteKit.ParseBibTex(CiteKit.BibTex(src)), CiteKit.ParseRis(CiteKit.Ris(src)) })
        { Assert.Empty(back.Item2); Assert.Equal(src.Select(Key), back.Item1.Select(Key)); }
    }

    [Fact(DisplayName = "BibTeX-Umlaute in allen üblichen Schreibweisen, Namenszusatz und „Jr.“")]
    public void Bibtex_Schreibweisen()
    {
        var (s, _) = CiteKit.ParseBibTex("@book{a, author={M{\\\"u}ller, J{\\\"{o}}rg and Gro\\ss{}, \\'Eva and {van Dyke}, Jan and King, Jr., Martin}, title=\"Stra{\\ss}e \\& Gr\\\"un\", year={2020}, publisher={\\O stfold}}");
        Assert.Equal("Müller, Jörg; Groß, Éva; van Dyke, Jan; King Jr., Martin", s[0].Authors); Assert.Equal("Straße & Grün", s[0].Title);
    }

    [Fact(DisplayName = "RIS: Herausgeber, Schlagwörter, Notizen und Zusammenfassung landen im richtigen Feld")]
    public void Ris_Felder()
    {
        var (s, _) = CiteKit.ParseRis("TY  - CHAP\r\nAU  - Muster, Erika\r\nA2  - Beispiel, Max\r\nTI  - Wasser\r\nT2  - Band\r\nPY  - 2024///\r\nKW  - Garten\r\nKW  - Boden\r\nN1  - Wichtig\r\nAB  - Kurz\r\ngesagt\r\nER  - \r\n");
        var x = Assert.Single(s);
        Assert.Equal(("beitrag", "Muster, Erika", "Beispiel, Max", "Band", "Garten\nBoden", "Wichtig\nZusammenfassung: Kurz gesagt"), (x.Kind, x.Authors, x.Editors, x.Journal, x.Tags, x.Notes));
    }

    [Fact(DisplayName = "Crossref: Herausgeber getrennt, Anmeldedatum ist kein Erscheinungsjahr, kaputte Werte werfen nicht")]
    public void Crossref_genau()
    {
        var s = Cr("""{"message":{"type":"book-chapter","title":["Wasser"],"container-title":["Band"],"editor":[{"family":"Beispiel","given":"Max"}],"author":[{"family":"Muster","given":"Erika"},5],"created":{"date-parts":[[2021]]},"DOI":"10.1/x"}}""");
        Assert.Equal(("beitrag", "Muster, Erika", "Beispiel, Max", "Band", ""), (s.Kind, s.Authors, s.Editors, s.Journal, s.Year));
        Assert.Contains("Jahr", CiteKit.Missing(s, "apa"));
        Assert.Equal("", Cr("""{"message":{"type":"book","title":["T"],"issued":{"date-parts":[[99999999999]]},"published":7}}""").Year);
    }

    static CiteKit.Source Cr(string json) => CiteKit.FromCrossref(Encoding.UTF8.GetBytes(json), CiteKit.CrossrefUrl("10.1234/x"), new DateTimeOffset(2026, 2, 1, 10, 0, 0, TimeSpan.Zero), "q1");

    // ---------- Grenzen ----------

    [Fact(DisplayName = "Feindliche Dateien: verschachtelte Kürzel, kaputte Einträge und endlose Folgezeilen werden schnell und ohne Absturz beendet")]
    public void Grenzen()
    {
        var sw = Stopwatch.StartNew();
        var bomb = new StringBuilder("@string{a0=\"" + new string('x', 1000) + "\"}\n"); for (var i = 1; i < 60; i++) bomb.Append($"@string{{a{i}=a{i - 1} # a{i - 1}}}\n");
        Assert.NotEmpty(CiteKit.ParseBibTex(bomb + "@book{z, title=a59}").Warnings);
        CiteKit.ParseBibTex(string.Concat(Enumerable.Repeat("@book{x ", 200_000)));
        CiteKit.ParseBibTex("@book{x, title=" + new string('{', 400_000));
        var (s, _) = CiteKit.ParseRis("TY  - BOOK\nTI  - T\n" + string.Concat(Enumerable.Repeat("noch eine Zeile\n", 250_000)) + "ER  - \n");
        Assert.True(Assert.Single(s).Title.Length <= CiteKit.MaxRisValue);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(40), sw.Elapsed.ToString());
    }

    [Fact(DisplayName = "Doppelte: auch tausende gleiche Titel schnell; verschiedene Jahre bleiben getrennt")]
    public void Doppelte()
    {
        var many = Enumerable.Range(0, 20_000).Select(i => new CiteKit.Source { Id = "i" + i, Title = "Gleich", Year = (2000 + i % 2).ToString() }).ToList(); var sw = Stopwatch.StartNew();
        Assert.Equal(2, CiteKit.Duplicates(many).Count); Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), sw.Elapsed.ToString());
    }

    [Fact(DisplayName = "Zusammenführen füllt nur Lücken, verliert nichts und lässt eine KI-Angabe nie gewinnen")]
    public void Zusammenfuehren()
    {
        var a = new CiteKit.Source { Id = "1", Kind = "buch", Title = "T", Year = "2024", Notes = "Eins", Tags = "A", Files = @"C:\x.pdf" };
        var ki = new CiteKit.Source { Id = "2", Kind = "buch", Title = "Falsch", Year = "1999", Authors = "Erfunden, Eva", Publisher = "V", Place = "O", Notes = "Zwei", Tags = "a\nB", Origin = "KI · Vorschlag" };
        var m = CiteKit.Merge([ki, a]);
        Assert.Equal(("1", "T", "2024", "A\nB", @"C:\x.pdf"), (m.Id, m.Title, m.Year, m.Tags, m.Files));
        Assert.StartsWith("Eins\n\nZwei", m.Notes); Assert.Contains("Titel: Falsch", m.Notes); Assert.Contains("Jahr: 1999", m.Notes); // T-0829f2: nicht Übernommenes geht nicht verloren
        Assert.Equal("Erfunden, Eva", m.Authors); Assert.True(CiteKit.FromKi(m), "Lücken aus KI-Angaben müssen erkennbar bleiben");
    }

    [Theory(DisplayName = "Windows-Netzpfade in jeder Schreibweise werden abgelehnt"), InlineData(@"\\rechner\a\b.bib"), InlineData("//rechner/a/b.bib"), InlineData(@"/\rechner\a\b.bib"), InlineData(@"\/rechner\a\b.bib"), InlineData(@"\??\UNC\rechner\a\b.bib"), InlineData(@"\\?\UNC\rechner\a"), InlineData("a.bib"), InlineData("")]
    public void Netzpfade(string p) { Assert.False(KreativSafe.LocalPath(p)); Assert.False(KreativSafe.LocalFile(p, 1000)); Assert.Throws<InvalidOperationException>(() => CiteKit.ReadText(p)); }

    [Fact(DisplayName = "Textdateien: UTF-8, UTF-8 mit Kennung, UTF-16 und Windows-1252 werden richtig gelesen")]
    public void Zeichensatz()
    {
        byte[] win = [0x47, 0xE4, 0x72, 0x74, 0x65, 0x6E, 0x20, 0x80]; // Gärten €
        Assert.Equal("Gärten €", CiteKit.Decode(win)); Assert.Equal("Gärten €", CiteKit.Decode(Encoding.UTF8.GetBytes("Gärten €")));
        Assert.Equal("Gärten €", CiteKit.Decode([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("Gärten €")])); Assert.Equal("Gärten €", CiteKit.Decode([.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Gärten €")]));
    }

    // ---------- Suchen, Sortieren, Herkunft ----------

    [Fact(DisplayName = "Suche findet alle Wörter in jedem Feld ohne Rücksicht auf Umlaute; Sortieren stellt Leeres ans Ende")]
    public void Suche_und_Sortierung()
    {
        CiteKit.Source[] all = [Band, Kapitel with { Notes = "Öko" }, new() { Id = "leer", Title = "" }];
        Assert.Equal("k", Assert.Single(CiteKit.Search(all, "oko wasser")).Id); Assert.Equal(3, CiteKit.Search(all, " ").Count); Assert.Empty(CiteKit.Search(all, "gibtesnicht"));
        foreach (var down in new[] { false, true }) Assert.Equal("leer", CiteKit.Sort(all, "titel", down)[^1].Id);
        Assert.Equal("b", CiteKit.Sort(all, "titel", false)[0].Id); Assert.Equal("k", CiteKit.Sort(all, "titel", true)[0].Id);
    }

    [Fact(DisplayName = "KI-Regel: ungekennzeichnete Quellen und Zitate werden abgelehnt, gekennzeichnete und eigene Abrufe angenommen")]
    public void Ki_Regel()
    {
        HashSet<string> none = []; CiteKit.Source neu = new() { Id = "n", Title = "Neu", Authors = "X, Y" };
        Assert.NotNull(CiteKit.KiProblem([Band], [], [Band, neu], [], none));
        Assert.Null(CiteKit.KiProblem([Band], [], [Band, neu with { Origin = "KI · Vorschlag" }], [], none));
        Assert.Null(CiteKit.KiProblem([Band], [], [Band, neu], [], new HashSet<string> { CiteKit.OwnKey(neu) }));
        Assert.NotNull(CiteKit.KiProblem([Band], [], [Band, neu with { Title = "Nachträglich geändert" }], [], new HashSet<string> { CiteKit.OwnKey(neu) })); // die Freigabe gilt nur für den geholten Inhalt
        Assert.NotNull(CiteKit.KiProblem([Band], [], [Band with { Year = "1999" }], [], none)); Assert.Null(CiteKit.KiProblem([Band], [], [Band with { Tags = "Garten" }], [], none));
        Assert.NotNull(CiteKit.KiProblem([Band], [], [Band with { Files = @"C:\geheim.txt" }], [], none));
        Assert.NotNull(CiteKit.KiProblem([Band], [], [Band], [new CiteKit.Quote("q", "b", "Erfunden", "1", "")], none));
        Assert.Null(CiteKit.KiProblem([Band], [], [Band], [new CiteKit.Quote("q", "b", "Text", "1", "KI – ungeprüft")], none));
        Assert.Null(CiteKit.KiProblem([Band, neu], [], [Band], [], none));
        // die KI darf sich nicht selbst als geprüft ausgeben
        Assert.NotNull(CiteKit.KiProblem([Band], [], [Band, neu with { Origin = "KI · von dir geprüft am 01.01.2026" }], [], none));
    }

    [Fact(DisplayName = "KI-Regel: Herkunft lässt sich nicht fälschen, Notizen der Person bleiben, Zusätze der KI sind gekennzeichnet")]
    public void Ki_Regel_Herkunft_und_Notizen()
    {
        HashSet<string> none = []; CiteKit.Source neu = new() { Id = "n", Title = "Neu", Authors = "X, Y" }, netz = Band with { Origin = "Crossref · api.crossref.org", Notes = "Meine Notiz" };
        string? Neu(string origin, string notes = "") => CiteKit.KiProblem([netz], [], [netz, neu with { Origin = origin, Notes = notes }], [], none);
        string? Anders(string origin, string? notes = null) => CiteKit.KiProblem([netz], [], [netz with { Year = "1999", Origin = origin, Notes = notes ?? netz.Notes }], [], none);
        Assert.Null(Neu("KI")); Assert.Null(Neu("KI · Vorschlag", "KI: aus dem Gespräch")); Assert.Null(Anders(netz.Origin + " + KI · Jahr ergänzt")); Assert.NotNull(Anders("KI · neu angelegt")); /* T-0829f6: eine vorhandene Herkunft bleibt stehen */
        foreach (var falsch in new[] { "", "Crossref · abgerufen + KI", "KI + Crossref · abgerufen", "Datei „x.bib“ · eingelesen + KI", "KI · von dir geprüft am 01.01.2026 + KI", "KIosk", "KI · danach von Hand geändert" }) { Assert.NotNull(Neu(falsch)); Assert.NotNull(Anders(falsch)); }
        Assert.NotNull(Anders(netz.Origin)); Assert.NotNull(Neu("KI", "Steht so im Buch"));
        string? Notiz(string n) => CiteKit.KiProblem([netz], [], [netz with { Notes = n }], [], none);
        Assert.Null(Notiz("Meine Notiz\n\nKI: S. 4 passt vielleicht")); foreach (var falsch in new[] { "", "KI: ersetzt", "Meine Notiz geändert", "Meine Notiz\nSeite 4 belegt das.", "Meine Notiz KIosk" }) Assert.NotNull(Notiz(falsch));
        var leer = Band with { Notes = "" }; Assert.Null(CiteKit.KiProblem([leer], [], [leer with { Notes = "KI: Hinweis" }], [], none)); Assert.NotNull(CiteKit.KiProblem([leer], [], [leer with { Notes = "Hinweis" }], [], none));
        // nur anhängen: unter einer Notiz der KI kann längst etwas von der Person stehen
        Assert.NotNull(CiteKit.KiProblem([leer with { Notes = "KI: alt" }], [], [leer with { Notes = "KI: neu" }], [], none));
    }

    [Fact(DisplayName = "„Geprüft“ hebt die Warnung auf, der Ursprung bleibt lesbar")]
    public void Geprueft()
    {
        var o = CiteKit.Checked("KI · Vorschlag", new DateTime(2026, 2, 1)); Assert.StartsWith("KI · von dir geprüft am 01.02.2026", o); Assert.False(CiteKit.FromKi(new() { Origin = o })); Assert.Equal(o, CiteKit.Checked(o, DateTime.Today));
        Assert.Equal("", CiteKit.Edited("")); Assert.Equal(CiteKit.Edited("Crossref"), CiteKit.Edited(CiteKit.Edited("Crossref")));
    }

    // ---------- Bilder mit KI ----------

    [Fact(DisplayName = "Fortschritt: nur Malschritte zählen, nicht Laden, Entpacken oder Balken davor und danach")]
    public void Fortschritt()
    {
        var p = new ImageAiKit.Progress(); Assert.Null(p.Share);
        Assert.False(p.Feed("  |####  |  18/149 - 537.32MB/s")); Assert.False(p.Feed("  |==>  | 1/9 -   1.30it/s")); Assert.Equal(ImageAiKit.Progress.Phase.Laden, p.Now);
        Assert.True(p.Feed("[I] generating image: 1/1 - seed 42 --- image.cpp:920")); Assert.False(p.Feed("  |#######  |  18/149 - 537.32MB/s")); Assert.Null(p.Share);
        Assert.True(p.Feed("  |====>   | 1/4 -   8.68s/it - ETA 00:26")); Assert.Equal(0.25, p.Share); Assert.Equal("Schritt 1 von 4", p.Text);
        Assert.True(p.Feed("  |======> | 2/4 -   1.34it/s - ETA 00:09")); Assert.False(p.Feed("  |======> | 2/4 -   1.34it/s - ETA 00:09"));
        Assert.False(p.Feed("  | | 9/4 - 1.0it/s")); Assert.False(p.Feed("  | | 0/0 - 1.0it/s"));
        Assert.True(p.Feed("[I] sampling completed, taking 11.11s")); Assert.False(p.Feed("  |==>  | 1/9 -   1.30it/s")); Assert.Equal("Das Bild wird fertiggestellt", p.Text);
    }

    [Fact(DisplayName = "Startwert: gleichmäßig über den ganzen Bereich verteilt")]
    public void Startwert()
    {
        const int n = 40_000; var buckets = new int[16]; for (var i = 0; i < n; i++) { var s = ImageAiKit.RollSeed(); Assert.InRange(s, 0, int.MaxValue - 1); buckets[(int)(s / (double)int.MaxValue * 16)]++; }
        var chi = buckets.Sum(b => Math.Pow(b - n / 16.0, 2) / (n / 16.0)); Assert.True(chi < 45, $"Chi-Quadrat {chi:0.0}"); // 15 Freiheitsgrade: p < 0,0001
    }

    [Fact(DisplayName = "Nachweis: Einstellungen kommen zurück; alte, kaputte und übergroße Nachweise stören nicht")]
    public void Nachweis()
    {
        var dir = Directory.CreateTempSubdirectory("t0829f").FullName;
        try
        {
            var png = Path.Combine(dir, "a.png"); File.WriteAllBytes(png, [1, 2, 3]); Assert.Null(ImageAiKit.ReadProvenance(png));
            ImageAiKit.WriteProvenance(png, new ImageAiKit.Provenance("Trendo", "Modell", "Ein Garten", "foto", "Text", 7, 1024, 768, DateTime.UtcNow, "") with { BasedOn = "vorher.png" });
            var p = ImageAiKit.ReadProvenance(png); Assert.Equal(("Ein Garten", "Text", 7L, "vorher.png"), (p!.Prompt, p.Negative, (long)p.Seed, p.BasedOn));
            foreach (var bad in new[] { "{", "null", "[]", "{\"Prompt\":null}", new string('[', 100_000), new string(' ', 300_000) }) { File.WriteAllText(png + ".json", bad); Assert.Null(ImageAiKit.ReadProvenance(png)); }
            File.WriteAllText(png + ".json", "{\"Prompt\":\"" + new string('x', 5000) + "\",\"Style\":\"gibtesnicht\"}"); p = ImageAiKit.ReadProvenance(png); Assert.Equal(5000, p!.Prompt.Length); Assert.Contains(ImageAiKit.Styles, s => s.Id == p.Style || p.Style == "ohne");
            Assert.Null(ImageAiKit.PngSize(png));
            byte[] head = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, .. "IHDR"u8, 0, 0, 4, 0, 0, 0, 3, 0]; File.WriteAllBytes(png, head); Assert.Equal((1024, 768), ImageAiKit.PngSize(png));
            head[16] = 0x7F; File.WriteAllBytes(png, head); Assert.Null(ImageAiKit.PngSize(png));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "Weiterarbeiten: nur mit FLUX.2, Ausgangsbild und Verfahren stehen in den Argumenten")]
    public void Weiterarbeiten()
    {
        Assert.Contains(KiLibrary.Models, m => m.Image is not null && ImageAiKit.CanEdit(m)); Assert.All(KiLibrary.Models.Where(m => m.Image?.Layout == KiImageLayout.SingleFile), m => Assert.False(ImageAiKit.CanEdit(m)));
        Assert.Equal(["-p", "x", "-r", "a.png", "--sampling-method", "euler"], ImageAiKit.WithReference(["-p", "x"], "a.png"));
    }
}
