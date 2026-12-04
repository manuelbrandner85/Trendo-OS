# T-0815 Bericht: Die 30 offenen Einzelaktionen der Zustimmung Ende-zu-Ende (Ziel 0.9.133)

Basis: main 413eed4b3 (0.9.132). Zweig: `claude/T-0815-einzelaktionen`. Es gab keinen Volltest, nur die gezielten Läufe aus dem Brief.

## Ergebnis in Zahlen

- **Aktionen mit Ende-zu-Ende-Test: vorher 65 von 100, jetzt 95 von 100.** OFFEN ist keine mehr.
  - Alle 30 Aktionen, die nach T-0814 OFFEN waren, haben jetzt einen eigenen Test in `T0815Einzelaktionen_Ui`. Er läuft über den echten Claude-Weg: Brücke → Zustimmungskarte im Claude-Bereich → „Nein“ bzw. „Ja, machen“ der Person.
  - Drei davon erreicht Claude gar nicht: `fb-area-paste`, `fb-item-trash` und `ms-ctx-*-delete`. Der Test belegt das: keine Karte, Meldung „Dieses Element gibt es auf der Seite nicht“, die Platte bleibt byte-gleich.
  - Die übrigen 5 Zeilen tragen wie bisher einen begründeten Status, OFFEN ist nicht darunter: zweimal Claude-Bereich, Autospeichern, Dateiauswahl der Person sowie Ziehen und Tastenkürzel.
- Tabelle: `reports/T-0815/bestand.md`, mit Spalte „seit“: bis T-0814 bzw. T-0815.
- Neuer Wächter `T0815Einzelaktionen.Keine_Aktion_offen`. Er wird rot, sobald eine Zeile OFFEN ist, einen Status ohne Grund trägt oder eine Aktion aus Liste bzw. Dateibaum weder einen Test noch „nicht erreichbar“ hat.

## Je Aktion: Was geprüft ist

Jeder Test prüft drei Dinge:

- **Nein:** Das Werkzeug meldet „Nicht bestätigt“, die Karte verschwindet, und die Platte ist byte-gleich (SHA-256 aller Dateien unter den genannten Wurzeln).
- **Ja:** Es passiert genau die angekündigte Änderung, und nichts daneben.
- **Karte:** Sie nennt das konkrete Ziel.

