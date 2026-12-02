# Bericht T-0809: Dateibaum mit Ziehen, Ablegen und Rückgängig

**Branch:** `claude/T-0809-dateibaum-ziehen` (Basis main 0.9.126 = de844d30a), eigene Kopie in `%TEMP%\trendo-auftrag-T-0809`.
**Auftrag:** Dateibaum im Code-Editor und in „Code mit KI“ (seit T-0806 mit Kontextmenü) um Ziehen und Ablegen, Ablegen von außen und Rückgängig/Wiederholen erweitern; Claude nur mit Zustimmung (T-0808). Vorbild: Dateibaum in VS Code / JetBrains, eigene Umsetzung.

## Was war (Beleg)
- Kein Ziehen und Ablegen im Baum, kein Ablegen von außen, kein Rückgängig für Baum-Aktionen (T-0806 „Offene Punkte“). Rohbeleg auf altem Stand (`reports/T-0809/app-rot-vorher-verhalten.txt`, Hilfstest nur für den Beleg, nicht eingecheckt): Datei aus dem Explorer auf „src“ abgelegt → „Ablegen von außen hat nichts in den Ordner kopiert“; Umbenennen, dann Strg+Z im Baum → „hat das Umbenennen nicht zurückgenommen“.
- Neue Tests auf altem Stand nicht übersetzbar (`reports/T-0809/kern-rot-vorher.txt`: `CodeTreeOps.Moved`/`Outcome` fehlen; `reports/T-0809/app-rot-vorher.txt`: 13 Fehler, u. a. `CodeTreeDragStarted`, `CodeTreeDropMark`, `CodeTreeDragText`, `CodeTreeUndoLabel` fehlen).

## Was ist jetzt
### Punkt 1 – Ziehen und Ablegen im Baum
- Knoten mit der linken Maustaste greifen und ein paar Bildpunkte bewegen startet das Ziehen (wie im Programm „Dateien“). Ablegen auf einem Ordner = in diesen Ordner, auf einer Datei = in ihren Ordner, neben die Knoten = oberste Ebene des Projekts.
- Ohne Taste **verschieben**, mit **Strg kopieren** (Mac-Stil zusätzlich ⌥/⌘). Der Zeiger zeigt „+“ beim Kopieren (DragEffects).
- **Markierung** am Zielordner: Rahmen Dunkel-Gold `#F5B83D` mit Hintergrund `#2A2410`; verbotenes Ziel rot `#FCA5A5` mit Hinweis über dem Baum („… kann nicht in sich selbst oder in einen eigenen Unterordner abgelegt werden. Was tun: …“). Ablegen dort ändert nichts und zeigt den Hinweis als Meldung.
- **Kollision** („gibt es schon“): Rückfrage über dem Baum mit „Ersetzen“ (das Alte kommt in den Papierkorb), „Beide behalten“ (Tipp nennt „name (2)“) und „Abbrechen“. Mehrere Elemente: die Warteschlange hält an und läuft nach der Antwort weiter. Ohne Papierkorb wird nicht ersetzt („Beide behalten“ wählen). Kopie in denselben Ordner heißt gleich „name (2)“ (wie im Explorer).
- **Nur im Projekt:** Ziel wird über `CodeTreeOps.Inside` (T-0806) geprüft – kein `..`, kein absoluter Pfad, keine Junction/symbolische Verknüpfung auf dem Weg. Den Projektordner selbst kann man nicht ziehen.
- Ungespeicherte Änderungen in einer gezogenen bzw. zu ersetzenden Datei halten an („erst speichern …“). Offene Reiter bzw. die offene Datei folgen dem Verschieben.
- Nach dem Ablegen klappt der Zielordner auf (Ordner sind beim Öffnen eines Projekts zugeklappt).
- Kern: `CodeTreeOps.Transfer`, `DropProblem`, `FolderFromInput` in `src/Trendo.Core/CodeTreeZiehen.cs`; Kinderprofil-Prüfung (`UserFile`) für jedes Ziel, bei Ordnern für jede enthaltene Datei. Protokoll `code.tree.move` / `code.tree.copy`.

