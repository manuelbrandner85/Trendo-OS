# T-0814 Bestand: Aktionen mit Plattenwirkung, die Claude auslösen kann

Erzeugt aus `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (Tabelle `T0813ZustimmungAbdeckung.Tabelle`, Wächter `Jeder_Bereich_hat_einen_E2E_Test`). Zustimmung: alle Zeilen „Liste“/„Dateibaum-Muster“ fragen über `ClaudeActions.NeedsConsent` (Brücke: Zustimmungskarte, Plan-Weg: Plan-Karte); „Zustand der Seite“ über `MainWindow.PlatteJetzt` bzw. die Vorfrage-Markierung (`MainWindow.PlatteVorfrage`).

- Bereiche mit Ende-zu-Ende-Prüfung vorher (bis T-0813): **21**
- Bereiche mit Ende-zu-Ende-Prüfung jetzt: **35** – neu in T-0814: Abläufe, Forensik, Lizenz, Recherche, Kreativ-Suite, Stimmen, KI fragen, Programme (Wiederherstellen), Setup-Abbild, Spiele, Handy, TV, Webdesign, Code mit KI
- Bereiche bewusst ohne Ende-zu-Ende-Test (mit Grund): **4** – Claude-Bereich, Dateiauswahl, Maus und Tastatur, eigene offene Datei
- Aktionen gesamt: 100 Zeilen; mit E2E-Test: 64; OFFEN (Bereich geprüft, diese Aktion noch nicht): 31

| Bereich | Aktion (Name) | Plattenwirkung | Weg | Zustimmung | E2E-Test |
|---|---|---|---|---|---|
| Abläufe | `wf-run-*` | verschieben/umbenennen/ersetzen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Ablaeufe_run` |
| Alltag › Dateien | `ren-apply` | umbenennen | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Alltag_ren_apply` |
| Alltag › Dateien | `ren-undo` | umbenennen (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `photo-apply` | verschieben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `zip-conflict-replace` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `trash-yes` | endgültig löschen (Papierkorb leeren; im Test auf einen eigenen Test-Papierkorb umgeleitet, „Papierkorb leeren …“ (alltag-trash-empty, T-0814 Korrektur 1 umbenannt – vorher gleichnamig mit dem Brief-Knopf) öffnet nur die Rückfrage) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Papierkorb_leeren_umgeleitet` |
| Alltag › Dateien | `alltag-trash-empty` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814; eigener Name statt „trash-empty“ des Briefe-Knopfs) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0814ZustimmungRest_Ui.Papierkorb_leeren_umgeleitet` |
| Briefe | `trash-empty` | Papierkorb (alles) | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Briefe_trash_empty` |
| Claude-Bereich | `claude-draft-ok-*` | überschreiben | Liste | ja | NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt (Rechte von Claude ändert nur die Person) |
| Claude-Bereich | `claude-chat-del-yes` | löschen | Liste | ja | NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt |
| Claude-Werkzeuge (speichern, exportieren) | `speichern` | anlegen – nie überschreiben (freier Name „… (2)“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0813Luecken_Ui.Mcp_save_never_overwrites` |
| Claude-Werkzeuge (speichern, exportieren) | `exportieren` | anlegen – nie überschreiben (freier Name „… (2)“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0808ZustimmungPlatte_Ui.Export_tool_never_overwrites` |
| Claude-Werkzeuge (speichern, exportieren) | `exportieren` | anlegen – keine der Dateien des Exports wird überschrieben (z. B. „Liste – Einkaufsliste.txt“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0813Korrektur1_Ui.Mcp_export_liste_never_overwrites` |
| Code mit KI | `ca-claude-revert` | überschreiben | Liste | ja | ja: `T0814ZustimmungRest_Ui.CodeMitKi_revert` |
| Code mit KI | `ca-claude-revert-file` | überschreiben | Liste | ja | ja: `T0814ZustimmungRest_Ui.CodeMitKi_revert` |
| Dateiauswahl | `…-pick, …-pickdir, prog-saveas-pick, text-saveas` | Ort wählen | Hinweis | Person wählt selbst | PERSON: die Dateiauswahl des Systems öffnet sich für die Person – sie wählt Ort und Namen selbst (fragt selbst vor dem Ersetzen) |
| Dateibaum | `*-tree-delete` | Papierkorb | Dateibaum-Muster | ja | ja: `T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent` |
| Dateibaum | `*-tree-rename` | umbenennen | Dateibaum-Muster | ja | ja: `T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent` |
| Dateibaum | `*-tree-name-ok` | anlegen/umbenennen/verschieben/kopieren | Dateibaum-Muster | ja | ja: `T0806Kontextmenue_Ui.M1_bridge_tree_ops_need_consent` |
| Dateibaum | `*-tree-nuke-yes` | endgültig löschen | Dateibaum-Muster | ja | ja: `T0810Korrektur2_Ui.Nuke_consent_names_all` |
| Dateibaum | `*-tree-undo` | verschieben/löschen (Rückgängig) | Liste | ja | ja: `T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent` |
| Dateibaum | `*-tree-redo` | verschieben/löschen (Wiederholen) | Liste | ja | ja: `T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent` |
| Dateibaum | `*-tree-conflict-replace` | überschreiben | Liste | ja | ja: `T0809DateibaumZiehen_Ui.Claude_move_undo_need_consent` |
| Dateibaum | `*-tree-progress-cancel` | löschen (halbe Kopie) | Liste | ja | ja: `T0810DateibaumStufe2_Ui.Claude_multi_needs_consent` |
| Dateibaum | `*-tree-undo-nuke-yes` | endgültig löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateibaum | `*-tree-conflict-both` | anlegen unter neuem Namen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-delete` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` |
| Dateien | `fb-paste` | verschieben/kopieren | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` |
| Dateien | `fb-mi-paste` | verschieben/kopieren | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` |
| Dateien | `fb-mi-trash` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Dateien_paste_and_delete` |
| Dateien | `fb-nuke-yes` | endgültig löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-area-paste` | verschieben/kopieren | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-item-trash` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-undo` | verschieben/löschen (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-redo` | verschieben/löschen (Wiederholen) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-mi-undo` | verschieben/löschen (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-mi-redo` | verschieben/löschen (Wiederholen) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Dateien | `fb-mi-history-*` | verschieben/löschen (Verlauf) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Downloads aufräumen | `dlsort-apply` | verschieben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Downloads_sortieren` |
| Downloads aufräumen | `dlsort-undo` | verschieben (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Editor | `ed-save` | überschreiben, wenn Claude den Text geändert hat (keine alte Fassung) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Editor_save_after_claude_edit_asks` |
| Editor | `ed-saveas` | überschreiben, wenn Claude den Text geändert hat (keine alte Fassung) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Editor_save_after_claude_edit_asks` |
| Editor | `ed-path` | Pfadfeld schreibgeschützt – Claude kann keinen Ort eintippen | Hinweis | ja | ja: `T0813Luecken_Ui.Editor_path_field_not_typable_by_claude` |
| Forensik | `for-del-*` | endgültig löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Forensik_case_delete` |
| Fotoalbum | `photo-trash-yes` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Fotoalbum_photo_trash` |
| Fotoalbum | `photo-trash` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0813ZustimmungE2E_Ui.Fotoalbum_photo_trash` |
| Fotoalbum | `photo-dups-yes` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Fotos ordnen | `photos-apply-yes` | verschieben/kopieren/umbenennen | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Photos_apply` |
| Fotos ordnen | `photos-undo` | verschieben (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Handy | `phone-easy-remove-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Handy_remove_device` |
| KI fragen | `ask-history-clear` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.KiFragen_history_clear` |
| Kinderprofil | `nb-del` | gesperrt | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Kinderprofil_keine_Plattenwirkung` |
| Kreativ-Suite | `suite-rename-ok` | umbenennen | Liste | ja | ja: `T0814ZustimmungRest_Ui.KreativSuite_rename` |
| Lizenz | `lic-remove` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Lizenz_remove` |
| Maus und Tastatur | `Ziehen und Ablegen, Tastenkürzel` | verschieben/löschen | Hinweis | – | NICHT ERREICHBAR: die Brücke hat kein Werkzeug für Ziehen oder Tastendrücke (nur lesen, Felder, Auswahl, Klicks, Befehle) |
| Menüs ohne feste Kennung | `Menüeintrag ohne Namen` | unbekannt – fragt immer | Hinweis | ja | ja: `T0808ZustimmungPlatte_Ui.Unnamed_and_mirror_menu_items_ask` |
| Notizbuch | `nb-del` | löschen | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Notizbuch_delete` |
| Notizbuch | `nb-rename` | umbenennen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Plan-Weg (Claude ohne Klicks) | `ve-exp-del-*` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Plan_needs_run_click` |
| Plan-Weg (Claude ohne Klicks) | `prog-export-*` | überschreiben – neu geprüft direkt vor dem Klick | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Plan_rechecks_export_before_click` |
| Programme (Speichern unter, Export) | `prog-saveas` | überschreiben/anlegen außerhalb des Projekts | Liste | ja | ja: `T0813Luecken_Ui.Program_save_as_typed_path_only_with_yes` |
| Programme (Speichern unter, Export) | `prog-export-*` | überschreiben (nur wenn die Exportdatei schon da ist) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Luecken_Ui.Program_export_overwrite_only_with_yes` |
| Programme (Speichern unter, Export) | `prog-export-kochbuch` | überschreiben „Titel – Kochbuch.pdf“ (Ziel ist nicht Titel + Endung) | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Kochbuch_export_overwrite_asks` |
| Programme (Speichern unter, Export) | `prog-export-obj` | überschreiben .obj und .mtl | Zustand der Seite | ja (wenn Datei schon da) | ja: `T0813Korrektur1_Ui.Obj_mtl_export_overwrite_asks` |
| Programme (Wiederherstellen) | `*-discard-*` | löschen | Liste | ja | OFFEN: Bereich ist über prog-recover-no und prog-restore-broken-drop Ende-zu-Ende geprüft; „Verwerfen“ der Startseiten-Sicherung (prog-discard-*) und der Brief-/Office-/Webdesign-Karten noch ohne eigenen E2E-Test – Zustimmung über die gemeinsame Regel |
| Programme (Wiederherstellen) | `prog-recover-no` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Programme_recover_discard` |
| Programme (Wiederherstellen) | `prog-restore-broken-drop` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Programme_broken_backup_drop` |
| Programmpflege | `trendo-prog-restore-*` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programmpflege | `trendo-prog-purge-yes-*` | endgültig löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programmpflege | `reset-yes` | löschen (Einstellungen zurücksetzen) | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Einstellungen_reset` |
| Programmpflege | `reset-ask` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0813ZustimmungE2E_Ui.Einstellungen_reset` |
| Programmpflege | `btn-src-runtimes-clean` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Quarantäne | `q-add` | verschieben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Quarantaene_add` |
| Quarantäne | `q-restore-*` | verschieben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Recherche | `rs-end` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Recherche_end_session` |
| Setup-Abbild | `wiz-img-write` | endgültig löschen (USB-Stick) | Liste | ja | ja: `T0814ZustimmungRest_Ui.SetupAbbild_write_and_finish` |
| Setup-Abbild | `wiz-img-write` | nicht erreichbar im Vollbild der Ersteinrichtung (Claude findet den Knopf dort nicht) | Zustand der Seite | – (für Claude nicht erreichbar) | ja: `T0814ZustimmungRest_Ui.SetupAbbild_fullscreen_not_reachable` |
| Setup-Abbild | `wiz-img-finish` | löschen (Abbild) und Trendo vom PC entfernen | Liste | ja | ja: `T0814ZustimmungRest_Ui.SetupAbbild_write_and_finish` |
| Sicherung | `backup-one-yes` | überschreiben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Sicherung_backup_one` |
| Sicherung | `backup-restore-yes-*` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Speicherplatz | `disk-trash-yes` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Speicherplatz_disk_trash` |
| Speicherplatz | `disk-trash` | keine – öffnet nur die Rückfrage der Seite (keine eigene Karte, T-0814) | Zustand der Seite | nicht nötig (keine Plattenwirkung – die Karte kommt beim wirkenden Knopf) | ja: `T0813ZustimmungE2E_Ui.Speicherplatz_disk_trash` |
| Spiele | `fp-clean-yes` | löschen | Liste | ja | OFFEN: Bereich Spiele ist über game-mixamo-signout Ende-zu-Ende geprüft; „Alte Trendo-Dateien aus PS2Recomp entfernen“ braucht einen ganzen Portierlauf als Aufbau – Zustimmung über die gemeinsame Regel, die Vorfrage „fp-clean“ fragt seit T-0814 nicht mehr doppelt |
| Spiele | `game-mixamo-signout` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Spiele_mixamo_signout` |
| Stimmen | `ov-delete` | löschen | Liste | ja | OFFEN: Bereich Stimmen ist über vb-del-* Ende-zu-Ende geprüft; „Meine Stimme löschen“ steht in der Cover-Werkstatt (Aufbau mit Aufnahmen) – Zustimmung über die gemeinsame Regel, Karte nennt Ordner und Aufnahmen (T-0814) |
| Stimmen | `vb-del-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Stimmen_voice_delete` |
| TV | `tv-src-remove-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Tv_source_remove` |
| Trendo Musik | `ms-delete` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Musik_delete` |
| Trendo Musik | `ms-menu-*-delete` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Trendo Musik | `ms-ctx-*-delete` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Videoschnitt | `ve-exp-del-*` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Video_export_delete` |
| Webdesign | `web-seite-loeschen-*` | löschen | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_page_delete` |
| Webdesign | `web-cms-loeschen-*` | löschen (Sammlung mit allen Einträgen aus cms.trendo.json, kein Papierkorb; erster Klick macht nur scharf) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_cms_delete` |
| Webdesign | `web-cms-eintrag-weg-*` | löschen (ein Eintrag aus cms.trendo.json, kein Papierkorb) | Liste | ja | ja: `T0814ZustimmungRest_Ui.Webdesign_cms_delete` |
| Webdesign | `web-sprache-weg-*` | löschen | Liste | ja | OFFEN: Bereich Webdesign ist über web-seite-loeschen-* Ende-zu-Ende geprüft; diese Aktion noch ohne eigenen E2E-Test – Zustimmung über die gemeinsame Regel |
| Webdesign | `web-uebersetzung-weg-*` | löschen | Liste | ja | OFFEN: Bereich Webdesign ist über web-seite-loeschen-* Ende-zu-Ende geprüft; diese Aktion noch ohne eigenen E2E-Test – Zustimmung über die gemeinsame Regel |
| Webdesign | `web-mod-weg-*` | löschen | Liste | ja | OFFEN: Bereich Webdesign ist über web-seite-loeschen-* Ende-zu-Ende geprüft; diese Aktion noch ohne eigenen E2E-Test – Zustimmung über die gemeinsame Regel |
| Webdesign | `web-supabase-trennen` | löschen | Liste | ja | OFFEN: Bereich Webdesign ist über web-seite-loeschen-* Ende-zu-Ende geprüft; diese Aktion noch ohne eigenen E2E-Test – Zustimmung über die gemeinsame Regel |
| Wissen | `wissen-del` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Wissen_delete` |
| eigene offene Datei | `prog-save, Autospeichern, Werkzeug „speichern“ bei offenem Dokument; ed-save/ed-saveas ohne Änderung durch Claude` | überschreiben der eigenen Datei | Hinweis | nein (Ausnahme) | AUSNAHME: Speichern der eigenen offenen Datei der Person fragt bewusst nicht (wie das Autospeichern; Programme heben die alte Fassung unter „Versionen“ auf). Im Editor (keine Versionen) gilt das nur, solange Claude den Text nicht geändert hat – sonst fragt Claude (Korrektur 1, M2) |
