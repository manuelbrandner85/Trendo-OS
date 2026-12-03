# T-0810: Dateibaum Stufe 2 – Mehrfachauswahl, Ziehen in den Explorer, Fortschritt mit Abbrechen (Ziel 0.9.128)

**Ziel:** Der Dateibaum im Code-Editor und in „Code mit KI“ kann mehrere Einträge markieren (Strg/⌘-Klick, Umschalt-Klick, Strg+A) und mit allen zugleich arbeiten, gibt Dateien beim Ziehen an andere Programme weiter (dort kopieren) und zeigt bei großen Kopien einen Fortschritt mit „Abbrechen“ – Claude nur mit Zustimmung.
**Branch:** claude/T-0810-dateibaum-stufe2 (Basis main 1dcc036ed, 0.9.127)
**Freigabe:** Nutzer am 03.12.2026 („Dateibaum Stufe 2“)
**Dateien/Bereich:** neu `src/Trendo.Core/CodeTreeMehrfach.cs` (`TopLevel`, `TransferPrecheck`, `Measure`, `TransferProgress`, `PlanMaxDefault`), `src/Trendo.App/MainWindow.CodeTreeMehrfach.cs` (Auswahl, Markierung, Fortschritt, Ziehen nach außen); geändert `src/Trendo.Core/CodeTreeZiehen.cs` (Fortschritt/Abbrechen in `Transfer`, `CopyPlanned`, `CopyFileSafe`; `RecordDeleteMany`), `src/Trendo.Core/W2/ClaudePlatte.cs` (Liste), `src/Trendo.App/MainWindow.CodeTreeZiehen.cs` (Warteschlange im Hintergrund, „Für alle übernehmen“, Ziehen mehrerer), `src/Trendo.App/MainWindow.Kontextmenues.cs` (Menü, Tasten, Mehrfach-Löschen/-Pfad, Rechtsklick-Regel), `MainWindow.CodeEditor.cs`/`MainWindow.KreativStudios4.cs` (je 1 Zeile: Strg/Umschalt-Klick), `tools/Trendo.Render/Program.cs` (Demos „mehrfach“, „fortschritt“), `.gitattributes`. Tests neu: Kern `T0810CodeTreeMehrfach`, App `T0810DateibaumStufe2_Ui`.
**Fertig, wenn:**
- [x] Punkt 1: Strg+Klick/Umschalt+Klick/Strg+A, Markierung Dunkel-Gold; Ziehen, Strg-Ziehen, Löschen, Verschieben/Kopieren nach …, Pfad kopieren für alle; Eltern + Kind nur einmal; „Für alle übernehmen“; ein Rückgängig-Schritt; Fehler mitten drin ehrlich; Rechtsklick-Regel
- [x] Punkt 2: Ziehen aus dem Baum enthält die Dateien für andere Programme, Vorgabe „Kopieren“; Trendo löscht nie die Quelle; ehrliche Meldung, wenn das andere Programm verschoben hat
- [x] Punkt 3: Kopieren/Verschieben im Hintergrund, Fortschritt (Einträge, Bytes, Datei) ab 0,5 s, „Abbrechen“ ohne halbe Kopie; Verschieben: Erledigtes bleibt (begründet); Grenze 200 000 geprüft (jetzt 500 000)
- [x] Punkt 4: „Abbrechen“ in `PlattenKnoepfe`, Mehrfach-Aktionen über den bestehenden Zustimmungsweg, „Mehrere markieren …“ für Claude; T0808 grün
- [x] Punkt 5: Mac ⌘-Klick/⌘A, Windows/GNOME Strg; Einzelbedienung unverändert
- [x] je Punkt Test vorher rot; gezielte Läufe, `T0777`, `T0806`, `T0808`, `T0809` grün
**Nicht tun:** Volltest, Push nach main, Merge, Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0810-dateibaum-stufe2.bericht.md`.
