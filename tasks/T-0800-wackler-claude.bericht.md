# Bericht T-0800: Wackler stabil machen + Claude/Wächter-Rest

**Auftrag:** `tasks/T-0800-wackler-claude.md` (Freigabe 01.12.2026, Blöcke A und B). Basis main 526981c89 (0.9.121), Version unverändert.
**Branch:** `claude/T-0800-wackler-claude`, eigene frische Kopie in einem Temp-Ordner (nach dem Push gelöscht).

## Teil A – Wackler (gemeinsame Ursache: Arbeit über den ausgelasteten Thread-Pool)

Im Volltest sind viele Thread-Pool-Threads blockiert (synchrone Tests, `Task.WaitAll`, `Thread.Sleep`). Alles, was über den Pool läuft, kommt dann
Sekunden später dran. Drei der fünf Wackler hingen genau daran. Nachgestellt wird das mit `T0800Wackler.Hunger`: 2000 wartende Pool-Arbeitspakete,
die Sperre fällt spätestens nach einer festen Zeit. Die Gegenprobe `Hunger_wirkt` zeigt, dass Pool-Arbeit 2 s lang wirklich nicht drankommt.

| # | Test | Ursache (Code-Stelle) | Änderung | Beleg |
|---|---|---|---|---|
| 1 | `GameplayTests.Browser_js` (JsonReaderException) | `Cli.Run` las stdout/stderr mit `ReadToEndAsync` über den Pool (`src/Trendo.Core/Cli.cs`, alte Z. 30). Unter Last war das Lesen nach Prozessende plus Wartezeit nicht fertig. Dann kam **Exit 0 mit leerer Ausgabe** und „Ausgabe unvollständig“ zurück. Der Test sah `Ok`, und `JsonNode.Parse("")` warf. | `Cli.Run`: Lesen auf eigenen Threads (`ReadAll`, `TaskCreationOptions.LongRunning`). `Cli.RunStreamAsync`: Zeilen-Pumpen ebenfalls auf eigenen Threads. Im Test steht eine klare Meldung bei leerer Ausgabe statt der JsonReaderException. | Rot (alter Code, echtes `cmd.exe`): „Exit 0 nach 10,3 s, Ausgabe „“, Fehler „Ausgabe unvollständig …““. Grün: Ausgabe nach 0,0 s. `Browser_js` mit echtem Node ist grün. |
| 2 | `TonMedienT0732Tests.Record_until_stop_with_level` („Länge 23,545“) | (a) `MicRecorder` startete das Auslesen des Pegel-Stroms mit `Task.Run` (`src/Trendo.Core/Media/MicRecorder.cs`, alte Z. 30). Unter Last standen Pegel und Dauer still, und FFmpeg blockierte beim Schreiben. (b) Im Test kam der Faden nach `await Task.Delay(50)` unter Last erst nach rund 23 s wieder dran. Die Aufnahme war dann zu Recht so lang, aber die feste Obergrenze `< 15` schlug fehl. | (a) Pumpe auf eigenem Thread. (b) Die Obergrenze ist jetzt die Wanduhr ab Start bis Stopp (+1 s). Aussage bleibt: „nicht länger als wirklich aufgenommen“, im Normalfall sogar strenger (~3,6 s statt 15 s). Die Untergrenze `> 2 s` und der Abgleich mit der gezählten Dauer bleiben. | Rot (alter Code, echtes FFmpeg unter Hunger): „Pegel-Strom stand still: nur 0,00 s gezählt“. Grün: 2,02 s, Pegel 0,125. Originaltest grün. |
| 3 | `T0776_Korrektur.LoKopie_watch` („Collection: []“) | Die Prozessbeobachtung in `T0776_LoKopie.Run` (`tests/Trendo.Core.Tests/T0776FremdnachlaufTests.cs`) lief als `Task.Run` + `Task.Delay(50)` über den Pool. Unter Last kam sie erst nach dem Prozessende dran, und die Liste blieb leer. | Eigener Thread, Abtastung alle 20 ms, dazu eine Abtastung sofort im `onStart`-Rückruf. Dann lebt der gestartete Prozess sicher noch. | Rot (alter Code, echte Prozessliste, `cmd.exe` als soffice + `ping.exe`): „eigene: ; außerhalb: “. Grün: soffice.exe aus der Kopie und PING.EXE außerhalb gefunden. `LoKopie_watch` grün. |
| 4 | `T0776_Fremdnachlauf.LoConvert` („Kein eigener LibreOffice-Prozess beobachtet“) | wie 3 (gleiche Methode `Run`) | wie 3 | `T0776_Fremdnachlauf` mit **echtem LibreOffice 26** (Kopie im Temp) grün: DOCX/ODT, XLSX, Shopify-CSV. Unter Volllast nur über den Hunger-Test von 3 belegt. |
| 5 | `T0766ErweiterungenUi.Werkstatt_bis_Projektdatei` („Sequence contains no matching element“ bei `ext-ws-install`) | `MainWindow.W5ExtMod.cs` Z. 186/247–249: Der Hintergrund-Lauf setzt `_extWsZip` vor dem Neuaufbau der Seite (`Show(V)` nach dem `await`). Der Test wartete nur auf die ZIP-Datei und suchte danach sofort den Knopf. Dasselbe Muster gab es bei `kunden.md` und der Meldung bzw. „Rückgängig“ (Z. 107–110). | Der Test wartet auf den sichtbaren Knopf (`ext-ws-install` bzw. `ext-cmd-undo`) statt nur auf die Datei, höchstens 60 s. Die Aussage bleibt unverändert. Im Produkt ist keine Änderung nötig, weil der Knopf erscheint, sobald die ZIP fertig ist. | **Nicht reproduziert:** Der alte Test lief unter CPU-Last (32 eigene Rechenprozesse, per Zeitgrenze beendet) 4× grün. Das Zeitfenster ist sehr klein. Die Ursache ist aus dem Code belegt. Der neue Test ist grün. |

