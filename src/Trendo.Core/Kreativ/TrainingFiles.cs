namespace Trendo.Core.Kreativ;

/// <summary>T-0829b2: Beispiele aus Dateien und Ordnern lesen. Was nicht übernommen wird, steht mit Grund und Anzahl im Ergebnis; Verknüpfungen in Ordnern wird nicht gefolgt.
/// Arbeitet ohne Oberfläche und darf im Hintergrund laufen.</summary>
public static class TrainingFiles
{
    public const long MaxBytes = 20L * 1024 * 1024;
    /// <summary>Grenzen je Vorgang. Was darüber liegt, wird gezählt und gemeldet.</summary>
    public const int MaxFiles = 5000, MaxRows = 50_000, MaxFolders = 100, MaxText = 5000;

    public sealed class Load
    {
        public List<TextClassifier.Example> Examples { get; } = [];
        /// <summary>Grund → Zahl der übersprungenen Dateien.</summary>
        public SortedDictionary<string, int> Skipped { get; } = new(StringComparer.CurrentCulture);
        public int Links { get; set; }
        /// <summary>Dateien bzw. Unterordner über der Grenze.</summary>
        public int MoreFiles { get; set; }
        public int MoreFolders { get; set; }
        /// <summary>Mindestens eine CSV hatte mehr Zeilen als <see cref="MaxRows"/>.</summary>
        public bool MoreRows { get; set; }
        /// <summary>Gelesene Dateien, auch solche ohne Text.</summary>
        public int Files { get; set; }
        internal void Skip(string why) => Skipped[why] = Skipped.GetValueOrDefault(why) + 1;
    }

    /// <summary>Für eine bestimmte Kategorie. CSV: je Zeile die erste Spalte. Eine einzelne Textdatei: je Zeile ein Beispiel. Mehrere Dateien oder ein Ordner (mit Unterordnern): je Datei ein Beispiel.</summary>
    public static Load ForClass(string label, IReadOnlyList<string> paths, CancellationToken ct = default)
    {
        var load = new Load(); var texts = new List<string>();
        foreach (var p in paths)
        {
            if (Directory.Exists(p) && Local(load, p)) foreach (var f in Files(load, p, ct)) One(load, texts, f, true, ct);
            else if (!Directory.Exists(p)) One(load, texts, p, paths.Count > 1, ct);
        }
        Put(load, label, texts); return load;
    }

