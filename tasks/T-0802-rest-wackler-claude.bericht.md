# Bericht T-0802: Restwackler, Claude-Plan-Rest, Cli-Exit

**Auftrag:** `tasks/T-0802-rest-wackler-claude.md` (Auswahl des Nutzers 01.12.2026 „Entscheide selbst“ → Restpunkte aus 0.9.122).
**Basis:** main f3f1937fa (0.9.122). Version nicht geändert.
**Branch:** `claude/T-0802-rest-wackler-claude`. Gearbeitet in einer eigenen frischen Kopie im Temp-Ordner, nach dem Push gelöscht.

## A – Restliche Wackler

Rot-Läufe unter künstlichem Thread-Pool-Hunger nutzen `T0800Wackler.Hunger` (jetzt `internal`). Lastläufe nutzen 32 eigene Rechenprozesse, die per Zeitgrenze von selbst enden.

| Test | Ursache (Code-Stelle) | Änderung | Beleg |
|---|---|---|---|
| `T0782_Gegenpruefung.M3_output_flood` | `LernSandbox.TailReader.Start` las die Pipe über `Task.Run`. Unter Pool-Last begann das Lesen nicht. Die Ausgabegrenze griff nie, Python hing an der vollen Pipe bis zur Zeitgrenze. | `TailReader` liest auf einem eigenen Thread (`TaskCreationOptions.LongRunning`). | `T0802Wackler.Lernsandbox_flut_unter_last` mit echtem Python im Container. Alter Code **rot** (20 s, Zeitgrenze statt Ausgabegrenze), neuer grün (0,3 s). |
| `T0782_Gegenpruefung2.M4_registry_storage` („String "" … REG 0“) | gleiche Stelle (`TailReader`): leere Ausgabe, wenn das Lesen erst nach dem Lauf drankam | wie oben | `Lernsandbox_ausgabe_unter_last`: grün mit neuem **und** altem Code. Bei kleiner Ausgabe übernimmt `Task.Wait` das Lesen selbst. Rot unter Volllast war hier **nicht reproduzierbar**. Die Ursache ist aus dem Code belegt, die Behebung ist dieselbe wie bei M3. |
| `T0766_Gegenpruefung2.N11_names` | (a) Feste Grenze 2 s für zwei Junction-Läufe, unabhängig von der Rechnerlast. (b) `ExtensionSandbox.CompileAsync` übersetzte über `Task.Run`; unter Pool-Last startete das Übersetzen etwa 1 s später. | (a) Vergleichsmessung im selben Lauf: zwei gewöhnliche abgewiesene Läufe desselben Moduls. Die Grenze ist max(2 s, 2 × Vergleich). Unbelastet bleibt sie 2 s. (b) Übersetzen auf eigenem Thread. Fehlt `mklink /J`, meldet der Test das jetzt als echtes Überspringen statt still. | Lastlauf neu: Junction 279 ms, Vergleich 331 ms, Grenze 2000 ms. Alter Test unter Last grün, Rot also **nicht reproduziert**. `Erweiterung_uebersetzen_unter_last`: alt 1,0 s, neu 0,0 s, beide grün. |
| `T0747_FixGegenpruefung.Big_dxf_fast` (14,2 s > 8 s) | Feste Grenzen 8 s/3 s (`DxfWohnungFraesenFixTests.cs`) | Neu `tests/Trendo.Core.Tests/Lastvergleich.cs`: feste Rechenarbeit (400 000 Zahlen sortieren) direkt vor und nach der gemessenen Arbeit. Lastfaktor = max(1, langsamere Vergleichsmessung / 80 ms Nominal). Grenze = 8 s bzw. 3 s × Lastfaktor. Unbelastet gilt die Grenze unverändert. | Lastlauf neu: Import 2290 ms bei Lastfaktor 1,57, Konturen 230 ms bei Lastfaktor 2,39. Alter Test unter Last grün (2312 ms), Rot also **nicht reproduziert**. Nominal gemessen: 70,9–88,5 ms, Median 77 ms. |
| Podcast-Wackler | **Nicht zugeordnet.** Ohne Fehlerzeile aus dem Volltest war kein Podcast-Test eindeutig. `T0697ComicPodcastUi` nimmt im Testmodus synchron auf (Ersatz-Mikrofon), das `Until` dort ist also nicht die Ursache. FFmpeg/ffprobe laufen über `Cli.Run`, das seit 0.9.122 auf eigenen Threads liest. | keine Änderung | offen, bitte Fehlerzeile aus dem nächsten Volltest |

