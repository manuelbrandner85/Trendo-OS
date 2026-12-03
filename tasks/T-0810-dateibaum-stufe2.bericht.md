# Bericht T-0810: Dateibaum Stufe 2 – Mehrfachauswahl, Ziehen in den Explorer, Fortschritt mit Abbrechen

**Branch:** `claude/T-0810-dateibaum-stufe2` (Basis main 0.9.127 = 1dcc036ed), eigene Kopie in `%TEMP%\trendo-auftrag-T-0810`.
**Auftrag:** Dateibaum im Code-Editor und in „Code mit KI“ (T-0806 Kontextmenü, T-0809 Ziehen/Rückgängig) um Mehrfachauswahl, Ziehen nach außen und Fortschritt mit Abbrechen erweitern. Vorbild: Dateibaum in VS Code / JetBrains, eigene Umsetzung (Clean-Room).

## Was war (Beleg)
- T-0809-Bericht, Abschnitt Grenzen: „Keine Mehrfachauswahl im Baum“, „Ziehen aus dem Baum hinaus (in den Explorer) gibt es nicht“, „Kein Fortschrittsbalken und kein Abbrechen … Kopiervorgang läuft im Bedienfaden“, „mehr als 200 000 Einträge weist der Baum ab“.
- Code auf main: `CodeTreeState` kannte nur ein gewähltes Element (`Sel`); `CtQueueRun` rief `CodeTreeOps.Transfer` synchron im Bedienfaden; das Ziehen gab nur Text mit Baum-Kennung mit (`DataTransferItem.CreateText`).
- Neue Tests auf main nicht übersetzbar: Kern 25 Fehler (`TransferPrecheck`, `TopLevel`, `TransferProgress`, `Measure`, `RecordDeleteMany` fehlen) – `reports/T-0810/kern-rot-vorher.txt`; App 36 Fehler (`CodeTreeSelection`, `CodeTreeClick`, `CodeTreeBusy`, `CodeTreeProgressText`, `CodeTreeDragData`, `CodeTreeCopyPace`, `CodeTreeProgressDelay` fehlen) – `reports/T-0810/app-rot-vorher.txt`.

## Was ist jetzt
### Punkt 1 – Mehrfachauswahl
- **Strg+Klick** schaltet einen Eintrag dazu/weg (öffnet nichts, klappt nichts auf), **Umschalt+Klick** wählt den Bereich vom Anker (zuletzt angeklickt) bis hier, **Strg+A** im Baum markiert alles Sichtbare, **Esc** hebt die Mehrfachauswahl auf. Klick ohne Taste = wie bisher (nur dieser, Datei öffnen, Ordner auf-/zuklappen).
- **Markierung Dunkel-Gold:** Rahmen `#F5B83D`, Hintergrund `#3A2F12`; wird ohne Neuaufbau des Baums gesetzt (ein offenes Rechtsklick-Menü bleibt offen). Im Bild geprüft: `reports/T-0810/render-mehrfach.png` (eine goldene Hauptaktion bleibt „Ausführen“).
- **Wirkt auf alle Markierten:** Ziehen (verschieben), Strg-Ziehen (kopieren), Löschen (Entf, Papierkorb), „Verschieben nach …“, „Kopieren nach …“, „Pfad kopieren“ / „Relativen Pfad kopieren“ (je Zeile ein Pfad). Die Menü-Einträge zeigen die Anzahl („Löschen (3)“); „Umbenennen“ (F2) ist bei mehreren gesperrt.
- **Eltern + Kind nur einmal:** `CodeTreeOps.TopLevel` – ist ein Ordner markiert, fallen Einträge darin weg (sie gehen mit dem Ordner mit).
- **Vorprüfung:** `CodeTreeOps.TransferPrecheck` prüft alle Einträge vor der ersten Änderung (im Projekt, vorhanden, keine Verknüpfung beim Kopieren, nicht in sich selbst, gültiger Name). Geht einer nicht, ändert sich nichts; die Meldung nennt den Eintrag („„src“: … Deshalb wurde nichts verschoben oder kopiert.“). Einzelne Einträge: Meldung wie bisher.
- **Kollision bei mehreren:** zusätzlich Kästchen **„Für alle übernehmen“** – „Ersetzen“ bzw. „Beide behalten“ gilt dann für alle weiteren gleichnamigen Einträge dieses Ablegens.
- **Ein Rückgängig-Schritt:** Ablegen mehrerer = ein Schritt („Verschieben von 3 Elementen nach „ziel““, wie seit T-0809); Löschen mehrerer neu ein Schritt („Löschen von 3 Einträgen“, `CodeTreeUndo.RecordDeleteMany`), Strg+Z holt alle aus dem Papierkorb.
- **Fehler mitten drin:** Schon Erledigtes bleibt ein Rückgängig-Schritt, die Meldung sagt es ehrlich: „Bei „b.txt“ ging es nicht weiter: Die Datei ist gerade in einem anderen Programm geöffnet … Was tun: … Schon erledigt: „a.txt“ kopiert nach „src“. Rückgängig: Strg+Z.“ Die halbe Kopie des fehlerhaften Eintrags wird entfernt (eigener Zwischenname wie T-0809). Beim Löschen: „Schon erledigt: 2 von 5 Einträgen liegen im Papierkorb – Strg+Z holt sie zurück; die übrigen sind unverändert.“ Fehlt für einen Eintrag der Papierkorb, fragt Trendo vorher für alle („Ja, endgültig löschen“).
- **Rechtsklick-Regel:** Rechtsklick auf einen markierten Eintrag lässt die Auswahl stehen; auf einen nicht markierten (oder die leere Fläche) setzt sie auf ihn.
- **Schutz aus T-0809 bleibt je Eintrag:** Jeder Eintrag läuft weiter einzeln durch `CodeTreeOps.Transfer` (RealPath/Junction-Schutz, Zwischenname `.trendo-kopie-…` mit Rückbau, nie Fremdes löschen, `TempNext` wirft, `CtWriteGuard`, `CtQueueClose`).