    /// <summary>Kategorien kommen mit: CSV mit Text und Kategorie, oder ein Ordner, dessen Unterordner die Kategorien sind.</summary>
    public static Load WithLabels(IReadOnlyList<string> paths, CancellationToken ct = default)
    {
        var load = new Load();
        foreach (var p in paths)
        {
            if (!Directory.Exists(p)) { Csv(load, p, ct); continue; }
            if (!Local(load, p)) continue;
            var dirs = new List<string>();
            foreach (var d in Directory.EnumerateDirectories(p, "*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 }).Order(StringComparer.OrdinalIgnoreCase))
                if (Verknuepfung.Ist(d)) load.Links++; else dirs.Add(d);
            load.MoreFolders += Math.Max(0, dirs.Count - MaxFolders);
            foreach (var dir in dirs.Take(MaxFolders))
            {
                var texts = new List<string>(); foreach (var f in Files(load, dir, ct)) One(load, texts, f, true, ct);
                Put(load, KreativSafe.Cut(Path.GetFileName(dir).Trim(), TrainingClasses.MaxName), texts);
            }
        }
        return load;
    }

    /// <summary>Was beim Lesen ausgelassen wurde, als Satz mit führendem Leerzeichen; leer, wenn alles übernommen ist.</summary>
    public static string Left(Load l)
    {
        var parts = l.Skipped.Select(s => $"{N(s.Value, "Datei", "Dateien")} – {s.Key}").ToList();
        if (l.Links > 0) parts.Add($"{N(l.Links, "Verknüpfung", "Verknüpfungen")} – wird nicht gefolgt");
        if (l.MoreFiles > 0) parts.Add($"{N(l.MoreFiles, "Datei", "Dateien")} – mehr als {N(MaxFiles, "", "")}auf einmal gehen nicht");
        if (l.MoreFolders > 0) parts.Add($"{N(l.MoreFolders, "Unterordner", "Unterordner")} – mehr als {MaxFolders} auf einmal gehen nicht");
        return (parts.Count > 0 ? " Übersprungen: " + string.Join("; ", parts) + "." : "") + (l.MoreRows ? $" Aus einer CSV kamen nur die ersten {N(MaxRows, "Zeile", "Zeilen")}." : "");
        static string N(int n, string one, string many) => n.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " " + (n == 1 ? one : many);
    }

    static bool Local(Load load, string p) { if (KreativSafe.LocalPath(p)) return true; load.Skip("nicht auf diesem Rechner"); return false; }

    static IEnumerable<string> Files(Load load, string dir, CancellationToken ct)
    {
        var found = ClassifierBatch.TextFiles(dir, ct); load.Links += found.Links;
        for (var i = 0; i < found.Closed; i++) load.Skip("in einem Ordner ohne Zugriff");
        for (var i = 0; i < found.Other; i++) load.Skip("keine Textdatei");
        load.MoreFiles += Math.Max(0, found.Files.Count - MaxFiles);
        return found.Files.Take(MaxFiles);
    }

    static void Put(Load load, string label, IEnumerable<string> texts) =>
        load.Examples.AddRange(texts.Select(t => KreativSafe.Cut(t.Trim(), MaxText)).Where(t => t.Length > 0).Select(t => new TextClassifier.Example(t, label)));

    /// <summary>Darf die Datei gelesen werden? Sonst ist der Grund schon vermerkt.</summary>
    static bool May(Load load, string f)
    {
        if (!Local(load, f)) return false;
        try
        {
            var i = new FileInfo(f);
            if (!i.Exists) { load.Skip("nicht gefunden"); return false; }
            if (!ClassifierBatch.TextExtensions.Contains(i.Extension.ToLowerInvariant())) { load.Skip("keine Textdatei"); return false; }
            if (i.Length > MaxBytes) { load.Skip("zu groß (über 20 MB)"); return false; }
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { load.Skip(ClassifierBatch.WhyNot(e)); return false; }
    }

    static void One(Load load, List<string> texts, string f, bool whole, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested(); if (!May(load, f)) return;
        try
        {
            if (f.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                var all = Trendo.Core.Sys.Csv.Parse(ClassifierBatch.AsText(File.ReadAllBytes(f)).TrimStart('﻿'), MaxRows + 2).Where(r => r.Count > 0).ToList(); var own = TextClassifier.OwnCsv(all); var rows = all.Select(r => r[0].Trim()).ToList();
                if (rows.Count > 1 && rows[0].ToLowerInvariant() is "text" or "satz" or "beispiel") rows.RemoveAt(0);
                if (rows.Count > MaxRows) load.MoreRows = true;
                texts.AddRange(rows.Take(MaxRows).Select(t => own ? KreativSafe.CsvBack(t) : t));
            }
            else { var t = ClassifierBatch.ReadText(f); if (whole) texts.Add(t); else texts.AddRange(TrainingClasses.Lines(t, max: MaxRows)); }
            load.Files++;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { load.Skip(ClassifierBatch.WhyNot(e)); }
    }

    static void Csv(Load load, string f, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested(); if (!May(load, f)) return;
        try
        {
            var ex = TextClassifier.FromCsv(ClassifierBatch.AsText(File.ReadAllBytes(f)), MaxRows + 1);
            if (ex.Count > MaxRows) { load.MoreRows = true; ex.RemoveAt(ex.Count - 1); }
            load.Examples.AddRange(ex.Select(e => new TextClassifier.Example(KreativSafe.Cut(e.Text, MaxText), KreativSafe.Cut(e.Label, TrainingClasses.MaxName)))); load.Files++;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { load.Skip(ClassifierBatch.WhyNot(e)); }
    }
}
