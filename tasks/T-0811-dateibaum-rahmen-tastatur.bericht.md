# Bericht T-0811: Dateibaum Stufe 3 – Auswahlrahmen und Tastatur-Auswahl

**Branch:** `claude/T-0811-dateibaum-rahmen-tastatur` (Basis main 0.9.128 = 7e583a37d), eigene Kopie in `%TEMP%\trendo-auftrag-T-0811`.
**Auftrag:** Dateibaum im Code-Editor (`ce`) und in „Code mit KI“ (`ca`) um Auswahlrahmen mit der Maus, vollständige Tastatur-Auswahl, Bereichsauswahl für Claude und Bildschirmleser-Angaben erweitern. Vorbild: Dateibaum in VS Code / JetBrains / Windows-Explorer, eigene Umsetzung (Clean-Room). Alle Schutzwege aus T-0809/T-0810 (RealPath/Junction-Schutz, `.trendo-kopie-…`-Rückbau, `CtWriteGuard`, `CtBusyWith`, `CtAbandonJobs`, `RescueText`, Zustimmung über `PlattenKnoepfe`) sind unverändert – T-0811 ändert nur die Auswahl, nichts auf der Platte.

## Was war (Beleg)
- T-0810-Bericht, Grenzen: „Kein Auswahlrahmen mit der Maus (Aufziehen) im Baum; keine Mehrfachauswahl mit Umschalt+Pfeiltasten.“
- Code auf main: `CodeTreeState` kannte nur `Sel` (zugleich Fokus und Auswahl), `Multi`, `Anchor`; Tasten im Baum nur Strg+A, Esc (nur Mehrfachauswahl), F2, Entf, Strg+Z/Y. Pfeiltasten wanderten nur über die Avalonia-Fokusnavigation, ohne Auswahl; kein Rahmen; keine Automatisierungs-Namen an den Einträgen.
- Neue Tests (Endstand) auf main nicht übersetzbar (eigener Arbeitsbaum auf 7e583a37d, nur die Testdateien dazu): Kern (`CodeTreeAuswahl` fehlt) – `reports/T-0811/kern-rot-vorher.txt`; App 26 Fehler (`CodeTreeFocus`, `CodeTreeCountText`, `CodeTreeBandShown` fehlen) – `reports/T-0811/app-rot-vorher.txt`.

## Was ist jetzt
### Punkt 1 – Auswahlrahmen mit der Maus
- **Im leeren Bereich ziehen** (unter dem letzten Eintrag, auf der Überschrift, im Rand neben den Einträgen) zieht ab 4 Bildpunkten Bewegung einen **Rahmen in Dunkel-Gold, halbtransparent** (`#38F5B83D`, Rand `#F5B83D`) auf. Alle Einträge, in die der Rahmen hineinreicht, sind schon beim Ziehen markiert (Kern `CodeTreeAuswahl.BandHits`). Zugeklappte Ordner sind nur eine Zeile – ihr Inhalt wird nie getroffen.
- **Mit Strg** (Mac ⌘) wird zur bestehenden Auswahl umgeschaltet: Neues kommt dazu, schon Markiertes fällt weg (wie im Windows-Explorer, `BandApply`). Ohne Strg ersetzt der Rahmen die Auswahl.
- **Mitscrollen:** Steht der Zeiger am oberen/unteren Rand der Ansicht, scrollt der Baum mit (je Bewegung und per Zeitgeber alle 40 ms, je weiter hinaus desto schneller, gedeckelt) und markiert, was dabei sichtbar wird.
- **Keine Verwechslung:** Ein Ziehen, das auf einem Eintrag beginnt, bleibt das Ziehen/Ablegen aus T-0809/T-0810 (der Rahmen startet nur, wenn unter dem Zeiger kein Eintrag, Knopf, Eingabefeld, Bildlaufleiste o. Ä. liegt).
- **Klick ohne Bewegung ins Leere** hebt die Auswahl auf (Fokus bleibt). Ein Wackler unter 4 Bildpunkten gilt als Klick.
- Der Rahmen liegt in einer eigenen Ebene über dem Baum-Inhalt (`<präfix>-tree-layer`, `<präfix>-tree-band`), nimmt keine Klicks an und scrollt mit. Bild: `reports/T-0811/render-rahmen.png` (Rahmen von unten bis „main.py“, 4 markiert, Statuszeile „4 markiert“; eine goldene Hauptaktion bleibt „Ausführen“).

