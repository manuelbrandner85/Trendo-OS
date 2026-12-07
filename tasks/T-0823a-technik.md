# T-0823a: Technik – Haus & Netz

**Ziel:** Drei neue Studios im Bereich „Technik & Fachgebiete“ mit echtem Fachkern, Dateiwegen, KI-Fachaktion und eigener Oberfläche: Heimautomation (`STUDIO-SMARTHOME-01`, `heimautomation-programm`), Heizung & Energie (`STUDIO-HEATING-01`, `heizung-programm`), Netzwerk planen (`STUDIO-NETPLAN-01`, `netzplan-programm`).
**Branch:** claude/T-0823a-technik (Basis e789c1610 = 0.9.139)

**Dateien/Bereich:**
- Kern `src/Trendo.Core/Haus/`, KI-Adapter `src/Trendo.Core/PromptAction/HausAdapters.cs`
- Seiten `src/Trendo.App/MainWindow.{Heimautomation,Heizung,Netzplan,HausStudios}.cs`, `NetzplanCanvas.cs`, `ProbelaufAchse.cs`, Verbindung `HeimNetz.cs` (QA-019: kein Netz im Kern)
- gemeinsame Listen nur mit eigenen Einträgen
- Tests `T0823aHausTests.cs`, `T0823aHausUiTests.cs`; Belege `reports/T-0823a/`

**Fertig, wenn:**
- [x] je Studio 8 bis 15 Funktionen mit Test (`docs/spec/kataloge/`)
- [x] jede Formel mit Quelle und Stand, je Rechenweg mindestens zwei Tests
- [x] Schalten nur durch die Person nach Vorschau und Ja; Claude, KI und Kinderprofil abgelehnt
- [x] je Studio KI-Fachaktion mit Echtlauf über die lokale KI
- [x] Bilder selbst angesehen, Katalog-Einträge 0.9.140 grün

**Nicht tun:** keine echten Geräte schalten, kein Netz durchsuchen, kein Volltest, nichts nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0823a-technik.bericht.md`.
