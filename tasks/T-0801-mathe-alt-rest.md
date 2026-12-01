# T-0801: Mathe-/Kurs-Rest und ältere Restpunkte (Ziel 0.9.122)

**Ziel:** Teil C (Mathe und Kurs): Bruch beim uneigentlichen Integral, Potenzen nahe 5000 Gliedern, kleine Sprünge im Graphen, `SvgSauber` mit Backslash. Teil D (ältere Restpunkte): Pfade über 1024 Zeichen, statische Pinsel, Rezepte-Restfund, LibreOffice aus dem Trendo-Werkzeugordner.
**Branch:** claude/T-0801-mathe-alt-rest (Basis main 526981c89, 0.9.121)
**Freigabe:** Nutzer am 01.12.2026 (Blöcke C „Mathe- und Kurs-Rest“ und D „Ältere Restpunkte“)
**Dateien/Bereich:** Mathe-Kern (`Algebra.cs`, `MatheGleichung.cs`), `Calc.Plot` (`Utilities.cs`), `SvgSauber.cs`, Endpfad-Auflösung (`LangerPfad.cs`, `DataLocation.cs`, `DeviceEject.cs`, App `FinalPath`), statische Pinsel der App, Kopfzeile der Programm-Hülle, „Text prüfen“ (Wörterbuch). Nicht: T-0800 (`MainWindow.ClaudeOperate.cs`, Nur-lokal-Wächter T0796, Test-Wackler).
**Fertig, wenn:**
- [x] Je Punkt ein Test, der auf dem alten Stand rot war (Beleg `reports/T-0801/`)
- [x] Messwerte vorher/nachher für Punkt 2
- [x] Gezielte Läufe der berührten Testklassen grün, Build 0 Fehler
**Nicht tun:** requirements.yaml, Version, `installer/neuerungen/`, `%LOCALAPPDATA%\TrendoOS`; `%LOCALAPPDATA%\TrendoWerkzeuge` nur lesen/kopieren; kein Claude-Echtlauf; kein Push nach main; kein Volltest.
**Am Ende:** Branch pushen, Bericht `tasks/T-0801-mathe-alt-rest.bericht.md`.
