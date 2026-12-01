# Bericht T-0803: Mathe-Rest aus 0.9.122

Zweig `claude/T-0803-mathe-rest`, Basis main `f3f1937fa` (0.9.122). Version, `installer/neuerungen/` und `requirements.yaml` unverändert. Kein Claude-Echtlauf, kein Server, kein Werkzeugordner.

## Befunde (Zitate aus `tasks/T-0801-mathe-alt-rest.bericht.md`) und Änderungen

### 1. Ausmultiplizieren über 5000 Gliedern
- **Befund** (Offene Punkte): „Über 5000 Glieder gibt „Ausmultiplizieren“ weiter den Term unverändert zurück, ohne Hinweis „zu groß“.“ Gemessen auf main: `(x+y+z+w+v+1)^12` (6188 Glieder) → Ergebnis gleich der Eingabe, Probe grün; `Vereinfachen (x+y+z+1)^30` sagte „Der Term lässt sich nicht weiter vereinfachen.“ Dasselbe still bei einer Klammer hoch über 64 (`(x+1)^100`).
- **Änderung**:
  - `Polynom.Aus` merkt sich den Grund des Abbruchs; neu `Polynom.Grund(Term)`.
  - **Ausmultiplizieren** meldet jetzt wie die anderen Grenzen des Helfers (`ArgumentException`, in der App als Meldung): „Ausmultipliziert hätte der Term mehr als 5000 Glieder – so viele zeigt der Mathe-Helfer nicht. Was tun: eine kleinere Hochzahl wählen, den Term in Teilen ausmultiplizieren (z. B. erst eine Klammer) oder mit „Rechnen“ Zahlen einsetzen.“ Für eine Klammer hoch über 64 gibt es eine eigene Meldung mit demselben „Was tun“.
  - **Vereinfachen** bleibt beim Term, der Lösungsweg nennt den Grund als „Hinweis: …“.
  - Große Hochzahlen ohne Klammer (`(((x^10000)^64)^64)^64` → `x^2621440000`) rechnen weiter wie bisher.
- Angepasst: `T0798LernenRestTests.Zu_gross_sofort` erwartet jetzt die Meldung (mit „5000 Glieder“ und „Was tun“) statt eines unveränderten Ergebnisses. Die Zeitgrenze 300 ms bleibt.

### 2. Probe bei Hochzahlen über 4096
- **Befund** (Offene Punkte, Korrekturrunde 1): „Die Probe bleibt rot bei Ergebnissen mit Hochzahl über 4096 … Sie fällt dann auf Gleitkomma zurück“.
- Gemessen auf main: Die Probe war je nach Fall
  - scheinbar grün mit Gleitkomma „0 und 0“ (0,7^8192 = 0; z. B. `x^8192y^8192 + x^4096y^12288`, `x^2621440000`),
  - oder rot „✗ Die Probe ließ sich an keiner Stelle ausrechnen“.
- **Änderung** (`ProbeGleichwertig`, `Polynom.AusMonomen`):
  - **Exakt** bis Hochzahl 100 000 je Potenz (vorher 4096). Das ist die eigene Grenze von `Bruch.Hoch`, dazu 200 000 Binärstellen je Zahl. Entschieden wird nur, wenn beide Seiten an allen drei Stellen exakt ausrechenbar sind; vorher hätte ein nicht ausrechenbares „nachher“ als „nicht gleichwertig“ gegolten.
  - Lange exakte Zahlen werden in der Probe gekürzt gezeigt („… (4915 weitere Zeichen)“).
  - **Darüber ehrlich gelb:** Ist die wirksame Hochzahl (über Klammern multipliziert) größer als 1000 und reicht nur Gleitkomma, heißt es „⚠ Nicht sicher geprüft: Hochzahlen bis … – exakt rechnet die Probe nur bis zu einer Hochzahl von 100.000 je Potenz (und Zahlen bis 200.000 Binärstellen), mit Gleitkomma werden die Werte 0 oder unendlich.“
- Angepasst: `T0801MatheAltRestTests.Kr1_grosse_hochzahlen_wie_main` erwartet bei `x^2621440000` und `(x^10000+1)^20 − …` jetzt „unsicher“ statt „grün“. Die Ergebnisse sind unverändert wie auf main; die Gleitkomma-Probe war dort nur scheinbar grün.

