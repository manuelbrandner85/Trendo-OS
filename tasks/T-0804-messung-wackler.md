# T-0804: Messung und Wackler

**Ziel:** Lastmessung erfasst Lastspitzen während der Messung, Podcast-Wackler klären, LibreOffice-Testbeobachtung ereignisbasiert statt abtastend.
**Branch:** claude/T-0804-messung-wackler (Basis main e61497c66, 0.9.123)
**Dateien/Bereich:**
- `tests/Trendo.Core.Tests/Lastmessung.cs`, `tests/Trendo.Core.Tests/Lastvergleich.cs` (Messen über Lastmessung)
- `tests/Trendo.Core.Tests/T0776FremdnachlaufTests.cs` (nur `T0776_LoKopie.Run` und neue Klasse `JobBeobachter`)
- neue Tests `T0804Lastmessung`, `T0804LoBeobachtung`

**Fertig, wenn:**
- [x] Punkt 1: Lastspitze nur während der Messung wird erfasst (Rot-Grün), ein echter Rückschritt bleibt rot, MaxFaktor 4 bleibt
- [x] Punkt 2: Podcast-Tests unter Last gelaufen, Ergebnis mit Messprotokoll
- [x] Punkt 3: kurzlebige Kindprozesse werden per Ereignis erfasst (Rot-Grün), echte LibreOffice-Läufe grün
- [x] gezielte Läufe + T0777, kein Volltest

**Nicht tun:** Bereiche von T-0805 (BlenderLink, KreativStudios4, ClaudeChat, T-0775/T-0777-Reste), `requirements.yaml`, Version, Merge, Release, Produktcode ohne Anlass.
**Am Ende:** Branch pushen, Bericht `tasks/T-0804-messung-wackler.bericht.md`.
