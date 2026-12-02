# T-0806: Rechtsklick im Brief und Kontextmenü im Dateibaum (Ziel 0.9.125)

**Ziel:** Offene Bedienpunkte T-0775 N1/N2 (in T-0805 als eigenes Paket zurückgestellt): Rechtsklick-Menü wie im Schreibprogramm im Brief; Kontextmenü im Dateibaum von Code-Editor und „Code mit KI“ mit Dateioperationen nur im Projekt; Menüs im Systemstil.
**Branch:** claude/T-0806-kontextmenues (Basis main 7dfbde1ea, 0.9.124)
**Freigabe:** Nutzer am 02.12.2026 („Entscheide selbst“ nach 0.9.124)
**Dateien/Bereich:** neu `src/Trendo.Core/CodeTreeOps.cs`, `src/Trendo.App/MainWindow.Kontextmenues.cs`; geändert App `W1Office` (Brieffelder), `LetterPro` (Rechtschreibung gemeinsam), `MenuBar` (`ClipboardCmds` mit festem Feld, „Bearbeiten“ im Brief), `ClaudeOperate` (Rechtsklick-Menüs für Claude), `CodeEditor`, `KreativStudios4` (Code mit KI); `tools/Trendo.Render` (Demo zum Nachprüfen im Bild). Nicht: T-0807 (Wackler-Tests, `Ui.Open`, `Lastmessung.cs`/`Lastvergleich.cs`, BlenderLinkTests, W4OssUiTests).
**Fertig, wenn:**
- [x] N1: Rechtsklick im Brief mit Ausschneiden/Kopieren/Einfügen/Alles markieren, Rechtschreibvorschlägen, Brief prüfen, KI, Claude; gesperrte Einträge sichtbar ausgegraut; dieselben Befehle wie Menüleiste/Tastenkürzel; Claude erreicht die Einträge; UI-Test headless
- [x] N2: Dateibaum-Kontextmenü (Neue Datei, Neuer Ordner, Umbenennen, Löschen in den Papierkorb bzw. mit Rückfrage, Pfad kopieren, Im Explorer zeigen); ungültige Namen/Kollisionen mit „Was tun“; kein Ausbruch per `..`/absolut/Junction (Test); UI-Test + Kerntests
- [x] Punkt 3: Menüs im Systemstil (Windows/Mac/GNOME), Dunkel-Gold, Deutsch
- [x] je Punkt Test vorher rot; gezielte Läufe und `T0777StilleTests` grün
**Nicht tun:** requirements.yaml, Version, Volltest, Claude-Echtlauf, Push nach main, Merge, Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0806-kontextmenues.bericht.md`.
