namespace Trendo.Core.Tests;

/// <summary>T-0826e: Kopie eines Programmordners, in dem andere Prozesse gleichzeitig arbeiten dürfen.
/// <para>Anlass: Im Volltest startete eine andere Testklasse LibreOffice aus dem Original (T-0228 E4). LibreOffice legt beim OpenCL-Selbsttest
/// <c>program\opencl\.~lock.cl-test.ods#</c> an und löscht die Datei nach rund zwei Sekunden wieder. Die LibreOffice-Kopie von T-0776 hatte die Datei
/// schon aufgezählt und fand sie danach nicht mehr (<see cref="FileNotFoundException"/>) – zwei echte Tests wurden rot.</para>
/// <list type="bullet">
/// <item>Sperrdateien von LibreOffice (<c>.~lock.*#</c>) werden nie mitkopiert – sie gehören zu einem laufenden fremden Prozess.</item>
/// <item>Eine Datei, die zwischen Aufzählen und Kopieren verschwindet, wird übersprungen und im Ergebnis genannt. „Verschwunden“ heißt: das Kopieren
/// scheitert UND die Quelldatei ist danach (auch nach kurzem Warten) nicht mehr da. Ein verschwundener Unterordner wird ebenso übersprungen.</item>
/// <item>Jeder andere Fehler bricht ab (die Kopie wäre sonst unvollständig): Datei noch da, aber nicht lesbar; Ziel nicht schreibbar; Quelle fehlt ganz.</item>
/// </list></summary>
public static class ProgrammKopie
{
    public sealed record Ergebnis(int Dateien, long Bytes, IReadOnlyList<string> Sperrdateien, IReadOnlyList<string> Verschwunden)
    {
        public string Text => $"{Dateien} Dateien, {Bytes / 1048576.0:0} MB" +
            (Sperrdateien.Count > 0 ? $"; Sperrdateien nicht mitkopiert: {string.Join(", ", Sperrdateien)}" : "") +
            (Verschwunden.Count > 0 ? $"; beim Kopieren verschwunden und übersprungen: {string.Join(", ", Verschwunden)}" : "");
    }

    /// <summary>Eine Ebene, gleiche Auswahl wie <c>Directory.EnumerateFiles</c> (auch versteckte und Systemdateien). Die Einträge tragen Größe und Zeit
    /// aus den Verzeichnisdaten; die Datei wird dafür nicht erneut geöffnet.</summary>
    static readonly EnumerationOptions Eben = new() { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = false };

    /// <summary>Alle Einträge unter <paramref name="ordner"/>, Ordner vor ihrem Inhalt. Eigener Durchlauf statt der rekursiven .NET-Aufzählung: ein
    /// Unterordner, der während des Durchlaufs verschwindet, bricht die rekursive Aufzählung mit „Zugriff verweigert“ ab (Elternordner wird gerade
    /// gelöscht) – hier wird er übersprungen und in <paramref name="verschwunden"/> genannt. Fehlt der Ordner selbst oder ist ein vorhandener
    /// Unterordner nicht lesbar, bleibt es ein Fehler. Verknüpfte Ordner (Reparse-Punkte) werden wie bei .NET nicht durchlaufen.</summary>
    public static IEnumerable<FileSystemInfo> Eintraege(string ordner, List<string>? verschwunden = null)
    {
        var root = new DirectoryInfo(Path.GetFullPath(ordner));
        if (!root.Exists) throw new DirectoryNotFoundException($"Programmordner nicht gefunden: {root.FullName}"); // sofort, nicht erst beim Durchlauf
        return Durchlauf(root, verschwunden);
    }

    static IEnumerable<FileSystemInfo> Durchlauf(DirectoryInfo root, List<string>? verschwunden)
    {
        var queue = new Queue<DirectoryInfo>(); queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var d = queue.Dequeue(); List<FileSystemInfo> items;
            try { items = d.EnumerateFileSystemInfos("*", Eben).ToList(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && d.FullName != root.FullName && Weg(d.FullName, Directory.Exists))
            {
                verschwunden?.Add(Path.GetRelativePath(root.FullName, d.FullName) + Path.DirectorySeparatorChar); continue;
            }
            foreach (var i in items)
            {
                yield return i;
                if (i is DirectoryInfo sub && !sub.Attributes.HasFlag(FileAttributes.ReparsePoint)) queue.Enqueue(sub);
            }
        }
    }

    /// <summary>Sperrdatei von LibreOffice/OpenOffice: <c>.~lock.&lt;Name&gt;#</c>.</summary>
    public static bool IstSperrdatei(string name) => name.StartsWith(".~lock.", StringComparison.Ordinal) && name.EndsWith('#');

    /// <summary>Alle Dateien unter <paramref name="ordner"/> mit Größe und Änderungszeit, ohne Sperrdateien. Verschwindet eine Datei oder ein
    /// Unterordner während des Durchlaufs, fehlt sie im Ergebnis – kein Fehler.</summary>
    public static IEnumerable<FileInfo> Dateien(string ordner) =>
        Eintraege(ordner).OfType<FileInfo>().Where(f => !IstSperrdatei(f.Name));

    /// <summary>Platzbedarf der Kopie (ohne Sperrdateien).</summary>
    public static long Groesse(string ordner) => Dateien(ordner).Sum(f => f.Length);

    /// <summary>Kopiert <paramref name="quelle"/> vollständig nach <paramref name="ziel"/> (Ziel darf noch nicht existieren oder leer sein).
    /// <paramref name="vorJederDatei"/> ist nur für Tests: wird direkt vor dem Kopieren jeder Datei mit deren vollem Pfad aufgerufen.</summary>
    public static Ergebnis Kopiere(string quelle, string ziel, Action<string>? vorJederDatei = null)
    {
        var src = new DirectoryInfo(Path.GetFullPath(quelle));
        var sperr = new List<string>(); var weg = new List<string>(); long bytes = 0; var files = 0;
        var eintraege = Eintraege(src.FullName, weg); // prüft, dass die Quelle da ist, bevor das Ziel entsteht
        Directory.CreateDirectory(ziel);
        foreach (var e in eintraege)
        {
            var rel = Path.GetRelativePath(src.FullName, e.FullName); var to = Path.Combine(ziel, rel);
            if (e is DirectoryInfo) { Directory.CreateDirectory(to); continue; }
            if (IstSperrdatei(e.Name)) { sperr.Add(rel); continue; }
            vorJederDatei?.Invoke(e.FullName);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(e.FullName, to);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && Weg(e.FullName, File.Exists))
            {
                // Quelle ist weg: halbe Zieldatei entfernen (CopyFile räumt meist selbst auf) und weiter
                if (File.Exists(to)) File.Delete(to);
                weg.Add(rel); continue;
            }
            bytes += new FileInfo(to).Length; files++;
        }
        return new Ergebnis(files, bytes, sperr, weg);
    }

    /// <summary>Ist die Datei bzw. der Ordner wirklich weg? Ein gerade gelöschter, aber noch offener Eintrag meldet unter Windows kurz „Zugriff
    /// verweigert“ (Löschen ausstehend) – deshalb bis zu 0,5 s nachsehen. Ist er dann noch da, war der Fehler echt.</summary>
    static bool Weg(string pfad, Func<string, bool> exists)
    {
        for (var i = 0; i < 10; i++)
        {
            if (!exists(pfad)) return true;
            Thread.Sleep(50);
        }
        return false;
    }
}
