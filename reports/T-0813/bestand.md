# T-0813 Bestand: Aktionen mit Plattenwirkung, die Claude auslösen kann

Erzeugt aus `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (Tabelle `T0813ZustimmungAbdeckung.Tabelle`). Zustimmung vorhanden: alle Zeilen „Liste“/„Dateibaum-Muster“ fragen über `ClaudeActions.NeedsConsent` (Brücke: Zustimmungskarte, Plan-Weg: Plan-Karte); „Zustand der Seite“ fragt über `MainWindow.PlatteJetzt`.

- Bereiche mit Ende-zu-Ende-Prüfung vorher (bis T-0812): **8** – Dateien, Alltag › Dateien, Fotos ordnen, Videoschnitt, Plan-Weg (Claude ohne Klicks), Dateibaum, Claude-Werkzeuge (speichern, exportieren), Menüs ohne feste Kennung
- Bereiche mit Ende-zu-Ende-Prüfung jetzt: **21** – Dateien, Alltag › Dateien, Downloads aufräumen, Quarantäne, Programmpflege, Speicherplatz, Fotoalbum, Fotos ordnen, Trendo Musik, Videoschnitt, Plan-Weg (Claude ohne Klicks), Briefe, Wissen, Notizbuch, Kinderprofil, Sicherung, Programme (Speichern unter, Export), Editor, Dateibaum, Claude-Werkzeuge (speichern, exportieren), Menüs ohne feste Kennung
- Bereiche ohne Ende-zu-Ende-Prüfung (offen): **14** – Abläufe, Forensik, Lizenz, Recherche, Kreativ-Suite, Stimmen, KI fragen, Programme (Wiederherstellen), Setup-Abbild, Spiele, Handy, TV, Webdesign, Code mit KI
- Aktionen gesamt: 93 Zeilen; mit E2E-Test: 39; OFFEN: 49

| Bereich | Aktion (Name) | Plattenwirkung | Weg | Zustimmung | E2E-Test |
|---|---|---|---|---|---|
| Abläufe | `wf-run-*` | verschieben/umbenennen/ersetzen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `ren-apply` | umbenennen | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Alltag_ren_apply` |
| Alltag › Dateien | `ren-undo` | umbenennen (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `photo-apply` | verschieben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `zip-conflict-replace` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Alltag › Dateien | `trash-yes` | endgültig löschen (Windows-Papierkorb leeren) | Liste | ja | OFFEN: Ja-Weg würde den echten Windows-Papierkorb leeren – kein Testersatz vorhanden |
| Briefe | `trash-empty` | Papierkorb (alles) | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Briefe_trash_empty` |
| Claude-Bereich | `claude-draft-ok-*` | überschreiben | Liste | ja | NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt (Rechte von Claude ändert nur die Person) |
| Claude-Bereich | `claude-chat-del-yes` | löschen | Liste | ja | NICHT ERREICHBAR: Namen „claude-…“ sind für Claude gesperrt |
| Claude-Werkzeuge (speichern, exportieren) | `speichern` | anlegen – nie überschreiben (freier Name „… (2)“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0813Luecken_Ui.Mcp_save_never_overwrites` |
| Claude-Werkzeuge (speichern, exportieren) | `exportieren` | anlegen – nie überschreiben (freier Name „… (2)“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0808ZustimmungPlatte_Ui.Export_tool_never_overwrites` |
| Claude-Werkzeuge (speichern, exportieren) | `exportieren` | anlegen – keine der Dateien des Exports wird überschrieben (z. B. „Liste – Einkaufsliste.txt“) | Claude-Werkzeug | nicht nötig (überschreibt nie) | ja: `T0813Korrektur1_Ui.Mcp_export_liste_never_overwrites` |
| Code mit KI | `ca-claude-revert` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Code mit KI | `ca-claude-revert-file` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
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
| Forensik | `for-del-*` | endgültig löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Fotoalbum | `photo-trash-yes` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Fotoalbum_photo_trash` |
| Fotoalbum | `photo-dups-yes` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Fotos ordnen | `photos-apply-yes` | verschieben/kopieren/umbenennen | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Photos_apply` |
| Fotos ordnen | `photos-undo` | verschieben (Rückgängig) | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Handy | `phone-easy-remove-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| KI fragen | `ask-history-clear` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Kinderprofil | `nb-del` | gesperrt | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Kinderprofil_keine_Plattenwirkung` |
| Kreativ-Suite | `suite-rename-ok` | umbenennen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Lizenz | `lic-remove` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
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
| Programme (Wiederherstellen) | `*-discard-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programme (Wiederherstellen) | `prog-recover-no` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programme (Wiederherstellen) | `prog-restore-broken-drop` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programmpflege | `trendo-prog-restore-*` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programmpflege | `trendo-prog-purge-yes-*` | endgültig löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Programmpflege | `reset-yes` | löschen (Einstellungen zurücksetzen) | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Einstellungen_reset` |
| Programmpflege | `btn-src-runtimes-clean` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Quarantäne | `q-add` | verschieben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Quarantaene_add` |
| Quarantäne | `q-restore-*` | verschieben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Recherche | `rs-end` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Setup-Abbild | `wiz-img-write` | endgültig löschen (USB-Stick) | Liste | ja | OFFEN: Ja-Weg beschreibt einen echten USB-Stick – nur mit eigenem Testgerät prüfbar |
| Setup-Abbild | `wiz-img-finish` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Sicherung | `backup-one-yes` | überschreiben | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Sicherung_backup_one` |
| Sicherung | `backup-restore-yes-*` | überschreiben | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Speicherplatz | `disk-trash-yes` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Speicherplatz_disk_trash` |
| Spiele | `fp-clean-yes` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Spiele | `game-mixamo-signout` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Stimmen | `ov-delete` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Stimmen | `vb-del-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| TV | `tv-src-remove-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Trendo Musik | `ms-delete` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Musik_delete` |
| Trendo Musik | `ms-menu-*-delete` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Trendo Musik | `ms-ctx-*-delete` | Papierkorb | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Videoschnitt | `ve-exp-del-*` | Papierkorb | Liste | ja | ja: `T0808ZustimmungPlatte_Ui.Video_export_delete` |
| Webdesign | `web-seite-loeschen-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Webdesign | `web-sprache-weg-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Webdesign | `web-uebersetzung-weg-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Webdesign | `web-mod-weg-*` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Webdesign | `web-supabase-trennen` | löschen | Liste | ja | OFFEN: noch kein Ende-zu-Ende-Test (Zustimmung über die gemeinsame Regel, Kern-Test T0808PlattenListe.Jede_Stelle_fragt) |
| Wissen | `wissen-del` | Papierkorb | Liste | ja | ja: `T0813ZustimmungE2E_Ui.Wissen_delete` |
| eigene offene Datei | `prog-save, Autospeichern, Werkzeug „speichern“ bei offenem Dokument; ed-save/ed-saveas ohne Änderung durch Claude` | überschreiben der eigenen Datei | Hinweis | nein (Ausnahme) | AUSNAHME: Speichern der eigenen offenen Datei der Person fragt bewusst nicht (wie das Autospeichern; Programme heben die alte Fassung unter „Versionen“ auf). Im Editor (keine Versionen) gilt das nur, solange Claude den Text nicht geändert hat – sonst fragt Claude (Korrektur 1, M2) |
