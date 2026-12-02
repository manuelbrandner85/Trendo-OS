# Bericht T-0806: Rechtsklick im Brief und Kontextmenü im Dateibaum

**Branch:** `claude/T-0806-kontextmenues` (Basis main 0.9.124 = 7dfbde1ea), eigene Kopie in `%TEMP%\trendo-auftrag-T-0806`.
**Auftrag:** T-0775 N1/N2 (in T-0805 als „neue Bedienfunktion, eigenes Paket“ zurückgestellt) und Systemstil der Menüs.

## Was war
- **N1:** Die Felder in „Briefe schreiben“ hatten nur das Standardmenü des Themas (Ausschneiden, Kopieren, Einfügen), ohne „Alles markieren“, ohne Rechtschreibvorschläge und ohne fachliche Befehle. Audit 1 (Zeile 252): „Zählung `ContextMenu`/`DragDrop` in W1Office/LetterPro/W1Letter = 0“. Claude konnte Rechtsklick-Menüs gar nicht erreichen: `PageControls` las nur Klappmenüs von Knöpfen.
- **N2:** Im Code-Editor hatte jeder Knoten ein kleines Menü (Öffnen, Im Ordner zeigen, Terminal hier). Neue Datei ging nur über das Namensfeld oben. Umbenennen, Löschen, Neuer Ordner und Pfad kopieren gab es nicht. In „Code mit KI“ hatte der Dateibaum gar kein Menü.

## Was ist jetzt
- **Gemeinsamer Baustein** `MainWindow.Kontextmenues.cs`: `CmdMenu` baut ein Rechtsklick-Menü aus denselben Befehlen (`MenuCmd`) wie die Menüleiste. Kürzel und Sperren sind gleich, gesperrte Einträge stehen ausgegraut da. Beim Öffnen wird das Menü neu aufgebaut. Das Kennzeichen `ClaudeKontext` macht die Einträge für Claude erreichbar (Seitenlesen, Plan-Weg und MCP-Brücke laufen über `PageControls`). Das gilt nur, solange das Element, an dem das Menü hängt, sichtbar und frei ist. Gesperrte Einträge bleiben für Claude tabu.
- **N1 Brief:** Jedes Brieffeld hat jetzt ein eigenes Menü:
  - Bei Betreff und Text: Rechtschreibvorschläge zum Wort an der Stelle (ersetzt nur diese Stelle, wie in Word), „Zum Wörterbuch hinzufügen“.
  - Ausschneiden · Kopieren · Einfügen · Alles markieren.
  - Brief prüfen · Text von der KI verbessern lassen · Markierung an Claude (Strg+Umschalt+A).
  - Gesperrt sind: Ausschneiden/Kopieren ohne Markierung, Einfügen bei leerer Zwischenablage, Alles markieren im leeren Feld.
  - Ein echter Rechtsklick setzt die Schreibmarke an die Klickstelle. Eine Markierung bleibt nur stehen, wenn der Klick in ihr liegt.
  - Kein zweiter Codepfad: Ausschneiden … Alles markieren sind `ClipboardCmds` der Menüleiste. Die Funktion hat dafür einen festen Feld-Parameter bekommen; für die Menüleiste ändert sich nichts. „Brief prüfen“ und „KI“ laufen über `ByControl` wie in der Menüleiste. Die Rechtschreibung nutzt `LetterSpellReplace`/`LetterSpellOwn`, und die Prüfleiste nutzt jetzt dieselben Methoden.
  - Die Menüleiste „Bearbeiten“ des Briefs enthält jetzt auch Ausschneiden/Kopieren/Einfügen/Alles markieren.