## B – Claude-Plan-Rest

**B1 – Elternfläche gesperrt oder ausgeblendet**
- Vorher prüften Plan-Weg und Seitenlesen nur `IsVisible` des Elements selbst. Ein Knopf in einer ausgeblendeten Fläche wurde gelistet und „erledigt“.
- Ein GNOME/Mac/Windows-Menüspiegel eines Knopfs mit gesperrter Elternfläche blieb aktiv. Der Klick tat nichts, der Plan meldete trotzdem „erledigt“.
- Neu in `MainWindow.ClaudeOperate.cs`:
  - `ClaudeSichtbar`: das Element und alle logischen Eltern sind sichtbar.
  - `ClaudeFrei`: `IsEffectivelyEnabled`, und weder das Element noch eine logische Elternfläche ist gesperrt. Bei einem Menüspiegel (`OsSpiegel` im `Tag`, gesetzt in `OsPrograms.ToMenuItem`) gilt das auch für den gespiegelten Knopf.
  - `ClaudeBedienbar`: sichtbar und frei.
- Ausgeführt wird nur, was bedienbar ist:
  - `ClaudeRunPlan`: Der Schritt scheitert mit „nicht bedienbar (gesperrt oder ausgeblendet)“.
  - Brücke: `BridgeControlGuard` meldet „nicht bedienbar“ für feld_setzen, auswaehlen und klicken.
  - Menüspiegel-Klick und `OsRunMenu` (`OsPrograms.Bedienbar`).
- Gelistet wird nur, was frei ist (`ClaudeReadPage`).
  - Elemente in einem ausgeblendeten Bereich bleiben gelistet, z. B. in einem nicht gewählten Reiter wie „Export“ im Schnitt.
  - Grund: Sonst könnte Claude nie „Reiter wählen, dann Knopf drücken“ planen. Der T-0800-Test `Prompt_mit_echten_knoepfen` (schnitt: `ve-export-go`, `ve-subs`) wurde mit der strengen Fassung rot.
  - Ein solcher Schritt läuft nur, wenn der Bereich beim Ausführen sichtbar ist.
- Tests:
  - `T0802ClaudePlanUi.Elternflaeche_gesperrt` (ausgeblendet, gesperrt): Fläche im Baukasten. Der Plan meldet „nicht bedienbar“, nichts wird gedrückt, die Brücke lehnt ab. Bei „gesperrt“ fehlt der Knopf auch im Seitenlesen. Wieder frei, löst die Brücke aus.
  - `OsStyles_Ui.Gnome_menue_folgt_gesperrter_elternflaeche` (gesperrt, ausgeblendet): Menüklick, `OsRunMenu` und Brücke lösen nichts aus. Bei „gesperrt“ fehlt der Eintrag im Plan-Weg. Wieder frei, geht es.
  - Rot-Grün: alter Code 4/4 rot, neuer grün. Der Rot-Lauf lief mit der strengen ersten Fassung; die Ausführungs-Prüfungen sind unverändert.

**B2 – mehr als 100 Knöpfe**
- `ClaudeActions.Prompt` (`ClaudeExtras.cs`): die ersten 100 Knöpfe wie bisher mit Beschriftung.
- Weitere Knöpfe kommen kompakt nur mit Namen dazu („Weitere Knöpfe (N, nur Namen): …“), bis 400 insgesamt.
- Darüber nennt der Prompt nur die Anzahl und den Abrufweg „seite_lesen“.
- Ausführbar war jeder Knopf schon immer: `Parse` prüft gegen die ganze Seite.
- Test `T0802ClaudePlanUi.Hundertfuenfzig_knoepfe`: 150 Zusatzknöpfe (191 auf der Seite). Alle Namen stehen im Prompt (5361 Zeichen, Grenze im Test 20 000). Der Plan auf `t0802-k-149` drückt genau diesen.
- Rot-Grün: alt rot, neu grün.

