using System.Runtime.InteropServices;

namespace Trendo.Core;

/// <summary>T-0819 (L7): Ordner, die Windows selbst verwaltet. Der Download-Ordner kann verschoben sein (z. B. auf Laufwerk D: oder in OneDrive) –
/// deshalb fragt Trendo Windows (SHGetKnownFolderPath) statt „Benutzerordner\Downloads“ fest anzunehmen.</summary>
public static class KnownFolders
{
    static readonly Guid DownloadsId = new("374DE290-123F-4565-9164-39C4925E467B");

    [DllImport("shell32.dll")]
    static extern int SHGetKnownFolderPath(ref Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr ppszPath);

    /// <summary>Download-Ordner der angemeldeten Person; ohne Windows oder bei Fehler der übliche Ordner im Benutzerprofil.</summary>
    public static string Downloads()
    {
        var fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        if (!OperatingSystem.IsWindows()) return fallback;
        IntPtr p = IntPtr.Zero;
        try
        {
            var id = DownloadsId;
            if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out p) != 0 || p == IntPtr.Zero) return fallback;
            return Marshal.PtrToStringUni(p) is { Length: > 0 } s ? s : fallback;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return fallback; }
        finally { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
    }
}
