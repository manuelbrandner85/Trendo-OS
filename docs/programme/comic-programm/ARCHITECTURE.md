# Comics & Storyboards – Architektur

Studio: Comics & Storyboards (STUDIO-COMIC-01) · Bereich: Kreativ & Medien · Seite: `comic-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.ComicStudio.cs`

## Bedienelemente der Arbeitsfläche
- Comicseite mit Bildfeldern, Sprechblasen und Pinsel (wie Clip Studio Paint)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `ComicBook`
- `ComicExport`
- `KreativSafe`
- `ComicBalloon`
- `ComicPanel`
- `AtomicFile`
- `BrushPreset`
- `ComicPage`
- `PaintColors`
- `PngCodec`

## Dateiformate (im Code belegt)
- .cbz
- .jpg
- .md
- .mp4
- .ogg
- .pdf
- .png
- .svg
- .tdoc
- .wav
- .xml

## Externe Programme und Dienste
- FFmpeg
- Krita (optional)
- Inkscape (optional)
- GIMP (optional)
- PDFsharp (MIT)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
