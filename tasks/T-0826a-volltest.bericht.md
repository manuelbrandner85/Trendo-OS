# T-0826a Bericht: rote Tests aus dem ersten Volltest über ganz Trendo OS (0.9.142)

**Auftrag:** Die 14 roten Tests aus dem Volltest auf `main` 1e292dbd8 (Release 0.9.142, `tools/volltest.sh`: 9096 grün, 14 rot, 144 übersprungen) beheben.
**Branch:** `claude/T-0826a-volltest` von `origin/main` 1e292dbd8, frische Kopie in `%TEMP%\trendo-auftrag-T-0826a`.
**Quelle der Befunde:** TRX-Dateien des Volltest-Laufs (gruppe-2…5.trx, kern.trx), nur gelesen.

## Ergebnis je Test

| # | Test | Ursache (TRX + Code) | Einordnung | Änderung | Nachweis |
|---|---|---|---|---|---|
| 1 | T-0733 Tasten Bildbearbeitung … Z + Klick zoomt an der Stelle (`T0733_BildMalen_Ui.Tool_keys_and_zoom`) | „Stelle gewandert: y 566,1 → 575,5“. Der Zoom-Klick setzte die Meldung „Zoom 150 % – „Einpassen“ zeigt wieder das ganze Bild.“ in die Kopfzeile. Seit T-0825k bekommt eine Meldung, die nicht ganz in den Rest der Zeile passt, eine eigene Zeile darunter: Der Kopf wird höher, die Leinwand kleiner, das Bild rutscht um eine halbe Zeilenhöhe nach unten. Die angeklickte Stelle blieb damit wirklich nicht unter der Maus. Auch einzeln reproduzierbar. | echter Fehler im Produkt | `src/Trendo.App/MainWindow.Bildbearbeitung.cs`: Der Maßstab steht jetzt in der Statuszeile („· Zoom 150 % („Einpassen“ zeigt das ganze Bild)“), nicht mehr als Kopfmeldung. Die Kopfzeile ändert beim Zoomen ihre Höhe nicht mehr. | vorher einzeln rot, nachher einzeln und im Verbund grün |
| 2–5 | Alle Studios: ausführliches Fachwissen … für STUDIO-MATERIAL-01, STUDIO-CHARACTER-01, STUDIO-ARCHTOUR-01, STUDIO-GAMESERVER-01 (`StudiosAlle_Ui.Knowledge_complete`) | MATERIAL, CHARACTER, ARCHTOUR: Helfer „STUDIO-11“ und „STUDIO-12“ gibt es im Funktionskatalog nicht (`CapabilityCatalog.Find` = null; im ganzen Repo nur an diesen drei Stellen). GAMESERVER: Liste „Eingaben“ leer. | neue Studios erfüllen die Regel noch nicht (Daten im Produkt falsch) | `src/Trendo.Core/PromptAction/StudioKnowledge.cs`: Helfer auf vorhandene Studios gesetzt – Materialien: CORE-05 „3D-Modelle erstellen“ + CORE-06 „Spiele bauen“; Figuren: CORE-06 + CORE-05; Rundgang: SPEC-01 „Wohnung planen“ + CORE-05. Spiele-Server: Eingabe „Eigenes Browserspiel (HTML im Ordner „Ordner für eigene Spiele“)“ – das ist der vorhandene Weg `gs-ordner`, über den der Server eigene HTML-Spiele unter 127.0.0.1 ausliefert. | vorher einzeln rot (4 Fälle), nachher 132/132 Fälle grün |
| 6 | T-0689 Mailprogramm lesen (`MailFull_Ui.Read_program`) | `Assert.Null(TryFind("inbox-older"))` scheiterte: `Inbox` steht schon im Arbeitsschritt auf 62, die Liste wird aber erst nach `LogoutAsync` (echter IMAP-Abschluss über Loopback) in `MailBtn → MailRefresh` neu gezeichnet. Unter Volllast lag zwischen beidem ein Moment mit dem alten Knopf. Einzeln grün. | zeit-/lastabhängig im parallelen Volltest | `tests/Trendo.App.Tests/MailFullUiTests.cs`: Das Warten gilt jetzt „62 geladen, nicht mehr beschäftigt UND Knopf weg“; die Prüfung `Assert.Null` bleibt. Aussage unverändert: der Knopf muss verschwinden, sonst rot nach 8 s. | einzeln und im Verbund grün |
| 7 | V-06 lange Liste nennt im Knopf, was sie zeigt (`DesignPaket1_Ui.List_button_names_its_list_and_intro_is_whole`) | „Sequence contains no matching element“ für `einfach-alle-…` auf „lizenz“. Die Studio-Liste entsteht erst nach der PC-Prüfung im Hintergrund (`StartHardwareScan`, bis dahin „Dein PC wird geprüft …“). Unter Volllast war sie beim Suchen noch nicht fertig. Einzeln grün. | zeit-/lastabhängig im parallelen Volltest | `tests/Trendo.App.Tests/DesignPaket1UiTests.cs`: wartet wie `Hardware_Ui` auf `HardwareScanTask` (höchstens 30 s) und `LastHardware`, zeichnet die Seite neu und prüft dann unverändert Knopftext und Einleitung. | einzeln und im Verbund grün |
| 8 | Videoschnitt UI: Überblenden und Titel … Hintergrund-Export (`VideoSchnittPlus_Ui.Fade_title_play_export`) | `V<Button>("prog-cmd-ve-export-bg")` fand nichts. Diagnose (vorübergehend eingebaut, wieder entfernt): nach Abspielen/Anhalten wird die Seite neu aufgebaut, der Visual-Baum enthielt beim Suchen noch keine Menüband-Knöpfe (alle `Bounds` 0). Der Klick-Helfer der Klasse suchte vor dem Einschwingen; die übrigen Klassen (z. B. T-0733) schwingen vorher ein. Auch einzeln reproduzierbar. | Test prüft eine überholte Annahme (Baum sofort nach dem Neuaufbau fertig) | `tests/Trendo.App.Tests/VideoSchnittPlusUiTests.cs`: `Click` ruft zuerst `Settle()`, dann wie bisher echter Mausklick mit Trefferprüfung. Eine Person kann ebenfalls erst nach dem Zeichnen klicken. | vorher einzeln rot, nachher einzeln und im Verbund grün |
| 9 | V10 Übersicht „Einfach“ verliert keine Funktion (`UebersichtEinfach_Ui.Simple_keeps_every_function`) | Fehlt: „prog-extern: setup-unreal-prog-extern“. Auf „Externe Programme“ zeigt jede Zeile „Starten“ (`prog-run-<id>`), wenn das Programm auf dem PC gefunden wird, sonst „Einrichten“ (`setup-<id>-prog-extern`). Die Liste `einfach-vorher-ausgeblendet.txt` wurde auf einem PC mit Unreal und VS Code, ohne Blender, LibreOffice und OBS erfasst – sie enthält je Programm nur einen der beiden Zustände. Auf dem Volltest-PC wurde Unreal nicht gefunden, also erschien der andere Zustand. | Test prüft eine überholte Annahme (Liste hängt von den Programmen des Erfassungs-PCs ab) | `tests/Trendo.App.Tests/Daten/einfach-vorher-ausgeblendet.txt`: die fünf Gegenzustände (`setup-unreal`, `setup-vscode`, `prog-run-blender`, `prog-run-libreoffice`, `prog-run-obs`) mit begründendem Kommentar ergänzt. Keine Funktion ausgeblendet oder entfernt; neue Fehlstellen fallen weiter auf. | einzeln und im Verbund grün |
| 10 | T-0505 PPTX Knotenbudget (`ImportTempoTests.Pptx_repeated_slide_is_budgeted`) | „Dauer: 00:01:05.28“ gegen feste Wanduhr-Grenze 60 s. Einzeln 3–5 s. Das Knotenbudget (40 Mio. Knoten) greift; die Wanduhr maß unter Volllast (Spitze 100 %) vor allem das Warten auf einen Kern. | zeit-/lastabhängig im parallelen Volltest | `tests/Trendo.Core.Tests/ImportTempoTests.cs`: Messung über die vorhandene `Lastmessung` (T-0760): Grenze bleibt 60 s, verlängert nur um den gemessenen Lastfaktor (Vergleichsarbeit vorher und nachher, höchstens 4). Ein Rückschritt ohne Budget bleibt rot. | einzeln und im Verbund grün |
| 11 | Nutzer-Dokumente ohne „Erstellt mit Trendo OS“ (`NoBrandingInDocumentsTests.Generators_have_no_branding`) | 15 Fundstellen in den neuen Generatoren: PDF-Autor „Trendo“/„Trendo OS“ (Garten, Heizung, Netzplan, Renovieren, Mahnwesen, Kalkulation, Spesen, Speicher, Holz, Mikrocontroller) und „erzeugt/erstellt mit Trendo“ in erzeugtem Code (Desktop-README, Python- und Rust-Konsolenprogramm, compose.yaml, Inno-Setup-Skript). | echter Fehler im Produkt (Vorgabe 2026-10-27) | 14 Dateien unter `src/Trendo.Core/`: Autor leer bzw. Absender/Person (Mahnung, Spesen) wie bei den übrigen BizPdf-Aufrufen; Kopfzeilen im erzeugten Code ohne Trendo. Inhalt der Dokumente sonst unverändert. | einzeln und im Verbund grün |
| 12 | T-0796 Wächter: niemand lauscht auf allen Netzwerkkarten (`T0796NurLokalTests.Nur_lokal`) | Sechs Treffer in neuen Tests, alle Daten, kein Server: Subnetz-Rechner „10.0.0.0/22“ und „10.0.0.0/24“ (enthält „0.0.0.0“ als Teilzeichenkette), „0.0.0.0/0“ im Netzrechner, Port 0.0.0.0 als Auslöser der Rückfrage „Ports ins Netz“ (Start wird abgelehnt), abweichende Roh-Angabe „0.0.0.0:80:80“ in einer Compose-Prüfung. Geprüft: keiner der Tests öffnet einen Port. | neue Tests erfüllen die Regel noch nicht (Fehlalarm auf Testdaten) | `tests/Trendo.Core.Tests/T0796NurLokalTests.cs`: fünf begründete Einträge in der vorgesehenen Erlaubnisliste, je mit eindeutigem Zeilenstück. Verbotene Schreibweisen und Muster unverändert. | einzeln und im Verbund grün |
| 13 | `T0823k_Reno.Nie_schlechter_als_vorher_gleich_bei_gleicher_eingabe_und_schnell` | „95 % unter 57,3 ms“ gegen feste Grenze 50 ms. Gemessen wird schon der kürzeste von fünf Läufen; unter Volllast war auch der zu langsam. Einzeln grün. | zeit-/lastabhängig im parallelen Volltest | `tests/Trendo.Core.Tests/T0823kRenoTests.cs`: Vergleichsarbeit der `Lastmessung` vor und nach den 400 Fällen; Grenze 50 ms × Lastfaktor (kleinere der beiden Messungen, 1 … 4). Alle inhaltlichen Prüfungen unverändert. | einzeln und im Verbund grün |
| 14 | Vorschau = Export mit echtem FFmpeg (`VideoLookTests.Preview_equals_export_real`) | „Wiedergabe: nur 152 Bilder“ – feste Frist 30 s, FFmpeg lieferte unter Volllast 5 Bilder/s. Alle Bildvergleiche (Abweichung 0,20–1,26 < 2,5) waren grün. Einzeln: 300 Bilder in 3 s. | zeit-/lastabhängig im parallelen Volltest | `tests/Trendo.Core.Tests/VideoLookTests.cs`: Die Wiedergabe muss weiter alle 300 Bilder liefern. Das Warten endet erst, wenn 30 s lang kein neues Bild kam (Strom hängt) oder nach 180 s insgesamt; der Durchsatz steht wie bisher im Protokoll. | einzeln (echtes FFmpeg 9.0.2) und im Verbund grün |

