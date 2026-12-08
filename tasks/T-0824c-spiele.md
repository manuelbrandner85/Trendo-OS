# T-0824c: Klang & Tisch

Freigabe: 79 neue Studios (09.11.2026), Etappe „3D & Spiele“ (Ziel 0.9.141), Paket-Brief 0824, Paket c.

**Ziel:** zwei neue Studios mit echtem Kern, Speichern und Laden, Fremdformaten, KI-Aktion und Belegen.
**Branch:** claude/T-0824c-spiele von 3604e1e01. Nicht nach main, kein Merge, kein Release.
**Dateien/Bereich:** `src/Trendo.Core/Spiele/Klang/`, `src/Trendo.Core/Spiele/Brett/`, `MainWindow.Spielklang*.cs`, `MainWindow.Brettspiel*.cs`, gemeinsame Listen nur am Listenende, eigene Tests, Doku und Belege.

| Id | Programm | Schlüssel |
|---|---|---|
| STUDIO-GAMEAUDIO-01 | Spiel-Sound & Musik | `spielklang-programm` |
| STUDIO-BOARDGAME-01 | Brettspiele entwerfen | `brettspiel-programm` |

**Fertig, wenn:**
- [x] alle Mindestfunktionen beider Studios echt und getestet
- [x] Klänge als Samples gemessen, nichts abgespielt
- [x] Wahrscheinlichkeiten und Druckmaße gegen getrennt gerechnete Werte geprüft
- [x] KI-Aktion mit echtem Lauf gegen die lokale KI
- [x] Bilder unter `reports/T-0824c/bilder/`, jedes angesehen

**Nicht tun:** kein Volltest, keine Blender-, Godot- oder Unreal-Läufe, keine Inhalte bekannter Spiele.
**Am Ende:** Branch pushen, Bericht `tasks/T-0824c-spiele.bericht.md`.