## C – `Cli.Run` meldet Exit 0 bei unvollständiger Ausgabe

- Vorher kam bei unvollständiger Ausgabe `Result(ExitCode, …)` mit `Ok = Exit == 0` zurück. Ein offen gehaltener Ausgabestrom sah dann wie Erfolg aus.
- Jetzt: `Cli.Result` hat `Incomplete`, und `Ok` ist `Exit == 0 && !Incomplete`. `Err` enthält `Cli.IncompleteText`. Gilt für `Run` und `RunStreamAsync`.
- `Exit` bleibt der echte Code des Programms.
- Aufrufer geprüft (Suche nach `.Exit == 0`/`.Exit`):
  - `MainWindow.Connections.cs` reichte nur den Exitcode weiter und meldet jetzt `Cli.IncompleteExit` (−4).
  - `MainWindow.CodeEditor.cs` zeigt „✗ Ausgabe unvollständig …“ statt „✗ Exit 0“.
  - `WorkflowTaskPlan` (schtasks) ist unkritisch.
  - Alle anderen nutzen `Ok`.
- Test `T0802Wackler.Cli_unvollstaendig_ist_kein_erfolg` mit eigenem Hilfsprozess:
  - `cmd /c start /b ping -n 13`: ping erbt die Pipe und endet nach etwa 12 s von selbst. Es wird kein Prozess beendet.
  - Ergebnis: Exit 0, `Incomplete`, nicht `Ok`, Meldung vorhanden.
  - Gegenprobe: normaler Lauf ist `Ok`.
  - Rot-Grün: alter Code rot („Exit 0 … Ausgabe unvollständig: ein gestartetes Unterprogramm läuft noch.“ galt als Erfolg).

## Läufe

- Build: 0 Fehler.
- Core gezielt → 88 bestanden, 1 übersprungen (T-0762 L1 Messung, nur mit TRENDO_MESSUNG=1):
  `T0802Wackler`, `T0800Wackler`, `LastvergleichTests`, `T0766_Gegenpruefung2`, `T0747_FixGegenpruefung`, `T0782_Gegenpruefung`, `T0782_Gegenpruefung2` (echtes Python), `ClaudeExtras`, `T0681_Cli`, `CliEncodingTests`, `DevBuildTests`, `T0777StilleTests`, `T0688Beleg`, `T0762GitHubNachbau`.
- App gezielt: `T0802ClaudePlanUi`, `T0800ClaudePlanUi`, `ClaudeOperate_Ui`, `ClaudeBridge_Ui`, `OsStyles_Ui`, `T0799OfficeUi`, CodeEditor-, Connections- und Podcast-Klassen → 53/53 (`reports/T-0802/app-final.log`).
- Rohlogs (ohne Benutzerpfade) mit SHA-256: `reports/T-0802/`.

## Was NICHT geprüft wurde

- Kein Volltest (macht die Hauptsitzung).
- `N11_names`, `Big_dxf_fast` und `M4_registry_storage` waren lokal unter Last nicht rot zu bekommen. Die Wirkung der Lastfaktor-Grenze ist nur im Lastlauf gemessen.
- Ob `dotnet build` über den Code-Editor (Build-Server/Knoten-Wiederverwendung) jemals „Ausgabe unvollständig“ liefert, ist nicht real geprüft. Falls ja, meldet er jetzt ehrlich „nicht erfolgreich“ statt „Exit 0“.

## Offene Punkte

- Podcast-Wackler: nicht zugeordnet.
- Mehr als 400 Knöpfe: Der Prompt nennt dann nur die Anzahl. Ausführbar bleibt jeder Knopf.
- `ExtensionSandbox` nutzt für die Zeitgrenze weiter einen `Timer` (Thread-Pool). Unter extremem Pool-Hunger kann der Abbruch einer endlosen Erweiterung verspätet kommen. Kein Testbefund, aber ein möglicher nächster Punkt.

