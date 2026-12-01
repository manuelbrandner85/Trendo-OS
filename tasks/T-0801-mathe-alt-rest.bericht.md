# Bericht T-0801: Mathe-/Kurs-Rest und ältere Restpunkte

Zweig `claude/T-0801-mathe-alt-rest`, Basis main `526981c89` (0.9.121). Version, `installer/neuerungen/` und `requirements.yaml` unverändert. Kein Claude-Echtlauf, kein Server, LibreOffice nie gestartet; `%LOCALAPPDATA%\TrendoWerkzeuge` nur gelesen (Wörterbuch-Dateien kopiert in den Testordner).

## Befunde (Zitate) und Änderungen

### 1. Bruch beim uneigentlichen Integral (Teil C)
- **Befund** `tasks/T-0798-lernen-rest.bericht.md` Z. 149 (M2): „Ohne exakte Herleitung nur ein kleiner Nenner ≤ 100 auf 10⁻⁹ genau …, sonst „∫ … dx ≈ 33,7015564““. Gemessen am alten Stand: Grenzwerte wurden nur über ganz F extrapoliert. Bei mehreren Gliedern mit verschiedener Konvergenz lag der Wert daneben oder war „unsicher“:
  - ∫₀¹ x^(−0,9) + x^(−0,85) + ln x dx → „≈ 15,63163842“ (richtig 47/3 ≈ 15,6667, also nicht nur kein Bruch, sondern falscher Wert),
  - ∫₀¹ x^(−0,99) + ln x dx → „existiert vermutlich nicht (unsicher)“ (richtig 99).
- **Änderung** (`MatheGleichung.cs`): Ist F eine Summe, wird der Grenzwert **gliedweise** gebildet (`Gliedweise`, `GrenzwertEinzeln`). Je Glied:
  - exakt, wenn das Glied an der Stelle exakt auswertbar ist (z. B. 10·x^(1/10) → 0); passt der extrapolierte Wert nicht dazu, gilt der alte Weg über ganz F;
  - sonst Bruch mit Nenner ≤ 100 nur, wenn er innerhalb des **zehnfachen geschätzten Extrapolationsfehlers** liegt (Fehler = Abstand der letzten zwei Aitken-Schätzungen; je Glied nur eine Geschwindigkeit, daher gut geschätzt). Sonst Zahlenwert, Ergebnis bleibt „≈ …“.
  - Divergiert oder schwankt ein Glied: alter Weg über ganz F.
  - Der alte Rückfall (Nenner ≤ 100 auf 10⁻⁹) bleibt unverändert.
- Irrationale Werte bleiben „≈“: (3 − 3x)^(−0,99) (T-0798 K1), ln x von 0 bis 2, (x − 1)^(−1/3) + ln x.

### 2. Potenzen nahe 5000 Gliedern (Teil C)
- **Befund**: T-0798 P2/K3 hatte die Vorabzählung beschleunigt, das Ausrechnen selbst lief weiter über Quadrieren mit Brüchen. Gemessen (alter Stand): `Polynom.Aus` für (x+y+z+1)^28 (4495 Glieder) 158 ms, (x/2+y/3+1)^64 253 ms, (x+y+z+1)^14·(x+y+z+2)^14 160 ms.
- **Ursachen** im Algorithmus:
  1. `Polynom.Hoch` quadrierte (b², b⁴, b⁸, b¹⁶) und multiplizierte dann große mit großen Zwischenpotenzen: bei (x+y+z+1)^28 rund 440 000 Produkte, je mit neuem Exponenten-Wörterbuch, Schlüssel-Text und ggT.
  2. Das Rück-Einlesen des Ergebnisses für die Probe „gleichwertig“ lief je Glied über Polynom-Multiplikationen (rund 140 ms bei 4495 Gliedern).
  3. Ein einzelnes x^128 im Ergebnis warf „Exponent zu groß“ – die Probe fiel auf Gleitkomma zurück.
