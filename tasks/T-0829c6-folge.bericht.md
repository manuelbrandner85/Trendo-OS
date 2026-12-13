# T-0829c6, zweiter Teil: Runden, CSV, lange Nummern, Proben, Gradzeichen

Zweig `claude/T-0829c5-fix`, Teil 1 (`claude/T-0829c6-tan`) ist enthalten.

## Was sich ändert

1. **Runden bei Geld.** RUNDEN, AUFRUNDEN, ABRUNDEN, KÜRZEN und VRUNDEN rechnen mit der Dezimalzahl, wie sie dasteht: `=RUNDEN(42,5*0,19;2)` ergibt 8,08, `=RUNDEN(1,005;2)` ergibt 1,01. Die Formate Zahl, Ganzzahl, Euro und Prozent zeigen dasselbe. Im übrigen Code rundete `Math.Round(x, 2)` halbe Cent zur geraden Ziffer (1,50 € × 19 % = 0,28 € statt 0,29 €). Kasse, Finanzen, E-Rechnung, Rechnungen, Spesen, Verträge, Haushaltsbuch, Mahnwesen und die Preisrechner nutzen jetzt `Geld.Runden`. Unverändert blieben Stellen ohne Fehler: Netto aus Brutto trifft nie genau einen halben Cent, Schätzwerte sind keine Beträge.
2. **CSV.** Das Trennzeichen wird an bis zu 200 Zeilen bestimmt. Ein Komma in „19,99“ oder „Müller, Hans“ trennt nicht mehr. Text in Anführungszeichen zählt nicht mit, eine erste Zeile `sep=;` wird beachtet.
3. **Lange Nummern.** Ganze Zahlen bis 15 Stellen stehen mit allen Ziffern in der Zelle. Ausfüllen, CSV und `&""` behalten alle Stellen, beim Ausfüllen und im CSV auch über 15.
4. **Proben.** `e^1000/e^1000` und `ln(e^1000)` werden bestätigt. Lässt sich wegen zu großer Zwischenwerte nichts nachrechnen, ist der Hinweis gelb. `0^0` bekommt einen kurzen Hinweis.
5. **Zeitgrenzen-Tests** c3 und c4 messen die Rechenzeit des Arbeitsfadens (Windows `GetThreadTimes`, Linux `clock_gettime`). Die Grenzen sind gleich geblieben, dazu kommen 20 s Wanduhr gegen Hängen. Das Produkt ist davon nicht berührt.
6. **Gradzeichen.** `°` heißt im Mathe-Helfer genau π/180: tan(45°) = 1, sin(30°) = 1/2, 2·sin(45°)+1 = √2 + 1, tan(90°) ist nicht definiert. Die Schulwerte (30°, 45°, 60° …) erscheinen damit auch bei Eingaben mit π genau. „20 °C“ nennt das Programm Naturwissenschaft.
7. **Ableiten und Integrieren** von tan(π/2)·x meldet „nicht definiert“ statt einer roten Probe.

## Grenzen

- `&""` zeigt höchstens 15 gültige Stellen. Getippte Nummern mit mehr Stellen gehören als Text in die Zelle.
- Eine CSV-Datei mit genau einer Zeile wie `1,2` wird als eine Zahl gelesen. Wer dort zwei Spalten meint, setzt `sep=,` davor.
- Zwei Textspalten mit „Komma und Leerzeichen“ ohne Zahlen (`Eva, Ulm`) sind von „Müller, Hans“ nicht zu unterscheiden und bleiben eine Spalte.
- Winkelminuten und -sekunden (′ ″) liest der Mathe-Helfer nicht.

## Sicherheit und Nebenbefund

- Die Muster zur Trennzeichen-Erkennung liefen bei Zeilen mit sehr vielen Leerzeichen quadratisch. Sie arbeiten jetzt ohne Rückverfolgung und sehen höchstens die letzten 4096 Zeichen einer Zeile an. 20 Zeilen zu je 1 Mio. Zeichen: vorher nach 20 s keine Antwort, jetzt unter 1 s Rechenzeit, Inhalt unverändert.
- Der Wächter T-0771 war auf main rot (`Dispatcher.UIThread.Post` in `FunctionPlotView.cs`). Beide Stellen nutzen jetzt `UiThread.Post`.

## Tests

- Neue Tests auf dem alten Stand: 39 von 92 rot (Punkte 1 bis 4), 26 rot bei Punkt 6 und 7. Jetzt alle grün.
- Core nach dem Zusammenführen mit main 0.9.151: 1603 grün, 1 rot (T-0771, danach behoben), 8 übersprungen. Danach Tabelle, CSV, Office und die T-0829c5/c6-Tests erneut: 425 grün, 0 rot.
- Oberfläche vor dem Zusammenführen: 636 grün, mit echtem Zeichnen 223 grün. Danach gezielt: 272 grün.
- `tools/Trendo.Render` baut mit 0 Fehlern. Kein Volltest.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Tabelle, Geldbereiche und Mathe-Helfer. Sprache: C#. Rust eingesetzt: NEIN.
- Grund der Sprachwahl: Korrekturen in vorhandenem C#-Code, ein Sprachwechsel brächte nichts.
- Offene Probleme: siehe Grenzen.
