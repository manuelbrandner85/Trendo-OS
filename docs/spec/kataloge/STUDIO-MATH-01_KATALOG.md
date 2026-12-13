# STUDIO-MATH-01 – Mathe-Helfer: Funktionskatalog

Funktionen nach den Vorbildern Photomath und GeoGebra (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/mathe-photomath.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| MH-01 | Gleichungen (linear, quadratisch, Wurzel, Exponent) mit Lösungsweg und exakter Probe | Photomath Lösungsschritte | umgesetzt | 200 zufällige quadratische Gleichungen stimmen exakt | MatheKernTests |
| MH-02 | Betrags-, Log- und Winkelgleichungen mit allen Lösungen, Definitionsmenge | Photomath | umgesetzt | Betrag x−3 = 5, sin/cos mit k ∈ ℤ, x/x | T0781GegenprobeTests |
| MH-03 | Gleichungssysteme 2×2 und 3×3 (Gauß mit Brüchen) | Photomath | umgesetzt | Probe in jeder ursprünglichen Gleichung | MatheKernTests |
| MH-04 | Terme vereinfachen, ausmultiplizieren, faktorisieren | Photomath | umgesetzt | Probe durch Ausmultiplizieren; große Terme melden „Was tun“ | MatheKernTests, T0803MatheRestTests |
| MH-05 | Bruchrechnen mit Hauptnenner, Kürzen, Kehrwert | Photomath | umgesetzt | Gegenrechnung mit dem Taschenrechner | MatheKernTests |
| MH-06 | Ableiten mit Potenz-, Produkt-, Quotienten-, Kettenregel | Photomath | umgesetzt | Differenzenquotient | MatheKernTests |
| MH-07 | Integrieren unbestimmt, bestimmt, uneigentlich; Unlösbares ehrlich abgelehnt | Photomath | umgesetzt | Probe durch Ableiten, Simpson-Gegenrechnung | MatheKernTests, T0781Runde3Tests, T0798LernenRestTests |
| MH-08 | Aufgabenart automatisch erkennen, deutsche Schreibweise | Photomath | umgesetzt | passende Art erkannt; Anzeige und Einlesen gleich | MatheKernTests |
| MH-09 | Funktionsgraph zur Aufgabe, Pole getrennt | Photomath Graph | umgesetzt | Graph erscheint; an Pol- und Sprungstellen keine Verbindungslinie (sieben Funktionen, gefundene Stellen) | T0781Wissen_Ui, T0798LernenRestTests, T0829c2_Ui, T0829c2Rechner_Ui |
| MH-10 | Aufgabenblatt aus Datei, Unverständliches übergangen | – | umgesetzt | Fremddatei Zeile für Zeile gerechnet | T0781Wissen_Ui |
| MH-11 | Lösungswege als PDF, LaTeX, Markdown | – | umgesetzt | drei echte Dateien | T0781Wissen_Ui |
| MH-12 | Textaufgabe per KI in eine Rechnung übersetzen, Ergebnis vom Kern | Photomath Word Problems | umgesetzt | Vorschau, ein Rückgängig-Schritt; „x = 5“ der KI abgelehnt | T0781Wissen_Ui |
| MH-13 | Aufgabe aus einem Foto einlesen (auch Handschrift, Kamera) | Photomath Kamera | teilweise | gedruckter Text aus einer Bilddatei über die vorhandene lokale Texterkennung; jede Zeile wird vor dem Rechnen bestätigt. Es fehlen Handschrift, Kamera und gesetzte Formeln (Brüche, Wurzeln). Die Tests ersetzen die Erkennung, mit echtem Foto nicht geprüft | T0829cMathe_Ui, T0829cMatheNaturTests |
| MH-14 | Erklärung und Hinweis je Schritt, Erklär-Animationen | Photomath Plus | teilweise | „Warum?“ erklärt die üblichen Schritte der Grundaufgaben; nicht jeder Schritt hat eine Erklärung, Animationen fehlen | T0829cMathe_Ui, T0829cMatheNaturTests |
| MH-15 | Matrizen (Summe, Produkt, Determinante, Inverse, Gleichungssystem), Vektoren, Statistik | Photomath Themenbereiche | umgesetzt | bekannte Ergebnisse; 60 zufällige Determinanten doppelt gerechnet; Unmögliches erklärt | T0829cMatheNaturTests, T0829cMathe_Ui |
| MH-16 | Algebra-Liste: Funktionen, Punkte, Werte, Schieberegler, Figuren; ein- und ausblenden, Farbe, ändern, löschen | GeoGebra Algebra-Ansicht | umgesetzt | jede Änderung mit Rückgängig; gebrauchte Objekte werden benannt | T0829cMathe_Ui |
| MH-17 | Zeichenfläche: Ziehen, Zoom zum Mauszeiger, Achsen, Tastatur, Ausschnitt bleibt gespeichert | GeoGebra Grafik-Ansicht | umgesetzt | Punkt unter der Maus bleibt beim Zoomen stehen | T0829cMathe_Ui |
| MH-18 | Nullstellen, Extrema, Schnittpunkte, Polstellen, Sprungstellen, Definitionslücken im sichtbaren Bereich ablesen | GeoGebra | umgesetzt | 200 zufällige Polynome; hebbare Lücke, Pol- und Sprungstelle unterschieden. Numerische Suche: Reicht die Auflösung oder die Zeit (6 s je Ausschnitt) nicht, steht ein Hinweis statt eines geratenen Werts | T0829cMatheNaturTests, T0829c2Tests, T0829cMathe_Ui, T0829c2_Ui |
| MH-19 | Punkte mit Maus und Pfeiltasten ziehen, auch auf einer Kurve; Abhängiges folgt | GeoGebra | umgesetzt | ein Rückgängig-Schritt je Zug | T0829cMathe_Ui |
| MH-20 | Strecke, Gerade, Kreis, Vieleck mit Länge, Fläche, Umfang | GeoGebra Werkzeuge | umgesetzt | überschlagenes Vieleck ohne falsche Fläche | T0829cMatheNaturTests |
| MH-21 | Grafik als PNG, Objekte im Export | GeoGebra | umgesetzt | echte Datei | T0829cMathe_Ui |
| MH-22 | Konstruieren per Werkzeugleiste (Lot, Parallele, Winkel), Ortslinien, 3D, Tabelle | GeoGebra | offen | – | – |
