using System.Runtime.InteropServices;

namespace Trendo.Core;

/// <summary>T-0828e: Ist eine Datei oder ein Ordner eine Verknüpfung? Entschieden wird allein am Reparse-Tag aus dem Verzeichniseintrag; das Ziel wird weder
/// gelesen noch geöffnet. Schon das Öffnen kann schaden: Zeigt eine Verknüpfung in einem fremden Ordner auf einen Server, meldet sich Windows dort an.
/// Auf das angezeigte Ziel ist kein Verlass, es darf vom wirklichen abweichen.</summary>
public static class Verknuepfung
{
    /// <summary><c>Daten</c>: gewöhnliche Datei oder gewöhnlicher Ordner, auch Platzhalter von OneDrive. <c>Link</c>: symbolische Verknüpfung oder Junction
    /// (auch ein eingehängtes Laufwerk). <c>Unklar</c>: unbekannte Art oder nicht lesbar – ebenfalls nicht folgen.</summary>
    public enum Art { Daten, Link, Unklar }

    const uint Symlink = 0xA000000C, Junction = 0xA0000003, Cloud = 0x9000001A, OneDrive = 0x80000021, Dedup = 0x80000013, Wof = 0x80000017;

    /// <summary>Art zu einem Reparse-Tag (0 = kein Reparse-Punkt).</summary>
    public static Art Deuten(uint tag) => tag switch
    {
        Symlink or Junction => Art.Link,
        0 or OneDrive or Dedup or Wof => Art.Daten, // Inhalt gehört zur Datei selbst
        _ => (tag & 0xFFFF0FFF) == Cloud ? Art.Daten : Art.Unklar, // IO_REPARSE_TAG_CLOUD, _1 bis _F
    };

    /// <summary>Art eines Eintrags; gibt es ihn nicht, gilt er als <see cref="Art.Daten"/> (dann meldet das Öffnen „nicht gefunden“).</summary>
    public static Art Lesen(string path)
    {
        if (s_test.Value is { } test && test(path) is { } t) return Deuten(t);
        try
        {
            var a = File.GetAttributes(path); // Attribute des Eintrags selbst
            if (!a.HasFlag(FileAttributes.ReparsePoint)) return Art.Daten;
            if (!OperatingSystem.IsWindows()) return Art.Link;
            using var h = FindFirstFileW(LangerPfad.FuerApi(path), out var d);
            return h.IsInvalid ? Art.Unklar : Deuten(((FileAttributes)d.Attributes).HasFlag(FileAttributes.ReparsePoint) ? d.Reserved0 : 0);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return Art.Daten; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return Art.Unklar; }
    }

    /// <summary>Nicht folgen?</summary>
    public static bool Ist(string path) => Lesen(path) != Art.Daten;