## Berührte Dateien

- `src/Trendo.Core/Cli.cs`
- `src/Trendo.Core/Lernen/LernSandbox.cs`
- `src/Trendo.Core/ExtensionSandbox.cs`
- `src/Trendo.Core/W2/ClaudeExtras.cs`
- `src/Trendo.App/MainWindow.ClaudeOperate.cs`
- `src/Trendo.App/MainWindow.ClaudeBridge.cs`
- `src/Trendo.App/MainWindow.OsPrograms.cs`
- `src/Trendo.App/MainWindow.Connections.cs`
- `src/Trendo.App/MainWindow.CodeEditor.cs`
- `tests/Trendo.Core.Tests/T0802WacklerTests.cs` (neu)
- `tests/Trendo.Core.Tests/Lastvergleich.cs` (neu)
- `tests/Trendo.Core.Tests/T0800WacklerTests.cs` (nur `Hunger` intern)
- `tests/Trendo.Core.Tests/ExtensionSandboxFix2Tests.cs`
- `tests/Trendo.Core.Tests/DxfWohnungFraesenFixTests.cs`
- `tests/Trendo.App.Tests/T0802ClaudePlanUiTests.cs` (neu)
- `tests/Trendo.App.Tests/OsStylesUiTests.cs` (ein neuer Test)
- Korrekturrunde 1: `src/Trendo.App/MainWindow.ClaudeChat.cs`, `MainWindow.ProgGameEngines.cs`, `MainWindow.ProgGameUnreal.cs`, `MainWindow.Sys03.cs`, `src/Trendo.Core/Sys/Sys03.cs`, `src/Trendo.Core/ConsolePort/FreePort.cs`
- `tasks/T-0802-*`, `reports/T-0802/*`

## Korrekturrunde 1 (Gegenprüfung zu c0d25e9fe)

**M1 – eingeklappte Expander und nicht gewählte Reiter galten als sichtbar**
- Vorher: `ClaudeSichtbar` prüfte nur `IsVisible` der logischen Eltern. Ein eingeklappter Expander setzt das nicht. Der Prüfer fand dazu 26 Treffer im Musik-Studio, z. B. `cw-make` in `cw-box` und `ms-instr-*` in `ms-instruments-box`.
- Jetzt gelten Vorfahren `Expander { IsExpanded: false }` und `TabItem { IsSelected: false }` als unsichtbar. Hängt ein Element im visuellen Baum, muss es zusätzlich `IsEffectivelyVisible` sein.
- Damit Claude einen eingeklappten Bereich öffnen kann, steht ein benannter Expander jetzt in der Liste: im Plan-Weg als „Aufklappen: …“/„Zuklappen: …“, in der Brücke als Art „bereich“. `klicken` klappt ihn auf oder zu.
- Der Inhalt eines eingeklappten Bereichs bleibt gelistet, ausgeführt wird er aber nur, wenn er wirklich sichtbar ist.
- Test `T0802ClaudePlanUi.Eingeklappter_bereich`:
  - Brücke und Plan nur mit dem Knopf: „nicht bedienbar“.
  - Plan „erst aufklappen, dann drücken“: geht.
  - Rot-Grün: gegen c0d25e9fe rot (`ClaudeBedienbar` war wahr), jetzt grün.

**K1 – Prüfung direkt vor dem Klick**
- In `ClaudeRunPlan` wird `ClaudeBedienbar` jetzt auch nach der Anzeige-Pause im Wächter-Schritt geprüft, unmittelbar vor dem Klick.
- Test `Pruefung_direkt_vor_dem_klick`: Pause 1,5 s, in der Pause wird die Fläche ausgeblendet → „nicht bedienbar“, nichts gedrückt.
- Rot-Grün: vorher rot, jetzt grün.

