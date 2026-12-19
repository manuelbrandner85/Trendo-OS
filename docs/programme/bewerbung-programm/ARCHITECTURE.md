# Bewerbung & Lebenslauf – Architektur

Studio: Bewerbung & Lebenslauf (STUDIO-CV-01) · Bereich: Arbeiten & Büro · Seite: `bewerbung-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.Bewerbung.cs`

## Bedienelemente der Arbeitsfläche
- Lebenslauf-Seite zum Bearbeiten (wie Reactive Resume)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `BewerbungsListe`
- `CvCheck`
- `Anschreiben`
- `CvFinding`
- `BewerbungsAkte`
- `CvPdf`
- `CvText`
- `LetterPdf`
- `Mappe`
- `CvBeispiel`

## Dateiformate (im Code belegt)
- .csv
- .docx
- .jpg
- .json
- .pdf
- .png
- .tdoc
- .txt

## Externe Programme und Dienste
- LibreOffice (optional)
- PDFsharp (MIT)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
