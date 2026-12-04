# T-0815 Bestand: Aktionen mit Plattenwirkung, die Claude auslösen kann

Erzeugt aus `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (Tabelle `T0813ZustimmungAbdeckung.Tabelle`) durch `T0815Einzelaktionen.Bestand_T0815`. Wächter: `T0815Einzelaktionen.Keine_Aktion_offen` (keine Zeile OFFEN), `T0813ZustimmungAbdeckung.E2E_Tests_existieren_und_bedienen_das_Element` (der genannte Test drückt genau diese Kennung über den Claude-Weg).

- Aktionen gesamt: **100**
- mit Ende-zu-Ende-Test vorher (bis T-0814): **65**
- mit Ende-zu-Ende-Test jetzt: **95** – neu in T-0815: 30 (fb-nuke-yes, fb-area-paste, fb-item-trash, fb-undo, fb-redo, fb-mi-undo, fb-mi-redo, fb-mi-history-*, ren-undo, photo-apply, zip-conflict-replace, dlsort-undo, q-restore-*, trendo-prog-restore-*, trendo-prog-purge-yes-*, btn-src-runtimes-clean, photo-dups-yes, photos-undo, ms-menu-*-delete, ms-ctx-*-delete, ov-delete, nb-rename, *-discard-*, backup-restore-yes-*, fp-clean-yes, web-uebersetzung-weg-*, web-mod-weg-*, web-supabase-trennen, *-tree-undo-nuke-yes, *-tree-conflict-both)
- davon für Claude gar nicht erreichbar (Test weist nach: keine Karte, nichts geändert): fb-area-paste, fb-item-trash, ms-ctx-*-delete
- OFFEN: **0**; sonst mit Status und Grund: 5 (claude-draft-ok-*, claude-chat-del-yes, prog-save, Autospeichern, Werkzeug „speichern“ bei offenem Dokument; ed-save/ed-saveas ohne Änderung durch Claude, …-pick, …-pickdir, prog-saveas-pick, text-saveas, Ziehen und Ablegen, Tastenkürzel)

| Bereich | Aktion (Name) | Plattenwirkung | Weg | Zustimmung | E2E-Test | seit |
|---|---|---|---|---|---|---|
| Abläufe | `wf-run-*` | verschieben/umbenennen/ersetzen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Ablaeufe_run` | bis T-0814 |
| Alltag › Dateien | `ren-apply` | umbenennen | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Alltag_ren_apply` | bis T-0814 |
| Alltag › Dateien | `ren-undo` | umbenennen (Rückgängig) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Alltag_ren_undo` | T-0815 |
| Alltag › Dateien | `photo-apply` | verschieben | Liste | ja | ja: `T0815Einzelaktionen_Ui.Alltag_photo_apply` | T-0815 |
| Alltag › Dateien | `zip-conflict-replace` | überschreiben | Liste | ja | ja: `T0815Einzelaktionen_Ui.Alltag_zip_replace` | T-0815 |
| Alltag › Dateien | `trash-yes` | endgültig löschen (Papierkorb leeren; im Test auf einen eigenen Test-Papierkorb umgeleitet, „Papierkorb leeren …“ (alltag-trash-empty, T-0814 Korrektur 1 umbenannt – vorher gleichnamig mit dem Brief-Knopf) öffnet nur die Rückfrage) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Papierkorb_leeren_umgeleitet` | bis T-0814 |
| Alltag › Dateien | `alltag-trash-empty` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814; eigener Name statt „trash-empty“ des Briefe-Knopfs) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0814ZustimmungRest_Ui.Papierkorb_leeren_umgeleitet` | bis T-0814 |
| Briefe | `trash-empty` | Papierkorb (alles) | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Briefe_trash_empty` | bis T-0814 |
| Claude-Bereich | `claude-draft-ok-*` | überschreiben | Liste | ja | NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt (Rechte von Claude ändert nur die Person) | – |
| Claude-Bereich | `claude-chat-del-yes` | löschen | Liste | ja | NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt | – |
| Claude-Werkzeuge (speichern, exportieren) | `speichern` | anlegen – nie überschreiben (freier Name „… (2)“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0813Luecken_Ui.Mcp_save_never_overwrites` | bis T-0814 |
| Claude-Werkzeuge (speichern, exportieren) | `exportieren` | anlegen – nie überschreiben (freier Name „… (2)“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0808ZustimmungPlatte_Ui.Export_tool_never_overwrites` | bis T-0814 |
| Claude-Werkzeuge (speichern, exportieren) | `exportieren` | anlegen – keine der Dateien des Exports wird überschrieben (z. B. „Liste – Einkaufsliste.txt“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0813Korrektur1_Ui.Mcp_export_liste_never_overwrites` | bis T-0814 |
| Code mit KI | `ca-claude-revert` | überschreiben | Liste | ja | ja: `T0814ZustimmungRest_Ui.CodeMitKi_revert` | bis T-0814 |
| Code mit KI | `ca-claude-revert-file` | überschreiben | Liste | ja | ja: `T0814ZustimmungRest_Ui.CodeMitKi_revert` | bis T-0814 |
| Dateiauswahl | `…-pick, …-pickdir, prog-saveas-pick, text-saveas` | Ort wählen | Hinweis | Person wählt selbst | PERSON: die Dateiauswahl des Systems öffnet sich für die Person – sie wählt Ort und Namen selbst (fragt selbst vor dem Ersetzen) | – |
| Dateibaum | `*-tree-delete` | Papierkorb | Dateibaum-Muster | ja | ja: `T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent` | bis T-0814 |
| Dateibaum | `*-tree-rename` | umbenennen | Dateibaum-Muster | ja | ja: `T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent` | bis T-0814 |
| Dateibaum | `*-tree-name-ok` | anlegen/umbenennen/verschieben/kopieren | Dateibaum-Muster | ja | ja: `T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent` | bis T-0814 |
| Dateibaum | `*-tree-nuke-yes` | endgültig löschen | Dateibaum-Muster | ja | ja: `T0810Korrektur2_Ui.Nuke_consent_names_all` | bis T-0814 |
| Dateibaum | `*-tree-undo` | verschieben/löschen (Rückgängig) | Liste | ja | ja: `T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent` | bis T-0814 |
| Dateibaum | `*-tree-redo` | verschieben/löschen (Wiederholen) | Liste | ja | ja: `T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent` | bis T-0814 |
| Dateibaum | `*-tree-conflict-replace` | überschreiben | Liste | ja | ja: `T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent` | bis T-0814 |
| Dateibaum | `*-tree-progress-cancel` | löschen (halbe Kopie) | Liste | ja | ja: `T0810DateibaumStufe2_Ui.Claude_multi_needs_consent` | bis T-0814 |
| Dateibaum | `*-tree-undo-nuke-yes` | endgültig löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateibaum_conflict_both_and_undo_nuke` | T-0815 |
| Dateibaum | `*-tree-conflict-both` | anlegen unter neuem Namen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateibaum_conflict_both_and_undo_nuke` | T-0815 |
| Dateien | `fb-delete` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` | bis T-0814 |
| Dateien | `fb-paste` | verschieben/kopieren | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` | bis T-0814 |
| Dateien | `fb-mi-paste` | verschieben/kopieren | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` | bis T-0814 |
| Dateien | `fb-mi-trash` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` | bis T-0814 |
| Dateien | `fb-nuke-yes` | endgültig löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateien_nuke_yes` | T-0815 |
| Dateien | `fb-area-paste` | verschieben/kopieren (für Claude nicht erreichbar: Rechtsklick-Menü der Fläche hat keine Freigabe für Claude, nur der Knopf fb-paste) | Liste | ja (für Claude ohnehin nicht erreichbar) | ja: `T0815Einzelaktionen_Ui.Dateien_context_menus_not_reachable` | T-0815 |
| Dateien | `fb-item-trash` | Papierkorb (für Claude nicht erreichbar: Rechtsklick-Menü am Eintrag hat keine Freigabe für Claude, nur fb-delete/fb-mi-trash) | Liste | ja (für Claude ohnehin nicht erreichbar) | ja: `T0815Einzelaktionen_Ui.Dateien_context_menus_not_reachable` | T-0815 |
| Dateien | `fb-undo` | verschieben/löschen (Rückgängig) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateien_undo_redo` | T-0815 |
| Dateien | `fb-redo` | verschieben/löschen (Wiederholen) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateien_undo_redo` | T-0815 |
| Dateien | `fb-mi-undo` | verschieben/löschen (Rückgängig) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateien_mac_menu_history` | T-0815 |
| Dateien | `fb-mi-redo` | verschieben/löschen (Wiederholen) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateien_mac_menu_history` | T-0815 |
| Dateien | `fb-mi-history-*` | verschieben/löschen (Verlauf) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Dateien_mac_menu_history` | T-0815 |
| Downloads aufräumen | `dlsort-apply` | verschieben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Downloads_sortieren` | bis T-0814 |
| Downloads aufräumen | `dlsort-undo` | verschieben (Rückgängig) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Downloads_dlsort_undo` | T-0815 |
| Editor | `ed-save` | überschreiben, wenn Claude den Text geändert hat (keine alte Fassung) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Editor_save_after_claude_edit_asks` | bis T-0814 |
| Editor | `ed-saveas` | überschreiben, wenn Claude den Text geändert hat (keine alte Fassung) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Editor_save_after_claude_edit_asks` | bis T-0814 |
| Editor | `ed-path` | Pfadfeld schreibgeschützt – Claude kann keinen Ort eintippen | Hinweis | ja | ja: `T0813Luecken_Ui.Editor_path_field_not_typable_by_claude` | bis T-0814 |
| Forensik | `for-del-*` | endgültig löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Forensik_case_delete` | bis T-0814 |
| Fotoalbum | `photo-trash-yes` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Fotoalbum_photo_trash` | bis T-0814 |
| Fotoalbum | `photo-trash` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0813ZustimmungE2E_Ui.Fotoalbum_photo_trash` | bis T-0814 |
| Fotoalbum | `photo-dups-yes` | Papierkorb | Liste | ja | ja: `T0815Einzelaktionen_Ui.Fotoalbum_dups_yes` | T-0815 |
| Fotos ordnen | `photos-apply-yes` | verschieben/kopieren/umbenennen | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Photos_apply` | bis T-0814 |
| Fotos ordnen | `photos-undo` | verschieben (Rückgängig) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Fotos_ordnen_undo` | T-0815 |
| Handy | `phone-easy-remove-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Handy_remove_device` | bis T-0814 |
| KI fragen | `ask-history-clear` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.KiFragen_history_clear` | bis T-0814 |
| Kinderprofil | `nb-del` | gesperrt | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Kinderprofil_keine_Plattenwirkung` | bis T-0814 |
| Kreativ-Suite | `suite-rename-ok` | umbenennen | Liste | ja | ja: `T0814ZustimmungRest_Ui.KreativSuite_rename` | bis T-0814 |
| Lizenz | `lic-remove` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Lizenz_remove` | bis T-0814 |
| Maus und Tastatur | `Ziehen und Ablegen, Tastenkürzel` | verschieben/löschen | Hinweis | – | NICHT ERREICHBAR: die Brücke hat kein Werkzeug für Ziehen oder Tastendrücke (nur lesen, Felder, Auswahl, Klicks, Befehle) | – |
| Menüs ohne feste Kennung | `Menüeintrag ohne Namen` | unbekannt – fragt immer | Hinweis | ja | ja: `T0808ZustimmungPlatte_Ui.Unnamed_and_mirror_menu_items_ask` | bis T-0814 |
| Notizbuch | `nb-del` | löschen | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Notizbuch_delete` | bis T-0814 |
| Notizbuch | `nb-rename` | umbenennen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Notizbuch_rename` | T-0815 |
| Plan-Weg (Claude ohne Klicks) | `ve-exp-del-*` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Plan_needs_run_click` | bis T-0814 |
| Plan-Weg (Claude ohne Klicks) | `prog-export-*` | überschreiben – neu geprüft direkt vor dem Klick | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Plan_rechecks_export_before_click` | bis T-0814 |
| Programme (Speichern unter, Export) | `prog-saveas` | überschreiben/anlegen außerhalb des Projekts | Liste | ja | ja: `T0813Luecken_Ui.Program_save_as_typed_path_only_with_yes` | bis T-0814 |
| Programme (Speichern unter, Export) | `prog-export-*` | überschreiben (nur wenn die Exportdatei schon da ist) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Luecken_Ui.Program_export_overwrite_only_with_yes` | bis T-0814 |
| Programme (Speichern unter, Export) | `prog-export-kochbuch` | überschreiben „Titel – Kochbuch.pdf“ (Ziel ist nicht Titel + Endung) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Kochbuch_export_overwrite_asks` | bis T-0814 |
| Programme (Speichern unter, Export) | `prog-export-obj` | überschreiben .obj und .mtl | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Obj_mtl_export_overwrite_asks` | bis T-0814 |
| Programme (Wiederherstellen) | `*-discard-*` | löschen (je Art ein eigener Test: Office_discard, Verwerfen_brief, Verwerfen_programm, Verwerfen_webdesign, Verwerfen_editor_und_text; Wächter T0815Einzelaktionen.Verwerfen_je_Art_belegt) | Liste | ja | ja: `T0815Einzelaktionen_Ui.Office_discard` | T-0815 |
| Programme (Wiederherstellen) | `prog-recover-no` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Programme_recover_discard` | bis T-0814 |
| Programme (Wiederherstellen) | `prog-restore-broken-drop` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Programme_broken_backup_drop` | bis T-0814 |
| Programmpflege | `trendo-prog-restore-*` | überschreiben | Liste | ja | ja: `T0815Einzelaktionen_Ui.Programmpflege_restore_and_purge` | T-0815 |
| Programmpflege | `trendo-prog-purge-yes-*` | endgültig löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Programmpflege_restore_and_purge` | T-0815 |
| Programmpflege | `reset-yes` | löschen (Einstellungen zurücksetzen) | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Einstellungen_reset` | bis T-0814 |
| Programmpflege | `reset-ask` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0813ZustimmungE2E_Ui.Einstellungen_reset` | bis T-0814 |
| Programmpflege | `btn-src-runtimes-clean` | löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Laufzeiten_clean` | T-0815 |
| Quarantäne | `q-add` | verschieben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Quarantaene_add` | bis T-0814 |
| Quarantäne | `q-restore-*` | verschieben | Liste | ja | ja: `T0815Einzelaktionen_Ui.Quarantaene_restore` | T-0815 |
| Recherche | `rs-end` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Recherche_end_session` | bis T-0814 |
| Setup-Abbild | `wiz-img-write` | endgültig löschen (USB-Stick) | Liste | ja | ja: `T0814ZustimmungRest_Ui.SetupAbbild_write_and_finish` | bis T-0814 |
| Setup-Abbild | `wiz-img-write` | nicht erreichbar im Vollbild der Ersteinrichtung (Claude findet den Knopf dort nicht) | Zustand der Seite | – (für Claude nicht erreichbar) | ja: `T0814ZustimmungRest_Ui.SetupAbbild_fullscreen_not_reachable` | bis T-0814 |
| Setup-Abbild | `wiz-img-finish` | löschen (Abbild) und Trendo vom PC entfernen | Liste | ja | ja: `T0814ZustimmungRest_Ui.SetupAbbild_write_and_finish` | bis T-0814 |
| Sicherung | `backup-one-yes` | überschreiben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Sicherung_backup_one` | bis T-0814 |
| Sicherung | `backup-restore-yes-*` | überschreiben | Liste | ja | ja: `T0815Einzelaktionen_Ui.Sicherung_restore` | T-0815 |
| Speicherplatz | `disk-trash-yes` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Speicherplatz_disk_trash` | bis T-0814 |
| Speicherplatz | `disk-trash` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0813ZustimmungE2E_Ui.Speicherplatz_disk_trash` | bis T-0814 |
| Spiele | `fp-clean-yes` | löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Spiele_fp_clean` | T-0815 |
| Spiele | `game-mixamo-signout` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Spiele_mixamo_signout` | bis T-0814 |
| Stimmen | `ov-delete` | löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Eigene_stimme_delete` | T-0815 |
| Stimmen | `vb-del-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Stimmen_voice_delete` | bis T-0814 |
| TV | `tv-src-remove-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Tv_source_remove` | bis T-0814 |
| Trendo Musik | `ms-delete` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Musik_delete` | bis T-0814 |
| Trendo Musik | `ms-menu-*-delete` | Papierkorb | Liste | ja | ja: `T0815Einzelaktionen_Ui.Musik_menu_delete` | T-0815 |
| Trendo Musik | `ms-ctx-*-delete` | Papierkorb (für Claude nicht erreichbar: Rechtsklick der Liederliste ist ein ContextFlyout, die Brücke sucht dort nicht – derselbe Vorgang über ms-menu-*-delete) | Liste | ja (für Claude ohnehin nicht erreichbar) | ja: `T0815Einzelaktionen_Ui.Musik_menu_delete` | T-0815 |
| Videoschnitt | `ve-exp-del-*` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Video_export_delete` | bis T-0814 |
| Webdesign | `web-seite-loeschen-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_page_delete` | bis T-0814 |
| Webdesign | `web-cms-loeschen-*` | löschen (Sammlung mit allen Einträgen aus cms.trendo.json, kein Papierkorb; erster Klick macht nur scharf) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_cms_delete` | bis T-0814 |
| Webdesign | `web-cms-eintrag-weg-*` | löschen (ein Eintrag aus cms.trendo.json, kein Papierkorb) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_cms_delete` | bis T-0814 |
| Webdesign | `web-sprache-weg-*` | löschen (Sprache mit allen Übersetzungen in den Papierkorb des Projekts; erster Klick macht nur scharf) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_sprache_delete` | bis T-0814 |
| Webdesign | `web-uebersetzung-weg-*` | löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Webdesign_uebersetzung_weg` | T-0815 |
| Webdesign | `web-mod-weg-*` | löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Webdesign_mod_weg` | T-0815 |
| Webdesign | `web-supabase-trennen` | löschen | Liste | ja | ja: `T0815Einzelaktionen_Ui.Webdesign_supabase_trennen` | T-0815 |
| Wissen | `wissen-del` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Wissen_delete` | bis T-0814 |
| eigene offene Datei | `prog-save, Autospeichern, Werkzeug „speichern“ bei offenem Dokument; ed-save/ed-saveas ohne Änderung durch Claude` | überschreiben der eigenen Datei | Hinweis | nein (Ausnahme) | AUSNAHME: Speichern der eigenen offenen Datei der Person fragt bewusst nicht (wie das Autospeichern; Programme heben die alte Fassung unter „Versionen“ auf). Im Editor (keine Versionen) gilt das nur, solange Claude den Text nicht geändert hat – sonst fragt Claude (Korrektur 1, M2) | – |
