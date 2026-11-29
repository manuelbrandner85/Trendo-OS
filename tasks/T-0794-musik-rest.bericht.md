# Bericht T-0794: Musik-Restpunkte aus T-0792

Zweig `claude/T-0794-musik-rest`, Basis main `b516b9563` (0.9.117). Version, `installer/neuerungen/` und `requirements.yaml` sind unverändert.

## (1) Musik-Probe in der Grafikkarten-Warteschlange
- „Ausprobieren“ für Musik in der KI-Bibliothek läuft jetzt über `GpuSlot("musik", …, ct)`, so wie Trendo Musik. Solange ein anderer Auftrag die Grafikkarte belegt, steht da „Wartet auf die Grafikkarte …“.
- Der neue Knopf „Abbrechen“ (`kilib-music-cancel`) hängt an einem Abbruch-Token. Dieses Token gilt für das Warten in der Schlange, das Absenden, die Abfrage, das Warten zwischen den Abfragen und den Download.
- Während eine Probe läuft (`_aceLibRuns > 0`), beendet kein anderer Weg den Musik-Server:
  - `StopOwnAce` tut dann nichts und schreibt das ins Audit-Log. Das gilt für Bild- und Videoläufe, das Beenden nach Leerlauf und das Anhalten im Claude-Weg.
  - Die Cover-Pause der Musik-KI greift nicht.
  - Der Modellwechsel in `EnsureAceServer` wartet und erklärt das. Die Probe selbst darf weiter starten (`probe: true`).
- Nach einem Abbruch meldet die Probe ehrlich: „Abgebrochen – Trendo übernimmt das Stück nicht. Hatte es schon begonnen, rechnet die Musik-KI es im Hintergrund noch zu Ende.“

## (2) Angehaltenes Claude-Musikstück
- Geprüft im ACE-Step-1.5-Repository, Stand `55476ee` vom 28.08.2026: Ein einzelner Auftrag lässt sich nicht abbrechen.
  - `acestep/api_server.py` nennt nur `/release_task`, `/query_result`, `/create_random_sample`, `/format_input`, `/v1/models`, `/v1/audio` und `/health`.
  - `docs/en/API.md`, Abschnitt 3, kennt nur die Status 0 (wartet/läuft), 1 (fertig) und 2 (fehlgeschlagen).
  - Im ganzen Baum gibt es keine Datei und keinen Endpunkt mit cancel oder abort.
  - Der Beleg steht auch als Kommentar im Code (`MainWindow.ClaudeFallback.cs`, Fall „musik“).
- Folge: Wird der Server für andere weiter gebraucht (Trendo Musik oder Probe), sagt die Meldung jetzt: „… angehalten – es wurde kein Entwurf erzeugt. Die Musik-KI rechnet das schon begonnene Stück im Hintergrund noch zu Ende (ein einzelner Auftrag lässt sich dort nicht abbrechen); Trendo übernimmt es nicht.“
- Nutzt sonst niemand den Server, beendet Trendo wie bisher seinen eigenen Server. Die Meldung lautet dann nur „angehalten“, fremde Prozesse werden nie beendet.

## (3) „Idee des Tages“ bleibt sichtbar
- Ursache, gemessen im Test: Die Cover-Warnung stand in der festen Statusleiste unter „Erstellen“ als langer Text mit Knopf darunter. Die Leiste wuchs um rund 130 px und verdrängte den Bildlaufbereich mit „Idee des Tages“. In einem normal großen Studiofenster blieb von diesem Bereich fast nichts übrig.
- Jetzt steht oben nur noch die knappe Fassung („⚠ Cover ohne Grafikkarte: etwa N Min.“) in einer Zeile neben „Cover abbrechen“. Die volle Warnung bleibt im Hinweis beim Darüberfahren und im Cover-Kasten.
- Zusätzlich holt Trendo den Cover-Kasten nur noch im eigenen Bildlaufbereich in Sicht (`ScrollOnlyNearest`) statt mit `BringIntoView`, das auch äußere Bildlaufbereiche bewegen kann.

## (4) Stdin-Test
- Der Test `Stdin_never_read_cancel` (`T0792AnhaltenUiTests.cs`) lässt `ping` jetzt 600 s laufen, und `ping` liest seine Eingabe nie. Das Schreiben endet also frühestens nach 600 s.
- Der Abbruch muss innerhalb von 120 s nach ■ greifen, statt wie bisher 30 s ab Teststart. Gewartet wird höchstens 300 s.
- Die Aussage des Tests bleibt: Der Abbruch greift weit vor dem Ende des Schreibens.

## Tests (Rot-Grün)
- **Rot auf main `b516b9563`:** eigener Arbeitsbaum mit der neuen Datei `T0794MusikRestUiTests.cs`, die nur Schnittstellen von main nutzt. Alle 3 Tests fielen durch:
  - (1): kein Musik-Eintrag in der Grafikkarten-Warteschlange
  - (2): „im Hintergrund noch zu Ende“ fehlte in der Meldung
  - (3): „Idee des Tages“ wurde weggescrollt (Fensterhöhe 1000, nicht maximiert)
