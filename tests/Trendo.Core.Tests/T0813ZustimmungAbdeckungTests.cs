using System.Text;
using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0813 Punkt 1/3: Bestandsaufnahme „Zustimmung Ende-zu-Ende“ als Daten. Jede Aktion mit Plattenwirkung, die Claude über die Brücke auslösen kann
/// (zentrale Liste <see cref="ClaudeActions.PlattenKnoepfe"/>, Dateibaum-Muster, zustandsabhängige Fälle und die Claude-Werkzeuge), steht hier mit Bereich,
/// Wirkung und dem Ende-zu-Ende-Test (App-Test über den echten Claude-Weg: Brücke → Zustimmungskarte → Nein/Ja) – oder ehrlich als OFFEN, AUSNAHME,
/// PERSON (die Person wählt selbst in der Dateiauswahl) bzw. NICHT ERREICHBAR (Claude hat dafür kein Werkzeug).
/// <para>Der Wächter wird rot, wenn eine neue Aktion in die Liste kommt, ohne hier zu stehen, wenn ein Eintrag hier nicht mehr in der Liste ist, oder wenn ein
/// genannter Test fehlt bzw. das Element gar nicht bedient. So werden neue Programme später automatisch mitgeprüft: wer einen Plattenknopf in die Liste
/// einträgt, muss hier einen Ende-zu-Ende-Test nennen oder ihn offen ausweisen.</para>
/// <para><c>reports/T-0813/bestand.md</c> entsteht aus dieser Tabelle (<see cref="Bestand_als_Tabelle"/>, mit <c>TRENDO_T0813_BESTAND=&lt;Datei&gt;</c>).</para></summary>
public class T0813ZustimmungAbdeckung(ITestOutputHelper log)
{
    /// <summary>Muster (wie in der Liste), Bereich, Wirkung, Weg (Liste, Muster, Zustand, Werkzeug, Hinweis) und Ende-zu-Ende-Nachweis „Klasse.Methode“ oder Status mit Grund.</summary>
    internal sealed record Zeile(string Muster, string Bereich, string Art, string Weg, string E2E);

    const string L = "Liste", M = "Dateibaum-Muster", Z = "Zustand der Seite", W = "Claude-Werkzeug", H = "Hinweis";
    const string Offen = "OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt)";
    const string T8 = "T0808ZustimmungPlatte_Ui.", T13 = "T0813ZustimmungE2E_Ui.", L13 = "T0813Luecken_Ui.", K1 = "T0813Korrektur1_Ui.", T14 = "T0814ZustimmungRest_Ui.", T15 = "T0815Einzelaktionen_Ui.";