- **Änderung** (`Algebra.cs`):
  - `HochSchrittweise`: r ← r·b, n-mal, mit gemeinsamem Nenner vorab und ganzen Zahlen, Exponenten als Zahlenfeld; erst am Ende je Glied ein Bruch (rund 126 000 Produkte statt 440 000).
  - `MalGanz`: dasselbe für große Produkte (ab 256 Paaren).
  - `Monom`: ein Glied c·x^a·y^b direkt als Monom.
  - Grenze 5000 Glieder und Zeitprüfung (alle 1024 Paare) unverändert; Auslöschung ganzer Glieder wird wie bisher abgezogen.
- **Nebenfund behoben**: (x − y)^64·(x + y)^64 zeigte „47855699958816x^100y^28 − …“ zuerst (Sortierschlüssel „99 − Hochzahl“ wurde ab 100 negativ) und Probe rot; ebenso Probe rot bei (x² + xy + y² + x + y + 1)^40. Jetzt `x^128 − 64x^126y² …`, Probe grün.

### 3. Kleine Sprünge im Graphen (Teil C)
- **Befund** `tasks/T-0799-office-ui-rest.bericht.md` (Offene Punkte): „Der Graph unterbricht Sprünge erst, wenn sie größer als 10⁻⁶ des Werts sind. Winzige Sprünge bleiben verbunden.“ Alter Stand: floor(x)/10⁷ und sign(x)·10⁻⁹ ohne jede Lücke.
- **Änderung** (`Calc.Plot`, `Utilities.cs`):
  - Schwelle `SprungMin` = 10⁻¹² des Werts (mindestens 10⁻¹² absolut) statt 10⁻⁶.
  - Neue Gegenprobe `SeitenStabil` an der gefundenen Stelle: Die Lücke f(m + δ) − f(m − δ) muss gleich groß bleiben, wenn δ hundertfach kleiner wird, und mehr als das Vierfache der Änderung auf beiden Seiten betragen. Steile stetige Kurven (Lücke schrumpft mit δ) und Rechenrauschen fallen so heraus.
  - Trifft die Halbierung genau f = 0 (sign(x)·10⁻⁹ bei 0), wird jetzt auf Sprung geprüft statt sofort „verbunden“.
- **Grenze (ehrlich, dokumentiert)**: Ein Sprung wird nur getrennt, wenn er mindestens 1/1000 der Änderung zwischen zwei Abtaststellen ausmacht (wie bisher). x + floor(x)/10⁷ bleibt bei n = 600 verbunden (Sprung 10⁻⁷ neben einer Änderung von 1/30 je Schritt). Sprünge unter 10⁻¹² (z. B. sign(x)·10⁻¹⁵) bleiben verbunden, weil sie vom Rechenrauschen nicht sicher zu unterscheiden sind.

### 4. `SvgSauber` und Backslash (Teil C, Kurs-Export)
- **Befund** `tasks/T-0798-lernen-rest.bericht.md` Z. 151 (K6): „Jedes Attribut außer `style` mit Backslash fällt weg.“ Damit verschwanden auch harmlose Werte wie `font-family="Font\ Name"` und `id="titel\1"`.
- **Änderung**: `id`, `class` und `font-family` dürfen einen Backslash enthalten (sie tragen keinen Verweis). Für alle anderen Attribute bleibt die Sperre (fill, stroke, mask, filter, clip-path, marker …). Skript-Wörter und `url(…)` nach außen werden weiter für alle Attribute geprüft; CSS (`style`) bleibt bei jedem Backslash gesperrt. Alle bösen Fälle aus T-0798 laufen unverändert grün (`T0798LernenRestTests`, siehe unten).