- **N2 Dateibaum (Code-Editor und Code mit KI, ein gemeinsamer Weg):**
  - Ein Menü für den ganzen Baum. Ein Rechtsklick wählt den Knoten darunter; ein Klick auf eine leere Fläche wählt das Projekt.
  - Einträge: Öffnen · Neue Datei … · Neuer Ordner … · Umbenennen … (F2) · Löschen (Entf) · Pfad kopieren · Relativen Pfad kopieren · Im Explorer zeigen · Terminal hier (nur Code-Editor; „Öffnen“, „Im Ordner zeigen“ und „Terminal hier“ von vorher bleiben erhalten).
  - Namen werden über dem Baum abgefragt: Eingabe bestätigt, Esc bricht ab.
  - Kern `CodeTreeOps` (Trendo.Core): Namensprüfung mit „Was tun“ (leer, verbotene Zeichen, reservierte Gerätenamen wie CON/NUL/LPT1, Punkt oder Leerzeichen am Ende, „..“, Schrägstrich, über 255 Zeichen). Bei einer Kollision schlägt Trendo einen Namen vor („main (2).py“) und überschreibt nie (`FileMode.CreateNew`). Nur Groß-/Kleinschreibung zu ändern geht auch.
  - **Kein Ausbruch:** Pfade müssen im Projekt liegen; `..`, absolute Pfade und ein Nachbarordner mit gleichem Anfang werden abgewiesen. Eine Junction oder symbolische Verknüpfung auf dem Weg wird abgewiesen, schon bevor die Rückfrage erscheint.
  - **Löschen** geht in den Papierkorb über `FileBrowser.Trash` (Windows-Papierkorb mit `SystemRecycle`; im Testmodus „.Papierkorb“ im Datenordner). Gibt es keinen Papierkorb, wird nichts gelöscht. Dann kommt die Rückfrage „Ja, endgültig löschen“ oder „Abbrechen“.
  - Ungespeicherte Änderungen verhindern Umbenennen und Löschen, mit „Was tun“. Offene Reiter bzw. die offene Datei folgen dem Umbenennen bzw. schließen sich beim Löschen.
  - Kinderprofil: `UserFile` für jeden neuen Namen bzw. jedes Ziel (wie `CodeNewFile`). Im Protokoll stehen `code.tree.new/newfolder/rename/delete`.
- **Punkt 3 Systemstil:** Die Menüs sind `ContextMenu` und bekommen damit die vorhandenen `OsMenuStyles`: Ecken 8 (Windows), 6 (Mac), 12 (GNOME), Hintergrund `GlassStrong`, dunkel und ohne Blau.
  - Beschriftungen wie im System: „Löschen“ / „In den Papierkorb legen“ / „In den Papierkorb verschieben“ und „Im Explorer zeigen“ / „Im Finder zeigen“ / „Im Dateimanager zeigen“.
  - Kürzel unter Mac: ⌘C, ⇧⌘A, ⌘⌫ (`OsKeys`). Mac löscht zusätzlich mit ⌘⌫.
- **Render-Demo** `TRENDO_CODETREE_DEMO=new|bad` in `tools/Trendo.Render` (Seite `code`): Im Bild geprüft, dass Rückfrage und Fehlermeldung mit „Was tun“ im Dunkel-Gold-Look erscheinen. „Anlegen“ ist nicht gold, es bleibt eine goldene Hauptaktion („Ausführen“).

## Tests (je Punkt vorher rot)
- **Kern** `tests/Trendo.Core.Tests/T0806CodeTreeOpsTests.cs`, 5 Tests, echte Dateien:
  - `Anlegen_und_umbenennen`, `Ungueltig_und_kollision`.
  - `Kein_Ausbruch`: `..`, absolut, Nachbarordner und eine **echte Junction** (`mklink /J`, ohne Adminrechte).
  - `Loeschen_nie_still_endgueltig`.
  - `Echter_Papierkorb`: **echter Windows-Papierkorb**, kein Ersatz. Die eigene Testdatei wird danach aus dem Papierkorb entfernt.
  - Vorher rot: Die Klasse `CodeTreeOps` gab es nicht (nicht übersetzbar).