    internal static readonly Zeile[] Tabelle =
    [
        // Dateien (Datei-Explorer)
        new("fb-delete", "Dateien", "Papierkorb", L, T8 + "Dateien_paste_and_delete"),
        new("fb-paste", "Dateien", "verschieben/kopieren", L, T8 + "Dateien_paste_and_delete"),
        new("fb-mi-paste", "Dateien", "verschieben/kopieren", L, T8 + "Dateien_paste_and_delete"),
        new("fb-mi-trash", "Dateien", "Papierkorb", L, T8 + "Dateien_paste_and_delete"),
        new("fb-nuke-yes", "Dateien", "endgültig löschen", L, T15 + "Dateien_nuke_yes"),
        new("fb-area-paste", "Dateien", "verschieben/kopieren (für Claude nicht erreichbar: Rechtsklick-Menü der Fläche hat keine Freigabe für Claude, nur der Knopf fb-paste)", L, T15 + "Dateien_context_menus_not_reachable"),
        new("fb-item-trash", "Dateien", "Papierkorb (für Claude nicht erreichbar: Rechtsklick-Menü am Eintrag hat keine Freigabe für Claude, nur fb-delete/fb-mi-trash)", L, T15 + "Dateien_context_menus_not_reachable"),
        new("fb-undo", "Dateien", "verschieben/löschen (Rückgängig)", L, T15 + "Dateien_undo_redo"),
        new("fb-redo", "Dateien", "verschieben/löschen (Wiederholen)", L, T15 + "Dateien_undo_redo"),
        new("fb-mi-undo", "Dateien", "verschieben/löschen (Rückgängig)", L, T15 + "Dateien_mac_menu_history"),
        new("fb-mi-redo", "Dateien", "verschieben/löschen (Wiederholen)", L, T15 + "Dateien_mac_menu_history"),
        new("fb-mi-history-*", "Dateien", "verschieben/löschen (Verlauf)", L, T15 + "Dateien_mac_menu_history"),
        // Alltag › Dateien (SYS-02)
        new("ren-apply", "Alltag › Dateien", "umbenennen", L, T8 + "Alltag_ren_apply"),
        new("ren-undo", "Alltag › Dateien", "umbenennen (Rückgängig)", L, T15 + "Alltag_ren_undo"),
        new("photo-apply", "Alltag › Dateien", "verschieben", L, T15 + "Alltag_photo_apply"),
        new("zip-conflict-replace", "Alltag › Dateien", "überschreiben", L, T15 + "Alltag_zip_replace"),
        new("trash-yes", "Alltag › Dateien", "endgültig löschen (Papierkorb leeren; im Test auf einen eigenen Test-Papierkorb umgeleitet, „Papierkorb leeren …“ (alltag-trash-empty, T-0814 Korrektur 1 umbenannt – vorher gleichnamig mit dem Brief-Knopf) öffnet nur die Rückfrage)", L, T14 + "Papierkorb_leeren_umgeleitet"),
        // Netz › Laden & Speichern, Netz › Prüfen
        new("dlsort-apply", "Downloads aufräumen", "verschieben", L, T13 + "Downloads_sortieren"),
        new("dlsort-undo", "Downloads aufräumen", "verschieben (Rückgängig)", L, T15 + "Downloads_dlsort_undo"),
        new("q-add", "Quarantäne", "verschieben", L, T13 + "Quarantaene_add"),
        new("q-restore-*", "Quarantäne", "verschieben", L, T15 + "Quarantaene_restore"),
        // Abläufe, Sicherheit, Lizenz, Recherche, Programme
        new("wf-run-*", "Abläufe", "verschieben/umbenennen/ersetzen", L, T14 + "Ablaeufe_run"),
        new("for-del-*", "Forensik", "endgültig löschen", L, T14 + "Forensik_case_delete"),
        new("lic-remove", "Lizenz", "löschen", L, T14 + "Lizenz_remove"),
        new("rs-end", "Recherche", "löschen", L, T14 + "Recherche_end_session"),
        new("trendo-prog-restore-*", "Programmpflege", "überschreiben", L, T15 + "Programmpflege_restore_and_purge"),
        new("trendo-prog-purge-yes-*", "Programmpflege", "endgültig löschen", L, T15 + "Programmpflege_restore_and_purge"),
        new("reset-yes", "Programmpflege", "löschen (Einstellungen zurücksetzen)", L, T13 + "Einstellungen_reset"),
        new("reset-ask", "Programmpflege", "keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814)", Z, T13 + "Einstellungen_reset"),
        new("btn-src-runtimes-clean", "Programmpflege", "löschen", L, T15 + "Laufzeiten_clean"),
        new("suite-rename-ok", "Kreativ-Suite", "umbenennen", L, T14 + "KreativSuite_rename"),
        new("disk-trash-yes", "Speicherplatz", "Papierkorb", L, T13 + "Speicherplatz_disk_trash"),
        new("disk-trash", "Speicherplatz", "keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814)", Z, T13 + "Speicherplatz_disk_trash"),
        new("photo-trash-yes", "Fotoalbum", "Papierkorb", L, T13 + "Fotoalbum_photo_trash"),
        new("photo-trash", "Fotoalbum", "keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814)", Z, T13 + "Fotoalbum_photo_trash"),
        new("alltag-trash-empty", "Alltag › Dateien", "keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814; eigener Name statt „trash-empty“ des Briefe-Knopfs)", Z, T14 + "Papierkorb_leeren_umgeleitet"),
        new("photo-dups-yes", "Fotoalbum", "Papierkorb", L, T15 + "Fotoalbum_dups_yes"),
        new("photos-apply-yes", "Fotos ordnen", "verschieben/kopieren/umbenennen", L, T8 + "Photos_apply"),
        new("fv-trash-yes", "Fotobibliothek", "Papierkorb", L, "T0828bFotos_Ui.Papierkorb_Zustimmung"),
        new("photos-undo", "Fotos ordnen", "verschieben (Rückgängig)", L, T15 + "Fotos_ordnen_undo"),
        new("ms-delete", "Trendo Musik", "Papierkorb", L, T13 + "Musik_delete"),
        new("ms-menu-*-delete", "Trendo Musik", "Papierkorb", L, T15 + "Musik_menu_delete"),
        new("ms-ctx-*-delete", "Trendo Musik", "Papierkorb (für Claude nicht erreichbar: Rechtsklick der Liederliste ist ein ContextFlyout, die Brücke sucht dort nicht – derselbe Vorgang über ms-menu-*-delete)", L, T15 + "Musik_menu_delete"),
        new("ov-delete", "Stimmen", "löschen", L, T15 + "Eigene_stimme_delete"),
        new("vb-del-*", "Stimmen", "löschen", L, T14 + "Stimmen_voice_delete"),
        new("ve-exp-del-*", "Videoschnitt", "Papierkorb", L, T8 + "Video_export_delete"),
        new("ve-exp-del-*", "Plan-Weg (Claude ohne Klicks)", "Papierkorb", L, T8 + "Plan_needs_run_click"),
        new("trash-empty", "Briefe", "Papierkorb (alles)", L, T13 + "Briefe_trash_empty"),
        new("wissen-del", "Wissen", "Papierkorb", L, T13 + "Wissen_delete"),
        new("nb-del", "Notizbuch", "löschen", L, T13 + "Notizbuch_delete"),
        new("nb-del", "Kinderprofil", "gesperrt", L, T13 + "Kinderprofil_keine_Plattenwirkung"),
        new("nb-rename", "Notizbuch", "umbenennen", L, T15 + "Notizbuch_rename"),
        new("ask-history-clear", "KI fragen", "löschen", L, T14 + "KiFragen_history_clear"),
        new("*-discard-*", "Programme (Wiederherstellen)", "löschen (je Art ein eigener Test: Office_discard, Verwerfen_brief, Verwerfen_programm, Verwerfen_webdesign, Verwerfen_editor_und_text; Wächter T0815Einzelaktionen.Verwerfen_je_Art_belegt)", L, T15 + "Office_discard"),
        new("prog-recover-no", "Programme (Wiederherstellen)", "löschen", L, T14 + "Programme_recover_discard"),
        new("prog-restore-broken-drop", "Programme (Wiederherstellen)", "löschen", L, T14 + "Programme_broken_backup_drop"),
        new("backup-one-yes", "Sicherung", "überschreiben", L, T13 + "Sicherung_backup_one"),
        new("backup-restore-yes-*", "Sicherung", "überschreiben", L, T15 + "Sicherung_restore"),
        new("wiz-img-write", "Setup-Abbild", "endgültig löschen (USB-Stick)", L, T14 + "SetupAbbild_write_and_finish"), // Stick als Testdatei (ImageWriteOverride) – echter Stick nur mit eigenem Testgerät
        new("wiz-img-write", "Setup-Abbild", "nicht erreichbar im Vollbild der Ersteinrichtung (Claude findet den Knopf dort nicht)", Z, T14 + "SetupAbbild_fullscreen_not_reachable"),
        new("wiz-img-finish", "Setup-Abbild", "löschen (Abbild) und Trendo vom PC entfernen", L, T14 + "SetupAbbild_write_and_finish"),
        new("fp-clean-yes", "Spiele", "löschen", L, T15 + "Spiele_fp_clean"),
        new("game-mixamo-signout", "Spiele", "löschen", L, T14 + "Spiele_mixamo_signout"),
        // T-0834: Wondercraft-Anmeldung löschen – Knopf auf der Seite, Knopf im Menüband und derselbe Befehl über das Werkzeug „befehl“
        new("wc-seite-abmelden", "KI-Podcast (Wondercraft)", "löschen", L, "T0834KiPodcast_Ui.Abmelden_mit_Zustimmung"),
        new("prog-cmd-wc-abmelden", "KI-Podcast (Wondercraft)", "löschen", L, "T0834KiPodcast_Ui.Abmelden_mit_Zustimmung"),
        new("wc-abmelden", "KI-Podcast (Wondercraft)", "löschen", L, "T0834KiPodcast_Ui.Abmelden_mit_Zustimmung"),
        new("phone-easy-remove-*", "Handy", "löschen", L, T14 + "Handy_remove_device"),
        new("tv-src-remove-*", "TV", "löschen", L, T14 + "Tv_source_remove"),
        new("web-seite-loeschen-*", "Webdesign", "löschen", L, T14 + "Webdesign_page_delete"),
        new("web-cms-loeschen-*", "Webdesign", "löschen (Sammlung mit allen Einträgen aus cms.trendo.json, kein Papierkorb; erster Klick macht nur scharf)", L, T14 + "Webdesign_cms_delete"), // T-0814 Korrektur 1 (L1)
        new("web-cms-eintrag-weg-*", "Webdesign", "löschen (ein Eintrag aus cms.trendo.json, kein Papierkorb)", L, T14 + "Webdesign_cms_delete"),
        new("web-sprache-weg-*", "Webdesign", "löschen (Sprache mit allen Übersetzungen in den Papierkorb des Projekts; erster Klick macht nur scharf)", L, T14 + "Webdesign_sprache_delete"), // T-0814 Korrektur 2 (L-c)
        new("web-uebersetzung-weg-*", "Webdesign", "löschen", L, T15 + "Webdesign_uebersetzung_weg"),
        new("web-mod-weg-*", "Webdesign", "löschen", L, T15 + "Webdesign_mod_weg"),
        new("web-supabase-trennen", "Webdesign", "löschen", L, T15 + "Webdesign_supabase_trennen"),
        new("ca-claude-revert", "Code mit KI", "überschreiben", L, T14 + "CodeMitKi_revert"),
        new("ca-claude-revert-file", "Code mit KI", "überschreiben", L, T14 + "CodeMitKi_revert"),
        new("claude-draft-ok-*", "Claude-Bereich", "überschreiben", L, "NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt (Rechte von Claude ändert nur die Person)"),
        new("claude-chat-del-yes", "Claude-Bereich", "löschen", L, "NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt"),
        // T-0821c: Dateien synchronisieren und Sicherung & Wiederherstellen
        new("fs-um-yes", "Dateien synchronisieren", "verschobene Dateien an den alten Ort bringen (überschreibt nichts)", L, "T0825dSystem_Ui.Verschieben_platte"),
        new("fs-run-yes", "Dateien synchronisieren", "kopieren, überschreiben, entfernen (Altes in Papierkorb oder Versionsordner)", L, "T0821cSichern_Ui.Abgleich_platte"),
        new("prog-cmd-sb-jetzt", "Sicherung & Wiederherstellen", "neuen Stand ins Ziel schreiben", L, "T0821cSichern_Ui.Sicherung_platte"),
        new("sb-rueck-yes", "Sicherung & Wiederherstellen", "Dateien zurückspielen (vorhandene nur bei „ersetzen“, alte Fassung in den Papierkorb)", L, "T0821cSichern_Ui.Sicherung_platte"),
        new("sb-weg-yes", "Sicherung & Wiederherstellen", "alte Stände entfernen (Papierkorb; ohne Papierkorb nur nach Bestätigung)", L, "T0821cSichern_Ui.Sicherung_platte"),
        // Programme (Hülle aller Programme): Speichern unter / Exportieren
        new("prog-saveas", "Programme (Speichern unter, Export)", "überschreiben/anlegen außerhalb des Projekts", L, L13 + "Program_save_as_typed_path_only_with_yes"),
        new("prog-export-*", "Programme (Speichern unter, Export)", "neue Datei unter freiem Namen, ersetzt nichts (T-0825d)", Z, L13 + "Program_export_never_replaces"),
        // T-0813 Korrektur 1 (S1): Exporte, die nicht nur „Titel + Endung“ schreiben – Ziele aus ProgramExport.Targets (Wächter T0813ExportZiele_Ui über alle Exporte)
        new("prog-export-kochbuch", "Programme (Speichern unter, Export)", "neue Datei „Titel (2) – Kochbuch.pdf“ (Ziel ist nicht Titel + Endung)", Z, K1 + "Kochbuch_export_never_replaces"),
        new("prog-export-obj", "Programme (Speichern unter, Export)", "neue .obj und .mtl mit gemeinsamer Nummer", Z, K1 + "Obj_mtl_export_never_replaces"),
        // T-0813 Korrektur 1 (S2): Plan-Weg prüft direkt vor jedem Klick neu (frühere Schritte ändern Titel/Ort)
        new("prog-export-*", "Plan-Weg (Claude ohne Klicks)", "neue Datei unter freiem Namen, ersetzt nichts (T-0825d)", Z, K1 + "Plan_export_never_replaces"),
        // T-0813 Korrektur 1 (M2): Editor ohne Versionen – Speichern fragt, wenn Claude den Text geändert hat
        new("ed-save", "Editor", "überschreiben, wenn Claude den Text geändert hat (keine alte Fassung)", Z, K1 + "Editor_save_after_claude_edit_asks"),
        new("ed-saveas", "Editor", "überschreiben, wenn Claude den Text geändert hat (keine alte Fassung)", Z, K1 + "Editor_save_after_claude_edit_asks"),
        // Dateibaum (Code-Editor, Code mit KI)
        new("*-tree-delete", "Dateibaum", "Papierkorb", M, "T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent"),
        new("*-tree-rename", "Dateibaum", "umbenennen", M, "T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent"),
        new("*-tree-name-ok", "Dateibaum", "anlegen/umbenennen/verschieben/kopieren", M, "T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent"),
        new("*-tree-nuke-yes", "Dateibaum", "endgültig löschen", M, "T0810Korrektur2_Ui.Nuke_consent_names_all"),
        new("*-tree-undo", "Dateibaum", "verschieben/löschen (Rückgängig)", L, "T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent"),
        new("*-tree-redo", "Dateibaum", "verschieben/löschen (Wiederholen)", L, "T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent"),
        new("*-tree-conflict-replace", "Dateibaum", "überschreiben", L, "T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent"),
        new("*-tree-progress-cancel", "Dateibaum", "löschen (halbe Kopie)", L, "T0810DateibaumStufe2_Ui.Claude_multi_needs_consent"),
        new("*-tree-undo-nuke-yes", "Dateibaum", "endgültig löschen", L, T15 + "Dateibaum_conflict_both_and_undo_nuke"),
        new("*-tree-conflict-both", "Dateibaum", "anlegen unter neuem Namen", L, T15 + "Dateibaum_conflict_both_and_undo_nuke"),
        // T-0821b Geräte & Verbindung: Karte erscheint, und auch nach „Ja“ wirkt der Claude-Klick nicht – nur die Person löst Eingriffe am System aus
        new("bt-plan-ja", "Bluetooth", "koppeln/entkoppeln (System)", L, "T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus"),
        new("ds-plan-ja", "Drucker & Scanner", "Standard/Testseite/abbrechen/scannen (System)", L, "T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus"),
        new("fz-plan-ja", "Fernzugriff", "Verbindung starten (mstsc/ssh)", L, "T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus"),
        new("mc-plan-ja", "Mikrocontroller", "Board beschreiben, Monitor, Pakete laden", L, "T0823bTechnik_Ui.Claude_loest_board_nicht_aus"), // T-0823b
        new("prog-cmd-fz-import", "Fernzugriff", "Verbindungen importieren", L, "T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus"),
        new("prog-cmd-bt-import", "Bluetooth", "Geräteliste einlesen", L, "T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus"),
        new("prog-cmd-ds-bild", "Drucker & Scanner", "Bilder als Seiten übernehmen", L, "T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus"),
        new("hs-plan-ja", "Heimautomation", "Gerät im Haus schalten", L, "T0823aHaus_Ui.Claude_schaltet_nicht"), // T-0823a
        new("img-delete", "Bilder mit KI", "gezeigtes Bild in den Papierkorb", L, "T0829fKiWege_Ui.Loeschen_mit_Karte"), // T-0829f
        new("img-key-delete", "Bilder mit KI", "gezeigtes Bild in den Papierkorb (Menü „Bild“)", L, "T0829fKiWege_Ui.Loeschen_mit_Karte"),
        // Claude-Werkzeuge der Brücke und Wege ohne eigenen Knopf
        new("speichern", "Claude-Werkzeuge (speichern, exportieren)", "anlegen – nie überschreiben (freier Name „… (2)“)", W, L13 + "Mcp_save_never_overwrites"),
        new("exportieren", "Claude-Werkzeuge (speichern, exportieren)", "anlegen – nie überschreiben (freier Name „… (2)“)", W, T8 + "Export_tool_never_overwrites"),
        new("exportieren", "Claude-Werkzeuge (speichern, exportieren)", "anlegen – keine der Dateien des Exports wird überschrieben (z. B. „Liste – Einkaufsliste.txt“)", W, K1 + "Mcp_export_liste_never_overwrites"),
        new("Menüeintrag ohne Namen", "Menüs ohne feste Kennung", "unbekannt – fragt immer", H, T8 + "Unnamed_and_mirror_menu_items_ask"),
        new("ed-path", "Editor", "Pfadfeld schreibgeschützt – Claude kann keinen Ort eintippen", H, L13 + "Editor_path_field_not_typable_by_claude"),
        new("prog-save, Autospeichern, Werkzeug „speichern“ bei offenem Dokument; ed-save/ed-saveas ohne Änderung durch Claude", "eigene offene Datei", "überschreiben der eigenen Datei", H, "AUSNAHME: Speichern der eigenen offenen Datei der Person fragt bewusst nicht (wie das Autospeichern; Programme heben die alte Fassung unter „Versionen“ auf). Im Editor (keine Versionen) gilt das nur, solange Claude den Text nicht geändert hat – sonst fragt Claude (Korrektur 1, M2)"),
        new("…-pick, …-pickdir, prog-saveas-pick, text-saveas", "Dateiauswahl", "Ort wählen", H, "PERSON: die Dateiauswahl des Systems öffnet sich für die Person – sie wählt Ort und Namen selbst (fragt selbst vor dem Ersetzen)"),
        new("Ziehen und Ablegen, Tastenkürzel", "Maus und Tastatur", "verschieben/löschen", H, "NICHT ERREICHBAR: die Brücke hat kein Werkzeug für Ziehen oder Tastendrücke (nur lesen, Felder, Auswahl, Klicks, Befehle)"),
        // T-0821a (Sicherheitsprüfung): Systemänderungen der Aufräum-Studios
        new("as-ja", "Autostart aufräumen", "Registrierung ändern (StartupApproved, mit Sicherung)", L, "T0821aAufraeumen_Ui.E2E_systemaenderung_nur_durch_menschen"),
        new("as-s-*-zurueck", "Autostart aufräumen", "Registrierung zurückschreiben", L, "T0821aAufraeumen_Ui.E2E_systemaenderung_nur_durch_menschen"),
        new("dc-ja", "Speicher aufräumen", "in den Papierkorb", L, "T0821aAufraeumen_Ui.E2E_systemaenderung_nur_durch_menschen"),
        new("dc-plan-*-zurueck", "Speicher aufräumen", "aus dem Papierkorb zurücklegen", L, "T0821aAufraeumen_Ui.E2E_systemaenderung_nur_durch_menschen"),
    ];