Nichts übersprungen, keine Funktion entfernt.

## Geänderte Dateien

- Produkt: `src/Trendo.App/MainWindow.Bildbearbeitung.cs`, `src/Trendo.Core/PromptAction/StudioKnowledge.cs`, 14 Generatoren unter `src/Trendo.Core/` (Haus/Garten, Haus/Heizung, Haus/Netzplan, Haus/Renovieren, Business/Mahnung/Mahnwesen, Business/Preise/Kalkulation, Business/Spesen/Spesen, Entwickeln/Desktop/DesktopCode, Entwickeln/Konsole/KonsolenCode, Entwickeln/Server/ServerDatei, Entwickeln/Setup/SetupBau, Sys/Aufraeumen/Speicher, Technik/Holz/HolzAusgabe, Technik/Mcu/McuDateien).
- Tests: `MailFullUiTests.cs`, `DesignPaket1UiTests.cs`, `VideoSchnittPlusUiTests.cs`, `Daten/einfach-vorher-ausgeblendet.txt` (App); `ImportTempoTests.cs`, `T0823kRenoTests.cs`, `VideoLookTests.cs`, `T0796NurLokalTests.cs` (Kern).
- Bericht und Belege: dieser Bericht, `reports/T-0826a/`.

## Kommandos

- `dotnet build Trendo.sln -c Release` (vorher und nachher, 0 Fehler).
- App einzeln: `tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests.exe -method Trendo.App.Tests.<Klasse>.<Methode>`.
- Kern einzeln: `dotnet test tests/Trendo.Core.Tests -c Release --no-build --filter "FullyQualifiedName=Trendo.Core.Tests.<Klasse>.<Methode>"`.
- Verbund App: `Trendo.App.Tests.exe -class …` für die sechs Klassen plus `RechteKernUi`, `RechteKernFix1Ui` … `RechteKernFix14Ui`, `-parallel collections`.
- Verbund Kern: `dotnet test tests/Trendo.Core.Tests … --filter` für die fünf Klassen plus `T0777KatalogBeleg`, `T0777StilleTests`, `NoFixedUserTests`, `RechteKern`, `RechteKernFix1` … `RechteKernFix14`. Lief gleichzeitig mit dem App-Verbund (zusätzliche Last).

## Testergebnis

- Einzeln: alle 14 Tests grün (App: 6 Aufrufe, davon `Knowledge_complete` mit 132 Fällen; Kern: 5 Aufrufe je „Bestanden: 1“). `Preview_equals_export_real` lief mit echtem FFmpeg 9.0.2: 300 Bilder in 3039 ms, 18 s.
- Vor der Änderung einzeln geprüft: T-0733, Videoschnitt und die vier Studio-Fälle waren auch einzeln rot; Mail und V-06 einzeln grün; T-0505 und Reno einzeln grün.
- Verbund App (`verbund-app.trx`): Total 256, Failed 0, Errors 0, Skipped 0, Time 230,3 s, Exitcode 0 – sechs Klassen plus RechteKernUi und RechteKernFix1Ui … Fix14Ui.
- Verbund Kern (`verbund-kern.trx`): „Bestanden! Fehler: 0, erfolgreich: 468, übersprungen: 0, gesamt: 468, Dauer: 54 s“, Exitcode 0 – fünf Klassen plus T0777KatalogBeleg, T0777StilleTests, NoFixedUserTests, RechteKern und RechteKernFix1 … Fix14.
- Release-Bau: `dotnet build Trendo.sln -c Release --no-incremental`, 0 Fehler, 291 Warnungen, Exitcode 0 (`bau-release.log`).

## Belege (`reports/T-0826a/`)

`einzeln-app-*.log`, `einzeln-kern-*.log`, `verbund-app.log`, `verbund-app.trx`, `verbund-kern.log`, `verbund-kern.trx`, `bau-release.log`. Benutzer- und Rechnernamen sind durch `<user>` und `<pc>` ersetzt.

## Offene Punkte / Risiken

- Kein neuer Volltest (macht laut Auftrag die Hauptsitzung). Die vier lastabhängigen Tests sind nur unter der Last des Verbundlaufs geprüft, nicht unter der vollen Last von fünf Gruppen.
- Zoom in der Bildbearbeitung: die Rückmeldung steht jetzt in der Statuszeile statt oben in der Kopfzeile. Sichtprüfung am echten Fenster nicht gemacht.
- Helfer der drei 3D-Studios: CORE-05 und CORE-06 sind die naheliegenden vorhandenen Studios. Was mit „STUDIO-11/12“ ursprünglich gemeint war, ist im Repo nicht belegt.

## Nicht geprüft

- Volltest, Paket-Tests (`tests/claude_handoff`), API-Tests (unverändert, nicht betroffen).
- Hohe DPI, Screenreader und Tastatur am echten Fenster für die Zoom-Statuszeile.

## Status

Branch gepusht, kein Merge nach `main`.

---

## Nachtrag T-0826b: X-09 Lastprobe (`T0763SystemAlltagTests.Load_probe_against_performance_counters`)

**Anlass:** Zweiter Volltest auf c03f01963: 9110 grün, 143 übersprungen, 1 rot. Rot war die Lastprobe. Die zweite Last (Testprozess mit 8 Rechenfäden) wich um 12,91 / 11,04 / 0,28 Punkte ab: Trendo 56,5 %, PDH 45,5 %, erwartet 50 %. Im ersten Volltest war der Test grün.
**Kopie:** `%TEMP%\trendo-auftrag-T-0826b`, derselbe Zweig.

| Punkt | Inhalt |
|---|---|
| Ursache | **Messfehler im Produkt (`TaskManager`), sichtbar gemacht durch die Messanordnung.** `TaskManager.Measure()` las je Prozess erst Programmpfad (`MainModule`) und Startzeit, danach die Prozessorzeit. `Rows` teilte die Prozessorzeit-Differenz jedes Prozesses durch eine einzige Zeitspanne, die erst nach dem ganzen Durchlauf genommen wurde. Unter künstlicher Volllast dauerte ein einzelnes `Measure()` **3,1 bis 124 s** statt Millisekunden. Das gedachte 4-s-Fenster wurde so 11,6 bis 59,4 s lang, und die Lesezeitpunkte je Prozess passten nicht mehr zu dieser Zeitspanne. Diagnose vor der Korrektur unter Volllast: 3 Läufe, einer rot (Testprozess Trendo 39,9 %, PDH 45,3 %; Fenster-Abweichungen 6,53 / 0,17 / 5,41). Belege: `reports/T-0826a/T-0826b-diagnose-vorher/`. Dieselbe Rechnung nutzt die Task-Manager-Seite der App (`MainWindow.TaskManager.cs`), dort war die Anzeige unter Last ebenso verzerrt. |
| Einordnung | echter Fehler im Produkt, dazu eine Messanordnung, die verschobene Fenster nicht erkannte |
| Änderung Produkt | `src/Trendo.Core/Sys/TaskManager.cs`: `Sample` hat jetzt einen Lesezeitpunkt `At` (Stopwatch); der Standardwert 0 hält alle bisherigen Aufrufe gültig. `Measure()` arbeitet in zwei Durchläufen: zuerst Prozessorzeit und Arbeitsspeicher aller Prozesse, je mit eigenem Zeitpunkt, danach die teuren Angaben Pfad und Startzeit. `Rows` rechnet je Prozess über den Abstand seiner beiden Lesezeitpunkte; nur ohne Zeitpunkte gilt wie bisher die übergebene Zeitspanne. |
| Änderung Test | `tests/Trendo.Core.Tests/T0763SystemAlltagTests.cs`, Grenze weiter **5 Prozentpunkte**. (1) Beide Lesezeitpunkte stehen fest: PDH als Mitte des `ReadPair`-Aufrufs, Trendo je Prozess über `Sample.At`. Ein Fenster zählt nur, wenn sich Trendos Intervall und das PDH-Intervall zu mindestens 90 % decken; sonst vergleicht es zwei verschiedene Zeiträume einer schwankenden Last und sagt über die Rechnung nichts aus. Gewertet wird wie bisher das mittlere von drei Fenstern, mit höchstens 8 Versuchen. Finden sich keine drei deckungsgleichen Fenster, ist der Test rot mit Liste aller Fenster; er besteht nie still. (2) Der messende Faden läuft mit hoher Priorität, damit er unter Volllast zeitnah liest wie ein Task-Manager; die gemessenen Lasten bleiben unverändert. (3) Das Protokoll nennt je Fenster Deckung und Abweichung sowie die Dauer jeder `Measure()`-Messung. (4) Plausibilitätsprüfung „die Last ist wirklich gemessen“: vorher „Trendo > halber Kern“ bzw. „> halbe Sollast“. In der ersten Volllast-Serie gab Windows der PowerShell-Last nur 40 % eines Kerns (Trendo 2,50 %, PDH 2,49 %, Abweichung 0,01), damit war ein Lauf rot. Die Prüfung maß dort die Zuteilung durch Windows, nicht Trendo. Jetzt muss PDH eine echte Last zeigen (mindestens ein Zehntel Kern bzw. ein Zehntel der Sollast), und Trendo muss mindestens die Hälfte des PDH-Werts messen. Ein Trendo, das 0 meldet, bleibt rot. |
| Nachweis einzeln | 10 Läufe, 10 grün (`T-0826b-einzeln/`): Lastprozess 6,2–6,3 % (Soll 6,25), Testprozess 49,8–50,2 % (Soll 50), Abweichung höchstens 0,18 Punkte, kein Fenster verworfen. |
| Nachweis Volllast | 10 Läufe unter eigenem Lastprozess, 10 grün (`T-0826b-volllast/`). Der Lastprozess (Python, 16 Rechenprozesse auf 16 Kernen) wurde über seine notierte PID samt Kindern beendet (17 Prozesse, `lastprozess.txt`). Ergebnis: Testprozess 30,6–39,9 %, Lastprozess 3,4–6,3 %, Abweichung zu PDH höchstens 0,17 Punkte, kein Fenster verworfen. `Measure()` dauerte höchstens 94 ms (vorher bis 124 s). Die erste Volllast-Serie vor der Plausibilitäts-Korrektur (9 grün, 1 rot wegen Punkt 4) liegt in `T-0826b-volllast-vorab/`. |
| Wächter / Umfeld | `dotnet test --filter` für T0763SystemAlltagTests, T0777KatalogBeleg, T0777StilleTests, NoFixedUserTests, RechteKern, RechteKernFix1…14 und TaskManager*: 293 erfolgreich, 0 Fehler (`T-0826b-waechter-kern.trx`). T0763Fix1Tests: 7 erfolgreich. App `T0763SystemAlltagUi` und `TaskManager_Ui`: Total 10, Failed 0. |
| Release-Bau | `dotnet build Trendo.sln -c Release --no-incremental`: 0 Fehler, 291 Warnungen (`T-0826b-bau-release.log`). |

