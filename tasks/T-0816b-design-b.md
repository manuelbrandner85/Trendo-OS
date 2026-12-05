# T-0816b: Design-Etappe B – Schriftstufen, 4/8-Raster, schlanker Fensterkopf, ruhigeres Startmenü (D5, D8, D6, D7)

**Ziel:** Schrift folgt sechs benannten Stufen, Knöpfe, Ecken und Abstände folgen einem 4/8-Raster, jedes Studio-Fenster zeigt seinen Namen nur einmal und gewinnt Platz für die Arbeit, das Startmenü ist ruhig wie bei Windows 11 – ohne dass eine Funktion verloren geht.
**Branch:** claude/T-0816-design-b (Basis main aee6d038c)
**Dateien/Bereich:** `src/Trendo.App/Gestaltung.cs` (neu: `Schrift`, `Raster`, Zeilen-Angleicher), `App.axaml` (Ressourcen), Hülle (`MainWindow.Shell.cs`, `DockLook.cs`, `OsStyles.cs`, `Windows.cs`, `StartMenu.cs`, `axaml.cs`, `Look.cs`, `NotStopp.cs`, `Einstellungen.cs`), KI-Zeile (`PromptAction.cs`), Startmenü-Apps (`WebApps.cs`), Kopf „Freie KI“ (`KiPy.cs`), Testmodus Downloads (`W1Web.cs`), `MdiIcons.cs`, `src/Trendo.Core/UserSettings.cs` (`KiZeileEingeklappt`), `tools/Trendo.Render/Program.cs`, Test `tests/Trendo.App.Tests/T0816bDesignUiTests.cs`, Bilder `reports/T-0816b/`.
**Fertig, wenn:**
- [x] D5: Stufen 12/13/15/18/24/32 (+ 11 nur in Leiste/Dock) als Konstanten und Ressourcen; Hülle, Einstellungen und Seitenhelfer (`H`, `P`, `PageHead`) nutzen nur diese Werte
- [x] D8: Knopfhöhen 28/32/40, Ecken 6/10/14, Abstände 4/8/12/16/24 zentral; eine Knopfhöhe je Zeile (auch neben Auswahllisten)
- [x] D6: Titel nur in der Titelleiste, Kopf ohne Karte, KI-Zeile einzeilig (36 px) und je Studio einklappbar (gemerkt), Knopf „KI-Zeile“ in der Titelleiste holt sie zurück
- [x] D7: Startmenü 760 px breit über der Leiste, „Angeheftet“ als Raster oben, Anheften/Desktop beim Überfahren und im Kontextmenü (Umschalt+F10, Menütaste), Profil „Mein Profil“ in allen Stilen
- [x] je Punkt ein Test, der auf aee6d038c rot war; D9-Prüflauf bleibt grün; gezielte Läufe grün (kein Volltest)
- [x] Vorher/Nachher-Bilder unter `reports/T-0816b/`, ohne Benutzer- oder PC-Namen
**Nicht tun:** keine Funktion entfernen (Anheften, Lösen, Desktop-Verknüpfung, Suche, Not-Stopp, KI-Zeile); nichts nach main; kein Volltest; keine Personennamen im Produkt.
**Am Ende:** Branch pushen, Bericht `tasks/T-0816b-design-b.bericht.md`.
