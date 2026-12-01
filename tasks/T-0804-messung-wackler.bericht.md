# Bericht T-0804: Messung und Wackler

**Auftrag:** `tasks/T-0804-messung-wackler.md` (Auswahl 01.12.2026 „Entscheide selbst“ nach 0.9.123).
**Basis:** main e61497c66 (0.9.123). Version nicht geändert.
**Branch:** `claude/T-0804-messung-wackler`. Gearbeitet in einer eigenen frischen Kopie im Temp-Ordner, nach dem Push gelöscht.
Produktcode ist nicht geändert; alle drei Punkte betreffen die Messung bzw. Beobachtung in den Tests.

## 1 – Lastspitzen während der Messung

> **Überholt durch die Korrekturrunde (unten):** Der hier beschriebene Begleit-Thread ist wieder entfernt. Gültig ist die vorsichtige Regel „Last vorher UND nachher“. Die Fremdlast während der Messung wird nur noch protokolliert und löst Wiederholungen aus. Dieser Abschnitt bleibt als Verlauf stehen.

**Befund:**
- `Lastmessung.Measure` misst die Vergleichsarbeit nur vorher und nachher.
- `Edge_lines_fast` im Katalog-Lauf 0.9.123: „oben: 12933 ms (Lastfaktor 1,00, Vergleich 60 / 69 ms) – Grenze 12000 ms“. Einzeln dauert es etwa 5,5 s.
- Die Last kam also nur während der Messung.

**Lösung** (`tests/Trendo.Core.Tests/Lastmessung.cs`): ein begleitender Stichproben-Thread (`Begleiter`) läuft während der Messung mit. Er rechnet fortlaufend kurze, feste Happen (1/40 der Vergleichsarbeit, etwa 1,4 ms) und misst zwei Dinge:
- (a) die mittlere Happen-Dauer. Sie steigt, wenn ein Kern langsamer rechnet, z. B. durch Hyperthreading mit Fremdlast.
- (b) den eigenen Rechenzeit-Anteil (CPU-Zeit des Threads / Wanduhr, `GetThreadTimes`). Er sinkt, wenn mehr Threads rechnen wollen als Kerne da sind.
- Beide Größen braucht es: Im Versuch erfasste (a) allein die Spitze bei paralleler Arbeit nicht (Faktor 0,99 bei 2,3× Verlangsamung), (b) allein verfehlt den Hyperthreading-Anteil bei einfädiger Arbeit.

**Bezug:** eine zweite Vergleichsarbeit vor der Messung, diesmal MIT Begleiter, also unter denselben Bedingungen wie die Messung (einfädig bzw. alle Kerne belegt).
- Die eigene Rechenlast der geprüften Arbeit kürzt sich damit heraus.
- Ein Rückschritt im Code macht die Arbeit länger, nicht die Happen. Er bleibt rot.

**Faktor** = größter aus:
- vorher/nachher (wie bisher),
- „während“ = max(1, Vergleich vorher / Bezugswert) × max(Happen-Verlangsamung, Anteil-Verlangsamung),
- begrenzt auf 1 … 4 (`MaxFaktor` bleibt 4).

**Vereinheitlicht:** `Lastvergleich.Messen` (T-0802) läuft jetzt über `Lastmessung.Measure` (einfädig). Beide Zeittest-Helfer behandeln Spitzen gleich. `Lastmessung` übernimmt `MaxFaktor` von `Lastvergleich`.

**Warum nicht die CPU-Zeit des messenden Threads gegen die Wanduhr:**
- Das geht nur bei streng einfädiger Arbeit.
- Bei paralleler Arbeit (Edge_lines_fast) oder bei Warten (Sperren, E/A) würde der Faktor vom geprüften Code selbst aufgebläht. Ein Rückschritt könnte sich verstecken.