**Offen:** Kein neuer Volltest. Die Task-Manager-Seite der App ist nur über ihre UI-Tests geprüft, nicht am echten Fenster unter Last. Warum der alte Durchlauf unter Volllast so langsam war (vermutlich `MainModule` je Prozess bei verdrängtem Faden), ist nicht einzeln gemessen. Die neue Reihenfolge liefert die Prozessorzeiten unabhängig davon aus einem Augenblick.

---

## Nachtrag T-0826c: vier zeitabhängige Fehler aus dem dritten Volltest

**Anlass:** Dritter Volltest auf 345752ebe: 9107 grün, 4 rot, 143 übersprungen. Jeder rote Test wurde einzeln untersucht. Die Ursache ist jeweils mit einem Experiment oder einer Ablaufspur belegt, nicht durch längere Wartezeiten überdeckt.
**Kopie:** `%TEMP%\trendo-auftrag-T-0826c`, derselbe Zweig.

### 1. T-0729 `TempAufraeumen_Ui.Typical_run_leaves_nothing` (gruppe-1)

| Punkt | Inhalt |
|---|---|
| Befund | Der Kindprozess scheiterte an `Assert.Empty(Directory.GetDirectories(run, "trendo-chrome-*"))`. xUnit hatte den Pfad gekürzt (`t0729-aa5a···`); der echte Ordner heißt `t0729-aa5a8113`. Er enthielt ein Chrome-Profil mit 19 Dateien, alle geschrieben in der ersten Sekunde nach dem Chrome-Start. Auch das spätere `TempDir.Delete` des äußeren Tests schlug fehl, und das lief erst nach dem Ende des Kindprozesses. Bei der Untersuchung hielt kein Prozess den Ordner mehr (Restart Manager), es lief auch kein Chrome mit diesem Profil. |
| Ursache | **Fehler im Produkt (`WebsitePreview`), nur unter Last sichtbar.** Nach der Vorschau wartete Trendo nur auf den Chrome-Hauptprozess (`WaitForExit(3000)`) und versuchte dann 5 s lang, das Profil zu löschen. Die übrigen Chrome-Prozesse sind zwar beendet, Windows baut sie unter Last aber erst viel später ab. Bis dahin halten sie ihre Dateien offen (`Cookies`, `lockfile`, `.bdic`). Messung unter künstlicher Volllast: Profil blieb in 23 von 25 bzw. 7 von 10 Läufen liegen, Halter laut Restart Manager waren die beendeten Chrome-Prozesse, und bis zum Abbau vergingen 9 bis 55 s. Kein Chrome-Prozess lag außerhalb des Jobs. Das Beenden selbst ist also zuverlässig (`T-0826c-experimente/`). Ob die Prozesse höhere Priorität bekommen, ändert nichts Messbares; verworfen. |
| Änderung Produkt | `src/Trendo.Core/ProcessJob.cs`: neu `TerminateAndWait(TimeSpan)`. Holt vor dem Beenden einen Griff auf jeden Prozess im Job und prüft mit `IsProcessInJob`, dass die Nummer nicht inzwischen neu vergeben ist. Danach folgt `TerminateJobObject`; zurück kommt die Methode erst, wenn alle diese Prozesse fort sind und der Job keinen aktiven Prozess mehr meldet. `src/Trendo.App/WebsitePreview.cs`: wartet damit (höchstens 90 s, im Thread-Pool) auf das Ende aller Chrome-Prozesse, bevor das Profil gelöscht wird. Das Löschen mit Wiederholungen bleibt als zweite Stufe. |
| Test | unverändert; neu `tests/Trendo.Core.Tests/T0826cProcessJobTests.cs` (2 Tests): Ein Kindprozess hält eine Datei offen; nach `TerminateAndWait` ist sie ohne Wiederholung löschbar. Auf einem leeren Job kehrt die Methode sofort zurück. |
| Aufgeräumt | `%TEMP%\t0729-aa5a8113` (der im Auftrag mit dem gekürzten Namen `t0729-aa5a` gemeinte Ordner), mit literalem Pfad. |

### 2. W0b `W0b_Look.Customize_persisted` (gruppe-5)

| Punkt | Inhalt |
|---|---|
| Befund | `Directory.Delete(root, true)` direkt nach `w2.Close()`: „audit.jsonl wird von einem anderen Prozess verwendet“. |
| Ursache | **Das Protokoll hält die Datei nicht offen.** `AuditLog` öffnet sie für jeden Eintrag und schließt sie danach (`using`). Eine vorübergehende Ablaufspur in `AuditLog` (wieder entfernt) zeigte, wer sie öffnet. Beim Start legt jedes Fenster zwei Hintergrundläufe an, die gewollt unabhängig vom Fenster weiterlaufen: die Selbstheilung `StartupHeal` (liest und schreibt das Protokoll) und die geplante Sicherung (liest alle Daten und schreibt ins Protokoll). Unter Last lief die Selbstheilung des zweiten Fensters 0,4 bis 0,7 s vor dem Schließen; etwas mehr Last verschiebt sie hinter das Schließen und damit in das `Directory.Delete`. Die Annahme des Tests „nach `Close` berührt nichts mehr den Ordner“ stimmt also nicht. Die Tests W3 und T0763 warten deshalb schon ausdrücklich auf `StartupHeal`. |
| Änderung Produkt | `src/Trendo.App/MainWindow.Setup.cs`: Die geplante Sicherung beim Start war ein `_ = Task.Run(...)` ohne Griff. Jetzt ist sie als `StartupBackup` lesbar, wie `StartupHeal`; das Verhalten bleibt gleich. |
| Änderung Test | `tests/Trendo.App.Tests/UiTests.cs`: `W0b_Look.Remove(root, w, w2)` wartet auf `StartupHeal` und `StartupBackup` beider Fenster (höchstens 2 min, sonst rot) und löscht erst dann. Alle Prüfungen des Tests sind unverändert. |

### 3. T-0824k `T0824kTests.Blender_endet(abbruch: True)` (kern)

| Punkt | Inhalt |
|---|---|
| Befund | „Das Programm lief weiter.“ Die Ersatz-Befehlsdatei schrieb ihre Marke nach festen 3 s (`ping -n 4`). |
| Ursache | **Der Test prüfte zu früh, das Produkt beendet zuverlässig.** In allen grünen Volltest-Läufen dauerte der Lauf bis zum Abbruch 0,6 bis 2,6 s, im roten 7,6 s (Testdauer 12,6 s minus 5 s Wartezeit). Trendo las die erste Zeile also erst, als die 3 s der Befehlsdatei schon vorbei waren; da war das Programm fertig und hatte die Marke geschrieben, bevor es abgebrochen werden konnte. Der genaue Produktablauf (Start, Job, erste Zeile, sofort `Kill(true)`) beendete unter Volllast 200 von 200 Läufen ohne Marke (`killprobe2`). Fremdes Blender war nicht beteiligt; das Ersatzprogramm ist eine eigene Befehlsdatei. |
| Änderung Test | `tests/Trendo.Core.Tests/T0824kSpielTests.cs`: Die Befehlsdatei wartet jetzt auf eine Freigabedatei, die der Test erst **nach** dem Abbruch anlegt (Abfrage etwa jede Sekunde, höchstens 2 min). Lebt der Prozess nach dem Abbruch noch, sieht er die Freigabe und schreibt die Marke. Der Test ist dann rot, egal wie langsam der Rechner ist. Die Aussage ist schärfer als vorher: Vorher konnte ein spät abgebrochener Prozess unbemerkt bleiben oder ein richtig beendeter rot werden. |

