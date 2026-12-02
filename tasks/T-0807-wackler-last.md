# T-0807: Wackler unter Last

**Ziel:** Die vier Wackler aus Volltest/Katalog 0.9.124 (einzeln je 3× grün) ursächlich beheben, ohne Aussagen der Tests zu schwächen.
**Branch:** claude/T-0807-wackler-last (Basis main 7dfbde1ea, 0.9.124)
**Dateien/Bereich:**
- Punkt 1 Avalonia-Start: `tests/Trendo.App.Tests/UiTests.cs` (TestApp), `tests/Trendo.App.Tests/FensterAufraeumen.cs`, `src/Trendo.App/UiThread.cs` und die Fremd-Thread-Stellen in `src/Trendo.App/MainWindow.{ClaudeExtras,FreePort,PhoneRemote,ProgGameEngines,PromptAction,Spec09Scan,Stammbaum}.cs`; neue Tests `T0807AvaloniaStart_Ui`, `T0807DispatcherWaechter`
- Punkt 2 GC-Pausen: `src/Trendo.Core/W6/CncCam.cs` (nur Allokationen, gleicher G-Code), `tests/Trendo.Core.Tests/Lastmessung.cs`, `tests/Trendo.Core.Tests/DxfWohnungFraesenFix5Tests.cs` (nur `Many_circles_fast`); neuer Test `T0807LastGc`
- Punkt 3 Blender M3: `tests/Trendo.Core.Tests/BlenderLinkTests.cs` (nur Warten)
- Punkt 4 GitHub-Bremse: neu `src/Trendo.Core/GitHubBremse.cs`, `src/Trendo.App/MainWindow.W4Oss.cs` (`OssSearchHttp`), `tests/Trendo.App.Tests/W4OssUiTests.cs` (`Live`); neuer Test `T0807GitHubBremse`

**Fertig, wenn:**
- [x] Punkt 1: Ursache nachgestellt (Rot auf main), behoben (Grün), Reproduktion protokolliert
- [x] Punkt 2: Allokationen vorher/nachher gemessen und im Programm gesenkt; fremde GC-Pausen begründet eingerechnet, MaxFaktor 4 bleibt, Rückschritt bleibt rot
- [x] Punkt 3: Warten ereignisbasiert bzw. lastfest, Aussage erhalten, kein echtes Blender
- [x] Punkt 4: echte Bremse → `Assert.Skip` mit Grund; kaputte Antwort/anderes 403 bleibt rot; 429 und Wartezeit verständlich; Test mit lokalem Server 127.0.0.1
- [x] gezielte Läufe + `T0777StilleTests`, kein Volltest

**Nicht tun:** Programmdateien von T-0806 (Kontextmenü Brief, Dateibaum), `requirements.yaml`, Version, Merge, Release, Volltest.
**Am Ende:** Branch pushen, Bericht `tasks/T-0807-wackler-last.bericht.md`.
