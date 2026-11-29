# Bericht T-0792: Restpunkte N9–N12 aus T-0790

Zweig `claude/T-0792-bildki-rest`, Basis main `6437487af` (0.9.116). Version, `neuerungen/` und `requirements.yaml` sind unverändert.

## N9 – Ausprobieren und Claude-Ausweichweg
- **„Ausprobieren“ (KI-Bibliothek, Bildmodell):**
  - Läuft jetzt über `SdRunMitHinweis`. Fehlt eine Grafikkarte, erscheint ein Kasten `kilib-cpu` mit der Warnung in Warnfarbe und dem Knopf „Abbrechen“ (`kilib-cancel`).
  - „Abbrechen“ beendet nur den eigenen sd-cli-Prozessbaum. Danach steht „Abgebrochen – es wurde kein Bild erzeugt.“ da.
  - Ältere Tests mit `KiRunOverride` laufen unverändert weiter.
- **Claude-Ausweichweg „bild“:** `KiToolRun` hat zwei neue optionale Parameter, `ct` und `say`.
  - **Werkzeugknopf im Claude-Bereich:** Die Zeile „… (kostenlos auf diesem PC)“ ist jetzt die Statuszeile `claude-tool-status`. Bei der Warnung wird sie gelb und sagt „Zum Anhalten: ■ neben dem Eingabefeld.“ Der Lauf bekommt ein eigenes `ui.Cts`, der Senden-Knopf zeigt währenddessen ■ „Anhalten“.
  - **Claude bestellt selbst ein Bild:** Die vorhandene Zeile `thinking` zeigt die Warnung. Abgebrochen wird über das `ui.Cts` des Claude-Laufs, nach dem Anhalten laufen keine weiteren Werkzeuge.
  - **Begründung:** Der Claude-Bereich hat keine Studio-Karte. Der vorhandene Anhalten-Knopf ■ ist dort der gewohnte Weg zum Stoppen. Einen zweiten Abbrechen-Knopf hätte die Person erst suchen müssen.
  - Nach dem Abbruch kommt „…: angehalten – es wurde kein Entwurf erzeugt.“ zurück, eine angefangene Datei wird gelöscht.

## N10 – Gesangsspur im Musikvideo
- FFmpeg schreibt jetzt in `gesang###.wav.tmp` (`-f wav`). Erst nach Exit-Code 0 wird umbenannt, bei Fehler oder Abbruch wird die Zwischendatei gelöscht (`MvVocalClip`).
- Eine vorhandene `gesang###.wav` wird nur genutzt, wenn sie vollständig ist (`MusicVideoRender.WavComplete`: die RIFF-Länge passt zur Datei). Eine halbe Datei aus einer älteren Fassung wird neu erzeugt.
- Beim Start eines Laufs entfernt Trendo verwaiste `.tmp`-Dateien. Das gilt nur für Trendos eigene (`gesang###.wav.tmp`, `IsOwnVocalTemp`) im eigenen Musikvideo-Ordner, fremde Dateien bleiben.