### 4. T-0766 N12 `T0766_Gegenpruefung3.N12_compile_slots` (kern)

| Punkt | Inhalt |
|---|---|
| Befund | Erwartet „Trendo übersetzt noch eine andere Erweiterung …“, erhalten „“: Das kleine Modul lief. |
| Ursache | **Kein Wettlauf im Produkt.** `CompileSlots` (Semaphore mit 2 Plätzen) wird nur im `finally` der Übersetzung freigegeben, auch bei verworfener Übersetzung; ein dritter gleichzeitiger Platz ist nicht möglich. Der Messfaden des Tests sah nie mehr als 2. Der Test prüfte aber erst `CompilesRunning == 2` und rief dann das kleine Modul auf. Das wartet laut Produkt bis zu 1 s auf einen freien Platz. Die beiden belegenden Übersetzungen stammten aus der Not-Stopp-Serie und konnten in dieser Sekunde fertig werden; dann bekommt das kleine Modul den Platz zu Recht. Gemessen braucht das größte erlaubte Modul (20 000 Funktionen, laut Fix2-Test der langsamste Fall) hier 1,5 bis 3,1 s und nicht „~3 s“. Außerdem lief die Prüfung nur, wenn zufällig zwei Plätze belegt waren. |
| Änderung Test | `tests/Trendo.Core.Tests/ExtensionSandboxFix3Tests.cs`: Die Prüfung läuft jetzt immer. Nach der Serie belegen zwei frische Übersetzungen beide Plätze, und zwar über die Zeitgrenze (1 ms) statt über einen Not-Stopp: Ein 30-ms-Not-Stopp kann unter Last schon vor dem Warten auf den Platz greifen, dann wäre gar keiner belegt. Erst wird `CompilesRunning == 2` geprüft, dann folgt sofort das kleine Modul, und „übersetzt noch“ wird ohne Bedingung verlangt. Das Protokoll nennt Startzeit, Antwortzeit und das Ende beider Übersetzungen. `WaitIdle` wartet höchstens 120 statt 30 s; die Prüfung `CompilesRunning == 0` danach bleibt. |

### Nachweise (`reports/T-0826a/`)

| Prüfung | Ergebnis |
|---|---|
| Einzeln, je 10 Läufe in eigenen Prozessen (`T-0826c-einzeln/`) | 10 von 10 grün für T-0729 (8,8–16,8 s), W0b (2,8–3,8 s) und Kern (je 5 von 5: Blender_endet beide Fälle, N12, beide `T0826cProcessJobTests`). N12: kleines Modul ab 18–34 ms, Antwort „übersetzt noch“ nach 1002–1017 ms, das Paar war erst nach 1468–3131 ms fertig. |
| Volllast, je 10 Läufe (`T-0826c-volllast/`) | 10 von 10 grün in allen drei Gruppen, ROT 0. Eigener Lastprozess (Python, 16 Rechenprozesse auf 16 Kernen), nach der Serie über die notierte PID samt Kindern beendet (17 Prozesse, `lastprozess.txt`). T-0729 89,3–105,7 s, W0b 6,1–17,1 s. N12: kleines Modul ab 111–697 ms, Antwort nach 1004–1605 ms, Paar fertig nach 2966–6833 ms. Ein Lastprozess für die Experimente wurde ebenso über seine PID beendet. |
| Ursachen-Experimente (`T-0826c-experimente/`) | Quelltexte und Ausgaben `killprobe*.cs`, `rmprobe.cs`, Übersicht in `LIESMICH.txt`. Ablaufspur W0b: `T-0826c-w0b-ablaufspur.txt`. |
| Wächter / Umfeld Kern | `dotnet test --filter` für T0777KatalogBeleg, T0777StilleTests, NoFixedUserTests, RechteKern, RechteKernFix1…14, T0796NurLokal, alle T0766-Sandbox-Klassen, T0824kTests und T0826cProcessJobTests: 491 erfolgreich, 0 Fehler, 1 übersprungen (ECHT-Godot nur mit `TRENDO_T0824A_GODOT`) (`T-0826c-waechter-kern.trx`). |
| Umfeld App | W0b_Look, TempAufraeumen_Ui, WebsitePreviewTests, T0718WebVeroeffentlichen_Ui/_Browser, VectorStudios_Ui, T0763SystemAlltagUi: Total 26, Failed 0, Skipped 1 (Kindprozess-Test, läuft nur als Kind) (`T-0826c-app-umfeld.trx`). X02_Ui und SYS04_Ui: Total 2, Failed 0 (`T-0826c-app-x02.trx`). |
| Release-Bau | `dotnet build Trendo.sln -c Release --no-incremental`: 0 Fehler, 291 Warnungen wie vorher, keine davon in den geänderten Dateien (`T-0826c-bau-release.log`). |

**Offen:** Kein neuer Volltest. N12 hängt weiter davon ab, dass das größte erlaubte Modul länger als etwa 1 s übersetzt. Hier waren es ohne Last mindestens 1,47 s, unter Last mindestens 2,97 s. Ein deutlich schnellerer Rechner bräuchte eine andere Anordnung, denn größere Module lässt das Produkt nicht zu. Unter künstlicher Volllast wartet die Chrome-Vorschau jetzt bis zum wirklichen Ende ihrer Prozesse (T-0729: 89–106 s statt sonst 9–17 s); unter normaler Last ist das nicht spürbar. In `UiTests.cs` löschen zwei weitere Tests (`W0b-06 Theme_switch`, Einrichtungsassistent Zeile 408) den Datenordner ebenfalls direkt; sie waren nicht rot und sind unverändert. Dieselbe Abhilfe (`Remove`) wäre dort möglich.

---

## Nachtrag T-0826d: zwei Fehler aus dem vierten Volltest, Durchsicht nach denselben Mustern

**Anlass:** Vierter Volltest auf 4df2ccd14: 9110 grün, 2 rot, 144 übersprungen. Alle Tests aus T-0826a bis c waren grün.
**Kopie:** `%TEMP%\trendo-auftrag-T-0826d`, derselbe Zweig.

### 1. S3-09 `VideoLipSync_Ui.Lipsync_track` (gruppe-4)

| Punkt | Inhalt |
|---|---|
| Befund | `Assert.Single()` auf die Clips der Zeitleiste fand keinen Clip. Der Test dauerte 70,1 s. |
| Ursache | **Der Test wartete eine feste Zeit, das Produkt arbeitet richtig.** Der Knopf „Mundbilder erzeugen und prüfen“ startete `EditLipSync` ohne Griff (`_ = …`). Der Test wartete danach 300 × 20 ms, also etwa 6 s, darauf, dass ein Clip erscheint. `EditLipSync` setzt das Prüfergebnis (`EditLipVideoLast`, im Test grün) aber **vor** der Vergleichsvorschau. Für die Vorschau laufen danach noch mehrere echte FFmpeg-Aufrufe (Mundbilder und Video), erst dann kommt der Clip in die Zeitleiste. Dauer in den Volltests 1 bis 3: 5,6 / 4,2 / 16,1 s, im vierten 70,1 s. Unter Last reichten die 6 s für das Rendern nicht. |
| Änderung Produkt | `src/Trendo.App/MainWindow.VideoLipSync.cs`: Der über den Knopf gestartete Lauf ist als `EditLipTask` lesbar, wie `HardwareScanTask` (T-0826a). Das Verhalten bleibt gleich. |
| Änderung Test | `tests/Trendo.App.Tests/VideoLipSyncUiTests.cs`: Der Test wartet auf das Ende von `EditLipTask` (höchstens 5 min, sonst rot) und verlangt zusätzlich, dass der Lauf `true` meldet. Alle Prüfungen danach (genau ein Clip, Titel, Ton, Dauer 3,2 s, JSON, Moho, Rückgängig) sind unverändert. |

### 2. T-0726 A2 `T0726Offen.Code_drafts_locked_across_processes` (kern)

| Punkt | Inhalt |
|---|---|
| Befund | `IOException`: `…\daten\sperre-42116.txt` ist von einem anderen Prozess belegt, beim `File.ReadAllText` im Test. |
| Ursache | **Kein Fehler in Trendos Sperrlogik.** `sperre-<pid>.txt` ist nicht Trendos Sperre; Trendos Sperren liegen unter `programme/sperren`. Die Datei ist die Meldedatei des Test-Hilfsprogramms `Trendo.CrashProbe`, das darin „gesperrt“ bzw. „besetzt“ meldet. Das Hilfsprogramm schrieb sie mit `File.WriteAllText`: Die Datei entsteht dabei zuerst und ist danach zum Schreiben geöffnet (Freigabe nur Lesen). Der Test wartete nur darauf, dass die Datei *existiert*, und las sie in dieser Lücke. Ein Lesen, das andere Schreiber nicht zulässt, scheitert dann an der offenen Schreibverbindung. Unter Last ist die Lücke lang genug. Der Test las also zu früh. Dazu kam eine feste Wartezeit (300 × 50 ms) für den Start des Hilfsprogramms über `dotnet`. |
| Änderung Test-Hilfsprogramm | `tests/Trendo.CrashProbe/Program.cs`: Die Meldung wird vollständig als `sperre-<pid>.txt.tmp` geschrieben und dann mit `File.Move` umbenannt. Sie erscheint also erst fertig. Das gilt auch für `ProgramCrashTests.Lock_survives_until_process_dies`, der dieselbe Meldung liest. |
| Änderung Test | `tests/Trendo.Core.Tests/T0726OffenTests.cs`: Der Test wartet, bis die Meldung da ist. Er ist sofort rot, wenn das Hilfsprogramm endet, und spätestens nach 2 min; vorher wartete er fest 15 s. Die Prüfungen sind unverändert. |

### 3. Durchsicht nach denselben Mustern (14 Stellen geändert)

