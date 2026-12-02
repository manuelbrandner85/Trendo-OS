using System.Text.RegularExpressions;

namespace Trendo.Core;

/// <summary>T-0808: Knöpfe mit Wirkung auf der Platte (löschen, in den Papierkorb legen, umbenennen, verschieben, überschreiben, endgültig leeren).
/// Eine zentrale, deklarative Liste statt Raten an der Beschriftung: Was hier steht, darf Claude nur mit Zustimmung des Nutzers drücken –
/// über die MCP-Brücke (Zustimmungskarte) wie über den Plan-Weg („Ausführen – ich bin einverstanden“). Eigene Klicks des Nutzers ändern sich nicht.
/// Die Beschriftungsregel (<see cref="ClaudeActions.NeedsConsent"/>) bleibt als zusätzliche Absicherung. Neue Knöpfe mit Plattenwirkung
/// erkennt der Wächtertest <c>T0808PlattenWaechter</c> (Quelltext-Scan) und verlangt einen Eintrag hier.</summary>
public static partial class ClaudeActions
{
    /// <summary>Ein Knopf (Name des Elements, <c>*</c> steht für einen veränderlichen Teil wie eine Nummer) und seine Wirkung in Alltagswörtern –
    /// passt hinter „Claude möchte …“.</summary>
    public sealed record PlattenKnopf(string Muster, string Wirkung);

    /// <summary>Alle Knöpfe mit Wirkung auf der Platte (Stand T-0808, Bestandsaufnahme im Bericht). Der Dateibaum (<c>*-tree-…</c>) steht seit T-0806
    /// in <see cref="FileOperation"/> und zählt mit.</summary>
    public static readonly IReadOnlyList<PlattenKnopf> PlattenKnoepfe =
    [
        // Dateien
        new("fb-delete", "die ausgewählten Dateien in den Papierkorb legen"),
        new("fb-nuke-yes", "die Dateien endgültig löschen"),
        new("fb-paste", "die Dateien hierher verschieben oder kopieren"),
        // Speicherplatz
        new("disk-trash", "eine Datei oder einen Ordner in den Papierkorb legen"),
        new("disk-trash-yes", "eine Datei oder einen Ordner in den Papierkorb legen"),
        // Fotoalbum und Fotos ordnen
        new("photo-trash-yes", "ein Foto in den Papierkorb legen"),
        new("photo-dups-yes", "doppelte Fotos in den Papierkorb legen"),
        new("photos-apply", "die Fotos in Ordner verschieben oder kopieren und umbenennen"),
        // Trendo Musik und Stimmen
        new("ms-delete", "ein Lied in den Papierkorb legen"),
        new("ms-menu-*-delete", "ein Lied in den Papierkorb legen"),
        new("ms-ctx-*-delete", "ein Lied in den Papierkorb legen"),
        new("ov-delete", "deine aufgenommene Stimme löschen"),
        new("vb-del-*", "eine Stimme aus der Stimmenbank löschen"),
        // Videoschnitt
        new("ve-exp-del-*", "ein exportiertes Video in den Papierkorb legen"),
        // Briefe, Wissen, Notizbuch, KI fragen
        new("trash-empty", "den Brief-Papierkorb leeren (alles in den Windows-Papierkorb)"),
        new("wissen-del", "eine Wissensseite in den Papierkorb legen"),
        new("nb-del", "eine Notizbuchseite löschen"),
        new("nb-rename", "eine Notizbuchseite umbenennen"),
        new("ask-history-clear", "den Verlauf von „KI fragen“ löschen"),
        // Programme: ungespeicherte Fassungen, Sicherung, Pflege, Einstellungen
        new("prog-discard-*", "eine ungespeicherte Fassung verwerfen (löschen)"),
        new("prog-recover-no", "eine ungespeicherte Fassung verwerfen (löschen)"),
        new("prog-restore-broken-drop", "eine beschädigte Datei verwerfen (löschen)"),
        new("backup-one-yes", "eine Datei aus der Sicherung zurückholen (die heutige Fassung wird ersetzt)"),
        new("trendo-prog-purge-yes-*", "die Daten eines Programms endgültig löschen"),
        new("reset-yes", "alle Einstellungen zurücksetzen (löschen)"),
        new("q-add", "eine Datei in die Quarantäne verschieben"),
        new("btn-src-runtimes-clean", "nicht mehr gebrauchte Laufzeiten löschen"),
        new("wiz-img-finish", "das heruntergeladene Abbild löschen"),
        // Spiele
        new("fp-clean-yes", "alte Spiel-Fassungen löschen"),
        new("game-mixamo-signout", "die Mixamo-Anmeldung auf diesem PC löschen"),
        // Handy, TV
        new("phone-easy-remove-*", "ein Gerät mit seinen Übertragungsdaten entfernen"),
        new("tv-src-remove-*", "eine TV-Quelle mit ihren Dateien entfernen"),
        // Webdesign
        new("web-seite-loeschen-*", "eine Seite der Website löschen"),
        new("web-sprache-weg-*", "eine Sprache der Website mit ihren Seiten löschen"),
        new("web-uebersetzung-weg-*", "einen Übersetzungsvorschlag löschen"),
        new("web-mod-weg-*", "eine Mod aus der Website entfernen"),
        new("web-supabase-trennen", "die Datenbank-Anbindung aus der Website entfernen"),
        // Code mit KI, Claude-Bereich
        new("ca-claude-revert", "die Dateien im Projekt auf den Stand vor Claude zurücksetzen (überschreibt)"),
        new("ca-claude-revert-file", "eine Datei im Projekt auf den Stand vor Claude zurücksetzen (überschreibt)"),
        new("claude-draft-ok-*", "einen Entwurf ins Projekt übernehmen (eine gleichnamige Datei wird ersetzt)"),
        new("claude-chat-del-yes", "einen Chat mit seinen Sicherungskopien löschen"),
    ];

    static readonly Regex PlatteRx = new("^(?:" + string.Join("|", PlattenKnoepfe.Select(p => Regex.Escape(p.Muster).Replace(@"\*", @"[^\s]+", StringComparison.Ordinal))) + ")$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Hat dieser Knopf Wirkung auf der Platte? Zentrale Liste <see cref="PlattenKnoepfe"/> plus der Dateibaum (<see cref="FileOperation"/>).</summary>
    public static bool DiskEffect(string? name) => !string.IsNullOrEmpty(name) && (FileOperation(name) || PlatteRx.IsMatch(name));

    /// <summary>Wirkung in Alltagswörtern für die Zustimmungsfrage („Claude möchte … – erlauben?“); null ohne Plattenwirkung.</summary>
    public static string? DiskEffectText(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (FileOperation(name)) return name.EndsWith("-tree-rename", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-tree-name-ok", StringComparison.OrdinalIgnoreCase)
            ? "eine Datei im Projekt anlegen oder umbenennen" : "eine Datei im Projekt löschen";
        foreach (var p in PlattenKnoepfe)
            if (Regex.IsMatch(name, "^" + Regex.Escape(p.Muster).Replace(@"\*", @"[^\s]+", StringComparison.Ordinal) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return p.Wirkung;
        return null;
    }
}
