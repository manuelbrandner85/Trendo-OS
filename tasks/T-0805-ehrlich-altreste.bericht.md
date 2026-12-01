# Bericht T-0805: Ehrliche Meldungen und Altreste

Zweig `claude/T-0805-ehrlich-altreste`, Basis main `e61497c66` (0.9.123). Version, `installer/neuerungen/` und `requirements.yaml` unverändert. Kein Blender gestartet, `C:\tools\blender-mcp-1.0.1` nicht angefasst, kein Claude-Echtlauf, keine API.

## Punkte

### 1. BlenderLink ohne Transport
- **Befund**: `BlenderBridge.W` warf `InvalidOperationException("Kein Transport zur Blender-Brücke gesetzt …")`. Rot-Lauf auf main: `EnsureAsync` endet mit genau dieser Ausnahme. Sie ist bei Aufrufern kein erwarteter Fehler und schlägt bis in die Oberfläche durch.
- **Änderung** (`BlenderLink.cs`):
  - Ohne `IBlenderWire` meldet `EnsureAsync`/`ReconnectAsync` den Zustand **„getrennt“** mit dem Text `BlenderBridge.OhneTransport`: „Blender ist getrennt: Trendo hat gerade keinen Verbindungsweg zur Blender-Brücke … Was tun: Trendo neu starten; hilft das nicht, Trendo über „Zusatzprogramme“ reparieren.“
  - Es wird **nichts gestartet**; ein Blender ohne Weg zur Brücke wäre nicht bedienbar.
  - `RunAsync` meldet wie bei jedem nicht bedienbaren Zustand eine `BlenderLinkException` mit diesem Text.
  - `ListeningAsync` liefert false.
  - `ExecuteAsync`/`FreePort` werfen die bekannte `BlenderBridgeException` mit dem Text.
  - Der Herzschlag setzt „getrennt“.
- Neuverbinden und Lebenszeichen sind mit Transport unverändert. Der Transport bleibt hinter `IBlenderWire`, TCP nur in der App (QA-019).
- **Test**: `T0805BlenderOhneTransportTests.Ohne_transport_getrennt` (eigene Sammlung ohne Parallelität, weil `BlenderBridge.Wire` global ist; alter Wert wird zurückgesetzt). Prüft Zustand, „Was tun“, `RunAsync`, `ListeningAsync`, `ExecuteAsync` und dass kein Blender gestartet wurde. Vorher rot.

### 2. „✕ Exit 0“
- **Befund**: `MainWindow.KreativStudios4.cs:231` (Code mit KI, Tests ausführen) zeigte bei Exit 0 mit unvollständiger Ausgabe (T-0802: `Cli.Result.Incomplete`) „✕ Exit 0“.
- **Weitere Stellen mit `r.Exit` im Fehlertext**:
  - `MainWindow.CodeAiKi.cs:221` (Tests mit KI)
  - `MainWindow.CodeEditor.cs` 276/289/297/299 (Terminal, Tests, Ausführen, Bauen)
  - `CleanRoomRequirements.cs:163` (Testlauf)
  - `DevBuild.cs` 435/496/503 (Verpacken, Startprobe)
- **Änderung**: neu `Cli.Grund(Result)`: bei unvollständiger Ausgabe `Cli.IncompleteText`, sonst „Exit N“. Alle genannten Stellen nutzen es. Bei Erfolg steht weiter „Exit 0“.
- **Test**: `T0805Ehrlich_Ui.Unvollstaendig_nie_exit0`: echter Klickweg in „Code mit KI“, das Testprogramm ist nachgebildet (Exit 0, unvollständig). Die Meldung beginnt mit „✕“, nennt „unvollständig“ und nie „Exit 0“. Vorher rot („✕ Exit 0“).

### 3. `ClaudeChat.cs:408` – „seite_lesen“ im Prompt
- **Befund**: Der Prompt verwies Claude bei mehr als 400 Knöpfen auf das Werkzeug „seite_lesen“, sobald kein Limit aktiv war (`!CLimit.Active`). Das Werkzeug gibt es aber nur über die Trendo-Brücke. Sie öffnet `ClaudeBridgeOpen` nur bei „Claude arbeitet ohne Klicks“ und nur, wenn der Start gelingt. Gemeint war die Brücken-Bedingung (T-0802 K4: „ohne Claude-Werkzeuge kein Verweis auf seite_lesen“).
- **Änderung**:
  - Der Prompt verweist nur bei „kein Limit **und** ohne Klicks“ auf „seite_lesen“.
  - Öffnet die Brücke trotzdem nicht (`bridged == false`), wird der Abschnitt vor dem Lauf durch die Fassung ohne Werkzeug ersetzt („hier nicht aufgeführt – beschreibe dem Nutzer, welchen Knopf er drücken soll“).
- **Test**: `T0805Ehrlich_Ui.Prompt_ohne_bruecke_ohne_seite_lesen`: 520 Knöpfe, „ohne Klicks“ aus, Claude nachgebildet. Der Prompt enthält „Weitere Knöpfe“ und „hier nicht aufgeführt“, aber nicht „seite_lesen“. Vorher rot.
- Kein Claude-Echtlauf, keine API.