| Muster | Geändert | Bewusst gelassen |
|---|---|---|
| Fester Warteschleifen-Zähler, dann `Assert.Single`/`Empty`, oder ein Hintergrundlauf ohne Griff | VideoLipSync (siehe 1, Griff `EditLipTask`). T0726 A2 (siehe 2). Bei zehn Stellen wird die Obergrenze als Zeit (60 s) statt als Zahl von Durchläufen gemessen; die Schleife endet weiter, sobald die Bedingung erfüllt ist, die Prüfung danach bleibt gleich: `BambuProUiTests:29` (vorher 0,4 s), `TvStudioUiTests:168` (1 s), `W3UiTests:27` (1 s), `ModernUiTests:264` (2 s), `T0820aGeldUiTests:350` (2 s), `PhoneSendT0767Tests:204` (4 s), `T0787RezepteUiTests:176, 194` (je 10 s, warten auf das Besetzt-Kennzeichen), `T0820aGeldUiTests:289, 341` (je 10 s). | Etwa 210 weitere feste Warteschleifen ohne `Single`/`Empty` direkt danach. Die meisten haben großzügige Budgets oder warten auf ein Besetzt-Kennzeichen; ohne Befund wird nicht pauschal umgebaut. |
| `Directory.Delete` direkt nach `Close` oder einem Kindprozess | `UiTests.cs`: `W0b-06 Theme_switch` und `W0_SetupWizard.Wizard_flow` nutzen jetzt wie W0b-02 `W0b_Look.Remove`, das auf Selbstheilung und Startsicherung wartet. | `ChatAttachT0734`, `T0821k2Nachrunde`, `T0825d`, `T0825a`, `ScanCoverage`: Dort wird ein eigener Testordner gelöscht, nicht der Datenordner des Fensters. Die Hintergrundläufe schreiben dort nicht hinein. |
| Feste Zeitgrenzen ohne `Lastmessung` | – | Etwa 100 Prüfungen der Art „Oberfläche frei / Abbruch schnell“ (z. B. `T0762GitHubNachbau:400` < 300 ms, `T0781Runde2` < 1,5 s, `ReferenzStudioSpiele:65` < 1,5 s). Hier *ist* die Zeit die Aussage. `Lastmessung` gibt es nur im Kern-Testprojekt, ein Umbau müsste Fall für Fall begründet werden. Keine davon war in vier Volltests rot. |

### Nachweise (`reports/T-0826a/`)

| Prüfung | Ergebnis |
|---|---|
| Die zwei roten Tests einzeln, je 10 Läufe in eigenen Prozessen (`T-0826d-einzeln/`) | Lipsync 10 von 10 grün (6,3–10,2 s), T-0726 A2 10 von 10 grün (189–375 ms). |
| Volllast, je 10 Läufe (`T-0826d-volllast/`) | Lipsync 10 von 10 grün (39,8–42,0 s; die alte feste Wartezeit von etwa 6 s hätte nie gereicht), T-0726 A2 10 von 10 grün (405–571 ms). Eigener Lastprozess (Python, 16 Rechenprozesse), über die notierte PID 17888 samt Kindern beendet (17 Prozesse, `lastprozess.txt`). |
| Mitgeänderte Klassen, je einmal einzeln und unter Last | App: VideoLipSync_Ui, BambuPro_Ui, TvStudioUiTests, CORE11_Ui, Modern_Ui, T0820aGeld_Ui, PhoneSendT0767Tests, T0787Rezepte_Ui, W0b_Look, W0_SetupWizard: einzeln und unter Last je Total 48, Failed 0, Skipped 2. Übersprungen sind die Echtläufe T-0820a und T-0787, die nur mit eigener Umgebungsvariable und Ollama starten. Kern: T0726Offen und ProgramCrashTests je 17 von 17 grün (`*-klassen.trx`). |
| Kern-Wächter | T0777KatalogBeleg, T0777StilleTests, NoFixedUserTests, RechteKern mit Fix1…14, T0796NurLokal, T0726Offen, ProgramCrashTests, T0826cProcessJobTests: 398 erfolgreich, 0 Fehler (`T-0826d-waechter-kern.trx`). |
| Release-Bau | `dotnet build Trendo.sln -c Release --no-incremental`: 0 Fehler, 291 Warnungen wie vorher, keine neue in geänderten Dateien (`T-0826d-bau-release.log`). |

**Offen:** Kein neuer Volltest. Rund 210 weitere feste Warteschleifen und etwa 100 feste Zeitgrenzen sind nicht umgebaut (siehe Tabelle 3); sie sind die wahrscheinlichsten Kandidaten, falls ein weiterer Volltest neue lastabhängige Fälle zeigt.

## Nachtrag T-0826e: LibreOffice-Kopie scheitert an einer Sperrdatei im Original

**Anlass:** Fünfter Volltest auf 438ce5b17: 9110 grün, 2 rot. Beide roten Tests sind echte Kern-Läufe aus T-0820a.
**Kopie:** `%TEMP%\trendo-auftrag-T-0826e`, derselbe Zweig.

| Test | Fehler im Volltest |
|---|---|
| `T0820a_Fremd.Kalkulation_xlsx_in_LibreOffice` | `FileNotFoundException …\TrendoWerkzeuge\libreoffice\App\libreoffice\program\opencl\.~lock.cl-test.ods#`, ausgelöst in `T0776_LoKopie.Exe`, Zeile 688 (Größenberechnung vor dem Kopieren). |
| `T0820a_Fremd.Listen_csv_in_LibreOffice` | `InvalidOperationException` „Die LibreOffice-Kopie ist schon einmal gescheitert: “. Das ist eine Folge des ersten Fehlers. Die Meldung war leer, weil der Fehler vor dem `try` lag und deshalb nicht gemerkt wurde. |

### Ursache (belegt)

| Punkt | Inhalt |
|---|---|
| Wo kopiert wird | Nur im **Testhelfer** `T0776_LoKopie` (`tests/Trendo.Core.Tests/T0776FremdnachlaufTests.cs`), der Fixture aller LibreOffice-Echttests. **Das Produkt kopiert LibreOffice nicht.** `src` enthält keine Kopie des Werkzeugordners. Die Kopierstellen in `src` (`Extensions.CopyDir`, `GameRelease.CopyDir`, `FileBrowser.CopyDir`, `FreePort.RunAsync`) kopieren eigene Dateien von Trendo oder des Nutzers, keinen fremden Programmordner. |
| Wer die Datei anlegt | LibreOffice selbst. Beim OpenCL-Selbsttest öffnet es `program\opencl\cl-test.ods` im **Programmordner** und legt dafür `.~lock.cl-test.ods#` an. Nach etwa 2 s löscht es die Datei wieder. Eigener Versuch: soffice aus dem Original mit eigenem Profil gestartet. Die Sperrdatei war nach 2,93 s zu sehen und nach dem Ende (4,9 s) wieder weg. |
| Wer parallel lief | Laut `kern.trx` lief `SheetFunctionTests.Same_as_libreoffice` („T-0228 E4: Abgleich mit LibreOffice Calc“) von 05:53:03,3 bis 05:53:16,9. Dieser Test startet soffice direkt aus dem Original. Die Kopie scheiterte um 05:53:15,3. |
| Ablauf | Die Kopie zählte die Sperrdatei mit auf. LibreOffice löschte sie. Danach fand `new FileInfo(f).Length` sie nicht mehr. Dasselbe Rennen bestand beim `File.Copy` und in `Snapshot` (Begin/EndCase), weil auch dort jede Datei erneut geöffnet wird. |

### Änderungen (nur Tests)

| Datei | Änderung |
|---|---|
| `tests/Trendo.Core.Tests/ProgrammKopie.cs` (neu) | Kopierregel für Programmordner. Sperrdateien `.~lock.*#` werden nie kopiert. Eine Datei, die zwischen Aufzählen und Kopieren verschwindet, wird übersprungen und genannt. „Verschwunden“ heißt: das Kopieren scheitert **und** die Quelle ist danach, auch nach bis zu 0,5 s Warten, nicht mehr da. Ein verschwundener Unterordner wird ebenso übersprungen. Dafür gibt es einen eigenen Durchlauf je Ebene, denn die rekursive .NET-Aufzählung bricht in diesem Fall mit „Zugriff verweigert“ ab (im Test nachgewiesen). Jeder andere Fehler bricht ab: Datei noch da, aber nicht lesbar; Ziel nicht schreibbar; Quelle fehlt. Größe und Zeit kommen aus den Verzeichnisdaten, ohne die Datei erneut zu öffnen. |
| `T0776FremdnachlaufTests.cs` (`T0776_LoKopie`) | `Exe` nutzt `ProgrammKopie`. Größenberechnung und Kopie liegen beide im Fehlerpfad, so ist der gemerkte Fehler nie mehr leer. **Neuer Versuch:** Nach einem vorübergehenden Fehler kopiert der nächste Fall neu, höchstens 3 Versuche. Vorübergehend sind: Freigabe- oder Sperrverletzung, Datei oder Ordner kurz nicht gefunden, während der Installationsordner noch da ist. Ein echter Fehler sperrt alle Folgefälle mit Meldung und Anzahl der Versuche („endgültig gescheitert (n Versuch(e))“), wie bisher. Beispiele: Quelle fehlt, kein Zugriff, Laufwerk voll. Ebenso sperrt der dritte vorübergehende Fehlschlag. Die Teilkopie wird bei jedem Fehlschlag gelöscht, wie bisher. `Snapshot` übersteht verschwundene Dateien und zählt Sperrdateien nicht mit (der Stand des Originals wird nur gemeldet, nicht geprüft). `Note` nennt übersprungene Sperrdateien, verschwundene Dateien und die Nummer des Versuchs. Ein Testhaken `Exe(original, vorJederDatei)` und `CopyAttempts`/`LastCopyRoot` dienen nur den neuen Tests. |
| `T0820aFremdTests.cs` | Beide Echttests schreiben `loKopie.Note` in ihren Beleg, wie T-0776. Erst dadurch ist sichtbar, ob eine Sperrdatei übersprungen wurde. Die Prüfungen sind unverändert. |
| `T0763SystemAlltagTests.cs` (X-02) | Dieselbe Art Programmkopie (installiertes Trendo wird kopiert) nutzt jetzt `ProgrammKopie.Kopiere`. Fehlt dadurch eine Paketdatei in der Kopie, bleibt der Test rot, denn „Kopie vorher“ muss ohne Abweichung sein. Der Beleg nennt das Kopierergebnis. |

