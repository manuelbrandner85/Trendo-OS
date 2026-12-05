# T-0817: Testtempo – Volltest viel schneller, ohne Prüfung zu verlieren

**Ziel:** Der Volltest (App-Tests 79 min Wanduhr in 0.9.133) wird deutlich schneller; jede bisherige Prüfung bleibt und wird nachweislich noch rot.
**Branch:** claude/T-0817-testtempo
**Dateien/Bereich:** Testprojekt `tests/Trendo.App.Tests` (die langsamen Rundgang-Tests, T-0807), neue Skripte `tools/volltest.sh`, `tools/gezielt.sh`
(+ `tools/testgruppen.py`, `tools/gezielt.py`, `tools/testgruppen-seriell.txt`, `tools/testzeiten-app.tsv`), Doku `docs/testen/`. Kein Produktcode.
**Fertig, wenn:**
- [x] S1: Ursache der ~29 s je Neustart in T-0807 gemessen und behoben; Mutation zeigt, dass der Test weiter rot wird
- [x] S2: Seitenrundgänge (T0201, PathPickAudit, StudioClick, DeadButton, T0814Vorfrage, ClaudeBridge, EveryButton) schneller, Prüfungen 1:1, je eine Mutation rot
- [x] S3: `tools/volltest.sh` teilt App-Tests nach Dauer in 4–6 Prozesse, eine Zusammenfassung, Exitcode rot bei roter Gruppe; Probelauf auf Teilmenge
- [x] S4: `tools/gezielt.sh <basis>` wählt betroffene Testklassen + Wächter; Doku kurz auf Deutsch
- [x] umgebaute Klassen einzeln grün mit Zeit vorher/nachher; kein Volltest (macht die Hauptsitzung)
**Nicht tun:** Prüfungen löschen oder abschwächen, Produktverhalten ändern, Volltest ausführen.
**Am Ende:** Branch pushen, Bericht `tasks/T-0817-testtempo.bericht.md`.
