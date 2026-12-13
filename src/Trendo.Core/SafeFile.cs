namespace Trendo.Core;

/// <summary>Sicheres Ersetzen einer Datei (erst Zwischendatei schreiben, dann darüber verschieben). Virenscanner, Suchindex oder Sicherungsprogramme
/// halten frisch geschriebene Dateien unter Windows manchmal für einen Augenblick fest – dann meldet Windows „Zugriff verweigert“.
/// Statt den Speichervorgang zu verlieren, wartet Trendo kurz und versucht es erneut (zusammen höchstens etwa 5 Sekunden).</summary>
public static class SafeFile
{
    public const int Attempts = 20;

    /// <param name="attempts">T-0828e: weniger Versuche, wo viele Dateien nacheinander drankommen und eine Meldung besser ist als Warten.</param>
    public static void Move(string source, string destination, int attempts = Attempts)
    {
        for (var i = 0; ; i++)
            try { File.Move(source, destination, true); return; }
            catch (Exception e) when ((e is UnauthorizedAccessException || e is IOException and not FileNotFoundException and not DirectoryNotFoundException) && i < attempts - 1)
            { Thread.Sleep(25 * (i + 1)); }
    }

    /// <summary>Ordner umbenennen wie <see cref="Move"/>: Virenschutz oder Suchindex halten frisch angelegte Dateien kurz fest – dann kurz warten und erneut versuchen.</summary>
    public static void MoveDirectory(string source, string destination)
    {
        for (var i = 0; ; i++)
            try { Directory.Move(source, destination); return; }
            catch (Exception e) when ((e is UnauthorizedAccessException || e is IOException and not FileNotFoundException and not DirectoryNotFoundException) && Directory.Exists(source) && !Directory.Exists(destination) && i < Attempts - 1)
            { Thread.Sleep(25 * (i + 1)); }
    }
}
