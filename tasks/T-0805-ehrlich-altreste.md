# T-0805: Ehrliche Meldungen und Altreste (Ziel 0.9.124)

**Ziel:** BlenderLink ohne Transport meldet „getrennt“ statt Ausnahme; nie „✕ Exit 0“ bei unvollständiger Ausgabe; Claude-Prompt verweist nur mit offener Brücke auf „seite_lesen“; offene Punkte aus T-0775/T-0777.
**Branch:** claude/T-0805-ehrlich-altreste (Basis main e61497c66, 0.9.123)
**Freigabe:** Nutzer am 01.12.2026 („Entscheide selbst“ nach 0.9.123)
**Dateien/Bereich:** `BlenderLink.cs`, `Cli.cs`, `DevBuild.cs`, `CleanRoomRequirements.cs`, App `KreativStudios4`, `CodeAiKi`, `CodeEditor`, `ClaudeChat`; Testquellen mit Betriebssystem-Schaltern. Nicht: T-0804 (`Lastmessung.cs`, `Lastvergleich.cs`, Podcast-Tests, LibreOffice-Testbeobachtung).
**Fertig, wenn:**
- [x] je Punkt ein Test, vorher rot (`reports/T-0805/rot-gruen.txt`)
- [x] gezielte Läufe und `T0777StilleTests` grün
**Nicht tun:** requirements.yaml, Version, Blender starten, `C:\tools\blender-mcp-1.0.1`, Claude-Echtlauf, API, Volltest, Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0805-ehrlich-altreste.bericht.md`.
