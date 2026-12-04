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
| `fb-undo`, `fb-redo` | `Dateien_undo_redo` | Schritt („Rückgängig: Verschieben von 2 Elementen“), jede betroffene Datei und (K1) wohin sie wandern |
| `fb-mi-undo`, `fb-mi-redo`, `fb-mi-history-*` (Mac-Menü „⋯“) | `Dateien_mac_menu_history` | Schritt bzw. „die letzten 2 Dateiaktionen zurücknehmen (…; …)“ |
| `fb-nuke-yes` | `Dateien_nuke_yes` | Datei und Ordner, „ohne Papierkorb, nicht rückgängig zu machen“ |
| `fb-area-paste`, `fb-item-trash` | `Dateien_context_menus_not_reachable` | für Claude nicht erreichbar (Gegenprobe: `fb-paste` nennt was, woher und wohin) |
| `ren-undo` | `Alltag_ren_undo` | Ordner, Anzahl, „„Urlaub_001.jpg“ wird wieder „a.jpg““ |
| `photo-apply` | `Alltag_photo_apply` | Ordner, Anzahl, Beispiele mit Zielordner (2025\2025-03) |
| `zip-conflict-replace` | `Alltag_zip_replace`, (K1) `Alltag_zip_unpack_replace` | die vorhandene Datei bzw. die Dateien relativ zum Zielordner und den Ordner, „sie wird/werden ersetzt“ |
| `dlsort-undo` | `Downloads_dlsort_undo` | Ordner und welche Datei wieder wie heißt; seit K1 eigener Rückgängig-Speicher (`Downloads_undo_nimmt_kein_umbenennen_zurueck`) |
| `q-restore-*` | `Quarantaene_restore` | Datei, Ursprungsordner, Datum der Quarantäne |
| `trendo-prog-restore-*`, `trendo-prog-purge-yes-*` | `Programmpflege_restore_and_purge` | Programm, Datum, Größe, Sicherungsordner; „ohne Papierkorb“ |
| `btn-src-runtimes-clean` | `Laufzeiten_clean` | den Laufzeitordner (fremder Ordner daneben bleibt) |
| `photo-dups-yes` | `Fotoalbum_dups_yes` | Anzahl und Pfad der Kopien, „das älteste Foto jeder Gruppe bleibt“ |
| `photos-undo` | `Fotos_ordnen_undo` | Anzahl Kopien, Zielordner, „die Originale bleiben“ |
| `ms-menu-*-delete` / `ms-ctx-*-delete` | `Musik_menu_delete` | Titel und Datei / Rechtsklick für Claude nicht erreichbar |
| `ov-delete` | `Eigene_stimme_delete` | Anzahl Aufnahmen und Ordner (das stand schon vorher in der Karte, der Test war schon auf altem Code grün, also keine Lücke) |
| `nb-rename` | `Notizbuch_rename` | Seite, Abschnitt und den neuen Namen |
| `*-discard-*` | `Office_discard`; (K1) `Verwerfen_brief`, `Verwerfen_programm`, `Verwerfen_webdesign`, `Verwerfen_editor_und_text` | Dokument, Zeit und Datei der Sicherung, je Art eigener Test (Wächter `Verwerfen_je_Art_belegt`) |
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

## Korrekturrunde K1 (nach der unabhängigen Prüfung)

Basis 67f66bd9f, gleicher Zweig. Vier leichte Befunde, alle behoben.

