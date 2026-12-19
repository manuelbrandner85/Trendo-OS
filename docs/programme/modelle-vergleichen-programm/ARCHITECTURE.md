# KI-Modelle vergleichen – Architektur

Studio: KI-Modelle vergleichen (STUDIO-MODELS-01) · Bereich: KI & Automatik · Seite: `modelle-vergleichen-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.KreativStudios3.cs`

## Bedienelemente der Arbeitsfläche
- Antworten mehrerer KIs nebeneinander mit Abstimmung, Verlauf und Rangliste (wie Chatbot Arena)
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
- .md
- .tdoc

## Externe Programme und Dienste
- FFmpeg
- LibreOffice (optional)
- Piper (Vorlesen)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
