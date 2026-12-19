# CNC-Werkstatt – Architektur

Studio: Fräsen & Fertigen (SPEC-14) · Bereich: Technik & Fachgebiete · Seite: `cnc` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.Spec14.cs`

## Bedienelemente der Arbeitsfläche
- Texteditor
- Werkzeugbahn-Ansicht
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `CncJob`
- `CncPlus`
- `CncSim`

## Dateiformate (im Code belegt)
- .dxf
- .md
- .nc
- .svg
- .tdoc

## Externe Programme und Dienste
– keine

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
