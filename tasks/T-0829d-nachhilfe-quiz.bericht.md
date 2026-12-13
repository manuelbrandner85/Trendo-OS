# T-0829d (V2) – „Nachhilfe“ als Übungsplatz, „Quiz“ als Editor

Stand: Ausgangspunkt `main` (Version 0.9.145), Zweig `claude/T-0829d-nachhilfe-quiz`, eingemischt ist `claude/T-0829a2-fix` (1116a7c8) mit dem zentralen Weg für offene Eingaben. „Kurse“ liegt in derselben Datei wie „Quiz“ und ist unverändert.

Nachtrag: Die Befunde der Abnahme sind auf `claude/T-0829d2-fix` behoben, siehe `tasks/T-0829d2-fix.bericht.md`. Dieser Bericht beschreibt den Stand davor.

## Was neu ist

### Nachhilfe (`MainWindow.NachhilfeFlaeche.cs`)

1. **Aufbau in drei Bereichen.** Links der Lernpfad mit Stand je Thema. In der Mitte eine große Aufgabe mit Antwortfeld oder Antwortknöpfen. Rechts Fach, Klasse, Wiederholungsplan und eigene Übungen.
2. **Ablauf.** Prüfen gibt sofort eine Rückmeldung ohne Tadel. Hinweise kommen Stufe für Stufe, der Lösungsweg wie bisher nach einem Versuch. „Weiter“ oder die Eingabetaste holt die nächste Aufgabe. Es gibt keine Uhr.
3. **Nochmal üben.** Was nicht auf Anhieb klappte, kommt in eine Liste (höchstens 50) und lässt sich genau so wiederholen.
4. **Einstufung.** Je zwei Aufgaben aus bis zu sechs Themen, „Weiß ich noch nicht“ ist erlaubt. Am Ende steht ein Vorschlag für den Startpunkt.
5. **Lernbericht** als PDF, DOCX und ODT, ohne Noten. Der Name bleibt als Zeile frei.
6. **Vorlesen und Sprechen** über die vorhandenen Wege auf diesem PC.
7. **Mehr Themen:** sieben Fächer mit 50 Themen (vorher drei Fächer mit zwölf). Mathe gibt es in jeder Klasse von 1 bis 13.

### Quiz (`MainWindow.QuizEditor.cs`, `MainWindow.QuizLive.cs`)

1. **Fragenleiste** links mit Miniaturen: ziehen, Alt+Pfeil, kopieren, löschen, Rechtsklick-Menü.
2. **Bühne** in der Mitte: Die Frage sieht aus wie im Spiel und wird dort geschrieben. Jede Antwort hat eine eigene Form und Farbe und wird mit einem Haken als richtig markiert.
3. **Einstellungen** rechts: Art, Zeit, Punkte, darunter das ganze Quiz. In „Einfach“ stehen Art, Zeit und Punkte über der Frage.
4. **Drei neue Fragearten:** Reihenfolge, Schieberegler, Umfrage ohne Wertung.
5. **Bilder** für Fragen und Antworten. Sie werden verkleinert im Quiz gespeichert und in HTML und PDF eingebettet.
6. **Zusammen spielen** im Heimnetz: Adresse, QR-Code und sechsstelliger Code, Auflösung, Bestenliste. Der Zugang öffnet erst nach einer Freigabe und schließt mit „Spiel beenden“. Im Kinderprofil ist er gesperrt.

### Offene Eingaben

Alle Textfelder beider Arbeitsflächen sind bei `OffeneEingaben` angemeldet. Tippen und zentraler Weg rufen je Feld dieselbe Funktion, einen zweiten Weg gibt es nicht. `MainWindow.ProgramShell.cs` ist nur durch das Einmischen geändert.
- Quiz: Text steht sofort im Dokument. Eine Schreibsitzung ist ein Rückgängig-Schritt.
- Nachhilfe: Angefangener Text steht in den Begleitdaten des Dokuments. Er wird mitgespeichert, ist aber kein Rückgängig-Schritt.

### Grenzen für fremde und veränderte Dateien

- Quiz: höchstens 500 Fragen beim Einlesen, der Rest wird genannt. Zeilen über 5000 Zeichen werden ausgelassen und genannt. Dateien bleiben bei höchstens 2 MB.
- Ein verändertes Quiz mit mehr als 500 Fragen oder 50 Antworten öffnet sich. Die Leiste zeigt die ersten 500 Fragen und nennt die übrigen. „Prüfen“ meldet zu viele Antworten.
- Bilder im Quiz mit mehr als 8 Millionen Bildpunkten oder kaputten Daten werden nicht entpackt. PDF nennt sie statt abzubrechen.
- Nachhilfe: höchstens 1000 Übungen je Datei, Zeilen über 5000 Zeichen werden ausgelassen und genannt.
- Die CSV der eigenen Übungen läuft über `ExportZelle.Csv`. Beim Einlesen kommt derselbe Text zurück. Zeilenumbrüche in einer Übung werden dabei zu Leerzeichen.

## Im Datenmodell ergänzt

- Quiz: Reihenfolge, Schieberegler, Umfrage und Bilder. Neue Felder werden nur geschrieben, wenn sie benutzt sind. Ein altes Quiz wird Zeichen für Zeichen gleich gespeichert (Test).
- Nachhilfe: Liste „nochmal“, Einstufung, Entwürfe. Alte Dokumente laden und lassen sich weiter üben (Test).

## Geändertes Verhalten

