# Bilder erkennen – Funktionsmatrix

Studio: Bilder erkennen (STUDIO-VISION-01) · Bereich: KI & Automatik · Seite: `bilder-erkennen-programm` · Stand: 0.9.154 (Stand 8272234)

Quelle: `docs/spec/kataloge/STUDIO-VISION-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| VI-01 | Bildfakten: Format aus den ersten Bytes, Größe, EXIF mit Kamera, Belichtung, Datum; kaputte Daten ohne Absturz | Vorhanden | umgesetzt |
| VI-02 | Hauptfarben (fester Startwert), Helligkeit, Schärfe mit Urteil | Vorhanden | umgesetzt |
| VI-03 | Ordner prüfen: unscharf, zu dunkel, zu hell, unlesbar | Vorhanden | umgesetzt |
| VI-04 | Objekte und Personen mit Rahmen, lokal | Vorhanden | umgesetzt |
| VI-05 | Beschreibung und Schlagworte mit lokalem Bildverstehens-Modell | Vorhanden | umgesetzt |
| VI-06 | Text im Bild (Tesseract), ohne Tesseract klarer Hinweis | Vorhanden | umgesetzt |
| VI-07 | Suche in Alltagssprache über Schlagworte, Objekte und Text | Vorhanden | umgesetzt |
| VI-08 | Ergebnisse dauerhaft; Bildbericht (.md) und Liste (.csv mit BOM) | Vorhanden | umgesetzt |
| VI-09 | Ohne jedes Werkzeug ehrlicher Hinweis mit Einrichten-Weg, nichts erfunden | Vorhanden | umgesetzt |
| VI-10 | Ordnerlauf anhalten, Erkanntes bleibt | Teilweise vorhanden | teilweise |
| VI-11 | Bild mit Claude beschreiben (Bild angehängt, keine Namen von Personen) | Teilweise vorhanden | teilweise |
| VI-12 | Ähnliche Bilder und Duplikate über Bild-Einbettungen | Noch zu entwickeln | offen |
| VI-13 | Gesichter zu Personen gruppieren (nur mit Einwilligung, lokal) | Noch zu entwickeln | offen |
| VI-14 | Aufnahmeort aus GPS-Daten auf einer Karte | Noch zu entwickeln | offen |

## Werkzeuge der Oberfläche
- Ordner erkennen … (Bild)
- Bild öffnen … (Bild)
- Ordner prüfen … (Bild)
- Bild erkennen (Erkennen)
- Anhalten (Erkennen)
- Text im Bild erkennen (Text)
- Texterkennung einrichten (Text)
- Mit Claude beschreiben (Claude)
- Bildbericht (.md) (Exportieren)
- Liste (.csv) (Exportieren)
