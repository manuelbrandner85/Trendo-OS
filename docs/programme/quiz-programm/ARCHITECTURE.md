# Quiz erstellen – Architektur

Studio: Quiz erstellen (STUDIO-QUIZ-01) · Bereich: Wissen & Lernen · Seite: `quiz-programm` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.QuizKurse.cs`

## Bedienelemente der Arbeitsfläche
- Quiz-Bühne mit Fragenleiste (wie in einem Quiz-Editor)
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
- .html
- .pdf
- .tdoc
- .txt

## Externe Programme und Dienste
- LibreOffice (optional)

## Bausteine (Masterprompt 131 / 5)
A Programmfenster mit Menüband und Kürzeln · B Arbeitsfläche · C Werkzeuge ändern das Dokument · D .tdoc-Projektdatei mit Autosave/Wiederherstellen · E Rückgängig/Wiederholen und Verlauf · I Prüfungen · J Startmenü, Suche, Ordner, Bedienstufen
