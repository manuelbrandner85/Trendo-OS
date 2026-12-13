namespace Trendo.Core.Kreativ;

/// <summary>T-0828e: Was beim Einlesen der Fotobibliothek fehlt und warum. Darf von mehreren Threads gefüllt werden.</summary>
public sealed class PhotoReport
{
    readonly List<(string Path, string Reason)> _photos = [], _folders = []; readonly List<(string Path, bool Folder)> _links = [];
    /// <summary>Fotos, die sich nicht lesen ließen.</summary>
    public IReadOnlyList<(string Path, string Reason)> Photos { get { lock (_photos) return [.. _photos]; } }
    /// <summary>Ordner, deren Inhalt fehlt.</summary>
    public IReadOnlyList<(string Path, string Reason)> Folders { get { lock (_folders) return [.. _folders]; } }
    /// <summary>Verknüpfungen, denen nicht gefolgt wurde (Ordner, Bilder und Seitendateien; andere Dateien zählen nicht).</summary>
    public IReadOnlyList<(string Path, bool Folder)> Links { get { lock (_links) return [.. _links]; } }
    public bool IsEmpty => Lines().Count == 0;
    public void AddPhoto(string path, string reason) { lock (_photos) _photos.Add((path, reason)); }
    public void AddFolder(string path, string reason) { lock (_folders) _folders.Add((path, reason)); }

    public void AddLink(string path, bool folder) { if (folder || PhotoFolders.Picture(path) || PhotoFolders.Sidecar(path)) lock (_links) _links.Add((path, folder)); }

    /// <summary>Hinweise für die Oberfläche, eine Zeile je Ursache; leer, wenn nichts fehlt. Seitendateien stehen am Foto selbst.</summary>
    public List<string> Lines()
    {
        static string Namen(IReadOnlyList<string> l) => string.Join(", ", l.Take(3).Select(x => $"„{x}“")) + (l.Count > 3 ? $" und {l.Count - 3:N0} weitere" : "");
        var res = new List<string>(); var dirs = Links.Where(x => x.Folder).Select(x => Path.GetFileName(x.Path)).ToList(); var files = Links.Where(x => !x.Folder && PhotoFolders.Picture(x.Path)).Select(x => Path.GetFileName(x.Path)).ToList();
        foreach (var g in Photos.GroupBy(x => x.Reason).OrderByDescending(g => g.Count())) res.Add($"{g.Count():N0} {(g.Count() == 1 ? "Foto fehlt" : "Fotos fehlen")} hier ({g.Key}): {Namen(g.Select(x => Path.GetFileName(x.Path)).ToList())}");
        foreach (var g in Folders.GroupBy(x => x.Reason)) res.Add($"{g.Count():N0} {(g.Count() == 1 ? "Ordner fehlt" : "Ordner fehlen")} hier ({g.Key}): {Namen(g.Select(x => x.Path).ToList())}");
        if (dirs.Count > 0) res.Add((dirs.Count == 1 ? "Verknüpfter Ordner übersprungen. Füge ihn direkt als Ordner hinzu, wenn du ihn sehen willst: " : $"{dirs.Count:N0} verknüpfte Ordner übersprungen. Füge sie direkt als Ordner hinzu, wenn du sie sehen willst: ") + Namen(dirs));
        if (files.Count > 0) res.Add((files.Count == 1 ? "Verknüpftes Foto übersprungen. Füge den Ordner hinzu, in dem es wirklich liegt: " : $"{files.Count:N0} verknüpfte Fotos übersprungen. Füge den Ordner hinzu, in dem sie wirklich liegen: ") + Namen(files));
        return res;
    }

    /// <summary>Ursache in Alltagsworten.</summary>
    public static string Reason(Exception e) => e switch
    {
        UnauthorizedAccessException => "kein Zugriff",
        DirectoryNotFoundException or DriveNotFoundException or FileNotFoundException => "nicht mehr erreichbar",
        _ => (e.HResult & 0xFFFF) switch { 32 or 33 => "in einem anderen Programm geöffnet", 3 or 21 or 55 or 433 or 1006 or 1167 => "nicht mehr erreichbar", 23 or 1117 or 1392 => "Lesefehler auf dem Datenträger", _ => "nicht lesbar" },
    };
}

