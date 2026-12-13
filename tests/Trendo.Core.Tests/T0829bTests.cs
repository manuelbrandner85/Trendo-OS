using Trendo.Core.Kreativ;
using Xunit;
using static Trendo.Core.Kreativ.ModelCompare;
using Ex = Trendo.Core.Kreativ.TextClassifier.Example;

namespace Trendo.Core.Tests;

/// <summary>T-0829b: Trainingslauf (Fortschritt, Abbrechen, Kreuzprüfung, Fehlerliste), Kategorien als Karten, Abstimmung und Rangliste.</summary>
public class T0829bTests
{
    static List<Ex> Sample(int each) => Enumerable.Range(0, each).SelectMany(i => new[] { new Ex($"Rechnung Betrag zahlen Nummer{i}", "Rechnung"), new Ex($"Termin Treffen Montag Uhr{i}", "Termin") }).ToList();

    [Fact(DisplayName = "T-0829b Training: Ergebnis ist dasselbe wie beim bisherigen Weg, Fortschritt steigt bis zum Ende")]
    public void Run_equals_old_way()
    {
        var ex = Sample(20); var steps = new List<ClassifierTraining.Step>();
        var r = ClassifierTraining.Run(ex, new(), steps.Add);
        var (tr, te) = TextClassifier.Split(ex, 0.2, 42);
        Assert.Equal(TextClassifier.Train(tr).ToJson(), r.Model.ToJson());
        Assert.Equal(tr.Count, r.Trained); Assert.Equal(te.Count, r.Evaluation!.Count); Assert.Null(r.Cross);
        Assert.Equal(40, steps[^1].Done); Assert.All(steps, s => Assert.Equal(40, s.Total));
        Assert.Equal(steps.Select(s => s.Done).Order(), steps.Select(s => s.Done));
        Assert.Equal([ClassifierTraining.Phase.Learn, ClassifierTraining.Phase.Check], steps.Select(s => s.Phase).Distinct());
    }

    [Fact(DisplayName = "T-0829b Training: Abbrechen hält mitten im Lauf an")]
    public void Run_cancels()
    {
        using var cts = new CancellationTokenSource(); var last = 0;
        Assert.ThrowsAny<OperationCanceledException>(() => ClassifierTraining.Run(Sample(500), new(), s => { last = s.Done; if (s.Done >= 100) cts.Cancel(); }, cts.Token));
        Assert.InRange(last, 100, 200);
    }

    [Fact(DisplayName = "T-0829b Kreuzprüfung: jedes Beispiel wird genau einmal geprüft, Kategorien gleichmäßig verteilt, Einzelstücke nie")]
    public void Cross_assign()
    {
        var ex = Sample(10); ex.Add(new("Einzelstück", "Selten")); ex.Add(new("ohne", ""));
        var a = ClassifierTraining.Assign(ex, 5, 42);
        Assert.Equal([-1, -1], a.TakeLast(2));
        for (var f = 0; f < 5; f++) { Assert.Equal(4, a.Count(x => x == f)); Assert.Equal(2, ex.Where((e, i) => a[i] == f && e.Label == "Rechnung").Count()); }
        Assert.Equal(a, ClassifierTraining.Assign(ex, 5, 42));
        Assert.NotEqual(a, ClassifierTraining.Assign(ex, 5, 43));
    }

    [Fact(DisplayName = "T-0829b Kreuzprüfung: klare Kategorien ergeben 100 %, vertauschte Beispiele senken den Schnitt; Schritte stimmen")]
    public void Cross_values()
    {
        var steps = new List<ClassifierTraining.Step>();
        var r = ClassifierTraining.Run(Sample(10), new(Folds: 5), steps.Add);
        Assert.Equal(5, r.Cross!.Folds.Count); Assert.Equal(1, r.Cross.Average);
        Assert.Equal(steps[^1].Total, steps[^1].Done); Assert.Equal(20 + 100, steps[^1].Total);
        var noisy = Sample(10).Select((e, i) => i < 4 ? e with { Label = e.Label == "Termin" ? "Rechnung" : "Termin" } : e).ToList();
        var n = ClassifierTraining.Run(noisy, new(Folds: 5)).Cross!;
        Assert.Equal(0.8, n.Average); Assert.True(n.Lowest < n.Highest);
    }

