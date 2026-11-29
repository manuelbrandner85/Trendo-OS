# T-0794: Musik-Restpunkte aus T-0792

**Ziel:** „Ausprobieren“ Musik über die Grafikkarten-Warteschlange und unantastbar für andere Wege; angehaltenes Claude-Musikstück ehrlich melden; „Idee des Tages“ bleibt bei der Cover-Warnung sichtbar; Vorlesen-Stdin-Test mit großzügiger Schwelle.
**Branch:** claude/T-0794-musik-rest (Basis main b516b9563, 0.9.117)
**Freigabe:** Nutzer am 29.11.2026 („Ja, weiter“ zum nächsten Restlisten-Block)
**Dateien/Bereich:** `src/Trendo.App/MainWindow.Musik.cs`, `.Gpu.cs`, `.ClaudeFallback.cs`, `.MusikCover.cs`; Tests.
**Fertig, wenn:**
- [x] (1) Probe über GpuSlot("musik") mit Abbruch-Token; während einer Probe beendet kein anderer Weg den Musik-Server
- [x] (2) ACE-Step-Abbruch geprüft und belegt (kein Endpunkt) – Meldung sagt ehrlich, dass das Stück im Hintergrund zu Ende rechnet
- [x] (3) „Idee des Tages“ bleibt sichtbar, Warnung und „Cover abbrechen“ bleiben erreichbar
- [x] (4) Stdin-Test großzügig, Aussage unverändert
- [x] Rot-Grün-Tests
**Nicht tun:** `requirements.yaml`, Version, `neuerungen/` (nur Vorschlag), TrendoOS/TrendoWerkzeuge, Claude-Echtlauf, fremde Prozesse, Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0794-musik-rest.bericht.md`.
