# T-0796: Testserver und Attrappen nur auf 127.0.0.1 + zwei T-0794-Hinweise

**Ziel:** Kein Test und keine Attrappe lauscht außerhalb von 127.0.0.1, damit beim Volltest kein Windows-Firewall-Fenster erscheint. Dazu die zwei toten Zweige aus T-0794 aufräumen.
**Branch:** claude/T-0796-nur-lokal (Basis main fb52b3f59, 0.9.118)
**Freigabe:** Nutzer am 29./30.11.2026
**Dateien/Bereich:** Tests mit Servern/Attrappen, Test-Haken unter `src/Trendo.App` (isoliertes Testfenster), `MainWindow.ClaudeFallback.cs`, `MainWindow.Musik.cs`; neuer Wächter-Test.
**Fertig, wenn:**
- [x] Bestandsaufnahme mit Fundliste
- [x] Tests/Attrappen nur 127.0.0.1; Produktivcode fürs Heimnetz unverändert und begründet
- [x] Wächter-Test (Rot-Grün)
- [x] T-0794-Hinweise erledigt, T-0794-Tests grün
**Nicht tun:** Firewall, netsh, Registry, Admin; `requirements.yaml`; Version; TrendoOS/TrendoWerkzeuge; Claude-Echtlauf; Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0796-nur-lokal.bericht.md`.
