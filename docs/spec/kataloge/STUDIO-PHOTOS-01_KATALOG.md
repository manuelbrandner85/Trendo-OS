# STUDIO-PHOTOS-01 – Fotos verwalten: Funktionskatalog

Funktionen nach den Vorbildern (digiKam, Lightroom Classic Bibliothek, Google Fotos – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/fotos-digikam-lightroom.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| FO-01 | Aufnahmedatum aus EXIF, sonst Dateidatum | digiKam, Lightroom | umgesetzt | EXIF-Datum vor Dateidatum | PhotoAlbumTests, Sys02_Alltag |
| FO-02 | Einsortieren in Jahr/Monat, Jahr oder Jahr/Tag | Lightroom Import (Ordner nach Datum) | umgesetzt | Plan nach Jahr/Monat | KreativKits2Tests, KreativStudios2_Ui |
| FO-03 | Umbenennen nach Datum, Konflikte mit „(2)“, nie überschreiben | Lightroom Import (Dateibenennung) | umgesetzt | Namenskonflikte und Kopieren ohne Überschreiben | KreativKits2Tests |
| FO-04 | Doppelte mit gleichem Inhalt erkennen und überspringen | digiKam Find Duplicates | umgesetzt | Doppelte übersprungen und im Raster markiert | KreativKits2Tests, T0725_Fachstudios_Ui |
| FO-05 | Probelauf ohne Änderung, Einsortieren erst nach zweitem Klick | – | umgesetzt | Probelauf ändert nichts | KreativStudios2_Ui, T0808ZustimmungPlatte_Ui |
| FO-06 | Rückgängig des letzten Laufs aus dem Protokoll | – | umgesetzt | Kopien weg, Originale bleiben | KreativStudios2_Ui, T0815Einzelaktionen_Ui |
| FO-07 | Raster mit Vorschaubildern, Foto groß, Übergabe an die Bildbearbeitung | digiKam Vorschau | umgesetzt | echte Vorschaubilder, Klick zeigt das Foto | T0725_Fachstudios_Ui |
| FO-08 | Favoriten, Alben, Monatsansicht | Google Fotos | teilweise | nur im Fotoalbum („Medien“), nicht in diesem Programm | – |
| FO-09 | Probelauf als Liste exportieren | – | teilweise | im Code, ohne eigenen Test | – |
| FO-10 | Schlagwörter, Sterne, Farbmarken als XMP | digiKam, Lightroom | offen | – | – |
| FO-11 | Ähnliche Fotos finden (Bild-Fingerabdruck) | digiKam Ähnlichkeitssuche | offen | – | – |
| FO-12 | Gesichter erkennen und Personen zuordnen (lokal) | digiKam People View | offen | – | – |
| FO-13 | Karte mit GPS-Fotos, Suche nach Ort, Kamera, Zeitraum | digiKam Geolocation | offen | – | – |
