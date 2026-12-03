# T-0812: Dateibaum Restpunkte – Rahmen neben dem Namen, Strg+Umschalt-Bereich, Grenze 800, Fokus-Restfälle (Ziel 0.9.130)

**Ziel:** Die offenen Grenzen aus T-0811 schließen: Rahmen auch neben dem Namen eines Eintrags, Bereich mit Strg+Umschalt dazunehmen, die 800er-Grenze von „Bereich markieren …“ ehrlich behandeln und die Fokus-Restfälle H-a, H-b, H-c beheben.
**Branch:** claude/T-0812-dateibaum-restpunkte (Basis main cb5f43c6e, 0.9.129)
**Dateien/Bereich:** `src/Trendo.Core/CodeTreeAuswahl.cs` (RangeAdd, RangeShown, LimitText, BesideName), `src/Trendo.App/MainWindow.CodeTreeRahmen.cs` (Rahmen neben dem Namen, Strg+Umschalt, Grenze, Fokusmarke), `src/Trendo.App/MainWindow.ClaudeBridge.cs` (Fokus während Claudes Schritt, Baummeldung für Claude), `MainWindow.CodeTreeZiehen.cs`, `MainWindow.CodeTreeMehrfach.cs`, `MainWindow.Kontextmenues.cs`, `MainWindow.CodeEditor.cs`, `MainWindow.KreativStudios4.cs`, `tools/Trendo.Render/Program.cs` (Demo „rahmen-name“). Tests neu: Kern `T0812DateibaumRestKern`, App `T0812DateibaumRest_Ui`.
**Fertig, wenn:**
- [x] Punkt 1: Rahmen beginnt auch im freien Bereich rechts neben dem Namen; Klick ohne Bewegung dort bleibt Klick; Ziehen auf dem Namen bleibt Ziehen; Doppelklick, Aufklappen, Umbenennen unverändert
- [x] Punkt 2: Strg+Umschalt+Pfeil/Pos1/Ende/Bild nimmt den Bereich vom Anker zur bestehenden Auswahl dazu (Mac ⌘+Umschalt)
- [x] Punkt 3: „Bereich markieren …“ über 800 – entschieden: Grenze bleibt, wird aber mit Zahlen genannt (Meldung, Hinweis unter dem Baum, „Alle markieren“, für Claude lesbar)
- [x] Punkt 4: H-a (kein Fokus in neu geöffnetes Dokument), H-b (Fokuswechsel der Person während Claudes Schritt gewinnt), H-c (Baumfokus kommt nach dem Neuzeichnen zurück)
- [x] Punkt 5: Stile, Dunkel-Gold, Deutsch; keine neuen statischen Pinsel
- [x] je Punkt Test vorher rot; gezielte Läufe mit T0777, T0801AltRest, T0806, T0808, T0809, T0810, T0811, T0780, allen RechteKern-Wächtern und NoFixedUser grün; Render-Bild
**Nicht tun:** Volltest, Push nach main, Merge, Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0812-dateibaum-restpunkte.bericht.md`.