### 4. Offene Punkte aus T-0775 und T-0777
Die Kürzel „N1–N3“ und „a/b“ stehen in keinem Bericht im Repo. Ich habe die Listen „Offene Punkte“ und „Nicht geprüft“ in `tasks/T-0775-claude-echtlauf.bericht.md` und `tasks/T-0777-ehrlich-katalog.bericht.md` in ihrer Reihenfolge abgearbeitet. Die Zuordnung zu N1–N3 bzw. a/b ist meine Annahme.

**T-0775:**

| Punkt (Zitat) | Ergebnis |
|---|---|
| N1 „Rechtsklick im Brief weiter offen“ | **nicht behoben, begründet**: braucht ein eigenes Kontextmenü auf der Brief-Vorschau (Bedienung, Abnahmekriterium 6). Das ist eine Oberflächen-Erweiterung im Brief-Studio und gehört nicht zu „ehrliche Meldungen“; Vorschlag für ein Büro-Paket. Die Textfelder haben das Standard-Menü (Ausschneiden, Kopieren, Einfügen). |
| N2 „Kontextmenü im Dateibaum von Code mit KI (Rang 2)“ | **nicht behoben, begründet**: wie N1 eine neue Bedienfunktion, nicht Teil dieses Pakets. |
| N3 „Auf dem Brückenweg erscheint der Text [hinweis] nicht“ / Echtlauf-Punkte | **nicht behoben, begründet**: Auf dem Brückenweg setzt Claude das Dokument direkt (`dokument_setzen`), es gibt keine Vorschau, in der der Hinweis stehen könnte. Prüfen ließe es sich nur mit einem Claude-Echtlauf, und der ist ausgeschlossen. |

**T-0777:**

| Punkt (Zitat) | Ergebnis |
|---|---|
| a) „`requirements.yaml` führt SYS-04, SYS-07, CORE-04, X-08 weiter als PC_VERIFIED“ | **nicht behoben, begründet**: `requirements.yaml` ist gesperrt; ändern darf nur der Nutzer oder ein ausdrücklich freigegebener Auftrag. Die Anzeige ist seit T-0777 über `StatusRules.EffectiveTest` bereits ehrlich. |
| b) „Viele reine `if (!OperatingSystem.IsWindows()) return;`-Schalter in Kern-Tests bleiben (unter Linux still bestanden)“ | **behoben**: 62 Stellen in 31 Testdateien (Kern und App) melden jetzt „übersprungen – nur unter Windows prüfbar“: Kern `Ueberspringen.Weil`, App `Assert.Skip`. Neuer Wächter `T0777StilleTests.No_silent_os_gate` prüft den Anfang jedes Fact/Theory-Tests. Er war vorher rot („62 still bestehende Betriebssystem-Schalter“). Unter Windows ändert sich nichts. |
| „Mods für eigene Spiele weiter unklar“, „Übersicht studios: zwei goldene Knöpfe“ | **nicht behoben**: nicht Teil des Pakets (Produktentscheidung bzw. Gestaltung). |

## Rot-Grün (`reports/T-0805/rot-gruen.txt`)
- Rot gegen main `e61497c66`, nur mit den neuen bzw. erweiterten Testdateien:
  - Kern: `No_silent_os_gate` rot (62 Fundstellen), `Ohne_transport_getrennt` rot (InvalidOperationException).
  - App: 2 von 2 rot („✕ Exit 0“, „seite_lesen“ im Prompt).
- Grün auf dem Zweig: alle 4.

## Gezielte Läufe
- Build `Trendo.sln` Release: 0 Fehler.
- **Kern** (alle Klassen der 31 geänderten Testdateien, dazu T0805, T0777, BlenderLink, BlenderBridge, Cli, DevBuild, CleanRoom): 413 Tests, 410 bestanden, 2 übersprungen, 1 Fehler.
  - Der Fehler war `T-0754: Echter Windows-Papierkorb …`, ein Echtlauf mit dem echten Papierkorb während paralleler Last. Einzeln wiederholt: bestanden.
  - Die Änderung dort betrifft nur den Linux-Schalter; unter Windows läuft derselbe Code.
- **App** (T0805Ehrlich_Ui, KreativStudios4_Ui, ClaudeOperate_Ui, T0802ClaudePlanUi, ClaudeChat_Ui, StudioMcp_Ui, BlenderLink_Ui, CodeEditor_Ui und die Klassen der geänderten App-Testdateien): **52 Tests, 0 Fehler**.
- `T0777StilleTests` grün. Kein Volltest.

## Abnahmekriterien
Nicht Teil des Pakets: 1–5 **NICHT GETESTET**. 6 (Bedienung): **NICHT GETESTET**, nur Meldungen geändert.

## Offene Punkte
- T-0775 N1–N3 und T-0777 a: siehe Tabelle (begründet).
- Der Papierkorb-Echtlauf (T-0754) kann unter paralleler Last wackeln.