**K2 – Aufrufer, die den Exitcode ungeprüft weiterreichen**
- `MainWindow.ProgGameEngines.cs` (`EngineRun`) und `MainWindow.ProgGameUnreal.cs` melden bei unvollständiger Ausgabe `Cli.IncompleteExit` statt 0.
- `MainWindow.Sys03.cs` nutzt das neue `Web.DefenderResult(Cli.Result)`: Ist die Ausgabe unvollständig, heißt es „Prüfung nicht abgeschlossen … Ergebnis unbekannt“, nie „Keine Bedrohung gefunden“.
- `ConsolePort/FreePort.cs`: unvollständig ergibt Status „unklar“ statt „beendet“.
- Test `T0802Wackler.Defender_unvollstaendig` mit Gegenproben für Exit 0 und 2.

**K3 – Menüspiegel zeigt die Sperre**
- Der Menüeintrag ist live an `IsEffectivelyEnabled` des Knopfs gebunden. Eine gesperrte Elternfläche macht ihn damit sichtbar gesperrt.
- Eine ausgeblendete Elternfläche wird beim Öffnen des Menüs geprüft (`AttachedToVisualTree`). Der Eintrag erscheint dann gesperrt.
- Der Schutz beim Klick bleibt.
- Test: `OsStyles_Ui.Gnome_menue_folgt_gesperrter_elternflaeche` prüft im Fall „gesperrt“ zusätzlich den gesperrten Eintrag.
- Ausgeblendet ist nur über den Klickschutz geprüft: Ein Untermenü lässt sich in diesem Test nicht öffnen.

**K4 – Hinweis bei mehr als 400 Knöpfen**
- `ClaudeActions.Prompt(page, werkzeuge)` verweist nur dann auf „seite_lesen“, wenn Claude die Trendo-Werkzeuge hat.
- Ohne sie (Ersatz-KI bei erreichtem Limit, `CLimit.Active`) steht ein passender Hinweis ohne Werkzeug da.

**K4b:** `Hundertfuenfzig_knoepfe` prüft jeden Namen mit Wortgrenze `(?<![\w-])t0802-k-N(?![\w-])`.

**K5:** `Lastvergleich.Faktor` ist auf höchstens 4 begrenzt (`MaxFaktor`).
- Begründung: Die gemessenen Überschreitungen im Volltest lagen bei etwa dem Doppelten, der eigene Lastlauf bei 1,6–2,4.
- Darüber sagt die Messung nichts mehr aus; dann scheitert der Test mit klarer Meldung, statt beliebig großzügig zu werden.
- Test: `LastvergleichTests` prüft die Grenze.

**Läufe Korrekturrunde 1:**
- Build 0 Fehler.
- Core 116/116, darunter T0802/T0800-Wackler, Lastvergleich, N11, Big_dxf_fast, T0782 mit echtem Python, ClaudeExtras, Cli, DevBuild, T0777StilleTests, Sys03, FreePort/ConsolePort.
- App 74/74: T0802- und T0800-Plan-Tests, ClaudeOperate, ClaudeBridge, OsStyles, T0799, CodeEditor, Connections, ClaudeMusik, GameEngines, GameUnreal, GameFree, GamePackage, GameStage3, Modern, MusikBeat.
- Logs: `reports/T-0802/korrektur1-*.log`.

## Vorschlag für `neuerungen/0.9.123.md`

- Stabiler unter Last: Der abgeschottete Lernbereich (Python) und das Übersetzen von Erweiterungen lesen bzw. arbeiten jetzt auf eigenen Threads. Ausgabe und Grenzen greifen auch bei voll ausgelastetem Rechner.
- Ehrlicher bei Hilfsprogrammen: Hält ein gestartetes Unterprogramm die Ausgabe offen, meldet Trendo „Ausgabe unvollständig“ statt Erfolg.
- Claude bedient nur, was du auch bedienen kannst: Knöpfe in gesperrten oder ausgeblendeten Bereichen gelten als „nicht bedienbar“, auch über das Menü im Windows-, Mac- oder GNOME-Stil.
- Claude kennt jetzt auch in Programmen mit sehr vielen Knöpfen jeden Knopf, ohne dass die Anfrage ausufert.

## Status

Umgesetzt, gezielt getestet, Branch gepusht. Merge und Release nur nach OK.
