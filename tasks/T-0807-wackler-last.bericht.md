# Bericht T-0807: Wackler unter Last

**Auftrag:** `tasks/T-0807-wackler-last.md` (Auswahl 02.12.2026 „Entscheide selbst“ nach 0.9.124).
**Basis:** main 7dfbde1ea (0.9.124). Version nicht geändert.
**Branch:** `claude/T-0807-wackler-last`. Gearbeitet in einer eigenen frischen Kopie im Temp-Ordner, nach dem Push gelöscht. Zum Vorher-Vergleich diente ein `git worktree` von main im eigenen Temp-Ordner (ebenfalls gelöscht).
Belege: `reports/T-0807/`.

## 1 – Avalonia-Startfehler unter Last

**Ursache (Quelltext Avalonia 12.1.4 gelesen: `HeadlessUnitTestSession`, `Dispatcher.ThreadStorage`, `AvaloniaHeadlessPlatform`, `RenderLoop`):**
- Vor JEDEM Oberflächentest ruft der Testrahmen `Dispatcher.ResetBeforeUnitTests()` (→ `s_uiThread = null`) und baut die Anwendung neu auf (`SetupUnsafe`).
- Der neue Dispatcher entsteht erst spät, beim ersten Zugriff auf `Dispatcher.UIThread` – in `AvaloniaHeadlessPlatform.Initialize → new Compositor → DefaultRenderLoop.Add`.
- `Dispatcher.UIThread` legt bei `s_uiThread == null` einen Dispatcher für den GERADE aufrufenden Thread an, und der erste angelegte wird „UI-Thread“.
- Greift in dieser Lücke ein anderer Thread auf `Dispatcher.UIThread` zu, gehört der UI-Dispatcher ihm, und `VerifyAccess` in `DefaultRenderLoop.Add` wirft genau „The calling thread cannot access this object“. Unter Last wird die Lücke (Laufzeit-, Schrift-, Zeichen-Einrichtung) länger.
- Fremde Zugriffe gab es reichlich: `FensterAufraeumen.After` prüfte nach JEDEM Test `Dispatcher.UIThread.CheckAccess()` – bei gewöhnlichen `[Fact]` auf einem fremden Test-Thread, parallel zu Oberflächentests. Dazu 20 Stellen in `src/Trendo.App`, die von Hintergrund-Threads `Dispatcher.UIThread.CheckAccess/Invoke/InvokeAsync` aufrufen (Handy-Server, Scan, Engine-Prüfung, Freigabe, Claude-Puls, Stammbaum). T-0771 hatte nur `Post` umgestellt.

**Nachstellung (Rot auf main):** `T0807AvaloniaStart_Ui.Fremder_thread_beim_neuaufsetzen` – ein fremder Thread fragt ununterbrochen `Dispatcher.UIThread.CheckAccess()`, während der Testrahmen 40-mal die Anwendung neu aufsetzt. main: 3 von 3 Läufen rot, je **40 von 40 Starts** mit genau der Meldung aus dem Katalog (`reports/T-0807/avalonia-rot-vorher.log`).

**Behebung:**
- Testrahmen (`tests/Trendo.App.Tests/UiTests.cs`, `TestApp`): als allererster Schritt jeder Einrichtung (vor dem Laufzeit-Teilsystem) holt sich der Thread der Testsitzung den Dispatcher (`DispatcherSichern`). Hat ein fremder Thread im verbleibenden Augenblick gewonnen, wird wie von Avalonia selbst zurückgesetzt (`ResetBeforeUnitTests` per Reflection, mit klarer Meldung, falls Avalonia die Methode einmal nicht mehr hat) und neu angelegt; gezählt in `TestApp.Uebernahmen`.
- Ursachen-Quellen entfernt: `FensterAufraeumen.After` prüft den Thread gegen `TestApp.SitzungsThread` statt `Dispatcher.UIThread`. Im Programm gehen Prüfen/Aufrufen über den Dispatcher des Fensters (`_ui`) bzw. das neue `UiThread.CheckAccess()` (legt nie einen Dispatcher an). Im laufenden Programm gibt es nur einen Dispatcher – dort ändert sich nichts.
- Quelltext-Wächter `T0807DispatcherWaechter` (Kern): kein `Dispatcher.UIThread.CheckAccess/Invoke/InvokeAsync` in `src/Trendo.App` (außer `UiThread.cs`), keiner in `FensterAufraeumen.cs`. Auf main rot: 20 Treffer im Programm + 1 im Aufräumen (`reports/T-0807/dispatcher-waechter-rot-vorher.log`).

