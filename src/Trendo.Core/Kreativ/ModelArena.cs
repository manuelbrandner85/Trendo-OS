using System.Globalization;
using System.Text;

namespace Trendo.Core.Kreativ;

/// <summary>T-0829b (STUDIO-MODELS-01): Paarvergleich – Abstimmen, Aufdecken, Rangliste aus den eigenen Stimmen, Gespräche über mehrere Runden.
/// Baut auf <see cref="ModelCompare"/> auf (dieselben Runden); alte Sternrunden zählen über ihren Sternvergleich mit.</summary>
public static class ModelArena
{
    public static int Answered(ModelCompare.Round r) => r.Answers.Count(a => a.Ok);

    /// <summary>Abstimmen geht, solange nicht abgestimmt ist, mindestens zwei Antworten da sind und die Namen nicht schon (über Sterne) aufgedeckt wurden.</summary>
    public static bool CanVote(ModelCompare.Round r) => r.Vote is null && Answered(r) >= 2 && (r.Open || !r.Revealed);

    /// <param name="choice">Stelle der besten Antwort, so wie gezeigt (0 = A) – oder <see cref="ModelCompare.VoteTie"/> / <see cref="ModelCompare.VoteBad"/>.</param>
    public static ModelCompare.Round Vote(ModelCompare.Round r, int choice)
    {
        if (r.Vote is not null) throw new InvalidOperationException("Über diese Frage hast du schon abgestimmt.");
        if (Answered(r) < 2) throw new InvalidOperationException("Zum Abstimmen braucht es mindestens zwei Antworten.");
        if (!CanVote(r)) throw new InvalidOperationException("Diese Runde ist schon aufgedeckt.");
        int vote;
        if (choice is ModelCompare.VoteTie or ModelCompare.VoteBad) vote = choice;
        else
        {
            if (choice < 0 || choice >= r.Order.Count) throw new ArgumentOutOfRangeException(nameof(choice));
            vote = r.Order[choice];
            if (!r.Answers[vote].Ok) throw new InvalidOperationException("Diese KI hat nicht geantwortet – sie kann nicht gewinnen.");
        }
        return r with { Vote = vote, Revealed = true };
    }

    /// <summary>T-0829b2: Setzt die Runde wirklich das Gespräch der Runde davor fort? Eine Nachfrage behält immer Modelle und Reihenfolge. Frühere Fassungen legten Nachfragen zu einem älteren
    /// Gespräch ans Ende; passt beides nicht zur Runde davor, gehört die Nachfrage nicht zu ihr (die gespeicherten Daten bleiben unverändert). Beschädigte Runden trennen nicht.</summary>
    static bool Joined(ModelCompare.Round before, ModelCompare.Round r) => r.Follow && (before.Answers.Count == 0 || r.Answers.Count == 0 || before.Order.SequenceEqual(r.Order) && before.Answers.Select(a => a.Source).SequenceEqual(r.Answers.Select(a => a.Source)));

    /// <summary>Anfang des Gesprächs, zu dem die Runde gehört.</summary>
    public static int Start(IReadOnlyList<ModelCompare.Round> rounds, int index) { while (index > 0 && Joined(rounds[index - 1], rounds[index])) index--; return index; }
    /// <summary>Letzte Runde des Gesprächs, zu dem die Runde gehört.</summary>
    public static int End(IReadOnlyList<ModelCompare.Round> rounds, int index) { while (index + 1 < rounds.Count && Joined(rounds[index], rounds[index + 1])) index++; return index; }

    /// <summary>Bisheriger Verlauf für eine Quelle: nur Fragen, auf die genau diese Quelle geantwortet hat, mit ihrer eigenen Antwort.
    /// Geht die Nachfrage ins Internet (<paramref name="online"/>), bleiben Runden weg, die eine gleichnamige KI auf diesem PC beantwortet hat.</summary>
    public static IReadOnlyList<(string Question, string Answer)> History(IReadOnlyList<ModelCompare.Round> rounds, int last, string source, bool online = false) =>
        Enumerable.Range(Start(rounds, last), last - Start(rounds, last) + 1).Select(i => (rounds[i].Question, A: rounds[i].Answers.FirstOrDefault(a => a.Source == source && a.Ok && !(online && a.Online == false))))
            .Where(x => x.A is not null).Select(x => (x.Question, x.A!.Text)).ToList();

    /// <summary>T-0829b2: Welche der jetzt ausgewählten Quellen haben in dieser Runde geantwortet? Je Antwort der Schlüssel – oder null, wenn die KI nicht mehr ausgewählt ist
    /// oder die Anzeige auf mehrere passt. Aus dem gespeicherten Namen wird nie ein Schlüssel gebildet, er wird nur mit der Auswahl verglichen.</summary>
    public static IReadOnlyList<string?> StillPicked(ModelCompare.Round round, IReadOnlyCollection<string> picked, Func<string, string> label) =>
        [.. round.Answers.Select(a => picked.Where(k => label(k) == a.Source).ToList() is [var only] ? only : null)];

