# T-0825d: Exporte, Dateiabgleich, Sicherung, Meldungsfeld

**Ziel:** Exportieren ersetzt nichts, Verschobenes wird verschoben, Sicherungen schreiben auf Wunsch nur Geändertes, lange Meldungen sind lesbar.
**Branch:** claude/T-0825d-system (Basis f817b6a02)
**Dateien/Bereich:** Export in der Programm-Hülle, `src/Trendo.Core/Sys/Sichern`, Seiten Abgleich und Datensicherung, Programmkopf
**Fertig, wenn:**
- [x] Exporte bekommen eine Nummer, auch mehrere Dateien gemeinsam und bei gleichzeitigen Läufen
- [x] eindeutig Verschobenes wird auf der anderen Seite verschoben, mit Vorschau und Zurücknehmen
- [x] jeder Stand bleibt für sich vollständig, alte Stände bleiben lesbar, Messung liegt vor
- [x] Meldungsfeld nutzt den freien Platz, voller Text beim Zeigen und per Tastatur
- [x] gezielte Tests, je Punkt ein Rot-Nachweis
**Nicht tun:** Rechtekern lockern, nach main, Release, Volltest.
**Am Ende:** Branch pushen, Bericht `tasks/T-0825d-system.bericht.md`.