**Tests** `T0804Lastmessung` (nicht parallele Sammlung, weil sie Last erzeugen; Arbeit etwa 0,8 s, damit Rauschen sich ausmittelt):
- `Spitze_waehrend_der_messung` (einfädig/parallel): Spitze durch eigene Rechen-Threads nur während der Arbeit.
  - Rot mit alter Lastmessung: Faktor 1,00 bei 2,9×/3,4× Verlangsamung.
  - Grün neu: Faktor 2,1–2,6 bzw. 2,0–2,5 in 3 Läufen.
  - Ist die Spitze schwächer als 1,4× oder war schon vorher Last, meldet der Test echtes Überspringen.
- `Rueckschritt_bleibt_rot` (einfädig/parallel): dreifache Arbeit ohne Fremdlast bleibt über der Grenze (ruhig × 1,3 × Faktor). Die ruhigste von drei Messungen zählt. Grün in 3 Läufen, mit Faktoren 0,96–1,03.
- `Faktor_begrenzt`.

**Lastbeleg mit echtem `Edge_lines_fast`:** 32 eigene Rechenprozesse starteten 4 s nach Teststart (25 s, endeten von selbst).
- Alt: „oben: 6027 ms (Lastfaktor 1,00, Vergleich 78 / 69 ms)“ – die Spitze lag in der Messung, der Faktor sah sie nicht.
- Neu: „oben: 6334 ms (Lastfaktor 1,60, Vergleich 72 / 73 ms, während 1,60)“.
- Das 12,9-s-Rot war lokal nicht nachzustellen. Die Last reichte hier nur für 6 s, die Grenze liegt bei 12 s.
- **Nicht reproduziert** ist also das Rot selbst. Belegt ist, dass der Faktor die Spitze jetzt sieht.

**Grenze der Lösung:** Der Begleiter unterschätzt starke Spitzen. Bei 2,3–3,8× Verlangsamung lag der Faktor bei 1,5–2,9. Er schließt also einen großen Teil der Lücke, nicht jede.

## 2 – Podcast-Wackler

- Podcast-nahe Klassen 3× unter Last gelaufen (32 eigene Rechenprozesse, 900 s, endeten von selbst): `T0697ComicPodcast_Ui`, `AudioQa_Ui`, `KreativStudios_Ui`, `T0681_Ui`, `DesignPaket4_Ui`. Dazu Kern `T0697ComicPodcastTests`.
- Ergebnis: 28/28, 28/28 und 27/27 plus 1 Fehler. Kern 4/4.
- Der eine Fehler ist **kein Podcast-Test**, sondern „Test Case Cleanup Failure“ bei `DesignPaket4_Ui` V-07: `InvalidOperationException: The calling thread cannot access this object` in `Avalonia.Headless.HeadlessUnitTestSession.EnsureIsolatedApplication` → `DefaultRenderLoop.Add`. Das ist ein Wettlauf beim Start der Avalonia-Testumgebung unter Last, im Test-Rahmenwerk und nicht in Trendo.
- **Ergebnis:** Podcast-Wackler **nicht reproduzierbar**. Protokolle unter `reports/T-0804/podcast-*.log`.
- Den Avalonia-Start-Wettlauf melde ich als neuen, eigenen Befund (offen).

## 3 – LibreOffice-Testbeobachtung ereignisbasiert

**Befund:** `T0776_LoKopie.Run` tastete die Prozessliste ab (bis T-0800 alle 50 ms, seitdem 20 ms). Kurzlebige Prozesse fallen durch.

**Lösung** (`T0776FremdnachlaufTests.cs`, neue Klasse `T0776_LoKopie.JobBeobachter`):
- Der gestartete Prozess kommt im Start-Rückruf (`onStart`) sofort in ein eigenes Job-Objekt mit Completion-Port.
- Windows meldet jeden neuen Prozess im Job als Ereignis (`JOB_OBJECT_MSG_NEW_PROCESS`), auch Kindeskinder.
- Beim Eintreffen wird ein Handle geöffnet und der Pfad gelesen. Das Handle bleibt bis zum Ende offen, damit der Pfad lesbar bleibt und die PID nicht neu vergeben wird.
- Die Abtastung bleibt als zweite Quelle (Vereinigung). Der Job beendet nichts (kein KILL_ON_JOB_CLOSE).
- Ein Ausfall wird im Test gemeldet, statt still zu bleiben.
- Restrisiko: Kindprozesse, die der gestartete Prozess in den ersten Millisekunden vor der Aufnahme in den Job anlegt, sieht nur die Abtastung.