    /// <summary>Verlauf in die Frage einbetten – für Quellen, denen der Kern nur die Frage selbst gibt (Claude). Die jüngsten Runden haben Vorrang.</summary>
    public static string WithHistory(IReadOnlyList<(string Question, string Answer)> history, string question, int max = 12000)
    {
        if (history.Count == 0) return question;
        var parts = new List<string>(); var room = max;
        foreach (var (q, a) in history.Reverse())
        {
            var p = $"Frage: {q.Trim()}\nDeine Antwort: {a.Trim()}\n";
            if (p.Length > room) break;
            room -= p.Length; parts.Insert(0, p);
        }
        return parts.Count == 0 ? question : "Das ist unser bisheriges Gespräch:\n\n" + string.Join("\n", parts) + "\nMeine nächste Frage dazu:\n" + question;
    }

    /// <param name="Points">Punkte nach Elo-Art: 1000 = Durchschnitt, 400 Punkte Abstand = etwa zehnmal so oft besser.</param>
    /// <param name="Duels">Vergleiche gegen jeweils eine andere KI.</param>
    public sealed record Rank(string Source, int Points, int Duels, int Wins, int Ties, int Losses, int Bad, double AvgSeconds)
    {
        public double WinShare => Duels == 0 ? 0 : (Wins + Ties * 0.5) / Duels;
        /// <summary>Unter zehn Vergleichen sagt der Platz noch wenig.</summary>
        public bool Early => Duels < EnoughDuels;
    }
    public const int EnoughDuels = 10;

    /// <summary>Paarvergleiche einer Runde: (besser, schlechter, gleich). „Beide schlecht“ und fehlende Antworten sind kein Vergleich.</summary>
    public static IEnumerable<(string A, string B, bool Tie)> Duels(ModelCompare.Round r)
    {
        if (!r.Revealed) yield break;
        var ok = r.Answers.Select((a, i) => (a, i)).Where(x => x.a.Ok).ToList();
        if (r.Vote is { } v)
        {
            if (v == ModelCompare.VoteBad) yield break;
            if (v == ModelCompare.VoteTie) { for (var i = 0; i < ok.Count; i++) for (var j = i + 1; j < ok.Count; j++) yield return (ok[i].a.Source, ok[j].a.Source, true); yield break; }
            foreach (var o in ok.Where(x => x.i != v)) if (v >= 0 && v < r.Answers.Count) yield return (r.Answers[v].Source, o.a.Source, false);
            yield break;
        }
        for (var i = 0; i < ok.Count; i++)
            for (var j = i + 1; j < ok.Count; j++)
            {
                int si = r.Stars[ok[i].i], sj = r.Stars[ok[j].i]; if (si == 0 || sj == 0) continue;
                yield return si >= sj ? (ok[i].a.Source, ok[j].a.Source, si == sj) : (ok[j].a.Source, ok[i].a.Source, false);
            }
    }

    /// <summary>Rangliste aus allen Stimmen. Gerechnet wird mit dem Bradley-Terry-Verfahren (die Reihenfolge der Stimmen spielt keine Rolle), ausgegeben auf der Elo-Skala.
    /// Jede KI bekommt rechnerisch ein Unentschieden gegen eine durchschnittliche KI dazu – so bleibt der Abstand nach wenigen Stimmen klein.</summary>
    public static IReadOnlyList<Rank> Ranking(IEnumerable<ModelCompare.Round> rounds, bool blindOnly = false)
    {
        var rs = rounds.Where(r => !blindOnly || !r.Open).ToList();
        var duels = rs.SelectMany(Duels).Where(d => d.A != d.B).ToList();
        var bad = rs.Where(r => r.Vote == ModelCompare.VoteBad).SelectMany(r => r.Answers.Where(a => a.Ok).Select(a => a.Source)).ToList();
        var names = duels.SelectMany(d => new[] { d.A, d.B }).Concat(bad).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var at = names.Select((n, i) => (n, i)).ToDictionary(x => x.n, x => x.i, StringComparer.Ordinal);
        var n = names.Count; var games = new double[n, n]; var score = new double[n]; int[] w = new int[n], t = new int[n], l = new int[n];
        foreach (var (a, b, tie) in duels)
        {
            int i = at[a], j = at[b]; games[i, j]++; games[j, i]++;
            if (tie) { score[i] += 0.5; score[j] += 0.5; t[i]++; t[j]++; } else { score[i]++; w[i]++; l[j]++; }
        }
        var g = Enumerable.Repeat(1.0, n).ToArray();
        for (var it = 0; it < 500; it++)
        {
            var move = 0.0;
            for (var i = 0; i < n; i++)
            {
                var den = 1 / (g[i] + 1); for (var j = 0; j < n; j++) if (games[i, j] > 0) den += games[i, j] / (g[i] + g[j]);
                var next = (score[i] + 0.5) / den; move = Math.Max(move, Math.Abs(next - g[i]) / g[i]); g[i] = next;
            }
            if (move < 1e-9) break;
        }
        return names.Select((s, i) =>
        {
            var sec = rs.Where(r => r.Revealed).SelectMany(r => r.Answers).Where(a => a.Ok && a.Source == s).Select(a => a.Seconds).ToList();
            return new Rank(s, (int)Math.Round(1000 + 400 * Math.Log10(g[i])), w[i] + t[i] + l[i], w[i], t[i], l[i], bad.Count(b => b == s), sec.Count == 0 ? 0 : Math.Round(sec.Average(), 2));
        }).OrderByDescending(r => r.Points).ThenByDescending(r => r.Duels).ThenBy(r => r.Source, StringComparer.CurrentCulture).ToList();
    }

    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Was bei einer Runde herauskam, in Worten. Verdeckte Runden verraten nichts.</summary>
    public static string VoteText(ModelCompare.Round r) => r.Vote switch
    {
        null => r.Revealed && !r.Open ? "Aufgedeckt" : "Noch nicht abgestimmt",
        ModelCompare.VoteTie => "Gleich gut",
        ModelCompare.VoteBad => Answered(r) > 2 ? "Alle schlecht" : "Beide schlecht",
        { } v when v >= 0 && v < r.Answers.Count => "Besser: " + r.Answers[v].Source,
        _ => "Noch nicht abgestimmt",
    };

