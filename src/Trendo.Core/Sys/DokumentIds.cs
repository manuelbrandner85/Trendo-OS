using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Trendo.Core.Sys.Sichern;

namespace Trendo.Core.Sys;

/// <summary>T-0821i Nachtrag (Sicherheitsprüfung, Befunde 1 und 2): Kennungen aus Programmdokumenten (Ordnerpaare, Sicherungsaufträge, Verbindungen)
/// kommen aus einer Datei, die jeder bearbeiten kann. Sie dürfen nie ungeprüft in einen Datei- oder Ordnernamen. Gültig sind nur Kennungen,
/// wie Trendo sie selbst erzeugt (<c>^[A-Za-z0-9_-]{1,64}\z</c>); alles andere wird beim Laden durch eine feste, gültige Kennung ersetzt.</summary>
public static partial class DokumentIds
{
    [GeneratedRegex(@"^[A-Za-z0-9_-]{1,64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Muster();

    /// <summary>Ist die Kennung so, wie Trendo sie erzeugt (nur Buchstaben a–z, Ziffern, „_“ und „-“, höchstens 64 Zeichen)?</summary>
    public static bool Gueltig(string? id) => id is not null && Muster().IsMatch(id);

    /// <summary>Gültige Kennung unverändert, sonst eine feste Ersatzkennung aus dem SHA-256 der alten (gleiche alte Kennung → gleicher Ersatz,
    /// Verweise wie „Aktiv“ bleiben also stimmig).</summary>
    public static string Sicher(string? id) => Gueltig(id) ? id! : "x" + Hash(id ?? "")[..12];

    /// <summary>Wirft, wenn die Kennung nicht gültig ist – für Stellen, die daraus einen Pfad bilden.</summary>
    public static string Pruefen(string? id) => Gueltig(id) ? id! : throw new InvalidOperationException("Die Kennung in diesem Dokument ist ungültig. Trendo legt damit keine Datei an. Es wurde nichts geändert.");

    /// <summary>Dateiname aus einer Kennung: die ersten 32 Zeichen ihres SHA-256 (nur Hex-Ziffern – kein Pfadzeichen möglich).</summary>
    public static string DateiName(string id) => Hash(Pruefen(id))[..32];

    /// <summary>Voller Pfad von <paramref name="name"/> in <paramref name="ordner"/>. Wirft, wenn er nicht darin bliebe (z. B. „..“, Laufwerk, UNC).</summary>
    public static string Unter(string ordner, string name)
    {
        if (string.IsNullOrWhiteSpace(ordner)) throw new InvalidOperationException("Es ist kein gültiger Ordner gewählt. Es wurde nichts geändert.");
        var o = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ordner));
        var p = Path.GetFullPath(Path.Combine(o, name));
        if (!SicherPfade.Innerhalb(p, o) || string.Equals(Path.TrimEndingDirectorySeparator(p), o, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"„{name}“ läge außerhalb von „{o}“. Trendo schreibt dort nicht. Es wurde nichts geändert.");
        return p;
    }

    static string Hash(string s) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
}