### Punkt 2 – Tastatur
- **Pfeil hoch/runter** bewegt den Fokus, die Auswahl wandert mit (nur dieser). **Umschalt+Pfeil** erweitert bzw. verkleinert den Bereich vom Anker aus. **Strg+Pfeil** (Mac ⌘) bewegt nur den Fokus. **Strg+Leertaste** (Mac ⌘+Leertaste) schaltet den fokussierten Eintrag um. **Pos1/Ende**, **Umschalt+Pos1/Ende**, **Bild auf/ab** (Seite = sichtbare Zeilen weniger eine; mit Umschalt als Bereich).
- **Fokusrahmen getrennt von der Markierung:** Fokus = heller Goldrand `#C9B27A` (Klasse `ct-fokus`), Markierung = Goldrand + dunkles Gold (`ct-markiert`); markiert und fokussiert = Goldrand doppelt so dick. Der weiße System-Fokusrahmen wird nicht gezeigt. Bild: `reports/T-0811/render-fokus.png` (README.md und test_main.py markiert, Fokus per Strg+Pfeil auf „daten.csv“).
- **Pfeil rechts:** zugeklappter Ordner → aufklappen; offener Ordner → erster Eintrag darin. **Pfeil links:** offener Ordner → zuklappen; sonst → Eltern-Ordner. **Eingabe:** Datei öffnen bzw. Ordner auf-/zuklappen. Nach dem Neuzeichnen liegt der Tastatur-Fokus wieder auf dem Eintrag (neuer Knopf).
- **Entf** = bestehender Weg aus T-0810: Auswahl in den Papierkorb (ein Rückgängig-Schritt, Strg+Z); gibt es keinen Papierkorb, kommt die Rückfrage „Ja, endgültig löschen“. **F2** = Umbenennen, nur bei einem Eintrag (bei mehreren gesperrt, wie bisher). **Esc:** erstes Esc hebt die Mehrfachauswahl auf (wie in T-0810), ein zweites auch die Einzelauswahl; der Fokus bleibt.
- **Fokus folgt dem Scrollen:** Jede Fokus-Bewegung holt den Eintrag in den sichtbaren Bereich (Ende, Bild ab, Pfeile – im Test mit 74 Einträgen geprüft).
- **Mac:** ⌘ statt Strg (Strg geht dort auch); **Windows/GNOME:** Strg; die Windows-Taste löst nichts aus. Das Loslassen der Leertaste nach Strg+Leertaste wird abgefangen (sonst hätte der Knopf daraus einen Klick „nur dieser“ gemacht – im ersten Testlauf gefunden).

### Punkt 3 – Claude
- Neuer Menüeintrag **„Bereich markieren …“** (`*-tree-select-range`): Namensfeld „Anfang bis Ende“, z. B. „src/hilfe.py bis b.txt“ (auch „von … bis …“, „–“, „..“), bestätigt mit **„Markieren“ (`*-tree-select-ok`)** – derselbe zustimmungsfreie Name wie „Mehrere markieren …“, weil Markieren nichts auf der Platte ändert. Ordner auf dem Weg klappen auf; die Reihenfolge ist die des Baums (`CodeTreeAuswahl.VisibleOrder`). Falsche Eingaben: Meldung mit „Was tun“, Auswahl bleibt.
- Plattenwirkung weiter nur über den bestehenden Zustimmungsweg: Löschen nach der Bereichsauswahl fragt („3 Einträge im Projekt löschen (…)“), ohne Ja bleibt alles. `ClaudeActions.NeedsConsent` für `*-tree-select-range` und `*-tree-select-ok` = nein, `*-tree-delete` = ja (Test). `T0808PlattenWaechter`, `T0808PlattenListe`, `T0808ZustimmungPlatte_Ui` grün; `ClaudePlatte.cs` unverändert.

