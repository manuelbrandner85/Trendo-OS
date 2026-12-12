# Animation & Motion – Architektur

Studio: Animation & Motion (STUDIO-ANIM-01) · Bereich: Kreativ & Medien · Seite: `animation-programm` · Stand: 0.9.142 (Stand 51ca3f0)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.KreativStudios2.cs`

## Bedienelemente der Arbeitsfläche
- Vektor-Zeichenfläche (Formen, Raster, Hilfslinien)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `AnimKit`
- `MotionKit`
- `ImageAiKit`
- `BookKit`
- `KreativSafe`
- `VectorKit`
- `PhotoOrganizer`
- `LogoKit`
- `KiLibrary`
- `KiKind`

## Dateiformate (im Code belegt)
- .svg
- .tdoc

## Externe Programme und Dienste
- Blender (optional, 3D-Fotos/Render)
- Ollama – lokale KI (optional)
- FFmpeg
- Inkscape (optional)
- Piper (Vorlesen)
- whisper (Spracherkennung)
- PDFsharp (MIT)
- Python (optional)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
