# STUDIO-WOODWORK-01 – Werkstatt & Holzbau: Funktionskatalog

Funktionen nach den Vorbildern (CutList Optimizer, OpenCutList, SketchList 3D, MaxCut – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/holzbau-cutlist.md`), Stand 07.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823b_Holz = Kern, T0823bTechnik_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| HB-01 | Regal, Tisch, Kasten nach Maß und eigene Teile | SketchList 3D | Außenmaße und Teilmaße nachgerechnet | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-02 | 3D-Ansicht und Maßzeichnung | SketchList 3D | Netz hat die Außenmaße | umgesetzt | T0823b_Holz |
| HB-03 | Stückliste mit Kanten, Maserung und Zuschnittmaß | OpenCutList | Von Hand gerechnete Maße | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-04 | Plattenzuschnitt mit Sägeblatt und Besäumschnitt | CutList Optimizer | Genau passend und 1 mm zu klein | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-05 | Leistenzuschnitt | OpenCutList | Von Hand gerechnete Längen | umgesetzt | T0823b_Holz |
| HB-06 | Unabhängige Kontrolle: keine Überlappung, alle Teile, durchgehende Schnitte | – | 150 Zufallspläne, gefälschte Pläne erkannt | umgesetzt | T0823b_Holz |
| HB-07 | Schnittfolge | CutList Optimizer | Schnitte gehen durch | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-08 | Reststücke ins Lager, zuerst verbraucht | MaxCut | Nächster Plan nimmt den Rest | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-09 | Dübel und Schrauben mit Bohrmaßen und Quelle | SketchList 3D | Zwei nachgerechnete Fälle je Regel | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-10 | Beschläge, Einkaufsliste, Kosten aus eigenen Preisen | MaxCut | Summe nachgerechnet | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-11 | Werkstattplan (PDF), CSV, DXF | CutList Optimizer | DXF und CSV wieder gelesen | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-12 | Stückliste aus CSV einlesen | OpenCutList | Hin und zurück gleich | umgesetzt | T0823b_Holz, T0823bTechnik_Ui |
| HB-13 | KI legt ein Möbel an (Vorschau, Ja, Rückgängig) | – | Vorhandenes geschützt | umgesetzt | T0823bTechnik_Ui |