    /// <summary>Stimmen je Frage für den Bericht; ohne Stimme leer. Verdeckte Runden verraten nichts.</summary>
    public static string VotesMarkdown(IReadOnlyList<ModelCompare.Round> rounds)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < rounds.Count; i++) if (rounds[i].Vote is not null) sb.Append(De, $"- Frage {i + 1}: {VoteText(rounds[i])}{(rounds[i].Open ? " (offen)" : " (blind)")}\n");
        return sb.Length == 0 ? "" : "\n## Deine Stimmen\n\n" + sb;
    }

    public static string RankingMarkdown(IReadOnlyList<Rank> ranks)
    {
        if (ranks.Count == 0) return "";
        var sb = new StringBuilder("\n## Rangliste aus deinen Stimmen\n\n| Platz | KI | Punkte | Vergleiche | Besser | Gleich | Schlechter | Beide schlecht |\n|---:|---|---:|---:|---:|---:|---:|---:|\n");
        for (var i = 0; i < ranks.Count; i++)
        {
            var r = ranks[i];
            sb.Append(De, $"| {i + 1} | {r.Source.Replace("|", "\\|")} | {r.Points} | {r.Duels} | {r.Wins} | {r.Ties} | {r.Losses} | {r.Bad} |\n");
        }
        return sb.Append("\nPunkte nach Elo-Art: 1000 ist der Durchschnitt. Unter zehn Vergleichen ist der Platz noch unsicher.\n").ToString();
    }

    public static string RankingCsv(IReadOnlyList<Rank> ranks)
    {
        var sb = new StringBuilder("platz;ki;punkte;vergleiche;besser;gleich;schlechter;beide_schlecht;sekunden_schnitt\n");
        for (var i = 0; i < ranks.Count; i++) { var r = ranks[i]; sb.Append(De, $"{i + 1};{KreativSafe.CsvCell(r.Source)};{r.Points};{r.Duels};{r.Wins};{r.Ties};{r.Losses};{r.Bad};{r.AvgSeconds:0.##}\n"); }
        return sb.ToString();
    }

    /// <summary>Welche Modelle vor dem nächsten aus dem Grafikspeicher müssen. Entladen wird nur, was dieser Vergleich selbst benutzt (<paramref name="ours"/>) –
    /// Modelle anderer Programme bleiben liegen. Ist die Größe oder der Grafikspeicher unbekannt, kommt vorsichtshalber jedes eigene Modell heraus.</summary>
    /// <param name="reserveGb">Bleibt frei für Bildschirm, Kontext und andere Programme.</param>
    public static IReadOnlyList<string> UnloadBefore(string next, long nextBytes, IReadOnlyList<(string Name, long Bytes)> loaded, IReadOnlyCollection<string> ours, double vramGb, double reserveGb = 2)
    {
        if (loaded.Any(l => l.Name == next)) return [];
        var mine = loaded.Where(l => l.Name != next && ours.Contains(l.Name)).ToList();
        if (mine.Count == 0) return [];
        if (vramGb <= 0 || nextBytes <= 0 || loaded.Any(l => l.Bytes <= 0)) return mine.Select(m => m.Name).ToList();
        var free = (vramGb - reserveGb) * 1024 * 1024 * 1024 - loaded.Sum(l => l.Bytes) - nextBytes * 1.2; // Modell im Speicher braucht etwas mehr als die Datei
        var off = new List<string>();
        foreach (var m in mine.OrderByDescending(m => m.Bytes)) { if (free >= 0) break; off.Add(m.Name); free += m.Bytes; }
        return off;
    }
}