**Grün:** Nachstellung 3/3 grün; der Testrahmen erkannte und behob dabei 288, 93 bzw. 370 Übernahmen (`reports/T-0807/avalonia-gruen-nachher.log`) – der Test provoziert den Fall also wirklich.

## 2 – Speicherbereinigungs-Pausen (`Many_circles_fast`)

**Befund:** Der Prüfling allokierte selbst übermäßig: **48 261 MB** für 50 001 Kreise (rund 1 MB je Kreis), allein 23–26 s mit 2,9–3,1 s GC-Pausen. Messung nach Typ (EventListener auf `GCAllocationTick`) und je Abschnitt (`GC.GetAllocatedBytesForCurrentThread`): G-Code-Text 10,8 GB, Versatz (`OffsetLoops`) 15,8 GB, Engstellen (`Unreached`) 7,2 GB, Bahnprüfung (`Nearest`) 8,6 GB – überwiegend kurzlebige Zwischen-Zeichenketten, LINQ-Objekte und Funktions-Objekte je Strecke bzw. Messpunkt.

**Im Programm behoben** (`src/Trendo.Core/W6/CncCam.cs`, nur Allokationen, gleiche Rechnung):
- G-Code: Zahlen direkt in den StringBuilder (`AppendI`/`AppendG1`, gleiche Formatierung `0.####` invariant); Stegsuche nur, wenn es Stege gibt (eigene Methode `TabCuts`).
- Selbstschnitte der Versatzlinie: erst ohne Liste prüfen (`RefGrid.Any`, gleiche Kandidaten wie `Near`), meist gibt es keinen.
- Bogenrichtungen ohne LINQ; Messpunkt-Liste vorab in passender Größe; eine Prüf-Funktion je Bahn bzw. je Kontur statt je Strecke/Messpunkt; Streckenliste der Raster vorab in passender Größe; in `Along` eine Funktion je Aufruf statt je Stück.
- **Gleichheit belegt:** SHA-256 über G-Code, Hinweise und alle Bahnpunkte für 5 Zeichnungen (3000 Kreise, Platte mit Löchern und Stegen, Kamm, Stern mit Stegen, Gravur offen) vorher = nachher (`reports/T-0807/g-code-gleichheit.log`). Dazu alle Fräs-/CAM-Testklassen grün (siehe Läufe).
- **Allokationen allein: 48 261 MB → 29 246–29 336 MB (−39 %)**, GC-Pausen allein 2,9–3,1 s → 2,2–2,3 s, Gen0-Läufe unter Störlast 4654 → 3467 (`reports/T-0807/allokation-allein.log`, `gc-last-vorher-nachher.log`). Die Wanduhr allein bleibt bei 23–26 s (die Arbeit ist rechenbegrenzt).

> **Überholt durch die Korrekturrunde (unten, M1):** Die GC-Gutschrift ist wieder entfernt – sie verdeckte eigene Allokations-Rückschritte. Dieser Abschnitt bleibt als Verlauf stehen.