### Punkt 2 – Ablegen von außen
- Dateien und Ordner aus dem Windows-Explorer (Dateiformat „Datei“) bzw. aus dem Trendo-Programm „Dateien“ werden in den Zielordner **kopiert**, auch ohne Strg; das Original bleibt. Gleiche Kollisionsregel. Mehrere Dateien = ein Rückgängig-Schritt („2 Elemente kopiert nach „src““). Verknüpfungen von außen werden abgewiesen.

### Punkt 3 – Rückgängig/Wiederholen
- `CodeTreeUndo` (Kern): Neue Datei, Neuer Ordner, Umbenennen, Verschieben, Kopieren (auch mit Ersetzen), Löschen. Verlauf **je Projekt** (Code-Editor und Code mit KI teilen ihn bei gleichem Ordner), höchstens **50** Schritte, nur für die laufende Sitzung (wie im Explorer); neue Aktion leert „Wiederholen“.
- Löschen: zurück aus dem Trendo-Papierkorb bzw. **Windows-Papierkorb** (`FileBrowser.Restore`, räumt den `$I`-Vermerk mit auf). Endgültig Gelöschtes: ehrlich „zurückholen geht nicht“; die Rückfrage vor dem endgültigen Löschen sagt jetzt vorher „lässt sich nicht rückgängig machen“.
- Rückgängig von Ersetzen holt auch das Ersetzte aus dem Papierkorb zurück; Rückgängig einer Kopie legt die Kopie in den Papierkorb; eine neue, unveränderte (leere) Datei wird entfernt, ein neuer Ordner nur, wenn er leer ist.
- **Nicht blind:** Vor jedem Schritt Fingerabdruck (Größe, Änderungszeit, Anzahl) wie `FileUndo` – wurde etwas außerhalb geändert, verschoben oder liegt am alten Platz wieder etwas, passiert nichts; Meldung z. B. „„Verschieben von „hilfe.py“ nach „src/tools““ lässt sich nicht rückgängig machen: „hilfe.py“ wurde inzwischen verändert. Es wurde nichts geändert; der Schritt ist aus der Liste genommen. Was tun: …“.
- Müsste Rückgängig/Wiederholen endgültig löschen (kein Papierkorb), fragt Trendo erst („Ja, endgültig löschen“ / „Abbrechen“); der Schritt bleibt bis zur Antwort in der Liste.
- Bedienung: **Strg+Z / Strg+Y** (GNOME Strg+Umschalt+Z, Mac ⌘Z / ⇧⌘Z), nur wenn der Baum den Fokus hat – im Editor bleibt Strg+Z beim Dokument (im Test geprüft). Kontextmenü oben: „Rückgängig: Umbenennen von „main.py“ in „start.py““ (Mac „Widerrufen: …“) und „Wiederholen: …“, ausgegraut, wenn es nichts gibt. Protokoll `code.tree.undo` / `code.tree.redo`.

