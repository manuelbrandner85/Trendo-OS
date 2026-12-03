namespace Trendo.Core;

/// <summary>T-0810: Dateibaum Stufe 2 – Mehrfachauswahl (Eltern + Kind nur einmal), Vorprüfung aller Einträge vor der ersten Änderung,
/// Fortschritt (Einträge, Bytes, aktuelle Datei) und Abbrechen für Kopieren/Verschieben. Die Schutzregeln aus T-0806/T-0809 (nur im Projekt,
/// keine Verknüpfungen auf dem Weg, eigener Zwischenname „.trendo-kopie-…“ mit Rückbau, nie überschreiben, nie Fremdes löschen) gelten je Eintrag
/// unverändert – Mehrfach-Aktionen laufen Eintrag für Eintrag über <see cref="Transfer"/>.</summary>
public static partial class CodeTreeOps
{
    /// <summary>Höchstzahl der Einträge in einem Ordner, den der Baum kopiert (bzw. für das Kinderprofil prüft). T-0810: von 200 000 auf 500 000
    /// angehoben – das Kopieren läuft jetzt im Hintergrund mit Fortschritt und Abbrechen. Höher nicht: der Plan liegt vollständig im Speicher
    /// (etwa 200 Bytes je Eintrag, bei 500 000 rund 100 MB), und er muss vor der ersten Änderung fertig sein (Kinderprofil-Prüfung, Gegenprüfung S1).</summary>
    public const int PlanMaxDefault = 500_000;

    /// <summary>Nur die obersten Einträge einer Auswahl: Ist ein Ordner markiert, fallen markierte Dateien und Ordner darin weg (sie gehen mit dem Ordner mit –
    /// keine Doppelaktion). Doppelte Einträge zählen einmal; die Reihenfolge der Auswahl bleibt.</summary>
    public static IReadOnlyList<string> TopLevel(IEnumerable<string> paths)
    {
        var full = new List<string>();
        foreach (var p in paths)
        {
            var f = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(p));
            if (!full.Any(x => string.Equals(x, f, PathCmp))) full.Add(f);
        }
        return [.. full.Where(p => !full.Any(o => !string.Equals(o, p, PathCmp) && UnderOrSame(o, p)))];
    }

    /// <summary>Alle Prüfungen eines Eintrags vor dem Ablegen (Ziel im Projekt, Quelle vorhanden, keine Verknüpfung beim Kopieren, nicht in sich selbst, gültiger Name).
    /// <paramref name="copy"/> wird bei Quellen von außen auf true gesetzt. Rückgabe: Zielordner, Quelle (voll), Quelle als Info, Name.</summary>
    static (string Dir, string Src, FileSystemInfo Info, string Name) Prepare(string root, string src, string targetDir, ref bool copy)
    {
        var dir = Inside(root, targetDir);
        if (!Directory.Exists(dir)) throw new Problem($"Den Ordner „{DirLabel(dir, root)}“ gibt es im Projekt nicht.", "einen vorhandenen Ordner wählen – oder vorher mit „Neuer Ordner …“ anlegen.");
        var inProject = UnderOrSame(root, src);
        string s;
        if (inProject) s = Inside(root, src, allowLinkItself: true);
        else
        {
            s = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(src));
            copy = true; // von außen immer kopieren – das Original bleibt, wo es ist
        }
        if (!Taken(s)) throw new Problem($"„{System.IO.Path.GetFileName(s)}“ gibt es nicht mehr.", "den Dateibaum neu laden – vielleicht wurde es schon verschoben.");
        var srcInfo = Directory.Exists(s) ? (FileSystemInfo)new DirectoryInfo(s) : new FileInfo(s);
        if (copy && IsLink(srcInfo))
            throw new Problem($"„{System.IO.Path.GetFileName(s)}“ ist eine Verknüpfung auf einen anderen Ort – Trendo kopiert keine Verknüpfungen.", "die Dateien am eigentlichen Ort ziehen.");
        if (DropProblem(root, s, dir) is { } dp) throw dp;
        var name = System.IO.Path.GetFileName(s);
        if (NameProblem(name) is { } np) throw np;
        return (dir, s, srcInfo, name);
    }

    /// <summary>T-0810: Vorprüfung aller Einträge einer Mehrfach-Aktion, bevor sich irgendetwas ändert. Wirft das Problem des ersten Eintrags, der nicht geht
    /// (mit Namen) – dann ist nichts verschoben oder kopiert. Ein Projektordner, der selbst eine Verknüpfung auf dem Weg hat, wird hier schon abgewiesen.</summary>
    public static void TransferPrecheck(string root, IReadOnlyList<string> sources, string targetDir, bool copy)
    {
        foreach (var src in sources)
        {
            var c = copy;
            try { Prepare(root, src, targetDir, ref c); }
            catch (Problem p) when (sources.Count > 1)
            {
                throw new Problem($"„{System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(src))}“: {p.Sentence} Deshalb wurde nichts verschoben oder kopiert.", p.WhatToDo);
            }
        }
    }

    /// <summary>T-0810 Korrektur 3: ungespeicherte Änderungen einer Datei, die gerade ersetzt wurde, sofort unter einem freien Ausweichnamen
    /// („a (2).txt“, „a (3).txt“ …) im Ordner <paramref name="dir"/> sichern. Angelegt wird nur mit <see cref="FileMode.CreateNew"/> – ist der Name
    /// inzwischen belegt (anderes Programm, Claude, Neue Datei), wird der nächste freie genommen; nie wird etwas überschrieben. <paramref name="writeGuard"/>
    /// prüft jeden Namen vorher (Kinderprofil) und wirft, wenn er nicht erlaubt ist. UTF-8 ohne BOM wie beim Speichern im Code-Editor.
    /// Rückgabe: Lage der neuen Datei.</summary>
    public static string RescueText(string dir, string name, string text, Action<string>? writeGuard = null)
    {
        for (var i = 0; i < 100; i++)
        {
            var keep = System.IO.Path.Combine(dir, Suggest(dir, name));
            writeGuard?.Invoke(keep);
            FileStream fs;
            try { fs = new FileStream(keep, FileMode.CreateNew, FileAccess.Write, FileShare.None); }
            catch (IOException) when (File.Exists(keep) || Directory.Exists(keep)) { continue; } // Wettlauf: inzwischen belegt – nächsten freien Namen nehmen
            try
            {
                using (fs)
                {
                    var bytes = new System.Text.UTF8Encoding(false).GetBytes(text);
                    fs.Write(bytes, 0, bytes.Length);
                }
                return keep;
            }
            catch
            {
                // Schreiben scheiterte (z. B. Laufwerk voll): die eben selbst angelegte Teildatei wieder entfernen und nicht weiterzählen
                // (Gegenprüfung T-0810 Runde 4, H1) – sonst entstünden bis zu 100 halbe Dateien.
                try { File.Delete(keep); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw;
            }
        }
        throw new IOException($"Für „{name}“ war kein freier Ausweichname zu finden – nichts wurde überschrieben.");
    }

    /// <summary>Umfang einer Kopie bzw. Verschiebung für die Fortschrittsanzeige: Einträge und Bytes. Verschieben im Projekt ist ein Umbenennen – dort zählt
    /// jeder oberste Eintrag einmal. Verknüpfungen werden nicht betreten (wie beim Kopieren). Zählt höchstens bis <paramref name="max"/> + 1.</summary>
    public static (int Items, long Bytes) Measure(IReadOnlyList<string> sources, bool copy, CancellationToken ct = default, int max = PlanMaxDefault)
    {
        var items = 0; long bytes = 0;
        var opt = new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = true };
        foreach (var s in sources)
        {
            ct.ThrowIfCancellationRequested();
            if (File.Exists(s)) { items++; if (copy) try { bytes += new FileInfo(s).Length; } catch (IOException) { } continue; }
            if (!Directory.Exists(s)) continue;
            items++;
            if (!copy || IsLink(new DirectoryInfo(s))) continue;
            var todo = new Stack<string>(); todo.Push(s);
            while (todo.Count > 0 && items <= max)
            {
                ct.ThrowIfCancellationRequested();
                foreach (var fi in new DirectoryInfo(todo.Pop()).EnumerateFileSystemInfos("*", opt))
                {
                    if (IsLink(fi)) continue;
                    items++;
                    if (fi is FileInfo f) bytes += f.Length; else todo.Push(fi.FullName);
                }
            }
        }
        return (items, bytes);
    }
}

