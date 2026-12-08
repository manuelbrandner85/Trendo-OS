# STUDIO-ARCHTOUR-01 – Architektur-Rundgang: Funktionskatalog

Funktionen nach den Vorbildern (Twinmotion, Enscape, Sweet Home 3D – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/rundgang-twinmotion.md`), Stand 08.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824b_Rundgang = Kern, T0824bDreiD_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| RG-01 | Grundriss aus „Wohnung planen“ übernehmen, offen oder aus Datei | Sweet Home 3D | Kopie, Original bleibt, kaputte Pläne abgelehnt | umgesetzt | T0824bDreiD_Ui, T0824b_Rundgang |
| RG-02 | Gehen mit Tastatur und Maus, Augenhöhe, Tempo | Sweet Home 3D | Tasten verändern den Standort | umgesetzt | T0824bDreiD_Ui |
| RG-03 | Wände, Möbel und geschlossene Türen halten auf | – | Wege gegen Wand, Möbel und Tür | umgesetzt | T0824b_Rundgang |
| RG-04 | Türen öffnen und schließen | Enscape | Taste und Berühren | umgesetzt | T0824bDreiD_Ui |
| RG-05 | Treppe in das nächste Geschoss | Sweet Home 3D | Hinauf und hinunter ohne Sprung | umgesetzt | T0824b_Rundgang |
| RG-06 | Sonne nach Datum, Uhrzeit, Ort und Norden | Twinmotion | Werte von NREL und Meeus, Auf- und Untergang Berlin | umgesetzt | T0824b_Rundgang |
| RG-07 | Lampen je Raum | Twinmotion | Dunkler Raum wird heller | umgesetzt | T0824b_Rundgang |
| RG-08 | Boden und Wandfarbe je Raum | Twinmotion | Farbe im Bild gemessen | umgesetzt | T0824b_Rundgang, T0824bDreiD_Ui |
| RG-09 | Kamerapunkte und Kamerafahrt durch die Türen | Twinmotion | Gleichmäßig, nie durch Wand oder Möbel | umgesetzt | T0824b_Rundgang |
| RG-10 | Ansicht als PNG, alle Ansichten als ZIP | Twinmotion | Dateien wieder gelesen | umgesetzt | T0824bDreiD_Ui |
| RG-11 | Fotoreales Bild mit Blender, Fortschritt, Abbruch | Twinmotion | Ersatz im Test, echter Lauf im Bericht | umgesetzt | T0824bDreiD_Ui |
| RG-12 | Video der Kamerafahrt mit FFmpeg | Twinmotion | Echtes MP4, Abbruch und Fehler | umgesetzt | T0824bDreiD_Ui |
| RG-13 | GLB-Ausgabe | Twinmotion | Wieder gelesen, richtige Größe | umgesetzt | T0824b_Rundgang |
| RG-14 | Rundgang als eine HTML-Datei ohne Internet | Enscape | Kein Nachladen, fremde Namen bleiben Text | umgesetzt | T0824b_Rundgang, T0824bDreiD_Ui |
| RG-15 | KI legt einen Kamerapunkt an (Vorschau, Ja, Rückgängig) | – | Vorhandenes geschützt, fremde Namen unsichtbar | umgesetzt | T0824bDreiD_Ui |
