# Bericht T-0804: Messung und Wackler

**Auftrag:** `tasks/T-0804-messung-wackler.md` (Auswahl 01.12.2026 „Entscheide selbst“ nach 0.9.123).
**Basis:** main e61497c66 (0.9.123). Version nicht geändert.
**Branch:** `claude/T-0804-messung-wackler`. Gearbeitet in einer eigenen frischen Kopie im Temp-Ordner, nach dem Push gelöscht.
Produktcode ist nicht geändert; alle drei Punkte betreffen die Messung bzw. Beobachtung in den Tests.

## 1 – Lastspitzen während der Messung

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

- Verlässlichere Prüfungen: Zeittests erkennen jetzt auch kurze Lastspitzen während einer Messung und werten sie fair. Ein echter Rückschritt im Programm fällt weiter auf.
- Die Prüfung der LibreOffice-Zusammenarbeit beobachtet gestartete Programme jetzt lückenlos über Windows-Ereignisse statt über Stichproben.

## Status

Umgesetzt, gezielt getestet, Branch gepusht. Merge und Release nur nach OK.
