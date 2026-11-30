# Bericht T-0798: Lernen-Restpunkte

Zweig `claude/T-0798-lernen-rest`, Basis main `e94b3c873` (0.9.119). Version, `installer/neuerungen/` und `requirements.yaml` sind unverändert. Es gab keinen Claude-Echtlauf, und kein Test startet einen Server.

## Befunde aus den Vorberichten (Zitate)
- T-0779 (`tasks/T-0779-quiz-kurse.bericht.md`, Z. 11): „Bilder nur an der Endung erkannt | `KursKit.BildInhaltOk`: … SVG als XML (ohne DTD) mit Wurzel `svg`“.
  - Der Inhalt eines SVG wurde also nur auf die Wurzel geprüft. Skripte, `on…`-Attribute, `foreignObject` und äußere Verweise kamen unverändert als `data:image/svg+xml` in die Kurs-Webseite und das SCORM-Paket.
  - Das Audit `docs/claude/audit_98_113/agentenberichte/V098-102_zusammenfassung.md:116` schlägt dafür einen SVG-Bereiniger vor.
- T-0781 (Z. 124): „für c·x^a an der Stelle 0 die exakte Regel (konvergent genau für a > −1, sonst divergent)“.
  - Die Regel galt nur für x^a an der Stelle 0. Bei (x − 1)^(−0,99) an der Stelle 1 griff die Schätzung über F(1 + 10⁻²…10⁻¹²). F = 100·(x − 1)^(1/100) steht bei 10⁻¹² aber erst bei 75,9, und die Gegenrechnung kam auf 16,8. Ergebnis war „existiert vermutlich nicht“, richtig ist 100.
- T-0781 (Z. 111): „kurzer Versuch mit 0,1 s Kern-Zeitgrenze direkt, sonst … im Hintergrund“, Kern-Grenze 3 s (`Rechenzeit.Standard`).
  - Die genaue Zahl „3,5 s“ steht in keinem Bericht. Gemessen habe ich deshalb die Zeit-Tests des Mathe-Kerns.
  - `T0781Runde2Tests.Niedrig` brauchte unter Volllast auf dem alten Stand **3,29 s bzw. 3,46 s**. Er lief also bis in den 3-s-Abbruch („Die Rechnung dauert zu lange“) und lag knapp unter der Testgrenze von 4,5 s. Das ist der wackelnde Zeitpunkt.
- T-0782 (Z. 117, M7): „`VerraetLoesung` erkennt: … Zahlwörter bis 99, Unicode-Minus …“.
  - „minus drei“ wurde zu „minus 3“. Damit galt die Lösung −3 als nicht verraten, die Lösung 3 dagegen fälschlich als verraten. Dasselbe passierte bei „minus einhalb“ und „minus drei viertel“.
  - In der Antwortprüfung (M8, Z. 118) ergaben „minus 3“ und „minus drei“ nur „Hier ist eine Zahl gefragt.“.
  - Zur Laufzeit: `Zahlwort()` ruft je Text gut 1 400 `Regex.Replace` mit wechselnden Mustern auf. Der Regex-Zwischenspeicher fasst nur 15 Einträge, deshalb wurde jedes Muster neu übersetzt.

## Änderungen
1. **Mathe (x − 1)^(−0,99)**
   - `MatheGleichung.cs`: `PotenzBeiNull` wird zu `PotenzBeiStelle`. Die exakte Regel (konvergent genau für a > −1) gilt jetzt für c·(m·x + q)^a an der Nullstelle −q/m.
   - Die Gegenrechnung `ProbeUneigentlich` ergänzt den ausgesparten Rest exakt mit f(p ± δ)·δ/(a + 1). Sie nutzt dafür weiter nur f und ist damit grün (100).
   - `MatheKern.Rechne`: neuer Schritt „Definitionsbereich: x > 1“ mit Begründung, nämlich „negative Basis hoch … hat keinen reellen Wert … komplexe Werte zeigt der Helfer nicht“. Er gilt für Potenzen mit nicht ganzzahligem Exponenten und linearer Basis:
     - Gerader Nenner bzw. Dezimalzahl: b > 0 bzw. b ≥ 0.
     - Ungerader Nenner: nur b ≠ 0. Die Kubikwurzel bleibt wie in der Schule reell; das sichern die bestehenden T-0781-Tests.
   - `Calc.Plot` (`Utilities.cs`): Liegt eine Polstelle zwischen zwei Abtaststellen, fügt die Funktion dort einen NaN-Punkt ein. `GraphView` beendet die Linie an NaN, eine senkrechte Linie über die Polstelle entsteht also nicht mehr.
     - Erkennung bei Vorzeichenwechsel: halbieren; an einer Polstelle werden beide Ränder riesig, an einer Nullstelle winzig.
     - Erkennung ohne Vorzeichenwechsel: dem Ausreißer folgen.
     - Parabel, Sinus, x³ − x und ein spitzes Maximum bekommen keine Lücke.
   - Links von 1 ist der Graph leer, so wie bisher; Werte werden dort nicht vorgetäuscht.