/// <summary>T-0828e: Dateien in Fotoordnern auflisten. Verknüpfungen innerhalb eines Ordners (symbolische und Junctions) wird nicht gefolgt: Sonst stünde ein
/// Foto zweimal da und „die Kopie“ in den Papierkorb zu legen träfe das Original, oder ein Link führte ungefragt auf einen fremden Server. Sie werden gemeldet;
/// wer den Inhalt sehen will, fügt den Ordner direkt hinzu. Platzhalter von OneDrive sind keine Verknüpfungen und bleiben.</summary>
public static class PhotoFolders
{
    static readonly EnumerationOptions Flat = new() { IgnoreInaccessible = false, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };

    /// <summary>Dateien der Ordner samt Unterordnern (ohne versteckte). Die angegebenen Ordner selbst hat die Person gewählt, sie dürfen eine Verknüpfung oder ein
    /// Netzordner sein. Überschneiden sie sich, kommt jede Datei einmal.</summary>
    public static IEnumerable<FileInfo> Files(IEnumerable<string> folders, int depth, PhotoReport? report = null, CancellationToken ct = default)
    {
        var seen = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal); var todo = new Stack<(DirectoryInfo Dir, string Real, int Depth)>();
        foreach (var f in folders.Reverse()) { var d = new DirectoryInfo(Path.GetFullPath(f)); todo.Push((d, Real(d.FullName), 0)); }
        while (todo.TryPop(out var at))
        {
            ct.ThrowIfCancellationRequested();
            if (!seen.Add(Path.TrimEndingDirectorySeparator(at.Real))) continue;
            foreach (var e in Read(at.Dir, report, ct))
            {
                // „Ordner.“ neben „Ordner“: Windows öffnet beim zweiten Zugriff den Namen ohne Punkt, also vielleicht eine Verknüpfung
                var art = OperatingSystem.IsWindows() && e.Name[^1] is '.' or ' ' ? Verknuepfung.Art.Unklar : e.Attributes.HasFlag(FileAttributes.ReparsePoint) || Verknuepfung.ImTest ? Verknuepfung.Lesen(e.FullName) : Verknuepfung.Art.Daten;
                if (art == Verknuepfung.Art.Link) report?.AddLink(e.FullName, e is DirectoryInfo);
                else if (art == Verknuepfung.Art.Unklar) { const string why = "unbekannte Art von Eintrag, vorsichtshalber ausgelassen"; if (e is DirectoryInfo) report?.AddFolder(e.FullName, why); else if (Picture(e.FullName)) report?.AddPhoto(e.FullName, why); else if (Sidecar(e.FullName)) report?.AddLink(e.FullName, false); }
                else if (e is FileInfo file) yield return file;
                else if (e is DirectoryInfo sub && at.Depth < depth) todo.Push((sub, Path.Combine(at.Real, sub.Name), at.Depth + 1));
            }
        }
    }

    internal static bool Picture(string f) => Trendo.Core.Sys.MediaLibrary.Pictures.Contains(Path.GetExtension(f).ToLowerInvariant());
    internal static bool Sidecar(string f) => Path.GetExtension(f).Equals(".xmp", StringComparison.OrdinalIgnoreCase);

    static List<FileSystemInfo> Read(DirectoryInfo dir, PhotoReport? report, CancellationToken ct)
    {
        var res = new List<FileSystemInfo>();
        try { foreach (var e in dir.EnumerateFileSystemInfos("*", Flat)) { ct.ThrowIfCancellationRequested(); res.Add(e); } }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { report?.AddFolder(dir.FullName, PhotoReport.Reason(e)); }
        return res;
    }

    /// <summary>Echter Ort eines gewählten Ordners (Junction, SUBST), damit zwei Wege zum selben Ordner nicht doppelt zählen.</summary>
    static string Real(string root) => OperatingSystem.IsWindows() ? LangerPfad.Endpfad(root) ?? root : Directory.Exists(root) ? Directory.ResolveLinkTarget(root, true)?.FullName ?? root : root;
}