| Aktion | Test | Karte nennt jetzt |
|---|---|---|
| `fb-undo`, `fb-redo` | `Dateien_undo_redo` | Schritt („Rückgängig: Verschieben von 2 Elementen“) und jede betroffene Datei |
| `fb-mi-undo`, `fb-mi-redo`, `fb-mi-history-*` (Mac-Menü „⋯“) | `Dateien_mac_menu_history` | Schritt bzw. „die letzten 2 Dateiaktionen zurücknehmen (…; …)“ |
| `fb-nuke-yes` | `Dateien_nuke_yes` | Datei und Ordner, „ohne Papierkorb, nicht rückgängig zu machen“ |
| `fb-area-paste`, `fb-item-trash` | `Dateien_context_menus_not_reachable` | für Claude nicht erreichbar (Gegenprobe: `fb-paste` nennt was, woher und wohin) |
| `ren-undo` | `Alltag_ren_undo` | Ordner, Anzahl, „„Urlaub_001.jpg“ wird wieder „a.jpg““ |
| `photo-apply` | `Alltag_photo_apply` | Ordner, Anzahl, Beispiele mit Zielordner (2025\2025-03) |
| `zip-conflict-replace` | `Alltag_zip_replace` | die vorhandene Datei und ihr Ordner, „sie wird ersetzt“ |
| `dlsort-undo` | `Downloads_dlsort_undo` | Ordner und welche Datei wieder wie heißt (siehe Befund B1) |
| `q-restore-*` | `Quarantaene_restore` | Datei, Ursprungsordner, Datum der Quarantäne |
| `trendo-prog-restore-*`, `trendo-prog-purge-yes-*` | `Programmpflege_restore_and_purge` | Programm, Datum, Größe, Sicherungsordner; „ohne Papierkorb“ |
| `btn-src-runtimes-clean` | `Laufzeiten_clean` | den Laufzeitordner (fremder Ordner daneben bleibt) |
| `photo-dups-yes` | `Fotoalbum_dups_yes` | Anzahl und Pfad der Kopien, „das älteste Foto jeder Gruppe bleibt“ |
| `photos-undo` | `Fotos_ordnen_undo` | Anzahl Kopien, Zielordner, „die Originale bleiben“ |
| `ms-menu-*-delete` / `ms-ctx-*-delete` | `Musik_menu_delete` | Titel und Datei / Rechtsklick für Claude nicht erreichbar |
| `ov-delete` | `Eigene_stimme_delete` | Anzahl Aufnahmen und Ordner (das stand schon vorher in der Karte, der Test war schon auf altem Code grün, also keine Lücke) |
| `nb-rename` | `Notizbuch_rename` | Seite, Abschnitt und den neuen Namen |
| `*-discard-*` | `Office_discard` | Dokument, Zeit und Datei der Sicherung (Office, Brief, Webdesign; `prog-discard` hatte es seit T-0814) |
| `backup-restore-yes-*` | `Sicherung_restore` | Sicherung (Datum, Datei) und „Ersetzt n Dateien, ergänzt m …“ |
| `fp-clean-yes` | `Spiele_fp_clean` | PS2Recomp-Ordner und Beispieldatei, „Dateien von PS2Recomp selbst bleiben“ |
| `web-uebersetzung-weg-*` | `Webdesign_uebersetzung_weg` | Seite, Sprache, Anzahl Texte, Ordner; „die Seite selbst bleibt“ |
| `web-mod-weg-*` | `Webdesign_mod_weg` | Mod, Version, Ordner `mods/<id>` |
| `web-supabase-trennen` | `Webdesign_supabase_trennen` | Adresse und Datei `daten.trendo.json`; „die Daten in deinem Supabase-Projekt selbst bleiben unberührt“ |
| `*-tree-conflict-both`, `*-tree-undo-nuke-yes` | `Dateibaum_conflict_both_and_undo_nuke` | Eintrag, Ordner, neuer Name „main (2).py“ bzw. die Datei im Projekt, „ohne Papierkorb“ |

Brief Punkt 2: Keine der 30 Aktionen ist ohne Plattenwirkung.

- Auch „Verwerfen“ (`*-discard-*`) löscht eine Sicherungsdatei (`File.Delete` in `MainWindow.LinkSlots.cs`, `ProgramLinks.cs`, `ProgramShell.cs`).
- `nb-rename` benennt eine Datei um (`Notebook.RenamePage`).
- Darum steht keine davon als „Ausnahme ohne Plattenwirkung“ in der Tabelle.

## Gefundene und geschlossene Lücken (je mit Test, der vorher rot war)

Eine fehlende Zustimmung gab es **nicht**: Jede der 30 Aktionen hat schon vorher über `ClaudeActions.NeedsConsent` gefragt. Gefunden wurden Karten ohne Ziel, doppelte Karten und ein zu großzügiges Muster:

| Nr. | Lücke | Behebung | Test (vorher rot) |
|---|---|---|---|
| L1 | Bei 26 der 30 Aktionen nannte die Karte nur die allgemeine Wirkung, z. B. „die letzte Dateiaktion zurücknehmen“ oder „eine Sicherung zurückspielen“. Welche Dateien, welcher Ordner, welcher Eintrag betroffen war, stand nicht darin. Ausgenommen sind `ov-delete` (hatte schon ein Ziel) und die drei für Claude unerreichbaren Rechtsklick-Einträge. Dieselbe Lücke hatten die Nachbarknöpfe `fb-paste`, `fb-mi-paste`, `fb-delete` und `fb-mi-trash`; auch sie nennen jetzt das Ziel. | `PlatteZiel(knopf, ziel)` an jeder Stelle, nur Kartentext im vorhandenen Weg. Neue Lesehilfen ohne Wirkung: `FileUndo.Pending`, `Renamer.Pending`. | 22 Tests in `T0815Einzelaktionen_Ui` (alle außer `Eigene_stimme_delete` und den beiden Erst-Klick-Tests), Beleg `rot-vorher.log` |
| L2 | Doppelte Karte: „… Kopien in den Papierkorb …“ (Fotoalbum) und „Endgültig löschen …“ (Programmpflege) öffnen nur die Rückfrage der Seite. Trotzdem zeigte schon Claudes erster Klick eine Lösch-Karte. Ein „Nein“ dort brach den Vorgang ab, ein „Ja“ löschte nichts. | `PlatteVorfrage` an beiden Knöpfen. Neu in der festen Liste `ClaudeActions.VorfrageKnoepfe`, in der Testliste `ErlaubteVorfragen` und im App-Wächter `T0814Vorfrage_Ui`: `photo-dups-trash`, `trendo-prog-purge-*`. | `Erster_Klick_Fotoalbum_dups`, `Erster_Klick_Programmpflege_purge` (vorher „Nicht bestätigt“) |
| L3 | ZIP „Ersetzen“: Beim Packen kennt die Ausnahme nur den Dateinamen, beim Entpacken nur relative Pfade. Die Karte hätte keinen Ordner nennen können, und „sie werden ersetzt“ stand auch bei einer einzigen Datei. | Der Ordner kommt vom Aufrufer (`zipOrdner`), dazu Einzahl/Mehrzahl. | `Alltag_zip_replace` |
| L4 | Freie Ports „Ja, entfernen“ nannte nicht, in welchem PS2Recomp-Ordner gelöscht wird. | Ordner und „Dateien von PS2Recomp selbst bleiben“ ergänzt. | `Spiele_fp_clean` |
| L5 | `ClaudeActions.Muster` übersetzte `*` in `[^\s]+`, also jedes Zeichen außer Leerraum. Ein fremder Name wie „tv-src-remove-1.ok“, „web-cms-loeschen-0/x“, „web-seite-loeschen-ü“ oder einer mit Kelvin-Zeichen passte zur Vorfrage-Liste. So ein Knopf hätte mit einer Vorfrage-Markierung keine Karte gezeigt. | Siehe nächster Abschnitt. | `T0815Einzelaktionen.Muster_nur_Kennungen`; auf altem Code `rot-vorher-muster.log` (6 von 6 rot) |
| L6 | `VorfrageErlaubt` prüfte nur das Muster. Ein wirkender Plattenknopf, der zufällig zu einem Vorfrage-Muster passt, z. B. `trendo-prog-purge-yes-0` zu `trendo-prog-purge-*`, hätte mit `PlatteVorfrage` stumm werden können. | Eine einfache Vorfrage (`zweiKlick: false`) gilt nur für Namen ohne Plattenwirkung. Leere Namen gelten nie. | `Muster_nur_Kennungen` (`VorfrageErlaubt("trendo-prog-purge-yes-0", false) == false`, obwohl das Muster passt) |

## Änderung an `ClaudeActions.Muster` und Mutationstest

- `src/Trendo.Core/W2/ClaudePlatte.cs`:
  - `*` wird jetzt zu `(?-i:[A-Za-z0-9_-]+)`, also nur noch eine Kennung aus Buchstaben A–Z/a–z, Ziffern, „_“ und „-“.
  - Für Groß- und Kleinschreibung gilt der Platzhalter nicht. Damit faltet keine Unicode-Regel ein fremdes Zeichen herein, etwa „K“ (Kelvin) zu „k“.
  - Die Regel gilt gleich für die Zustimmungsliste (`DiskEffect`/`DiskEffectText`) und die Vorfrage-Liste.
  - Neu ist `ClaudeActions.PasstMuster(muster, name)` für Wächter und Tests.