### Punkt 2 – Ziehen in den Explorer / auf den Desktop
- Beim Ziehen gibt der Baum zusätzlich zur Baum-Kennung die **Dateien und Ordner** als Speicher-Elemente mit (`DataTransferItem.CreateFile`; unter Windows wird daraus das Dateiformat des Explorers) – bei Mehrfachauswahl alle (Eltern + Kind nur einmal).
- Dazu **„Preferred DropEffect“ = Kopieren** (Windows-Format), damit der Explorer kopiert statt zu verschieben. Trendo selbst löscht dabei nie die Quelle.
- Nach dem Ziehen: Wurde nicht im Baum abgelegt, meldet der Baum „… in ein anderes Programm kopiert – das Original bleibt im Projekt.“ Hat das andere Programm doch verschoben (z. B. Explorer mit Umschalt-Taste) und die Quelle fehlt: „Das andere Programm hat … verschoben, nicht kopiert – Trendo hat nichts gelöscht. Was tun: dort Strg+Z drücken …“. Kann die Plattform nicht ziehen (Ausnahme beim Start), sagt der Baum es mit „Was tun: „Pfad kopieren“ …“.
- Die Speicher-Elemente kommen über `StorageProvider.TryGetFile/FolderFromPathAsync`; nur wenn das nicht sofort liefert (z. B. Testfenster), über Avalonias eigene Datei-Klassen (`BclStorageFile`/`BclStorageFolder`).

### Punkt 3 – Fortschritt und Abbrechen
- Kopieren und Verschieben (auch mehrere, auch Ablegen von außen, auch „Verschieben/Kopieren nach …“) laufen jetzt **im Hintergrund** (`Task.Run`), ausgewertet wird im Bedienfaden. Erst wird der Umfang gemessen (`CodeTreeOps.Measure`: Einträge, Bytes, ohne Verknüpfungen), dann jeder Eintrag übertragen.
- **Schwelle 0,5 s** (`CodeTreeProgressDelay`): Bis dahin wartet der Baum kurz auf das Ergebnis – kleine Aktionen laufen ohne Fortschrittsfenster durch (kein Flackern; im Test geprüft). Danach erscheint über dem Baum der **Fortschritt**: „Kopiere 13 von 41 Einträgen · 3,7 MB von 11,4 MB“, „Gerade: messung-013.csv“, Balken in Dunkel-Gold und **„Abbrechen“** (`reports/T-0810/render-fortschritt.png`). Während er läuft, bleibt die Oberfläche bedienbar; eine zweite Baum-Aktion wird verständlich abgewiesen („Gerade wird noch kopiert. Was tun: warten … – oder „Abbrechen“ drücken.“).
- **Kopieren:** Dateien ab 4 MB werden in Stücken kopiert (Bytes-Fortschritt, Abbrechen mitten in der Datei; Änderungszeit und Merkmale wie beim System-Kopieren), kleinere wie bisher mit `File.Copy`. **Abbrechen** entfernt die halbe Kopie des aktuellen Eintrags (nur den eigenen Zwischennamen, auch mit schreibgeschützten Dateien darin); wurde dafür etwas ersetzt, liegt das Ersetzte wieder an seinem Platz.
- **Verschieben – Entscheidung:** Abbrechen hört **nach dem aktuellen Eintrag** auf; schon Verschobenes **bleibt verschoben und wird ehrlich gemeldet** („Abgebrochen. Schon erledigt: 2 von 5 verschoben – Strg+Z nimmt sie zurück. 3 Einträge blieben unverändert.“) und ist **ein** Rückgängig-Schritt. Begründung: Verschieben im Projekt ist je Eintrag ein Umbenennen (nie halb, kein halber Zustand); ein automatisches Zurückschieben könnte selbst scheitern und wäre schwerer zu verstehen; Strg+Z nimmt es auf Wunsch zurück. Für Kopien gilt dasselbe für schon fertig Kopiertes (wie im Explorer).
- **Grenze 200 000:** auf **500 000** Einträge angehoben (`CodeTreeOps.PlanMaxDefault`), weil das Kopieren jetzt im Hintergrund mit Fortschritt und Abbrechen läuft. Höher nicht: der Plan liegt vollständig im Speicher (rund 200 Bytes je Eintrag, bei 500 000 etwa 100 MB) und muss vor der ersten Änderung fertig sein (Kinderprofil-Prüfung, Gegenprüfung S1 aus T-0809). Darüber bleibt der Hinweis „im Programm „Dateien“ kopieren“.