### Punkt 4 – Claude-Zustimmung
- `ClaudeActions.PlattenKnoepfe` neu: `*-tree-undo`, `*-tree-redo`, `*-tree-undo-nuke-yes`, `*-tree-conflict-replace`, `*-tree-conflict-both` (Wirkung in Alltagswörtern). `*-tree-name-ok` (bestätigt jetzt auch Verschieben/Kopieren) fragt seit T-0806 immer; Text jetzt „eine Datei im Projekt anlegen, umbenennen, verschieben oder kopieren“.
- **Benannter Weg für Claude** (Ziehen ist für Claude nicht bedienbar): Kontextmenü „Verschieben nach …“ (`*-tree-move`) und „Kopieren nach …“ (`*-tree-copy-to`) öffnen die Rückfrage mit Zielordner (z. B. „src/tools“, leer = oberste Ebene); bestätigt wird mit „Verschieben“/„Kopieren“ (`*-tree-name-ok`, zustimmungspflichtig). Die Rückfrage selbst und „Abbrechen“ brauchen keine Zustimmung (wie T-0808 S2: keine doppelte Rückfrage).
- Wächter `T0808PlattenWaechter` hat die neuen Einträge „undo“/„redo“ sofort als ungekennzeichnet gemeldet (rot, während der Umsetzung). Sie stehen jetzt in der Liste; in `Ausnahmen` des Wächters zwei begründete Zeilen wie bei „delete“ (T-0806): der Menüeintrag heißt dort „<präfix>-tree-undo/-redo“ und ist gekennzeichnet.
- Eigene Klicks und Tasten der Person: keine neue Rückfrage.

### Punkt 5 – Stile
- Windows, Mac, GNOME: gleiche Funktion (im Test je Stil: Ziehen verschiebt, Kopieren mit Strg bzw. ⌥, Rückgängig mit Strg+Z bzw. ⌘Z). Beschriftung „Rückgängig“ (Mac „Widerrufen“), Kürzel Strg+Y / ⇧⌘Z / Strg+Umschalt+Z. Dunkel-Gold, Deutsch; die Rückfrage-Knöpfe sind nicht gold (eine goldene Hauptaktion bleibt „Ausführen“), im Bild geprüft (`reports/T-0809/render-konflikt.png`, Render-Demo `TRENDO_CODETREE_DEMO=konflikt`). Bestehende Klicks (Öffnen, Aufklappen, Rechtsklick, F2, Entf) unverändert.

## Tests (je Punkt vorher rot)
- **Kern** `tests/Trendo.Core.Tests/T0809CodeTreeZiehenTests.cs` (Klasse `T0809CodeTreeZiehen`, 9 Tests, echte Dateien im Temp-Ordner; vorher nicht übersetzbar):
  - Punkt 1: `Verschieben_und_kopieren`, `Kollision`, `Kein_Ausbruch` (außerhalb, `..`, **echte Junction** per `mklink /J`, Ordner in sich selbst, Projekt selbst).
  - Punkt 2: `Von_aussen_kopieren` (auch Kinderprofil-Prüfung je Ziel).
  - Punkt 3: `Rueckgaengig_und_wiederholen`, `Aussen_geaendert_und_ehrlich`, `Verlauf_begrenzt`, **`Echter_Papierkorb_zurueckholen`** (echter Windows-Papierkorb: Löschen und Ersetzen, Rückgängig holt beides zurück, `$I` aufgeräumt).
  - Punkt 4: `Claude_Zustimmung`.
