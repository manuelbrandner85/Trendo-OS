# Vorbild-Analyse Fotos verwalten: digiKam, Lightroom Classic (Bibliothek), Google Fotos (Clean-Room)

- Programme: „Fotos verwalten“
- Vorbilder: digiKam (frei, GPL – nur Vorbild), Adobe Lightroom Classic Modul „Bibliothek“ und Import, Google Fotos (beide proprietär; nur Funktionsumfang aus Handbuch und Produktseiten)
- Werkzeug: Funktionsumfang aus öffentlicher Doku; kein fremder Code, keine fremden Grafiken oder Texte. Quellen: https://www.digikam.org/about/features/, https://docs.digikam.org/en/maintenance_tools.html, https://docs.digikam.org/en/left_sidebar/people_view.html, https://helpx.adobe.com/lightroom-classic/help/import-photos-video-lightroom.html (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-PHOTOS-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Einsortieren nach Aufnahmedatum (EXIF vor Dateidatum) in Jahr/Monat, Jahr oder Jahr/Tag
- ✓ Einheitlich umbenennen nach Datum und Uhrzeit; Namenskonflikte bekommen „(2)“, nichts wird überschrieben
- ✓ Doppelte mit gleichem Inhalt erkennen und überspringen
- ✓ Probelauf ändert nichts; Kopieren oder Verschieben erst nach zweitem Klick; Rückgängig aus dem eigenen Protokoll
- ✓ Raster mit echten Vorschaubildern, Doppeltes markiert, Foto groß ansehen, Übergabe an die Bildbearbeitung
- ✓ Bibliothek mit Ordnerbaum, Alben, Favoriten und Zeitachse; Vorschau-Raster nur für den sichtbaren Bereich, Mehrfachauswahl, Tastatur, Lupe mit Zoom (T-0828b)
- ✓ Schlagwörter, Sterne, Ablehnen und Farbmarken in der XMP-Seitendatei neben dem Foto, nie im Foto
- ✓ Ähnliche Fotos (nicht nur byte-gleiche) über einen Bild-Fingerabdruck, mit Vorschlag zum Behalten
- ✓ Fotos auf der Karte (GPS), Umkreis, Filter nach Text, Sternen, Farbe, Schlagwort, Kamera und Zeitraum
- ✗ Gesichter erkennen und Personen zuordnen (lokal) – im Projekt ist kein Gesichtsmodell vorhanden
- ✗ Vorschau für HEIC und RAW

## Bedienkonzept
Vier Bereiche oben: Bibliothek, Ähnliche, Karte, Einsortieren. Bibliothek: links Baum und Zeitachse, in der Mitte Filterzeile und Raster oder Lupe, rechts Bewertung, Schlagwörter, Alben, Aufnahmedaten und Aktionen. Schmale Fenster blenden erst die rechte, dann die linke Spalte aus. Tasten: 0–5 Sterne, 6–9 Farbe, X ablehnen, Enter Lupe, Pfeile, Strg+Z.
Einsortieren bleibt der geführte Ablauf: Quelle wählen, Ziel wählen, Ordnung im Menü (Jahr/Monat, Jahr, Jahr/Tag), Probelauf als Raster, Einsortieren mit Rückfrage, Rückgängig. Export: Probelauf als Liste.

## Nächste Schritte
1. HEIC-Vorschau (Windows-Bilddekoder) und eingebettete Vorschau aus RAW-Dateien
2. Personen lokal zuordnen, sobald ein freies Gesichtsmodell freigegeben ist
3. Gespeicherte Filter („intelligente Alben“)