| Nr. | Befund | Behebung | Nachweis (vorher rot bzw. Mutation) |
|---|---|---|---|
| K1-L1 | Der Wächter `Keine_Aktion_offen` ließ „NICHT ERREICHBAR: …“ bei einer Aktion der Liste ohne Beleg durch; nur die festen Zahlen in `Bestand_T0815` fingen das. | `Offene()` lässt „NICHT ERREICHBAR“ für Liste/Dateibaum nur noch bei Namen „claude-…“ zu. Die Brücke lehnt diese immer ab; der Wächter prüft dazu den Quelltext von `BridgeControlGuard`. Alle anderen Unerreichbaren brauchen einen Test, der es zeigt (wie `fb-area-paste`). | Mutation `ov-delete` → „NICHT ERREICHBAR: ohne Beleg“: alter Wächter grün (nur `Bestand_T0815` rot), neuer Wächter selbst rot („OFFEN bzw. ohne Grund: ov-delete“). Beleg `mutation-k1-l1.log`; dauerhaft als Mutation 4 in `Waechter_Mutation`. |
| K1-L2 | `*-discard-*` war nur über `office-discard-tabelle-0` belegt. | Je Art ein eigener Ende-zu-Ende-Test (Nein byte-gleich, Ja genau die Datei weg): `Verwerfen_brief` (`letter-discard-0`), `Verwerfen_programm` (`prog-discard-0`), `Verwerfen_webdesign` (`wd-discard-0`, die Seite bleibt), `Verwerfen_editor_und_text` (`ed-discard-0` stellvertretend für alle angeschlossenen Programme – sie bauen die Karte an derselben Stelle – und `office-discard-text-0`). Neuer datengetriebener Wächter `Verwerfen_je_Art_belegt`: Jede App-Datei, die Verwerfen-Knöpfe erzeugt, muss einer Art mit Nein- und Ja-Test zugeordnet sein (Mutation: Test entfernt bzw. neue Datei → rot). | Die neuen Tests waren auf dem alten Code grün: Die Karten nannten das Ziel schon seit T-0815. Es fehlte die Abdeckung, keine Funktion. Beim Brief: Neben dem Claude-Bereich ist die Seite schmal und zeigt die Vorschau. Claude schaltet erst mit „letter-preview-toggle“ auf „Schreiben“; vorher meldet die Brücke „ausgeblendet“ und es passiert nichts. |
| K1-L3 | `dlsort-undo` und `ren-undo`/`photo-apply` teilten sich `_lastUndo`: „Downloads › Rückgängig“ konnte ein Umbenennen in Alltag zurücknehmen. | Eigener Speicher `_lastDlUndo` für „Downloads aufräumen“ (`MainWindow.Sys03.cs`), `RueckgaengigZiel(datei)` je Seite. Es ist nur ein Feld im Speicher, kein Dateiformat: Nichts wird migriert, nichts geht verloren. Die Rückgängig-Dateien unter `werkzeuge/rueckgaengig` bleiben, wie sie sind. | `Downloads_undo_nimmt_kein_umbenennen_zurueck` (erst Downloads sortieren, dann in Alltag umbenennen, dann Downloads-Rückgängig): auf altem Code rot. Danach nimmt `ren-undo` das Umbenennen weiter zurück. `Downloads_dlsort_undo` prüfte den alten Befund als Teil des Tests; dieser Teil ist durch den neuen Test ersetzt. |
| K1-L4a | Die Karte von Datei-Rückgängig/Wiederholen nannte nicht, wohin die Dateien wandern. | `FileUndo.PendingOps` (nur lesen) und `FilesVerlaufWohin`: je Art „zurück nach „…““, „wieder nach „…““, „aus dem Papierkorb zurück nach …“, „die Kopie(n) kommen in den Papierkorb, aus …“ usw., höchstens drei Ordner. | `Dateien_undo_redo` um „– zurück nach „Rechnungen““ und „– wieder nach „Dokumente““ ergänzt: auf altem Code rot. |
| K1-L4b | ZIP „Ersetzen“ beim Entpacken war ungetestet. Beim Entpacken standen Pfade mit „/“, ein absoluter Name wäre mit „im Ordner …“ doppelt erschienen, und bei mehr als 50 Treffern stimmte die Zahl nicht. | `ZipErsetztZiel`: Namen relativ zum Ordner mit Systemtrenner, der Ordner genau einmal, ab `Archives.KonfliktGrenze` (50) „mindestens“. | `Alltag_zip_unpack_replace` (Archiv mit „beleg.txt“ und „belege/mai.txt“): auf altem Code rot (Trenner). |
| K1-L4c | `FotoOrdnenZiel` baute beim Entstehen der Karte den vollen Plan im UI-Takt: jedes Foto öffnen, dazu ein quadratischer Namensvergleich. | Gezählt werden nur die Namen (`PhotoSorter.Fotos`). Das Datum wird nur für die drei Beispiele gelesen (`PhotoSorter.Zielordner`, dieselbe Regel wie `Plan`, der sie jetzt mitbenutzt). | Kein rot-Test möglich (die Karte sagt dasselbe wie vorher). Gemessen in `Fotos_ordnen_Karte_ohne_vollen_Plan`: bei 1500 Fotos voller Plan 227 ms, Karte 2 ms. Anzahl, Reihenfolge und Zielordner sind gleich dem Plan. |
| K1-L4d | Windows-Stil: Der Pfad in der Adressleiste lief unter das Suchfeld. | Klein und sicher: Der Pfad liegt in einem `ScrollViewer` ohne sichtbaren Balken („fb-crumbs-view“) mit `ClipToBounds`. Er bleibt in der Leiste und zeigt das Ende, also den aktuellen Ordner, wie im Explorer. Die vorderen Teile sind per Mausrad erreichbar. | Bild vorher/nachher: `adressleiste-vorher.png`, `adressleiste-nachher.png`. |