- **App** `tests/Trendo.App.Tests/T0809DateibaumZiehenUiTests.cs` (Klasse `T0809DateibaumZiehen_Ui`, 7 Tests, Headless-Fenster, echte Maus-, Tasten- und Ablege-Ereignisse; vorher nicht übersetzbar, Verhalten rot laut Hilfstest):
  - `Drag_move_copy_and_forbidden` (P1), `Conflict_choices` (P1 + Strg+Z), `Drop_from_explorer` (P2, Code-Editor und Code mit KI), `Undo_redo_menu_and_keys` (P3), `Undo_without_bin_asks_and_unsaved` (P3), `Claude_move_undo_need_consent` (P4, MCP-Brücke), `Styles_same_function` (P5).

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release`: 0 Fehler (die 16 Warnungen sind alt, keine in den geänderten Dateien).
- Rot vorher: Kern und App nicht übersetzbar (`kern-rot-vorher.txt`, `app-rot-vorher.txt`), Verhalten rot 2/2 (`app-rot-vorher-verhalten.txt`, Hilfstest auf main de844d30a in einem eigenen, wieder entfernten Arbeitsbaum).
- Kern `T0809CodeTreeZiehen`: **9/9 bestanden, 0 übersprungen** (der echte Windows-Papierkorb lief) – `reports/T-0809/kern-T0809-rohlog.txt`.
- Kern gezielt (T0809, T0808, T0806, T0777 inkl. `T0777StilleTests`, NoFixedUser, ClaudeExtras, TrendoMcp, CodeProject, FileUndo, FileBrowser, RechteKernFix): **339 gesamt, 339 bestanden**, 0 Fehler – `reports/T-0809/kern-gezielt-rohlog.txt`. Nach der letzten Änderung (Ordnerangabe mit „/“) erneut T0809/T0808/T0806/T0777: 37/37.
- App gezielt, 20 Klassen (T0809, T0806, T0808, CodeAiKi, CodeEditor, KreativStudios4, RechteKernFix4/5/12/13, T0681, T0688, T0708, T0728, T0762, T0805, OsStyles, AssistChain, T0710_MenuBar, ClaudeEchtlauf): **Total 125, Failed 0, Skipped 8** (nur Echtläufe mit Variable: 5 × T-0775 ECHT, T-0707, T-0723, T-0762 PC-Lauf), 151 s – `reports/T-0809/app-gezielt-rohlog.txt`. Nach der letzten Änderung `T0809DateibaumZiehen_Ui` + `T0806Kontextmenue_Ui`: **18/18** – `reports/T-0809/app-T0809-T0806-rohlog.txt`.
- Belege `reports/T-0809/` mit `SHA256.txt`, Benutzername durch `<user>` ersetzt. Kein Volltest (macht die Hauptsitzung).

## Abnahmekriterien (für dieses Paket)
1. Leere Vorlage → Ergebnis: nicht Teil des Pakets (NICHT GETESTET).
2. Fremddatei importieren/exportieren: **TEILWEISE** – Fremddateien aus dem Explorer lassen sich in das Projekt ablegen (kopieren); Export in ein Fremdprogramm ist nicht Teil des Pakets.
3. Absturz ≤ 30 s: nicht Teil des Pakets (NICHT GETESTET). Baum-Aktionen wirken sofort auf der Platte; der Rückgängig-Verlauf lebt nur in der Sitzung.
4. KI im offenen Dokument, rückgängig: **TEILWEISE** – Claude kann über benannte Einträge verschieben/kopieren und rückgängig machen, immer mit Zustimmung; Claude nachgebildet (Brücke), kein Abo-Echtlauf.
5. Klick bis Datei: **VOLLWERTIG** für den Baum – vom Mausereignis bis zur echten Datei im Testordner; Windows-Papierkorb echt im Kerntest.
6. Einfach/Profi, Kürzel, Rechtsklick, Ziehen: **VOLLWERTIG** für den Dateibaum – Ziehen und Ablegen, Strg+Z/Strg+Y, Kontextmenü; Bedienstufen unverändert (Baum in allen Stufen gleich).

## Nicht geprüft / ehrlich ersetzt
- **Echtes Ziehen des Betriebssystems:** Im Test beginnt das Ziehen mit echter Maus (Taste + Bewegung); den Ablauf zwischen Start und Ablegen macht beim echten Ziehen Windows (OLE). Headless liefern DragEnter/DragOver/Drop des Fensters denselben Inhalt. Nicht auf dem echten Desktop mit dem echten Explorer geprüft.
- **Papierkorb im UI-Test:** Testordner „.Papierkorb“; der echte Windows-Papierkorb nur im Kerntest.
- **Claude:** MCP-Brücke mit nachgebildeter Zustimmung; der Plan-Weg nutzt dieselbe Regel (`Risky`), ist hier nicht eigens geprüft; kein Abo-Echtlauf.
- **Mac/GNOME:** nur als Bedienstil unter Windows.
- Offene Ablage-Markierung nicht im Bild (Trendo.Render kann kein Ziehen zeigen); Farben über die Eigenschaften geprüft.

## Grenzen / offene Punkte
- Keine Mehrfachauswahl im Baum (je Ziehen ein Element; von außen mehrere). Kein automatisches Aufklappen eines zugeklappten Ordners beim Darüberhalten (VS Code tut das nach einer Pause); Ablegen auf den zugeklappten Ordner geht.
- Ziehen aus dem Baum hinaus (in den Explorer) gibt es nicht.
- Verlauf nur für die laufende Sitzung, nicht gespeichert.
- Projekte auf einem Laufwerk ohne Papierkorb: Ersetzen geht dort nicht („Beide behalten“), Rückgängig einer Kopie fragt vor dem endgültigen Löschen.

## Geänderte Dateien
- neu: `src/Trendo.Core/CodeTreeZiehen.cs`, `src/Trendo.App/MainWindow.CodeTreeZiehen.cs`, `tests/Trendo.Core.Tests/T0809CodeTreeZiehenTests.cs`, `tests/Trendo.App.Tests/T0809DateibaumZiehenUiTests.cs`, `reports/T-0809/*`, `tasks/T-0809-dateibaum-ziehen.md`, `tasks/T-0809-dateibaum-ziehen.bericht.md`
- geändert: `src/Trendo.Core/CodeTreeOps.cs` (nur `partial`), `src/Trendo.Core/W2/ClaudePlatte.cs`, `src/Trendo.App/MainWindow.Kontextmenues.cs`, `src/Trendo.App/MainWindow.CodeEditor.cs` (1 Zeile), `src/Trendo.App/MainWindow.KreativStudios4.cs` (1 Zeile), `tools/Trendo.Render/Program.cs`, `tests/Trendo.Core.Tests/T0808PlattenWaechterTests.cs` (2 begründete Ausnahmen), `.gitattributes` (Belege ohne Zeilenende-Umwandlung)

## Vorschlag für `neuerungen/0.9.127.md`
- Code-Editor und Code mit KI: Dateien und Ordner im Dateibaum mit der Maus auf einen Ordner ziehen = verschieben, mit gedrückter Strg-Taste = kopieren. Der Zielordner leuchtet golden; wo Ablegen nicht geht (z. B. ein Ordner in sich selbst), wird er rot und Trendo sagt, was du tun kannst.
- Dateien aus dem Explorer einfach in den Dateibaum ziehen – sie werden in den Ordner kopiert, das Original bleibt.
- Gibt es den Namen schon, fragt Trendo: Ersetzen (das Alte kommt in den Papierkorb), Beide behalten („name (2)“) oder Abbrechen. Nichts wird still überschrieben.
- Rückgängig und Wiederholen im Dateibaum: Strg+Z / Strg+Y (Mac ⌘Z / ⇧⌘Z) oder Rechtsklick „Rückgängig: …“ – für Neue Datei, Neuer Ordner, Umbenennen, Verschieben, Kopieren und Löschen (zurück aus dem Papierkorb).
- Neu im Rechtsklick: „Verschieben nach …“ und „Kopieren nach …“ – auch für Tastatur und Claude. Claude fragt vor jedem Verschieben, Kopieren, Ersetzen und Rückgängig.
- **Ehrlich:** Wurde eine Datei inzwischen außerhalb geändert, macht Trendo nichts rückgängig, sondern sagt es dir. Endgültig Gelöschtes (Laufwerk ohne Papierkorb) lässt sich nicht zurückholen. Der Verlauf gilt nur, solange Trendo offen ist. Mehrere Dateien im Baum auf einmal markieren und ziehen geht noch nicht; Ziehen aus dem Baum in den Explorer auch nicht. Geprüft im Testfenster ohne Bildschirm; das echte Ziehen mit Windows-Explorer auf dem Desktop ist nicht von Hand nachgeprüft.

## Status
Umgesetzt und gezielt getestet; Branch gepusht, nicht gemergt.
