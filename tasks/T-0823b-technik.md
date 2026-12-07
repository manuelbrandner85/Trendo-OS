# T-0823b: Elektronik & Werkstatt

**Ziel:** Zwei neue Studios als vollwertige Programme: Mikrocontroller (STUDIO-MCU-01) und Werkstatt & Holzbau (STUDIO-WOODWORK-01).
**Branch:** claude/T-0823b-technik
**Dateien/Bereich:** `src/Trendo.Core/Technik/{Mcu,Holz}`, `MainWindow.Mikrocontroller.cs`, `MainWindow.Holzbau.cs`, Registrierung, Tests, Doku
**Fertig, wenn:**
- [x] Boards mit Quellen, Pin-Planer mit Konfliktprüfung, Sketch, Arduino-Ordner hin und zurück
- [x] Übersetzen mit arduino-cli als getrenntem Programm; Hochladen und Monitor nur nach Ja der Person
- [x] Möbel, Stückliste, geprüfter Zuschnitt, Verbindungen, Einkauf, PDF/CSV/DXF
- [x] KI-Fachaktion je Studio mit Echtlauf der lokalen KI
- [x] gezielte Tests grün (Zahlen im Bericht), kein Volltest
**Nicht tun:** echte Boards flashen, serielle Anschlüsse öffnen, arduino-cli mitliefern, nach main mergen
**Am Ende:** Branch pushen, Bericht `tasks/T-0823b-technik.bericht.md`.
