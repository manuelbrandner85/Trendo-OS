using System.Runtime.InteropServices;

namespace Trendo.Core;

/// <summary>T-0801 (Restpunkt „Pfade über 1024 Zeichen“): echter Endpfad (Junction, symbolische Verknüpfung, subst, Kurzname aufgelöst) auch für sehr lange Pfade.
/// Vorher lasen drei Stellen den Endpfad mit festem Puffer von 1024 Zeichen (<c>WindowsDiskResolver.FinalPath</c>, App <c>FinalPath</c>) bzw. öffneten
/// den Ordner ohne <c>\\?\</c>-Präfix (auch <c>DataLocation</c>). Ab etwa 260 bzw. 1024 Zeichen blieb der Pfad dann unaufgelöst – eine Junction in einem
/// langen Pfad wurde nicht erkannt (Schutz geschützter Ordner, Kinderschreibrechte, Claude-Ordner), bzw. „nicht auflösbar“ gemeldet.
/// Jetzt: <c>\\?\</c> bzw. <c>\\?\UNC\</c> vor dem schon vollständigen Pfad (nur dann, sicher: <see cref="Path.GetFullPath(string)"/> hat ihn normalisiert)
/// und ein Puffer in der Größe, die Windows nennt.</summary>
public static class LangerPfad
{
    /// <summary>Pfad für eine Windows-Datei-API: ab 248 Zeichen mit <c>\\?\</c> (Laufwerk) bzw. <c>\\?\UNC\</c> (Netzwerk). Kurze Pfade bleiben, wie sie sind.</summary>
    public static string FuerApi(string pfad)
    {
        var full = Path.GetFullPath(pfad);
        if (full.Length < 248 || full.StartsWith(@"\\?\", StringComparison.Ordinal) || full.StartsWith(@"\\.\", StringComparison.Ordinal)) return full;
        return full.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + full[2..] : @"\\?\" + full;
    }

    /// <summary><c>\\?\</c> bzw. <c>\\?\UNC\</c> wieder entfernen.</summary>
    public static string OhnePraefix(string s) =>
        s.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + s[8..] : s.StartsWith(@"\\?\", StringComparison.Ordinal) ? s[4..] : s;

    /// <summary>Endpfad eines vorhandenen Ordners oder einer Datei über GetFinalPathNameByHandle (ohne Zugriffsrechte, FILE_FLAG_BACKUP_SEMANTICS),
    /// ohne Längengrenze. Null, wenn Windows den Pfad nicht öffnen kann (dann entscheidet der Aufrufer wie bisher).</summary>
    public static string? Endpfad(string vorhanden)
    {
        if (!OperatingSystem.IsWindows()) return null;
        using var h = CreateFileW(FuerApi(vorhanden), 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
        if (h.IsInvalid) return null;
        var buf = new char[512];
        var n = GetFinalPathNameByHandleW(h, buf, (uint)buf.Length, 0);
        if (n >= buf.Length) { buf = new char[n + 1]; n = GetFinalPathNameByHandleW(h, buf, (uint)buf.Length, 0); } // Windows nennt die nötige Größe
        if (n == 0 || n >= buf.Length) return null;
        return OhnePraefix(new string(buf, 0, (int)n));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetFinalPathNameByHandleW(Microsoft.Win32.SafeHandles.SafeFileHandle h, char[] buffer, uint size, uint flags);
}
