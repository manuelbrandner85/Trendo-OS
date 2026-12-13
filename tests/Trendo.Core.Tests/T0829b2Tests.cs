using System.Text;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Xunit;
using static Trendo.Core.Kreativ.ModelCompare;
using Ex = Trendo.Core.Kreativ.TextClassifier.Example;

namespace Trendo.Core.Tests;

/// <summary>T-0829b2: Nachbesserung nach der unabhängigen Abnahme – doppelte Beispiele, verdeckte Runden in Dateien, Zeitüberschreitung, Dateien überspringen, CSV hin und zurück.</summary>
public class T0829b2Tests
{
    static string Norm(string s) => string.Join(' ', s.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    /// <summary>Je Kategorie zehn Texte, jeder dreimal in leicht anderer Schreibweise.</summary>
    static List<Ex> Doppelt() => [.. new[] { "Rechnung", "Termin" }.SelectMany(l => Enumerable.Range(0, 10).SelectMany(i => new[] { new Ex($"{l} Wort{i} heute", l), new Ex($" {l}  wort{i} HEUTE ", l), new Ex($"{l} Wort{i}\theute", l) }))];

    [Fact(DisplayName = "T-0829b2 Aufteilung: gleiche Texte stehen nie auf beiden Seiten, weder beim Prüfanteil noch in der Kreuzprüfung")]
    public void Doppelte_auf_einer_seite()
    {
        for (var seed = 1; seed <= 25; seed++)
        {
            var (tr, te) = TextClassifier.Split(Doppelt(), 0.2, seed); Assert.Equal(60, tr.Count + te.Count);
            Assert.Empty(tr.Select(e => Norm(e.Text)).Intersect(te.Select(e => Norm(e.Text)))); Assert.InRange(te.Count, 6, 12);
            var ex = Doppelt(); var fold = ClassifierTraining.Assign(ex, 5, seed);
            Assert.All(ex.Select((e, i) => (K: Norm(e.Text), F: fold[i])).GroupBy(x => x.K), g => Assert.Single(g.Select(x => x.F).Distinct()));
            Assert.All(Enumerable.Range(0, 5), f => Assert.Equal(12, fold.Count(x => x == f)));
        }
    }

    [Fact(DisplayName = "T-0829b2 Aufteilung: derselbe Text in zwei Kategorien lernt immer mit und wird nie geprüft; es gibt eine Warnung mit Anzahl")]
    public void Widerspruch()
    {
        List<Ex> ex = [.. Enumerable.Range(0, 10).SelectMany(i => new[] { new Ex($"gleich Nummer{i}", "A"), new Ex($"Gleich  nummer{i}", "B"), new Ex($"nur alpha{i}", "A"), new Ex($"nur beta{i}", "B") })];
        for (var seed = 1; seed <= 25; seed++)
        {
            var (tr, te) = TextClassifier.Split(ex, 0.2, seed); Assert.NotEmpty(te); Assert.DoesNotContain(te, e => e.Text.StartsWith("gleich", StringComparison.OrdinalIgnoreCase));
            var fold = ClassifierTraining.Assign(ex, 5, seed); for (var i = 0; i < ex.Count; i++) Assert.Equal(ex[i].Text.StartsWith("gleich", StringComparison.OrdinalIgnoreCase), fold[i] == -1);
        }
        Assert.Contains(TextClassifier.Warnings(ex), w => w.Contains("10 Texte") && w.Contains("mehreren Kategorien"));
        Assert.Contains(TextClassifier.Warnings(Doppelt()), w => w.Contains("40 doppelte"));
        Assert.DoesNotContain(TextClassifier.Warnings([.. ex.Where(e => e.Text.StartsWith("nur"))]), w => w.Contains("doppelt") || w.Contains("mehreren Kategorien"));
    }

    [Fact(DisplayName = "T-0829b2 Aufteilung: ohne Doppelte bleibt sie genau wie bisher (alte Prüfungen gelten weiter)")]
    public void Ohne_doppelte_wie_bisher()
    {
        static int Hash(string s) { unchecked { var h = (int)2166136261; foreach (var c in s) h = (h ^ c) * 16777619; return h; } }
        List<Ex> ex = [.. Enumerable.Range(0, 37).Select(i => new Ex($"Satz mit wort{i}", i % 3 == 0 ? "X" : i % 3 == 1 ? "Y" : "Z")), new("einzeln", "Q")];
        foreach (var (share, seed) in new[] { (0.2, 42), (0.5, 7), (0.0, 1), (0.05, 99) })
        {
            List<Ex> tr = [], te = []; // so rechnete es bisher
            foreach (var g in ex.GroupBy(e => e.Label).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var items = g.ToList(); var order = Shuffle(items.Count, unchecked(seed + Hash(g.Key))); var n = share == 0 || items.Count < 2 ? 0 : Math.Clamp((int)Math.Round(items.Count * share), 1, items.Count - 1);
                for (var i = 0; i < order.Count; i++) (i < n ? te : tr).Add(items[order[i]]);
            }
            var jetzt = TextClassifier.Split(ex, share, seed); Assert.Equal(tr, jetzt.Train); Assert.Equal(te, jetzt.Test);
        }
        int[] alt = [.. Enumerable.Repeat(-1, ex.Count)]; var start = 0;
        foreach (var g in ex.Select((e, i) => (e.Label, i)).GroupBy(x => x.Label).OrderBy(g => g.Key, StringComparer.Ordinal)) { var idx = g.Select(x => x.i).ToList(); if (idx.Count < 2) continue; foreach (var p in Shuffle(idx.Count, 42)) alt[idx[p]] = start++ % 5; }
        Assert.Equal(alt, ClassifierTraining.Assign(ex, 5, 42));
    }

    static Round Runde(string frage, bool auf, double a, double b) => new(frage, [new("Flottes Modell", "eins zwei drei", a, true), new("Zähes Modell", "vier fünf sechs", b, true)], [1, 0], [0, 0], auf);

    [Fact(DisplayName = "T-0829b2 Bericht und Rohdaten: verdeckte Runden nennen weder Dauer noch Tempo noch Fehlertext; Tabelle und Rangliste rechnen sie nicht ein")]
    public void Verdeckt_verraet_nichts()
    {
        var offen = Runde("Auf?", true, 1, 9); var zu = Runde("Zu?", false, 2.5, 77.7);
        var ausfall = zu with { Question = "Ausfall?", Answers = [zu.Answers[0], new("Zähes Modell", "Es hat ein anderes Modell geantwortet (geheim:7b).", 0, false)] };
        var md = Markdown([offen, zu, ausfall], "Test"); var teil = md[md.IndexOf("## Frage 2", StringComparison.Ordinal)..];
        Assert.DoesNotContain("77,7", md); Assert.DoesNotContain("2,5 s", md); Assert.DoesNotContain("Wörter/s", teil); Assert.DoesNotContain(" s ·", teil); Assert.DoesNotContain("geheim", md);
        Assert.Contains("| Zähes Modell | 0 | 0,0 | 0 | 9,0 s |", md); Assert.Contains("9,0 s · 3 Wörter", md[..md.IndexOf("## Frage 2", StringComparison.Ordinal)]); // Aufgedecktes bleibt vollständig
        var csv = Csv([offen, zu, ausfall]); Assert.DoesNotContain("77.7", csv); Assert.DoesNotContain("2.50", csv); Assert.Contains("9.00", csv);
        Assert.All(ModelArena.Ranking([offen with { Vote = 0 }, zu]), r => Assert.Contains(r.AvgSeconds, new[] { 1.0, 9.0 }));
    }

    [Fact(DisplayName = "T-0829b2 Rohdaten: die Stimme steht bei jeder Antwort, verdeckte Runden haben keine")]
    public void Stimme_in_rohdaten()
    {
        var csv = Csv([Runde("S?", true, 1, 2) with { Vote = 1 }, Runde("G?", true, 1, 2) with { Vote = VoteTie, Open = true }, Runde("B?", true, 1, 2) with { Vote = VoteBad }, Runde("N?", false, 1, 2)]).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.EndsWith(";aufgedeckt;stimme;art", csv[0]); var i = Array.IndexOf(csv[0].Split(';'), "stimme");
        Assert.Equal(["besser", "schlechter", "gleich gut", "gleich gut", "schlecht", "schlecht", "", ""], csv.Skip(1).Select(l => l.Split(';')[i])); Assert.Equal(["blind", "offen"], new[] { csv[1], csv[3] }.Select(l => l.Split(';')[i + 1]));
    }

    [Fact(DisplayName = "T-0829b2 Gespräch: eine früher falsch abgelegte Nachfrage hängt nicht am fremden Gespräch davor")]
    public void Falsch_abgelegte_nachfrage()
    {
        static Round R(string q, string a, string b, bool follow = false) => new(q, [new(a, "x", 1, true), new(b, "y", 1, true)], [1, 0], [0, 0], false) { Follow = follow };
        Round[] rs = [R("eins", "X", "Y"), R("zwei", "P", "Q"), R("Nachfrage zu eins", "X", "Y", true), R("noch eine", "X", "Y", true)];
        Assert.Equal(2, ModelArena.Start(rs, 2)); Assert.Equal(1, ModelArena.End(rs, 1)); Assert.Equal((2, 3), (ModelArena.Start(rs, 3), ModelArena.End(rs, 2)));
        Assert.Equal(1, ModelArena.Start([rs[0], rs[0] with { Order = [0, 1], Follow = true }], 1)); // andere Reihenfolge = anderes Gespräch
    }

    [Fact(DisplayName = "T-0829b2 Fragenreihe: Zeitüberschreitung einer Quelle ist eine Fehlerzeile, kein Abbruch; die übrigen Fragen laufen weiter")]
    public async Task Zeitueberschreitung()
    {
        var (r, stop) = await ModelBatch.RunAsync(["a", "b"], ["q|x", "q|y"], (q, s, _) => q == "a" && s == "q|x" ? throw new TaskCanceledException("timeout") : Task.FromResult((true, "gut", 1.0)));
        Assert.False(stop); Assert.Equal(4, r.Count); Assert.False(r[0].Ok); Assert.Contains("Zeitüberschreitung", r[0].Error); Assert.Equal(3, r.Count(x => x.Ok));
    }

    [Fact(DisplayName = "T-0829b2 Beispiel-CSV: entschärfte Formeln kommen beim Einlesen unverändert zurück, gewöhnlicher Text mit Hochkomma bleibt")]
    public void Csv_zurueck()
    {
        var ex = TextClassifier.FromCsv("text;kategorie\n\"'=1+1\";\"'@A\"\n\"'-3 Grad\";A\n\"-5\";A\n\"'s ist kalt\";A\n\"''=schon mit Hochkomma\";A\n");
        Assert.Equal(["=1+1", "-3 Grad", "-5", "'s ist kalt", "'=schon mit Hochkomma"], ex.Select(e => e.Text)); Assert.Equal("@A", ex[0].Label);
    }

    [Fact(DisplayName = "T-0829b2 Beispiel-CSV: Export und Einlesen ergeben genau dieselben Texte")]
    public void Csv_rundlauf()
    {
        string[] t = ["=SUMME(A1)", "'=schon entschärft", "''@zwei", "-5", "'-5", "+49 30 123", "@name", "'s", "'", "a;b \"c\"\nzwei", "normal"];
        var csv = "text;kategorie\n" + string.Concat(t.Select(x => KreativSafe.CsvRoundTrip(x) + ";K\n"));
        Assert.Equal(t, TextClassifier.FromCsv(csv).Select(e => e.Text));
        Assert.All(Trendo.Core.Sys.Csv.Parse(csv).Skip(1), r => Assert.True(r[0] == "-5" || !"=+-@\t".Contains(r[0][0]), r[0]));
    }

    [Fact(DisplayName = "T-0829b2 Einlesen: Doppelte fallen weg und werden gezählt, derselbe Text in anderer Kategorie bleibt und wird gemeldet")]
    public void Einlesen_ohne_doppelte()
    {
        var m = TrainingClasses.Merge([new("Rechnung zahlen", "R"), new("offen", "")], [new("Rechnung zahlen ", "R"), new("Rechnung zahlen", "T"), new("neu", "R"), new("neu", "R"), new("offen", "R")]);
        Assert.Equal([new Ex("Rechnung zahlen", "T"), new Ex("neu", "R"), new Ex("offen", "R")], m.New); Assert.Equal((2, 1), (m.Doubles, m.Mixed));
        Assert.NotEqual(TextClassifier.Key("!!!"), TextClassifier.Key("???")); Assert.Equal(TextClassifier.Key("Ma\u0308rz"), TextClassifier.Key("märz")); _ = TextClassifier.Key("halb \ud83d");
    }

    [Fact(DisplayName = "T-0829b2 Einlesen: Texte, die sich nur in Zeichen oder Schreibweise unterscheiden, bleiben alle erhalten; beim Prüfen stehen sie trotzdem auf einer Seite")]
    public void Einlesen_behaelt_aehnliche()
    {
        Ex[] neu = [new("C++ lernen", "K"), new("C# lernen", "K"), new("Preis -5", "K"), new("Preis +5", "K"), new("Ja!", "K"), new("ja", "K")];
        var m = TrainingClasses.Merge([], neu); Assert.Equal(neu, m.New); Assert.Equal((0, 0), (m.Doubles, m.Mixed));
        Assert.Equal((6, 0), (TrainingClasses.Merge(neu, neu).Doubles, TrainingClasses.Merge(neu, neu).New.Count)); Assert.Equal(1, TrainingClasses.Merge([], [new("C++ lernen", "A"), new("C++ lernen", "B"), new("C# lernen", "B")]).Mixed);
        Assert.Equal(TextClassifier.Key("C++ lernen"), TextClassifier.Key("C# lernen"));
    }

    [Fact(DisplayName = "T-0829b2 Beispiel-CSV aus einem anderen Programm: ein Hochkomma vor „=“ gehört zum Text und bleibt")]
    public void Fremde_csv_behaelt_hochkomma()
    {
        Assert.Equal(["'=1+1", "x"], TextClassifier.FromCsv("'=1+1;A\nx;A\n").Select(e => e.Text));
        Assert.Equal(["'=1+1", "=2"], TextClassifier.FromCsv("text;kategorie\n'=1+1;A\n=2;A\n").Select(e => e.Text)); // unentschärfte Formel: kein Export von Trendo
        var d = Directory.CreateTempSubdirectory("trendo-b2-").FullName;
        try { var f = Path.Combine(d, "f.csv"); File.WriteAllText(f, "'=1+1\nx\n"); Assert.Equal(["'=1+1", "x"], TrainingFiles.ForClass("A", [f]).Examples.Select(e => e.Text)); }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0829b2 Blind: jede Reihenfolge kommt etwa gleich oft vor und hängt nicht von der vorigen Frage ab")]
    public void Zufall()
    {
        foreach (var (n, perms) in new[] { (2, 2), (3, 6) })
        {
            const int N = 12000; var z = Enumerable.Range(0, N).Select(_ => string.Concat(ModelCompare.RandomOrder(n))).ToList();
            double soll = (double)N / perms, p = 1.0 / perms, grenze = 6 * Math.Sqrt(N * p * (1 - p)); // sechs Standardabweichungen: zufällig höchstens einmal in hundert Millionen Läufen
            Assert.Equal(perms, z.Distinct().Count()); Assert.All(z.GroupBy(x => x), g => Assert.InRange(g.Count(), soll - grenze, soll + grenze));
            foreach (var abstand in new[] { 1, 2, 11 }) { var gleich = Enumerable.Range(0, N - abstand).Count(i => z[i] == z[i + abstand]); Assert.InRange(gleich, soll - grenze * 1.05 - abstand, soll + grenze * 1.05); }
        }
        Assert.Equal([0], ModelCompare.RandomOrder(1)); Assert.Empty(ModelCompare.RandomOrder(0));
    }

    [Fact(DisplayName = "T-0829b2 Ordner einordnen: Verknüpfungen werden nicht verfolgt, Binäres und Gesperrtes steht mit Grund da")]
    public void Ordner_grenzen()
    {
        var d = Directory.CreateTempSubdirectory("trendo-t0829b2-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(d, "gut.txt"), "Rechnung zahlen"); File.WriteAllBytes(Path.Combine(d, "bild.txt"), [0x89, 0x50, 0, 0, 1, 2, 0, 3, 4]); File.WriteAllText(Path.Combine(d, "zu.txt"), "gesperrt"); File.WriteAllText(Path.Combine(d, "link.txt"), "fremd");
            File.WriteAllBytes(Path.Combine(d, "utf16.txt"), [0xFF, 0xFE, .. Encoding.Unicode.GetBytes("Termin Montag")]);
            Directory.CreateDirectory(Path.Combine(d, "weg")); File.WriteAllText(Path.Combine(d, "weg", "fremd.txt"), "hinter der Verknüpfung"); Directory.CreateDirectory(Path.Combine(d, "unter")); File.WriteAllText(Path.Combine(d, "unter", "tief.txt"), "Termin");
            using var halt = new FileStream(Path.Combine(d, "zu.txt"), FileMode.Open, FileAccess.Read, FileShare.None);
            using var link = Verknuepfung.Testweise(p => Path.GetFileName(p) is "weg" or "link.txt" ? 0xA000000Cu : null);
            var m = TextClassifier.Train([new("Rechnung zahlen", "R"), new("Termin Montag", "T")]); var r = ClassifierBatch.ApplyFolder(m, d);
            var z = r.Rows.ToDictionary(x => x[0], x => (x[1], x[4])); Assert.Equal(["bild.txt", "gut.txt", Path.Combine("unter", "tief.txt"), "utf16.txt", "zu.txt"], z.Keys.Order(StringComparer.OrdinalIgnoreCase));
            Assert.Equal(("R", ""), z["gut.txt"]); Assert.Equal(("T", ""), z["utf16.txt"]); Assert.Equal("", z["bild.txt"].Item1); Assert.Contains("kein Text", z["bild.txt"].Item2); Assert.Contains("gesperrt", z["zu.txt"].Item2); Assert.Equal(2, r.Skipped);
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0829b2 Beispiel-Dateien: jede übersprungene Datei zählt mit Grund; Unterordner werden gelesen, Verknüpfungen nicht; die Zeilengrenze wird genannt")]
    public void Beispieldateien_mit_grund()
    {
        var d = Directory.CreateTempSubdirectory("t0829b2-").FullName; string P(params string[] n) => Path.Combine([d, .. n]);
        try
        {
            Directory.CreateDirectory(P("R", "tief")); Directory.CreateDirectory(P("weg"));
            File.WriteAllText(P("R", "a.txt"), "Rechnung"); File.WriteAllText(P("R", "tief", "b.txt"), "Betrag"); File.WriteAllBytes(P("R", "c.txt"), [1, 0, 2, 0, 0, 3]); File.WriteAllText(P("R", "foto.png"), "x"); File.WriteAllText(P("weg", "x.txt"), "fremd");
            using (var g = File.Create(P("R", "gross.txt"))) g.SetLength(TrainingFiles.MaxBytes + 1);
            using var link = Verknuepfung.Testweise(p => Path.GetFileName(p) == "weg" ? 0xA0000003u : null);
            var o = TrainingFiles.WithLabels([d]); Assert.Equal(["Betrag", "Rechnung"], o.Examples.Select(e => e.Text).Order()); Assert.All(o.Examples, e => Assert.Equal("R", e.Label)); Assert.Equal(1, o.Links);
            Assert.Equal(3, o.Skipped.Values.Sum()); var s = TrainingFiles.Left(o); foreach (var w in new[] { "kein Text", "keine Textdatei", "zu groß", "1 Verknüpfung" }) Assert.Contains(w, s);
            Assert.Equal(1, TrainingFiles.ForClass("R", [P("fehlt.txt")]).Skipped["nicht gefunden"]); Assert.Equal("", TrainingFiles.Left(TrainingFiles.ForClass("R", [P("R", "a.txt")])));
            File.WriteAllLines(P("viel.csv"), Enumerable.Range(0, TrainingFiles.MaxRows + 5).Select(i => $"Text {i};K")); var v = TrainingFiles.WithLabels([P("viel.csv")]); Assert.Equal(TrainingFiles.MaxRows, v.Examples.Count); Assert.Contains("50.000", TrainingFiles.Left(v));
            foreach (var x in new[] { "＝1+1", " =1+1", "'＋x", "-12,00 €", "'s ist kalt" }) Assert.Equal(x, KreativSafe.CsvBack(KreativSafe.CsvRoundTrip(x))); Assert.StartsWith("'", KreativSafe.CsvCell(" =1+1")); Assert.StartsWith("'", KreativSafe.CsvCell("＝1+1"));
            File.WriteAllText(P("formel.csv"), "text;kategorie\n\"'=1+1\";\"'-K\"\n"); Assert.Equal(new Ex("=1+1", "-K"), Assert.Single(TrainingFiles.WithLabels([P("formel.csv")]).Examples)); Assert.Equal("=1+1", Assert.Single(TrainingFiles.ForClass("Z", [P("formel.csv")]).Examples).Text);
            using var halt = new CancellationTokenSource(); halt.Cancel(); Assert.ThrowsAny<OperationCanceledException>(() => TrainingFiles.WithLabels([d], halt.Token));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0829b2 Sicherheit: die Auswahl entscheidet, wer gefragt wird; gleiche Anzeige, fehlende und umbenannte Quellen ergeben keinen Schlüssel; Runden von diesem PC gehen nicht ins Internet")]
    public void Nur_ausgewaehlte_quellen()
    {
        static string Label(string k) => k.Replace("|", " · "); static ModelCompare.Answer A(string s, bool? net) => new(s, "Text " + s, 1, true) { Online = net };
        var r = new ModelCompare.Round("F1", [A("Q · m", false), A("N · x", true)], [1, 0], [0, 0], false);
        Assert.Equal(["Q|m", "N|x"], ModelArena.StillPicked(r, ["Q|m", "N|x"], Label)); Assert.Equal(["Q|m", null], ModelArena.StillPicked(r, ["Q|m", "Neu|x"], Label)); Assert.Equal([null, null], ModelArena.StillPicked(r, [], Label));
        var doppelt = new ModelCompare.Round("F", [A("Q · a · b", null)], [0], [0], false); Assert.Equal([null], ModelArena.StillPicked(doppelt, ["Q|a · b", "Q · a|b"], Label));
        Assert.Single(ModelArena.History([r], 0, "Q · m")); Assert.Empty(ModelArena.History([r], 0, "Q · m", online: true)); Assert.Single(ModelArena.History([r], 0, "N · x", online: true)); Assert.Single(ModelArena.History([doppelt], 0, "Q · a · b", online: true));
    }
}
