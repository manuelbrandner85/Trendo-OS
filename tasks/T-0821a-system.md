# T-0821a: System – Speicher aufräumen, Autostart aufräumen, Systemprotokolle

**Ziel:** Drei neue System-Studios mit echtem Fachkern, Fremdformat-Weg, KI-Fachaktion und Profi-Oberfläche: Speicher aufräumen (`STUDIO-DISKCLEAN-01`), Autostart aufräumen (`STUDIO-AUTOSTART-01`), Systemprotokolle (`STUDIO-EVENTLOG-01`). Etappe 0.9.139 „System“.
**Branch:** claude/T-0821a-system
**Dateien/Bereich:**
- Fachkerne: `src/Trendo.Core/Sys/Aufraeumen/` (`Speicher.cs`, `Autostart.cs`, `Ereignisse.cs`, `SystemRechte.cs`), KI-Adapter `src/Trendo.Core/PromptAction/AufraeumAdapters.cs`
- Seiten: `src/Trendo.App/MainWindow.Speicher.cs`, `MainWindow.Autostart.cs`, `MainWindow.Ereignisse.cs`
- gemeinsame Listen nur mit Einträgen am Listenende (Programme, Studios, requirements.yaml, Studiobilder, `einfach-vorher-ausgeblendet.txt`)
- Tests `tests/Trendo.Core.Tests/T0821a*`, `tests/Trendo.App.Tests/T0821aAufraeumenUiTests.cs`
- Doku `docs/programme/{speicher,autostart,ereignisse}-programm/`, Kataloge `docs/spec/kataloge/`, Vorbild-Analysen `docs/claude/vorbilder/`, Belege `reports/T-0821a/`
- Render-Variable `TRENDO_SYS_DEMO` in `tools/Trendo.Render/Program.cs` (nur Testordner und Ersatz-Systeme)

**Fertig, wenn:**
- [ ] Speicher: Ordner einlesen (abbrechbar), Kachelkarte, groß/alt/doppelt (SHA-256), sichere Kategorien, Plan → Vorschau → Ja → Papierkorb mit Zurückholen, CSV und PDF; gesperrte Orte bleiben gesperrt
- [ ] Autostart: Run/RunOnce, Autostart-Ordner, Aufgaben, Dienste lesen mit Signatur; eigene Einträge aus/ein wie der Task-Manager (mit Sicherung und Wiederherstellen), fremde nur mit ehrlichem Windows-Weg; CSV und Vergleich (auch Autoruns-CSV)
- [ ] Systemprotokolle: System/Anwendung/Setup lesen, nach Art gruppieren, Filter, CSV und EVTX-Kopie, .evtx/.csv öffnen; nichts ändern
- [ ] je Studio KI-Fachaktion (Vorschau → „Ja, behalten“ → Rückgängig) mit echtem Lauf über die lokale KI
- [ ] je Studio Fremdformat geprüft (LibreOffice Calc, qpdf)
- [ ] Kinderprofil und Nicht-Verwalter ändern nichts; kein stilles Hochstufen
- [ ] Tests berühren nie das echte System (Schnittstelle mit Ersatz); Echtläufe nur lesend hinter Umgebungsvariable
- [ ] DeadButton grün, Bilder unter `reports/T-0821a/bilder/` selbst angesehen
- [ ] je Studio mindestens ein Test, der vorher rot war
- [ ] gezielte Tests grün (Zahlen in den Bericht), kein Volltest

**Nicht tun:** nichts am echten PC ändern (keine Registry-Schreibzugriffe, kein schtasks, kein Löschen außerhalb der Kopie); Claude nur über das Abo; nicht nach main, kein Merge, kein Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0821a-system.bericht.md`.