### Punkt 4 – Barrierefreiheit
- Jeder Eintrag: `AutomationProperties.Name` („a.txt, Datei“, „src, Ordner, zugeklappt/aufgeklappt“), `ItemStatus` („markiert“, „fokussiert“, „markiert, fokussiert“), `PositionInSet`/`SizeOfSet` („2 von 4“). Der Baum: Name „Dateibaum“, `ItemStatus` „5 markiert“ bzw. „Nichts markiert“.
- **Statuszeile** unter dem Baum (`<präfix>-tree-count`): „5 markiert“, nur sichtbar, wenn etwas markiert ist; `LiveSetting = Polite` (Bildschirmleser lesen Änderungen vor). Sie steht unter dem Baum, damit beim Aufziehen nichts verrutscht.

### Punkt 5 – Stile und Bestand
- Dunkel-Gold, Deutsch, Alltagswörter. Einzel- und Mehrfachbedienung aus T-0810 (Klick, Strg/Umschalt-Klick, Strg+A, Rechtsklick-Regel, Ziehen, Kontextmenü, Fortschritt) unverändert – alle T-0806/T-0809/T-0810-Tests (inkl. Korrektur 1–3) grün.

## Tests (je Punkt vorher rot)
- **Kern** `tests/Trendo.Core.Tests/T0811CodeTreeAuswahlTests.cs` (Klasse `T0811CodeTreeAuswahl`, 7 Tests, echter Ordner im Temp): sichtbare Reihenfolge wie `CodeProject.Tree` (auf/zu), Bereich vom Anker (beide Richtungen, verkleinern, unbekannter Anker, Groß-/Kleinschreibung), Umschalten, **Rahmen-Treffer bei auf- und zugeklappten Ordnern** (Kante zählt nicht, Strg schaltet um), **Fokus über Ordnergrenzen** (hinein, heraus, Enden, Pos1/Ende, Bild ab, zugeklappt übersprungen), Pfeil rechts/links, Bereich nach Namen, Mitscrollen, Statuszeile.
- **App** `tests/Trendo.App.Tests/T0811DateibaumRahmenUiTests.cs` (Klasse `T0811DateibaumRahmen_Ui`, 10 Tests, Headless-Fenster, echte Maus-/Tastenereignisse, echte Dateien):
  - P1: `Band_with_and_without_ctrl` (Rahmen sichtbar und halbtransparent Gold, schon beim Ziehen markiert, mit/ohne Strg, öffnet nichts, auch in „Code mit KI“), `Band_versus_drag_and_empty_click` (Ziehen auf Eintrag = Ziehen, kein Rahmen; Rahmen startet kein Ziehen; Klick ins Leere hebt auf; Wackler = Klick), `Band_auto_scroll` (74 Einträge: nach unten und wieder nach oben mitgescrollt, lückenlos markiert).
  - P2: `Keys_focus_range_toggle`, `Keys_right_left_enter` (Code-Editor und Code mit KI), `Keys_delete_and_f2` (ohne Papierkorb Rückfrage, mit Papierkorb ein Schritt; F2 nur bei einem), `Focus_stays_visible`.
  - Dreimal hintereinander gelaufen (im gezielten Lauf und zweimal einzeln): 10/10 jeweils.
  - P3: `Claude_range_select` (MCP-Brücke, Markieren ohne, Löschen nur mit Zustimmung). P4: `Automation_properties` (inkl. Automatisierungs-Peer). P5: `Mac_cmd_keys`.

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release`: 0 Fehler (Warnungen alt, keine in den geänderten Dateien).
- Rot vorher: `reports/T-0811/kern-rot-vorher.txt`, `reports/T-0811/app-rot-vorher.txt` (eigener Arbeitsbaum auf main 7e583a37d, nur die endgültigen Testdateien dazu; Exitcode 1).
- Kern gezielt (T0811, T0810, T0809, T0808, T0806, T0777 inkl. `T0777StilleTests`, **alle `RechteKern`-Wächter** (`FullyQualifiedName~RechteKern`: RechteKern, RechteKernFix1–14), NoFixedUser, FileBrowser, FileUndo, CodeProject): **338 gesamt, 338 bestanden, 0 übersprungen** (Exitcode 0) – `reports/T-0811/kern-gezielt-rohlog.txt`.
- App gezielt, 31 Klassen (T0811, T0810 + Korrektur 1–3, T0809, T0806, T0808, CodeAiKi, CodeEditor, KreativStudios4, ClaudeBridge, ClaudeOperate, T0800/T0802 ClaudePlan, T0788ClaudeSchutz, RechteKernUi, RechteKernFix1–14Ui): **Total 153, Failed 0, Skipped 1** (nur der Echtlauf T-0723 mit Variable `TRENDO_CODEKI_ECHT`; Exitcode 0) – `reports/T-0811/app-gezielt-rohlog.txt`.
- Bilder: `reports/T-0811/render-rahmen.png`, `reports/T-0811/render-fokus.png` (`TRENDO_SHOT=seite TRENDO_CODETREE_DEMO=rahmen|fokus`, Seite `code`, eigener `TRENDO_RENDER_ROOT`), angesehen.
- Belege mit `SHA256.txt`, Benutzername durch `<user>` ersetzt. Kein Volltest (macht die Hauptsitzung).

## Abnahmekriterien (für dieses Paket)
1. Leere Vorlage → Ergebnis: nicht Teil des Pakets – NICHT GETESTET.
2. Fremddatei importieren/exportieren: nicht Teil des Pakets – NICHT GETESTET.
3. Absturz ≤ 30 s: nicht Teil des Pakets – NICHT GETESTET (Auswahl ist nur Sitzungszustand, nichts zu sichern).
4. KI im offenen Dokument, rückgängig: **TEILWEISE** – Claude markiert einen Bereich und löscht ihn nur mit Zustimmung (rückgängig mit Strg+Z); Claude nachgebildet (MCP-Brücke), kein Abo-Echtlauf.
5. Klick bis Datei: **VOLLWERTIG** für den Baum – vom Tasten-/Mausereignis bis zur echten Datei (Entf → Testpapierkorb, Eingabe → Datei im Editor).
6. Einfach/Profi, Kürzel, Rechtsklick, Ziehen: **VOLLWERTIG** für den Dateibaum – Rahmen, alle Tasten aus Punkt 2, Menü „Bereich markieren …“, Ziehen unverändert; Bedienstufen unverändert (Baum in allen Stufen gleich).

## Nicht geprüft / ehrlich ersetzt
- **Echte Maus auf dem Bildschirm, echter Bildschirmleser:** NICHT GETESTET. Geprüft im Headless-Fenster mit echten Avalonia-Maus- und Tastenereignissen; die Bildschirmleser-Angaben sind als Eigenschaften und über den Automatisierungs-Peer geprüft, nicht mit NVDA/Sprachausgabe/Orca.
- **Mitscrollen per Zeitgeber** (Zeiger steht still am Rand): im Code vorhanden, im Test treiben wiederholte Zeigerbewegungen am Rand das Scrollen (der Zeitgeber läuft im Headless-Test nicht zuverlässig in Echtzeit).
- **Papierkorb im UI-Test:** Testordner „.Papierkorb“ bzw. „kein Papierkorb“ über `RecycleBinCheck`; der echte Windows-Papierkorb ist seit T-0810 im Kerntest geprüft.
- **Claude:** MCP-Brücke mit nachgebildeter Zustimmung, kein Abo-Echtlauf.
- **Mac/GNOME:** nur als Bedienstil unter Windows.

## Grenzen / offene Punkte
- Die Einträge sind zeilenbreit (wie in VS Code). In einem vollen Baum ohne freien Platz unter dem letzten Eintrag beginnt der Rahmen auf der Überschrift oder im schmalen Rand links neben den Einträgen; ein Ziehen auf einem Eintrag ist immer Ziehen/Ablegen.
- Der Rahmen wertet nur die Höhe aus (Zeilen sind zeilenbreit) – waagerecht reicht jede Breite.
- Strg+Umschalt+Pfeil (Bereich zur bestehenden Auswahl hinzufügen) gibt es nicht; Umschalt+Pfeil ersetzt die Auswahl durch den Bereich vom Anker (wie im Windows-Explorer).
- „Code mit KI“ zeigt höchstens 800 Einträge (wie bisher); der Bereich nach Namen zählt in Baum-Reihenfolge auch Einträge jenseits dieser Grenze mit.
- Der Fokus ist Sitzungszustand je Baum; nach einem Projektwechsel beginnt er neu.

## Geänderte Dateien
- neu: `src/Trendo.Core/CodeTreeAuswahl.cs`, `src/Trendo.App/MainWindow.CodeTreeRahmen.cs`, `tests/Trendo.Core.Tests/T0811CodeTreeAuswahlTests.cs`, `tests/Trendo.App.Tests/T0811DateibaumRahmenUiTests.cs`, `reports/T-0811/*`, `tasks/T-0811-dateibaum-rahmen-tastatur.md`, `tasks/T-0811-dateibaum-rahmen-tastatur.bericht.md`
- geändert: `src/Trendo.App/MainWindow.Kontextmenues.cs`, `src/Trendo.App/MainWindow.CodeTreeMehrfach.cs` (wenige Zeilen), `src/Trendo.App/MainWindow.CodeEditor.cs` (2 Zeilen), `src/Trendo.App/MainWindow.KreativStudios4.cs` (2 Zeilen), `tools/Trendo.Render/Program.cs` (Demos), `.gitattributes` (1 Zeile)

## Vorschlag für `neuerungen/0.9.129.md`
- Code-Editor und Code mit KI: Im Dateibaum mit der Maus einen Rahmen aufziehen – im leeren Bereich drücken und ziehen. Alles, was der goldene Rahmen berührt, wird markiert. Mit Strg (Mac ⌘) kommt es zur Auswahl dazu bzw. fällt weg. Am oberen oder unteren Rand scrollt der Baum mit.
- Ein Klick ins Leere hebt die Auswahl auf. Wer auf einem Eintrag zu ziehen beginnt, verschiebt ihn wie bisher.
- Ganz mit der Tastatur: Pfeil hoch/runter wählt, Umschalt+Pfeil markiert einen Bereich, Strg+Pfeil bewegt nur den hellen Fokusrahmen, Strg+Leertaste markiert den Eintrag dazu oder nimmt ihn weg. Pos1, Ende, Bild auf und Bild ab springen. Pfeil rechts klappt einen Ordner auf, Pfeil links klappt ihn zu oder springt zum Ordner darüber. Eingabe öffnet die Datei. Entf legt die Auswahl in den Papierkorb, F2 benennt um, Esc hebt die Auswahl auf.
- Unter dem Baum steht, wie viele Einträge markiert sind („5 markiert“). Bildschirmleser sagen Name, Art und Zustand jedes Eintrags an.
- Claude kann über „Bereich markieren …“ einen Bereich auswählen („a.txt bis src/hilfe.py“). Markieren ändert nichts; Löschen oder Verschieben macht Claude weiter nur, wenn du zustimmst.
- **Ehrlich:** Geprüft im Testfenster ohne Bildschirm mit echten Maus- und Tastenereignissen; mit einem echten Bildschirmleser ist es noch nicht ausprobiert. In einem ganz vollen Baum beginnt der Rahmen auf der Überschrift oder im schmalen Rand links neben den Einträgen. Strg+Umschalt+Pfeil (Bereich dazu nehmen) gibt es noch nicht. Mac und Linux sind nur als Bedienstil unter Windows geprüft.

## Status
Umgesetzt und gezielt getestet; Branch gepusht, nicht gemergt.
