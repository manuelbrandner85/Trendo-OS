# Print on Demand – Architektur

Studio: Print on Demand (STUDIO-POD-01) · Bereich: Business & Geld · Seite: `pod-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.PodStudio.cs`

## Bedienelemente der Arbeitsfläche
- Gestaltungsfläche mit Druckbereich, Ebenen und Hilfslinien (wie der Printful-Designer)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `PodCheck`
- `PodLegal`
- `PodLevel`
- `PodDesign`
- `PodPrice`
- `Finance`
- `XrPlus`

## Dateiformate (im Code belegt)
- .html
- .jpg
- .json
- .md
- .png
- .svg
- .tdoc
- .txt

## Externe Programme und Dienste
- Blender (optional, 3D-Fotos/Render)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
