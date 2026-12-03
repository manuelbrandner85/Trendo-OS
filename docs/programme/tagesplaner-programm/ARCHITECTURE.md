# Tagesplaner – Architektur

Studio: Tagesplaner (STUDIO-DAYPLAN-01) · Bereich: KI & Automatik · Seite: `tagesplaner-programm` · Stand: 0.9.129 (Stand ddc303c)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.KreativStudios4.cs`

## Bedienelemente der Arbeitsfläche
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `CiteKit`
- `CodeAiKit`
- `DayPlanner`
- `VisionKit`
- `KreativSafe`
- `ClaudeCode`
- `CodeProject`
- `FolderSnapshot`
- `VisionTags`
- `CodeTreeOps`

## Dateiformate (im Code belegt)
- .ics
- .tdoc
- .txt

## Externe Programme und Dienste
- Ollama – lokale KI (optional)
- FFmpeg
- Tesseract OCR
- Python (optional)
- Node.js (optional)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
