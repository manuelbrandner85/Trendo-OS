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

## Berührte Dateien
- App (`src/Trendo.App/`): `MainWindow.KiLibrary.cs`, `.ClaudeFallback.cs`, `.ClaudeChat.cs`, `.MusikVideoKi.cs`, `.MusikCover.cs`, `.BildKiLauf.cs`, `.KreativStudios3.cs`
- Core: `src/Trendo.Core/W2/MusicVideoRender.cs`
- Tests: `tests/Trendo.App.Tests/T0792BildKiRestUiTests.cs`, `T0792ClaudeBildUiTests.cs`, `T0790FluxBildKiUiTests.cs`; `tests/Trendo.Core.Tests/T0792GesangTmpTests.cs`
- Aufträge: `tasks/T-0792-bildki-rest.md`, `tasks/T-0792-bildki-rest.bericht.md`
