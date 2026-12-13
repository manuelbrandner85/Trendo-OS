namespace Trendo.Core.Kreativ;

/// <summary>T-0829b (STUDIO-TRAIN-01): ein Trainingslauf für <see cref="TextClassifier"/> mit echtem Fortschritt, Abbrechen, Lernparametern,
/// Kreuzprüfung und Fehlerliste. Das Lernverfahren selbst bleibt der vorhandene Klassifikator – hier wird nichts zweimal gerechnet oder geschätzt.</summary>
public static class ClassifierTraining
{
    /// <param name="Share">Anteil der zurückgehaltenen Prüfbeispiele (0 bis 0,5).</param>
    /// <param name="Folds">Kreuzprüfung: 0 = aus, sonst 2 bis 10 Durchgänge.</param>
    public sealed record Settings(double Share = 0.2, int Seed = 42, double Alpha = 1.0, bool RemoveStopwords = true, int Folds = 0);

    public enum Phase { Learn, Check, Cross }
    public readonly record struct Step(Phase Phase, int Done, int Total);

    /// <summary>Falsch eingeordnetes Prüfbeispiel; <paramref name="Index"/> = Stelle in der übergebenen Beispielliste.</summary>
    public sealed record Mistake(int Index, string Text, string Right, string Predicted, double Confidence);
    /// <summary>Ergebnis der Kreuzprüfung: Genauigkeit je Durchgang (0 bis 1).</summary>
    public sealed record CrossResult(IReadOnlyList<double> Folds)
    {
        public double Average => Folds.Count == 0 ? 0 : Math.Round(Folds.Average(), 4);
        public double Lowest => Folds.Count == 0 ? 0 : Folds.Min();
        public double Highest => Folds.Count == 0 ? 0 : Folds.Max();
    }
    public sealed record Result(TextClassifier Model, TextClassifier.Evaluation? Evaluation, int Trained, CrossResult? Cross);

    static int Usable(IReadOnlyList<TextClassifier.Example> ex) => ex.Count(e => e.Label.Trim().Length > 0);

    /// <summary>Lernen, prüfen und – wenn gewünscht – kreuzprüfen. <paramref name="progress"/> bekommt jeden erledigten Teil (gebündelt), „Abbrechen“ wirkt zwischen zwei Beispielen.</summary>
    public static Result Run(IReadOnlyList<TextClassifier.Example> examples, Settings s, Action<Step>? progress = null, CancellationToken ct = default)
    {
        Check(s);
        var (train, test) = TextClassifier.Split(examples, s.Share, s.Seed);
        var total = train.Count + test.Count + (s.Folds > 0 ? Usable(examples) * s.Folds : 0);
        var done = 0; var every = Math.Max(1, total / 200);
        void Tick(Phase p) { ct.ThrowIfCancellationRequested(); done++; if (done % every == 0 || done == total) progress?.Invoke(new(p, done, total)); }
        ct.ThrowIfCancellationRequested();
        var model = TextClassifier.Train(train, s.Alpha, s.RemoveStopwords, () => Tick(Phase.Learn));
        var eval = test.Count == 0 ? null : model.Evaluate(test, () => Tick(Phase.Check));
        var cross = s.Folds > 0 ? Cross(examples, s, () => Tick(Phase.Cross)) : null;
        return new(model, eval, train.Count, cross);
    }

    static void Check(Settings s)
    {
        if (s.Share is < 0 or > 0.5 || !double.IsFinite(s.Share)) throw new ArgumentException("Der Prüfanteil liegt zwischen 0 und 50 Prozent.");
        if (s.Alpha is < 0.01 or > 10 || !double.IsFinite(s.Alpha)) throw new ArgumentException("Die Glättung liegt zwischen 0,01 und 10.");
        if (s.Folds != 0 && s.Folds is < 2 or > 10) throw new ArgumentException("Die Kreuzprüfung braucht 2 bis 10 Durchgänge.");
    }

    /// <summary>k-fache Kreuzprüfung: Jede Kategorie wird gemischt und reihum auf die Durchgänge verteilt; jedes Beispiel wird genau einmal geprüft und nie von dem Modell, das es gelernt hat.
    /// Kategorien mit nur einem Beispiel lernen immer mit und werden nicht geprüft; gleiche Texte bleiben zusammen (T-0829b2).</summary>
    static CrossResult Cross(IReadOnlyList<TextClassifier.Example> examples, Settings s, Action tick)
    {
        var fold = Assign(examples, s.Folds, s.Seed);
        var result = new List<double>();
        for (var f = 0; f < s.Folds; f++)
        {
            List<TextClassifier.Example> learn = [], check = [];
            for (var i = 0; i < examples.Count; i++)
                if (examples[i].Label.Trim().Length > 0) (fold[i] == f ? check : learn).Add(examples[i]);
            if (check.Count == 0 || learn.Select(e => e.Label.Trim()).Distinct(StringComparer.Ordinal).Count() < 2) { for (var i = 0; i < learn.Count + check.Count; i++) tick(); continue; }
            result.Add(TextClassifier.Train(learn, s.Alpha, s.RemoveStopwords, tick).Evaluate(check, tick).Accuracy);
        }
        return new(result);
    }