Weitere Programmkopien gibt es nicht. Alle LibreOffice-Echttests (T0776, T0780, T0787, T0788, T0799, T0800, T0804, T0820a, T0821a) nutzen dieselbe Fixture `T0776_LoKopie` und sind damit mitbehoben.

### Neue Tests

| Test | Aussage | Auf 438ce5b17 |
|---|---|---|
| `T0826e_KopieRennen.Copy_survives_vanishing_files` | Ein zweiter Faden legt im Ersatz-Programmordner (2500 feste Dateien) laufend `.~lock.cl-test-n.ods#` und `zz-n.tmp` an und löscht sie nach etwa 1 ms wieder, wie das fremde LibreOffice. Die Kopie muss gelingen. Alle festen Dateien müssen bytegleich sein, und keine Sperrdatei darf kopiert werden. Der Test nutzt nur Schnittstellen, die es schon in 438ce5b17 gibt. | **5 von 5 rot**, geprüft in einem eigenen Arbeitsbaum auf 438ce5b17 mit nur dieser Testdatei. Viermal kam `FileNotFoundException` auf `.~lock.cl-test-n.ods#` bzw. `zz-n.tmp`, wie im Volltest. Einmal wurde eine Sperrdatei mitkopiert. |
| `T0826e_Kopie.Vanishing_file_and_lock_skipped` | Der Haken löscht eine Datei genau zwischen Aufzählen und Kopieren. Sie wird übersprungen und in `Note` genannt. Die Sperrdatei wird nicht angefasst. Der leere Ordner, Umlaute im Pfad und alle festen Dateien bleiben erhalten. | Neue Schnittstelle |
| `T0826e_Kopie.Vanishing_folder_skipped` | Ein Unterordner samt Inhalt verschwindet während des Kopierens. Er wird übersprungen, der Rest ist vollständig. | Neue Schnittstelle |
| `T0826e_Kopie.Locked_file_fails_then_retry` | Eine Datei ist noch da, wird aber exklusiv gehalten. Das ergibt eine `IOException` mit Freigabeverletzung, kein „verschwunden“, und die Teilkopie wird gelöscht. Der nächste Fall kopiert neu und gelingt („Versuch 2“). | Neue Schnittstelle |
| `T0826e_Kopie.Locked_file_three_attempts_then_blocked` | Bleibt die Datei gesperrt, ist nach 3 Versuchen Schluss. Danach sperrt der Fehler mit seiner Meldung, auch wenn die Datei wieder frei ist. | Neue Schnittstelle |
| `T0826e_Kopie.Missing_source_blocks_at_once` | Fehlt der Installationsordner, ist das ein echter Fehler. Er sperrt sofort, die Meldung nennt den Pfad, es gibt keinen zweiten Versuch. | Neue Schnittstelle |
| `T0826e_Kopie.Lock_name_rule` | Nur `.~lock.<Name>#` gilt als Sperrdatei. Ähnliche Namen werden kopiert. | Neue Schnittstelle |

### Nachweise (`reports/T-0826a/`)

| Prüfung | Ergebnis |
|---|---|
| Beide T-0820a-Echttests, 5 Läufe einzeln (`T-0826e-einzeln/`) | 5 von 5 grün, je 37–43 s. Parallel startete eine eigene LibreOffice-Schleife aus dem Original mit neuem Profil je Start (13–14 Starts je Lauf, 5–6 Sperrdateien `program\opencl\.~lock.cl-test.ods#` gesehen). PIDs stehen in `T-0826e-einzeln-n-eigenes-lo.log`. Kopie: 14749 Dateien, 883 MB, 13,6–14,2 s, immer Versuch 1. In diesen Läufen lag beim Aufzählen von `opencl` zufällig keine Sperrdatei. |
| Dieselben 5 Läufe unter Volllast (`T-0826e-volllast/`) | 5 von 5 grün, je 140–158 s. Eigener Lastprozess `vollast.py` (Python, 16 Rechenprozesse) mit PID notiert und danach per `taskkill /T` beendet (17 Prozesse). Dazu wieder die eigene LibreOffice-Schleife. **In 4 von 5 Läufen traf die Kopie genau den Volltest-Fall:** Der Beleg nennt „Sperrdateien nicht mitkopiert: `program\opencl\.~lock.cl-test.ods#`“, die Kopie dauerte 24,5–26,5 s, Versuch 1, beide Tests grün. |
| Neue T-0826e-Tests | 5 Läufe einzeln: je 7 von 7 grün. 5 Läufe unter Volllast: je 7 von 7 grün. |
| Kern-Wächter und betroffene Klassen | T0777KatalogBeleg, T0777Stille, NoFixedUser, RechteKern mit Fix1…14, T0796NurLokal, T0808PlattenWaechter, alle T0776-Klassen, T0763 (mit X-02, echt gelaufen, 10,6 s), T0780/T0787/T0788Fremd, T0799OfficeRest, T0800Wackler, T0804LoBeobachtung, T0820a_Fremd, T0821aFremd, T0826e: 439 erfolgreich, 0 Fehler, 0 übersprungen (`T-0826e-waechter-kern.trx`). |
| Release-Bau | `dotnet build Trendo.sln -c Release --no-incremental`: 0 Fehler, 291 Warnungen wie vorher, keine neue in geänderten Dateien (`T-0826e-bau-release.log`). |

Die eigenen soffice-Prozesse der Serien endeten alle von selbst. Ein versehentlich mit falschem Argument gestarteter eigener Versuch (soffice.exe PID 44548 mit soffice.bin 30048 und Kindprozess 34244) hing. Ich habe ihn über die selbst geprüfte Kommandozeile (eigenes Profil in der Auftragskopie) per `taskkill /T` auf genau diese PID beendet. Danach lief kein soffice mehr, und in `program\opencl` lag nur `cl-test.ods`. Fremde Office-Prozesse liefen nicht und wurden nicht angefasst.

**Offen:** Kein neuer Volltest. Sieben weitere Testklassen (`SheetChartPdfTests`, `SheetExtrasTests`, `SheetFilesTests`, `SheetFunctionTests`, `SlideTests`, `T0701TabellePraesentationTests`, `TextProTests`) starten LibreOffice weiterhin direkt aus dem Original. Sie verändern damit `program\opencl` und `share\uno_packages\cache` im Werkzeugordner, wie T-0776 es schon beschrieben hat. Das Rennen ist jetzt in der Kopie abgefangen. Die Ursache im Original bleibt aber, bis diese Klassen ebenfalls die Kopie nutzen. Das wäre ein eigener Umbau.

## Nachtrag T-0826f: drei Fehler aus dem sechsten Volltest, Durchsicht fester Zeitgrenzen

**Volltest 6 auf 58ca45391:** 9116 grün, 3 rot, 144 übersprungen. Alle drei waren in den Volltests 1 bis 5 grün. Laufordner nur gelesen.

### Ergebnis je Test

| # | Test | Ursache (belegt) | Einordnung | Änderung |
|---|---|---|---|---|
| 1 | gruppe-5 `WebDesignStufe3_Browser.Real_browser_stufe3` („W3, W2, Z5, W4 in echtem Chrome …“) | Lief 3:14 min und endete mit „Zeitüberschreitung“: `Cli.Run(node, …, timeoutMs: 180_000)` hat eine feste Frist von 180 s. Ohne Last dauert der Test 7–10 s (Volltest 5: 7,2 s). In meiner Lastserie brauchte er 106–219 s, zweimal über 180 s (219 s und 188 s). Das Programm arbeitete also noch und hing nicht. | Testgrenze | Neuer Helfer `EchtLauf`, beschrieben unter „Neue Bausteine“. Abgebrochen wird erst nach 90 s ohne jede Arbeit (weder Rechenzeit noch Ausgabe) oder an der Obergrenze von 10 min. `pruefe-stufe3.mjs` schreibt Fortschrittszeilen nach stderr, damit ein Abbruch zeigt, wo es hing. Schließt Chrome die Verbindung, enden alle offenen Anfragen sofort mit Meldung. Vorher wartete das Skript in diesem Fall ewig. Die Prüfungen selbst sind unverändert. |
| 2 | kern `T0809CodeTreeZiehen.Echter_Papierkorb_zurueckholen` (T-0809 Punkt 3) | **Fehler im Produkt.** Windows hatte die ersetzte Datei in den Papierkorb gelegt. Im Papierkorb der Person liegt `$IAYAXTB.txt` mit `$R`, gelöscht um 07:21:05,799 (Teststart 07:21:05,528), Originalpfad `…\trendo-t0809-echt-8eb8e1a1\src\trendo-t0809-baum.txt`. `FileBrowser.FindInWindowsRecycleBin` las den Papierkorb aber nur ein einziges Mal und lieferte null. Für Trendo galt die Datei damit als „endgültig gelöscht“, und Rückgängig wäre verloren gewesen. Die Ursache: Ein anderer Prozess (Shell, Suche oder Virenschutz) hält einen frisch angelegten `$I`-Vermerk unter Last kurz offen. Belegt durch zwei Beobachtungen. Erstens scheiterte meine Probe beim Löschen eines frischen `$I` mit „wird von einem anderen Prozess verwendet“. Zweitens scheiterte in Lauf 10 meiner Lastserie T-0806 N2 beim Aufräumen mit `IOException` auf `$I2PRO43.txt`. Der Test sah also nicht zu früh nach: Das Element lag schon im Papierkorb, wurde aber nicht gefunden. | Produkt | `FindInWindowsRecycleBin`: Ist das Element am alten Platz weg und noch nicht gefunden, sieht Trendo bis zu 3 s lang alle 50 ms erneut nach. Liegt es noch am alten Platz, wurde nichts gelöscht, und das Ergebnis ist sofort null. Im Normalfall trifft schon die erste Suche, es gibt also keine Wartezeit. Die volle Wartezeit fällt nur an, wenn Windows trotz bestandener Vorprüfung (`TrashProblem`) endgültig gelöscht hat. Laufwerke ohne Papierkorb, „sofort löschen“ und zu große Elemente lehnt die Vorprüfung schon vor dem Löschen ab. `Restore`: Das Löschen des `$I`-Vermerks nach dem Zurücklegen versucht es jetzt 2 s lang erneut. Vorher blieb dabei ein verwaister Eintrag im Papierkorb liegen. Das Zurücklegen selbst war schon geschehen. |
| 3 | kern `T0823kMcuTests.Erkennung_bleibt_schnell_und_stuerzt_nie_ab` | 32,6 s gegen die feste Grenze 30 s (Volltest 5: 23,95 s). Ohne Last braucht derselbe Teil 2,4–2,5 s, unter meiner Volllast 5,0–6,0 s (Lastfaktor 1,42–1,54). Der Volltest belastet also mehr als zehnfach. Gemessen wird reine Rechenzeit. | Testgrenze | Die 20 Grenzfälle mit je 400 000 Zeichen laufen über `Lastmessung.Measure` und `Lastmessung.Below` mit derselben Grenze von 30 s × Lastfaktor (höchstens × 4). Die 20 000 Zufallseingaben danach sind unverändert. Eine eigene Messung je Grenzfall bei 100 000, 200 000 und 400 000 Zeichen (`T-0826f-mcu-wachstum.txt`) zeigt lineares Wachstum, also keinen versteckten Produktfehler. Der teuerste Fall ist `netze[]={{` mit 746 ms bei 400 000 Zeichen. |

