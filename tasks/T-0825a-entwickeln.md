# T-0825a: Programme

Freigabe: 79 neue Studios (09.11.2026), Etappe „Entwickeln“ (Ziel 0.9.142), Paket-Brief 0825, Paket a.

**Ziel:** vier neue Studios mit echtem Kern, echten Bauläufen, Exporten, KI-Aktion und Belegen.
**Branch:** claude/T-0825a-entwickeln von f817b6a02. Nicht nach main, kein Merge, kein Release.
**Dateien/Bereich:** `src/Trendo.Core/Entwickeln/`, `MainWindow.Entwickeln.cs`, `MainWindow.Konsole*.cs`, `MainWindow.Installer*.cs`, `MainWindow.Addon*.cs`, `MainWindow.Desktopapp*.cs`, gemeinsame Listen nur am Listenende, eigene Tests, Doku und Belege.

| Id | Programm | Schlüssel |
|---|---|---|
| STUDIO-DESKTOPAPP-01 | Desktop-Programme | `desktopapp-programm` |
| STUDIO-INSTALLER-01 | Installer bauen | `installer-programm` |
| STUDIO-CLI-01 | Kommandozeilen-Programme | `kommandozeile-programm` |
| STUDIO-ADDON-01 | Plugins & Add-ons bauen | `addon-programm` |

**Fertig, wenn:**
- [x] alle Mindestfunktionen der vier Studios echt und getestet
- [x] jede Vorlage wirklich gebaut und gelaufen, wo das Werkzeug da ist
- [x] Fremdes startet nie von selbst, eigener Code nur durch die Person
- [x] KI-Aktion je Studio mit echtem Lauf gegen die lokale KI
- [x] Bilder unter `reports/T-0825a/bilder/`, jedes angesehen

**Nicht tun:** kein Volltest, nichts installieren, nichts veröffentlichen.
**Am Ende:** Branch pushen, Bericht `tasks/T-0825a-entwickeln.bericht.md`.
