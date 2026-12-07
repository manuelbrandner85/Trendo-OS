# STUDIO-RENOVATE-01 – Renovieren & Material: Funktionskatalog

Funktionen nach den Vorbildern (Handwerker-Aufmaß, magicplan, Baumarkt-Rechner – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/renovieren-aufmass-baumarkt.md`), Stand 07.12.2026.
Abgrenzung: „Wohnung planen“ (SPEC-01) zeichnet den Grundriss; hier werden daraus Flächen, Material, Kosten und Ablauf. Überschlag, kein Angebot und keine Abrechnung nach Norm.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823c_Haus = Kern, T0823cHaus_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| RE-01 | Räume mit Länge, Breite, Höhe, Fenstern und Türen; Rechenweg sichtbar | Handwerker-Aufmaß | umgesetzt | 5 × 4 × 2,50 m mit Tür und Fenster = 41,5 m² (Beispiel der Quelle) | T0823c_Haus, T0823cHaus_Ui |
| RE-02 | Schrägen mit Kniestock, eine oder zwei Seiten | Handwerker-Aufmaß | umgesetzt | 3-4-5-Dreieck: Schräge 10 m², Decke 4 m², Wände 26 m² | T0823c_Haus |
| RE-03 | Farbe und Grundierung mit Anstrichen und Reserve | Baumarkt-Farbrechner | umgesetzt | 41,5 m² → 13,0 l; 10 m² → 3,1 l | T0823c_Haus |
| RE-04 | Tapete mit Rapport, Bahnen und Rollen | Tapetenrechner | umgesetzt | 34 Bahnen, 12 Rollen; Rapport 64 cm → Bahn 3,20 m | T0823c_Haus |
| RE-05 | Fliesen mit Verlegeplan, Reststücken, Kleber und Fugenmörtel; diagonal als Überschlag | Fliesenrechner | umgesetzt | 3 × 2 m mit 50 × 50 = 24 Fliesen; Fugen 2,67 kg je 10 m² | T0823c_Haus |
| RE-06 | Bodendielen mit Verlegeplan und Versatz | Laminatrechner | umgesetzt | Querfugen mindestens 40 cm versetzt, keine Lücke, letzte Reihe ab 5 cm | T0823c_Haus |
| RE-07 | Putz und Sockelleisten | Baumarkt-Rechner | umgesetzt | 45 m², 10 mm → 13 Sack; 8 Leisten | T0823c_Haus |
| RE-08 | Ganze Packungen, günstigste Mischung, gleiches Material aller Räume zusammen | – | umgesetzt | gleich dem vollständigen Ausprobieren | T0823c_Haus |
| RE-09 | Kosten je Raum nur aus eigenen Preisen; fehlende Preise werden gezählt | magicplan Estimates | umgesetzt | Raumkosten ergeben die Summe | T0823c_Haus, T0823cHaus_Ui |
| RE-10 | Ablauf mit Trockenzeiten über mehrere Räume | Bauablaufplan | umgesetzt | Putz trocknet 14 Tage, anderer Raum läuft weiter | T0823c_Haus |
| RE-11 | Räume aus „Wohnung planen“ übernehmen | magicplan | umgesetzt | gleiche Flächen wie dort, Grundriss bleibt unverändert | T0823c_Haus, T0823cHaus_Ui |
| RE-12 | Einkaufsliste und Aufmaß als PDF und CSV, Verlegeplan als SVG, CSV-Import | Aufmaß-Software | umgesetzt | pdftotext und fremder CSV-Parser lesen die Dateien | T0823c_Haus, T0823cHaus_Ui |
| RE-13 | Unmögliche Maße und kaputte Dateien werden abgelehnt | – | umgesetzt | Tür höher als der Raum ändert nichts | T0823c_Haus, T0823cHaus_Ui |
| RE-14 | KI legt einen neuen Raum mit Arbeiten an, nie Preise, sieht keine Notizen | – | umgesetzt | Vorschau ändert nichts, Preis durch die KI abgelehnt | T0823cHaus_Ui |