2. **Zeitgrenze** (Algorithmus geändert, Grenze unverändert 3 s)
   - `Polynom.Hoch` zählt vorab nur die Exponenten (Mengen-Faltung ohne Bruchrechnung). Ergeben sich mehr als 5000 Glieder, wird sofort abgelehnt. Vorher entstanden Zwischenpotenzen wie b^16 mit bis zu 1,6 Mio. Produkten.
   - `operator *` bricht ab, sobald 5000 Glieder überschritten sind. Die Zeit prüft er jetzt alle 1024 Schleifendurchläufe statt bei `Count & 255`.
   - Schnellerer Monom-Schlüssel ohne LINQ.
   - `Polynom.Aus` merkt sich das Ergebnis je Term-Objekt (`ConditionalWeakTable`). Vorher wurde (x+y+1)^60 fünfmal ausgerechnet.
   - Summen werden direkt in das Ergebnis addiert. Vorher kopierte `r += p` jedes Mal das ganze Polynom, das Verhalten war quadratisch.
   - `Aufloesen` bricht vor der Vereinfachung von mehr als 400 Produkten ab, statt danach.
3. **Nachhilfe-Filter** (`NachhilfePruefung.cs`)
   - `Zahlwort()` nutzt drei vorkompilierte Ausdrücke mit Alternativen, wie bisher die längsten zuerst.
   - Das Verhalten ist gleich: Ein Abgleich alt gegen neu über 20 000 Zufallstexte aus Zahl- und Bruchwörtern, „einhalb“, „anderthalb“ und Füllwörtern ergab **0 Abweichungen**. Der Abgleich lief als einmalige Probe und ist nicht eingecheckt.
4. **Zahlwort-Minus**
   - Nach dem Umwandeln der Zahlwörter wird „minus/negativ“ vor einer Zahl zu „−“. „5 minus 3“ bleibt eine Rechnung 5 − 3 und wird von der Rechen-Erkennung erfasst.
   - „minus null“, „minus einhalb“, „minus dreieinhalb“ und „minus drei viertel“ werden erkannt.
   - `Vergleiche` liest bei Zahl-Antworten auch „minus drei“, „minus 3“ und „negativ drei“.
