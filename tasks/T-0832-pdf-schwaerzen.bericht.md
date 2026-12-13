# T-0832 – PDF: Schwärzen, Reste alter Seiten, Verschlüsselung, präparierte Dateien

Zweig `claude/T-0832-pdf-schwaerzen`, Ausgangspunkt `origin/main` (502adb14, 0.9.147). Keine neuen Pakete, kein fremder Code.

## Auf main betroffen

Jeder Befund wurde mit Tests am unveränderten main-Stand nachgestellt, bevor die Korrektur entstand. Alle vier betreffen die veröffentlichte Version 0.9.147.

| Befund | main | Nachweis am alten Stand | jetzt |
|---|---|---|---|
| B1 Balken an falscher Stelle | betroffen | Alle Fälle mit CropBox ungleich MediaBox rot (13 von 24 Lagen, dazu das Ziehen mit der Maus), auch gedreht, geerbt und mit UserUnit. Nur Drehung oder nur verschobener Ursprung war schon richtig | behoben |
| B2 Reste entfernter Seiten | betroffen | Formularwerte, Notizen und ganze Seiten blieben beim Schwärzen, Löschen und Teilen unsichtbar in der Datei | behoben |
| B5 Verschlüsselung direkt im Trailer (MuPDF) | betroffen | RC4 und AES-256: Datei galt als ungeschützt. „Passwort entfernen“ meldete auch ohne Schutz Erfolg | behoben, beide Arten werden richtig gelesen, falsches Passwort wird abgelehnt |
| B6 Präparierte PDF beendet Trendo | betroffen | Stapelüberlauf, der Testprozess stürzte ab | behoben, zwölf Fallen werden vorher erkannt |

Beim Nachprüfen kam ein weiterer Weg zu B6 dazu: PDFsharp behandelt eine Datei mit PDF-Kennung als PDF, auch wenn sie „logo.png“ heißt. Foto im Briefkopf, Rechnungslogo, Einladungsbild und Unterschrift konnten Trendo so ebenfalls beenden. Das ist an allen 23 Aufrufstellen im Kern geschlossen.

## Was geändert ist

- `PdfOeffner` ist der einzige Weg, eine fremde PDF mit PDFsharp zu öffnen. Er prüft Verschachtelung, Querverweis-Kette, Objektströme, Längenangaben, Seitenbaum und Formularfelder, bevor PDFsharp ihnen folgt. Ein Test sucht im Quelltext nach Wegen daran vorbei.
- `PdfUebernahme` übernimmt einzelne Seiten. Verweise auf andere Seiten, fremde Anmerkungen, Feldbaum und Dokumentstruktur werden vorher gelöst, Schriften und Bilder auf das beschränkt, was die Seite benutzt. Interne Links, deren Zielseite mitkommt, zeigen auf die neue Seite. Das gilt für Zusammenfügen, Seiten auswählen, Teilen, Ordnen („Trendo PDF“ und PDF-Werkstatt), Schwärzen, Bewerbungsmappe und „PDF“ unter Dokumente.
- `SchreibenGeprueft` öffnet das Ergebnis vor dem Ablegen noch einmal. Es muss so viele Seitenobjekte wie sichtbare Seiten haben, keine Anmerkung ohne Seite, keine ältere Fassung, und geschwärzte Seiten dürfen nur aus einem Bild bestehen. Datenströme, die nur zur geschwärzten Seite gehörten, dürfen nicht vorkommen. Schlägt eine Prüfung fehl, gibt es keine Datei und eine Meldung. „Der Text darunter ist entfernt“ erscheint nur danach.
- Bearbeiten (Notiz, Markierung, Drehen, Wasserzeichen …) schreibt über eine Zwischendatei. Bei einem Fehler bleibt eine vorhandene Datei erhalten.
- Das alte Formular-Ausfüllen unter Dokumente lehnt geschützte PDFs ab. Es hätte den Schutz unbemerkt beschädigt.

## Tests

Rot am unveränderten main-Stand: 11 von 14 Kerntests, die präparierte Datei (Absturz des Testprozesses) und 14 von 25 Tests in der App.

Grün nach der Korrektur:
- Kern, neue Tests `T0832`: 30 von 30.
- Kern, gezielt (PDF, Büro, Rechnungen, Formulare, KI-Dokumente u. a.): 494 Tests, 486 grün, 8 übersprungen (Werkzeuge fehlen auf diesem PC).
- App, gezielt (neue Tests, PDF, Formulare, KI-Dokumente, Bewerbung, Verträge, Karten, Bedienungs-Prüfung, `T0828a`): 139 Tests, 137 grün, 2 übersprungen (Chrome erzeugte kein PDF, Werkzeug fehlt). Zwei davon waren im Sammellauf rot und wurden einzeln grün nachgeholt: eine geänderte Meldung („keine lesbare PDF“) ist zurückgestellt, und „Briefe: Als PDF“ wartete unter Last zu kurz und wartet jetzt auf das Ergebnis.

Zusätzlich 23 fremde PDFs dieses PCs und vier mit MuPDF erzeugte (Anmerkungen, Formular, Anlagen, Objektströme, zwei davon geschützt) durch „Seiten auswählen“ geschickt und jede Seite (höchstens 40 je Datei) mit MuPDF verglichen. Die 23 fremden sehen gleich aus, bei den vier erzeugten fehlen genau die Feldwerte (siehe „Offen“). Bei einer davon liefert die Textentnahme Aufzählungspunkte als anderes Zeichen, der alte Stand tut das ebenso.

## Offen

- **Formularfelder verlieren beim Herauslösen ihre Ausfüllbarkeit.** Eingetragene Werte sind danach in Trendo nicht mehr zu sehen. Das ist auf main genauso (mit Test nachgestellt) und wird in Schritt 2 (B3) behoben, ebenso Lesezeichen und Anlagen.
- Verschlüsselte PDFs mit gepackten Objekten lassen sich nicht vorab prüfen. Sie werden mit großem Stapel (256 MB) gelesen und danach geprüft. Eine Falle mit 50.000 Ebenen wird so abgelehnt, für extrem größere gibt es keinen Nachweis.
- Bewusste Grenzen: über 2 GB, mehr als 256 MB entpackte Objektströme, 100 Ebenen Verschachtelung, 100.000 Seiten.
- Kein Volltest.

```
ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, PDF-Kern
- Sprachen: C#
- Rust eingesetzt: NEIN
- Grund der Sprachwahl: Korrektur in bestehendem C#-Code rund um PDFsharp
- Tests: siehe oben
- Gemessene Verbesserungen: keine Leistungsarbeit
- Offene Probleme: siehe „Offen“
```