**Test** `T0804LoBeobachtung.Kurzlebige_kindprozesse`: Ersatz-soffice (cmd.exe aus der Kopie) startet 20× `%SystemRoot%\System32\hostname.exe` (je wenige ms), mit eigener Rechenlast auf allen Kernen.
- Alt: 2 von 3 Läufen rot (19/20 gesehen).
- Neu: 3/3 grün (20/20).
- Echte LibreOffice-Läufe `T0776_Fremdnachlauf` (LibreOffice 26 aus der Kopie) und `T0776_Korrektur` bleiben grün (22/22 zusammen mit T0800).

## Läufe

- Build: 0 Fehler.
- Core gezielt: alle Klassen, die `Lastmessung`/`Lastvergleich` nutzen (Fräs-/DXF-Fix-Tests, ShopEditPerf), `T0804*`, `T0776_*`, `T0800Wackler`, `T0802Wackler`, `T0777StilleTests` → 77/77 (`reports/T-0804/core-final.log`); `T0777StilleTests`, `T0804LoBeobachtung`, `T0802Wackler` einzeln nachgeprüft: 9/9.
- Kein Volltest.

## Was NICHT geprüft wurde

- Das konkrete 12,9-s-Rot von `Edge_lines_fast` ließ sich lokal nicht nachstellen.
- Der Podcast-Wackler ist nicht reproduziert.
- App-Tests sind nicht betroffen (keine App-Datei geändert); die Podcast-Läufe dienten nur der Suche.

## Offene Punkte

- Avalonia-Headless-Startwettlauf unter Last (`EnsureIsolatedApplication`, „calling thread cannot access this object“) als neuer möglicher Wackler.
- Der Begleiter unterschätzt sehr starke Spitzen; `MaxFaktor` 4 bleibt die Obergrenze.

## Berührte Dateien

- `tests/Trendo.Core.Tests/Lastmessung.cs`
- `tests/Trendo.Core.Tests/Lastvergleich.cs`
- `tests/Trendo.Core.Tests/T0776FremdnachlaufTests.cs` (nur `T0776_LoKopie.Run` und neue Klasse `JobBeobachter`)
- `tests/Trendo.Core.Tests/T0804LastmessungTests.cs` (neu)
- `tests/Trendo.Core.Tests/T0804LoBeobachtungTests.cs` (neu)
- `tasks/T-0804-*`, `reports/T-0804/*`

## Vorschlag für `neuerungen/0.9.124.md`

- Verlässlichere Prüfungen: Zeittests messen jetzt die Last anderer Programme während einer Messung und wiederholen gestörte Messungen. Ein echter Rückschritt im Programm fällt weiter sicher auf.
- Die Prüfung der LibreOffice-Zusammenarbeit beobachtet gestartete Programme jetzt lückenlos über Windows-Ereignisse statt über Stichproben.

## Korrekturrunde (Gegenprüfung zu 1c676bfce)

**Rot (Befunde der Gegenprüfung)**
- M1: Unbelastet schwankte der Faktor einfädig zwischen 1,00 und 1,28–1,31, parallel zwischen 1,02 und 1,22. `Best` wählte nach Ms/Faktor und damit den größten Faktor.
- M1: Eine Spitze nur VOR der Messung ergab Faktor 2,00/2,10/3,07, weil „während“ nur r0 nutzte.
- M2: Eigene Threads eines Rückschritts zählten als Last (Faktor 2,4–2,7). Unter Fremdlast war ein paralleler Rückschritt verdeckt (5087 ms gegen Grenze 5172 ms).