## Befunde, die offen bleiben (nach Risiko)

1. **B1 – behoben in K1 (K1-L3).** „Rückgängig“ in Downloads aufräumen und in Alltag › Dateien haben je einen eigenen Speicher.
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
- **Korrekturrunde K1** (Stand nach den K1-Änderungen, gleicher Filter wie oben plus die Klassen, die die K1-Stellen berühren):
  - **App gezielt K1:** 61 Klassen (die 54 von oben plus `OsStyles_Ui`, `ZipConflictUiTests`, `T0708_HuelleEtappe1_Ui`, `T0711_HuelleEtappe1b_Ui`, `T0716_HuelleE4_Ui`, `StudioHeadingTests`, `OfficeNetzFeedbackTests`). Ergebnis: **358 Tests, 0 rot**, 1 übersprungen (Z3 PC-Lauf, nur mit `TRENDO_PC_LAUF=1`). Beleg `app-gezielt-k1.log`, die Klassenliste steht im Kopf.
  - **Kern gezielt K1:** Filter wie oben plus `Sys02`. Ergebnis: **829 Tests, 0 rot.** Beleg `kern-gezielt-k1.log`.
  - **Vorher rot K1** (Code 67f66bd9f mit den neuen App-Tests): 31 Tests, davon 3 rot: `Dateien_undo_redo` (wohin), `Alltag_zip_unpack_replace` und `Downloads_undo_nimmt_kein_umbenennen_zurueck`. Beleg `rot-vorher-k1.log`.
    - Die vier Verwerfen-Tests waren dort grün: Es fehlte die Abdeckung, nicht die Funktion.
  - **Mutation K1-L1:** Beleg `mutation-k1-l1.log` (siehe Tabelle K1).
- **Fokus:** KiStepGuarded, KiWatchFocus und KiGiveBackFocus sind unverändert, T0811 und T0812 sind grün. Es gibt keine neuen Pinsel und keine neuen Stile. Alle Texte sind auf Deutsch und in Alltagswörtern.

## Bilder

- `reports/T-0815/zustimmungskarte-dateien-rueckgaengig.png` (Stand K1): Zustimmungskarte von „Dateien“ im Windows-Stil. Claude will das Verschieben zweier Rechnungen zurücknehmen.
  - Die Karte nennt den Schritt („Rückgängig: Verschieben von 2 Elementen“), beide Dateien und jetzt auch, wohin sie zurückgehen („zurück nach „…\Rechnungen““).
  - Erzeugt mit dem Bildfall `zustimmung-dateien` in `tools/Trendo.Render/Program.cs`: echte Brücke, die Karte bleibt offen; `TRENDO_SHOT=zustimmung-dateien TRENDO_STYLE=windows`.
  - Der Testordner liegt im Benutzerordner. Darum ist im Bild nachträglich der Benutzername in der Pfadzeile der Karte durch `<user>` ersetzt; sonst ist das Bild unverändert.
- `reports/T-0815/adressleiste-vorher.png` / `adressleiste-nachher.png` (K1-L4d): Ausschnitt der Adressleiste aus demselben Bildfall.
  - Vorher läuft „Lokaler Datenträger › … › Dokumente“ unter das Suchfeld „Dokumente durchsuchen“.
  - Nachher bleibt der Pfad in der Leiste und zeigt den aktuellen Ordner.