## N11 – Cover-Warnung
- Warnung und „Cover abbrechen“ stehen jetzt in einem Kasten `ms-cover-warn`, ganz oben im Bereich „Cover-Bild“. Darüber steht nur noch die Überschrift.
- Oben im Musik-Status steht nur ein kurzer Verweis.
- Die Farbe ist der vorhandene Theme-Pinsel `WarnBrush`. Ich habe ihn nur von `static` auf `internal static` gestellt und keinen neuen Pinsel angelegt.
- Die Studio-Karte `bildki-card` nutzt jetzt denselben `WarnBrush`. Vorher stand dort ein fester Farbwert (#FACC15), jetzt dasselbe Orange wie die übrigen Warnungen.

## N12 – zweiter Cover-Versuch
Auch der Versuch nach der Pause der Musik-KI läuft über `SdRunMitHinweis`. Zeilen-Rückmeldung und Warnung kommen also bei jedem Versuch.

## Tests (Rot-Grün)
- **Rot auf main `6437487af`:** eigener Arbeitsbaum, nur mit der neuen Datei `T0792BildKiRestUiTests.cs`, die ausschließlich Schnittstellen von main nutzt. Alle 4 Tests fielen durch:
  - N9 „Warnung beim Ausprobieren“: Zeitgrenze erreicht, keine Warnung.
  - N10: FFmpeg schrieb direkt `gesang###.wav`, nicht `.wav.tmp`.
  - N11 „Warnung beim Cover“: Zeitgrenze erreicht, kein Kasten.
  - N12 „Warnung beim zweiten Versuch“: Zeitgrenze erreicht.
- **Ohne eigenen Rot-Lauf:**
  - `T0792_ClaudeBild_Ui` (N9 Claude) und `T0792GesangTmpTests` (Core, N10) brauchen neue Schnittstellen und übersetzen auf main nicht.
  - Im T-0790-Test `Cover_cpu_cancel` habe ich nur die Erwartung angepasst: Die Warnung steht jetzt im Cover-Kasten, oben bleibt ein Verweis. Gelöscht habe ich nichts.
- **Grün, Core:** ein Lauf, 102/102 bestanden.

| Klasse | Tests |
|---|---|
| PromptActionTests | 87 |
| T0790FluxBildKiTests | 9 |
| T0792GesangTmpTests | 3 |
| MusicVideoRenderTests | 2 |
| NoFixedUserTests | 1 |

- **Grün, App:** 22 Klassen, alle 0 Fehler, keine übersprungen.

| Klasse | Tests |
|---|---|
| DesignPaket1_Ui | 31 |
| GameDesignDoc_Ui | 13 |
| T0790_FluxBildKi_Ui | 12 |
| ClaudeExtras_Ui | 6 |
| Kuenstlerstudio_Ui | 6 |
| KreativStudios3_Ui | 5 |
| FilmSchnitt_Ui | 5 |
| UebersichtEinfach_Ui | 5 |
| T0792_BildKiRest_Ui | 4 |
| KiLibraryUiTests | 4 |
| MusikCancelUiTests | 4 |
| GameStage3_Ui | 4 |
| MusikCoverWerkstatt_Ui | 3 |
| MusikStudio_Ui | 3 |
| ClaudeFallback_Ui | 3 |
| GameUgs_Ui | 3 |
| MusikCoverUiTests | 2 |
| MusikVideoKiUiTests | 2 |
| MusikVideoUiTests | 2 |
| ClaudeChat_Ui | 2 |
| T0792_ClaudeBild_Ui | 1 |
| MusikCoverVorlage_Ui | 1 |

- Ersetzt bleiben in allen Tests: sd-cli (`SdRunOverride`), FFmpeg und Wan (`VideoKiOverride`), die Modelldateien (Sparse-Dateien) und der Musik-KI-Server im N12-Test (eigenes `ping`-Warteprogramm, das Trendo selbst beendet). Es gab keinen Claude- und keinen FLUX-Echtlauf, wie im Auftrag vorgesehen.

## Vorschlag für `neuerungen/0.9.117.md` (nicht selbst geschrieben)
> **Bild-KI ohne Grafikkarte – jetzt überall ehrlich:** Auch „Ausprobieren“ in der KI-Bibliothek und Bilder, die Claude bestellt, sagen sofort, wenn keine passende Grafikkarte da ist und ein Bild etwa eine Viertelstunde dauert. Abbrechen geht mit „Abbrechen“ bzw. mit ■ „Anhalten“ im Claude-Bereich. Beim Musik-Cover stehen Warnung und „Cover abbrechen“ jetzt zusammen in einem Kasten, auch beim zweiten Versuch. Im Musikvideo wird ein abgebrochener Gesangsausschnitt nie mehr halb weiterverwendet.

Damit ist die Zeile „Ehrlich: … Ausprobieren … noch keine Warnung“ aus 0.9.116 erledigt.

## Offen
- Die neuen Kästen habe ich nicht im Bild angesehen. Sie erscheinen nur während eines Laufs und sind per UI-Test geprüft.
- „Bilder mit KI“ behält seine eigene Warnung mit „Weiterlaufen lassen“ aus T-0790 und dort weiter den festen Gelbton.
- Bei anderen Claude-Werkzeugen (Video, Musik, Vorlesen …) wirkt das Anhalten-Token noch nicht auf den laufenden Prozess. Nicht Teil dieses Pakets.

## Korrekturrunde 1 (Gegenprüfung, 29.11.2026)
- **M1 – ■ „Anhalten“ für alle Claude-Werkzeuge.** Vorher wirkte das Token nur bei „bild“. Jetzt gilt es für alle:
  - **Video, Verbessern, Vorlesen, Mitschreiben:** Sie laufen über die neue Hilfe `ToolRunAsync` (`MainWindow.BildKiLauf.cs`) mit `ct`. Ohne Standardeingabe nutzt sie `Cli.RunStreamAsync`. Mit Standardeingabe (Vorlesen) startet sie den Prozess selbst und beendet ihn beim Anhalten mit `Kill(entireProcessTree: true)`. Danach kommt „…: angehalten – es wurde kein Entwurf erzeugt.“, die halbe Ausgabedatei wird gelöscht (bei Mitschreiben auch die `.txt`).
  - **Musik:** Submit, Abfrage, Wartezeit (`Task.Delay(…, ct)`) und Download hängen am Token. Beim Anhalten wird die halbe Datei gelöscht. Läuft in Trendo Musik gerade kein Lied, beendet Trendo seinen eigenen Musik-Server (`StopOwnAce`), damit das angefangene Stück nicht weiterrechnet; fremde Prozesse nie.
  - Damit ist jedes Werkzeug mit ■ anhaltbar. Der Hinweis „läuft – kann nicht angehalten werden“ ist deshalb nirgends nötig.
  - Neue Test-Attrappe: `KiToolRunOverride`. Den Namen `ToolRunOverride` gab es schon für typst/mediamtx.
- **M2 – Cover-Warnung:**
  - (a) Beim ersten Auftreten der Warnung holt Trendo den Kasten `ms-cover-warn` per `BringIntoView` in Sicht.
  - (b) Die Statuszeile oben (`ms-msg`, an allen fünf Stellen der Musik-Ansichten über `MsMsgView`) zeigt die Warnung jetzt in Warnfarbe. Darunter steht „Cover abbrechen“ (`ms-msg-cover-cancel`), derselbe Abbruch.
  - Text und Knopf stehen untereinander. Nebeneinander wurde der Text in der schmalen linken Spalte zu einem 327 px hohen Streifen und lag unter der Abspielleiste. Das zeigte der echte Klick im Test.
  - Die Tests klicken wieder echt an der Bildschirmstelle (`RealClick`), sowohl in `T0790FluxBildKiUiTests` als auch in `T0792BildKiRestUiTests`.
- **N1 – Warnfarbe:** wieder #FACC15 über `Brush.Parse("#FACC15")`, die Quelle, die `bildki-card` vorher nutzte. Gilt für `bildki-card`, `ms-cover-warn`, die Statuszeile oben, `kilib-cpu` und `claude-tool-status`. Kein neuer statischer Pinsel. `WarnBrush` ist wieder `private static`.
- **N2:** Der Kasten `kilib-cpu` erscheint nur beim gerade laufenden Modell (`_kiTryModel`).
- **Rot auf `2bc5db4b7`:** eigener Arbeitsbaum, nur mit den Testdateien, die dort übersetzen.
  - `T0792_BildKiRest_Ui`: 4 von 6 rot – N11 (Farbe #F5A524 statt #FACC15), M2 (kein „Cover abbrechen“ oben), N9/N2 (Farbe), M1 Musik (nicht angehalten).
  - `T0790_FluxBildKi_Ui`: 1 von 12 rot – Cover, Warnung fehlte oben.
  - Ohne eigenen Rot-Lauf: die neuen Tests in `T0792_ClaudeBild_Ui` für Video, Verbessern, Vorlesen und Mitschreiben. Sie brauchen die neue Attrappe `KiToolRunOverride` und übersetzen auf dem alten Stand nicht.
- **Grün, Core:** 99/99 – PromptActionTests 87, T0790FluxBildKiTests 9, T0792GesangTmpTests 3.
- **Grün, App:** 34 Klassen, alle 0 Fehler.
  - Neue und geänderte Klassen: T0792_BildKiRest_Ui 6, T0792_ClaudeBild_Ui 5, T0790_FluxBildKi_Ui 12.
  - KI-Bibliothek und Claude: KiLibraryUiTests 4, ClaudeFallback_Ui 3, ClaudeChat_Ui 2, ClaudeExtras_Ui 6, ClaudeMusik_Ui 1, ClaudeQueue_Ui 2.
  - Musik: MusikBeat_Ui 1, MusikCancelUiTests 4, MusikCoverUiTests 2, MusikCoverVorlage_Ui 1, MusikCoverWerkstatt_Ui 3, MusikDaw_Ui 1, MusikExtendUiTests 5, MusikProfi26_Ui 1, MusikImport_Ui 1, MusikLiveTests 1 (übersprungen ohne Umgebung), MusikMitsingenUiTests 2, MusikNoten_Ui 1, MusikPlusUiTests 6, MusikProWerkzeuge_Ui 2, MusikProfiUiTests 4, MusikSpurenUiTests 2, MusikStems_Ui 1, MusikStimmeUiTests 2, MusikStudio_Ui 3, MusikSuno_Ui 11, MusikUiTests 5, MusikVideoKiUiTests 2, MusikVideoUiTests 2, MusikVoiceUiTests 3, MusikVoices_Ui 2.
- **Zusätzlich berührt:** `src/Trendo.App/MainWindow.MusikSounds.cs`, `.MusikStudio.cs`, `.MusikSuno.cs`, `.MusikTexte.cs` (Statuszeile über `MsMsgView`).

## Korrekturrunde 2 (Gegenprüfung, 29.11.2026)
- **M1 – Standardeingabe beim Vorlesen:** In `ToolRunAsync` entsteht die Zeitgrenze jetzt vor dem Schreiben.
  - Das Schreiben läuft als eigener Task mit Token. Gewartet wird nur auf `WaitForExitAsync(limit.Token)`.
  - Bei Abbruch oder Zeitüberschreitung: `Kill(entireProcessTree: true)`, danach die Standardeingabe mit try/catch schließen.
  - Liest ein Programm seine Eingabe nie (Text größer als der Pipe-Puffer), wirken ■ und die 30-Minuten-Grenze trotzdem.
  - `ToolRunAsync` ist jetzt `internal`, damit der Test sie direkt mit einem echten Programm aufrufen kann.
- **N1 – gemeinsamer Musik-Server:** neuer Zähler `_aceLibRuns` für „Ausprobieren“ (Musik) in der KI-Bibliothek. ■ im Claude-Weg beendet den eigenen Server nur, wenn weder Trendo Musik (`_msRunning`) noch die KI-Bibliothek ihn nutzt.
  - Warum Zähler statt `GpuSlot("musik")` in der Bibliothek: Er greift sofort, ändert nicht die Reihenfolge der Grafikkarten-Warteschlange für bestehende Läufe und betrifft nur den Fall, den der Fehler beschreibt.
- **N3:** `KiToolRun` gibt `ct` an `GpuSlot` weiter. ■ wirkt also auch, solange der Auftrag auf die Grafikkarte wartet: Das Werkzeug startet nicht, der Platz in der Schlange wird freigegeben, die Meldung lautet „angehalten“.
- **N2, N4:** nur zur Kenntnis.
- **Rot auf `f7b33d902`:** eigener Arbeitsbaum. Dort wurde nur `ToolRunAsync` auf `internal` gestellt, damit der Test übersetzt. 4 von 4 Tests in `T0792_Anhalten_Ui` rot:
  - M1 Anhalten: Zeitüberschreitung, das Schreiben hing.
  - M1 Zeitgrenze: Zeitüberschreitung.
  - N3: Zeitüberschreitung, das Warten in der Schlange ließ sich nicht anhalten.
  - N1: der Musik-Server wurde beendet.
- **Grün, Core:** 19/19 – T0792GesangTmpTests 3, MusicVideoRenderTests 2, T0681_Cli 2, T0681_Sicherung 2, T0681_Sicherung_Pruefung 3, T0681_Ablaeufe 3, T0681_Ablaeufe_Fehlerstand 4.
- **Grün, App:** 33 Klassen, alle 0 Fehler.
  - Neue und geänderte Klassen: T0792_Anhalten_Ui 4, T0792_BildKiRest_Ui 6, T0792_ClaudeBild_Ui 5, T0790_FluxBildKi_Ui 12.
  - Claude und KI-Bibliothek: ClaudeFallback_Ui 3, ClaudeWork_Ui 3, ClaudeMusik_Ui 1, KiLibraryUiTests 4.
  - Musik: MusikBeat_Ui 1, MusikCancelUiTests 4, MusikCoverUiTests 2, MusikCoverVorlage_Ui 1, MusikCoverWerkstatt_Ui 3, MusikDaw_Ui 1, MusikExtendUiTests 5, MusikProfi26_Ui 1, MusikImport_Ui 1, MusikLiveTests 1 (übersprungen ohne Umgebung), MusikMitsingenUiTests 2, MusikNoten_Ui 1, MusikPlusUiTests 6, MusikProWerkzeuge_Ui 2, MusikProfiUiTests 4, MusikSpurenUiTests 2, MusikStems_Ui 1, MusikStimmeUiTests 2, MusikStudio_Ui 3, MusikSuno_Ui 11, MusikUiTests 5, MusikVideoKiUiTests 2, MusikVideoUiTests 2, MusikVoiceUiTests 3, MusikVoices_Ui 2.
- **Berührt in Runde 2:** `src/Trendo.App/MainWindow.BildKiLauf.cs`, `.ClaudeFallback.cs`, `.Musik.cs`; Test `tests/Trendo.App.Tests/T0792AnhaltenUiTests.cs` (neu).

## Berührte Dateien
- App (`src/Trendo.App/`): `MainWindow.KiLibrary.cs`, `.ClaudeFallback.cs`, `.ClaudeChat.cs`, `.MusikVideoKi.cs`, `.MusikCover.cs`, `.BildKiLauf.cs`, `.KreativStudios3.cs`
- Core: `src/Trendo.Core/W2/MusicVideoRender.cs`
- Tests: `tests/Trendo.App.Tests/T0792BildKiRestUiTests.cs`, `T0792ClaudeBildUiTests.cs`, `T0790FluxBildKiUiTests.cs`; `tests/Trendo.Core.Tests/T0792GesangTmpTests.cs`
- Aufträge: `tasks/T-0792-bildki-rest.md`, `tasks/T-0792-bildki-rest.bericht.md`