**Entscheidung:** Zurück zur vorsichtigen Regel. Der Faktor kommt nur aus der **kleineren** der beiden Vergleichsarbeiten vorher/nachher, also nur aus Last, die vorher UND nachher da war (wie vor T-0804). Den Begleit-Thread habe ich entfernt.
- Begründung: Die Fremdlast lässt sich zwar sauber von eigener Last trennen (siehe unten). Wie stark sie eine bestimmte Arbeit bremst, hängt aber von Hyperthreading, Thread-Zahl und Planung ab – das ließ sich nicht sicher in einen Faktor umrechnen.
- Lieber ein seltener Wackler als ein verdeckter Rückschritt.

**Was von Punkt 1 bleibt:**
- `Lastmessung.Measure` misst jetzt die **Fremdlast während der Messung**: Systemzeiten (`GetSystemTimes`) minus eigene Prozesszeit (`GetProcessTimes`), geteilt durch Wanduhr × Kerne. Eigene Threads zählen nie mit.
- Sie steht in jedem Protokoll („Fremdlast während …“) und fließt **nicht** in den Faktor.
- `Best` wählt jetzt nach Dauer (Ms) statt Ms/Faktor.
- War die kürzeste Messung gestört (Fremdlast ≥ 25 %), misst `Best` bis zu 3-mal nach. Das gleicht eine Fremdlastspitze aus (Fall `Edge_lines_fast`, `Best(2)`), kann aber keinen Rückschritt verdecken: Auch die ruhige Wiederholung ist dann zu langsam.
- `Lastvergleich.Messen` läuft weiter über `Lastmessung.Measure`, also mit derselben vorsichtigen Regel. Das ist strenger als der T-0802-Stand (dort die größere Vergleichsarbeit / 80 ms).

**Tests `T0804Lastmessung` (12, grün in 2 von 3 Läufen; Lauf 1 ist nicht mehr aussagekräftig, weil ich den Test danach geändert habe):**
- `Unbelastet_faktor_eins` (einfädig/parallel): Über 10 Läufe ist der Faktor ≤ 1,05. Gezählt werden nur Läufe mit Fremdlast unter 10 %; sind es weniger als 5, meldet der Test echtes Überspringen.
- `Spitze_vor_der_messung`: Eine Spitze nur während der Vergleichsarbeit vorher ergibt Faktor ≤ 1,05.
- `Rueckschritt_bleibt_rot`, 6 Fälle (einfädig/parallel × selber Thread / eigene Threads (2 × Kerne) / eigene Threads unter Fremdlast durch eigene cmd-Prozesse, per PID beendet):
  - Jede Messung wird einzeln geprüft, keine günstigste ausgewählt.
  - Ergebnis z. B. parallel mit eigenen Threads 5063–5384 ms gegen Grenze 657–666 ms bei Faktor 1,00.
  - Eigene Threads zählten nicht als Fremdlast (1–3 %).
- `Fremdlast_gemessen`: Eigene Threads ergeben 1–2 %, fremde cmd-Prozesse 94 %. `Best(2)` misst unter Fremdlast 5-mal.
- `Faktor_begrenzt`.

**Neuer Befund zur Ursache von `Edge_lines_fast`**
- Im Lauf unter eigener Last war `Edge_lines_fast` wieder rot: „oben: 12234 ms (Lastfaktor 1,00, Vergleich 62 / 61 ms, Fremdlast während 5 %)“.
- Die Rechenprozesse hatten nach 600 s bereits aufgehört. Fremde CPU-Last war es also **nicht**: Fremdlast 5 %, Vergleichsarbeit ruhig.
- Seitdem misst `Lastmessung` auch die **GC-Pausen** während der Messung (`GC.GetTotalPauseDuration`).
- Schon ruhig verbringt `Edge_lines_fast` 2,5 s von 6,6 s in GC-Pausen (38 %). Im Abschlusslauf (Testklassen parallel im selben Prozess): 9252 ms, davon 4351 ms GC-Pausen (47 %), bei ruhiger Vergleichsarbeit (62/62 ms) und 4 % Fremdlast. Die Dauer wächst also mit den GC-Pausen.
- Wahrscheinlichste Ursache des Wacklers: GC-Pausen, verstärkt durch andere Tests im selben Testprozess (Speicherdruck). Die Vergleichsarbeit belegt keinen Speicher und merkt davon nichts.
- Folge: Eine Messung gilt auch bei GC-Pausen ≥ 50 % der Dauer als gestört, und `Best` misst bis zu 3-mal nach.
- In den Faktor fließt das ebenfalls nicht. Mehr Speicherbedarf durch einen Rückschritt im Code bleibt in jeder Wiederholung sichtbar.
- Nicht bewiesen: Die GC-Pausen in genau dem roten Lauf kenne ich nicht, weil die Messung erst danach eingebaut wurde. Der nächste rote Lauf zeigt sie im Protokoll.