### Zusätzlich gefunden: axe-Prüfung im Teil2-Test lief mitten in das Einblenden der Seite

Der Teil2-Test („W5, Z1, W4, Z2 in echtem Chrome“, `pruefe-teil2.mjs`) läuft auf dem Volltest-PC nicht, weil axe-core dort fehlt. Um meine Änderung an diesem Test zu belegen, habe ich axe-core vorübergehend eingerichtet. Ohne Last war er grün, unter Volllast **4 von 5 rot**: „Editor-Vorschau: axe ohne schweren Befund – nav: color-contrast:5“.

| Schritt | Beleg (`T-0826f-diag-axe-nav.txt`) |
|---|---|
| Befund | Die erste axe-Prüfung der Navigation findet Text `#a6a6a7` auf `#f8f8f8` (Kontrast 2,29) und den Knopf `#ffffff` auf `#cba7ac`. Die Endfarben sind `#1d1d1f` und `#7a1f2b`. Die ganze Navigation ist also teilweise durchsichtig. Eine zweite axe-Prüfung kurz danach findet nichts. |
| Ursache | Beim Befund hat `MAIN.t-page` die Deckkraft 0,67, und auf ihr läuft eine Einblend-Animation (Web Animations API). Die Seite blendet nach dem Laden ein, axe lief etwa 1,4 s nach dem Laden. Die Wartestelle davor fragte nur `element.getAnimations()` ab, also die Bewegungen der Navigation selbst, nicht die eines Vorfahren. Außerdem gab sie nach 4 s auf. Es scrollte nichts, das DOM blieb unverändert, und die Schrift war geladen. |
| Einordnung | Das Testskript prüfte zu früh. Am Produkt ändert sich nichts: Im Ruhezustand ist der Kontrast in Ordnung, das zeigen die zweite Prüfung und alle Einzelläufe. |
| Änderung | `pruefe-teil2.mjs`: axe läuft erst, wenn keine endliche Bewegung mehr läuft: am Baustein, in ihm oder an einem Vorfahren (`document.getAnimations()`, nur Ziele, die den Baustein enthalten oder in ihm liegen). Endlose Bewegungen zählen nicht. Gewartet wird bis zu 20 s in Schritten statt 4 s. Die axe-Prüfung selbst ist unverändert. `pruefe-stufe3.mjs` bekommt dieselbe Ruhe-Bedingung vor seiner axe-Prüfung der Sammlung, denn auch dort läuft axe kurz nach dem Laden. |
| Nachweis | Teil2 unter Volllast: vorher 1 von 5 grün, nachher **5 von 5 grün** (56,7–125,3 s). Einzeln 5 von 5 grün (11,9–12,5 s). Stufe 3 mit axe: unter Volllast 3 von 3 grün (120,0–151,6 s), einzeln 5 von 5 grün (8,5–8,7 s). Danach habe ich den axe-Ordner `%TEMP%\trendo-axe` wieder gelöscht. |

### Neue Bausteine

| Datei | Inhalt |
|---|---|
| `src/Trendo.Core/ProcessJob.cs` | Neue Eigenschaft `CpuTime`: die Rechenzeit aller Prozesse im Job (Benutzer- und Kernelzeit, `JobObjectBasicAccountingInformation`), auch die der Kindprozesse wie der Chrome-Hilfsprozesse. Sonst unverändert. |
| `tests/Trendo.Core.Tests/EchtLauf.cs` (neu, auch in App.Tests eingebunden) | `EchtLauf.Run(exe, args, cwd, idle = 90 s, max = 10 min)` startet das Programm in einem eigenen `ProcessJob` und liest stdout und stderr mit. Einmal je Sekunde gilt als Arbeit: die Rechenzeit des Jobs ist um mindestens 50 ms gestiegen, oder es kam neue Ausgabe. Abgebrochen wird nur, wenn 90 s lang keine Arbeit kam („… das Programm hängt“), oder an der Obergrenze („… obwohl das Programm noch arbeitete“). Am Ende werden immer alle Prozesse des Jobs beendet. `Text` nennt Exitcode, Dauer, Rechenzeit, Abbruchgrund und die Ausgabe. |
| `tests/Trendo.Core.Tests/Lastmessung.cs` | Neue Überladung `Below(name, messung, grenze)` ohne Protokoll, für Klassen ohne `ITestOutputHelper`. Messwert, Faktor und Grenze stehen dann in der Fehlermeldung. |

### Neue Tests

| Test | Aussage | Auf 58ca45391 |
|---|---|---|
| `T0826f_Papierkorb.Found_although_info_file_is_held` | Ein zweiter Faden öffnet den frischen `$I`-Vermerk der Testdatei exklusiv und hält ihn 800 ms, wie es der fremde Prozess unter Last tut. Die Testdatei trägt eine eigene Endung, nur ihr Vermerk ist betroffen. Danach muss `Trash` die Lage im Papierkorb finden (`$R…`). Der Inhalt muss stimmen, `Restore` muss zurücklegen, und der `$I` muss danach weg sein. Fremde Einträge werden nie angefasst. Der Test räumt nur Einträge mit der eigenen Endung weg. | **5 von 5 rot** mit „Assert.NotNull() Failure: Value is null“, wie im Volltest. Danach blieb kein Eintrag zurück. |
| `T0826f_EchtLauf.Idle_process_is_stopped` | Ein Programm, das nichts mehr tut, wird nach der Ruhezeit beendet: rot, mit „keine Arbeit“. | neu |
| `T0826f_EchtLauf.Working_process_is_not_stopped` | Ein Programm, das länger rechnet als die Ruhezeit, läuft bis zum Ende und gilt als erfolgreich. Seine Arbeit ist als Rechenzeit sichtbar. | neu |
| `T0826f_EchtLauf.Max_limit_applies` | Ein Programm in einer Endlosschleife beendet die Obergrenze: rot, mit „Obergrenze“. | neu |
| `T0826f_EchtLauf.Children_are_cleaned_up` | Ein Kindprozess, den das Programm zurücklässt (wie Chrome-Hilfsprozesse), läuft danach nicht mehr. | neu |

### Durchsicht: feste Zeitgrenzen (21 Stellen umgestellt, die wahrscheinlichsten zuerst)

Ausgewählt nach Abstand zur Grenze im Volltest 5 und 6 (Dauern aus `kern.trx` und `testzeiten-app.tsv`). Die Grenzwerte sind überall unverändert. Nur fällt jetzt die Last heraus (Kern) bzw. zählt die Arbeit statt der Uhr (Chrome und Node).

| # | Stelle | Vorher | Jetzt | Warum diese |
|---|---|---|---|---|
| 1 | `T0823kMcuTests.Erkennung_bleibt_schnell…` | < 30 s Wanduhr | `Lastmessung`, 30 s × Faktor | Volltest-Fehler 3 |
| 2 | `T0824iResteTests.Listen_grenzen` (MCU, lange Listen) | < 60 s Wanduhr | `Lastmessung`, 60 s × Faktor | **Volltest 6: 58,0 s gegen 60 s**, der nächste Kandidat (ohne Last etwa 3 s) |
| 3 | `ImportTempoTests.Ooxml_unterminated_tags` | < 60 s | `Lastmessung`, 60 s × Faktor | ohne Last 10,1 s |
| 4 | `ImportTempoTests.Glb_node_graph_limit` | < 30 s | `Lastmessung`, 30 s × Faktor | 4,9–6,7 s |
| 5 | `T0787_GegenpruefungNeu.Import_20mb_boesartig` | < 20 s | `Lastmessung`, 20 s × Faktor | 3,8–4,4 s. Gemessen werden wie bisher die beiden `RezeptKit.Import`-Aufrufe. Neu liegt der Bau der Testeingabe (5-MB-JSON) außerhalb der Messung, weil er kein Produktcode ist. Die Prüfungen sind dieselben. |
| 6, 7 | `TvCommandsTests.Big_playlist` (erstes Lesen, zweites Lesen aus dem Zwischenspeicher) | < 20 s und < 2 s | je `Lastmessung` mit 20 s bzw. 2 s × Faktor | ganzer Test 3,1–3,6 s, das zweite Lesen ist knapp |
| 8 | `BambuVerbindenTests.Dreimf_bauteil_bombe` | < 10 s | `Lastmessung`, 10 s × Faktor | 2,6–5,4 s |
| 9 | `KreativKits4Tests.BibTex_offene_Klammern_schnell` | < 10 s | `Lastmessung`, 10 s × Faktor | Rechenzeit |
| 10 | `T0823b_Holz.Messung_grosser_plan` | < 8 s | `Lastmessung`, 8 s × Faktor | Rechenzeit |
| 11 | `T0825cDokuTests.Riesig` | < 20 s | `Lastmessung`, 20 s × Faktor | Rechenzeit |
| 12 | `WebDesignStufe3_Browser` (`pruefe-stufe3.mjs`) | 180 s fest | `EchtLauf` | Volltest-Fehler 1 |
| 13 | `WebDesignStufe3Qa_Browser` (`pruefe-daten.mjs`) | 180 s | `EchtLauf` | gleiche Bauart (Chrome) |
| 14 | `WebDesignStufe3Teil2_Browser` (`pruefe-skizze.mjs`) | 120 s | `EchtLauf` | Chrome |
| 15 | `WebDesignStufe2_Browser` (`pruefe-teil2.mjs`) | 180 s | `EchtLauf`, dazu die Ruhe-Bedingung vor axe | Chrome, axe-core |
| 16 | `WebDesignStufe2_Browser` (`pruefe-gestaltung.mjs`) | 120 s | `EchtLauf` | Chrome |
| 17, 18 | `WebDesignStufe2_Browser` (zwei `node -e`-Aufrufe: `anpassungenCss`, `wertZurZeit`) | je 30 s | `EchtLauf` | Node-Start unter Last |
| 19 | `WebDesignKi_Browser` (`pruefe-auswahl.mjs`) | 90 s | `EchtLauf` | Chrome |
| 20 | `WebDesignZ3` (`pruefe-kern.mjs`) | 60 s | `EchtLauf` | Node |
| 21 | `WebDesignZ3` (`pruefe-3d.mjs`, Software-Grafik) | 240 s | `EchtLauf` | Chrome mit 3D-Inhalt |