### Punkt 4 – Claude
- **„Abbrechen“** des Fortschritts steht als `*-tree-progress-cancel` in `ClaudeActions.PlattenKnoepfe` („das laufende Kopieren oder Verschieben im Projekt abbrechen (die halbe Kopie wird entfernt, schon Erledigtes bleibt)“) – Claude nur mit Zustimmung. Wächter `T0808PlattenWaechter` grün.
- Mehrfach-Aktionen laufen über die bestehenden, zustimmungspflichtigen Namen (`*-tree-delete`, `*-tree-name-ok`, `*-tree-conflict-replace|both`, `*-tree-undo|redo`).
- **Für Claude bedienbare Mehrfachauswahl:** Kontextmenü „Mehrere markieren …“ (`*-tree-select`) öffnet das Namensfeld („main.py, src/hilfe.py“), bestätigt mit **„Markieren“ (`*-tree-select-ok`)** – eigener Name, weil Markieren nichts auf der Platte ändert (keine Zustimmung nötig); dazu „Alle markieren“ (`*-tree-select-all`, Strg+A). Unbekannte Namen, ganze Pfade, Projektordner: Meldung mit „Was tun“.

### Punkt 5 – Stile
- Windows/GNOME: Strg+Klick, Strg+A; **Mac-Stil: ⌘-Klick, ⌘A** (Strg geht dort auch, wie im Programm „Dateien“ auf Nicht-Mac-Hardware). Im Windows-Stil schaltet die Windows-Taste (⌘) nicht um (Test). Dunkel-Gold, Deutsch, Alltagswörter; Einzelbedienung (Klick, Rechtsklick, F2, Entf, Strg+Z/Y, Ziehen eines Eintrags) unverändert – alle T-0806/T-0809-Tests grün.

## Tests (je Punkt vorher rot)
- **Kern** `tests/Trendo.Core.Tests/T0810CodeTreeMehrfachTests.cs` (Klasse `T0810CodeTreeMehrfach`, 10 Tests, echte Dateien im Temp-Ordner; vorher nicht übersetzbar):
  - P1: `Eltern_und_Kind_nur_einmal`, `Mehrfach_verschieben_ein_Schritt` (Undo/Redo), `Vorpruefung_aendert_nichts`, **`Junction_bei_Mehrfach`** (echte Junction per `mklink /J`: in der Auswahl beim Kopieren, als Ziel, Eintrag über die Junction – fremder Ordner unberührt), `Fehler_mitten_drin` (gesperrte Datei, Teilkopie entfernt, Erledigtes per Undo zurück), `Mehrfach_loeschen_ein_Schritt`, **`Echter_Papierkorb_mehrfach`** (echter Windows-Papierkorb, zwei Dateien, ein Schritt, zurückgeholt).
  - P3: `Fortschritt_zaehlt` (Einträge/Bytes inkl. 4-MB+-Datei in Stücken, Inhalt und Änderungszeit gleich), `Abbrechen_ohne_Reste` (Ordner mitten drin, große Datei, vorher abgebrochen), `Abbrechen_nach_Ersetzen` (Ersetztes wieder da).
