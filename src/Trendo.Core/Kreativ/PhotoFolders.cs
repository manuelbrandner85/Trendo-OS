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

    const string Netz = "Verknüpfung ins Netzwerk", Unklar = "Ziel der Verknüpfung ist nicht sicher bestimmbar";

    /// <summary>Dateien der Ordner samt Unterordnern (ohne versteckte). Erst der normale Baum aller Ordner, dann die Verknüpfungen, deren Ziel noch nicht dabei war.
    /// In Netzordner geht es nur, wenn die Person sie selbst gewählt hat: Verknüpfungen dorthin werden gemeldet, aber nie geöffnet (<see cref="LinkWeg"/>).</summary>
    public static IEnumerable<FileInfo> Files(IEnumerable<string> folders, int depth, PhotoReport? report = null, CancellationToken ct = default, LinkWeg.Quelle? quelle = null)
    {
        var seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var todo = new Stack<(DirectoryInfo Dir, string Real, int Depth, string? Net)>(); var links = new Queue<(FileSystemInfo Link, string Path, int Depth, string? Net)>(); var q = quelle ?? LinkWeg.Windows;
        bool? Link(FileSystemInfo e) // echte Verknüpfung (nicht nur ein Reparse-Punkt wie bei OneDrive)? null = nicht lesbar
        {
            try { return e.Attributes.HasFlag(FileAttributes.ReparsePoint) && (OperatingSystem.IsWindows() ? q.Ziel(e.FullName) : e.LinkTarget) is not null; }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { return null; }
        }
        void Weg(FileSystemInfo e, string why) { if (e is DirectoryInfo) report?.AddFolder(e.FullName, why); else if (e is FileInfo f && Trendo.Core.Sys.MediaLibrary.Pictures.Contains(f.Extension.ToLowerInvariant())) report?.AddPhoto(f.FullName, why); }
        foreach (var f in folders.Reverse())
        {
            var d = new DirectoryInfo(Path.GetFullPath(f));
            // Diese Ordner hat die Person selbst gewählt: hier (und nur hier) wird ohne Vorprüfung geöffnet, auch im Netz
            var real = (OperatingSystem.IsWindows() ? q.Endpfad(d.FullName) : LinkWeg.Aufloesen(d.FullName).Pfad) ?? d.FullName; var net = OperatingSystem.IsWindows() && LinkWeg.ImNetz(real, q) ? real : null;
            if (Link(d) == true && net is null) links.Enqueue((d, d.FullName, 0, null)); else todo.Push((d, real, 0, net));
        }
        while (true)
        {
            while (todo.TryPop(out var at))
            {
                ct.ThrowIfCancellationRequested();
                if (!seenDirs.Add(Path.TrimEndingDirectorySeparator(at.Real))) continue;
                foreach (var e in Read(at.Dir, report, ct))
                {
                    var link = Link(e); var here = Path.Combine(at.Real, e.Name);
                    if (link is null) Weg(e, Unklar);
                    else if (link == true) { if (at.Depth < depth) links.Enqueue((e, here, at.Depth + 1, at.Net)); }
                    else if (e is DirectoryInfo sub)
                    {
                        if (at.Depth >= depth) continue;
                        if (OperatingSystem.IsWindows()) // auch ein Ordner, der selbst keine Verknüpfung ist, kommt erst nach der Netzprüfung auf die Liste
                        {
                            var (lage, fin) = e.Attributes.HasFlag(FileAttributes.ReparsePoint) ? LinkWeg.Aufloesen(here, q, at.Net) : at.Net is null && LinkWeg.ImNetz(here, q) ? (LinkWeg.Lage.Netzwerk, null) : (LinkWeg.Lage.Lokal, here);
                            if (lage != LinkWeg.Lage.Lokal) { Weg(e, lage == LinkWeg.Lage.Netzwerk ? Netz : Unklar); continue; }
                            here = fin ?? here;
                        }
                        todo.Push((sub, here, at.Depth + 1, at.Net));
                    }
                    else if (e is FileInfo file && seenFiles.Add(Path.Combine(at.Real, file.Name))) yield return file;
                }
            }
            if (!links.TryDequeue(out var l)) yield break;
            ct.ThrowIfCancellationRequested();
            // Erst das gespeicherte Ziel lesen, dann öffnen: schon das Öffnen eines Netzziels meldet die Person dort an
            var (wo, ziel) = OperatingSystem.IsWindows() ? LinkWeg.Aufloesen(l.Path, q, l.Net) : LinkWeg.Aufloesen(l.Path);
            if (wo != LinkWeg.Lage.Lokal) { Weg(l.Link, wo == LinkWeg.Lage.Netzwerk ? Netz : Unklar); continue; }
            if (ziel is not { } real) { if (l.Link is DirectoryInfo) report?.AddFolder(l.Link.FullName, "Ziel der Verknüpfung fehlt"); continue; }
            if (l.Link is DirectoryInfo dir) todo.Push((dir, real, l.Depth, l.Net));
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

}
