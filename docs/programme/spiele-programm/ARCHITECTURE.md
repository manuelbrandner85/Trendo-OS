# Spiele bauen – Architektur

Studio: Spiele bauen (CORE-06) · Bereich: 3D & Spiele · Seite: `spiele-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.ProgGame.cs`
- `src/Trendo.App/MainWindow.W4Game.cs`

## Bedienelemente der Arbeitsfläche
- Spiel-Editor (Bereiche, Level, Figuren, Test)
- Spieleprojekt (Übersicht, Spielbibel, Figuren, Welt, Missionen, Level, Bauen)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `GameStudio`
- `GameDesign`
- `Panel`
- `GameSaves`
- `PlainWords`
- `PlatformSim`
- `GameDocument`

## Dateiformate (im Code belegt)
- .html
- .jpg
- .json
- .md
- .mp3
- .mp4
- .ogg
- .pdf
- .png
- .tdoc
- .txt
- .wav
- .zip

## Externe Programme und Dienste
- Blender (optional, 3D-Fotos/Render)
- Unreal Engine (optional)
- FFmpeg
- PDFsharp (MIT)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