Dazu ein Aufräumfehler aus meiner Lastserie: `T0806CodeTreeOpsTests` (N2) löscht Datei und `$I`-Vermerk beim Aufräumen jetzt 5 s lang mit erneutem Versuch. Das ist derselbe kurz gehaltene Vermerk wie bei Fehler 2. Die Prüfungen sind unverändert.

**Bewusst nicht umgestellt:**

- Grenzen, die einen Abbruch oder eine Frist messen und keine Rechenzeit: `ExtensionSandbox*`, `ProgramCrashTests`, `T0726Offen`, `T0755`, `T0782*`, `TempDirTests`, `T0826cProcessJob`, `AgentRunTests`, `BlenderLinkTests`, `PhoneTransferTests`, `T0681Cli`, `T0762`, `CncCamTempo.Cancel_quickly`, `T0798LernenRest.Zeitgrenze_greift`, `T0825kPruef`.
- Rechenzeit-Grenzen mit großem Abstand im Volltest, wegen der Obergrenze von etwa 20 Stellen zurückgestellt: `ImportTempoTests` (6 weitere, 0,1–2,3 s gegen 30 s), `CncCamTempoTests` (1,2–1,5 s gegen 4/20 s), `DxfElementeT0760`, `DxfWohnungFraesenFix6`, `T0748GerberKiCad`, `T0772Verketten`, `T0781*`, `T0788Gegenpruefung`, `T0798LernenRest.K1` (< 50 ms), `T0803MatheRest`, `T0824aPixel`, `Sys02`, `ShopEditTests`, `Runde11`.
- Node-Spielläufe im Kern (`GameCombat`, `GameInventory`, `GameMenus`, `Gameplay`, `GamePro`, `GameRules`, `GameSaves`, `GameVehicle`, je `Cli.Run` mit 30 s): 0,3–2,1 s im Volltest 6.
- `WebDesignZ3` PC-Lauf mit Grafikkarte (300 s): läuft nur mit `TRENDO_PC_LAUF=1`.

### Nachweise (`reports/T-0826a/T-0826f-*`)

| Prüfung | Ergebnis |
|---|---|
| Die drei Volltest-Tests, 5 Läufe einzeln (`T-0826f-serie-einzeln.txt`) | Kern: 5 von 5 grün (T0809, MCU, neuer Papierkorb-Test), MCU 2405–2545 ms. Chrome: 5 von 5 grün, je 8,3–8,5 s. |
| Dieselben 5 Läufe unter Volllast (`T-0826f-serie-last.txt`) | Eigener Lastprozess `vollast.py` (16 Rechenprozesse), PID 16752 notiert und danach per `taskkill /T` beendet (17 Prozesse). Kern: 5 von 5 grün, MCU 4982–5955 ms bei Lastfaktor 1,42–1,54. Chrome: 5 von 5 grün mit 124,6 / 106,5 / **219,3** / 139,9 / 179,0 s. Lauf 3 wäre an der alten Frist von 180 s gescheitert. |
| Chrome mit der endgültigen Skriptfassung (`T-0826f-chrome-*.txt`) | Zwischen den Serien habe ich die Frist von 120 s je CDP-Anfrage wieder entfernt, die ich vorübergehend eingebaut hatte (sie wäre selbst eine feste Grenze). Danach 5 Läufe einzeln, alle grün, je 8,3–10,0 s. 5 Läufe unter Volllast (PID 37768, danach beendet, 17 Prozesse), alle grün, mit 158,8 / **188,3** / 122,0 / 128,0 / 147,8 s. |
| Mitgeänderte Klassen einzeln (`T-0826f-klassen-einzeln.txt`) | Kern: 328 erfolgreich, 0 Fehler, 0 übersprungen. App (sechs Browser-Klassen): 21, davon 0 Fehler und 3 übersprungen (zwei PC-Läufe ohne `TRENDO_PC_LAUF`, dazu der Teil2-Test ohne axe-core). |
| Mitgeänderte Klassen unter Volllast (`T-0826f-klassen-last.txt`, PID 16752) | Kern: 323 erfolgreich, 0 Fehler, 5 übersprungen. Übersprungen haben sich die Selbsttests der Lastmessung (T-0804), die unter Fremdlast absichtlich überspringen; einzeln liefen sie grün. App: 21, 0 Fehler, 3 übersprungen wie einzeln, 388,7 s. |
| Teil2-Test mit axe-core (`T-0826f-axe-*.trx`) | Der Test „W5, Z1, W4, Z2 in echtem Chrome“ (`pruefe-teil2.mjs`) lief auch im Volltest 6 nicht („NotExecuted“), weil axe-core in `%TEMP%\trendo-axe` fehlt. Damit meine Änderung dort trotzdem belegt ist, habe ich axe-core 4.14.0 vorübergehend genau dort eingerichtet, die sechs Klassen laufen lassen und den Ordner danach wieder gelöscht. Einzeln: 21, 0 Fehler, 2 übersprungen (nur die PC-Läufe). Unter Volllast mit der alten Teil2-Fassung: 1 Fehler (siehe „Zusätzlich gefunden“). Mit den endgültigen Skripten unter Volllast (PID 4048, danach beendet, 17 Prozesse): 21, 0 Fehler, 2 übersprungen, 368,1 s. Einzeln: 21, 0 Fehler, 2 übersprungen, 35,4 s. |
| Kern-Wächter mit allen geänderten Kern-Klassen (`T-0826f-waechter-kern.trx`) | T0777KatalogBeleg, T0777Stille, NoFixedUser, RechteKern mit Fix1…14, T0796NurLokal, T0808PlattenWaechter, dazu T0809, T0754, T0806, T0810, Lastmessung, T0826c und alle umgestellten Klassen: 711 erfolgreich, 0 Fehler, 0 übersprungen. App-Browserklassen danach: 21, 0 Fehler. |
| Release-Bau (`T-0826f-bau-release.log`) | `dotnet build Trendo.sln -c Release --no-incremental`: 0 Fehler, 291 Warnungen wie vorher. Der erste Bau zeigte 301. Die 10 neuen Warnungen aus meinen Änderungen (Plattformhinweis CA1416 in `FileBrowser` und im neuen Test, Null-Hinweise in zwei Tests) habe ich behoben. |
| Altcode-Nachweis (`T-0826f-altcode-papierkorb-*.trx`) | Der neue Papierkorb-Test auf dem Produktstand 58ca45391: 5 von 5 rot. |

**Papierkorb der Person:** Meine Proben und Serien hinterließen vor der Produktkorrektur vier verwaiste `$I`-Vermerke ohne `$R` (`$I0O8HLW.txt`, `$IEY1OMN.txt`, `$IGUEY1Y.txt`, `$I2PRO43.txt`). Bei jedem habe ich vor dem Löschen den Originalpfad gelesen: alle lagen in meinen eigenen Probeordnern bzw. im Testlauf meiner Serie. Nur diese vier habe ich gelöscht (`T-0826f-papierkorb-aufraeumen.txt`). Der Eintrag aus dem Volltest (`$IAYAXTB.txt` mit `$R`) bleibt als Beleg liegen und kann über den Windows-Papierkorb geleert werden. Fremde Einträge habe ich nicht angefasst. Pfade in Belegen enthalten statt der Benutzerkennung `<sid>`.

**Offen:**

- Kein neuer Volltest.
- Die Volltest-Last ist stärker als meine künstliche Volllast. Der MCU-Teil wurde dort mehr als zehnmal langsamer, bei mir nur 1,5-mal. `Lastmessung` begrenzt den Faktor auf × 4. Fällt die Last im Volltest noch stärker aus, kann eine `Lastmessung`-Grenze weiterhin knapp werden. Das wäre dann eine Frage an `Lastmessung.MaxFaktor`, keine an den einzelnen Test.
- `EchtLauf` erkennt Arbeit an Rechenzeit und Ausgabe. Ein Programm, das unter Last nur auf die Festplatte wartet und dabei 90 s lang weder rechnet noch ausgibt, würde als hängend gemeldet. Mit der Fortschrittsmeldung kann man das einordnen.
- Die zurückgestellten Rechenzeit-Grenzen oben lassen sich mit demselben Muster umstellen, wenn sie in einem Volltest auffallen.
- Auf dem Volltest-PC fehlt axe-core in `%TEMP%\trendo-axe`. Deshalb laufen dort der Teil2-Test und die axe-Teile von Stufe 3 nicht („NotExecuted“ im Volltest 6). Soll das mitgeprüft werden, muss axe-core 4.14.0 dort eingerichtet werden (`npm install axe-core@4.14.0 --prefix %TEMP%\trendo-axe`). Ich habe das nicht dauerhaft gemacht.