- Mutationstest `T0815Einzelaktionen.Muster_nur_Kennungen`:
  - Für 5 konstruierte fremde Namen bildet der Test die alte Regel nach. Er belegt, dass sie heute fälschlich passen. Mit der neuen Regel passen sie nicht mehr, und `VorfrageErlaubt` lehnt sie ab, d. h. die Brücke fragt mit Karte.
  - Auf dem alten Code ist derselbe Satz Aussagen rot (`rot-vorher-muster.log`).
  - Gegenprobe: echte Kennungen passen weiter, z. B. `tv-src-remove-0`, `vb-del-stimme-erika`, `ce-tree-undo`, `office-discard-tabelle-0`, `web-uebersetzung-weg-0-0`, `ms-menu-12-delete`.
  - Alle E2E-Klassen (T0808–T0815) sind mit dem engen Muster grün.
- Grenze, ehrlich: Für die Plattenliste heißt „enger“ auch, dass ein erfundener Name wie „fb-mi-history-1.bak“ nicht mehr als Plattenknopf zählt. Echte Namen bildet Trendo nur aus Nummern und Kennungen, die alle weiter passen (Gegenprobe oben und alle E2E-Läufe). Ein Knopf mit Punkt im Namen würde nur noch über die übrigen Regeln fragen (Beschriftung, Software).

## Wächter selbst per Mutation geprüft

`T0815Einzelaktionen.Waechter_Mutation` prüft zwei Dinge.

**Tabelle:**
- Eine erledigte Zeile wird zurück auf OFFEN gesetzt → rot.
- Ein Status ohne Grund („AUSNAHME“) → rot.
- Ein leerer Nachweis → rot.

**Prüfung `Bedient`** (zählt der Test die Kennung wirklich über den Claude-Weg?):
- Zählt nicht: die Kennung nur erwähnt (Kommentar, `Assert.Contains`).
- Zählt nicht: die Person drückt selbst.
- Zählt nicht: die Lambda-Umgehung aus T-0814, ein eigener Klick in einem Lambda.
- Zählt nicht: eine fremde Kennung (`fb-undo-alt`, `q-restore-0.bak`).
- Zählt nicht: ein Aufruf über eine Hilfsmethode, in der die Kennung steckt. Deshalb rufen die Tests `PlatteE2E.Klick` selbst auf, auch für „nicht erreichbar“.
- Zählt: nur der echte `PlatteE2E.Nein/Ja/Klick(w, m, "<kennung>"…)`.

## Befunde, die offen bleiben (nach Risiko)

1. **B1 – zwei Knöpfe teilen sich eine Rückgängig-Datei.** „Rückgängig“ in Downloads aufräumen (`dlsort-undo`) und in Alltag › Dateien (`ren-undo`, nach „Ordnen“ der Fotos) nutzen dieselbe zuletzt geschriebene Rückgängig-Datei (`_lastUndo`).
   - Wer in Alltag umbenennt und danach in Downloads „Rückgängig“ drückt, nimmt das Umbenennen zurück.
   - Die Karte nennt jetzt die Dateien, die wirklich zurückgehen. Der Test zeigt genau diesen Fall: Die Karte von `dlsort-undo` nennt „Urlaub_001.jpg wird wieder a.jpg“.
   - Das Verhalten selbst ist unverändert. Getrennte Rückgängig-Dateien je Seite wären ein eigener kleiner Umbau. **Vorschlag für ein Folgepaket.**
2. **B2 – Rechtsklick-Menüs für Claude unerreichbar.** Betroffen sind `fb-area-paste`, `fb-item-trash` und `ms-ctx-*-delete`.
   - Das ist keine Sicherheitslücke: Claude erreicht dieselben Vorgänge über `fb-paste`, `fb-delete`/`fb-mi-trash` und `ms-menu-*-delete`, jeweils mit Karte.
   - Ziele haben die Einträge trotzdem bekommen, für den Fall, dass sie später freigegeben werden.