**Fremde GC-Last fair eingerechnet** (`tests/Trendo.Core.Tests/Lastmessung.cs`):
- `Measure(…, eigenGc:)` – optional, je Test gemessen und begründet. Nur GC-Pausen ÜBER diesem eigenen Anteil der Dauer zählen als fremd (`Messung.FremdGcMs`): Speicherbereinigung hält alle Threads des Prozesses an, im Katalog auch für Speicher paralleler Tests.
- Grenze = min(Grenze × MaxFaktor, Grenze × Lastfaktor + fremde GC-Pausen). **MaxFaktor 4 bleibt.** Ohne `eigenGc` exakt wie bisher (alle anderen Zeittests unverändert).
- `Many_circles_fast` nutzt `eigenGc: 0.15` (allein gemessen 9–12 %).
- Rückschritt bleibt rot: mehr Rechenzeit wird nie gutgeschrieben; eigene Pausen bis 15 % zählen voll (`T0807LastGc.Rueckschritt_bleibt_rot`, `Begrenzt`). Katalogfall 162 s / 53 s Pausen / Faktor 1,20: Grenze vorher 144 s (rot), jetzt 172,7 s (`T0807LastGc.Katalogfall`).
- Protokoll je Messung jetzt mit Allokationen und Gen2-Läufen.

**Lastbeleg** (8 eigene Rechenprozesse + im selben Prozess ein GC-Störer mit 20 Mio. lebenden Objekten, die zwei Threads laufend umbauen; Prozesse per PID beendet): vorher 136 222 ms, GC-Pausen 83 453 ms (61 %), Grenze 172 644 ms (nur dank Lastfaktor 1,44 grün); nachher 127 096 ms, GC-Pausen 84 280 ms, davon fremd 65 215 ms, Grenze 232 079 ms. Das 162-s-Rot selbst war lokal nicht nachzustellen; belegt ist, dass die Pausen in der Größenordnung des Katalogs entstehen und jetzt begründet eingerechnet werden.

## 3 – `BlenderLinkTests.M3_restart_foreign`

**Befund (Zeitspur, `reports/T-0807/m3-last-vorher.log`):** Unbelastet braucht M3 rund 7,8 s, davon nach dem Absturz ~4,2 s bis „Getrennt“: zwei Kennungsabfragen auf den nun geschlossenen Port, und Windows braucht für einen Verbindungsversuch auf einen geschlossenen Port auf 127.0.0.1 etwa 2 s. `Until` zählte 400 × 25 ms (≈ 10–12 s) – knapp. Unter Thread-Pool-Mangel (Nachstellung: 64 blockierende Pool-Arbeiten) auf main 1 von 5 Läufen rot nach 60 s („Bedingung nicht erreicht“), bei 256 Blockern ein Lauf 181 s.

**Behebung:** M3 wartet ereignisbasiert auf den Statuswechsel (`BlenderLink.Changed`, neue Hilfe `UntilStatus`) mit großzügiger Sicherheitsgrenze in echter Zeit (300 s). Die Aussage bleibt: Zustand „Getrennt“, Text „anderes Blender offen“, genau ein Start. Die übrigen `Until`-Aufrufe bleiben unverändert (einige prüfen bewusst eine kurze Zeit, z. B. M5 „ohne TCP erkannt“ in 3 s). Kein echtes Blender gestartet/beendet.

**Nachher** (`reports/T-0807/m3-last-nachher.log`): 0 Blocker 5/5 grün (7,8 s), 64 Blocker 5/5 grün (7,8–13,2 s), 256 Blocker 5/5 grün (ein Lauf 175 s, danach Grenze von 180 auf 300 s angehoben).

## 4 – X-06 GitHub-Bremse