    [Theory(DisplayName = "T-0829b Training: unsinnige Einstellungen werden mit Grund abgelehnt")]
    [InlineData(0.6, 1, 0, "Prüfanteil")]
    [InlineData(0.2, 0, 0, "Glättung")]
    [InlineData(0.2, 1, 1, "Kreuzprüfung")]
    [InlineData(0.2, 1, 11, "Kreuzprüfung")]
    public void Bad_settings(double share, double alpha, int folds, string word) =>
        Assert.Contains(word, Assert.Throws<ArgumentException>(() => ClassifierTraining.Run(Sample(5), new(share, 42, alpha, true, folds))).Message);

    [Fact(DisplayName = "T-0829b Fehlerliste: nur echte Irrtümer der Prüfmenge, mit der Stelle des Beispiels")]
    public void Mistake_list()
    {
        var ex = Sample(10); ex[3] = new("Rechnung Betrag zahlen falsch", "Termin");
        var all = Enumerable.Range(0, 60).Select(seed => (seed, m: ClassifierTraining.Mistakes(TextClassifier.Train(TextClassifier.Split(ex, 0.2, seed).Train), ex, 0.2, seed))).ToList();
        var hit = all.First(x => x.m.Count > 0).m[0];
        Assert.Equal((3, "Termin", "Rechnung"), (hit.Index, hit.Right, hit.Predicted)); Assert.True(hit.Confidence > 0.5);
        Assert.Contains(all, x => x.m.Count == 0);
    }

    [Fact(DisplayName = "T-0829b Kategorien: gespeicherte Reihenfolge zuerst, alte Dokumente leiten sie aus den Beispielen ab")]
    public void Classes()
    {
        Ex[] ex = [new("a", "B"), new("b", ""), new("c", "A"), new("d", "B")];
        Assert.Equal(["B", "A"], TrainingClasses.Names(null, ex));
        Assert.Equal(["Leer", "A", "B"], TrainingClasses.Names(["Leer", "A"], ex));
        Assert.Equal("Kategorie 2", TrainingClasses.NextName(["kategorie 1"]));
        Assert.Equal("Neu", TrainingClasses.ValidName(" Neu ", ["A"]));
        Assert.Equal("a", TrainingClasses.ValidName("a", ["A"], "A")); // nur die Schreibweise ändern geht
        Assert.Contains("gibt es schon", Assert.Throws<ArgumentException>(() => TrainingClasses.ValidName("a", ["A"])).Message);
        Assert.Throws<ArgumentException>(() => TrainingClasses.ValidName(" ", []));
        Assert.Equal(["eins", "zwei"], TrainingClasses.Lines("eins\r\n\n zwei \neins\nalt", ["alt"]));
    }

    static Round R(int? vote, bool open = false, params string[] src) =>
        new("Frage", src.Select(s => new Answer(s, s + " sagt", 1, true)).ToList(), Enumerable.Range(0, src.Length).Reverse().ToList(), new int[src.Length], vote is not null || open) { Vote = vote, Open = open };

    [Fact(DisplayName = "T-0829b Abstimmen: A meint die gezeigte Stelle, deckt auf, geht nur einmal und nur mit zwei Antworten")]
    public void Voting()
    {
        var r = R(null, false, "X", "Y");
        var v = ModelArena.Vote(r, 0); // gezeigte Stelle A = Y (Reihenfolge gedreht)
        Assert.Equal(1, v.Vote); Assert.True(v.Revealed); Assert.Equal("Besser: Y", ModelArena.VoteText(v));
        Assert.Throws<InvalidOperationException>(() => ModelArena.Vote(v, 1));
        Assert.Equal("Gleich gut", ModelArena.VoteText(ModelArena.Vote(r, VoteTie))); Assert.Equal("Beide schlecht", ModelArena.VoteText(ModelArena.Vote(r, VoteBad)));
        Assert.Equal("Noch nicht abgestimmt", ModelArena.VoteText(r));
        var one = r with { Answers = [r.Answers[0], r.Answers[1] with { Ok = false }] };
        Assert.False(ModelArena.CanVote(one)); Assert.Throws<InvalidOperationException>(() => ModelArena.Vote(one, VoteTie));
        Assert.True(ModelArena.CanVote(R(null, true, "X", "Y"))); // offen: Namen sichtbar, abstimmen geht trotzdem
        Assert.False(ModelArena.CanVote(r with { Revealed = true })); // über Sterne aufgedeckt
    }