3. **B3 – Grenzen der Test-Doppel.** Ersetzt sind:
   - der Windows-Papierkorb (`TrashOverride`, `SongRecycleOverride`);
   - ein Laufwerk ohne Papierkorb (`RecycleBinCheck`);
   - das Mikrofon (`MicRecordOverride`);
   - Compiler und PS2Recomp (`FreePortRunnerOverride`).

   Supabase „Trennen“ löscht nur die lokale Datei `daten.trendo.json` und baut keine Netzverbindung auf. Es gibt also nichts Echtes, das ungeprüft bliebe. Die Cloud-Daten fasst Trendo nie an, und die Karte sagt das.
4. Ein echter Lauf mit dem Claude-Abo gehört nicht dazu, wie in T-0813/T-0814: Die Brücke wird im Test direkt angesprochen.

## Prüfläufe

(Logs ohne Benutzerpfade, `C:\Users\<user>`.)

- **App gezielt** (54 Klassen, Liste in `reports/T-0815/app-gezielt.log`, Kopf): 306 Tests, 0 rot, 1 übersprungen (Z3 PC-Lauf, nur mit TRENDO_PC_LAUF=1)
- **Kern gezielt** (T0777 inkl. `T0777StilleTests`, T0780, T0801, T0806, T0808–T0815, RechteKern, NoFixedUser, ClaudeExtras, TrendoMcp, WebDesign): **799 Tests, 0 rot.** Beleg: `kern-gezielt.log`.
  - Dabei war der Feldfluss-Wächter `RechteKernFix13.Feldfluesse_geprueft` zunächst rot. Grund: Die neue `PhotosUndoZiel` liest das Protokoll des letzten Einsortierens nur für den Kartentext. Die Ausnahme ist begründet eingetragen, wie `CaRevertZiel` in T-0814.
- **Vorher rot** (alter Code 413eed4b3, nur die neuen Tests):
  - `rot-vorher.log`: 25 App-Tests, davon 24 rot. Jeweils fehlt das Ziel in der Karte bzw. ein erster Klick zeigt eine Karte.
  - Grün auf altem Code ist nur `Eigene_stimme_delete`, dort fehlte nichts.
  - `rot-vorher-muster.log`: 6 von 6 rot.
- **Fokus:** KiStepGuarded, KiWatchFocus und KiGiveBackFocus sind unverändert, T0811 und T0812 sind grün. Es gibt keine neuen Pinsel und keine neuen Stile. Alle Texte sind auf Deutsch und in Alltagswörtern.

## Bilder

- `reports/T-0815/zustimmungskarte-dateien-rueckgaengig.png`: Zustimmungskarte im Windows-Stil von „Dateien“ – Claude will das Verschieben zweier Rechnungen zurücknehmen; die Karte nennt den Schritt („Rückgängig: Verschieben von 2 Elementen“) und beide Dateien. Erzeugt mit dem neuen Bildfall `zustimmung-dateien` in `tools/Trendo.Render/Program.cs` (echte Brücke, Karte bleibt offen; `TRENDO_SHOT=zustimmung-dateien TRENDO_STYLE=windows`). Nebenbefund im Bild: in der Adressleiste überlagert der Platzhalter „Dokumente durchsuchen“ die Pfadkrümel – nicht Teil dieses Pakets, nicht geändert.

## Vorschlag `neuerungen/0.9.133.md`