Weitere bekannte Wackler (N11_names, Big_dxf_fast, M3/M4, Podcast) habe ich nicht angefasst. Eine gleiche Ursache war ohne Volltest nicht nachweisbar, sie bleiben offen.
Die Änderung an `Cli` wirkt aber auf alle Werkzeugaufrufe über `Cli.Run`/`RunStreamAsync`. Wackler mit leerer Werkzeug-Ausgabe könnten dadurch mit verschwinden – das ist nicht geprüft.

## Teil B

**6 – Plan-Weg kennt Menüeinträge** (`src/Trendo.App/MainWindow.ClaudeOperate.cs`)
- Vorher: `ClaudeReadPage` nahm nur `TextBox`/`ComboBox`/`Button`/`TextBlock` auf, und `ClaudeRunPlan` klickte nur `Button`. Einträge aus „Mehr ▾“ (seit T-0799 in `PageControls`) waren für den Plan-Weg unsichtbar. `[[trendo:klick | builder-folder]]` fiel deshalb weg.
- Jetzt: `MenuItem` mit Name und Beschriftung (bedienbar, nicht `claude-…`) erscheint als Knopf. Der Plan führt ihn per `MenuItem.ClickEvent` aus. Die Sperr-Regel kommt unverändert aus `PageControls`: nur unter sichtbarem, nicht gesperrtem Öffner und Eltern-Eintrag. „Veröffentlichen …“ gilt über `ClaudeActions.Risky` als „wirkt nach außen“. Der Plan läuft dann auch mit „ohne Klicks“ nicht von selbst, nur nach „Ausführen – ich bin einverstanden“.
- Tests `T0800ClaudePlanUi` (Claude nachgebildet, Oberfläche und Dateien echt):
  - `Plan_fuehrt_ueberlauf_eintrag_aus`: Der Prompt enthält `builder-folder „Ordner mit fertiger Seite“`. „Ausführen“ schreibt die fertige Seite (*.html) und öffnet den Ordner `fertig`.
  - `Plan_veroeffentlichen_fragt`: Ein harmloser Plan läuft „ohne Klicks“ von selbst (Gegenprobe). „Veröffentlichen …“ bleibt mit ⚠ und „Ausführen – ich bin einverstanden“ stehen. „Nein“ veröffentlicht nichts.
  - `Plan_respektiert_gesperrten_oeffner` (gesperrt, unsichtbar): Der Eintrag fehlt, der Schritt fällt weg, und es entsteht kein Plan. Wird der Öffner nach dem Plan gesperrt, meldet „Ausführen“ „Nicht möglich“, und nichts wird geöffnet.
