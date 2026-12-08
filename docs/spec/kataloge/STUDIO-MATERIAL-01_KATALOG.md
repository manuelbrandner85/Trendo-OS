# STUDIO-MATERIAL-01 – Materialien & Texturen: Funktionskatalog

Funktionen nach den Vorbildern (Substance 3D, Material Maker, Materialize – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/materialien-substance.md`), Stand 08.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824b_Material = Kern, T0824bDreiD_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| MT-01 | Schichten aus prozeduralen Materialien, sortieren, mischen, ausblenden | Substance 3D Painter | Jede Art gerechnet | umgesetzt | T0824b_Material, T0824bDreiD_Ui |
| MT-02 | Nahtlose Kachel mit echtem Maß in Zentimetern | Material Maker | Naht gegen Nachbarpunkte gemessen | umgesetzt | T0824b_Material |
| MT-03 | Farbe, Normalen, Rauheit, Metall, Höhe, Schattierung | Substance 3D Painter | Bereiche und Länge der Normalen | umgesetzt | T0824b_Material |
| MT-04 | Normalen für OpenGL und DirectX | Substance 3D Painter | Grün genau gespiegelt | umgesetzt | T0824b_Material |
| MT-05 | Prüfung mit verständlichem Ergebnis | – | Gute und schlechte Karten | umgesetzt | T0824b_Material |
| MT-06 | Foto: entzerren, Licht angleichen, nahtlos, geschätzte Werte | Materialize | Schräges Testbild | umgesetzt | T0824b_Material, T0824bDreiD_Ui |
| MT-07 | Kartensatz einlesen | Substance 3D Sampler | Namen erkannt, kaputte Bilder abgelehnt | umgesetzt | T0824bDreiD_Ui |
| MT-08 | Vorschau auf Kugel, Platte und 3 × 3 Kacheln | Materialize | Bild gezeichnet | umgesetzt | T0824bDreiD_Ui |
| MT-09 | Fotoreal über Blender: Wand, Boden, Kugel, Platte, eigenes Modell | Substance 3D Painter | Ersatzlauf im Test, echter Beleg im Bericht | umgesetzt | T0824bDreiD_Ui |
| MT-10 | Ausgabe PNG-Satz, GLB, Blender, Unreal (ORM), Godot | Material Maker | Dateien wieder gelesen | umgesetzt | T0824b_Material, T0824bDreiD_Ui |
| MT-11 | KI legt eine Schicht an (Vorschau, Ja, Rückgängig) | – | Vorhandenes geschützt | umgesetzt | T0824bDreiD_Ui |
