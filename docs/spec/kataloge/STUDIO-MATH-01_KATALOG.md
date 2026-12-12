# STUDIO-MATH-01 – Mathe-Helfer: Funktionskatalog

Funktionen nach dem Vorbild Photomath (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/mathe-photomath.md`), Stand 12.12.2026.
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
| MH-09 | Funktionsgraph zur Aufgabe, Pole getrennt | Photomath Graph | umgesetzt | Graph erscheint; Polstelle nicht verbunden | T0781Wissen_Ui, T0798LernenRestTests |
| MH-10 | Aufgabenblatt aus Datei, Unverständliches übergangen | – | umgesetzt | Fremddatei Zeile für Zeile gerechnet | T0781Wissen_Ui |
| MH-11 | Lösungswege als PDF, LaTeX, Markdown | – | umgesetzt | drei echte Dateien | T0781Wissen_Ui |
| MH-12 | Textaufgabe per KI in eine Rechnung übersetzen, Ergebnis vom Kern | Photomath Word Problems | umgesetzt | Vorschau, ein Rückgängig-Schritt; „x = 5“ der KI abgelehnt | T0781Wissen_Ui |
| MH-13 | Aufgabe per Kamera oder Foto einlesen (auch Handschrift) | Photomath Kamera | offen | – | – |
| MH-14 | Erklärung und Hinweis je Schritt, Erklär-Animationen | Photomath Plus | offen | – | – |
| MH-15 | Matrizen, Vektoren, Statistik, Geometrie | Photomath Themenbereiche | offen | – | – |