    [Fact(DisplayName = "T-0829b Rangliste: Sieger oben, Reihenfolge der Stimmen egal, gleich bleibt gleich, beide schlecht zählt nicht als Vergleich")]
    public void Ranking()
    {
        var votes = new[] { R(0, false, "X", "Y"), R(0, false, "X", "Y"), R(0, true, "Y", "X"), R(VoteTie, false, "X", "Y"), R(VoteBad, false, "X", "Y"), R(0, false, "X", "Z"), R(null, false, "X", "Y") };
        var t = ModelArena.Ranking(votes);
        Assert.Equal(["X", "Y", "Z"], t.Select(x => x.Source));
        Assert.Equal((5, 3, 1, 1, 1), (t[0].Duels, t[0].Wins, t[0].Ties, t[0].Losses, t[0].Bad)); Assert.True(t[0].Points > 1000 && t[2].Points < 1000); Assert.True(t[0].Early);
        Assert.Equal(t, ModelArena.Ranking(votes.Reverse()));
        Assert.Equal(4, ModelArena.Ranking(votes, blindOnly: true)[0].Duels);
        Assert.All(ModelArena.Ranking([R(VoteTie, false, "X", "Y")]), x => Assert.Equal(1000, x.Points));
        Assert.Empty(ModelArena.Ranking([R(null, false, "X", "Y")]));
    }

    [Fact(DisplayName = "T-0829b Rangliste: alte Sternrunden zählen mit, verdeckte und unbewertete nicht; drei Antworten geben zwei Vergleiche für den Sieger")]
    public void Old_stars_count()
    {
        var old = new Round("F", [new("X", "a", 1, true), new("Y", "b", 1, true)], [0, 1], [5, 2], true);
        Assert.Equal([("X", "Y", false)], ModelArena.Duels(old));
        Assert.Empty(ModelArena.Duels(old with { Revealed = false })); Assert.Empty(ModelArena.Duels(old with { Stars = [5, 0] }));
        Assert.Equal(2, ModelArena.Duels(R(0, false, "X", "Y", "Z")).Count());
    }

    [Fact(DisplayName = "T-0829b Gespräch: jede KI bekommt nur ihren eigenen Verlauf, bei wenig Platz die jüngsten Runden")]
    public void Conversation()
    {
        Round[] rs = [R(0, false, "X", "Y"), R(null, false, "X", "Y") with { Question = "eins" }, R(null, false, "X", "Y") with { Question = "zwei", Follow = true }];
        Assert.Equal((1, 2), (ModelArena.Start(rs, 2), ModelArena.End(rs, 1))); Assert.Equal(0, ModelArena.End(rs, 0));
        var h = ModelArena.History(rs, 2, "Y"); Assert.Equal([("eins", "Y sagt"), ("zwei", "Y sagt")], h);
        Assert.Equal("neu", ModelArena.WithHistory([], "neu"));
        Assert.Contains("eins", ModelArena.WithHistory(h, "neu")); Assert.EndsWith("neu", ModelArena.WithHistory(h, "neu"));
        var tight = ModelArena.WithHistory(h, "neu", 50); Assert.Contains("zwei", tight); Assert.DoesNotContain("eins", tight);
    }

    [Fact(DisplayName = "T-0829b Grafikspeicher: zwei große Modelle passen nicht in 12 GB, kleine schon; fremde Modelle bleiben liegen")]
    public void Unload()
    {
        const long gb = 1024L * 1024 * 1024;
        Assert.Equal(["a"], ModelArena.UnloadBefore("b", 7 * gb, [("a", 7 * gb)], ["a", "b"], 12));
        Assert.Empty(ModelArena.UnloadBefore("b", 2 * gb, [("a", 2 * gb)], ["a", "b"], 12));
        Assert.Empty(ModelArena.UnloadBefore("b", 7 * gb, [("fremd", 7 * gb)], ["a", "b"], 12));
        Assert.Empty(ModelArena.UnloadBefore("b", 7 * gb, [("a", 7 * gb), ("b", 7 * gb)], ["a", "b"], 12));
        Assert.Equal(["a"], ModelArena.UnloadBefore("b", 0, [("a", gb)], ["a", "b"], 12)); // Größe unbekannt
        Assert.Equal(["a"], ModelArena.UnloadBefore("b", gb, [("a", gb)], ["a", "b"], 0)); // Speicher unbekannt
    }
}