    /// <summary>Durchgang je Beispiel (−1 = wird nicht geprüft: ohne Kategorie, einziger Text seiner Kategorie oder derselbe Text in mehreren Kategorien).</summary>
    public static IReadOnlyList<int> Assign(IReadOnlyList<TextClassifier.Example> examples, int folds, int seed)
    {
        var a = Enumerable.Repeat(-1, examples.Count).ToArray(); var size = new int[folds];
        foreach (var (_, _, groups) in TextClassifier.Grouped(examples))
        {
            if (groups.Count < 2) continue;
            foreach (var p in ModelCompare.Shuffle(groups.Count, seed))
            {
                if (groups[p].Mixed) continue;
                var f = Array.IndexOf(size, size.Min()); // reihum; mehrfach vorhandene Texte füllen ihren Durchgang schneller
                foreach (var i in groups[p].Items) a[i] = f;
                size[f] += groups[p].Items.Count;
            }
        }
        return a;
    }

    /// <summary>Prüfbeispiele, bei denen das Modell danebenlag – die sichersten Irrtümer zuerst.</summary>
    public static IReadOnlyList<Mistake> Mistakes(TextClassifier model, IReadOnlyList<TextClassifier.Example> examples, double share, int seed)
    {
        var at = new Dictionary<TextClassifier.Example, int>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < examples.Count; i++) at.TryAdd(examples[i], i);
        return TextClassifier.Split(examples, share, seed).Test.Select(e => (e, p: model.Predict(e.Text))).Where(x => x.p.Label != x.e.Label.Trim())
            .Select(x => new Mistake(at[x.e], x.e.Text, x.e.Label.Trim(), x.p.Label, x.p.Confidence)).OrderByDescending(m => m.Confidence).ThenBy(m => m.Index).ToList();
    }
}

/// <summary>T-0829b: Kategorien als eigene Karten – Reihenfolge, Umbenennen und Verschieben ohne Datenverlust. Alte Dokumente ohne Kategorienliste leiten sie aus den Beispielen ab.</summary>
public static class TrainingClasses
{
    public const int MaxName = 80;

    /// <summary>Gespeicherte Kategorien zuerst (auch leere), danach alle weiteren aus den Beispielen in der Reihenfolge ihres ersten Auftretens.</summary>
    public static IReadOnlyList<string> Names(IEnumerable<string>? saved, IEnumerable<TextClassifier.Example> examples) =>
        (saved ?? []).Concat(examples.Select(e => e.Label)).Select(n => n.Trim()).Where(n => n.Length > 0).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>Namen prüfen; liefert den bereinigten Namen oder eine verständliche Meldung als Ausnahme.</summary>
    public static string ValidName(string? name, IEnumerable<string> existing, string? current = null)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) throw new ArgumentException("Die Kategorie braucht einen Namen.");
        if (n.Length > MaxName) throw new ArgumentException($"Der Name ist zu lang – höchstens {MaxName} Zeichen.");
        if (existing.Any(e => e != current && string.Equals(e, n, StringComparison.CurrentCultureIgnoreCase))) throw new ArgumentException($"Die Kategorie „{n}“ gibt es schon. Verschieb die Beispiele dorthin oder nimm einen anderen Namen.");
        return n;
    }

    /// <param name="New">Neue Beispiele. <paramref name="Doubles"/>: weggelassen, weil derselbe Text schon in derselben Kategorie steht. <paramref name="Mixed"/>: übernommen, steht aber auch in einer anderen Kategorie.</param>
    public sealed record Merged(IReadOnlyList<TextClassifier.Example> New, int Doubles, int Mixed);

    /// <summary>T-0829b2: Einlesen ohne Doppelte – verglichen wird mit dem Bestand und innerhalb der neuen Beispiele. Doppelt ist nur genau derselbe Text (Leerraum am Rand zählt nicht) in derselben Kategorie: „C++ lernen“ und „C# lernen“ bleiben beide.</summary>
    public static Merged Merge(IEnumerable<TextClassifier.Example> have, IEnumerable<TextClassifier.Example> add)
    {
        var seen = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal); var fresh = new List<TextClassifier.Example>(); int twice = 0, mixed = 0;
        foreach (var e in have) At(e).Add(e.Label.Trim());
        foreach (var e in add) { var s = At(e); if (!s.Add(e.Label.Trim())) { twice++; continue; } if (s.Count(l => l.Length > 0) > 1) mixed++; fresh.Add(e); }
        return new(fresh, twice, mixed);
        HashSet<string> At(TextClassifier.Example e) { var k = e.Text.Trim(); return seen.TryGetValue(k, out var s) ? s : seen[k] = new(StringComparer.Ordinal); }
    }

    /// <summary>Nächster freier Name „Kategorie 1“, „Kategorie 2“ …</summary>
    public static string NextName(IReadOnlyCollection<string> existing)
    {
        for (var i = 1; ; i++) if (!existing.Contains($"Kategorie {i}", StringComparer.CurrentCultureIgnoreCase)) return $"Kategorie {i}";
    }

    /// <summary>Text in einzelne Beispiele zerlegen: eine Zeile = ein Beispiel, leere Zeilen und Doppelte (auch gegenüber <paramref name="have"/>) fallen weg.</summary>
    public static IReadOnlyList<string> Lines(string? text, IEnumerable<string>? have = null, int max = 5000)
    {
        var seen = new HashSet<string>((have ?? []).Select(h => h.Trim()), StringComparer.Ordinal);
        return (text ?? "").ReplaceLineEndings("\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && seen.Add(l)).Take(max).ToList();
    }
}
