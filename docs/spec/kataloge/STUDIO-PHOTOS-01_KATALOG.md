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
| FO-08 | Favoriten, Alben, Zeitachse (Jahr, Monat) | Google Fotos, digiKam | umgesetzt | Album anlegen, füllen, auflösen; Monat grenzt ein; dieselben Alben wie in „Medien“ | T0828bFotos_Ui, T0828bFotosTests |
| FO-09 | Probelauf als Liste exportieren | – | teilweise | im Code, ohne eigenen Test | – |
| FO-10 | Sterne, Ablehnen, Farbmarken, Schlagwörter in XMP-Seitendatei | digiKam, Lightroom | umgesetzt | Foto byte-gleich, fremde Angaben bleiben, beschädigte Seitendatei unverändert, Rückgängig | T0828bFotosTests, T0828bFotos_Ui |
| FO-11 | Ähnliche Fotos finden (Bild-Fingerabdruck) | digiKam Ähnlichkeitssuche | umgesetzt | verkleinerte Fassung gefunden, anderes Motiv nicht, nichts wird von selbst gelöscht | T0828bFotosTests, T0828bFotos_Ui |
| FO-12 | Gesichter erkennen und Personen zuordnen (lokal) | digiKam People View | offen | braucht ein Gesichtsmodell; im Projekt ist keines vorhanden | – |
| FO-13 | Ort aus EXIF, Karte, Umkreis, Filter nach Kamera und Zeitraum | digiKam Geolocation | umgesetzt | Stellen auf der Karte, Klick zeigt die Fotos dort; Filter einzeln und zusammen | T0828bFotosTests, T0828bFotos_Ui |
| FO-14 | Bibliothek: Ordnerbaum, Vorschau-Raster, Vorschaugröße, Mehrfachauswahl, Tastatur | digiKam, Lightroom Bibliothek | umgesetzt | nur sichtbare Kacheln entstehen (2.000 Fotos), Klick/Strg/Umschalt/Pfeile | T0828bFotos_Ui |
| FO-15 | Lupe mit Zoom, Verschieben, Blättern | Lightroom Lupenansicht | umgesetzt | Enter öffnet, Zoom, Pfeile, Esc zurück | T0828bFotos_Ui |
| FO-16 | Aufnahmedaten: Kamera, Objektiv, Belichtung, Größe, Ort | digiKam, Lightroom | umgesetzt | Werte aus selbst gebauten EXIF-Blöcken, kaputte Daten ohne Absturz | T0828bFotosTests, T0828bFotos_Ui |
| FO-17 | Papierkorb mit Rückfrage, Seitendatei geht mit | digiKam | umgesetzt | Nein ändert nichts, Ja nimmt Foto und Seitendatei | T0828bFotos_Ui |
| FO-18 | Seitendatei und Alben folgen beim Einsortieren und Rückgängig | Lightroom | umgesetzt | Kopieren und Verschieben, jeweils mit Rückgängig | T0828bFotosTests, T0828bFotos_Ui |
| FO-19 | HEIC- und RAW-Vorschau | digiKam, Lightroom | offen | HEIC zeigt nur einen Platzhalter, RAW-Dateien werden nicht gelistet | – |
| FO-20 | Angaben in die Bilddatei selbst schreiben, Stapel, virtuelle Kopien | Lightroom | offen | bewusst nicht: Originale bleiben unverändert | – |
