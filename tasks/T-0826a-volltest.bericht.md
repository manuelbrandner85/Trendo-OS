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