**Kann-Punkte**
- K1: `JobBeobachter.Ende()` liest den Completion-Port nach dem Anhalten ohne Wartezeit leer.
- K2: Scheitert `AssignProcessToJobObject` bei einem schon beendeten Prozess, ist das kein Ausfall mehr.
- K3: Liefert `JobBeobachter.Neu()` null, steht ein Hinweis in `T0776_LoKopie.Note` (Rohlog).

**Läufe Korrekturrunde:** Alle Nutzer von `Lastmessung`/`Lastvergleich`, `T0804*`, `T0776_*`, `T0800/T0802Wackler` und `T0777StilleTests`, einmal unbelastet und einmal unter 32 eigenen Rechenprozessen (per PID beendet). Unbelastet 84/84; unter Last 83/84, rot nur `Edge_lines_fast` (siehe oben, Ursache GC statt CPU); Abschlusslauf 84/84. Logs: `reports/T-0804/korrektur-core-*.log`.

## Korrekturrunde 2 (Nachprüfung zu 3cc471252)

**M1 – feste Grenze „Fremdlast < 25 %“ in drei Tests**
- Neben anderen Sitzungen lag die Grund-Fremdlast schon bei 29–36 %. Damit wären `Rueckschritt_bleibt_rot` (eigene Threads, ohne Fremdlast, einfädig und parallel) und `Fremdlast_gemessen` neue Wackler geworden.
- `Rueckschritt_bleibt_rot` prüft die Fremdlast nicht mehr. Die eigentliche Aussage „Rückschritt bleibt rot“ wird in allen 6 Fällen weiter geprüft, auch unter Last, und nie übersprungen.
- `Fremdlast_gemessen`:
  - Teil 1 prüft weiter, dass fremde Prozesse erkannt werden (≥ 40 %) und `Best` nachmisst. Das gilt auch unter Last.
  - Teil 2 „eigene Threads zählen nicht“ misst direkt davor eine Grund-Fremdlast ohne eigene Threads. Eigene Threads dürfen sie um höchstens 10 Prozentpunkte erhöhen.
  - Liegt die Grund-Fremdlast schon bei 10 % oder mehr, meldet der Test sauber Überspringen (`Ueberspringen.Weil`).

**K2:** In `Lastmessung.Best` steht jetzt, warum die Nachmessungen auf 3 begrenzt sind: Ein nur gelegentlich langsamer Rückschritt erwischt bei mehr Versuchen eher einen schnellen Lauf.

**Läufe:** `T0804Lastmessung`, `T0804LoBeobachtung` und `T0777StilleTests`, einmal unbelastet und einmal unter 32 eigenen Rechenprozessen (per PID beendet). Unbelastet 16/16 grün. Unter Last 11 grün und 5 sauber übersprungen: Unbelastet_faktor_eins ×2, Spitze_vor_der_messung ×2, Fremdlast_gemessen Teil 2 (Grund-Fremdlast über 10 %). Alle 6 `Rueckschritt_bleibt_rot`-Fälle grün, also Rückschritt erkannt. Logs: `reports/T-0804/korrektur2-*.log`.

## Status

Umgesetzt, gezielt getestet, Branch gepusht. Merge und Release nur nach OK.
