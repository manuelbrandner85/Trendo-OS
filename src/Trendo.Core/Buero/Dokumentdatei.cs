using Trendo.Core.Business;

namespace Trendo.Core.Buero;

/// <summary>T-0829a2 (Sicherheitsprüfung): Einziger Weg von einem Pfad, der in einer Bewerbung oder Karte steht, zur Datei. Solche Dokumente kommen auch von anderen,
/// und schon die Frage, ob es „\\rechner\freigabe\foto.jpg“ gibt, meldet Windows bei diesem Rechner an. Geprüft wird mit <see cref="SichererPfad"/> (Netzwerk-, Geräte- und
/// unvollständige Pfade, Netzlaufwerke, „..“, Datenströme, Endung) und danach jeder Teil des Pfades mit <see cref="Verknuepfung"/>: Eine Junction oder symbolische
/// Verknüpfung kann woanders hinführen. Erst ein hier freigegebener Pfad darf geöffnet oder auch nur gesucht werden. Der Pfad im Dokument bleibt in jedem Fall stehen.</summary>
public static class Dokumentdatei
{
    /// <summary>Ordner, über die Windows und Trendo ohnehin laufen. Liegt das Benutzerprofil selbst hinter einer Junction (verschobenes Profil), ist das kein Grund zur Ablehnung.</summary>
    static readonly HashSet<string> Eigene = new(new[] { Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.LocalApplicationData }.SelectMany(f => Teile(Environment.GetFolderPath(f))), StringComparer.OrdinalIgnoreCase);

    /// <summary>Alle Teilpfade von außen nach innen, ohne das Laufwerk: C:\a, C:\a\b …</summary>
    static IEnumerable<string> Teile(string voll)
    {
        var l = new List<string>();
        for (var p = voll; p is { Length: > 0 } && Path.GetDirectoryName(p) is { } eltern; p = eltern) l.Add(p);
        l.Reverse(); return l;
    }

    /// <summary>Warum Trendo die Datei nicht anfasst (ganzer Satz für die Meldung) – oder null, wenn der Pfad erlaubt ist. Die Datei muss nicht vorhanden sein.</summary>
    /// <param name="endungen">null = jede Endung.</param>
    public static string? Grund(string? pfad, IReadOnlyCollection<string>? endungen, out string voll)
    {
        voll = ""; var p = Fremdpfad.Ohne(pfad ?? "").Trim();
        if (SichererPfad.Grund(p, endungen, out var v) is { } g)
            return Path.IsPathFullyQualified(p) && (p[0] is '\\' or '/' && p.Length > 1 && p[1] is '\\' or '/' || Path.GetPathRoot(p) is { } w && SichererPfad.IstNetzlaufwerk(w))
                ? "Die Datei liegt nicht auf diesem PC. " + Rat : g;
        // von außen nach innen: hinter einer Verknüpfung wird nichts mehr angefasst
        if (Teile(v).Any(t => !Eigene.Contains(t) && Verknuepfung.Ist(t))) return "Der Pfad führt über eine Verknüpfung, dahinter kann ein anderer Rechner stecken. " + Rat;
        voll = v; return null;
    }
    const string Rat = "Trendo öffnet sie deshalb nicht von selbst. Füge sie neu ein, dann legt Trendo eine Kopie auf diesem PC an.";

    /// <summary>Wie <see cref="Grund(string?, IReadOnlyCollection{string}?, out string)"/> für ein Bild.</summary>
    public static string? BildGrund(string? pfad) => Grund(pfad, SichererPfad.BildEndungen, out _);
    /// <summary>T-0830: Freigegebener Pfad eines Bildes, das es auch gibt – oder null. Erst prüfen, dann nach der Datei fragen.</summary>
    public static string? VorhandenesBild(string? pfad) => Bild(pfad) is { } v && File.Exists(v) ? v : null;
    /// <summary>Freigegebener Pfad eines Bildes oder null.</summary>
    public static string? Bild(string? pfad) => Grund(pfad, SichererPfad.BildEndungen, out var voll) is null ? voll : null;
}
