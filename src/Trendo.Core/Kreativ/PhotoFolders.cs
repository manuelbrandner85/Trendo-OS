namespace Trendo.Core.Kreativ;

/// <summary>T-0828e: Was beim Einlesen der Fotobibliothek fehlt und warum. Darf von mehreren Threads gefüllt werden.</summary>
public sealed class PhotoReport
{
    readonly List<(string Path, string Reason)> _photos = [], _folders = [];
    /// <summary>Fotos, die sich nicht lesen ließen.</summary>
    public IReadOnlyList<(string Path, string Reason)> Photos { get { lock (_photos) return [.. _photos]; } }
    /// <summary>Ordner, deren Inhalt fehlt.</summary>
    public IReadOnlyList<(string Path, string Reason)> Folders { get { lock (_folders) return [.. _folders]; } }
    public bool IsEmpty => Photos.Count == 0 && Folders.Count == 0;
    public void AddPhoto(string path, string reason) { lock (_photos) _photos.Add((path, reason)); }
    public void AddFolder(string path, string reason) { lock (_folders) _folders.Add((path, reason)); }

    /// <summary>Ursache in Alltagsworten.</summary>
    public static string Reason(Exception e) => e switch
    {
        UnauthorizedAccessException => "kein Zugriff",
        DirectoryNotFoundException or DriveNotFoundException or FileNotFoundException => "nicht mehr erreichbar",
        _ => (e.HResult & 0xFFFF) switch { 32 or 33 => "in einem anderen Programm geöffnet", 3 or 21 or 55 or 433 or 1006 or 1167 => "nicht mehr erreichbar", 23 or 1117 or 1392 => "Lesefehler auf dem Datenträger", _ => "nicht lesbar" },
    };
}

/// <summary>T-0828e: Dateien in Fotoordnern auflisten, ohne dieselbe Datei über eine Verknüpfung (Junction, symbolische Verknüpfung, SUBST) ein zweites Mal zu liefern.
/// Sonst steht ein einziges Foto zweimal in der Liste, und „die Kopie“ in den Papierkorb zu legen träfe das Original. Platzhalter von OneDrive sind
/// ebenfalls Reparse-Punkte, aber keine Verknüpfungen, und bleiben dabei.</summary>
public static class PhotoFolders
{
    static readonly EnumerationOptions Flat = new() { IgnoreInaccessible = false, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };

    /// <summary>Dateien der Ordner samt Unterordnern (ohne versteckte). Erst der normale Baum aller Ordner, dann die Verknüpfungen, deren Ziel noch nicht dabei war.</summary>
    public static IEnumerable<FileInfo> Files(IEnumerable<string> folders, int depth, PhotoReport? report = null, CancellationToken ct = default)
    {
        var seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var todo = new Stack<(DirectoryInfo Dir, string Real, int Depth)>(); var links = new Queue<(FileSystemInfo Link, int Depth)>();
        foreach (var f in folders.Reverse())
        {
            var d = new DirectoryInfo(Path.GetFullPath(f));
            if (Link(d)) links.Enqueue((d, 0)); else todo.Push((d, Real(d.FullName) ?? d.FullName, 0));
        }
        while (true)
        {
            while (todo.TryPop(out var at))
            {
                ct.ThrowIfCancellationRequested();
                if (!seenDirs.Add(Path.TrimEndingDirectorySeparator(at.Real))) continue;
                foreach (var e in Read(at.Dir, report, ct))
                {
                    if (Link(e)) { if (at.Depth < depth) links.Enqueue((e, at.Depth + 1)); }
                    else if (e is DirectoryInfo sub) { if (at.Depth < depth) todo.Push((sub, Path.Combine(at.Real, sub.Name), at.Depth + 1)); }
                    else if (e is FileInfo file && seenFiles.Add(Path.Combine(at.Real, file.Name))) yield return file;
                }
            }
            if (!links.TryDequeue(out var l)) yield break;
            ct.ThrowIfCancellationRequested();
            // Ziel auflösen; auf ein Netzlaufwerk folgt die Bibliothek keiner Verknüpfung (wie beim Aufnehmen eines Ordners)
            if (Real(l.Link.FullName) is not { } real) { if (l.Link is DirectoryInfo) report?.AddFolder(l.Link.FullName, "Ziel der Verknüpfung fehlt"); continue; }
            if (real.StartsWith(@"\\", StringComparison.Ordinal)) { report?.AddFolder(l.Link.FullName, "Verknüpfung ins Netzwerk"); continue; }
            if (l.Link is DirectoryInfo dir) todo.Push((dir, real, l.Depth));
            else if (l.Link is FileInfo link && seenFiles.Add(real)) yield return link;
        }
    }

    static List<FileSystemInfo> Read(DirectoryInfo dir, PhotoReport? report, CancellationToken ct)
    {
        var res = new List<FileSystemInfo>();
        try { foreach (var e in dir.EnumerateFileSystemInfos("*", Flat)) { ct.ThrowIfCancellationRequested(); res.Add(e); } }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { report?.AddFolder(dir.FullName, PhotoReport.Reason(e)); }
        return res;
    }

    /// <summary>Echte Verknüpfung (nicht nur ein Reparse-Punkt wie bei OneDrive)?</summary>
    static bool Link(FileSystemInfo e)
    {
        try { return e.Attributes.HasFlag(FileAttributes.ReparsePoint) && e.LinkTarget is not null; }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { return false; }
    }

    static string? Real(string path) => OperatingSystem.IsWindows() ? LangerPfad.Endpfad(path)
        : Directory.Exists(path) ? Directory.ResolveLinkTarget(path, true)?.FullName ?? path : File.ResolveLinkTarget(path, true)?.FullName ?? path;
}