5. **SVG im Kurs-Export** (neu `src/Trendo.Core/Wissen/SvgSauber.cs`, Aufruf in `KursHtml.Html`, wirkt damit auch im SCORM-Paket)
   - **Wahl: bereinigen statt rastern.** Das Bild bleibt eine scharfe, kleine Vektorgrafik. Rastern bräuchte einen SVG-Renderer im Kern, also eine neue Abhängigkeit, und würde Text und Linien unscharf machen.
   - Erlaubnisliste für Elemente und Attribute.
   - Ganz weg fallen:
     - script, foreignObject
     - Animationen (set/animate können href umsetzen)
     - alle on…-Attribute
     - Kommentare
     - fremde Namensräume
   - `a` wird ausgepackt, der Inhalt bleibt sichtbar.
   - Verweise sind nur als `#id` erlaubt; bei `image` zusätzlich data:image/png, jpeg, gif oder webp.
   - `use`, `image` oder `textPath` mit fremdem Ziel werden entfernt.
   - CSS: @import fällt weg, `url()` ist nur mit `#id` oder Rasterdaten erlaubt.
   - CSS mit javascript:, expression(, behavior:, -moz-binding oder einem CSS-Escape (`\`) fällt ganz weg.
   - Kein DTD, keine XML-Deklaration. Nicht lesbares SVG wird gar nicht eingebettet.

## Rot-Grün
- Rot gegen main `e94b3c873`: `reports/T-0798/rot-vorher.txt`. Im Altstand lief nur die neue Testdatei. Die zwei reinen `SvgSauber`-Tests übersetzen dort nicht und waren herausgenommen; der Kurs-Export-Test ist der Rot-Beleg für Punkt 5.
- Ergebnis: **23 von 28 rot**. Die 5 grünen Fälle:
  - `Integral_lineare_basis` (Schutz: (2x−2)^(−1/2) schaffte die Extrapolation schon).
  - `Zeitgrenze_greift`: Schutz. Der `Count & 255`-Fehler ließ sich so nicht rot zeigen, die Änderung ist nur durch Codelesen begründet.
  - Drei Abgrenzungsfälle aus Punkt 4: „minus null“ → 0, „Minuszeichen vor der Drei“ und „−3“.
- Grün:
  - `T0798LernenRestTests` **38/38**.
  - P1: 4 Tests (Integral ×3 Schreibweisen, lineare Basis, Definitionsbereich, Graph).
  - P2: 3 Tests.
  - P3: 1 Test.
  - P4: 11 + 6 Fälle.
  - P5: 9 böse Fälle (script, onload/onclick, `xlink:href=javascript:` auch mit Tab, foreignObject mit iframe, `<use href="http…">`, CSS `url(javascript:…)` mit style-Attribut und `fill=url(http…)`, CSS-Escape mit @import, Animation setzt href, image nach außen bzw. SVG-in-SVG), dazu ein harmloses SVG, das unverändert bleibt (`XNode.DeepEquals`, Verlauf, style mit url(#id), use #id, Text, PNG), und der Kurs-Export.

## Messwerte
**Punkt 2 (Mathe-Kern):**

| Fall | Allein, vorher | Allein, nachher | Volllast (16 Rechenschleifen), vorher | Volllast, nachher |
|---|---|---|---|---|
| `Vereinfachen (x+y+z+w+v+1)^30` | 503–1 103 ms | 12–49 ms | 1 203 / 2 087 ms | 36 / 27 ms |
| `Ausmultiplizieren (x+y+1)^60` (1891 Glieder) | 1 775–2 787 ms | 445–509 ms | 3 484 / 3 077 ms | 1 160 / 1 198 ms |
| `T0781Runde2Tests.Niedrig` (Grenze 4,5 s) | 1 683 ms | – | **3 291 / 3 458 ms** (3-s-Abbruch) | 461 / 394 ms |

**Punkt 3 (`VerraetLoesung` je KI-Antwort):**

| | Vorher | Nachher |
|---|---|---|
| Allein | 15,7 ms bzw. 12,3 ms (Rot-Lauf) | 0,13 ms |
| Volllast | 28,1 / 37,7 ms | 0,24 / 0,24 ms |

Rohdaten: `reports/T-0798/messung-volllast.txt`.

## Gezielte Testläufe
- Core, 413 Tests: 412 bestanden, 1 übersprungen (`T0782_Belege`, nur mit Variable).
  - `T0798LernenRestTests` 38, `HelferTests` 25, `MatheKernTests` 81, `T0781Gegenprobe` 34, `T0781Runde2` 8, `T0781Runde3` 13, `T0779QuizKurse` 14, `T0779Gegenpruefung` 5.
  - `T0782_*` 33, `T0784*` 4, `T0796NurLokalTests` 27 (Wächter), `WissenStudios` 38, `WissenAdapter` 2, `PromptAction` 87 und weitere.
- App:
  - `T0781Wissen_Ui` 19 (17 bestanden, 2 übersprungen FREMD/ECHT)
  - `T0782Lernen_Ui` 9 (8 + 1 übersprungen)
  - `T0782Gegenpruefung_Ui` 6/6
  - `T0779QuizKurse_Ui` 11 (10 + 1 übersprungen)
  - `T0796_NurLokal_Ui` 3/3
- Build `Trendo.sln` Release: 0 Fehler.
- Kein Volltest (den macht die Hauptsitzung).

## Offene Punkte
- „3,5 s“ ist in den Berichten nicht wörtlich belegt. Gemessen und behoben ist der Mathe-Kern-Test, der unter Last im 3-s-Abbruch landete.
- Die Vorab-Zählung in `Polynom.Hoch` setzt voraus, dass beim Potenzieren keine ganzen Glieder wegfallen. Das kommt bei Schulaufgaben praktisch nicht vor, und auch der alte Weg brach schon bei zu großen Zwischenpotenzen ab.
- Bei mehr als 5000 Gliedern gibt „Ausmultiplizieren“ wie bisher den Term unverändert zurück, ohne Hinweis „zu groß“. Das war vorher schon so und ist nicht Teil dieses Pakets.
- Definitionsbereich nur für lineare Basen; `sqrt(…)` als Funktion und nicht lineare Basen bekommen keinen eigenen Schritt.
- „fünf minus drei“ mit der Lösung −3 gilt als verraten (Zahl „−3“ im Text). Der Filter irrt bewusst zur Vorsicht.
- Die Polstellen-Erkennung im Graphen verbindet Sprungstellen ohne Unendlichkeit (z. B. round) weiter. Das ist unverändert.

## Geänderte Dateien
- geändert:
  - `src/Trendo.Core/Wissen/MatheGleichung.cs`
  - `src/Trendo.Core/Wissen/MatheKern.cs`
  - `src/Trendo.Core/Wissen/Algebra.cs`
  - `src/Trendo.Core/Wissen/Kurse.cs`
  - `src/Trendo.Core/Utilities.cs`
  - `src/Trendo.Core/Lernen/NachhilfePruefung.cs`
- neu:
  - `src/Trendo.Core/Wissen/SvgSauber.cs`
  - `tests/Trendo.Core.Tests/T0798LernenRestTests.cs`
  - `reports/T-0798/rot-vorher.txt`
  - `reports/T-0798/messung-volllast.txt`
  - `tasks/T-0798-lernen-rest.md`, `tasks/T-0798-lernen-rest.bericht.md`

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS
- Verwendete Sprachen: C# (.NET 10)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Mathe-Kern, Filter und Export laufen im .NET-Prozess. Die Ursachen waren Algorithmen: doppelte Rechnung, quadratisches Addieren und nicht zwischengespeicherte Regex. Nach der Behebung liegen die Fälle im Millisekunden-Bereich. Rust brächte eine zweite Toolchain und FFI ohne messbaren Vorteil.
- Durchgeführte Tests: siehe oben.
- Gemessene Verbesserungen:
  - Filter: Faktor ≈ 120 allein bzw. ≈ 140 unter Last.
  - (x+y+1)^60: Faktor ≈ 4–5.
  - Zu große Potenz: Faktor ≈ 30–70.
- Offene Probleme: siehe oben.

## Korrekturrunde 1

Basis `1cd4c258a`, neue Commits auf demselben Zweig, kein force. Die Gegenprüfung sagte „freigabefähig ja“; behoben sind die folgenden Funde, jeder mit einem Test, der vorher rot war. Rot-Lauf gegen `1cd4c258a`: `reports/T-0798/rot-korrektur1.txt`, alle 7 neuen Fälle rot, die 38 alten grün.

| Fund | Ursache | Änderung | Test (`T0798LernenRestTests`) |
|---|---|---|---|
| M1: (3 − 3x)^(−0,99), (3x − 3)^(−0,99), (3 − 3x)^(−0,9): Wert richtig, Probe gelb („—“) | Nicht der Rest (f(p ± δ)·δ/(a + 1) gilt auch für m ≠ 1). Dicht am Pol löscht 3 − 3x Stellen aus, f rauscht relativ um etwa 10⁻⁸. Simpson mit fester Genauigkeit 10⁻¹² erreichte das nie, lief in die Grenze von 200 000 Aufrufen und gab NaN zurück. Bei x − 1 ist die Differenz exakt, daher dort grün. | `ProbeUneigentlich`: In den Zehnerstücken zum Pol hin ist die Simpson-Genauigkeit relativ zum Stück (10⁻⁸ · grobe Schätzung, mindestens 10⁻¹²). | `K1_gegenrechnung_steigung` (3 Fälle, Sollwert 3^(−b)/(1 − b) im Test selbst gerechnet) |
| M2: „= 23827/707 ≈ 33,70…“ | `Bruch.Naeherung(summe, 1000)` für jeden Grenzwert | Ein Bruch erscheint nur, wenn er exakt hergeleitet ist: F an allen Teilstück-Enden exakt auswertbar (`Auswertung.Exakt`) und gleich dem Grenzwert. Ohne exakte Herleitung nur ein kleiner Nenner ≤ 100 auf 10⁻⁹ genau (z. B. ∫₀¹ ln x = −1 über die Extrapolation), sonst „∫ … dx ≈ 33,7015564“. Das doppelte „= ≈“ entfällt ebenfalls. | `K1_kein_falscher_bruch` (dazu 100, 15/4, 3/2, −1 weiter als Bruch) |
| K1: `Calc.Plot("sin(x)", 0, 10π, 10)` mit 10 falschen Lücken | Maßstab war nur der Randwert (≈ 10⁻¹⁶ auf Nullstellen) | Ohne Vorzeichenwechsel: keine Suche, wenn die Mitte nahe der Geraden liegt. Sonst wird das Betragsmaximum gesucht (Fünf-Punkte-Schritt, auch zum Rand hin). Pol nur, wenn \|f\| über das 10⁶-Fache des größten Startwerts wächst. Neu erkannt wird auch 1/(x − 1)² mit dem Pol dicht neben einer Stützstelle. | `K1_grobe_abtastung` (sin n = 10, x⁹ − 50x grob ohne Lücke; 1/(x − 1), 1/(x − 1)², tan mit Lücke) |
| K6: `fill="u\72l(http://e/x#a)"` blieb stehen | Escape-Prüfung nur im CSS | Jedes Attribut außer `style` mit Backslash fällt weg; `style` war schon gesperrt. | `K1_escape_in_attributen` (fill, stroke, mask, filter, clip-path, marker-end) |
| K3: (x + 1)^6000 Vorabzählung 1,33 s | Hash-Menge für eine Variable | Eine Variable: Ist die Spanne n·(max − min) + 1 ≤ 5000, wird nicht gezählt. Bei zwei Exponenten genau n + 1. Sonst ein Bitfeld (Summenmenge per Verschieben/Oder). Bei sehr dünner Besetzung mit riesiger Spanne bleibt der allgemeine Weg. Jetzt 1,3 ms. | `K1_eine_variable_schnell` (auch (x¹⁰⁰ + 1)^60 = 61 Glieder) |

Nur genannt, nicht geändert:
- **K2:** „zwei minus fünf“ gilt bei der Lösung −3 als verraten. Das ist bewusst so, aus Vorsicht.
- **K5:** Verhaltensänderung: Die Antwort „drei“ (Zahlwort ohne Minus) wird bei Zahl-Aufgaben jetzt als Zahl angenommen; vorher hieß es „Hier ist eine Zahl gefragt.“.
- **K4:** Der Definitionsbereich wird nicht zusammengefasst, z. B. stehen zwei Bedingungen mit „und“ nebeneinander. Das bleibt offen.
- **K7:** SVG mit DOCTYPE wurde schon vorher abgelehnt (`DtdProcessing.Prohibit`); keine Änderung.

Gezielte Läufe nach der Korrektur:
- Core, gleicher Filter wie oben: 420 Tests, davon 419 bestanden und 1 übersprungen (`T0782_Belege`). `T0798LernenRestTests` 45/45, `HelferTests` 25.
- App: `T0781Wissen_Ui` 19 (2 übersprungen), `T0782Lernen_Ui` 9 (1 übersprungen), `T0782Gegenpruefung_Ui` 6/6, `T0779QuizKurse_Ui` 11 (1 übersprungen), `T0796_NurLokal_Ui` 3/3 – alle ohne Fehler. Build `Trendo.sln` Release 0 Fehler.
- Datenschutz-Grep ohne Treffer.

Geänderte Dateien:
- `src/Trendo.Core/Wissen/MatheGleichung.cs`
- `src/Trendo.Core/Utilities.cs`
- `src/Trendo.Core/Wissen/Algebra.cs`
- `src/Trendo.Core/Wissen/SvgSauber.cs`
- `tests/Trendo.Core.Tests/T0798LernenRestTests.cs`
- neu: `reports/T-0798/rot-korrektur1.txt`
