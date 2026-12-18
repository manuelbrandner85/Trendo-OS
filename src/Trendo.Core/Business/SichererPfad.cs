namespace Trendo.Core.Business;

/// <summary>T-0820k (W3): gemeinsame Prüfung für Pfade, die aus einem Dokument, einer CSV-Datei oder einer KI-Antwort stammen, bevor Trendo sie liest,
/// zeichnet, startet oder hineinschreibt – nach dem Vorbild von „Spesen.BelegPfad“.
/// Abgewiesen werden: leere oder relative Pfade, Netzwerkpfade (\\rechner\…, //rechner/…), Gerätepfade (\\?\…, \\.\…), Netzlaufwerke,
/// „..“ und „.“ als Pfadteil, Platzhalter (* ?), Doppelpunkte außer nach dem Laufwerksbuchstaben (keine NTFS-Datenströme), Gerätenamen (CON, NUL, COM1 …)
/// und – bei Bildern – jede Endung außer Bildformaten. So kann eine fremde Datei weder eine Verbindung ins Netz auslösen noch ein Programm (.exe, .lnk, .bat) starten.
/// Lange Pfade und Umlaute bleiben erlaubt.</summary>
public static class SichererPfad
{
    /// <summary>Bildformate, die Trendo-Studios lesen und anzeigen.</summary>
    public static readonly IReadOnlyList<string> BildEndungen = [".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif"];

    static readonly string[] Geraetenamen = ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "CLOCK$"];

    /// <summary>Prüft, ob ein Laufwerk ein Netzlaufwerk ist. Austauschbar nur für Tests (auf einem Prüf-PC gibt es kein verbundenes Netzlaufwerk).</summary>
    public static Func<string, bool> IstNetzlaufwerk { get; set; } = Netzlaufwerk;

    static bool Netzlaufwerk(string wurzel)
    {
        try { return new DriveInfo(wurzel).DriveType == DriveType.Network; }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { return true; } // unklar → lieber ablehnen
    }

    /// <summary>Vollständiger Pfad zu einem lokalen Bild – oder null, wenn der Pfad abgewiesen wird. Die Datei muss nicht existieren.</summary>
    public static string? LokalesBild(string? pfad, IReadOnlyCollection<string>? endungen = null) =>
        Grund(pfad, endungen ?? BildEndungen, out var voll) is null ? voll : null;

    /// <summary>Vollständiger Pfad zu einem lokalen Ordner – oder null. Der Ordner muss nicht existieren.</summary>
    public static string? LokalerOrdner(string? pfad) => Grund(pfad, null, out var voll) is null ? voll : null;

    const string NetzText = "Netzwerk- und Gerätepfade (\\\\…) öffnet Trendo hier nicht – bitte eine Datei auf diesem PC wählen.";

    /// <summary>T-0830: Netzwerk- oder Gerätepfad, in jeder Schreibweise: \\rechner, //rechner, /\rechner, \/rechner, \\?\…, \\.\…, \??\… (Schreibweise des Windows-Kerns). Es wird nur der Text betrachtet, nie die Datei.</summary>
    public static bool Netz(string? pfad) => pfad is { Length: >= 2 } p && p[0] is '\\' or '/' && (p[1] is '\\' or '/' || OperatingSystem.IsWindows() && p[1] == '?');

    /// <summary>T-0830: die eine Formprüfung für <see cref="SichererPfad"/>, <c>Dokumentdatei</c> und <c>KreativSafe</c>: ein vollständiger Pfad auf diesem PC, unter Windows also mit Laufwerksbuchstaben.
    /// Alles andere wird abgewiesen, statt gefährliche Schreibweisen einzeln aufzuzählen. Liefert den Grund oder null; die Datei wird nicht angefasst.</summary>
    public static string? Form(string? pfad)
    {
        if (string.IsNullOrWhiteSpace(pfad)) return "Es ist kein Pfad angegeben.";
        if (Netz(pfad)) return NetzText;
        if (!Path.IsPathFullyQualified(pfad)) return "Der Pfad ist unvollständig – bitte eine Datei mit Laufwerk wählen (z. B. C:\\…).";
        if (!OperatingSystem.IsWindows()) return null;
        if (!(char.IsAsciiLetter(pfad[0]) && pfad.Length > 2 && pfad[1] == ':' && pfad[2] is '\\' or '/')) return NetzText;
        if (pfad.IndexOf(':', 2) >= 0) return "Der Pfad enthält einen zweiten Doppelpunkt (Datenstrom) – das öffnet Trendo nicht.";
        return Geraet(pfad) ? "Das ist ein Gerätename, keine Datei." : null;
    }

    /// <summary>CON, NUL, COM1 … als Dateiname, auch mit Endung oder Punkt und Leerzeichen dahinter: Windows öffnet dann das Gerät.</summary>
    static bool Geraet(string pfad)
    {
        var stamm = Path.GetFileName(pfad).Split('.')[0].TrimEnd(' ').ToUpperInvariant();
        return Geraetenamen.Contains(stamm) || stamm.Length == 4 && (stamm.StartsWith("COM", StringComparison.Ordinal) || stamm.StartsWith("LPT", StringComparison.Ordinal)) && stamm[3] is (>= '0' and <= '9') or '¹' or '²' or '³';
    }

    /// <summary>Warum ein Pfad abgewiesen wird (Text für die Meldung) – oder null, wenn er erlaubt ist. <paramref name="endungen"/> = null: jede Endung (Ordner).</summary>
    public static string? Grund(string? pfad, IReadOnlyCollection<string>? endungen, out string voll)
    {
        voll = "";
        var p = (pfad ?? "").Trim();
        if (Form(p) is { } form) return form;
        if (p.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || p.Contains('*') || p.Contains('?')) return "Der Pfad enthält ungültige Zeichen.";
        if (p.IndexOf(':', 2) >= 0) return "Der Pfad enthält einen zweiten Doppelpunkt (Datenstrom) – das öffnet Trendo nicht.";
        if (p.Split('\\', '/').Any(t => t is ".." or ".")) return "Pfade mit „..“ öffnet Trendo hier nicht – bitte die Datei direkt wählen.";
        try
        {
            voll = Path.GetFullPath(p);
            if (voll.StartsWith(@"\\", StringComparison.Ordinal)) return "Netzwerk- und Gerätepfade öffnet Trendo hier nicht.";
            if (Path.GetPathRoot(voll) is not { Length: > 0 } wurzel || IstNetzlaufwerk(wurzel)) return "Das ist ein Netzlaufwerk – bitte eine Datei auf diesem PC wählen.";
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException) { voll = ""; return "Der Pfad ist ungültig."; }
        if (Geraet(voll)) { voll = ""; return "Das ist ein Gerätename, keine Datei."; }
        if (endungen is not null && !endungen.Contains(Path.GetExtension(voll).ToLowerInvariant()))
        { voll = ""; return $"„{Path.GetFileName(voll)}“ ist kein Bild ({string.Join(", ", endungen.Select(x => x.TrimStart('.').ToUpperInvariant()).Distinct())}) – Trendo öffnet hier nur Bilder."; }
        return null;
    }
}
