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
        // Bilder mit KI (T-0829f)
        new("img-delete", "das gezeigte Bild in den Papierkorb legen"),
        new("img-key-delete", "das gezeigte Bild in den Papierkorb legen"),
        // Dateien
        new("fb-delete", "die ausgewählten Dateien in den Papierkorb legen"),
        new("fb-nuke-yes", "die Dateien endgültig löschen"),
        new("fb-paste", "die Dateien hierher verschieben oder kopieren"),
        new("fb-mi-paste", "die Dateien hierher verschieben oder kopieren"),
        new("fb-area-paste", "die Dateien hierher verschieben oder kopieren"),
        new("fb-mi-trash", "die ausgewählten Dateien in den Papierkorb legen"),
        new("fb-item-trash", "die ausgewählten Dateien in den Papierkorb legen"),
        new("fb-undo", "die letzte Dateiaktion zurücknehmen (verschiebt oder löscht Dateien)"),
        new("fb-redo", "die letzte Dateiaktion wiederholen (verschiebt oder löscht Dateien)"),
        new("fb-mi-undo", "die letzte Dateiaktion zurücknehmen (verschiebt oder löscht Dateien)"),
        new("fb-mi-redo", "die letzte Dateiaktion wiederholen (verschiebt oder löscht Dateien)"),
        new("fb-mi-history-*", "mehrere Dateiaktionen zurücknehmen (verschiebt oder löscht Dateien)"),
        // Alltag: Dateien (SYS-02)
        new("ren-apply", "viele Dateien auf einmal umbenennen"),
        new("ren-undo", "das letzte Umbenennen bzw. Ordnen zurücknehmen (benennt Dateien zurück)"),
        new("photo-apply", "die Fotos in Datumsordner verschieben"),
        new("dlsort-apply", "die Downloads in Ordner einsortieren (verschiebt Dateien)"),
        new("dlsort-undo", "das Einsortieren der Downloads zurücknehmen (verschiebt Dateien zurück)"),
        new("zip-conflict-replace", "vorhandene Dateien beim Entpacken bzw. Packen ersetzen"),
        new("trash-yes", "den Papierkorb von Windows endgültig leeren (alles darin ist danach weg)"), // Sys02: Trash.List(WindowsBin(), LinuxTrash()) → Trash.Empty
        // Abläufe (Workflows): „Ausführen“ verschiebt, benennt oder ersetzt Nutzerdateien – zusätzlich zur Ablauf-Freigabe
        new("wf-run-*", "einen Ablauf ausführen, der Dateien verschiebt, umbenennt oder ersetzt"),
        // Sicherheit, Lizenz, Recherche, Programme
        new("for-del-*", "einen Forensik-Fall mit seinen Kopien löschen"),
        new("lic-remove", "die Lizenz von diesem PC entfernen"),
        new("rs-end", "die Recherche-Sitzung mit ihren Notizen und Quellen löschen"),
        new("trendo-prog-restore-*", "ein Programm aus der Sicherung zurückholen (ersetzt den heutigen Stand)"),
        // Kreativ-Suite
        new("suite-rename-ok", "eine Mappe (Ordner) umbenennen"),
        // Speicherplatz
        new("disk-trash-yes", "eine Datei oder einen Ordner in den Papierkorb legen"),
        // Fotoalbum und Fotos ordnen
        new("photo-trash-yes", "ein Foto in den Papierkorb legen"),
        new("photo-dups-yes", "doppelte Fotos in den Papierkorb legen"),
        new("fv-trash-yes", "ausgewählte Fotos der Bibliothek in den Papierkorb legen"), // T-0828b
        new("photos-undo", "das Einsortieren der Fotos zurücknehmen (entfernt Kopien bzw. verschiebt zurück)"),
        new("photos-apply-yes", "die Fotos in Ordner verschieben oder kopieren und umbenennen"),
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
        // H2: bewusst breit – trifft alle „Verwerfen“-Knöpfe der Wiederherstellen-Karten (prog-, letter-, office-, wd-, LinkSlots-Präfixe);
        // neue Verwerfen-Knöpfe nach dem Schema „<präfix>-discard-<n>“ fragen damit automatisch mit
        new("*-discard-*", "eine ungespeicherte Fassung verwerfen (löschen)"),
        new("backup-restore-yes-*", "eine Sicherung zurückspielen (ersetzt die heutigen Dateien)"),
        new("q-restore-*", "eine Datei aus der Quarantäne zurücklegen"),
        new("prog-recover-no", "eine ungespeicherte Fassung verwerfen (löschen)"),
        new("prog-restore-broken-drop", "eine beschädigte Datei verwerfen (löschen)"),
        new("backup-one-yes", "eine Datei aus der Sicherung zurückholen (die heutige Fassung wird ersetzt)"),
        new("trendo-prog-purge-yes-*", "die Daten eines Programms endgültig löschen"),
        new("reset-yes", "alle Einstellungen zurücksetzen (löschen)"),
        new("q-add", "eine Datei in die Quarantäne verschieben"),
        new("btn-src-runtimes-clean", "nicht mehr gebrauchte Laufzeiten löschen"),
        new("wiz-img-write", "das Abbild auf einen USB-Stick schreiben (alles auf dem Stick wird gelöscht)"),
        new("wiz-img-finish", "das heruntergeladene Abbild löschen und Trendo von diesem PC entfernen"), // T-0814: die Karte nannte nur das Abbild
        // Spiele
        new("fp-clean-yes", "alte Spiel-Fassungen löschen"),
        new("game-mixamo-signout", "die Mixamo-Anmeldung auf diesem PC löschen"),
        new("wc-seite-abmelden", "die Wondercraft-Anmeldung auf diesem PC löschen"),
        new("prog-cmd-wc-abmelden", "die Wondercraft-Anmeldung auf diesem PC löschen"),
        new("wc-abmelden", "die Wondercraft-Anmeldung auf diesem PC löschen"), // Befehls-Id im Menüband (Knopf heißt prog-cmd-wc-abmelden)
        // Handy, TV
        new("phone-easy-remove-*", "ein Gerät mit seinen Übertragungsdaten entfernen"),
        new("tv-src-remove-*", "eine TV-Quelle mit ihren Dateien entfernen"),
        // Webdesign
        new("web-seite-loeschen-*", "eine Seite der Website löschen"),
        new("web-sprache-weg-*", "eine Sprache der Website mit ihren Seiten löschen"),
        new("web-uebersetzung-weg-*", "einen Übersetzungsvorschlag löschen"),
        new("web-mod-weg-*", "eine Mod aus der Website entfernen"),
        new("web-supabase-trennen", "die Datenbank-Anbindung aus der Website entfernen"),
        new("web-cms-loeschen-*", "eine Sammlung mit allen Einträgen aus den Inhalten (CMS) der Website löschen"), // T-0814 Korrektur 1: überschreibt cms.trendo.json, kein Papierkorb
        new("web-cms-eintrag-weg-*", "einen Eintrag aus den Inhalten (CMS) der Website löschen"),
        // Dateibaum im Code-Editor und in „Code mit KI“ (T-0809): Rückgängig/Wiederholen und Namenskollision beim Ablegen; Verschieben/Kopieren
        // bestätigt „*-tree-name-ok“ (seit T-0806 immer mit Zustimmung), Ziehen mit der Maus ist für Claude nicht bedienbar
        new("*-tree-undo", "eine Aktion im Dateibaum zurücknehmen (verschiebt, löscht oder holt Dateien zurück)"),
        new("*-tree-redo", "eine Aktion im Dateibaum wiederholen (verschiebt, kopiert oder löscht Dateien)"),
        new("*-tree-undo-nuke-yes", "eine Datei im Projekt endgültig löschen, um eine Aktion zurückzunehmen oder zu wiederholen"),
        new("*-tree-conflict-replace", "eine gleichnamige Datei im Projekt ersetzen (die alte kommt in den Papierkorb)"),
        new("*-tree-conflict-both", "eine Datei im Projekt unter neuem Namen ablegen (beide behalten)"),
        // T-0810: Abbrechen eines laufenden Kopierens/Verschiebens – entfernt die halbe Kopie, schon Erledigtes bleibt (über die Zustimmung, wie alle Baum-Aktionen)
        new("*-tree-progress-cancel", "das laufende Kopieren oder Verschieben im Projekt abbrechen (die halbe Kopie wird entfernt, schon Erledigtes bleibt)"),
        // T-0813: „Speichern unter“ der Programme mit eingetipptem Ort (Feld im Aufklapp-Menü, kein schreibgeschütztes Pfadfeld) – kann eine vorhandene Datei
        // irgendwo auf dem PC ersetzen. Die Karte nennt Ort und Namen (MainWindow.PlatteJetzt); „Speichern“ der eigenen offenen Datei bleibt ohne Rückfrage
        // (bewusste Ausnahme). Pfadfelder auf den Seiten (z. B. Editor „ed-path“) sind schreibgeschützt und nur über die Dateiauswahl der Person füllbar.
        new("prog-saveas", "das Dokument unter dem eingetippten Namen speichern (eine Datei dort wird ersetzt)"),
        // Code mit KI, Claude-Bereich
        new("ca-claude-revert", "die Dateien im Projekt auf den Stand vor Claude zurücksetzen (überschreibt)"),
        new("ca-claude-revert-file", "eine Datei im Projekt auf den Stand vor Claude zurücksetzen (überschreibt)"),
        new("claude-draft-ok-*", "einen Entwurf ins Projekt übernehmen (eine gleichnamige Datei wird ersetzt)"),
        new("claude-chat-del-yes", "einen Chat mit seinen Sicherungskopien löschen"),
        // T-0821a (Sicherheitsprüfung): Systemänderungen der Studios „Autostart aufräumen“ und „Speicher aufräumen“ – nur mit menschlichem Ja
        new("as-ja", "die Autostart-Einträge dieses PCs aus- oder einschalten (ändert die Windows-Registrierung, mit Sicherung)"),
        new("as-s-*-zurueck", "einen gesicherten Autostart-Zustand zurückschreiben (ändert die Windows-Registrierung)"),
        new("dc-ja", "die Dateien im Aufräum-Plan in den Papierkorb legen"),
        new("dc-plan-*-zurueck", "eine Datei aus dem Papierkorb an ihren alten Platz zurücklegen"),
        // T-0821b Geräte & Verbindung: jeder Eingriff am System läuft über die Plan-Karte, gewirkt wird nur mit „Ja, ausführen“ (Ziel = Plan-Titel).
        // Die Seite lehnt diese Knöpfe zusätzlich ab, solange ein KI-Schritt läuft (MainWindow.GtKiSperre) – sie bleiben der Person vorbehalten.
        new("bt-plan-ja", "ein Bluetooth-Gerät mit Windows koppeln oder entkoppeln"),
        new("ds-plan-ja", "am Drucker oder Scanner etwas ausführen (Standarddrucker, Testseite, Auftrag abbrechen oder scannen)"),
        new("fz-plan-ja", "eine Fernverbindung mit Remotedesktop (mstsc) oder ssh starten"),
        new("mc-plan-ja", "ein Board beschreiben, seinen Anschluss öffnen oder Arduino-Dateien laden"), // T-0823b
        new("prog-cmd-fz-import", "neue Verbindungen aus einer Datei (.rdp, SSH-Konfiguration, .json) übernehmen"),
        new("prog-cmd-bt-import", "eine Geräteliste aus einer Datei einlesen"),
        new("prog-cmd-ds-bild", "ein Bild aus einer Datei als Scan-Seite übernehmen"),
        // T-0821c: Dateien synchronisieren und Sicherung & Wiederherstellen (die Seiten nennen Ordnerpaar bzw. Stand über PlatteZiel)
        new("fs-um-yes", "beim letzten Abgleich verschobene Dateien wieder an ihren alten Ort bringen (überschreibt nichts)"),
        new("fs-run-yes", "zwei Ordner nach dem gezeigten Plan abgleichen (kopiert, überschreibt und entfernt Dateien; Altes kommt in den Papierkorb oder Versionsordner)"),
        new("prog-cmd-sb-jetzt", "einen neuen Sicherungsstand in das gewählte Ziel schreiben"),
        new("sb-rueck-yes", "die Dateien aus einem Sicherungsstand zurückspielen (vorhandene nur bei „ersetzen“; die alte Fassung kommt in den Papierkorb)"),
        new("sb-weg-yes", "alte Sicherungsstände entfernen (in den Papierkorb; ohne Papierkorb nur nach Bestätigung endgültig)"),
        new("hs-plan-ja", "ein Gerät im Haus schalten (Licht, Rollladen, Heizung, Türschloss)"), // T-0823a: nur die Person, die Seite lehnt KI-Schritte zusätzlich ab (GtKiSperre)
    ];

    /// <summary>T-0814 Korrektur 2 (M1): Ein Knopf, den die Seite als „Vorfrage“ markiert, zeigt keine eigene Zustimmungskarte. Das gilt nur für Knöpfe,
    /// die hier stehen – jede andere Markierung erkennt die Brücke nicht an und fragt wie sonst (eine falsche Markierung kostet höchstens eine Karte zu viel).
    /// <c>ZweiKlick</c>: der Knopf wirkt erst beim zweiten Klick; nur der ungeschärfte erste Klick ist Vorfrage (Seite markiert ihn mit <c>PlatteScharf</c>),
    /// sonst öffnet der Knopf nur die eigene Rückfrage der Seite (<c>PlatteVorfrage</c>). Die Markierung muss zur Art passen.</summary>
    public sealed record VorfrageKnopf(string Muster, bool ZweiKlick, string Grund);

    public static readonly IReadOnlyList<VorfrageKnopf> VorfrageKnoepfe =
    [
        new("disk-trash", false, "Speicherplatz: zeigt nur „Wirklich in den Papierkorb?“, wirken tut disk-trash-yes"),
        new("photo-trash", false, "Fotoalbum: zeigt nur die Rückfrage, wirken tut photo-trash-yes"),
        new("fv-trash", false, "Fotobibliothek: zeigt nur die Rückfrage, wirken tut fv-trash-yes"), // T-0828b
        new("reset-ask", false, "Programmpflege: zeigt nur die Rückfrage, wirken tut reset-yes"),
        new("fp-clean", false, "Freie Ports: zeigt nur die Rückfrage, wirken tut fp-clean-yes"),
        new("alltag-trash-empty", false, "Alltag › Dateien: zeigt nur die Rückfrage, wirken tut trash-yes"),
        new("tv-src-remove-*", true, "TV: erster Klick macht nur scharf („Wirklich entfernen?“)"),
        new("web-seite-loeschen-*", true, "Webdesign: erster Klick macht nur scharf"),
        new("web-cms-loeschen-*", true, "Webdesign-CMS: erster Klick macht nur scharf"),
        new("web-sprache-weg-*", true, "Webdesign-Sprachen: erster Klick macht nur scharf"),
        new("photo-dups-trash", false, "Fotoalbum (Doppelte): zeigt nur die Rückfrage, wirken tut photo-dups-yes"), // T-0815: vorher zwei Karten für einen Vorgang
        new("trendo-prog-purge-*", false, "Programmpflege: „Endgültig löschen …“ zeigt nur die Rückfrage, wirken tut trendo-prog-purge-yes-*"), // T-0815: vorher zwei Karten
    ];

    static readonly (Regex Rx, bool ZweiKlick)[] VorfrageEinzeln = [.. VorfrageKnoepfe.Select(v => (Muster(v.Muster), v.ZweiKlick))];

    /// <summary>Darf die Vorfrage-Markierung dieses Knopfs die Karte ersetzen? Nur wenn der Name in <see cref="VorfrageKnoepfe"/> steht und die Art passt.</summary>
    /// T-0815: Ein Knopf, der nur die Rückfrage öffnet (keine zwei Klicks), darf selbst nie ein Plattenknopf sein – sonst würde ein wirkender Knopf
    /// über ein passendes Vorfrage-Muster stumm.
    public static bool VorfrageErlaubt(string? name, bool zweiKlick) =>
        !string.IsNullOrEmpty(name) && (zweiKlick || !DiskEffect(name)) && VorfrageEinzeln.Any(v => v.ZweiKlick == zweiKlick && v.Rx.IsMatch(Knopf(name)));

    /// <summary>T-0815: Ein <c>*</c> im Muster steht nur für eine Kennung aus A–Z, a–z, Ziffern, „_“ und „-“ – so werden die veränderlichen Teile wirklich
    /// gebildet (Nummer, Kennung wie „stimme-erika“, Präfix wie „ce“ oder „office-text“). Vorher galt jedes Zeichen außer Leerraum (<c>[^\s]+</c>): ein fremder
    /// Name wie „tv-src-remove-1.ok“ oder „web-cms-loeschen-0/x“ passte dann auch – in der Vorfrage-Liste hieße das „keine eigene Karte“.
    /// Groß/klein gilt im Platzhalter nicht (<c>(?-i:…)</c>), damit keine Unicode-Faltung (z. B. „K“ Kelvin) ein fremdes Zeichen hereinlässt.</summary>
    internal const string Platzhalter = "(?-i:[A-Za-z0-9_-]+)";
    static string MusterText(string m) => Regex.Escape(m).Replace(@"\*", Platzhalter, StringComparison.Ordinal);
    static Regex Muster(string m) => new("^" + MusterText(m) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    /// <summary>T-0815: Passt der Knopfname zum Muster (gleiche Regel wie Zustimmungs- und Vorfrage-Liste)? Für Wächter und Mutationstests.</summary>
    public static bool PasstMuster(string muster, string name) => Muster(muster).IsMatch(name);
    static readonly Regex PlatteRx = new("^(?:" + string.Join("|", PlattenKnoepfe.Select(p => MusterText(p.Muster))) + ")$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly (Regex Rx, string Wirkung)[] PlatteEinzeln = [.. PlattenKnoepfe.Select(p => (Muster(p.Muster), p.Wirkung))]; // H-klein: einmal gebaut

    /// <summary>T-0808 Korrektur S4: Menüleiste im Systemstil spiegelt Knöpfe als „menu-&lt;knopf&gt;“ – der Spiegel hat dieselbe Wirkung wie der Knopf.</summary>
    static string Knopf(string name) => name.StartsWith("menu-", StringComparison.Ordinal) ? name[5..] : name;

    /// <summary>Hat dieser Knopf Wirkung auf der Platte? Zentrale Liste <see cref="PlattenKnoepfe"/> plus der Dateibaum (<see cref="FileOperation"/>).</summary>
    public static bool DiskEffect(string? name) => !string.IsNullOrEmpty(name) && (FileOperation(Knopf(name)) || PlatteRx.IsMatch(Knopf(name)));

    /// <summary>Wirkung in Alltagswörtern für die Zustimmungsfrage („Claude möchte … – erlauben?“); null ohne Plattenwirkung.</summary>
    public static string? DiskEffectText(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        name = Knopf(name);
        if (FileOperation(name)) return name.EndsWith("-tree-rename", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-tree-name-ok", StringComparison.OrdinalIgnoreCase)
            ? "eine Datei im Projekt anlegen, umbenennen, verschieben oder kopieren" : "eine Datei im Projekt löschen";
        foreach (var (rx, wirkung) in PlatteEinzeln)
            if (rx.IsMatch(name)) return wirkung;
        return null;
    }
}
