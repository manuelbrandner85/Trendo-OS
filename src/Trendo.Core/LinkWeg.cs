using System.Runtime.InteropServices;

namespace Trendo.Core;

/// <summary>T-0828e: Wohin führt eine Verknüpfung – ohne sie dabei zu öffnen? Wer ein Ziel öffnet, verbindet sich bereits: Zeigt ein Link in einem fremden
/// Ordner auf <c>\\server\x</c>, meldet sich Windows dort mit dem Konto der Person an. Deshalb wird die Kette hier Schritt für Schritt aus den lokalen
/// Daten der Verknüpfungen gelesen, auch in Zwischenordnern. Erst wenn jeder Schritt lokal ist, darf <see cref="LangerPfad.Endpfad"/> öffnen.</summary>
public static class LinkWeg
{
    public enum Lage { Lokal, Netzwerk, Unklar }

    /// <param name="Ziel">Gespeichertes Ziel einer Verknüpfung, null = keine Verknüpfung; folgt ihr nicht.</param>
    /// <param name="Netzlaufwerk">Ist das Laufwerk („N:\“) ein Netzlaufwerk?</param>
    /// <param name="Endpfad">Öffnet den Pfad und nennt den echten Ort (null = nicht erreichbar). Tests setzen Ersatz ein.</param>
    public sealed record Quelle(Func<string, string?> Ziel, Func<string, bool> Netzlaufwerk, Func<string, string?> Endpfad);

    public static readonly Quelle Windows = new(ZielLesen, d => GetDriveTypeW(d) == 4, LangerPfad.Endpfad);
    const int MaxSchritte = 40;

    /// <summary>Echter Ort von <paramref name="pfad"/>. <c>Lokal</c> mit null: Ziel fehlt. Bei <c>Netzwerk</c> und <c>Unklar</c> wurde nichts geöffnet,
    /// außer die zweite Prüfung am Endpfad fand das Netz.</summary>
    /// <param name="erlaubt">Netzordner, den die Person selbst gewählt hat (echter Pfad); darunter ist das Netz in Ordnung.</param>
    public static (Lage Lage, string? Pfad) Aufloesen(string pfad, Quelle? quelle = null, string? erlaubt = null)
    {
        if (!OperatingSystem.IsWindows() && quelle is null)
            return (Lage.Lokal, Directory.Exists(pfad) ? Directory.ResolveLinkTarget(pfad, true)?.FullName ?? pfad : File.Exists(pfad) ? File.ResolveLinkTarget(pfad, true)?.FullName ?? pfad : null);
        var q = quelle ?? Windows; var (lage, lokal) = Verfolgen(pfad, q, erlaubt); if (lage != Lage.Lokal) return (lage, null);
        if (q.Endpfad(lokal!) is not { Length: > 0 } fin) return (Lage.Lokal, null);
        return ImNetz(fin, q) && !Unter(fin, erlaubt) ? (Lage.Netzwerk, null) : (Lage.Lokal, fin);
    }

    /// <summary>Nur lesen, nie öffnen: alle Verknüpfungen im Pfad ersetzen.</summary>
    public static (Lage Lage, string? Pfad) Verfolgen(string pfad, Quelle q, string? erlaubt = null)
    {
        var full = LangerPfad.OhnePraefix(Path.GetFullPath(pfad));
        for (var schritt = 0; schritt <= MaxSchritte; schritt++)
        {
            var frei = Unter(full, erlaubt); if (!frei && ImNetz(full, q)) return (Lage.Netzwerk, null);
            var cur = frei ? Path.TrimEndingDirectorySeparator(erlaubt!) : Path.GetPathRoot(full) ?? ""; if (!frei && !Laufwerk(cur)) return (Lage.Unklar, null);
            var teile = full[Math.Min(cur.Length, full.Length)..].Split('\\', StringSplitOptions.RemoveEmptyEntries); string? neu = null;
            for (var i = 0; i < teile.Length && neu is null; i++)
            {
                var next = Path.Combine(cur, teile[i]); string? ziel;
                try { ziel = q.Ziel(next); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return (Lage.Unklar, null); }
                if (ziel is null) { cur = next; continue; }
                var (lage, abs) = Deuten(ziel, cur); if (lage != Lage.Lokal) return (lage, null);
                if (abs is null) { cur = next; continue; } // als Ordner eingehängtes Laufwerk
                neu = Path.GetFullPath(Path.Combine([abs, .. teile[(i + 1)..]]));
            }
            if (neu is null) return (Lage.Lokal, cur);
            full = neu;
        }
        return (Lage.Unklar, null); // Kreis oder absichtlich lange Kette
    }