    static readonly string[] Status = ["OFFEN", "AUSNAHME", "PERSON", "NICHT ERREICHBAR"];
    internal static bool IstTest(string e2e) => !Status.Any(s => e2e.StartsWith(s, StringComparison.Ordinal));

    /// <summary>T-0815: Nachweis aus diesem oder einem späteren Paket (Klasse „T08xx…“ ab <paramref name="ab"/>) – für die historischen Bestandszahlen.</summary>
    internal static bool Spaeter(string e2e, string ab) => Regex.Match(e2e, @"^T(\d{4})") is { Success: true } x && string.CompareOrdinal(x.Groups[1].Value, ab[1..]) >= 0;

    static string Repo() { var d = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(d, "Trendo.sln"))) d = Path.GetDirectoryName(d)!; return d; }

    [Fact(DisplayName = "T-0813 Wächter: jede Aktion der zentralen Liste (und jedes Dateibaum-Muster) steht in der E2E-Tabelle – und umgekehrt keine toten Einträge")]
    public void Jede_Plattenaktion_hat_einen_Eintrag()
    {
        var liste = ClaudeActions.PlattenKnoepfe.Select(p => p.Muster).ToHashSet(StringComparer.Ordinal);
        var tabelle = Tabelle.Where(z => z.Weg == L).Select(z => z.Muster).ToHashSet(StringComparer.Ordinal);
        var fehlt = liste.Where(m => !tabelle.Contains(m)).ToList();
        Assert.True(fehlt.Count == 0, "Plattenaktion ohne Eintrag in der E2E-Tabelle (Ende-zu-Ende-Test nennen oder als OFFEN mit Grund ausweisen): " + string.Join(", ", fehlt));
        var tot = tabelle.Where(m => !liste.Contains(m)).ToList();
        Assert.True(tot.Count == 0, "Eintrag „Liste“ steht nicht (mehr) in ClaudeActions.PlattenKnoepfe: " + string.Join(", ", tot));
        foreach (var z in Tabelle.Where(z => z.Weg == M)) Assert.True(ClaudeActions.FileOperation(z.Muster.Replace("*", "ce", StringComparison.Ordinal)), z.Muster);
        // jede Zeile „Liste“/„Dateibaum“ fragt wirklich (gemeinsame Regel der Brücke und des Plan-Wegs)
        foreach (var z in Tabelle.Where(z => z.Weg is L or M))
            Assert.True(ClaudeActions.NeedsConsent("", z.Muster.Replace("*", "ce", StringComparison.Ordinal), undoableDocument: true), "fragt nicht: " + z.Muster);
    }

    /// <summary>Kennungen, die der Test über den Claude-Weg bedient: Prüfhilfe <c>PlatteE2E.Klick/Nein/Ja(w, m, "id")</c>, <c>Call(m, "klicken", Ziel("id"))</c>
    /// bzw. <c>Ziel(prefix + "-tree-…")</c>, <c>["ziel"] = "id"</c>, Plan-Zeile <c>[[trendo:klick | id]]</c>; Werkzeuge über <c>Rufe(w, m, "name"</c>/<c>Call(m, "name"</c>.</summary>
    internal static bool Bedient(string body, Zeile z)
    {
        var ids = new List<string>();
        foreach (Match x in Regex.Matches(body, @"(?:Klick|Nein|Ja)\(w2?, m, ""([^""]+)""")) ids.Add(x.Groups[1].Value); // T-0814: auch das zweite Fenster nach einem Absturz (w2)
        foreach (Match x in Regex.Matches(body, @"Ziel\(""([^""]+)""\)")) ids.Add(x.Groups[1].Value);
        foreach (Match x in Regex.Matches(body, @"Ziel\(\w+ \+ ""([^""]+)""\)")) ids.Add("x" + x.Groups[1].Value);
        foreach (Match x in Regex.Matches(body, @"(?:Klick|Nein|Ja)\(w2?, m, ""([^""]+-)"" \+ ")) ids.Add(x.Groups[1].Value + "x"); // T-0814: „vb-del-“ + Id
        foreach (Match x in Regex.Matches(body, @"\[""ziel""\] = ""([^""]+)""")) ids.Add(x.Groups[1].Value);
        foreach (Match x in Regex.Matches(body, @"trendo:klick \| ([a-z0-9-]+)")) ids.Add(x.Groups[1].Value);
        foreach (Match x in Regex.Matches(body, @"Rufe\(w2?, m, ""befehl"", new(?:\(\)| JsonObject) \{ \[""name""\] = ""([^""]+)""")) ids.Add(x.Groups[1].Value); // T-0834: Menübandbefehl über das Werkzeug „befehl“
        // Kennung aus einer Variablen (Schleife über mehrere Knöpfe): dann zählen die Kennungen, die im selben Test als Text stehen
        if (Regex.IsMatch(body, @"(?:Ziel\(|(?:Klick|Nein|Ja)\(w, m, )[a-z]\w*[,)]"))
            foreach (Match x in Regex.Matches(body, @"""([a-z0-9][a-z0-9-]+)""")) ids.Add(x.Groups[1].Value);
        ids.AddRange(ids.Where(i => i.StartsWith("menu-", StringComparison.Ordinal)).Select(i => i[5..]).ToList()); // T-0833: Menüeintrag „menu-…“ ist derselbe Knopf (wie ClaudeActions.Knopf)
        var tools = Regex.Matches(body, @"(?:Rufe\(w, m|Call\(m), ""([a-z_]+)""").Select(x => x.Groups[1].Value).ToList();
        if (z.Weg == W) return tools.Contains(z.Muster);
        if (z.Weg == H) return z.Muster == "ed-path" ? Regex.IsMatch(body, @"Feld\(w, m, ""ed-path""") : tools.Contains("klicken");
        var rx = new Regex("^" + Regex.Escape(z.Muster).Replace(@"\*", "[A-Za-z0-9-]+") + "$");
        return ids.Any(rx.IsMatch);
    }

    [Fact(DisplayName = "T-0813 Wächter: jeder genannte Ende-zu-Ende-Test existiert in den App-Tests und bedient das Element bzw. Werkzeug; Status nur mit Grund")]
    public void E2E_Tests_existieren_und_bedienen_das_Element()
    {
        var dir = Path.Combine(Repo(), "tests", "Trendo.App.Tests");
        var quellen = Directory.GetFiles(dir, "*.cs").Select(f => File.ReadAllText(f).Replace("\r\n", "\n")).ToList();
        var fehler = new List<string>();
        foreach (var z in Tabelle)
        {
            if (!IstTest(z.E2E)) { if (!z.E2E.Contains(':')) fehler.Add($"{z.Muster}: Status ohne Grund"); continue; }
            var (klasse, methode) = (z.E2E[..z.E2E.IndexOf('.')], z.E2E[(z.E2E.IndexOf('.') + 1)..]);
            var q = quellen.FirstOrDefault(t => Regex.IsMatch(t, @"public class " + Regex.Escape(klasse) + @"\b"));
            if (q is null) { fehler.Add($"{z.Muster}: Klasse {klasse} fehlt"); continue; }
            var m = Regex.Match(q, @"public (?:async )?(?:Task|void) " + Regex.Escape(methode) + @"\(");
            if (!m.Success) { fehler.Add($"{z.Muster}: Test {z.E2E} fehlt"); continue; }
            var ende = q.IndexOf("[AvaloniaFact", m.Index, StringComparison.Ordinal); var body = q[m.Index..(ende < 0 ? q.Length : ende)];
            // Korrektur 1 (leicht): nicht nur Text im Rumpf – ein echter Aufruf über den Claude-Weg mit GENAU dieser Kennung (Platzhalter * = beliebiger Teil)
            if (!Bedient(body, z)) fehler.Add($"{z.Muster}: {z.E2E} ruft „{z.Muster}“ nicht über den Claude-Weg auf (Klick/Nein/Ja der Prüfhilfe, Call(m, \"klicken\", Ziel(…)), [[trendo:klick | …]], Werkzeug)");
            // echter Claude-Weg: Brücke im Test, Zustimmung über die Karte bzw. die Prüfhilfe (nicht nur eigener Klick)
            if (!(body.Contains("ClaudeBridgeForTest", StringComparison.Ordinal) || body.Contains("PlatteE2E.", StringComparison.Ordinal) || body.Contains("Call(m,", StringComparison.Ordinal) || body.Contains("Step(", StringComparison.Ordinal) || body.Contains("ClaudeChatSend", StringComparison.Ordinal)))
                fehler.Add($"{z.Muster}: {z.E2E} nutzt nicht den Claude-Weg");
        }
        Assert.True(fehler.Count == 0, string.Join("\n", fehler));
    }

    [Fact(DisplayName = "T-0813 Bestand: Bereiche mit Ende-zu-Ende-Prüfung vorher (bis T-0812) und jetzt; die Tabelle als Markdown")]
    public void Bestand_als_Tabelle()
    {
        var bereiche = Tabelle.GroupBy(z => z.Bereich).ToList();
        var vorher = bereiche.Where(g => g.Any(z => IstTest(z.E2E) && !Spaeter(z.E2E, "T0813"))).Select(g => g.Key).ToList();
        var jetzt = bereiche.Where(g => g.Any(z => IstTest(z.E2E) && !Spaeter(z.E2E, "T0814"))).Select(g => g.Key).ToList(); // Stand T-0813 (ohne die Nachweise ab T-0814)
        var offen = bereiche.Where(g => !g.Any(z => IstTest(z.E2E)) && g.Any(z => z.E2E.StartsWith("OFFEN", StringComparison.Ordinal))).Select(g => g.Key).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("# T-0813 Bestand: Aktionen mit Plattenwirkung, die Claude auslösen kann");
        sb.AppendLine();
        sb.AppendLine("Erzeugt aus `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (Tabelle `T0813ZustimmungAbdeckung.Tabelle`). Zustimmung vorhanden: alle Zeilen „Liste“/„Dateibaum-Muster“ fragen über `ClaudeActions.NeedsConsent` (Brücke: Zustimmungskarte, Plan-Weg: Plan-Karte); „Zustand der Seite“ fragt über `MainWindow.PlatteJetzt`.");
        sb.AppendLine();
        sb.AppendLine($"- Bereiche mit Ende-zu-Ende-Prüfung vorher (bis T-0812): **{vorher.Count}** – {string.Join(", ", vorher)}");
        sb.AppendLine($"- Bereiche mit Ende-zu-Ende-Prüfung jetzt: **{jetzt.Count}** – {string.Join(", ", jetzt)}");
        sb.AppendLine($"- Bereiche ohne Ende-zu-Ende-Prüfung (offen): **{offen.Count}** – {string.Join(", ", offen)}");
        sb.AppendLine($"- Aktionen gesamt: {Tabelle.Length} Zeilen; mit E2E-Test: {Tabelle.Count(z => IstTest(z.E2E))}; OFFEN: {Tabelle.Count(z => z.E2E.StartsWith("OFFEN", StringComparison.Ordinal))}");
        sb.AppendLine();
        sb.AppendLine("| Bereich | Aktion (Name) | Plattenwirkung | Weg | Zustimmung | E2E-Test |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var z in Tabelle.OrderBy(z => z.Bereich, StringComparer.Ordinal))
        {
            sb.AppendLine($"| {z.Bereich} | `{z.Muster}` | {z.Art} | {z.Weg} | {Zust(z)} | {(IstTest(z.E2E) ? "ja: `" + z.E2E + "`" : z.E2E)} |");
        }
        log.WriteLine(sb.ToString());
        if (Environment.GetEnvironmentVariable("TRENDO_T0813_BESTAND") is { Length: > 0 } ziel) File.WriteAllText(ziel, sb.ToString().Replace("\r\n", "\n"));
        Assert.True(jetzt.Count > vorher.Count, $"vorher {vorher.Count}, jetzt {jetzt.Count}");
        Assert.True(jetzt.Count >= 17, "Stand T-0813: mindestens 17 Bereiche Ende-zu-Ende – jetzt " + jetzt.Count);
    }

    /// <summary>Spalte „Zustimmung“ der Bestandstabelle.</summary>
    internal static string Zust(Zeile z) => z.Weg switch
    {
        L or M when z.Art.Contains("für Claude nicht erreichbar", StringComparison.Ordinal) => "ja (für Claude ohnehin nicht erreichbar)",
        L or M => "ja",
        Z when z.Art.StartsWith("keine", StringComparison.Ordinal) => "nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf)",
        Z when z.Art.StartsWith("nicht erreichbar", StringComparison.Ordinal) => "– (für Claude nicht erreichbar)",
        Z => "ja (wenn Datei schon da)",
        W => "nicht nötig (überschreibt nie)",
        _ => z.E2E.StartsWith("AUSNAHME", StringComparison.Ordinal) ? "nein (Ausnahme)" : z.E2E.StartsWith("PERSON", StringComparison.Ordinal) ? "Person wählt selbst" : z.E2E.StartsWith("NICHT", StringComparison.Ordinal) ? "–" : "ja",
    };

    /// <summary>T-0814 Punkt 4: Bereiche, die bewusst ohne Ende-zu-Ende-Test bleiben – jede ihrer Zeilen hat einen Status mit Grund, der kein „OFFEN“ ist
    /// (Ausnahme, die Person wählt selbst, für Claude nicht erreichbar). Jeder andere Bereich braucht mindestens einen Ende-zu-Ende-Test.</summary>
    static readonly string[] OhneE2E = ["Claude-Bereich", "Dateiauswahl", "Maus und Tastatur", "eigene offene Datei"];

    [Fact(DisplayName = "T-0814 Wächter: jeder Bereich mit Plattenwirkung hat mindestens einen Ende-zu-Ende-Test über den Claude-Weg – sonst rot (Ausnahmen nur mit Grund, nie „OFFEN“)")]
    public void Jeder_Bereich_hat_einen_E2E_Test()
    {
        var fehler = new List<string>();
        foreach (var g in Tabelle.GroupBy(z => z.Bereich))
        {
            if (g.Any(z => IstTest(z.E2E))) { if (OhneE2E.Contains(g.Key)) fehler.Add($"{g.Key}: steht in OhneE2E, hat aber einen Test – aus der Liste nehmen"); continue; }
            if (!OhneE2E.Contains(g.Key)) { fehler.Add($"{g.Key}: kein Ende-zu-Ende-Test (mindestens einer je Bereich, über PlatteE2E bzw. die Brücke)"); continue; }
            foreach (var z in g.Where(z => z.E2E.StartsWith("OFFEN", StringComparison.Ordinal) || !z.E2E.Contains(':')))
                fehler.Add($"{g.Key} / {z.Muster}: Bereich ohne E2E-Test darf nur begründete Ausnahmen haben, nicht „{z.E2E}“");
        }
        Assert.True(fehler.Count == 0, string.Join("\n", fehler));
        var mitTest = Tabelle.GroupBy(z => z.Bereich).Count(g => g.Any(z => IstTest(z.E2E)));
        Assert.True(mitTest >= 35, "Stand T-0814: alle 35 Bereiche mit Plattenwirkung Ende-zu-Ende – jetzt " + mitTest);
    }

    /// <summary>T-0814 Korrektur 1 (L2) / Korrektur 2 (M1): Knöpfe, die im Wächter der Brücke als „Vorfrage“ gelten (<c>PlatteVorfrage</c>, ungeschärft <c>PlatteScharf</c>)
    /// und damit keine eigene Karte zeigen. Die Brücke erkennt die Markierung nur für Namen aus <see cref="ClaudeActions.VorfrageKnoepfe"/> an (Laufzeitschutz);
    /// diese Testliste muss ihr gleichen. Ein neuer, unbekannter Vorfrage-Knopf im Quelltext macht den Wächter rot. Dass der Klick wirklich nichts auf der
    /// Platte ändert, prüft der App-Test <c>T0814Vorfrage_Ui.Jeder_Vorfrage_Knopf_ohne_Plattenwirkung</c> über die Brücke. Wert: Grund und ob zwei Klicks.</summary>
    internal static readonly IReadOnlyDictionary<string, (string Grund, bool ZweiKlick)> ErlaubteVorfragen = new Dictionary<string, (string, bool)>
    {
        ["disk-trash"] = ("Speicherplatz: zeigt nur „Wirklich in den Papierkorb?“, wirken tut disk-trash-yes", false),
        ["fv-trash"] = ("Fotobibliothek: zeigt nur die Rückfrage, wirken tut fv-trash-yes", false),
        ["photo-trash"] = ("Fotoalbum: zeigt nur die Rückfrage, wirken tut photo-trash-yes", false),
        ["reset-ask"] = ("Programmpflege: zeigt nur die Rückfrage, wirken tut reset-yes", false),
        ["fp-clean"] = ("Freie Ports: zeigt nur die Rückfrage, wirken tut fp-clean-yes", false),
        ["alltag-trash-empty"] = ("Alltag › Dateien: zeigt nur die Rückfrage, wirken tut trash-yes", false),
        ["tv-src-remove-*"] = ("TV: erster Klick macht nur scharf („Wirklich entfernen?“), der zweite fragt mit Karte", true),
        ["web-seite-loeschen-*"] = ("Webdesign: erster Klick macht nur scharf, der zweite fragt mit Karte", true),
        ["web-cms-loeschen-*"] = ("Webdesign-CMS: erster Klick macht nur scharf, der zweite fragt mit Karte", true),
        ["web-sprache-weg-*"] = ("Webdesign-Sprachen: erster Klick macht nur scharf, der zweite fragt mit Karte", true),
        ["photo-dups-trash"] = ("Fotoalbum (Doppelte): zeigt nur die Rückfrage, wirken tut photo-dups-yes (T-0815)", false),
        ["trendo-prog-purge-*"] = ("Programmpflege: „Endgültig löschen …“ zeigt nur die Rückfrage, wirken tut trendo-prog-purge-yes-* (T-0815)", false),
    };

    /// <summary>Ein Aufruf nennt den Knopfnamen direkt im ersten Argument: übersprungen werden nur Zeichen ohne „)“ und ganze Zeichenketten – so fällt
    /// eine Umleitung wie <c>((Func&lt;Control, Control&gt;)(c =&gt; PlatteVorfrage(c)))(Act(…))</c> auf (Korrektur 2, M1).</summary>
    static readonly Regex VorfrageAufruf = new(@"^Platte(?<art>Vorfrage|Scharf)\((?:[^"")]|""[^""]*""){0,160}?\$?""(?<name>(?:[a-z0-9\-]|\{[^}""]*\})+)""", RegexOptions.Compiled);

    /// <summary>Die einzigen Stellen, an denen die Markierung gesetzt oder gelesen werden darf: die Hilfen in MainWindow.ClaudeBridge.cs.</summary>
    static readonly string[] Hilfen =
    [
        "internal sealed record PlattenZielInfo(",
        "static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, PlattenZielInfo> PlattenZiele",
        "internal static T PlatteZiel<T>(T c, Func<string?> ziel)",
        "internal static T PlatteVorfrage<T>(T c)",
        "internal static T PlatteScharf<T>(T c, bool scharf, string? ziel)",
        "internal static PlattenZielInfo? PlattenZielVon(Control? c)",
    ];

    [Fact(DisplayName = "T-0814 Korrektur 1/2 Wächter: jeder Vorfrage-Knopf im Quelltext nennt seinen Namen direkt und steht in der festen Liste (= Produkt-Liste ClaudeActions.VorfrageKnoepfe, gleiche Art); die Markierung wird nur in den Hilfen gesetzt")]
    public void Vorfrage_Knoepfe_nur_aus_der_festen_Liste()
    {
        var src = Path.Combine(Repo(), "src", "Trendo.App");
        var gefunden = new SortedDictionary<string, bool>(StringComparer.Ordinal); var fehler = new List<string>();
        foreach (var f in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        {
            var zeilen = File.ReadAllText(f).Replace("\r\n", "\n").Split('\n');
            for (var i = 0; i < zeilen.Length; i++)
            {
                var z = zeilen[i]; var hilfe = Hilfen.Any(h => z.TrimStart().StartsWith(h, StringComparison.Ordinal));
                // Markierung nur über die Hilfen: kein PlattenZiele / PlattenZielInfo / new(…, true …) daneben
                if (!hilfe && (z.Contains("PlattenZiele", StringComparison.Ordinal) || Regex.IsMatch(z, @"new\s+PlattenZielInfo\s*\(") || Regex.IsMatch(z, @"PlattenZielInfo\s*\(")))
                    fehler.Add($"{Path.GetFileName(f)}:{i + 1}: Vorfrage-Markierung außerhalb der Hilfen: {z.Trim()[..Math.Min(120, z.Trim().Length)]}");
                if (hilfe) continue;
                foreach (Match m in Regex.Matches(z, @"Platte(Vorfrage|Scharf)\("))
                {
                    var rest = string.Join("\n", zeilen.Skip(i)).Substring(m.Index); rest = rest[..Math.Min(400, rest.Length)];
                    var v = VorfrageAufruf.Match(rest);
                    if (!v.Success) { fehler.Add($"{Path.GetFileName(f)}:{i + 1}: Vorfrage-Aufruf ohne direkt genannten Knopfnamen: {rest[..Math.Min(100, rest.Length)]}"); continue; }
                    var nm = Regex.Replace(v.Groups["name"].Value, @"\{[^}]*\}", "*");
                    nm = nm.EndsWith('-') ? nm + "*" : nm; // "tv-src-remove-" + id wie $"…-{id}"
                    var zwei = v.Groups["art"].Value == "Scharf";
                    if (gefunden.TryGetValue(nm, out var vorher) && vorher != zwei) fehler.Add($"{nm}: einmal als Vorfrage, einmal als Zwei-Klick-Knopf markiert");
                    gefunden[nm] = zwei;
                }
            }
        }
        foreach (var (n, zwei) in gefunden)
        {
            if (!ErlaubteVorfragen.TryGetValue(n, out var e)) fehler.Add($"{n}: neuer Vorfrage-Knopf ohne Eintrag in ErlaubteVorfragen (zeigt keine eigene Karte – Grund nennen und im App-Wächter prüfen)");
            else if (e.ZweiKlick != zwei) fehler.Add($"{n}: Art passt nicht (Liste: {(e.ZweiKlick ? "zwei Klicks" : "Vorfrage")}, Quelltext: {(zwei ? "PlatteScharf" : "PlatteVorfrage")})");
        }
        foreach (var n in ErlaubteVorfragen.Keys.Where(n => !gefunden.ContainsKey(n))) fehler.Add($"{n}: steht in ErlaubteVorfragen, ist im Quelltext aber kein Vorfrage-Knopf mehr");
        // Produkt-Liste (Laufzeitschutz der Brücke) = Testliste, gleiche Art
        var produkt = ClaudeActions.VorfrageKnoepfe.ToDictionary(v => v.Muster, v => v.ZweiKlick, StringComparer.Ordinal);
        foreach (var (n, e) in ErlaubteVorfragen) if (!produkt.TryGetValue(n, out var zk) || zk != e.ZweiKlick) fehler.Add($"{n}: fehlt in ClaudeActions.VorfrageKnoepfe oder hat dort eine andere Art");
        foreach (var n in produkt.Keys.Where(n => !ErlaubteVorfragen.ContainsKey(n))) fehler.Add($"{n}: steht in ClaudeActions.VorfrageKnoepfe, aber nicht in ErlaubteVorfragen");
        // Laufzeitschutz: die Art muss passen, fremde Namen nie
        Assert.True(ClaudeActions.VorfrageErlaubt("web-sprache-weg-0", zweiKlick: true));
        Assert.False(ClaudeActions.VorfrageErlaubt("web-sprache-weg-0", zweiKlick: false)); // PlatteVorfrage auf einem Zwei-Klick-Knopf (Mutation M1) zählt nicht
        Assert.False(ClaudeActions.VorfrageErlaubt("web-cms-eintrag-weg-0", zweiKlick: true));
        Assert.False(ClaudeActions.VorfrageErlaubt("trash-empty", zweiKlick: false)); // der Briefe-Knopf wirkt sofort
        Assert.True(ClaudeActions.VorfrageErlaubt("menu-disk-trash", zweiKlick: false)); // Spiegel im Systemmenü wie sein Knopf
        log.WriteLine("Vorfrage-Knöpfe: " + string.Join(", ", gefunden.Select(g => g.Key + (g.Value ? " (zwei Klicks)" : ""))));
        Assert.True(fehler.Count == 0, string.Join("\n", fehler));
    }

    [Fact(DisplayName = "T-0814 Bestand: Bereiche vorher (bis T-0813) und jetzt; die Tabelle als Markdown (reports/T-0814/bestand.md)")]
    public void Bestand_T0814()
    {
        var bereiche = Tabelle.GroupBy(z => z.Bereich).ToList();
        var vorher = bereiche.Where(g => g.Any(z => IstTest(z.E2E) && !Spaeter(z.E2E, "T0814"))).Select(g => g.Key).ToList();
        var jetzt = bereiche.Where(g => g.Any(z => IstTest(z.E2E) && !Spaeter(z.E2E, "T0815"))).Select(g => g.Key).ToList(); // Stand T-0814
        var neu = jetzt.Except(vorher).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("# T-0814 Bestand: Aktionen mit Plattenwirkung, die Claude auslösen kann");
        sb.AppendLine();
        sb.AppendLine("Erzeugt aus `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (Tabelle `T0813ZustimmungAbdeckung.Tabelle`, Wächter `Jeder_Bereich_hat_einen_E2E_Test`). Zustimmung: alle Zeilen „Liste“/„Dateibaum-Muster“ fragen über `ClaudeActions.NeedsConsent` (Brücke: Zustimmungskarte, Plan-Weg: Plan-Karte); „Zustand der Seite“ über `MainWindow.PlatteJetzt` bzw. die Vorfrage-Markierung (`MainWindow.PlatteVorfrage`).");
        sb.AppendLine();
        sb.AppendLine($"- Bereiche mit Ende-zu-Ende-Prüfung vorher (bis T-0813): **{vorher.Count}**");
        sb.AppendLine($"- Bereiche mit Ende-zu-Ende-Prüfung jetzt: **{jetzt.Count}** – neu in T-0814: {string.Join(", ", neu)}");
        sb.AppendLine($"- Bereiche bewusst ohne Ende-zu-Ende-Test (mit Grund): **{OhneE2E.Length}** – {string.Join(", ", OhneE2E)}");
        sb.AppendLine($"- Aktionen gesamt: {Tabelle.Length} Zeilen; mit E2E-Test: {Tabelle.Count(z => IstTest(z.E2E))}; OFFEN (Bereich geprüft, diese Aktion noch nicht): {Tabelle.Count(z => z.E2E.StartsWith("OFFEN", StringComparison.Ordinal))}");
        sb.AppendLine();
        sb.AppendLine("| Bereich | Aktion (Name) | Plattenwirkung | Weg | Zustimmung | E2E-Test |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var z in Tabelle.OrderBy(z => z.Bereich, StringComparer.Ordinal))
            sb.AppendLine($"| {z.Bereich} | `{z.Muster}` | {z.Art} | {z.Weg} | {Zust(z)} | {(IstTest(z.E2E) ? "ja: `" + z.E2E + "`" : z.E2E)} |");
        log.WriteLine(sb.ToString());
        if (Environment.GetEnvironmentVariable("TRENDO_T0814_BESTAND") is { Length: > 0 } ziel) File.WriteAllText(ziel, sb.ToString().Replace("\r\n", "\n"));
        Assert.Equal(21, vorher.Count);
        Assert.Equal(14, neu.Count);
    }
}
