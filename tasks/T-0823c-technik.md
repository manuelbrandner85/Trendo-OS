# T-0823c: Garten und Renovieren

Freigabe: 79 neue Studios (09.11.2026), Etappe „Technik“ (Ziel 0.9.140), Paket-Brief 0823, Paket c.

**Ziel:** zwei neue Studios mit echtem Kern, Speichern und Laden, Fremdformat, KI-Aktion und Belegen.
**Branch:** claude/T-0823c-technik von e789c1610. Nicht nach main, kein Merge, kein Release.
**Dateien/Bereich:** `src/Trendo.Core/Haus/`, `src/Trendo.App/HausCanvas.cs`, `MainWindow.Garten.cs`, `MainWindow.Renovieren.cs`, gemeinsame Listen nur am Listenende, eigene Tests, Doku und Belege.

| Id | Programm | Schlüssel | Kern |
|---|---|---|---|
| STUDIO-GARDEN-01 | Garten planen | `garten-programm` | `Garten.cs`, `GartenKatalog.cs` |
| STUDIO-RENOVATE-01 | Renovieren & Material | `renovieren-programm` | `Renovieren.cs` |

**Fertig, wenn:**
- [x] Fachkern mit Speichern und Laden, jede Formel mit Quelle und Stand im Programm
- [x] je Rechenweg mindestens zwei Beispiele geprüft
- [x] Fremdformate mit fremden Programmen geprüft (ICS, CSV, PDF, SVG)
- [x] KI-Aktion mit echtem Lauf gegen die lokale KI
- [x] Menüleiste statt Knopfleiste, keine tote Taste
- [x] Bilder unter `reports/T-0823c/bilder/`, jedes angesehen
- [x] je Studio ein Test, der vorher rot war

**Nicht tun:** kein Volltest, keine Preise erfinden, keine Werte aus kostenpflichtigen Normen, keine Anleitung für Strom, Gas, Heizung oder tragende Teile.
**Am Ende:** Branch pushen, Bericht `tasks/T-0823c-technik.bericht.md`.
