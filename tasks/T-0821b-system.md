# T-0821b: System – Bluetooth, Drucker & Scanner, Fernzugriff

**Ziel:** Drei neue System-Studios mit echtem Fachkern, Fremdformat-Weg, KI-Fachaktion und Profi-Oberfläche: Bluetooth (`STUDIO-BLUETOOTH-01`, `bluetooth-programm`), Drucker & Scanner (`STUDIO-PRINTSCAN-01`, `druckscan-programm`), Fernzugriff (`STUDIO-REMOTE-01`, `fernzugriff-programm`).
**Branch:** claude/T-0821b-system (Basis main 957c0ea26)
**Dateien/Bereich:**
- Fachkerne: `src/Trendo.Core/Sys/Geraete/` (`BluetoothStudio.cs`, `DruckScan.cs`, `Fernzugriff.cs`, `GeraeteGemeinsam.cs`), KI-Adapter `src/Trendo.Core/PromptAction/GeraeteAdapters.cs`
- Seiten: `src/Trendo.App/MainWindow.Bluetooth.cs`, `MainWindow.DruckScan.cs`, `MainWindow.Fernzugriff.cs`, gemeinsame Helfer `MainWindow.GeraeteStudios.cs`, TCP-Probe `FernTcpProbe.cs` (QA-019: kein Netz im Kern)
- gemeinsame Listen nur mit Einträgen am Listenende (Programme, Studios, Teams, Profile, requirements.yaml, Studiobilder, Matrix, `.gitattributes`, `ClaudeActions.PlattenKnoepfe`)
- gemeinsamer KI-Planer `src/Trendo.Core/Programs/Assist.cs`: doppeltes Feld in der KI-Antwort wird verworfen statt abzustürzen
- Tests `tests/Trendo.Core.Tests/T0821bGeraeteTests.cs`, `tests/Trendo.App.Tests/T0821bGeraeteUiTests.cs`, Tabellenzeilen in `T0813ZustimmungAbdeckungTests.cs`
- Doku `docs/programme/{bluetooth,druckscan,fernzugriff}-programm/`, Kataloge `docs/spec/kataloge/STUDIO-{BLUETOOTH,PRINTSCAN,REMOTE}-01_KATALOG.md`, Vorbilder `docs/claude/vorbilder/`, Belege `reports/T-0821b/`
- Ansicht für Bilder: `TRENDO_GT_DEMO` in `tools/Trendo.Render/Program.cs`

**Fertig, wenn:**
- [x] Bluetooth: gekoppelte und sichtbare Geräte lesen, koppeln/entkoppeln nur nach Plan → Vorschau → Ja, Fehlersuche in fester Reihenfolge, CSV/JSON, Import aus `Get-PnpDevice`
- [x] Drucker & Scanner: Drucker und Warteschlangen lesen, Standarddrucker, Testseite, Auftrag abbrechen, Fehlersuche, Scan über WIA, Bilder als Seiten, PDF
- [x] Fernzugriff: Verbindungen anlegen, speichern, laden; .rdp und SSH-config lesen und schreiben mit Prüfung; Verbinden mit mstsc/ssh nach Ja; „Dieser PC“ nur anzeigen
- [x] je Studio KI-Fachaktion (Vorschau → „Ja, behalten“ → Rückgängig) mit echtem Lauf über die lokale KI (qwen3:14b)
- [x] Eingriffe am System löst nur die Person aus: Claude und KI werden abgelehnt (`PlattenKnoepfe`, `GtKiSperre`), Kinderprofile `rbac.denied`
- [x] Werte gehen nie als Text in PowerShell-Skripte (Base64), Adressen/Kennungen ohne Zeilenumbruch, Argumente als Liste
- [x] DeadButton grün, Bilder unter `reports/T-0821b/bilder/` selbst angesehen
- [x] je Studio mindestens ein Test, der vorher rot war (`reports/T-0821b/rot/README.md`)
- [x] Katalog mit Version „0.9.139“, nur die drei eigenen Einträge

**Nicht ändern am echten PC:** kein Koppeln, kein Druck, kein Scan, kein RDP-Einschalten, keine Firewall. Tests laufen gegen Test-Ersatz; Echtläufe sind nur lesend und hinter `Assert.Skip` plus Umgebungsvariable.