## Vorschlag für `neuerungen/0.9.124.md`
- Blender: Fehlt Trendo der Verbindungsweg zur Blender-Brücke, steht jetzt „getrennt“ mit „Was tun“ statt einer Fehlermeldung aus dem Inneren.
- Code mit KI und Software-Studio: Bleibt die Ausgabe eines Programms unvollständig, nennt Trendo den Grund statt „✕ Exit 0“.
- Claude verweist nur dann auf seine Trendo-Werkzeuge, wenn sie in diesem Lauf wirklich da sind.
- Tests, die nur unter Windows gehen, melden auf anderen Systemen ehrlich „übersprungen“.

## Berührte Dateien
- `src/Trendo.Core/BlenderLink.cs`, `src/Trendo.Core/Cli.cs`, `src/Trendo.Core/DevBuild.cs`, `src/Trendo.Core/CleanRoomRequirements.cs`
- `src/Trendo.App/MainWindow.KreativStudios4.cs`, `MainWindow.CodeAiKi.cs`, `MainWindow.CodeEditor.cs`, `MainWindow.ClaudeChat.cs`
- Tests:
  - neu `tests/Trendo.Core.Tests/T0805EhrlichTests.cs` und `tests/Trendo.App.Tests/T0805EhrlichUiTests.cs`
  - erweitert `tests/Trendo.Core.Tests/T0777StilleTestsTests.cs`
  - 31 Testdateien nur in der Zeile mit dem Betriebssystem-Schalter (Liste: `git diff --stat`)
- `reports/T-0805/rot-gruen.txt`, `tasks/T-0805-ehrlich-altreste.md`, dieser Bericht

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS
- Verwendete Sprachen: C# (.NET 10, Avalonia)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: kleine Korrekturen an Meldungen und Tests in bestehendem C#-Code.
- Durchgeführte Tests: siehe oben.
- Gemessene Verbesserungen: keine Leistungsänderung.
- Offene Probleme: siehe oben.

## Korrekturrunde (Kann-Punkte der Gegenprüfung)

Neuer Commit auf demselben Zweig, kein force.

- **K1 – CA1416:** Seit der Umstellung von `return` auf `Ueberspringen.Weil`/`Assert.Skip` erkannte der Analyzer die Betriebssystem-Schranke nicht mehr; `[DoesNotReturn]` zählt für CA1416 nicht.
  - Jetzt steht überall `if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("…"); return; }` bzw. `{ Assert.Skip("…"); return; }` (62 Stellen, 31 Dateien).
  - Der Wächter `No_silent_os_gate` lässt das zu, meldet aber weiter `… return;` und `… { return; }` ohne Meldung als still.
  - **Build-Warnungen CA1416** (vollständiger Neuaufbau `--no-incremental`, eindeutige Zeilen): **vorher 35, nachher 17**.
  - Die übrigen 17 liegen in nicht umgestellten Stellen und waren schon vorher da: `T0782Gegenpruefung2Tests` und `T0782GegenpruefungTests` (Skip über das Attribut `PyFact`), `T0757RestpunkteTests.NotDefault` (Registry-Hilfsmethode).
- **K2 – „(Exit 0)“ bei roten Tests:** neu `Cli.Zusatz(r)`, leer bei Exit 0 ohne Unvollständigkeit, sonst „ (Exit N)“ bzw. der Grund. Damit zeigen `MainWindow.CodeAiKi.cs:221` und `MainWindow.CodeEditor.cs:289` „✕ Tests nicht bestanden: …“ ohne „(Exit 0)“. Test `T0805CliZusatzTests.Zusatz`.
- **K4 – Herzschlag ohne Transport:** `T0805BlenderOhneTransportTests.Herzschlag_ohne_transport_getrennt`. Ablauf: Verbunden mit einem nachgebildeten offenen Blender, Herzschlag aktiv, dann fällt der Transport weg. Der Zustand wird „getrennt“ mit „Was tun“, es wird nichts gestartet.
  - Ein Rot-Lauf gegen main ist **nicht gelaufen**: die Testdatei nutzt jetzt das neue `Cli.Zusatz` und übersetzt dort nicht.
  - Per Code-Lesen: Auf main fing der Herzschlag die `InvalidOperationException` nur ins Protokoll ab, der Zustand blieb „verbunden“.
- **Läufe:** siehe `reports/T-0805/rot-gruen.txt`, Abschnitt „Korrekturrunde“.

Geänderte Dateien: `src/Trendo.Core/Cli.cs`, `src/Trendo.App/MainWindow.CodeAiKi.cs`, `src/Trendo.App/MainWindow.CodeEditor.cs`, `tests/Trendo.Core.Tests/T0777StilleTestsTests.cs`, `tests/Trendo.Core.Tests/T0805EhrlichTests.cs`, die 31 Testdateien mit Betriebssystem-Schalter (nur diese Zeile), `reports/T-0805/rot-gruen.txt`, dieser Bericht.
