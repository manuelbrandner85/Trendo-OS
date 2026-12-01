# T-0803: Mathe-Rest aus 0.9.122 (Ziel 0.9.123)

**Ziel:** offene Mathe-Punkte aus dem T-0801-Bericht: Meldung beim Ausmultiplizieren über 5000 Gliedern, Probe bei Hochzahlen über 4096, Speicher von `Polynom.Koeffizienten` bei riesigem Grad, winzige Sprünge im Graphen prüfen.
**Branch:** claude/T-0803-mathe-rest (Basis main f3f1937fa, 0.9.122)
**Freigabe:** Nutzer am 01.12.2026 („Entscheide selbst“ → Restpunkte aus 0.9.122)
**Dateien/Bereich:** `src/Trendo.Core/Wissen/Algebra.cs`, `MatheKern.cs`, `MatheGleichung.cs`; Tests. Nicht: T-0802 (`Cli.cs`, `MainWindow.ClaudeOperate.cs`, `ClaudeExtras.cs`, Wackler-Tests).
**Fertig, wenn:**
- [x] je Punkt ein Test, vorher rot wo möglich (`reports/T-0803/rot-gruen.txt`)
- [x] gezielte Läufe und `T0777` grün
**Nicht tun:** requirements.yaml, Version, `installer/neuerungen/`, `%LOCALAPPDATA%\TrendoOS`; kein Volltest, kein Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0803-mathe-rest.bericht.md`.
