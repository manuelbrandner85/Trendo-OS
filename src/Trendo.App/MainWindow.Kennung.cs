using System.Security.Cryptography;
using System.Text;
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

    /// <summary>T-0825n: Studios, deren Dokumente beim Speichern ein Merkmal bekommen.</summary>
    static bool KennungStudio(string studio) => studio is ServerStudio or SpielserverStudio;
    const string MerkmalFeld = "trendoEigen";
    byte[] KennungSchluessel { get { var s = _core.Secrets.Get("trendo-kennung-merkmal"); if (s is not { Length: > 0 }) _core.Secrets.Set("trendo-kennung-merkmal", s = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))); return Convert.FromBase64String(s); } }
    /// <summary>Merkmal über Studio, Kennung und Inhalt, mit einem Schlüssel, der nur auf diesem PC liegt. Eine fremde oder außerhalb von Trendo geänderte Datei hat kein gültiges.</summary>
    string KennungMerkmal(ProgramDocument d) => Convert.ToHexStringLower(HMACSHA256.HashData(KennungSchluessel, Encoding.UTF8.GetBytes(d.Studio + "|" + ((string?)d.Data["kennung"] ?? "") + "|" + EwStand(d))));
    /// <summary>T-0825n: Jeder Speicherweg geht über <see cref="DocSave"/> und setzt hier das Merkmal. Damit bleibt ein eigenes Dokument eigen, auch wenn es ohne Anzeige geändert und gespeichert wurde.</summary>
    void KennungMarkieren(ProgramDocument d)
    {
        // Ein eigenes Projekt bleibt eigen, auch wenn der gespeicherte Stand nie angezeigt wurde
        if (_ewEigen.TryGetValue(d, out var h) && h.Contains(d.Herkunft)) EwBuch.Merken(EwStand(d));
        if (!KennungStudio(d.Studio)) return; var m = KennungMerkmal(d); if ((string?)d.Meta[MerkmalFeld] != m) d.Meta[MerkmalFeld] = m;
    }
    bool KennungMarkiert(ProgramDocument d) => (string?)d.Meta[MerkmalFeld] is { Length: 64 } m && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(m), Encoding.ASCII.GetBytes(KennungMerkmal(d)));

    /// <summary>Klärt, ob die Kennung wirklich diesem Dokument gehört, und gibt ihm sonst eine neue. Ergebnis: true, wenn die Kennung neu ist; <paramref name="vorher"/> ist dann die alte.
    /// Die Kennung gehört dem Dokument, wenn kein anderes offenes Dokument sie hält, die gemerkte Datei dazu dieselbe ist oder sie nicht mehr hält,
    /// und Trendo die Datei so gespeichert hat (Merkmal) oder den Inhalt schon gesehen hat.</summary>
    bool KennungEigen(ProgramDocument d, string key, ServerBesitz besitz) => KennungEigen(d, key, besitz, out _);
    bool KennungEigen(ProgramDocument d, string key, ServerBesitz besitz, out string vorher)
    {
        var studio = Programs[key].Studio; var k = (string?)d.Data["kennung"] ?? ""; var pfad = d.Path is { } p ? Path.GetFullPath(p) : ""; var stand = EwStand(d);
        var da = _kennHalter.TryGetValue((key, d.Id), out var h) && h.Kennung == k; var neu = false; vorher = k;
        if (!(da && h.Pfad == pfad))
        {
            var alt = besitz.Von(k)?.Pfad;
            var kopie = k.Length == 0 || ProgramDocs(key).Any(x => x != d && _kennHalter.TryGetValue((key, x.Id), out var y) && y.Kennung == k)
                        || alt is not null && (alt.Length > 0 && !(pfad.Length > 0 && ProgramDocument.SameFile(alt, pfad)) && KennungIn(alt, studio, k) || !da && !besitz.Kennt(k, stand) && !KennungMarkiert(d));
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
