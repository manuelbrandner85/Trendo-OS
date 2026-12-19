# Kurse erstellen – Architektur

Studio: Kurse erstellen (STUDIO-COURSE-01) · Bereich: Wissen & Lernen · Seite: `kurse-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.QuizKurse.cs`

## Bedienelemente der Arbeitsfläche
- Kurs-Editor mit Gliederung, Lektionsbausteinen und Lernansicht (wie Teachable)
- Menüband
- Eigenschaften
- Statusleiste
- Dokument-Reiter

## Fach-Engine (Trendo.Core)
- `QuizKit`
- `KursKit`
- `Quiz`
- `QuizEingabe`
- `QuizText`
- `AssistParam`
- `QuizSpiel`
- `AtomicFile`
- `QuizFormen`
- `QuizGift`

## Dateiformate (im Code belegt)
- .csv
- .html
- .tdoc
- .zip

## Externe Programme und Dienste
- LibreOffice (optional)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