### 5. Pfade über 1024 Zeichen (Teil D)
- **Befund**: in keinem Bericht wörtlich; gefunden im Code. `WindowsDiskResolver.FinalPath` (`DeviceEject.cs`) und die App-`FinalPath` (`MainWindow.ClaudeChat.cs`) lasen den Endpfad mit `new StringBuilder(1024)` und gaben bei längeren Pfaden den **unaufgelösten** Pfad zurück. Zusätzlich öffneten alle drei Stellen (auch `DataLocation`) den Ordner ohne `\\?\` – schon ab rund 260 Zeichen schlug das fehl (Rot-Lauf: auch der 400-Zeichen-Fall war rot). Folge: Eine Junction in einem langen Pfad wurde nicht erkannt. `ProtectedFolders.IsProtected` meldete eine Datei in einem geschützten Ordner über eine Junction als **nicht geschützt** (Kinderprofil-Schutz), `DataLocation.FinalPath` gab „nicht auflösbar“ (null).
- **Änderung**: neu `src/Trendo.Core/LangerPfad.cs`. Es setzt `\\?\` bzw. `\\?\UNC\` nur vor einen schon vollständigen Pfad ab 248 Zeichen und nutzt einen Puffer in der Größe, die Windows nennt. Die drei Stellen nutzen es. Bei Fehlern gilt das bisherige Verhalten (kein Absturz).

### 6. Statische Pinsel (Teil D)
- **Befund** `tasks/T-0788-stammbaum.bericht.md` Z. 96: „Weitere statische, veränderliche Pinsel gibt es in anderen Steuerelement-Klassen (z. B. `KeyTimeline`, `DayTimeline`, `LevelCanvas`) – dort nicht geändert …“; Ursache siehe Z. 88 („veränderliche statische Pinsel … gehören danach dem fremden Thread“) und T-0688 Z. 28.
- **Änderung**: alle 53 statischen veränderlichen Pinsel und Stifte der App sind jetzt unveränderlich (`ImmutableSolidColorBrush`, `ImmutablePen`, `ImmutableDashStyle`). Betroffen: `ArtControls`, `ComicControls`, `DayTimeline`, `KeyTimeline`, `LevelCanvas`, `PlaytestCanvas`, `TextPageView`, `VectorEditor`, `MainWindow.PromptFiles` und die Startwerte von `Glass`/`GlassStrong`/`TileBg`/`Edge`/`EdgeLit`. Gleiche Farben, also bleibt der Dunkel-Gold-Look. Methoden, die bei jedem Aufruf einen neuen Pinsel liefern, bleiben unverändert.
- **Nicht geändert**: Die festen Farben der Zeichenflächen (z. B. Gold der Zeitleiste) folgen weiter nicht dem hellen Look; das ist Gestaltung, kein Thread-Fehler.

### 7. Rezepte-Restfund (Teil D)
- **Befund** `tasks/T-0787-rezepte-ernaehrung.bericht.md` Z. 65: „Bei 1600 px Breite ist die Kopfzeile der Programm-Hülle in „Einfach“ nach „Mehr Werkzeuge“ voll – „Professionell“ ragt rechts hinaus (gemessen x = 1473, Breite 176). Dasselbe bei `referate-programm` …“. Rot-Lauf: Rezepte „Professionell“ rechts bei 1544, Referate bei 1606, die Kopfzeile reicht bis 1428.
- **Änderung** (`MainWindow.ProgramShell.cs`, `ProgramHead`): In „Einfach“ mit geöffneten Werkzeugen stehen Stufenwahl und „Weniger Werkzeuge“ in einer eigenen Zeile rechts unter der Kopfzeile; „?“ bleibt oben. Sonst ist alles wie vorher. Bild angesehen (Render 1600 × 1000, Rezepte und Referate, nicht im Repo), Stufenwahl jetzt per echtem Zeigerklick erreichbar.
- Neu für das Bild: `TRENDO_TOOLS_OPEN=1` in `tools/Trendo.Render`.
- Andere Punkte aus T-0787 waren dort als bewusste Grenzen genannt („2,500 g“, weiße Bohnen → Kidneybohnen, Wortlisten im Code); sie bleiben unverändert.

### 8. LibreOffice aus dem Trendo-Werkzeugordner (Teil D)
- **Befund** `tasks/T-0244-ehrliche-texte.bericht.md` Z. 19 und T-0776 Z. 38: Trendo selbst findet `soffice.exe` über `DependencyManager.ResolvePath`/`Vollpaket.IncludedPath` schon im Werkzeugordner (erledigt seit T-0244/T-0776, belegt im neuen Test `LibreOffice_im_werkzeugordner`). **Noch offen war** „Text prüfen“ in „Schreiben“ (`MainWindow.Sys10.cs`): Es suchte nur `Speller.KnownPaths` (Programme\LibreOffice, Linux-Pfade). Auf diesem PC liegt dort nichts, also kam „Kein deutsches Wörterbuch gefunden – bitte LibreOffice installieren“, obwohl das Wörterbuch im LibreOffice des Werkzeugordners liegt.
- **Änderung**: `Speller.Woerterbuch(toolsRoot)` (`Sys10.cs`) sucht zuerst im Werkzeugordner (gleiche Orte wie Trendo Text), dann wie bisher; `.dic` und `.aff` müssen beide da sein. Die App nutzt es.

## Rot-Grün
`reports/T-0801/rot-vorher.txt`: Lauf gegen `526981c89`, nur mit den neuen Testdateien.
- **Kern: 11 von 28 rot.** P1 (2 Fälle), P2 (3 Zeitfälle und Hochzahl ≥ 100), P3 (kleine Sprünge), P4 (Backslash), P5 (400 und 1100 Zeichen, Schutz). Grün schon vorher waren die Schutzfälle: kein falscher Bruch, stetig verbunden, böse SVG, `Potenz_exakt`. Die zwei P8-Kernfälle kamen danach dazu (neue Schnittstelle); der Rot-Beleg für P8 ist der App-Test.
- **App: 5 von 6 rot**: P6 Reflexion (53 Pinsel genannt), P5 App-`FinalPath`, P8 „Text prüfen“, P7 Rezepte und Referate. `Pinsel_fremder_thread` war in der Klasse grün, weil die Klassen schon aufgebaut waren; **einzeln** rot („KeyTimeline.Gold: The calling thread cannot access …“).
- **Grün**: Kern `T0801*` 30/30, App `T0801AltRest_Ui` 6/6, `Pinsel_fremder_thread` einzeln grün.

## Messwerte (`reports/T-0801/messung.txt`, bester warmer Lauf von 5)

| Fall | Polynom vorher | Polynom nachher | ganzer Rechenweg vorher | nachher |
|---|---|---|---|---|
| (x+y+z+1)^28 (4495 Glieder) | 158 ms | 23 ms | 244 ms | 200 ms |
| (x+y+z+w+1)^16 (4845) | 82 ms | 9 ms | 166 ms | 101 ms |
| (2x+3y−5z+7)^28 (4495) | 170 ms | 15 ms | 254 ms | 96 ms |
| (x/2+y/3+1)^64 (2145) | 253 ms | 20 ms | 307 ms | 58 ms |
| (x+y+z+1)^14·(x+y+z+2)^14 | 160 ms | 32 ms | 240 ms | 89 ms |
| (x+y+z+1)^28 − (x+y+z)^28 | 157 ms | 12 ms | 425 ms | 120 ms |

Der Rest des Rechenwegs (Text, LaTeX, exakte Probe mit 4495 Gliedern) braucht weiter etwa 40–180 ms. Graph (Punkt 3): sin n = 5000: 49 → 59 ms; ln|x| n = 20 000: 67 → 106 ms; die App zeichnet mit n = 500/600 (7 ms).

## Gezielte Testläufe
- Build `Trendo.sln` Release: 0 Fehler.
- Kern gezielt (T0801, T0798, T0799, T0781, MatheKern, Helfer, Sys10, DataLocation, DeviceEject, ProtectedFolders, ChildWrite, T0754, T0779, T0764, Spelling, Letter): **371 Tests, 364 bestanden, 7 übersprungen** (Echtläufe mit Schalter), 0 Fehler.
- App gezielt (90 Klassenangaben: Zeichenflächen mit geänderten Pinseln – Animation, Tagesplaner, Comic, Künstlerstudio, Spiele, Text, Logos, Schaltung, Wohnung, Karten, Messwerte, Präsentation –, Kopfzeile/Stufen, Rezepte, Referate, Wissen, T0799, T0801): **197 Tests, 0 Fehler, 2 übersprungen**. Nach der Rücknahme der Pinsel-Methoden (siehe unten) neu gebaut: `T0801AltRest_Ui`, `ProgramHeadDesign_Ui`, `T0787Gegenpruefung_Ui` 15/15, `Sys10_Office_Ui` + `RechteKernFix1Ui` 8/8.
- Hinweis: Methoden, die je Aufruf einen neuen Pinsel bauen (`B(...)`, `Grad`, `Fill`), hatte das Umstellungsskript zuerst mit erfasst; das ist zurückgenommen (nur statische Felder geändert).
- Rohzahlen: `reports/T-0801/gruen.txt`.

## Abnahmekriterien
Paket aus Restpunkten, je Punkt ein Kern- oder Oberflächen-Beleg.
1. Aus leerer Vorlage echtes Ergebnis: **NICHT GETESTET** (nicht Teil dieses Pakets).
2. Fremddatei/Fremdprogramm: **TEILWEISE** – echtes LibreOffice-Wörterbuch aus dem Werkzeugordner (Kopie) in „Text prüfen“; LibreOffice selbst nicht gestartet.
3. Abbruch ≤ 30 s: **NICHT GETESTET** (unverändert).
4. Claude/KI: **NICHT GETESTET** (kein Echtlauf, Vorgabe).
5. Klick bis Datei: **TEILWEISE** – echte Klicks in Kopfzeile und „Text prüfen“; Datei nur beim langen Pfad (eigener Temp-Ordner).
6. Einfach/Profi: **VOLLWERTIG** für die Kopfzeile (Einfach mit „Mehr Werkzeuge“, Stufenwechsel per Zeigerklick).

## Nicht geprüft
- Kein Volltest (macht die Hauptsitzung).
- Wortgenaue Gegenprobe der Graph-Lücken in der App-Grafik (nur Kern `Calc.Plot` und vorhandene Grafik-Tests).
- `ProbeUneigentlich` meldet bei Summen mit langsam konvergierenden Gliedern (x^(−0,9), x^(−0,95), x^(−0,99)) weiter „Probe rot“ bei richtigem Wert (47/3, 99, 15, 22). Das war vorher auch schon so; die Gegenrechnung kennt nur eine einzelne Potenz.

## Offene Punkte
- Graph: Sprung neben steiler Änderung (unter 1/1000 der Änderung je Abtastschritt) und Sprünge unter 10⁻¹² bleiben verbunden (siehe 3).
- Über 5000 Glieder gibt „Ausmultiplizieren“ weiter den Term unverändert zurück, ohne Hinweis „zu groß“ (T-0798, unverändert).
- `id`/`class` mit Backslash werden behalten; ein `url(#a\b)` in fill bleibt gesperrt (Backslash in einem Verweis-Attribut).
- Statische Zeichenflächen-Farben folgen nicht dem hellen Look (Gestaltung).

## Berührte Dateien
- Kern: `src/Trendo.Core/Wissen/Algebra.cs`, `src/Trendo.Core/Wissen/MatheGleichung.cs`, `src/Trendo.Core/Utilities.cs`, `src/Trendo.Core/Wissen/SvgSauber.cs`, neu `src/Trendo.Core/LangerPfad.cs`, `src/Trendo.Core/DataLocation.cs`, `src/Trendo.Core/W3/DeviceEject.cs`, `src/Trendo.Core/Sys/Sys10.cs`
- App: `src/Trendo.App/MainWindow.ClaudeChat.cs` (nur `FinalPath`), `MainWindow.ProgramShell.cs` (`ProgramHead`), `MainWindow.Sys10.cs`, statische Pinsel in `ArtControls.cs`, `ComicControls.cs`, `DayTimeline.cs`, `KeyTimeline.cs`, `LevelCanvas.cs`, `PlaytestCanvas.cs`, `TextPageView.cs`, `VectorEditor.cs`, `MainWindow.PromptFiles.cs`, `MainWindow.Look.cs`, `MainWindow.axaml.cs`
- Werkzeug: `tools/Trendo.Render/Program.cs` (`TRENDO_TOOLS_OPEN`)
- Tests: neu `tests/Trendo.Core.Tests/T0801MatheAltRestTests.cs`, neu `tests/Trendo.App.Tests/T0801AltRestUiTests.cs`
- Belege: `reports/T-0801/rot-vorher.txt`, `reports/T-0801/messung.txt`, `reports/T-0801/gruen.txt`
- `tasks/T-0801-mathe-alt-rest.md`, dieser Bericht

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS
- Verwendete Sprachen: C# (.NET 10, Avalonia)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Die Ursachen lagen im Algorithmus (Quadrieren mit Brüchen, Einlesen je Glied). Der Kern ist nach der Behebung bei 9–32 ms. Rust brächte FFI und eine zweite Toolchain ohne messbaren Vorteil.
- Durchgeführte Tests: siehe oben.
- Gemessene Verbesserungen: `Polynom` Faktor 5–13 (z. B. 253 → 20 ms), ganzer Rechenweg bis Faktor 5.
- Offene Probleme: siehe oben.

## Korrekturrunde 1

Basis `cec87727c`, neuer Commit auf demselben Zweig, kein force. Rot-Lauf gegen `cec87727c`: `reports/T-0801/rot-korrektur1.txt`. Alle 8 neuen Fälle (5 Gleichungen, große Hochzahlen, Überlauf, Ordnung) waren rot; `Hochzahl_ueber_99` blieb grün. Die Datei enthält auch die Ergebnisse von main, Zweig und Korrektur nebeneinander.

| Fund | Ursache | Änderung | Test (`T0801MatheAltRestTests`) |
|---|---|---|---|
| M1: `Monom` umging die Gradgrenze 64. Gleichungen `x^65=2`, `x^100=1`, `2*x^70=4`, `x^10000=1`, `(x^10000)^64=1` wurden abgelehnt; `(((x^10000)^64)^64)^64` ergab `1/(x^1673527296)`; Probe rot bei `(x^10000+1)^20−…`; Ableitung von `(x^100+1)^3` ausmultipliziert | Der Kurzweg nahm Hochzahlen bis 10 000 an, der allgemeine Weg nur bis 64. Die Hochzahl-Summe lief ungeschützt in `int`. | `Monom` mit Obergrenze: im normalen Weg (`Polynom.Aus`) wie auf main 64. Für die Rücklese-Probe gibt es einen eigenen, begrenzten Weg `Polynom.AusMonomen` (nur Summen aus Monomen, Hochzahl ≤ 4096); ihn nutzt nur `ProbeGleichwertig`, wenn `Aus` null liefert. Ergebnisse jetzt wie main; `x^128` aus `(x−y)^64·(x+y)^64` hat weiter eine grüne Probe. | `Kr1_gleichung_wie_main` (5 Fälle, Ergebnistext von main), `Kr1_grosse_hochzahlen_wie_main` (`x^2621440000`, `0` mit grüner Probe, `300x^99(x^100 + 1)²`, `Polynom.Aus("x^100")` = null) |
| Überlauf (zusätzlich gesucht) | Hochzahlen werden in `operator *`, beim schrittweisen Potenzieren, bei der Vorabzählung und in `Monom` als `int` addiert. | Alle diese Summen sind jetzt `checked`; ein Überlauf gilt als „zu groß“ (`Aus` → null, dann rechnet der allgemeine Weg). Die Summe für die Ordnung läuft über `long`. **Auf main falsch:** `(((((x^64)^64)^64)^64)^64)^64` ergab `x⁰`, jetzt `x^68719476736`. | `Kr1_kein_ueberlauf` |
| K1: Sortierschlüssel `99_999 − Hochzahl` kippte ab 100 000 | Text-Schlüssel mit fester Stellenzahl | `Polynom.Reihenfolge`: Variable für Variable vergleichen (Name, dann größere Hochzahl zuerst; kürzeres Glied zuerst), ohne Text. Bis Hochzahl 99 gleich wie früher. | `Kr1_ordnung_grosse_hochzahl` (`x^196608y^110592` vor `x^110592y^196608`; main und Zweig umgekehrt) |
| K5: Kopfkommentar der Testdatei | – | berichtigt: Die P8-Fälle nutzen die neue Schnittstelle, ihr Rot-Beleg ist der App-Test. | – |

**Punkt 2 neu gemessen** (main und Korrekturstand nacheinander, bester von 5 warmen Läufen, `reports/T-0801/messung.txt` am Ende):

| Fall | Polynom main | Polynom KR1 | gesamt main | gesamt KR1 |
|---|---|---|---|---|
| (x+y+z+1)^28 | 161 ms | 20 ms | 243 ms | 132 ms |
| (x+y+z+w+1)^16 | 88 ms | 13 ms | 178 ms | 88 ms |
| (2x+3y−5z+7)^28 | 172 ms | 22 ms | 268 ms | 104 ms |
| (x/2+y/3+1)^64 | 250 ms | 19 ms | 302 ms | 76 ms |
| (x+y+z+1)^14·(x+y+z+2)^14 | 162 ms | 65 ms* | 246 ms | 121 ms |
| (x+y+z+1)^28 − (x+y+z)^28 | 161 ms | 13 ms | 434 ms | 126 ms |

\* In früheren Läufen 32–42 ms. Die Schwankung kommt von Fremdlast (T-0800 lief parallel); die Testgrenze 75 ms bleibt (bester von 3).

**Läufe:**
- Build `Trendo.sln` Release: 0 Fehler.
- Core (T0801, T0798, T0799, T0781, MatheKern, Kurs, T0779): **264/264** grün.
- App `T0801AltRest_Ui`: 6/6.
- Datenschutz-Grep ohne Treffer.

**Offen:** Die Probe bleibt rot bei Ergebnissen mit Hochzahl über 4096, z. B. `x^196608y^110592`. Sie fällt dann auf Gleitkomma zurück; auf main ist das genauso.

Geänderte Dateien: `src/Trendo.Core/Wissen/Algebra.cs`, `src/Trendo.Core/Wissen/MatheKern.cs` (`ProbeGleichwertig`), `tests/Trendo.Core.Tests/T0801MatheAltRestTests.cs`, neu `reports/T-0801/rot-korrektur1.txt`, ergänzt `reports/T-0801/messung.txt`.

## Korrekturrunde 2

Basis `a34cb1c5a`, neuer Commit auf demselben Zweig, kein force. Beleg: `reports/T-0801/rot-korrektur2.txt`. Last kam von 16 eigenen Rechenschleifen auf 16 logischen Kernen, danach per PID beendet.

| Fund | Vorher (unter Last) | Änderung | Nachher |
|---|---|---|---|
| M1 `Potenz_schnell`, feste Grenze 75 ms | in 3 von 3 Läufen je 2 Fälle rot (86–106 ms bzw. 145–167 ms) | relativ: Der alte allgemeine Weg (Quadrieren, Bruch-Produkte, Exponenten-Wörterbuch und Schlüssel-Text je Paar) ist im Test nachgebaut und wird im selben Lauf gemessen, je bester von 3. Verlangt: neu ≤ 0,5 × alt, dazu fest < 400 ms gegen grobe Rückschritte. Beide Ergebnisse müssen Glied für Glied gleich sein. | ohne Last Verhältnis 0,13–0,20; unter Last 5 Läufe, alle grün, Verhältnis 0,06–0,25 (neu 34–120 ms, alt 450–695 ms) |
| K1 `T0798 Filter_schnell`, < 3 ms aus einem Block | grün (0,20–0,30 ms), aber nur eine Messung | bester von 5 Blöcken à 50 Aufrufen, Grenze 3 ms bleibt | unter Last 0,22 ms je Aufruf, 5 von 5 grün |

Gezielte Läufe: Core T0801, T0798, T0799, T0781, MatheKern, Kurs: **259/259** grün. Datenschutz-Grep ohne Treffer. Geändert sind nur Tests: `tests/Trendo.Core.Tests/T0801MatheAltRestTests.cs`, `tests/Trendo.Core.Tests/T0798LernenRestTests.cs`; neu `reports/T-0801/rot-korrektur2.txt`.
