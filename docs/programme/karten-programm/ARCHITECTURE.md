# Karten & Einladungen – Architektur

Studio: Karten & Einladungen (STUDIO-CARDS-01) · Bereich: Arbeiten & Büro · Seite: `karten-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.Karten.cs`

## Bedienelemente der Arbeitsfläche
- Kartenfläche mit frei beweglichen Elementen (wie Canva)
- Vektor-Zeichenfläche (Formen, Raster, Hilfslinien)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `KartenKit`
- `KartenPdf`
- `Gaeste`
- `KartenVorlagen`
- `VectorKit`
- `CvFinding`
- `Karte`
- `Panel`

## Dateiformate (im Code belegt)
- .csv
- .jpg
- .mp4
- .ogg
- .pdf
- .png
- .svg
- .tdoc
- .txt
- .wav

## Externe Programme und Dienste
- FFmpeg
- Inkscape (optional)
- PDFsharp (MIT)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