```markdown
# Trendo 0.9.133

## Claude sagt genau, was es ändern möchte
- Rückgängig und Wiederholen im Datei-Explorer: Die Rückfrage nennt den Schritt und jede Datei, die dabei verschoben oder gelöscht wird – auch bei „die letzten 2 Dateiaktionen zurücknehmen“.
- Endgültig löschen ohne Papierkorb, Ersetzen beim Packen und Entpacken, Fotos ordnen, Umbenennen rückgängig machen, Downloads zurücksortieren, Datei aus der Quarantäne zurücklegen: Die Rückfrage nennt Datei, Ordner und was mit ihr passiert.
- Programmpflege: Beim Zurückholen und beim endgültigen Löschen einer Programm-Sicherung stehen Name, Datum, Größe und Ordner in der Rückfrage. Ebenso beim Entfernen ungenutzter Grundprogramme.
- Sicherung zurückspielen, Sicherungen nach einem Absturz verwerfen, Notizbuchseite umbenennen, Lied löschen, doppelte Fotos, Fotos-Einsortieren zurücknehmen, alte Dateien aus PS2Recomp entfernen: Die Rückfrage nennt genau den Eintrag.
- Webdesign: Übersetzungsvorschlag verwerfen, Mod entfernen und Supabase trennen sagen, welche Datei im Projekt wegkommt. Beim Trennen steht dabei: Deine Daten bei Supabase bleiben, wie sie sind.

## Weniger doppelte Rückfragen
- „Kopien in den Papierkorb …“ im Fotoalbum und „Endgültig löschen …“ in der Programmpflege öffnen nur noch die Frage auf der Seite. Claude fragt erst beim Knopf, der wirklich etwas tut.

## Sicherer
- Die Liste der Knöpfe, die ohne eigene Rückfrage auskommen, gilt nur noch für genau die vorgesehenen Namen. Ein ähnlich klingender fremder Name fragt immer nach.

## Ehrlich
- Alle 30 Aktionen, die bisher nur über ihren Bereich geprüft waren, sind jetzt einzeln durchgespielt: 95 von 100 Aktionen mit eigener Prüfung. Die übrigen 5 sind Fälle, die Claude gar nicht auslösen kann oder bei denen du selbst die Datei auswählst.
- Drei Rechtsklick-Menüs (Einfügen in die freie Fläche, Löschen am Eintrag, Rechtsklick in der Liederliste) kann Claude nicht bedienen. Dieselben Dinge gehen über die Knöpfe daneben, und dort fragt Claude nach.
- „Rückgängig“ in „Downloads aufräumen“ und in „Alltag › Dateien“ nimmt den jeweils letzten dieser Schritte zurück, egal auf welcher Seite er war. Die Rückfrage nennt jetzt die echten Dateien. Getrennte Rückgängig-Schritte je Seite kommen später.
- Den echten Windows-Papierkorb, das Mikrofon und PS2Recomp ersetzen wir in den automatischen Prüfungen durch Testordner und Testprogramme.
```

## Abnahmekriterien (paket-brief-2.md), ehrlich bewertet

1. **Funktioniert im echten Ablauf:** erfüllt für alle 30 Aktionen über den echten Claude-Weg (Brücke, Karte, Ja/Nein). Ausnahmen sind die Test-Doppel aus B3.
2. **Keine Attrappe, kein zweiter Mechanismus:** erfüllt. Es gibt nur Kartentext (`PlatteZiel`) und die vorhandene Vorfrage-Markierung (`PlatteVorfrage`) mit fester Liste.
3. **Tests, die vorher rot waren:** erfüllt (`rot-vorher.log`, `rot-vorher-muster.log`).
4. **Keine Funktion verloren:** erfüllt in den gezielten Läufen. Einen Volltest gab es nicht, wie vorgegeben.
5. **Verständlich und auf Deutsch:** erfüllt. Die Karten nennen Datei, Ordner und Eintrag in Alltagssprache.
6. **Offen dokumentiert:** erfüllt, siehe „Befunde, die offen bleiben“ und `bestand.md`.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Paket T-0815 (Ziel 0.9.133)
- Verwendete Sprachen: C# (.NET 10, Avalonia 12). Python nur als Hilfsskript für Textersetzungen außerhalb des Repos.
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Alle Änderungen betreffen Kartentexte, Listen und Tests der vorhandenen C#-Oberfläche und Brücke. Das ist nicht leistungskritisch, Rust brächte hier keinen Vorteil und eine unnötige Sprachmischung.
- Durchgeführte Tests: App gezielt, Kern gezielt (799), Vorher-rot-Läufe, Renderbild.
- Gemessene Verbesserungen: keine Leistungsmessung nötig, da reine Verhaltens- und Textänderungen.
- Offene Probleme: B1–B4 oben.