- Neu `src/Trendo.Core/GitHubBremse.cs`: `GitHubBremse.Ist` (429; 403 mit `x-ratelimit-remaining: 0`, `Retry-After` oder „rate limit“ in der Antwort), `Wartezeit` (`Retry-After` als Sekunden oder Datum, sonst `x-ratelimit-reset`), `Meldung` („… Versuch es in 8 Minuten noch mal. Mit GitHub-Anmeldung gilt eine höhere Grenze.“). `GitHubBremseException` erbt von `InvalidOperationException` – bestehende Anzeigen bleiben.
- `MainWindow.OssSearchHttp`: 403/429 werden unterschieden; ein anderes 403 meldet „GitHub hat die Suche abgelehnt (HTTP 403)“ und ist keine Bremse.
- `W4_X06_Ui.Live`: nur bei `GitHubBremseException` ehrliches `Assert.Skip` mit Grund; kaputte Antwort oder anderes 403 bleibt rot (T-0777).
- Test `T0807GitHubBremse` mit echtem HTTP-Server auf 127.0.0.1 (eigener TCP-Server, HttpClient geht über HTTP dorthin; nur das Ziel ist umgeleitet): 403+Rest 0+Reset → Bremse „in 8 Minuten“ (auch so in `FriendlyError.Say`), 429+Retry-After 120 → „in 2 Minuten“, 403 „secondary rate limit“ ohne Kopfzeilen → Bremse ohne Zeit, anderes 403 → keine Bremse, 200 kaputt → Fehler bleibt, 200 gültig → Treffer. Auf main wäre die Bremse ein allgemeines `InvalidOperationException` ohne Wartezeit (Live-Test rot).
- Live-Test lief hier echt gegen GitHub: grün (nicht gebremst).

## Läufe