    /// <summary>Wirklicher Ort unter Linux wie bei <c>realpath</c>: jeder Teil wird aufgelöst, auch Verknüpfungen in den Zielen. Scheitert das (fehlt, kein Zugriff,
    /// Kreis, mehr als 40 Verknüpfungen), kommt <c>null</c>; wer damit etwas freigibt, muss dann ablehnen. Für Ordner, aus denen gelöscht wird: Den Eintrag selbst
    /// nicht verfolgen, denn gelöscht wird die Verknüpfung (<paramref name="letztenTeil"/> = false).</summary>
    /// <param name="link">Liefert das Ziel einer Verknüpfung, sonst <c>null</c>; Tests setzen eine eigene Tabelle ein.</param>
    public static string? Realpath(string path, bool letztenTeil = true, Func<string, string?>? link = null)
    {
        if (!path.StartsWith('/')) return null;
        link ??= static p => File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint) ? new FileInfo(p).LinkTarget ?? throw new IOException("Verknüpfung nicht lesbar") : null; // GetAttributes wirft, wenn der Eintrag fehlt
        return Folgen(path, "/", '/', letztenTeil, link);
    }

    /// <summary>T-0830: Wohin ein Schreibzugriff wirklich ginge. Anders als bei <see cref="Realpath"/> darf der Rest des Pfades fehlen (neue Datei, neuer Ordner); auch eine Verknüpfung ins Leere zählt mit
    /// ihrem Ziel. <c>null</c> = nicht feststellbar (Kreis, kein Zugriff): Wer damit etwas freigibt, muss ablehnen. Geht auch mit Windows-Pfaden, damit die Regeln dort prüfbar sind.</summary>
    public static string? Zielpfad(string path, Func<string, string?>? link = null)
    {
        var wurzel = path.StartsWith('/') ? "/" : Path.GetPathRoot(path); if (string.IsNullOrEmpty(wurzel)) return null;
        return Folgen(path[wurzel.Length..], wurzel, wurzel == "/" ? '/' : '\\', true, link ?? s_ziele.Value ?? LinkZiel);
    }
    static string? LinkZiel(string p)
    {
        try { return File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint) ? new FileInfo(p).LinkTarget ?? throw new IOException("Verknüpfung nicht lesbar") : null; }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }

    static string? Folgen(string path, string wurzel, char trenner, bool letztenTeil, Func<string, string?> link)
    {
        var teile = path.Split(trenner, StringSplitOptions.RemoveEmptyEntries).ToList(); string? name = null;
        if (!letztenTeil) { if (teile.Count == 0 || teile[^1] is "." or "..") return null; name = teile[^1]; teile.RemoveAt(teile.Count - 1); }
        var offen = new Stack<string>(Enumerable.Reverse(teile)); var fertig = new List<string>(); var schritte = 0;
        try
        {
            while (offen.TryPop(out var teil))
            {
                if (teil == ".") continue;
                if (teil == "..") { if (fertig.Count > 0) fertig.RemoveAt(fertig.Count - 1); continue; } // fertig ist schon aufgelöst, „..“ zählt also vom Ziel aus
                if (link(wurzel + string.Join(trenner, fertig.Append(teil))) is not { } ziel) { fertig.Add(teil); continue; }
                if (ziel.Length == 0 || ++schritte > 40) return null;
                if (ziel.StartsWith(wurzel, StringComparison.OrdinalIgnoreCase)) { fertig.Clear(); ziel = ziel[wurzel.Length..]; } else if (Path.IsPathRooted(ziel)) return null; // anderes Laufwerk (nur Windows)
                foreach (var z in ziel.Split(trenner, StringSplitOptions.RemoveEmptyEntries).Reverse()) offen.Push(z);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
        if (name is not null) fertig.Add(name);
        return wurzel + string.Join(trenner, fertig);
    }

    /// <summary>T-0830: Dateien eines Ordners mit Unterordnern, ohne einer Verknüpfung zu folgen: Sie kann auf einen anderen Rechner zeigen oder im Kreis führen. Verstecktes und Systemdateien bleiben wie bisher außen vor.</summary>
    /// <param name="link">Wird für jede ausgelassene Verknüpfung gerufen.</param>
    public static IEnumerable<FileInfo> Dateien(string dir, Action<string>? link = null)
    {
        var offen = new Stack<DirectoryInfo>([new DirectoryInfo(dir)]); var opt = new EnumerationOptions { IgnoreInaccessible = true };
        while (offen.TryPop(out var d))
        {
            FileSystemInfo[] da; try { da = d.GetFileSystemInfos("*", opt); } catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && d.FullName != new DirectoryInfo(dir).FullName) { continue; } // Unterordner inzwischen weg
            foreach (var e in da)
            {
                if ((e.Attributes.HasFlag(FileAttributes.ReparsePoint) || ImTest) && Ist(e.FullName)) { link?.Invoke(e.FullName); continue; }
                if (e is DirectoryInfo unter) offen.Push(unter); else yield return (FileInfo)e;
            }
        }
    }

    static readonly AsyncLocal<Func<string, string?>?> s_ziele = new();
    /// <summary>Wird der Linux-Weg benutzt? Unter Windows nur im Test (<see cref="ZieleTestweise"/>).</summary>
    internal static bool LinuxWeg => !OperatingSystem.IsWindows() || s_ziele.Value is not null;
    /// <summary>NUR FÜR TESTS: Ziel je Verknüpfung vorgeben (null = keine Verknüpfung). Damit laufen Kinderschutz und geschützte Ordner auch unter Windows über den Linux-Weg.</summary>
    public static IDisposable ZieleTestweise(Func<string, string?> ziel) { s_ziele.Value = ziel; return new ZieleEnde(); }
    sealed class ZieleEnde : IDisposable { public void Dispose() => s_ziele.Value = null; }

    static readonly AsyncLocal<Func<string, uint?>?> s_test = new();
    internal static bool ImTest => s_test.Value is not null;
    /// <summary>NUR FÜR TESTS: Reparse-Tag je Pfad vorgeben (null = echt lesen); symbolische Verknüpfungen anzulegen verlangt unter Windows Sonderrechte.</summary>
    public static IDisposable Testweise(Func<string, uint?> tag) { s_test.Value = tag; return new Ende(); }
    sealed class Ende : IDisposable { public void Dispose() => s_test.Value = null; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
    struct FindData
    {
        public uint Attributes; public long Created, Accessed, Written; public uint SizeHigh, SizeLow, Reserved0, Reserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string ShortName;
    }
    sealed class FindHandle() : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid(true) { protected override bool ReleaseHandle() => FindClose(handle); }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern FindHandle FindFirstFileW(string name, out FindData data);
    [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);
}
