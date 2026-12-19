# Recherche mit Quellen – Architektur

Studio: Recherche mit Quellen (STUDIO-CITE-01) · Bereich: KI & Automatik · Seite: `quellen-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.QuellenFlaeche.cs`

## Bedienelemente der Arbeitsfläche
- Sammlungen und Schlagwörter, sortierbare Quellenliste, Angaben mit Zitaten, Notizen und Anhängen (wie Zotero)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `CiteKit`
- `Raster`
- `KreativSafe`
- `Panel`
- `MenuCmd`

## Dateiformate (im Code belegt)
- .bib
- .jpg
- .json
- .md
- .mp4
- .ogg
- .png
- .ris
- .tdoc
- .txt
- .wav

## Externe Programme und Dienste
- Blender (optional, 3D-Fotos/Render)
- FFmpeg

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
