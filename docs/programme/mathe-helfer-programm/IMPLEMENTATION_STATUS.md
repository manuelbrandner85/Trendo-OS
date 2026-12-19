# Mathe-Helfer – Umsetzungsstand

Studio: Mathe-Helfer (STUDIO-MATH-01) · Bereich: Wissen & Lernen · Seite: `mathe-helfer-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| MH-01 | Gleichungen (linear, quadratisch, Wurzel, Exponent) mit Lösungsweg und exakter Probe | Implementiert | `MatheKernTests` |
| MH-02 | Betrags-, Log- und Winkelgleichungen mit allen Lösungen, Definitionsmenge | Implementiert | `T0781GegenprobeTests` |
| MH-03 | Gleichungssysteme 2×2 und 3×3 (Gauß mit Brüchen) | Implementiert | `MatheKernTests` |
| MH-04 | Terme vereinfachen, ausmultiplizieren, faktorisieren | Implementiert | `MatheKernTests, T0803MatheRestTests` |
| MH-05 | Bruchrechnen mit Hauptnenner, Kürzen, Kehrwert | Implementiert | `MatheKernTests` |
| MH-06 | Ableiten mit Potenz-, Produkt-, Quotienten-, Kettenregel | Implementiert | `MatheKernTests` |
| MH-07 | Integrieren unbestimmt, bestimmt, uneigentlich; Unlösbares ehrlich abgelehnt | Implementiert | `MatheKernTests, T0781Runde3Tests, T0798LernenRestTests` |
| MH-08 | Aufgabenart automatisch erkennen, deutsche Schreibweise | Implementiert | `MatheKernTests` |
| MH-09 | Funktionsgraph zur Aufgabe, Pole getrennt | Implementiert | `T0781Wissen_Ui, T0798LernenRestTests, T0829c2_Ui, T0829c2Rechner_Ui` |
| MH-10 | Aufgabenblatt aus Datei, Unverständliches übergangen | Implementiert | `T0781Wissen_Ui` |
| MH-11 | Lösungswege als PDF, LaTeX, Markdown | Implementiert | `T0781Wissen_Ui` |
| MH-12 | Textaufgabe per KI in eine Rechnung übersetzen, Ergebnis vom Kern | Implementiert | `T0781Wissen_Ui` |
| MH-13 | Aufgabe aus einem Foto einlesen (auch Handschrift, Kamera) | In Arbeit | `T0829cMathe_Ui, T0829cMatheNaturTests` |
| MH-14 | Erklärung und Hinweis je Schritt, Erklär-Animationen | In Arbeit | `T0829cMathe_Ui, T0829cMatheNaturTests` |
| MH-15 | Matrizen (Summe, Produkt, Determinante, Inverse, Gleichungssystem), Vektoren, Statistik | Implementiert | `T0829cMatheNaturTests, T0829cMathe_Ui` |
| MH-16 | Algebra-Liste: Funktionen, Punkte, Werte, Schieberegler, Figuren; ein- und ausblenden, Farbe, ändern, löschen | Implementiert | `T0829cMathe_Ui` |
| MH-17 | Zeichenfläche: Ziehen, Zoom zum Mauszeiger, Achsen, Tastatur, Ausschnitt bleibt gespeichert | Implementiert | `T0829cMathe_Ui` |
| MH-18 | Nullstellen, Extrema, Schnittpunkte, Polstellen, Sprungstellen, Definitionslücken im sichtbaren Bereich ablesen | Implementiert | `T0829cMatheNaturTests, T0829c2Tests, T0829cMathe_Ui, T0829c2_Ui` |
| MH-19 | Punkte mit Maus und Pfeiltasten ziehen, auch auf einer Kurve; Abhängiges folgt | Implementiert | `T0829cMathe_Ui` |
| MH-20 | Strecke, Gerade, Kreis, Vieleck mit Länge, Fläche, Umfang | Implementiert | `T0829cMatheNaturTests` |
| MH-21 | Grafik als PNG, Objekte im Export | Implementiert | `T0829cMathe_Ui` |
| MH-22 | Konstruieren per Werkzeugleiste (Lot, Parallele, Winkel), Ortslinien, 3D, Tabelle | Geplant | `–` |

0 von 22 Funktionen getestet.
