# STUDIO-GARDEN-01 – Garten planen: Funktionskatalog

Funktionen nach den Vorbildern (GrowVeg Garden Planner, GARDENA myGarden, BUND-Mischkulturtafel – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/garten-growveg-gardena.md`), Stand 07.12.2026.
Abgrenzung: „Wohnung planen“ (SPEC-01) zeichnet Innenräume; hier entsteht der Gartenplan mit Pflanzen und Terminen.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823c_Haus = Kern, T0823cHaus_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| GA-01 | Maßstäblicher Plan mit Beeten, Wegen, Bäumen, Rasen, Gebäuden und Kompost | GrowVeg, myGarden | umgesetzt | erster Schritt legt ein Beet an; alle Arten über das Menü | T0823cHaus_Ui |
| GA-02 | Ziehen und Vergrößern mit der Maus im 10-cm-Raster, Pfeiltasten, Entf, Drehen | GrowVeg | umgesetzt | Maus und Tasten ändern das Beet, je ein Rückgängig-Schritt | T0823cHaus_Ui |
| GA-03 | Pflanzenliste mit Reihen- und Pflanzabstand, Familie und Quelle je Pflanze | GrowVeg Plant List | umgesetzt | Zoll-Werte der USDA-Tabelle richtig in cm | T0823c_Haus |
| GA-04 | Pflanzenzahl je Streifen, längs oder quer, Abstand je Pflanzung änderbar | GrowVeg | umgesetzt | Anzahl von Hand nachgerechnet | T0823c_Haus |
| GA-05 | Aussaat, Auspflanzen und Ernte zum eingetragenen letzten Frost | GrowVeg | umgesetzt | Tomate bei Frost 10.05.: vorziehen 27.03., auspflanzen 15.05., ernten 14.07. bis 13.08. | T0823c_Haus |
| GA-06 | Mischkultur: gute und ungünstige Nachbarn mit Quelle; Platz und Nachkultur im selben Streifen | BUND, GrowVeg | umgesetzt | gute und ungünstige Paare erkannt, volles Beet gemeldet | T0823c_Haus |
| GA-07 | Fruchtfolge über mehrere Jahre mit frühestem Jahr; Folgejahr planen | GrowVeg Crop Rotation | umgesetzt | vier Beete ohne Verstoß verteilt, Vorhandenes bleibt | T0823c_Haus |
| GA-08 | Aufgabenliste mit Abhaken und eigenen Aufgaben, Kalenderdatei (ICS) | Gartenkalender | umgesetzt | ical.net liest dieselben Tage | T0823c_Haus, T0823cHaus_Ui |
| GA-09 | Erde, Mulch und Wasser mit Rechenweg, ganze Säcke | myGarden (Einkaufsliste) | umgesetzt | Wasser gegen zwei Beispiele der USDA-Quelle | T0823c_Haus |
| GA-10 | Eigene Pflanzen; Pflanzenliste als CSV hinaus und hinein, fehlerhafte Zeilen mit Grund | – | umgesetzt | strenger fremder Parser liest die Datei; Formeln entschärft | T0823c_Haus, T0823cHaus_Ui |
| GA-11 | Plan als SVG (1 Einheit = 1 cm) und PDF mit Listen und Quellen | myGarden | umgesetzt | gültiges XML; pdftotext findet Pflanzen und Quellen | T0823c_Haus |
| GA-12 | Speichern und Laden; kaputte Dateien werden abgelehnt statt leer geöffnet | – | umgesetzt | hin und zurück gleich; falsche Maße und fremde Pflanzen abgelehnt | T0823c_Haus |
| GA-13 | KI legt ein neues Beet an, ändert nichts Vorhandenes, sieht keine Notizen | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig | T0823cHaus_Ui |