- **App** `tests/Trendo.App.Tests/T0806KontextmenueUiTests.cs`, Klasse `T0806Kontextmenue_Ui`, 7 Tests, echte Rechtsklicks und Tasten im Headless-Fenster:
  - `Letter_menu_clipboard` (N1): Sperren, Kopieren, Alles markieren, Einfügen, Rechtsklick setzt die Schreibmarke, Menüleiste hat dieselben Kennungen. **Vorher rot** auf main: „kein Rechtsklick-Menü an letter-body“ (`reports/T-0806/app-rot-vorher.txt`).
  - `Letter_menu_spelling_and_claude` (N1): Vorschlag ersetzt nur die Stelle, „Zum Wörterbuch hinzufügen“ schreibt `eigene-woerter.txt`. Claude liest `letter-body-ctx-spell-0` mit der Seite und führt es nach „Ausführen“ aus; der Kopieren-Eintrag ohne Markierung ist für Claude nicht da.
  - `Code_editor_tree_menu` (N2): Neue Datei, Neuer Ordner, „con.py“ mit „Was tun“, Kollision, Umbenennen mit F2 und Enter (Reiter folgt), Pfad und relativer Pfad, Im Explorer zeigen, Löschen bei ungespeicherter Änderung abgelehnt, Entf legt die Datei in den Papierkorb (Reiter schließt).
  - `Tree_delete_without_bin_asks` (N2): ohne Papierkorb Rückfrage; Abbrechen lässt alles stehen, Ja löscht.
  - `Tree_no_escape_via_junction` (N2): echte Junction im Projekt; „Neue Datei“ und „Neuer Ordner“ darin werden abgewiesen, außerhalb entsteht nichts.
  - `Code_ai_tree_menu_and_claude` (N2): Umbenennen der offenen Datei in „Code mit KI“, die Datei folgt. Alle Baum-Einträge stehen auf der Seite für Claude; Claude legt per Plan in zwei Runden eine Datei an.
  - `Menus_in_system_style` (Punkt 3): Windows, Mac und GNOME – Ecken, Beschriftungen, Kürzel, Hintergrund dunkel und nicht blau.

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern gezielt (`T0806CodeTreeOps`, `T0777Stille`, `NoFixedUser`, `RechteKernFix13`, `CodeProject`, `Spelling`, `ProgramMenu`): **24 gesamt, 22 bestanden, 2 übersprungen** (deutsches Wörterbuch fehlt, wie bisher), 0 Fehler.
- Kern `T0806CodeTreeOps` allein: 5/5 bestanden (Rohlog `reports/T-0806/kern-T0806CodeTreeOps-rohlog.txt`).
- App gezielt, 50 Klassen, die die geänderten Dateien berühren: Büro, Brief (alle Letter*/W1_Letter*), Claude* einschließlich ClaudeOperate/ClaudeBridge/ClaudeEchtlauf, CodeEditor, CodeAiKi, KreativStudios4, T0681, T0688, T0708, T0710_MenuBar, T0725_Fachstudios, T0728, T0762, T0800/T0802 ClaudePlan, T0805, RechteKernFix2/4/5/8/12/13, OsStyles, QA004, QA017, EveryButton_Alltag, PromptBar, DesignPaket3, StudiosBueroGeld und T0806.
  - Ergebnis: **Total 248, Failed 0, Skipped 7** (5 Claude-Echtläufe, PC-Lauf X-06, Code-KI-Echtlauf – nur mit Variable), 726 s (`reports/T-0806/app-gezielt-rohlog.txt`).
- Nach dem letzten Bau: `T0806Kontextmenue_Ui` + `T0710_MenuBar_Ui`: **Total 15, Failed 0** (`reports/T-0806/app-T0806-rohlog.txt`).
- Belege: `reports/T-0806/` mit `SHA256.txt`, Benutzername durch `<user>` ersetzt.
- Kein Volltest (macht die Hauptsitzung).

## Abnahmekriterien (für dieses Paket)
1. Leere Vorlage → Ergebnis: nicht Teil des Pakets (NICHT GETESTET hier).
2. Fremddatei: nicht Teil des Pakets (NICHT GETESTET hier).
3. Absturz ≤ 30 s: nicht Teil des Pakets (NICHT GETESTET hier).
4. KI im offenen Dokument: **TEILWEISE** – Claude erreicht die neuen Einträge und bedient sie: Rechtschreibvorschlag im Brief, Datei anlegen im Dateibaum. Claude ist dabei nachgebildet (Plan-Weg), kein Echtlauf.
5. Klick bis Datei: **VOLLWERTIG** für den Dateibaum – vom Rechtsklick bis zur echten Datei bzw. zum echten Windows-Papierkorb (Kern-Test mit `SystemRecycle`). Im UI-Test liegt der Papierkorb im Testordner.
6. Einfach/Profi, Kürzel, Rechtsklick, Ziehen: **TEILWEISE** – Rechtsklick in Brief und Dateibaum neu, F2/Entf (⌘⌫) im Baum, Kürzel im Menü sichtbar. Ziehen und Ablegen im Dateibaum (Datei in Ordner verschieben) gibt es nicht. Die Bedienstufen sind unverändert; die Menüs sind in allen Stufen gleich.

