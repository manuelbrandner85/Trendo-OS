# Vorbild-Analyse Programmieren lernen: Exercism, Codecademy, freeCodeCamp, Scratch (Clean-Room)

- Programme: „Programmieren lernen“
- Vorbilder: Exercism (Python-Track mit Konzepten, Test-Runner ohne Netz, Mentoring; Plattform AGPL-3.0 – nur Vorbild), Codecademy (Erklärtext, Editor und Ausgabe nebeneinander, KI-Hinweise), freeCodeCamp (Aufgaben gegen eine Testsammlung), Scratch (Blöcke für Einsteiger)
- Werkzeug: Funktionsumfang nur aus öffentlicher Doku und Produktseiten beschrieben; kein fremder Code, keine fremden Aufgaben, Texte oder Symbole. Ausführliche Anforderungen mit Prüfungen: `docs/nachbau/programmieren-lernen/anforderungen.md`. Quellen: https://exercism.org/tracks/python, https://exercism.org/docs/building/tooling/test-runners/interface, https://www.codecademy.com/resources/blog/new-learning-environment-platform-features, https://www.freecodecamp.org/news/freecodecamp-turns-10-major-curriculum-updates, https://scratchfoundation.org (abgerufen 12.12.2026). Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Lernpfad aus Konzepten: neun eigene Python-Aufgaben in sieben Konzepten, die nächste Aufgabe wird nach der gelösten frei
- ✓ Echte Tests je Aufgabe (unittest) mit Ergebnis je Test: Name, bestanden/fehlgeschlagen/Fehler/Zeitgrenze, Meldung und gekürzte Ausgabe
- ✓ Abgeschotteter Lauf: kein Netz (auch nicht Loopback), nur der eigene Arbeitsordner beschreibbar, Zeitgrenze 10 s, ein Prozess
- ✓ Fehlermeldungen in einem verständlichen Satz (Syntax, Einrückung, Namen, Import)
- ✓ Hinweise in Stufen ohne Lösung; KI-Hinweis als Vorschlag mit Vorschau und einem Rückgängig-Schritt, fertiger Code wird abgelehnt
- ✓ Bewertet wird nur durch die Tests – die KI ändert weder Code noch Fortschritt
- ✓ Fortschritt je Aufgabe (gelöst, Versuche, Balken), Startcode zurücksetzen mit Rückgängig
- ✓ Lösung mit Tests als .py ausgeben (läuft im System-Python), eigene .py-Datei öffnen oder ablegen
- ✓ Kinderprofil: KI-Hinweise nur über die lokale KI, nie an Claude
- ✗ Block-Programmierung für Einsteiger (Scratch-Art)
- ✗ Weitere Sprachen (z. B. JavaScript, C#) und mehr Aufgaben je Konzept (Exercism hat dutzende Konzepte)
- ✗ Programme mit Eingabe (input) in einer Konsole
- ✗ Lösungen anderer ansehen bzw. Rückmeldung einer Mentorin (bei Exercism Kern der Plattform; in Trendo bewusst ohne Konten)

## Bedienkonzept
Links der Lernpfad (Konzepte mit Aufgaben, gesperrte grau), in der Mitte Aufgabentext, Editor mit Python-Farben und darunter das Testergebnis je Test, rechts Hinweise und Fortschritt. „Tests ausführen“ (F5) ist der Hauptknopf.

## Nächste Schritte
1. Programme mit Eingabe: eingebaute Konsole für input() im abgeschotteten Lauf
2. Block-Editor für Einsteiger, der denselben Python-Code erzeugt
3. Zweite Sprache (JavaScript) und mehr Aufgaben je Konzept
