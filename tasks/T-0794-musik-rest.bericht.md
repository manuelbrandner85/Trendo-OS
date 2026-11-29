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

## Korrekturrunde 1 (Gegenprüfung, 29.11.2026)

Die folgenden Punkte ersetzen die entsprechenden Angaben weiter oben, wo sie sich widersprechen.

- **M1 – eine wartende Probe blockierte das Freiräumen des Grafikspeichers.** Behoben.
  - Die Probe zählt (`_aceLibRuns`) jetzt erst, wenn `GpuSlot` erfolgreich war, also nur solange sie die Grafikkarte wirklich hält.
  - Sie zählt sich vor dem Freigeben der Grafikkarte wieder herunter.
  - Wartet sie nur in der Schlange, darf der Auftrag vor ihr den Musik-Server wie bisher beenden: Grafikspeicher freiräumen, Grundmodell wechseln.
  - Test `Waiting_probe_does_not_block`, nachgestellt: Ein Lied hält die Grafikkarte, ein Bild wartet, dann wartet die Probe. Ist das Lied fertig, malt das Bild bei beendetem Server.
  - Der N1-Test in `T0792_Anhalten_Ui` prüft jetzt: Die Probe hält die Grafikkarte, also bleibt der Server.
- **M2 – „Abbrechen“ beim Hochfahren der Musik-KI.** Behoben.
  - `EnsureAceServer` hat einen optionalen Abbruch-Token. Nur „Ausprobieren“ gibt ihn mit; die anderen Aufrufer sind unverändert.
  - Der Token wirkt auf die Gesundheitsabfrage und auf `Task.Delay(…, ct)`.
  - Hat die Probe den Server eigens gestartet und nutzt ihn nach dem Herunterzählen niemand sonst (Trendo Musik, andere Probe), beendet Trendo diesen eigenen Prozess. Fremde Prozesse nie.
  - Nach „Abbrechen“ überschreiben Zwischenmeldungen wie „ACE-Step startet …“ den Text „Wird abgebrochen …“ nicht mehr.
  - Neuer Test-Haken `AceServerStartOverride`. Test `Probe_cancel_during_start`: Abbruch während des Hochfahrens. Danach ist die Markierung frei, der Platz an der Grafikkarte frei und der eigens gestartete Server beendet.
- **N1 – `ScrollOnlyNearest` ist zurückgenommen.**
  - Gemessen: Über dem Cover-Kasten liegt genau ein Bildlaufbereich (`ms-detail`). `BringIntoView` kann „Erstellen“ also nicht bewegen, ein Unterschied ist hier nicht möglich und darum auch nicht rot testbar.
  - Es bleibt `BringIntoView`. Der Test (3) prüft zusätzlich: genau ein Bildlaufbereich über dem Kasten, Versatz von „Erstellen“ unverändert, Detailbereich gescrollt.
  - Die eigentliche Behebung von (3) ist die knappe Statusleiste.
- **N2 – ACE-Step-Beleg.** ACE-Step 1.5 hat keinen Endpunkt zum Abbrechen eines Generierungsauftrags.
  - Geprüft in der hinterlegten Fassung portable-2026-02-17 (`7378a4e`, `acestep/api_server.py`) und im neueren Stand `55476ee`.
  - Aufträge kennen nur die Status 0, 1 und 2 (`docs/en/API.md`, Abschnitt 3). `/v1/training/stop` betrifft nur das Training, nicht die Musikerzeugung.
  - Der Kommentar im Code ist entsprechend umformuliert.
- **N4:** Die Probe sagt „rechnet im Hintergrund noch zu Ende“ nur, wenn wirklich ein Auftrag abgeschickt wurde. Sonst kommt „Abgebrochen – es wurde kein Stück abgeschickt.“
- **Test (2) angepasst:** Der zweite Nutzer des Servers ist jetzt ein wartendes Lied in Trendo Musik, wie im Auftrag beschrieben. Eine wartende Probe zählt nach M1 nicht mehr.
- **Rot auf `adf88a8f9`:** eigener Arbeitsbaum; dort wurde nur der Test-Haken `AceServerStartOverride` eingebaut, damit der Test übersetzt.
  - `Waiting_probe_does_not_block` rot (die wartende Probe zählte: 1 statt 0).
  - `Probe_cancel_during_start` rot (kein „Abgebrochen“, „Abbrechen“ wirkte beim Hochfahren nicht).
- **Grün, Core:** 8/8 (GpuQueueTests, T0792GesangTmpTests, T0681_Cli).
- **Grün, App:** 36 Klassen, alle 0 Fehler: T0794_MusikRest_Ui 5, T0792_Anhalten_Ui 4, T0792_BildKiRest_Ui 6, T0792_ClaudeBild_Ui 5, T0790_FluxBildKi_Ui 12, KiLibraryUiTests 4, ClaudeFallback_Ui 3, ClaudeWork_Ui 3, ClaudeMusik_Ui 1, ClaudeChat_Ui 2, Modern_Ui 13 und alle 25 Musik-Klassen wie oben (MusikLiveTests 1 übersprungen ohne Umgebung).
- **Zusätzlich berührt:** keine weiteren Dateien.

## Berührte Dateien
- App (`src/Trendo.App/`): `MainWindow.Musik.cs`, `.Gpu.cs`, `.ClaudeFallback.cs`, `.MusikCover.cs`
- Tests (`tests/Trendo.App.Tests/`): `T0794MusikRestUiTests.cs` (neu), `T0792AnhaltenUiTests.cs`, `T0792BildKiRestUiTests.cs`
- Aufträge: `tasks/T-0794-musik-rest.md`, `tasks/T-0794-musik-rest.bericht.md`
