# Eigene KI trainieren – Architektur

Studio: Eigene KI trainieren (STUDIO-TRAIN-01) · Bereich: KI & Automatik · Seite: `ki-trainieren-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.KreativStudios3.cs`

## Bedienelemente der Arbeitsfläche
- Kategorien mit Beispielen, Training mit Fortschritt und Ausprobieren in drei Spalten (wie Teachable Machine)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `VideoAiKit`
- `KreativSafe`
- `ImageAiKit`
- `ModelCompare`
- `TextClassifier`
- `AgentBlueprint`
- `AgentRunState`
- `ModelArena`
- `AgentCenter`
- `AgentTools`

## Dateiformate (im Code belegt)
- .csv
- .json
- .md
- .tdoc

## Externe Programme und Dienste
- FFmpeg
- LibreOffice (optional)
- Piper (Vorlesen)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