- **App** `tests/Trendo.App.Tests/T0810DateibaumStufe2UiTests.cs` (Klasse `T0810DateibaumStufe2_Ui`, 9 Tests, Headless-Fenster, echte Maus-/Tasten-/Ablege-Ereignisse; vorher nicht übersetzbar):
  - `Ctrl_shift_click_and_select_all` (Strg/Umschalt-Klick, Strg+A, Gold, Menü), `Right_click_selection_rule` (+ Pfade kopieren), `Drag_many_and_out_data` (Inhalt beim Ziehen: Pfade, Eltern+Kind einmal, Dateien für den Explorer, Vorgabe Kopieren; Ablegen = ein Schritt, Strg+Z), `Progress_and_cancel_copy` (klein ohne Fortschritt; Ordner aus dem Explorer: Fortschritt sichtbar, Zählung, zweite Aktion abgewiesen, Abbrechen ohne Reste), `Cancel_move_honest`, `Conflict_for_all`, `Error_midway_and_delete_many`, `Claude_multi_needs_consent` (MCP-Brücke: Markieren ohne, Löschen und Abbrechen nur mit Zustimmung), `Mac_cmd_click`.
  - Dreimal hintereinander gelaufen: 9/9 jeweils (keine Wackler).

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release`: 0 Fehler (Warnungen alt, keine in den geänderten Dateien).
- Rot vorher: `reports/T-0810/kern-rot-vorher.txt`, `reports/T-0810/app-rot-vorher.txt` (eigener Arbeitsbaum auf 1dcc036ed, nur die neuen Testdateien dazu).
- Kern gezielt (T0810, T0809, T0808, T0806, T0777 inkl. `T0777StilleTests`, NoFixedUser, FileBrowser, FileUndo, CodeProject): **61 gesamt, 61 bestanden** – `reports/T-0810/kern-gezielt-rohlog.txt`.
- App gezielt, 18 Klassen (T0810, T0809, T0806, T0808, CodeAiKi, CodeEditor, KreativStudios4, RechteKernFix4/5/12/13, T0681, T0688, T0708, T0728, T0762, T0805, ClaudeEchtlauf): **Total 112, Failed 0, Skipped 7** (nur Echtläufe mit Variable: 5 × T-0775 ECHT, T-0723, T-0762 PC-Lauf) – `reports/T-0810/app-gezielt-rohlog.txt`.
- Nach der letzten Testergänzung (Esc hebt die Mehrfachauswahl auf) erneut `T0810DateibaumStufe2_Ui` + `T0809DateibaumZiehen_Ui` + `T0806Kontextmenue_Ui`: **Total 32, Failed 0** – `reports/T-0810/app-T0810-T0809-T0806-nachlauf.txt`.
- Bilder: `reports/T-0810/render-mehrfach.png`, `reports/T-0810/render-fortschritt.png` (`TRENDO_CODETREE_DEMO=mehrfach|fortschritt`, Seite `code`, eigener `TRENDO_RENDER_ROOT`), angesehen.
- Belege mit `SHA256.txt`, Benutzername durch `<user>` ersetzt. Kein Volltest (macht die Hauptsitzung).

## Abnahmekriterien (für dieses Paket)
1. Leere Vorlage → Ergebnis: nicht Teil des Pakets – NICHT GETESTET.
2. Fremddatei importieren/exportieren: **TEILWEISE** – Ordner aus dem Explorer ablegen (kopieren, mit Fortschritt) im Test; Ziehen aus dem Baum in den Explorer liefert die richtigen Dateien (Inhalt geprüft), das Ablegen im echten Explorer selbst ist NICHT GETESTET (siehe unten).
3. Absturz ≤ 30 s: nicht Teil des Pakets – NICHT GETESTET. Baum-Aktionen wirken sofort auf der Platte; bei hartem Absturz mitten im Kopieren kann ein versteckter Zwischenordner „.trendo-kopie-…“ liegen bleiben (wie T-0809).
4. KI im offenen Dokument, rückgängig: **TEILWEISE** – Claude markiert mehrere, löscht/verschiebt sie und bricht ab, immer mit Zustimmung, rückgängig machbar; Claude nachgebildet (Brücke), kein Abo-Echtlauf.
5. Klick bis Datei: **VOLLWERTIG** für den Baum – vom Maus-/Tastenereignis bis zur echten Datei im Testordner; echter Windows-Papierkorb und echte Junction im Kerntest.
6. Einfach/Profi, Kürzel, Rechtsklick, Ziehen: **VOLLWERTIG** für den Dateibaum – Strg/⌘/Umschalt-Klick, Strg+A, Esc, Rechtsklick-Regel, Ziehen mehrerer; Bedienstufen unverändert (Baum in allen Stufen gleich).

## Nicht geprüft / ehrlich ersetzt
- **Echtes Ziehen in den Windows-Explorer / auf den Desktop:** NICHT GETESTET. Geprüft ist der Inhalt, den der Baum beim Ziehen mitgibt (Dateien mit den richtigen Pfaden, „Preferred DropEffect“ = Kopieren). Ob der Explorer die Vorgabe „Kopieren“ in jedem Fall beachtet, ist nicht von Hand auf dem Desktop nachgeprüft; hält jemand Umschalt gedrückt, verschiebt der Explorer selbst – Trendo meldet das ehrlich, kann es aber nicht verhindern. Linux/macOS: nicht geprüft; Avalonia gibt dort die Dateien als Speicher-Elemente weiter, ob das Ziel sie annimmt, hängt vom Dateimanager ab.
- **Dauer großer Kopien im Test:** Mit der Bremse `CodeTreeCopyPace` (hält vor jeder Datei an) – kopiert wird echt, nur langsamer. Die Schwelle ist im Test kleiner gestellt (`CodeTreeProgressDelay`). Ein Ordner mit Hunderttausenden Einträgen ist nicht gemessen; die Anhebung auf 500 000 ist begründet, nicht ausprobiert.
- **Papierkorb im UI-Test:** Testordner „.Papierkorb“; echter Windows-Papierkorb nur im Kerntest.
- **Claude:** MCP-Brücke mit nachgebildeter Zustimmung; Plan-Weg nutzt dieselbe Regel (`Risky`/`DiskEffect`), hier nicht eigens geprüft; kein Abo-Echtlauf.
- **Mac/GNOME:** nur als Bedienstil unter Windows.
- Bis zur Schwelle (0,5 s) wartet der Bedienfaden kurz auf das Ergebnis (bewusst, damit kleine Aktionen ohne Fenster durchlaufen); danach läuft alles ohne Anhalten.

## Grenzen / offene Punkte
- Mehrfach-Löschen auf einem Laufwerk ohne Papierkorb: Wurde ein Eintrag endgültig gelöscht, lässt sich der ganze Schritt nicht rückgängig machen (Meldung sagt es); die anderen liegen dann im Papierkorb und müssen dort zurückgeholt werden.
- Kein Auswahlrahmen mit der Maus (Aufziehen) im Baum; keine Mehrfachauswahl mit Umschalt+Pfeiltasten.
- Abbrechen beim Verschieben wirkt zwischen Einträgen (ein Verschieben im Projekt ist ein Umbenennen und dauert nicht lange).
- Beim Ziehen nach außen wird das Ziel-Programm nicht erkannt; die Meldung danach stützt sich auf das Ergebnis des Ziehens.

## Geänderte Dateien
- neu: `src/Trendo.Core/CodeTreeMehrfach.cs`, `src/Trendo.App/MainWindow.CodeTreeMehrfach.cs`, `tests/Trendo.Core.Tests/T0810CodeTreeMehrfachTests.cs`, `tests/Trendo.App.Tests/T0810DateibaumStufe2UiTests.cs`, `reports/T-0810/*`, `tasks/T-0810-dateibaum-stufe2.md`, `tasks/T-0810-dateibaum-stufe2.bericht.md`
- geändert: `src/Trendo.Core/CodeTreeZiehen.cs`, `src/Trendo.Core/W2/ClaudePlatte.cs` (1 Eintrag), `src/Trendo.App/MainWindow.CodeTreeZiehen.cs`, `src/Trendo.App/MainWindow.Kontextmenues.cs`, `src/Trendo.App/MainWindow.CodeEditor.cs` (1 Zeile), `src/Trendo.App/MainWindow.KreativStudios4.cs` (1 Zeile), `tools/Trendo.Render/Program.cs`, `.gitattributes` (1 Zeile)

## Vorschlag für `neuerungen/0.9.128.md`
- Code-Editor und Code mit KI: Im Dateibaum mehrere Dateien und Ordner markieren – Strg+Klick (Mac ⌘-Klick) für einzelne, Umschalt+Klick für einen Bereich, Strg+A für alle. Markiertes leuchtet golden.
- Ziehen, Strg-Ziehen, Löschen, „Verschieben nach …“, „Kopieren nach …“ und „Pfad kopieren“ wirken auf alle markierten Einträge. Ist ein Ordner und etwas darin markiert, nimmt Trendo nur den Ordner. Strg+Z nimmt alles in einem Schritt zurück.
- Gibt es beim Ablegen mehrere gleiche Namen, reicht eine Antwort: „Für alle übernehmen“ anhaken, dann „Ersetzen“ oder „Beide behalten“.
- Dateien aus dem Baum direkt in den Explorer oder auf den Desktop ziehen – dort wird kopiert, das Original bleibt im Projekt.
- Große Ordner kopiert Trendo jetzt im Hintergrund: Ein Balken zeigt, wie viele Einträge und wie viel schon kopiert ist und welche Datei gerade dran ist. „Abbrechen“ hinterlässt keine halbe Kopie. Ordner bis 500 000 Einträge.
- Claude kann über „Mehrere markieren …“ mehrere Einträge auswählen; Löschen, Verschieben und Abbrechen macht Claude nur, wenn du zustimmst – und die Frage nennt, wie viele Einträge es sind und welche.
- „Ja, endgültig löschen“ (auf Laufwerken ohne Papierkorb) löscht genau das, was in der Frage steht – sonst nichts.
- Öffnest du während des Kopierens ein anderes Projekt oder schließt Trendo, wird der Auftrag sauber abgebrochen; es bleibt keine halbe Kopie liegen, und Trendo sagt, in welchem Projekt abgebrochen wurde. (Trendo wartet dafür höchstens 15 Sekunden.)
- Eine Datei, die gerade verschoben, kopiert oder ersetzt wird, lässt sich erst danach speichern; „Alles speichern“ speichert die übrigen und nennt die gesperrte. Ändert man eine Datei, die dabei ersetzt wird, sichert Trendo die Änderungen sofort als neue Datei unter einem freien Namen (z. B. „a (2).txt“) – nie wird dabei etwas überschrieben.
- **Ehrlich:** Bricht man ein Verschieben ab, bleibt das schon Verschobene am neuen Platz – Trendo sagt, wie viele es sind, und Strg+Z holt sie zurück. Geht mitten drin etwas schief (z. B. eine Datei ist in einem anderen Programm offen), steht in der Meldung, was schon erledigt ist. Ob der Explorer beim Hineinziehen wirklich kopiert, entscheidet am Ende der Explorer (mit Umschalt verschiebt er) – Trendo löscht nie selbst und sagt es, wenn das andere Programm verschoben hat. Geprüft im Testfenster ohne Bildschirm; das echte Ziehen in den Explorer ist nicht von Hand nachgeprüft. Kein Aufziehen eines Auswahlrahmens im Baum.

## Korrektur 1 (Gegenprüfung „Nachbessern“, Stand 90aec4de6)
| Befund | Was war (Beleg) | Was ist jetzt | Test (vorher rot → jetzt grün) |
|---|---|---|---|
| **S1** „Ja, endgültig löschen“ löschte Unbestätigtes | `AskMany` blieb nach „Abbrechen“ bzw. nach „Verschieben nach …“ stehen; die Einzel-Frage nannte nur „main.py“, „Ja“ löschte a.txt und b.txt endgültig (`reports/T-0810/korrektur1-app-rot-vorher.txt`: S1-B „2 Einträge gelöscht, davon 2 endgültig“) | `CodeTreeState.Ask` ist eine Eigenschaft: jedes Setzen/Leeren der Rückfrage verwirft `AskMany` und die Löschliste. Die Endgültig-Frage hält ihre eigene unveränderliche Liste (`NukeSet`), der Knopf „Ja“ nimmt genau die Liste, die beim Anzeigen dastand; passt sie nicht mehr zur offenen Frage, wird nichts gelöscht („Diese Frage ist nicht mehr aktuell …“). Die Frage für mehrere nennt alle Namen | App `S1_A_cancelled_question_does_not_leak`, `S1_B_move_question_does_not_leak` (echte Dateien, kein Papierkorb über `RecycleBinCheck`) |
| **M1** Zustimmung zu ungenau | Karte „eine Datei im Projekt löschen“ bei 2 markierten; „Ersetzen“ mit „Für alle“ ersetzte alle nach einer Zustimmung ohne Hinweis | `CodeTreeConsentText`: „2 Einträge im Projekt löschen („a.txt“, „b.txt“)“, „Verschieben/Kopieren nach …“ mit Anzahl und Namen, „Ersetzen“/„Beide behalten“ mit „Für alle übernehmen“ nennt alle gleichnamigen („3 gleichnamige Einträge … ersetzen (…) – die alten kommen in den Papierkorb“). Gilt für MCP-Brücke und Plan-Karte | App `M1_consent_names_amount` (rot: „eine Datei im Projekt löschen (Knopf „Löschen (2)“…“) |
| **H1** Projektwechsel/Schließen während eines Auftrags | Auftrag lief weiter, Meldungen landeten im neuen Projekt, beim Schließen konnte „.trendo-kopie-…“ liegen bleiben | `CtAbandonJobs`: beim Öffnen eines anderen Projekts (Code-Editor, Code mit KI) und beim Schließen des Fensters wird der Auftrag abgebrochen, der Rückbau im Hintergrund abgewartet (höchstens 15 s), Erledigtes als Rückgängig-Schritt im alten Projekt gemerkt; Meldung nennt das alte Projekt („Das Kopieren im Projekt „projekt“ wurde abgebrochen, weil ein anderes Projekt geöffnet wurde …“). Die spätere Fortsetzung des alten Auftrags ändert am neuen Projekt nichts | App `H1_switch_and_close_cancel_job` |
| **H2** Ausnahmen nach der Fehlerbehandlung still verloren | `_ = CtQueueRunAsync(…)` | `CtQueueGuard`: fängt sie, beendet den Auftrag, zeigt „Beim Abschließen ist etwas schiefgegangen (…). Was tun: …“ und protokolliert `code.tree.fehler` | App `H2_error_after_finish_is_shown` (Testsonde `CodeTreeFinishProbe`) |
| **H3** Speichern während des Verschiebens | Speichern hätte die Datei am alten Platz neu angelegt | Code-Editor und Code mit KI speichern nicht in eine Datei, die gerade verschoben/kopiert wird („… wird gerade verschoben – Speichern geht erst danach. Was tun: …“); danach verschiebt der Auftrag sie wegen ungespeicherter Änderungen nicht mehr (Prüfung vor jedem Eintrag), nichts geht verloren | App `H3_save_blocked_while_moving` |
| **H4** Ziehen zwischen zwei Trendo-Bäumen | Quell-Baum meldete „anderes Programm hat verschoben“ (Merker je Baum) | Merker gilt für das ganze Fenster (`_ctDropSeen`) | App `H4_drop_in_other_tree_is_not_other_program` (Ergebnis des Ziehens über `CodeTreeAfterDrag` nachgestellt) |
| **H5** Stück-Kopie ohne Datenströme | große Dateien (ab 4 MB) verloren z. B. den „aus dem Internet“-Vermerk (`korrektur1-kern-rot-vorher.txt`: Zone.Identifier fehlt) | unter Windows `CopyFileEx` (wie `File.Copy`: Merkmale, Zeiten, weitere Datenströme) mit Fortschritt in Bytes und Abbrechen mitten in der Datei; andere Systeme weiter Stück-Kopie | Kern `Grosse_Datei_behaelt_Datenstrom` |
| **M2** Ziehen nach außen erlaubt „Verschieben“ | – | **nicht geändert (Grenze):** Das Ziehen im Baum selbst braucht „Verschieben“; die erlaubten Wirkungen stehen beim Start fest, das Ziel ist dann noch unbekannt. Es bleibt die Vorgabe „Kopieren“ für den Explorer und die ehrliche Meldung, falls das andere Programm verschoben hat | – |

**Läufe Korrektur 1:**
- Rot auf 90aec4de6 (eigener Arbeitsbaum): S1-A, S1-B, M1 3/3 rot (`korrektur1-app-rot-vorher.txt`; S1-A scheitert dort schon an der Namensprüfung der Frage, S1-B zeigt den Datenverlust); H1–H4 nicht übersetzbar (`korrektur1-app-rot-vorher-build.txt`); Kern H5 rot (`korrektur1-kern-rot-vorher.txt`).
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern gezielt (T0810, T0809, T0808, T0806, T0777 inkl. StilleTests, NoFixedUser, FileBrowser, FileUndo, CodeProject): **62/62** – `korrektur1-kern-gezielt-rohlog.txt`.
- App gezielt (T0810Korrektur1, T0810, T0809, T0806, T0808, CodeAiKi, CodeEditor, KreativStudios4, ClaudeBridge, ClaudeOperate): **Total 69, Failed 0, Skipped 1** (T-0723 Echtlauf) – `korrektur1-app-gezielt-rohlog.txt`; Plan-Weg (T0800/T0802 ClaudePlan, T0788ClaudeSchutz): **Total 19, Failed 0** – `korrektur1-app-plan-rohlog.txt`. `T0810Korrektur1_Ui` zweimal hintereinander 7/7.
- Geändert zusätzlich: `src/Trendo.App/MainWindow.ClaudeBridge.cs`, `src/Trendo.App/MainWindow.ClaudeOperate.cs`, `src/Trendo.App/MainWindow.axaml.cs` (je 1 Zeile); neu `tests/Trendo.App.Tests/T0810Korrektur1UiTests.cs`.
- Nicht geprüft: Abbrechen mitten in einer großen Datei über `CopyFileEx` (zu schnell für einen sicheren Test; Abbrechen vor der Datei ist geprüft); Schließen mit einem Auftrag, dessen Rückbau länger als 15 s braucht.

## Korrektur 2 (Prüfrunde 2 „Nachbessern“, Stand c7328c977)
| Befund | Was war (Beleg) | Was ist jetzt | Test (vorher rot → jetzt grün) |
|---|---|---|---|
| **M1-Rest** Zustimmung zu „Ja, endgültig löschen“ | Karte „eine Datei im Projekt löschen (Knopf „Ja, endgültig …“)“ bei 3 Einträgen (`korrektur2-app-rot-vorher.txt`) | `CodeTreeConsentText` kennt `*-tree-nuke-yes`: nennt die Liste der angezeigten Frage („3 Einträge im Projekt endgültig löschen („a.txt“, „b.txt“, „main.py“) – ohne Papierkorb, das lässt sich nicht rückgängig machen“) | `Nuke_consent_names_all` (Claude markiert 3, Löschen, „Ja, endgültig“ ohne Zustimmung → nichts gelöscht) |
| **H6** veraltete Endgültig-Frage schloss andere Frage | veralteter „Ja“-Knopf setzte eine offene Kollisionsfrage auf null | Zweig „nicht mehr aktuell“ schließt nur eine Endgültig-Frage, sonst bleibt alles | `Stale_nuke_keeps_other_question` |
| **H7** nach „Alle markieren“ war „Löschen“ für Claude gesperrt | „Dieses Element ist gerade gesperrt …“ (Menü-Sperren nicht aufgefrischt) | jede Auswahländerung frischt das Rechtsklick-Menü auf (`CtRefreshLook` → `CmdMenuRefresh`) | `Select_all_then_delete_both_trees` (Code-Editor und Code mit KI, mit Zustimmung) |
| **H9** Speichern | Ziel beim Ersetzen nicht gesperrt; „Alles speichern“ brach beim ersten gesperrten ab | `CtBusyWith` deckt auch das Ziel (Zielordner + Name) ab; „Alles speichern“ speichert die übrigen und nennt die gesperrte. Dazu (bei der Prüfung gefunden): Wird eine Datei ersetzt, an der man während des Auftrags Änderungen gemacht hat, wurde ihr Reiter samt Änderungen geschlossen – jetzt bleibt sie unter neuem Namen („a (2).txt“) offen (Code-Editor) bzw. wird unter neuem Namen gesichert (Code mit KI, `FileMode.CreateNew`, nie überschreiben) | `Save_blocks_replace_target_and_saves_rest` (Code-Editor; der Weg in „Code mit KI“ ist nicht eigens getestet) |
| **H1** CTS-Freigabe | `CtJobEnd` gab das Abbrechen-Signal frei, während der Hintergrund noch lief | Freigabe erst nach Ende des Hintergrund-Teils (`ContinueWith`) | durch `H1_switch_and_close_cancel_job` mit abgedeckt (kein eigener Test) |
| **H8** | – | **Grenze, nicht geändert** (wie von der Prüfung vorgesehen) | – |

**Grenze:** Beim Projektwechsel und beim Schließen wartet Trendo höchstens 15 s auf den Rückbau eines laufenden Auftrags; braucht er länger, kann ein versteckter Zwischenordner „.trendo-kopie-…“ liegen bleiben (steht auch im Neuerungstext).

**Läufe Korrektur 2:**
- Rot auf c7328c977: `T0810Korrektur2_Ui` 4/4 rot – `korrektur2-app-rot-vorher.txt`.
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern gezielt: **62/62** – `korrektur2-kern-gezielt-rohlog.txt`.
- App gezielt (T0810Korrektur2, T0810Korrektur1, T0810, T0809, T0806, T0808, CodeAiKi, CodeEditor, KreativStudios4, ClaudeBridge, ClaudeOperate, T0800/T0802 ClaudePlan, T0788ClaudeSchutz): **Total 92, Failed 0, Skipped 1** (T-0723 Echtlauf, nur mit Variable) – `korrektur2-app-gezielt-rohlog.txt`.

## Korrektur 3 (Prüfrunde 3 „Nachbessern“, Stand e40d7a4e8)
| Befund | Was war (Beleg) | Was ist jetzt | Test (vorher rot → jetzt grün) |
|---|---|---|---|
| **S** Rettungsweg im Code-Editor überschrieb Fremdes | `CeMoved` benannte nur den Reiter um („a (2).txt“), die Datei entstand nicht; „Beide behalten“ legte danach „a (2).txt“ („DRITT“) an, Speichern im Reiter überschrieb es still (`korrektur3-app-rot-vorher.txt`: „Rettung nicht auf der Platte“) | Kern `CodeTreeOps.RescueText`: schreibt die Änderungen **sofort** mit `FileMode.CreateNew` unter dem nächsten freien Namen („a (2).txt“, „a (3).txt“ …), ist ein Name im Wettlauf belegt, wird der nächste genommen – nie überschrieben; Kinderprofil-Prüfung (`UserFile`) je Name; Protokoll `code.tree.rescue`. Der Reiter gehört danach zu dieser Datei. **Zusätzlich:** ein geretteter Reiter merkt sich den Fingerabdruck nach jedem eigenen Schreiben; wurde die Datei inzwischen von außen angelegt oder geändert, speichert Trendo nicht („… überschreibt es nicht. Was tun: …“). Ließ sich nicht sichern (z. B. Kinderprofil): Reiter bleibt offen, Speichern legt nur neu an, nie über eine vorhandene Datei | `Rescue_on_disk_then_keep_both` (genau der Ablauf der Sonde: Ersetzen während der Änderung → „a (2).txt“ liegt sofort auf der Platte; „Beide behalten“ → „a (3).txt“ = „DRITT“; Speichern schreibt nur „a (2).txt“), `Rescue_name_taken_and_no_foreign_overwrite` (Name schon belegt → „a (3).txt“, „a (2).txt“ = „FREMD“ bleibt; von außen geänderte Rettung wird nicht überschrieben) |
| **H** Code mit KI | `CreateNew` warf im Wettlauf aus dem Rückruf; ohne Kinderprofil-Prüfung | derselbe Kern-Weg `RescueText` (nächster freier Name statt Ausnahme, `UserFile` je Name); nicht sicherbar → Dokument bleibt offen, die vorhandene Prüfung „auf der Platte geändert“ fragt vor jedem Überschreiben. Die Rettungsmeldung wird an die Abschlussmeldung des Auftrags angehängt (vorher überdeckt) | `Rescue_code_ai` (Name belegt → „a (3).txt“, „a (2).txt“ bleibt). Ehrlich: Auf dem alten Stand war hier nur die Meldung rot – die Dateien stimmten, weil der Name vorher schon belegt war; der echte Wettlauf zwischen Namenswahl und Anlegen ist nicht gezielt nachgestellt |

**Läufe Korrektur 3:**
- Rot auf e40d7a4e8: `T0810Korrektur3_Ui` 3/3 rot – `korrektur3-app-rot-vorher.txt`.
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern gezielt: **62/62** – `korrektur3-kern-gezielt-rohlog.txt`.
- App gezielt (T0810Korrektur3, T0810Korrektur2, T0810Korrektur1, T0810, T0809, T0806, T0808, CodeAiKi, CodeEditor, KreativStudios4, ClaudeBridge, ClaudeOperate): **Total 76, Failed 0, Skipped 1** (T-0723 Echtlauf, nur mit Variable) – `korrektur3-app-gezielt-rohlog.txt`.
- Geändert: `src/Trendo.Core/CodeTreeMehrfach.cs` (`RescueText`), `src/Trendo.App/MainWindow.CodeEditor.cs`, `src/Trendo.App/MainWindow.KreativStudios4.cs`, `src/Trendo.App/MainWindow.CodeTreeMehrfach.cs`, `src/Trendo.App/MainWindow.CodeTreeZiehen.cs` (je wenige Zeilen); neu `tests/Trendo.App.Tests/T0810Korrektur3UiTests.cs`.

## Status
Umgesetzt und gezielt getestet; Korrektur 1, 2 und 3 eingearbeitet; Branch gepusht, nicht gemergt.