## Nicht geprüft / ehrlich ersetzt
- Fensterdarstellung headless (Avalonia Headless). Offene Popup-Menüs lassen sich mit `Trendo.Render` nicht abbilden. Ecken und Hintergrund sind deshalb nur über die Eigenschaften geprüft; die Rückfrage im Baum ist im Bild geprüft.
- **Rechtschreibung mit dem echten deutschen Wörterbuch: BLOCKIERT** – auf diesem PC gibt es kein `de_DE_frami.dic` (kein LibreOffice, kein Vollpaket). Voraussetzung: LibreOffice bzw. das Vollpaket. Der Test nutzt ein kleines, echtes Hunspell-Wörterbuch (12 Wörter) an der gleichen Stelle; die Prüf-Bibliothek ist die echte.
- Claude nachgebildet (`ClaudeRunOverride`), kein Abo-Lauf. Die MCP-Brücke erreicht die Einträge über denselben `PageControls`, das ist aber nicht eigens getestet.
- „Im Explorer zeigen“ öffnet den Ordner (über `LaunchAs`, im Test der FakeLauncher); die Datei ist im Explorer nicht markiert (kein `/select`).
- Papierkorb im UI-Test: Testordner („.Papierkorb“). Den echten Windows-Papierkorb prüft nur der Kern-Test.
- Mac/GNOME nur als Bedienstil unter Windows geprüft, nicht auf echtem macOS/Linux.

## Offene Punkte
- Plan-Weg: Claude kennt nur, was beim Lesen auf der Seite steht. Das Namensfeld erscheint erst nach „Neue Datei …“, deshalb braucht es zwei Runden. Die Brücke („ohne Klicks“) liest die Seite je Schritt neu.
- Ziehen und Ablegen im Dateibaum sowie Mehrfachauswahl: nicht gebaut (eigenes Paket).
- Rückgängig für Baum-Aktionen (wie `FileUndo` im Programm „Dateien“): nicht gebaut; Gelöschtes liegt im Papierkorb.

## Geänderte Dateien
- neu: `src/Trendo.Core/CodeTreeOps.cs`, `src/Trendo.App/MainWindow.Kontextmenues.cs`, `tests/Trendo.Core.Tests/T0806CodeTreeOpsTests.cs`, `tests/Trendo.App.Tests/T0806KontextmenueUiTests.cs`, `reports/T-0806/*`, `tasks/T-0806-kontextmenues.md`, `tasks/T-0806-kontextmenues.bericht.md`
- geändert: `src/Trendo.App/MainWindow.W1Office.cs`, `MainWindow.LetterPro.cs`, `MainWindow.MenuBar.cs`, `MainWindow.ClaudeOperate.cs`, `MainWindow.CodeEditor.cs`, `MainWindow.KreativStudios4.cs`, `tools/Trendo.Render/Program.cs`, `.gitattributes`

## Vorschlag für `neuerungen/0.9.125.md`
- Briefe schreiben: Rechtsklick in einem Feld zeigt Ausschneiden, Kopieren, Einfügen und Alles markieren. Bei Tippfehlern stehen Vorschläge ganz oben, dazu „Zum Wörterbuch hinzufügen“, „Brief prüfen“, „Text von der KI verbessern lassen“ und „Markierung an Claude“. Was gerade nicht geht, ist ausgegraut.
- Code-Editor und Code mit KI: Rechtsklick im Dateibaum – Neue Datei, Neuer Ordner, Umbenennen (F2), Löschen (Entf, in den Papierkorb), Pfad kopieren, Im Explorer zeigen. Falsche Namen erklärt Trendo mit „Was tun“, nichts wird überschrieben, und es geht nur innerhalb des Projekts.
- Die Rechtsklick-Menüs sehen im Windows-, Mac- und GNOME-Stil aus wie im System, mit passenden Kürzeln (Mac: ⌘).
- Claude kann diese Menüeinträge ebenfalls bedienen.

## Status
Umgesetzt und gezielt getestet; Branch gepusht, nicht gemergt.