- Der goldene Hauptknopf heißt „Prüfen“, solange eine Aufgabe zum Eintippen offen ist, sonst „Nächste Übung“.
- Zwei erzeugte Aufgaben hintereinander sind nie gleich.
- Beim Fachwechsel ohne Lernpfad für die Klasse springt das Programm auf die nächste passende Klasse und sagt es.
- Die HTML-Datei zeigt Punkte und Zeiten mit Komma.
- Gemeinsame Datei, ein Wert: Die gedämpfte Schriftfarbe im dunklen GNOME-Stil ist etwas heller (`OsStyles.cs`, `#9A9A9E` zu `#A6A6AA`). Vorher lag sie auf Karten bei 4,29:1. Das wirkt in allen Programmen dieses Stils.

## Alte Funktionen

Geprüft durch Abgleich aller Namen von Befehlen, Kürzeln und Bedienelementen gegen `main`. Keiner fehlt.

| Nachhilfe | Stand |
|---|---|
| Vier Vorlagen, Fach und Klasse, Lernpfad, Thema wählen | vorhanden |
| Nächste Übung, Prüfen, Hinweis, Lösungsweg zeigen samt Tastenkürzeln | vorhanden |
| Runde mit fünf Aufgaben, Stufen, Wiederholungsplan, „Heute wiederholen“ | vorhanden |
| Eigene Übung anlegen, Übungen einlesen, CSV | vorhanden |
| In Karteikarten übernehmen | vorhanden |
| Sokratischer Modus, KI erklärt das Thema, KI fragen | vorhanden |
| Arbeitsblatt ODT und DOCX, Rechtsklick am Thema | vorhanden |

| Quiz | Stand |
|---|---|
| Drei Vorlagen, fünf bisherige Fragearten, Art wechseln | vorhanden |
| Duplizieren, nach oben, nach unten, löschen, Rechtsklick-Menü, Kürzel | vorhanden |
| Zeit und Punkte je Frage, Zeit je Quiz, Bestehensgrenze, Mischen, Tempo-Bonus, Erklärung | vorhanden |
| Spielen, Auswertung, Prüfen | vorhanden |
| Laden aus Text und GIFT, aus und in Karteikarten, Text für die KI | vorhanden |
| HTML, PDF, GIFT, Text | vorhanden |

| Kurse | Stand |
|---|---|
| Alle Funktionen | Code unverändert |

Weggefallen: keine.

## Tests

Alle Läufe nach dem Einmischen, kein Volltest:

| Lauf | Ergebnis |
|---|---|
| Kern: T-0829 (a, a2, b, d), T-0779, T-0782, T-0798, Vorbilder, Kataloge, keine festen Namen, CSV-Export | 208 bestanden, 1 übersprungen, 0 rot |
| Oberfläche: T-0829 (a, a2, b, d), T-0779, T-0782, Lernen, Export, Design, Übersicht, Systemstile | 342 bestanden, 3 übersprungen, 0 rot |
| davon T-0829d | 50 bestanden |
| Erkenner für Formularseiten (T-0828a), ohne Ausnahme für beide Programme | 5 bestanden |
| T-0779 FREMD, einzeln eingeschaltet: Chrome spielt HTML-Quiz und Kurs, 7-Zip, pdftotext, qpdf | bestanden |

Übersprungen sind Tests, die eine Umgebungsvariable brauchen: Belegdateien zu T-0782, T-0779 FREMD (oben einzeln gelaufen) und zwei Läufe mit echter lokaler KI. Die echte KI ist damit nicht neu geprüft.

Im Browser geprüft (Handybreite 375 Punkte): Live-Seite und HTML-Datei mit allen acht Fragearten durchgespielt, keine Fehler in der Konsole. Dabei gefunden und behoben: „1 Punkte“, Punkt statt Komma, fehlender Zahlenbereich am Schieberegler der Live-Seite.

Bilder angesehen: beide Programme leer und mit Inhalt, in Trendo dunkel und hell, Windows, Mac und GNOME, bei 1600 × 1000 und 1280 × 800.

Öffnungszeit, gemessen vor dem Einmischen mit je acht Wechseln im Testfenster auf ausgelastetem Rechner: Quiz 76 bis 161 ms (Mitte rund 95), Nachhilfe 103 bis 162 ms (Mitte rund 125). Einzelne Wechsel liegen also über 150 ms. Im echten Fenster ist nicht gemessen.

## Grenzen

- Das Live-Spiel lief mit zwei Teilnehmenden über echtes HTTP, aber nur auf 127.0.0.1. Echte Handys im WLAN und die Windows-Firewall sind nicht geprüft.
- Die Verbindung im Heimnetz ist nicht verschlüsselt. Übertragen werden Spielname, Fragen und Antworten.
- Vorlesen und Sprechen sind mit ersetzter Stimme und ersetztem Mikrofon getestet, nicht mit echtem Ton. Sprechen geht nur bei Aufgaben zum Eintippen. Antwortknöpfe werden nicht vorgelesen.
- Außer in Mathe gibt es nicht für jede Klasse Themen: Deutsch 1 bis 8, Englisch 3 bis 8, Sachkunde 2 bis 5, Erdkunde 3 bis 8, Physik und Chemie 7 bis 10.
- Moodle (GIFT) kennt weder Reihenfolge noch Umfrage. Der Export nennt die ausgelassenen Fragen.
- Der Lernbericht nennt Übungstage, aber keine Übungszeit, weil die Zeit nicht gemessen wird.
- Ton und Video in Fragen, Teamspiel und Spielen über das Internet gibt es nicht.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0829d
- Verwendete Sprachen: C#, dazu JavaScript in der erzeugten HTML-Datei und der Live-Seite
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Bestandsprojekt in C# und Avalonia, kein rechenintensiver Teil
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: keine Leistungsverbesserung beansprucht
- Offene Probleme: siehe Grenzen