    /// <summary>Gespeichertes Ziel als vollständiger Pfad; relative Ziele gelten ab dem Ordner der Verknüpfung. Alles, was kein gewöhnlicher Pfad ist: unklar.</summary>
    static (Lage, string?) Deuten(string ziel, string ordner)
    {
        var z = ziel.Replace('/', '\\'); var nt = false;
        foreach (var p in new[] { @"\??\", @"\\?\", @"\\.\" }) if (z.StartsWith(p, StringComparison.Ordinal)) { z = z[p.Length..]; nt = true; break; }
        if (nt && z.StartsWith(@"UNC\", StringComparison.OrdinalIgnoreCase) || z.StartsWith(@"\\", StringComparison.Ordinal)) return (Lage.Netzwerk, null);
        if (nt && System.Text.RegularExpressions.Regex.IsMatch(z, @"^Volume\{[0-9A-Fa-f-]{36}\}\\?$")) return (Lage.Lokal, null);
        if (Laufwerk(z)) return (Lage.Lokal, z);
        if (nt || z.Length == 0 || z[0] == '\\' || z.Contains(':')) return (Lage.Unklar, null); // z. B. \Device\Mup\server: auch das wäre das Netz
        return (Lage.Lokal, Path.Combine(ordner, z));
    }

    static bool Laufwerk(string p) => p.Length >= 3 && char.IsAsciiLetter(p[0]) && p[1] == ':' && p[2] == '\\';
    /// <summary>Netzwerkpfad oder Netzlaufwerk?</summary>
    public static bool ImNetz(string p, Quelle q) => p.StartsWith(@"\\", StringComparison.Ordinal) || Laufwerk(p) && q.Netzlaufwerk(p[..3]);
    static bool Unter(string p, string? ordner) => ordner is { Length: > 0 } && Path.TrimEndingDirectorySeparator(ordner) is var o && (p.Equals(o, StringComparison.OrdinalIgnoreCase) || p.StartsWith(o.EndsWith('\\') ? o : o + "\\", StringComparison.OrdinalIgnoreCase));

    /// <summary>Ziel aus den lokalen Daten der Verknüpfung. .NET nimmt die Vorsilbe <c>\??\</c> weg; was danach wie ein relativer Name aussieht, aber ein
    /// Gerätename von Windows ist (GLOBALROOT, Volume{…}), bekommt sie hier zurück – sonst gälte ein Umweg ins Netz als Unterordner.</summary>
    static string? ZielLesen(string p)
    {
        FileAttributes a;
        try { a = File.GetAttributes(p); } catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return null; }
        if (!a.HasFlag(FileAttributes.ReparsePoint)) return null;
        var z = (a.HasFlag(FileAttributes.Directory) ? (FileSystemInfo)new DirectoryInfo(p) : new FileInfo(p)).LinkTarget;
        if (z is null || z.Length == 0 || Laufwerk(z) || z[0] is '\\' or '/' || z[0] == '.') return z;
        var erster = z.Split('\\', '/')[0];
        return erster.Equals("GLOBALROOT", StringComparison.OrdinalIgnoreCase) || erster.StartsWith("Volume{", StringComparison.OrdinalIgnoreCase) || QueryDosDeviceW(erster, new char[1024], 1024) > 0 || Marshal.GetLastWin32Error() == 122 ? @"\??\" + z : z;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern uint GetDriveTypeW(string root);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint QueryDosDeviceW(string name, char[] buffer, uint size);
}