- **Punkt 4 ohne Rot-Lauf:** Die Behebung steckt schon in main (T-0792), es wurde nur die Schwelle des Tests angepasst.
- **Angepasst, nicht geschwächt:**
  - `T0792_Anhalten_Ui` „N1“: Die Probe reiht sich jetzt ein, darum startet erst Claude-Musik und dann die wartende Probe. Die Aussage „Server bleibt“ ist gleich.
  - `T0792_BildKiRest_Ui` „Cover_warn_box“: oben steht die knappe Fassung, die volle Warnung im Hinweis; der Kasten ist jetzt ein DockPanel.
- **Grün, Core:** 9/9 (GpuQueueTests, T0792GesangTmpTests, T0681_Cli).
- **Grün, App:** 36 Klassen, alle 0 Fehler.

| Klasse | Tests |
|---|---|
| Modern_Ui | 13 |
| T0790_FluxBildKi_Ui | 12 |
| MusikSuno_Ui | 11 |
| T0792_BildKiRest_Ui | 6 |
| MusikPlusUiTests | 6 |
| T0792_ClaudeBild_Ui | 5 |
| MusikExtendUiTests | 5 |
| MusikUiTests | 5 |
| T0792_Anhalten_Ui | 4 |
| KiLibraryUiTests | 4 |
| MusikCancelUiTests | 4 |
| MusikProfiUiTests | 4 |
| T0794_MusikRest_Ui | 3 |
| ClaudeFallback_Ui | 3 |
| ClaudeWork_Ui | 3 |
| MusikCoverWerkstatt_Ui | 3 |
| MusikStudio_Ui | 3 |
| MusikVoiceUiTests | 3 |
| ClaudeChat_Ui | 2 |
| MusikCoverUiTests | 2 |
| MusikMitsingenUiTests | 2 |
| MusikProWerkzeuge_Ui | 2 |
| MusikSpurenUiTests | 2 |
| MusikStimmeUiTests | 2 |
| MusikVideoKiUiTests | 2 |
| MusikVideoUiTests | 2 |
| MusikVoices_Ui | 2 |
| ClaudeMusik_Ui | 1 |
| MusikBeat_Ui | 1 |
| MusikCoverVorlage_Ui | 1 |
| MusikDaw_Ui | 1 |
| MusikProfi26_Ui | 1 |
| MusikImport_Ui | 1 |
| MusikNoten_Ui | 1 |
| MusikStems_Ui | 1 |
| MusikLiveTests | 1 (übersprungen ohne Umgebung) |

- **Ersetzt in den Tests:** ACE-Step (HTTP-Attrappe), sd-cli (`SdRunOverride`) und der Musik-Server (eigenes `ping`-Warteprogramm). Kein Claude-Echtlauf.

## Vorschlag für `installer/neuerungen/0.9.118.md` (nicht selbst geschrieben)
> **Musik: Ausprobieren stellt sich an, Anhalten sagt ehrlich, was passiert (T-0794)**
> - „Ausprobieren“ in der KI-Bibliothek reiht sich für Musik in die Warteschlange der Grafikkarte ein und lässt sich abbrechen. Solange es läuft, beendet Trendo die Musik-KI für nichts anderes.
> - Hältst du ein Claude-Musikstück an, während die Musik-KI noch für anderes gebraucht wird, sagt Trendo jetzt deutlich: Das Stück rechnet im Hintergrund zu Ende, wird aber nicht übernommen. Die Musik-KI kann einzelne Aufträge nicht abbrechen.
> - Die Cover-Warnung steht in der Statusleiste jetzt kurz in einer Zeile mit „Cover abbrechen“. „Idee des Tages“ bleibt sichtbar.

Damit sind diese zwei „Ehrlich“-Zeilen aus 0.9.117 erledigt:
- „Ein Claude-Musikstück, das du anhältst, während in Trendo Musik gerade ein Lied entsteht, rechnet im Hintergrund noch zu Ende, wird aber nicht mehr abgeholt.“ Das Verhalten bleibt, weil ACE-Step keinen Abbruch kennt. Es wird jetzt in der App selbst ehrlich gesagt.
- „Während eines Cover-Laufs mit Warnung ist der Text von „Idee des Tages“ kurz weggescrollt.“

Die dritte Zeile („… nachgestellter Bild-KI geprüft …“) bleibt.

## Offen
- Echte Abbrüche einzelner ACE-Step-Aufträge sind erst möglich, wenn ACE-Step selbst einen Endpunkt dafür anbietet.
- Den Test zu „Idee des Tages“ habe ich im Testfenster gerechnet (1440 × 1000, nicht maximiert), aber nicht im Bild angesehen.

## Berührte Dateien
- App (`src/Trendo.App/`): `MainWindow.Musik.cs`, `.Gpu.cs`, `.ClaudeFallback.cs`, `.MusikCover.cs`
- Tests (`tests/Trendo.App.Tests/`): `T0794MusikRestUiTests.cs` (neu), `T0792AnhaltenUiTests.cs`, `T0792BildKiRestUiTests.cs`
- Aufträge: `tasks/T-0794-musik-rest.md`, `tasks/T-0794-musik-rest.bericht.md`