## Vorschlag `neuerungen/0.9.133.md`

```markdown
# Trendo 0.9.133

## Claude sagt genau, was es ändern möchte
- Rückgängig und Wiederholen im Datei-Explorer: Die Rückfrage nennt den Schritt, jede Datei, die dabei verschoben oder gelöscht wird, und wohin sie wandert – auch bei „die letzten 2 Dateiaktionen zurücknehmen“.
- Endgültig löschen ohne Papierkorb, Ersetzen beim Packen und Entpacken (vorhandene Dateien mit ihrem Platz im Zielordner), Fotos ordnen, Umbenennen rückgängig machen, Downloads zurücksortieren, Datei aus der Quarantäne zurücklegen: Die Rückfrage nennt Datei, Ordner und was mit ihr passiert.
- Programmpflege: Beim Zurückholen und beim endgültigen Löschen einer Programm-Sicherung stehen Name, Datum, Größe und Ordner in der Rückfrage. Ebenso beim Entfernen ungenutzter Grundprogramme.
- Sicherung zurückspielen, Sicherungen nach einem Absturz verwerfen, Notizbuchseite umbenennen, Lied löschen, doppelte Fotos, Fotos-Einsortieren zurücknehmen, alte Dateien aus PS2Recomp entfernen: Die Rückfrage nennt genau den Eintrag.
- Webdesign: Übersetzungsvorschlag verwerfen, Mod entfernen und Supabase trennen sagen, welche Datei im Projekt wegkommt. Beim Trennen steht dabei: Deine Daten bei Supabase bleiben, wie sie sind.

## Weniger doppelte Rückfragen
- „Kopien in den Papierkorb …“ im Fotoalbum und „Endgültig löschen …“ in der Programmpflege öffnen nur noch die Frage auf der Seite. Claude fragt erst beim Knopf, der wirklich etwas tut.

## Verlässlicher
- „Rückgängig“ in „Downloads aufräumen“ nimmt nur noch das Einsortieren der Downloads zurück. Ein Umbenennen in „Alltag › Dateien“ bleibt davon unberührt und hat sein eigenes „Rückgängig“.
- Datei-Explorer im Windows-Stil: Ein langer Pfad in der Adressleiste läuft nicht mehr unter das Suchfeld, der aktuelle Ordner bleibt sichtbar.
- Die Rückfrage zu „Fotos ordnen“ erscheint auch bei großen Fotoordnern sofort.

## Sicherer
- Die Liste der Knöpfe, die ohne eigene Rückfrage auskommen, gilt nur noch für genau die vorgesehenen Namen. Ein ähnlich klingender fremder Name fragt immer nach.

## Ehrlich
- Alle 30 Aktionen, die bisher nur über ihren Bereich geprüft waren, sind jetzt einzeln durchgespielt: 95 von 100 Aktionen mit eigener Prüfung. Die übrigen 5 sind Fälle, die Claude gar nicht auslösen kann oder bei denen du selbst die Datei auswählst.
- „Verwerfen“ nach einem Absturz ist für jede Art einzeln geprüft: Brief, Programme, Web Design, Office und die angeschlossenen Programme. Die angeschlossenen Programme teilen sich denselben Baustein; geprüft ist er am Editor.
- Drei Rechtsklick-Menüs (Einfügen in die freie Fläche, Löschen am Eintrag, Rechtsklick in der Liederliste) kann Claude nicht bedienen. Dieselben Dinge gehen über die Knöpfe daneben, und dort fragt Claude nach.
- Neben dem Claude-Bereich zeigt der Brief-Assistent die Vorschau. Claude muss erst auf „Schreiben“ wechseln, bevor es etwas im Brief drücken kann.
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
- Durchgeführte Tests: App gezielt (306; K1: 358), Kern gezielt (799; K1: 829), Vorher-rot-Läufe, Mutationsnachweis K1-L1, Renderbilder.
- Gemessene Verbesserungen: Karte „Fotos ordnen“ bei 1500 Fotos 2 ms statt 227 ms (K1-L4c); sonst reine Verhaltens- und Textänderungen.
- Offene Probleme: B2–B4 oben (B1 in K1 behoben).
