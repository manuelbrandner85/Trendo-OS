using Trendo.Core.Kreativ;

namespace Trendo.App;

/// <summary>T-0829e: Pfade aus gespeicherten Dokumenten können von anderen stammen. Schon die Frage „gibt es die Datei?“ baut bei einem Netzpfad (\\\\server\\datei) eine Verbindung auf und
/// kann Windows-Anmeldedaten preisgeben. Deshalb wird jeder solche Pfad VOR dem ersten Zugriff geprüft. Was die Person in dieser Sitzung selbst im Dialog wählt, hineinzieht oder ausdrücklich freigibt, ist erlaubt.</summary>
public partial class MainWindow
{
    readonly HashSet<string> _pfadErlaubt = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Darf auf diesen Pfad zugegriffen werden? Rührt die Datei selbst nicht an.</summary>
    internal bool PfadFrei(string? pfad) => PfadLokal(pfad) || pfad is not null && _pfadErlaubt.Contains(pfad);
    /// <summary>Strenger als <see cref="KreativSafe.LocalPath"/>: unter Windows nur mit Laufwerksbuchstaben. Schreibweisen wie „/\server\…“ oder „\??\UNC\server\…“ gelten Windows sonst als vollständig und gingen durch.</summary>
    internal static bool PfadLokal(string? pfad) => KreativSafe.LocalPath(pfad) && (!OperatingSystem.IsWindows() || char.IsAsciiLetter(pfad![0]) && pfad[1] == ':');
    /// <summary>Netzpfad in irgendeiner Schreibweise (nur dafür gibt es „Zugriff erlauben“).</summary>
    internal static bool PfadImNetz(string? pfad) => pfad is { Length: > 2 } && pfad[0] is ('\\' or '/') && pfad[1] is ('\\' or '/') && pfad[2] is not ('?' or '.');
    /// <summary>Von der Person selbst gewählt oder freigegeben (gilt nur für diese Sitzung).</summary>
    internal void PfadErlauben(IEnumerable<string> pfade) { foreach (var p in pfade) { _pfadErlaubt.Add(p); if (Path.IsPathFullyQualified(p)) _pfadErlaubt.Add(Path.GetFullPath(p)); } }
    /// <summary>Dateien, die Trendo in dieser Sitzung selbst geschrieben hat (Ergebnisse, Kopien). Sie dürfen auch in einem Claude-Schritt neu im Dokument stehen.</summary>
    readonly HashSet<string> _pfadTrendo = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>T-0829e2 (B4): Knopf „Zugriff erlauben“ – nur die Person. Auch hier gesperrt, nicht nur am Knopf.</summary>
    internal bool PfadFreigeben(string page, string pfad) { if (NurPersonSperre(page, "Zugriff erlauben")) return false; PfadErlauben([pfad]); return true; }
    /// <summary>T-0829e2 (B4): Nach einem KI-Schritt dürfen nur Pfade im Dokument stehen, die schon da waren, die die Person gewählt oder die Trendo selbst geschrieben hat. Sonst der Grund.</summary>
    internal string? PfadKiCheck(IEnumerable<string> vorher, IEnumerable<string> nachher) =>
        nachher.Except(vorher).Any(p => !_pfadErlaubt.Contains(p) && !_pfadTrendo.Contains(p)) ? "Dateien und ihre Pfade trägt nur die Person selbst ein, über die Dateiauswahl oder durch Hineinziehen. Es wurde nichts geändert." : null;
    internal void PfadPruefen(string? pfad) { if (!PfadFrei(pfad)) throw new InvalidOperationException(PfadGrund(pfad)); }

    static string PfadGrund(string? pfad)
    {
        var p = (pfad ?? "").Replace('/', '\\'); var name = p[(p.LastIndexOf('\\') + 1)..]; if (name.Length == 0) name = "Die Datei";
        if (!PfadImNetz(pfad)) return $"„{name}“ hat keine vollständige Ortsangabe auf diesem Rechner – bitte die Datei neu auswählen.";
        var server = p.TrimStart('\\').Split('\\')[0];
        return $"„{name}“ liegt auf einem anderen Rechner im Netz ({server}). Trendo greift erst darauf zu, wenn du die Datei selbst freigibst oder neu auswählst – nur tun, wenn du den Rechner kennst.";
    }
}
