using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825m: Studios, die Daten, Ordner oder Schlüssel auf diesem PC an eine Kennung im Dokument hängen (Server &amp; Container, Spiele-Server).
/// Eine Kopie, „Speichern unter“ und eine fremde Datei bekommen eine eigene Kennung. Sonst arbeiteten sie mit den Containern, Spielerdaten und Schlüsseln des Originals.
/// Verschieben und Wiederöffnen behalten die Kennung.</summary>
public partial class MainWindow
{
    readonly Dictionary<(string Studio, string Dokument), (string Kennung, string Pfad)> _kennHalter = [];
    readonly Dictionary<(string Dokument, string Alt), string> _kennErsatz = [];

    static bool KennungIn(string datei, string studio, string kennung)
    {
        try { return File.Exists(datei) && (string?)ProgramDocument.Load(datei, studio).Data["kennung"] == kennung; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or FormatException) { return false; }
    }

    /// <summary>Klärt, ob die Kennung wirklich diesem Dokument gehört, und gibt ihm sonst eine neue. Ergebnis: true, wenn die Kennung neu ist.
    /// Die Kennung gehört dem Dokument, wenn kein anderes offenes Dokument sie hält, die gemerkte Datei dazu dieselbe ist oder sie nicht mehr hält,
    /// und der Inhalt ein Stand ist, den dieser PC schon gesehen hat.</summary>
    bool KennungEigen(ProgramDocument d, string key, ServerBesitz besitz)
    {
        var studio = Programs[key].Studio; var k = (string?)d.Data["kennung"] ?? ""; var pfad = d.Path is { } p ? Path.GetFullPath(p) : ""; var stand = EwStand(d);
        var da = _kennHalter.TryGetValue((key, d.Id), out var h) && h.Kennung == k; var neu = false;
        if (!(da && h.Pfad == pfad))
        {
            var alt = besitz.Von(k)?.Pfad;
            var kopie = k.Length == 0 || ProgramDocs(key).Any(x => x != d && _kennHalter.TryGetValue((key, x.Id), out var y) && y.Kennung == k)
                        || alt is not null && (alt.Length > 0 && !(pfad.Length > 0 && ProgramDocument.SameFile(alt, pfad)) && KennungIn(alt, studio, k) || !da && !besitz.Kennt(k, stand));
            if (kopie)
            {
                if (!_kennErsatz.TryGetValue((d.Id, k), out var n)) _kennErsatz[(d.Id, k)] = n = SvKennung();
                var eigen = EwVertraut(d); d.Track(x => x["kennung"] = n); if (eigen) EwVertraut(d); k = n; stand = EwStand(d); neu = true;
            }
            _kennHalter[(key, d.Id)] = (k, pfad);
        }
        besitz.Merken(k, pfad, stand); return neu;
    }
}