### 3. `Polynom.Koeffizienten` bei riesigem Grad
- **Befund**: In T-0801 lief die Grenzprüfung erst nach der dichten Liste. Gemessen auf main: Gleichung `(((x^64)^64)^64)^64 − x = 2` (Grad 16 777 216) belegte **512 MB** und brauchte 245 ms, nur um dann „bis Grad 64“ zu melden. Bei Grad 1 048 576 waren es 32 MB.
- **Änderung**:
  - `GleichungPolynom` prüft den Grad zuerst aus den Gliedern (ohne Liste), für Zähler und Nenner; Meldung wie bisher.
  - `Koeffizienten` liefert über Grad 10 000 (`DichtMaxGrad`) null statt einer Riesenliste. Alle Aufrufer brauchen kleine Grade und haben für null schon einen anderen Weg (linear/quadratisch erkennen, Faktorisieren).
- **Messung** (`GC.GetAllocatedBytesForCurrentThread`): **512,0 MB → 0,0 MB**, 245 ms → 3 ms.

### 4. Winzige Sprünge im Graphen – geprüft, Grenze bleibt
- **Befund** (T-0801, Punkt 3): „Ein Sprung neben steiler Änderung (unter 1/1000 der Änderung je Abtastschritt) … bleibt verbunden“.
- **Prüfung**: Lokale Verfeinerung per Halbieren muss je Schritt entscheiden, in welcher Hälfte der Sprung liegt.
  - Ist der Sprung kleiner als der Krümmungsanteil der Kurve und hat er das entgegengesetzte Vorzeichen, wählt jede einfache Kennzahl die falsche Hälfte. Beispiele: Schwankung je Hälfte, Abweichung von der Sehne, zweite Differenz. Dann ist der Sprung verloren.
  - Eine Suche in beiden Hälften wächst exponentiell.
  - Über die Messpunkte selbst ist ein Sprung J nur von der normalen Änderung der höheren Differenzen zu trennen, wenn J ≫ h⁴·|f''''| ist. Bei sin(x) mit n = 600 auf −10 … 10 (h = 1/30) ist h⁴ ≈ 1,2·10⁻⁶, also größer als ein Sprung von 10⁻⁷.
  - Jedes Intervall bis zur Rauschgrenze zu verfeinern, kostete etwa das 2,5-Fache und bliebe bei der Hälftenwahl unsicher.
- **Ergebnis**: keine sichere Erkennung ohne Gefahr falscher Lücken. Die Grenze bleibt und ist als Test dokumentiert (`Sprung_grenze_dokumentiert`): x + floor(x)/10⁷ bleibt verbunden; x + floor(x)/10³ und floor(x)/10⁷ werden getrennt; atan(10⁹x) bleibt verbunden.

## Rot-Grün (`reports/T-0803/rot-gruen.txt`)
- Rot gegen main `f3f1937fa`: **9 von 12 Fällen rot** (P1 ×4, P2 ×3, P3). Grün waren die zwei Schutzfälle (P1) und der Grenz-Test (P4, dokumentiert, nicht rot-fähig).
- Grün auf dem Zweig 12/12.

## Gezielte Läufe
- Build `Trendo.sln` Release: 0 Fehler.
- Core: T0803, T0801, T0798, T0799, T0781, MatheKern, Kurs, T0779, Helfer, **T0777** (stille Tests): **313/313** grün.
- App: `T0781Wissen_Ui` + `T0801AltRest_Ui`: 25 Tests, 0 Fehler, 2 übersprungen (Echtläufe mit Schalter).
- Kein Volltest.
- Zeitgrenzen: Die neuen Tests haben keine eigenen Zeitgrenzen. Der Speichertest misst Bytes, nicht Zeit, und ist damit lastfest.

## Abnahmekriterien
1.–3., 5.: nicht Teil des Pakets, **NICHT GETESTET**.
4. KI: **NICHT GETESTET** (kein Echtlauf).
6. **NICHT GETESTET** (Kern-Änderungen; die Meldung erscheint in der App über den vorhandenen Fehlerweg, siehe `T0781Wissen_Ui` „zu groß“).

## Nicht geprüft / offene Punkte
- Winzige Sprünge neben steiler Änderung bleiben verbunden (Punkt 4, begründet).
- Probe exakt nur bis Hochzahl 100 000 je Potenz; darüber gelb „nicht sicher geprüft“.
- „Vereinfachen“ eines zu großen Terms bleibt bei der Eingabe (mit Hinweis), nur „Ausmultiplizieren“ meldet als Fehler.

## Vorschlag für `neuerungen/0.9.123.md`
- Mathe-Helfer: Wird ein Term beim Ausmultiplizieren zu groß (über 5000 Glieder oder eine Klammer hoch über 64), sagt Trendo jetzt, warum, und was du tun kannst.
- Proben bei großen Hochzahlen (bis 100 000) rechnen exakt; darüber steht ehrlich „nicht sicher geprüft“ statt eines scheinbar bestandenen Gleitkomma-Vergleichs.
- Gleichungen mit sehr hohem Grad belegen keinen riesigen Speicher mehr (512 MB → 0 MB) und melden die Grenze sofort.

## Berührte Dateien
- `src/Trendo.Core/Wissen/Algebra.cs` (`Grund`, `DichtMaxGrad`, `ProbeMaxExp` 100 000)
- `src/Trendo.Core/Wissen/MatheKern.cs` (`Vereinfachen`, `ProbeGleichwertig`, `HochzahlMax`, `Kurz`)
- `src/Trendo.Core/Wissen/MatheGleichung.cs` (`GleichungPolynom`: Grad vorab)
- Tests: neu `tests/Trendo.Core.Tests/T0803MatheRestTests.cs`; angepasst `T0798LernenRestTests.cs` (`Zu_gross_sofort`), `T0801MatheAltRestTests.cs` (`Kr1_grosse_hochzahlen_wie_main`)
- `reports/T-0803/rot-gruen.txt`, `tasks/T-0803-mathe-rest.md`, dieser Bericht

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS
- Verwendete Sprachen: C# (.NET 10)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: kleine Korrekturen im bestehenden C#-Mathe-Kern; Rust brächte keinen Vorteil.
- Durchgeführte Tests: siehe oben.
- Gemessene Verbesserungen: Speicher bei Grad 16,8 Mio. von 512 MB auf 0 MB, Zeit von 245 ms auf 3 ms.
- Offene Probleme: siehe oben.

## Korrekturrunde 1 (Gegenprüfung von 33710d3f9)

Neuer Commit auf demselben Zweig, kein force. Rot-Lauf gegen `33710d3f9`: `reports/T-0803/rot-korrektur1.txt`. **Alle 6 neuen Fälle waren rot**: viermal Abbruch „über 3 s“, einmal die Ausnahme bei „Automatisch“, einmal Probe gelb statt grün.

| Fund | Ursache | Änderung | Test (`T0803MatheRestTests`) |
|---|---|---|---|
| M1: Die exakte Probe kostete das Ergebnis. `((x^64)^24+(y^64)^24+1)^20` (main 16 ms) und drei weitere Fälle brachen nach 3 s ab | Die Probe läuft im 3-s-Budget des Kerns mit. Bis Hochzahl 100 000 wurde exakt eingesetzt: 231 Glieder mit Zahlen bis 64 000 Bit, Bruch-Addition mit ggT. `Kurz` wandelte zuerst die ganze Riesenzahl in Dezimalziffern um. | Vor dem exakten Einsetzen wird der Aufwand aus den Bitlängen geschätzt (`Aufwand`, Summe von Bitlänge² je Rechenschritt, Grenze 3·10⁹). Ist er zu groß, wird nicht exakt verglichen; die Probe wird gelb „nicht sicher geprüft … und nur, solange der Vergleich schnell geht“. Das Ergebnis bleibt. `Kurz` nennt die Ziffernzahl aus der Bitlänge, ohne Umwandlung. | `Kr_probe_kostet_nie_das_ergebnis` (4 Fälle: Ergebnis wie main, 32–220 ms, Probe grün oder gelb, großzügig unter 2 s) |
| K1: „Automatisch“ warf bei `(x+y+z+1)^30` die 5000-Glieder-Ausnahme | „Automatisch“ wählt intern Ausmultiplizieren | Fehler nur beim ausdrücklichen Befehl „Ausmultiplizieren“. „Automatisch“ lässt den Term stehen und gibt im Lösungsweg einen Hinweis mit „Was tun“, ebenso bei `(x+1)^100`. | `Kr_automatisch_ohne_fehler` |
| K2: `x^1500·x^2` → `x^1502` gelb (main grün) | „vorher“ war wegen x^1500 kein Polynom, die Probe lief mit Gleitkomma und wurde ab Hochzahl 1000 gelb | `Polynom.AusMonomen` auch für „vorher“: Die Probe ist wieder exakt und grün. | `Kr_einfaches_bleibt_gruen` |

**Läufe:**
- Build: 0 Fehler.
- Core (T0803, T0801, T0798, T0799, T0781, MatheKern, Kurs, T0779, Helfer, T0777): **319/319** grün.
- App `T0781Wissen_Ui` + `T0801AltRest_Ui`: 25 Tests, 0 Fehler, 2 übersprungen.
- Datenschutz-Grep ohne Treffer.

**Offen:** Die Aufwandsgrenze ist eine Schätzung. Liegt eine Probe knapp darunter, kann sie einige 100 ms dauern; gemessen höchstens etwa 220 ms für den ganzen Rechenweg.

Geänderte Dateien: `src/Trendo.Core/Wissen/MatheKern.cs`, `tests/Trendo.Core.Tests/T0803MatheRestTests.cs`, neu `reports/T-0803/rot-korrektur1.txt`.
