using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Trendo.Core.Print3D;

/// <summary>T-0819 Sicherheit: Seriennummern der Drucker streng prüfen. Sie kommen aus der Netzsuche (jedes Gerät im Heimnetz kann etwas melden)
/// und landen in Dateinamen (Zertifikat-Pin) und im Geheimnisspeicher – deshalb nur Großbuchstaben und Ziffern, keine Pfadzeichen.
/// Bekannte Seriennummern der Bambu-Drucker sind 15 Zeichen lang (z. B. „01S00C…“); der Bereich 8–20 lässt Luft für andere Modelle.</summary>
public static partial class BambuSerial
{
    [GeneratedRegex("^[A-Z0-9]{8,20}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public static bool IsValid(string? serial) => serial is not null && Pattern().IsMatch(serial);

    /// <summary>Eingabe säubern (Leerzeichen weg, Großbuchstaben) und prüfen. Wirft mit deutscher Meldung, wenn sie nicht wie eine Seriennummer aussieht.</summary>
    public static string Normalize(string? serial)
    {
        var s = (serial ?? "").Trim().ToUpperInvariant();
        return IsValid(s) ? s : throw new ArgumentException("Die Seriennummer besteht aus 8 bis 20 Buchstaben und Ziffern (am Drucker unter Einstellungen → Gerät).");
    }

    /// <summary>Datei für eine Seriennummer in <paramref name="dir"/> – nur, wenn der fertige Pfad wirklich in diesem Ordner bleibt.</summary>
    public static string FileIn(string dir, string prefix, string serial, string ext)
    {
        if (!IsValid(serial)) throw new InvalidOperationException("Ungültige Seriennummer – Trendo legt dafür keine Datei an.");
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(root, prefix + serial + ext));
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || Path.GetDirectoryName(full) + Path.DirectorySeparatorChar != root)
            throw new InvalidOperationException("Der Dateiname für diesen Drucker zeigt aus dem 3D-Druck-Ordner heraus – Trendo bricht ab.");
        return full;
    }
}

/// <summary>T-0819 Sicherheit: Meldet die Netzsuche einen bekannten Drucker unter einer neuen Adresse, darf Trendo sie nicht still übernehmen –
/// ein fremdes Gerät könnte sich sonst als Drucker ausgeben und Verbindung und Zugangscode auf sich ziehen. Hier steht, welche Adressen überhaupt in Frage kommen.</summary>
public static class BambuIpChange
{
    public sealed record Offer(string Serial, string Name, string OldIp, string NewIp);

    /// <summary>Kommt <paramref name="newIp"/> als neue Adresse in Frage? Nur private Heimnetz-Adressen (10/8, 172.16/12, 192.168/16) im selben /24-Netz wie die
    /// bisherige Adresse und wie dieser PC. Loopback nur, wenn auch die alte Adresse Loopback war (Testdrucker auf diesem PC). Rückgabe: null = ok, sonst der Grund.</summary>
    public static string? Reject(string oldIp, string newIp, IEnumerable<string> ownIps)
    {
        if (!IPAddress.TryParse(newIp, out var n) || n.AddressFamily != AddressFamily.InterNetwork) return "keine gültige IPv4-Adresse";
        if (!IPAddress.TryParse(oldIp, out var o) || o.AddressFamily != AddressFamily.InterNetwork) return "die bisherige Adresse ist ungültig";
        if (!PhoneAccess.AllowedAddress(n)) return "keine Adresse im Heimnetz";
        var loop = IPAddress.IsLoopback(n);
        if (loop != IPAddress.IsLoopback(o)) return "keine Adresse im Heimnetz";
        if (!loop && !IsPrivateLan(n)) return "keine private Heimnetz-Adresse";
        if (!n.GetAddressBytes().Take(3).SequenceEqual(o.GetAddressBytes().Take(3))) return "nicht im selben Netz wie bisher";
        if (!loop && !BambuDiscovery.SameNetwork(ownIps, newIp)) return "nicht im selben Netz wie dieser PC";
        return null;
    }

    /// <summary>Private Adressbereiche nach RFC 1918 (ohne Tailscale, ohne Loopback).</summary>
    public static bool IsPrivateLan(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168);
    }
}