/// <summary>T-0810: Fortschritt einer Kopie bzw. Verschiebung im Dateibaum – wird im Hintergrund geschrieben und von der Oberfläche gelesen (threadsicher).
/// <see cref="BeforeFile"/> wird vor jeder Datei aufgerufen (im Hintergrund); Tests bremsen damit das Kopieren, um Fortschritt und Abbrechen zu prüfen.</summary>
public sealed class TransferProgress
{
    long _bytes, _bytesTotal; int _items, _itemsTotal; string? _current;
    public long BytesDone => Interlocked.Read(ref _bytes);
    public long BytesTotal => Interlocked.Read(ref _bytesTotal);
    public int ItemsDone => Volatile.Read(ref _items);
    public int ItemsTotal => Volatile.Read(ref _itemsTotal);
    /// <summary>Datei bzw. Eintrag, der gerade dran ist (voller Pfad).</summary>
    public string? Current { get => Volatile.Read(ref _current); set => Volatile.Write(ref _current, value); }
    public Action<string>? BeforeFile { get; init; }
    public void SetTotals(int items, long bytes) { Volatile.Write(ref _itemsTotal, items); Interlocked.Exchange(ref _bytesTotal, bytes); }
    internal void AddBytes(long n) => Interlocked.Add(ref _bytes, n);
    internal void ItemDone() => Interlocked.Increment(ref _items);

    /// <summary>Anteil 0…1 – nach Bytes, wenn bekannt, sonst nach Einträgen.</summary>
    public double Fraction => BytesTotal > 0 ? Math.Clamp((double)BytesDone / BytesTotal, 0, 1) : ItemsTotal > 0 ? Math.Clamp((double)ItemsDone / ItemsTotal, 0, 1) : 0;

    /// <summary>Größe in Alltagswörtern („1,2 GB“).</summary>
    public static string Size(long b)
    {
        var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        return b switch
        {
            < 1024 => b.ToString(de) + " Bytes",
            < 1024L * 1024 => (b / 1024.0).ToString("0.#", de) + " KB",
            < 1024L * 1024 * 1024 => (b / 1024.0 / 1024).ToString("0.#", de) + " MB",
            _ => (b / 1024.0 / 1024 / 1024).ToString("0.##", de) + " GB",
        };
    }

    /// <summary>Zeile für die Anzeige, z. B. „Kopiere 120 von 3 400 Einträgen · 45 MB von 1,2 GB“.</summary>
    public string Line(bool copy)
    {
        var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        var t = $"{(copy ? "Kopiere" : "Verschiebe")} {Math.Min(ItemsDone, Math.Max(ItemsTotal, ItemsDone)).ToString("N0", de)} von {Math.Max(ItemsTotal, ItemsDone).ToString("N0", de)} Einträgen";
        if (copy && BytesTotal > 0) t += $" · {Size(Math.Min(BytesDone, BytesTotal))} von {Size(BytesTotal)}";
        return t;
    }
}