- Build `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern gezielt (alle Klassen mit `Lastmessung`/`Lastvergleich`/`CncCam`, `T0804Lastmessung`, `T0807LastGc`, `T0807DispatcherWaechter`, `T0771DispatcherWaechter`, `BlenderLinkTests`, `T0777StilleTests`): **208/208 bestanden**, 6 m 9 s (`reports/T-0807/core-gezielt.log`). `T0807*` + M3 dreimal einzeln: 3 × 6/6 (`core-t0807-3x.log`).
- App gezielt (alle Klassen, die die geänderten Programmstellen berühren: Handy, Scan, Konsole/Port, Engine, Claude-Extras/-Chat, Freigaben, Stammbaum-Gegenprüfung, X-06, T-0771/T-0807, T0742, Fräsen-Oberfläche): **71 Tests, 0 rot, 2 übersprungen** (T-0749 Echtlauf ohne COLMAP – vorbestehend) (`app-gezielt-final.log`); Fräs-Oberfläche zusätzlich 56/56 (`app-fraesen.log`).
- Lastlauf Oberfläche (16 eigene Rechenprozesse, per PID beendet; `T0742_Ui`, `DesignPaket4_Ui`, T-0771/T-0807, X-06, QA017, Konsole): 3 × 32/32, kein „calling thread“ (`avalonia-unter-last.log`). Der Katalogfehler selbst trat hier auch auf main nicht von allein auf – belegt ist er über die Nachstellung (40/40 rot → grün).
- Kein Volltest.

## Abnahmekriterien (für dieses Paket: Test-Verlässlichkeit, kein Fachprogramm)

1. Ergebnis aus leerer Vorlage: NICHT BETROFFEN. 2. Fremddatei: NICHT BETROFFEN. 3. Prozessabbruch: NICHT BETROFFEN. 4. KI-Fachaufgabe: NICHT BETROFFEN. 5. Test vom Klick bis zur Datei: NICHT BETROFFEN (G-Code-Gleichheit ist durch Hash-Vergleich belegt). 6. Bedienung: NICHT BETROFFEN.
Je Punkt des Auftrags: 1 VOLLWERTIG (Rot-Grün nachgestellt, Ursache aus dem Avalonia-Quelltext), 2 VOLLWERTIG für Allokationen und Einrechnung / TEILWEISE für die Nachstellung (Katalog-Rot nicht lokal erzeugt), 3 VOLLWERTIG (Rot unter Pool-Mangel nachgestellt), 4 VOLLWERTIG (lokaler Server; echte Bremse selbst nicht ausgelöst).

## Was NICHT geprüft wurde

- Kein Volltest/Katalog (macht die Hauptsitzung). Ob die Katalog-Wackler damit ganz weg sind, zeigt erst der nächste Katalog.
- Das 162-s-Rot von `Many_circles_fast` war lokal nicht nachzustellen.
- Eine echte GitHub-Bremse wurde nicht ausgelöst (wäre Missbrauch der API); geprüft mit lokalem Server.
- Weitere fremde `Dispatcher.UIThread`-Zugriffe aus Bibliotheken (Avalonia selbst, Fremdpakete) sind nicht ausgeschlossen – der Schutz im Testrahmen fängt sie ab.

## Offene Punkte

- Der Schutz nutzt die interne Avalonia-Methode `Dispatcher.ResetBeforeUnitTests` (Reflection). Fehlt sie nach einem Avalonia-Update, scheitert der Testrahmen mit klarer Meldung statt still.
- Weitere Allokationen in `RefGrid` (Funktions-Objekte je Abfrage in `Any`/`Orig`, Raster je Versatz) – nur mit größerem Umbau des Rasters zu senken; bewusst nicht gemacht.
- Die übrigen `Until`-Aufrufe in `BlenderLinkTests` zählen weiter Schritte; sie fielen bisher nicht auf.

## Berührte Dateien

- `src/Trendo.App/UiThread.cs`, `src/Trendo.App/MainWindow.ClaudeExtras.cs`, `MainWindow.FreePort.cs`, `MainWindow.PhoneRemote.cs`, `MainWindow.ProgGameEngines.cs`, `MainWindow.PromptAction.cs`, `MainWindow.Spec09Scan.cs`, `MainWindow.Stammbaum.cs`, `MainWindow.W4Oss.cs`
- `src/Trendo.Core/W6/CncCam.cs`, neu `src/Trendo.Core/GitHubBremse.cs`
- `tests/Trendo.App.Tests/UiTests.cs` (nur `TestApp`), `FensterAufraeumen.cs`, `W4OssUiTests.cs` (nur `Live`), neu `T0807AvaloniaStartUiTests.cs`, `T0807GitHubBremseTests.cs`
- `tests/Trendo.Core.Tests/Lastmessung.cs`, `DxfWohnungFraesenFix5Tests.cs` (nur `Many_circles_fast`), `BlenderLinkTests.cs` (nur `M3_restart_foreign` + `UntilStatus`), neu `T0807DispatcherWaechterTests.cs`, `T0807LastGcTests.cs`
- `tasks/T-0807-*`, `reports/T-0807/*`

## Vorschlag für `neuerungen/0.9.125.md`

- Fräsen: Das Berechnen der Fräsbahnen für sehr viele Teile braucht rund 40 % weniger Arbeitsspeicher-Umsatz (50 000 Kreise: 29 statt 48 GB kurzlebiger Speicher) – gleicher G-Code, ruhigerer Rechner.
- GitHub-Suche: Bremst GitHub die Anfragen ohne Anmeldung, sagt Trendo jetzt, wie lange man warten muss („Versuch es in 8 Minuten noch mal“). Andere Ablehnungen werden davon unterschieden.
- Verlässlichere Prüfungen: Oberflächentests starten auch unter Last sauber, Zeittests rechnen Speicherbereinigung paralleler Tests begründet heraus, und der Blender-Neustart-Test wartet auf das Ereignis statt auf eine knappe Zeit.

## Korrekturrunde (Gegenprüfung)

Belege: `reports/T-0807/korrektur/`.

**M1 – GC-Gutschrift verdeckte eigene Allokations-Rückschritte (MUSS).**
- Befund bestätigt: `GC.GetTotalPauseDuration()` ist prozessweit. Pausen über 15 % wurden gutgeschrieben, auch die, die der Prüfling selbst verursacht.
- Nachgebaut als `T0807LastGc.Pruefer_reproduktion_bleibt_rot`: dieselbe Rechenarbeit, einmal mit 35 Mio. zusätzlichen langlebigen Objekten (40–48 % GC-Anteil), Grenze wie in der Gegenprüfung knapp unter der Rückschritt-Dauer.
  - Mit der alten Gutschrift (`eigenGc: 0.15`) war der Fall 3 von 3 rot, Rückschritt verdeckt: z. B. 2236 ms gegen eine Grenze mit Gutschrift von 2513 ms (`m1-rot-vorher.log`).
  - Ebenso `Eigene_gc_pausen_ohne_gutschrift` mit den Zahlen der Gegenprüfung (3274 ms, 58 % Pausen, Grenze 2500 ms) und dem Katalogfall.
- **Entscheidung:** keine GC-Gutschrift mehr. Eigene und fremde Pausen lassen sich im selben Prozess nicht trennen:
  - Eine Bedingung „Allokation im Rahmen“ hilft nicht, weil `AllokiertBytes` ebenfalls prozessweit ist.
  - Im Volltest wäre der Rahmen durch fremde Allokationen stets überschritten (also keine Gutschrift, wo sie gebraucht wird).
  - Umgekehrt sähe ein eigener Rückschritt wie Fremdlast aus.
- **Gleichwertig dichte Lösung:**
  1. **Ursache beseitigt statt eingerechnet:** `T0747_Fix5FuenftePruefung` läuft in der bestehenden nicht parallelen Sammlung „T0747 Zeitmessung“ (wie Fix12–Fix20). Dort laufen keine anderen Tests im Prozess, deren Speicher Pausen auslösen könnte. (Korrekturrunde 2: dass das die Ursache der 53 s im Katalog war, ist NICHT belegt – siehe unten.) Fremde Rechenlast aus anderen Prozessen fängt weiter der Lastfaktor (MaxFaktor 4) ab.
  2. **Eigener Allokationstest (a)** (Korrekturrunde 2: in `Many_circles_fast` zusammengelegt, 30-%-Prüfung gestrichen): `T0807LastGc.Fraesbahnen_speicherumsatz_begrenzt`, nicht parallel, deterministisch. Er misst `GC.GetTotalAllocatedBytes(true)` vor und nach `Generate` mit 50 001 Kreisen.
     - Speicherumsatz: Grenze 35 GB, gemessen 29 189–29 252 MB.
     - GC-Pausen: Grenze 30 % der Dauer, gemessen 9 %; die Gegenprüfung lag bei 48–58 %.
     - Mit dem alten `CncCam` (main) rot: „Speicherumsatz 48261 MB über 35 GB“ (`m1-allokation-rot-main.log`).
- `Lastmessung`: `EigenGc`/`FremdGcMs` entfernt, `Grenze = Grenze × Lastfaktor` wie vor T-0807. Allokationen und Gen2-Läufe stehen weiter im Protokoll.
- Nachher 3 × 4/4 grün (`m1-gruen-nachher.log`). Die GC-lastige Nachstellung ist jetzt rot, wie gefordert.

**S1 – Prüfsummen nach Checkout (SOLL).**
- `.gitattributes` um `reports/T-0807/** -text` ergänzt.
- Belege frisch ausgecheckt, `sha256sum -c`: 14/14 OK.
- Für die neuen Belege gibt es `reports/T-0807/korrektur/SHA256SUMS.txt`.

**S2 – unsinnige Wartezeiten (SOLL).**
- `GitHubBremse.Wartezeit`:
  - Sekunden nur, wenn die Angabe aus reinen Ziffern besteht.
  - Ein Datum nur im HTTP-Format (RFC 1123, `TryParseExact("r")`).
  - Alles wird auf 0 s bis 24 h geklemmt (`MaxWarten`).
  - `x-ratelimit-reset` wird ohne `FromUnixTimeSeconds` gerechnet, also ohne Überlauf.
- `Meldung` klemmt ebenfalls.
- Test `T0807GitHubBremse.Wartezeit_grenzfaelle`:
  - 99999999999999 als Retry-After und als Reset → 24 h; 900000000000 → 24 h bzw. „1440 Minuten“; zu große Ziffernfolge → 24 h.
  - „1.5“, „-5“ und ein Nicht-HTTP-Datum → keine Angabe.
  - Ein HTTP-Datum → 5 min.
- Vorher rot mit `ArgumentOutOfRangeException` (`s2-rot-vorher.log`), nachher 3 × 10/10 grün inkl. `W4_X06_Ui` (`s2-gruen-nachher.log`).

**H2 – Wächter mehrzeilig/Alias (optional, gemacht).**
- `T0807DispatcherWaechter` sucht jetzt `UIThread . CheckAccess/Invoke/InvokeAsync (` mit beliebigem Leerraum (auch über Zeilen) und unabhängig vom Namen davor (Alias). Kommentare werden ausgeblendet, Zeilennummern bleiben richtig.
- Neuer Test `Waechter_mehrzeilig_und_alias`. Der alte zeilenweise Vergleich auf „Dispatcher.UIThread.CheckAccess(“ hätte Alias und Zeilenumbruch nicht erkannt.
- Nicht erkannt wird ein Umweg über eine Variable; den fängt der Schutz im Testrahmen ab.
- `src/Trendo.App` ist auch mit dem schärferen Wächter frei (`h2-waechter.log`).

**Läufe Korrekturrunde.**
- Build: 0 Fehler.
- Kern gezielt (alle CncCam-/Lastmessung-Klassen inkl. Fix12, T0804, T0807*, T0771-Wächter, BlenderLinkTests, T0777StilleTests): **215/215 bestanden**, 6 m 45 s (`core-gezielt.log`).
- App: `T0807GitHubBremse` + `W4_X06_Ui` 3 × 10/10.
- Kein Volltest.

**Angepasster Vorschlag für `neuerungen/0.9.125.md`** (ersetzt den Vorschlag oben):
- Fräsen: Das Berechnen der Fräsbahnen für sehr viele Teile setzt rund 40 % weniger Arbeitsspeicher um (50 000 Kreise: 29 statt 48 GB kurzlebiger Speicher) – gleicher G-Code, ruhigerer Rechner. Ein eigener Test hält diese Grenze.
- GitHub-Suche: Bremst GitHub die Anfragen ohne Anmeldung, sagt Trendo jetzt, wie lange man warten muss (höchstens 24 Stunden, auch bei unsinnigen Angaben des Servers). Andere Ablehnungen werden davon unterschieden.
- Verlässlichere Prüfungen: Oberflächentests starten auch unter Last sauber, der große Fräs-Zeittest läuft ohne parallele Tests, und der Blender-Neustart-Test wartet auf das Ereignis statt auf eine knappe Zeit.

## Korrekturrunde 2 (Nachprüfung)

Belege: `reports/T-0807/korrektur2/`. M1, S1, S2 und H2 sind laut Nachprüfung bestätigt.

**N1 – `Pruefer_reproduktion_bleibt_rot` wackelte unter Fremdlast.**
- Die Grenze kam aus der Messung selbst (≈ 0,84 × Dauer) und wurde mit dem Lastfaktor multipliziert. Ab Faktor ~1,2 lag sie über der Dauer, und der Test meldete fälschlich „verdeckt“.
- Behoben: Der Live-Teil ist gestrichen.
- Dieselbe Aussage belegt jetzt deterministisch `T0807LastGc.Eigene_gc_pausen_ohne_gutschrift` mit den Zahlen der Gegenprüfung:
  - 3274 ms bei 58 % Pausen und 2571 ms bei 48 % Pausen bleiben gegen 2500 ms rot.
  - Pausen ändern die Grenze nie.
- Damit hat dieser Test keine Messung mehr und kann nicht wackeln.

**N2 – Grenze „GC-Pausen ≤ 30 %“ ohne Lastfaktor.**
- Gestrichen, weil der GC-Anteil an der Fremdlast hängt: unter 32 Rechenschleifen 47 % (32 / 81 s im Beleg unten).
- Es bleibt nur die 35-GB-Grenze. Sie hängt nicht an der Last: 29 541–29 544 MB unter 16 und 32 Schleifen.

**H-b – Allokation und Dauer in einem Lauf.**
- `T0807LastGc.Fraesbahnen_speicherumsatz_begrenzt` ist entfernt.
- `T0747_Fix5FuenftePruefung.Many_circles_fast` prüft jetzt im selben Lauf die Zeit und `Messung.AllokiertBytes ≤ 35 GB`. Das ist zulässig, weil der Test in der nicht parallelen Sammlung läuft: prozessweit gezählt sind das der Prüfling und die nicht allokierende Vergleichsarbeit.
- Das spart einen zweiten Lauf mit 50 001 Kreisen (rund 22–25 s im Katalog).
- Rot gegen den alten `CncCam` von main: „Speicherumsatz 48262 MB über 35 GB“ (`hb-allokation-rot-main.log`).

**H-a – Ursache der 53 s ehrlich formuliert.**
- Dass die 53 s GC-Pausen im Katalog von Speicher paralleler Tests im selben Prozess kamen, ist NICHT belegt.
- Laut Nachprüfung entstehen 41–45 s Pausen schon allein durch CPU-Überbuchung. Eigener Beleg: unter 32 Rechenschleifen 38 s Pausen in 81 s, ganz ohne parallele Tests.
- Die nicht parallele Sammlung schließt nur EINE mögliche Quelle aus. Gegen CPU-Überbuchung wirken der Lastfaktor (bis 4) und der geringere Speicherumsatz, nicht die Sammlung.
- Die frühere Aussage oben ist entsprechend markiert.

**H-c – Kommentarfilter im Wächter griff in Zeichenketten.**
- Zeichenketten (rohe `"""…"""`, wörtliche `@"…"`, normale `"…"`, Zeichen `'…'`) werden jetzt erkannt und unverändert gelassen; nur echte Kommentare werden ausgeblendet.
- Test `T0807DispatcherWaechter.Waechter_zeichenketten_sind_keine_kommentare` (u. a. `"https://…"` und `"/*"` vor dem Zugriff): vorher rot, Erwartet `[1]`, Tatsächlich `[]` (`hc-rot-vorher.log`), nachher grün (`hc-gruen-nachher.log`).
- `src/Trendo.App` ist mit dem genaueren Filter weiterhin frei.

**Lastbelege** (`lastlauf.log`, eigene Python-Rechenschleifen, per PID beendet; Klassen `T0747_Fix5FuenftePruefung`, `T0807LastGc`, `T0807DispatcherWaechter`):

| Last | `Many_circles_fast` | Lastfaktor / Grenze | GC-Pausen | Speicherumsatz | Testzahlen |
|---|---|---|---|---|---|
| 16 Schleifen | 54 343 ms | 4,00 / 480 000 ms | 11 969 ms | 29 544 MB | 12/12 (55 s) |
| 32 Schleifen | 81 050 ms | 4,00 / 480 000 ms | 38 407 ms (47 %) | 29 541 MB | 12/12 (1 m 31 s) |

**Läufe Korrekturrunde 2:**
- Build: 0 Fehler.
- Kern gezielt (alle CncCam-/Lastmessung-Klassen, T0804, T0807*, T0771-Wächter, BlenderLinkTests, T0777StilleTests): **214/214 bestanden**, 6 m 24 s (`core-gezielt.log`).
- Kein Volltest.

**Endgültiger Vorschlag für `neuerungen/0.9.125.md`** (ersetzt die Vorschläge oben):
- Fräsen: Das Berechnen der Fräsbahnen für sehr viele Teile setzt rund 40 % weniger Arbeitsspeicher um (50 000 Kreise: 29 statt 48 GB kurzlebiger Speicher) – gleicher G-Code, ruhigerer Rechner. Ein Test hält diese Grenze.
- GitHub-Suche: Bremst GitHub die Anfragen ohne Anmeldung, sagt Trendo jetzt, wie lange man warten muss (höchstens 24 Stunden, auch bei unsinnigen Angaben des Servers). Andere Ablehnungen werden davon unterschieden.
- Verlässlichere Prüfungen: Oberflächentests starten auch unter Last sauber, der große Fräs-Zeittest läuft ohne parallele Tests und rechnet Pausen der Speicherbereinigung nicht mehr heraus, und der Blender-Neustart-Test wartet auf das Ereignis statt auf eine knappe Zeit.