- Rot-Grün: Mit altem `ClaudeOperate.cs` sind alle 4 Fälle rot, mit neuem 4/4 grün.

**7 – Wächter-Grenzfälle** (`tests/Trendo.Core.Tests/T0796NurLokalTests.cs`)
- `OffeneKlammern` kennt jetzt:
  - C#-Verbatim-Strings `@"…"`, `$@"…"`, `@$"…"` (kein `\`-Escape, `""` als Zeichen)
  - Raw-Strings `"""…"""` (auch mit 4+ Anführungszeichen)
  - Python `'''…'''`/`"""…"""`
  - JS/TS-Regex-Literale (Zeichenklasse, Escape, Abgrenzung zur Division über das vorige Zeichen bzw. Schlüsselwort)
  - `/* … */` in C#/JS/TS
- Host-Namen: Das zweite `listen`-Argument gilt als Adresse, wenn ein Wortteil host/addr/address/bind/ip/iface/interface/localhost ist (myHost, serverIp, HOST_ADDR, bindAddr). Namen, die mit on/handle beginnen, bleiben Rückrufe. Den Wert (`"0.0.0.0"`) fängt `Verboten` dort, wo er zugewiesen wird.
- Die Repo-Logik ist als `TrefferZeilen`/`Treffer` herausgezogen. `Funde` nutzt sie unverändert, die Tests prüfen damit dieselbe Entscheidung.
- Tests: `Muster_treffen` hat 13 neue Fälle und prüft jetzt `Treffer` (Verboten + Muster). Neu ist die Theorie `Zeilen_treffen` (15 mehrzeilige Fälle). `Klammern_zaehlen` hat 12 neue Fälle.
- Rot-Grün: Neue Fälle gegen die alte Logik ergeben 19 rot. Neue Logik: 86/86 grün, `Nur_lokal` grün (keine neuen Fehlalarme im Repo), `Erlaubnisliste_aktuell` grün.

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release` → 0 Fehler (141 Warnungen, wie vorher Bestand)
- Core gezielt: `--filter T0796NurLokalTests|T0800Wackler|GameplayTests|TonMedienT0732Tests|T0776_Korrektur|T0681_Cli|CliEncodingTests` → „Bestanden! … erfolgreich: 112, gesamt: 112“
- Core zusätzlich `T0776_Fremdnachlauf` (echtes LibreOffice, Node, FFmpeg) in einem Lauf mit T0800/Gameplay/T0732/T0776_Korrektur/T0681/CliEncoding → 33/33 bestanden
- App gezielt: `T0766ErweiterungenUi`, `T0800ClaudePlanUi`, `T0718WebVeroeffentlichen_Ui`, `T0799OfficeUi` → 19/19. Dazu `ClaudeOperate_Ui`, `ClaudeBridge_Ui`, `T0782Gegenpruefung_Ui`, `T0765_AppBaukasten_Ui`, `T0728_Bedienung_Ui` (+ `LocalWebDav`) → 35/35
- Rohlogs (Benutzerpfade ersetzt) mit SHA-256: `reports/T-0800/` (`SHA256SUMS.txt`). Die Prüfsummen gelten für die Fassung mit LF-Zeilenenden, wie sie im Repository liegt (`git show HEAD:<pfad> | sha256sum`). `.gitattributes` habe ich bewusst nicht geändert, um keine Konflikte mit dem parallelen Paket zu erzeugen. Unter Windows kann die Arbeitskopie CRLF haben.

## Abnahmekriterien (soweit zu diesem Paket gehörig)
1. Leere Vorlage → Ergebnis: Nicht Gegenstand. Für 6: Aus der Vorlage „Einkaufsliste“ entsteht über den Plan eine fertige Seite. **TEILWEISE**
2. Fremddatei importieren/exportieren: Nicht Gegenstand. LibreOffice-Läufe von T-0776 laufen echt und grün. **NICHT GETESTET** (in diesem Paket)
3. Abbruch ≤ 30 s: Nicht Gegenstand. **NICHT GETESTET**
4. Claude führt eine Fachaufgabe aus: Plan-Weg mit Menüeintrag ausgeführt. Claude ist dabei nachgebildet (kein Echtlauf laut Auftrag). Rückgängig ist hier nicht geprüft: Der Plan bündelt nur in Dokumentprogrammen zu einem Rückgängig-Schritt, und „Ordner mit fertiger Seite“ ändert kein Dokument. **TEILWEISE**
5. Test vom Klick bis zur echten Datei: `Plan_fuehrt_ueberlauf_eintrag_aus` geht von „Ausführen“ bis zur echten HTML-Datei. **VOLLWERTIG** (für diesen Weg)
6. Einfach/Profi, Tastenkürzel, Rechtsklick, Ziehen: Nicht Gegenstand. **NICHT GETESTET**

## Was NICHT geprüft wurde
- Kein Volltest (macht die Hauptsitzung). Ob die Wackler im echten Volltest verschwinden, zeigt erst dieser.
- Wackler 5 ist nicht reproduziert; Ursache aus dem Code.
- Ein Echtlauf mit Claude fehlt (laut Auftrag verboten). Im Plan-Weg ist Claude nachgebildet.
- `LoConvert` mit echtem LibreOffice ist nicht unter künstlichem Pool-Hunger gelaufen (nur die Beobachtung mit `cmd.exe` als Ersatz-soffice).
- Die Abtastung alle 20 ms garantiert nicht, dass ein sehr kurzlebiger Kindprozess (< 20 ms) gesehen wird. Für LibreOffice reicht das, weil soffice.bin die ganze Umwandlung über läuft. Der bekannte Restpunkt „50-ms-Abtastung“ ist damit gemildert, aber nicht grundsätzlich gelöst (dafür bräuchte es z. B. ein Job-Objekt).

## Offene Punkte
- N11_names, Big_dxf_fast, M3/M4, Podcast: Ursache ungeprüft, nicht angefasst.
- `Cli.Run` meldet bei „Ausgabe unvollständig“ weiterhin den Exitcode des Programms (0 = Ok). Das ist bewusst so, für Werkzeuge mit langlebigem Kindprozess. Ein Aufrufer, der die Ausgabe braucht, muss sie selbst prüfen. Eine Änderung der Semantik wäre ein eigener Auftrag.
- Abstimmung mit T-0801: `T0776FremdnachlaufTests.cs` ist nur in `T0776_LoKopie.Run` geändert. Falls T-0801 (LibreOffice-Werkzeugordner) dieselbe Datei ändert, beim Zusammenführen auf diese Methode achten.

## Berührte Dateien
- `src/Trendo.Core/Cli.cs`
- `src/Trendo.Core/Media/MicRecorder.cs`
- `src/Trendo.App/MainWindow.ClaudeOperate.cs`
- `tests/Trendo.Core.Tests/GameplayTests.cs`
- `tests/Trendo.Core.Tests/TonMedienT0732Tests.cs`
- `tests/Trendo.Core.Tests/T0776FremdnachlaufTests.cs` (nur `T0776_LoKopie.Run`)
- `tests/Trendo.Core.Tests/T0796NurLokalTests.cs`
- `tests/Trendo.Core.Tests/T0800WacklerTests.cs` (neu)
- `tests/Trendo.App.Tests/T0766ErweiterungenUiTests.cs`
- `tests/Trendo.App.Tests/T0800ClaudePlanUiTests.cs` (neu)
- `tasks/T-0800-wackler-claude.md`, `tasks/T-0800-wackler-claude.bericht.md`
- `reports/T-0800/*` (Rohlogs, `SHA256SUMS.txt`)

## Vorschlag für `neuerungen/0.9.122.md`
- Stabiler unter Last: Trendo liest die Ausgabe von Hilfsprogrammen (FFmpeg, Node, LibreOffice …) jetzt auf eigenen Threads. Auch bei voll ausgelastetem Rechner kommt keine leere Ausgabe mehr zurück, und der Pegel einer Aufnahme läuft weiter.
- Claude kann jetzt auch Befehle aus Aufklapp-Menüs wie „Mehr ▾“ im App-Baukasten ausführen. Gesperrte Menüs bleiben tabu. „Veröffentlichen“ passiert weiterhin nur, wenn du ausdrücklich zustimmst.
- Interner Schutz: Die Prüfung „Testserver nur auf diesem PC“ erkennt mehr Schreibweisen und meldet weniger Fehlalarme.

## Status
Umgesetzt, gezielt getestet, Branch gepusht. Merge und Release nur nach OK.
