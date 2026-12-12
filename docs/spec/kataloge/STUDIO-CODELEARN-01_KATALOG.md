# STUDIO-CODELEARN-01 – Programmieren lernen: Funktionskatalog

Funktionen nach den Vorbildern Exercism, Codecademy, freeCodeCamp und Scratch (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/programmieren-lernen-exercism-codecademy.md`, Anforderungen `docs/nachbau/programmieren-lernen/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| PL-01 | Lernpfad aus Konzepten, nächste Aufgabe nach gelöster Vorgängerin frei | Exercism Track | umgesetzt | Freischaltung über die Voraussetzung | T0782_CodeLernen, T0782Lernen_Ui |
| PL-02 | Echte Tests je Aufgabe mit Ergebnis je Test (Status, Meldung, Ausgabe) | Exercism Test-Runner, freeCodeCamp | umgesetzt | Startcode fällt durch, richtige Lösung besteht | T0782_CodeLernen, T0782Lernen_Ui |
| PL-03 | Abgeschotteter Lauf ohne Netz, nur Arbeitsordner beschreibbar | Exercism (ohne Netz) | umgesetzt | Verbindung und Schreiben außerhalb scheitern | T0782_CodeLernen |
| PL-04 | Zeitgrenze und nur ein Prozess | Exercism | umgesetzt | Endlosschleife endet als Zeitgrenze | T0782_CodeLernen, T0782Lernen_Ui |
| PL-05 | Fehlermeldungen in einem verständlichen Satz | Exercism (error) | umgesetzt | Syntaxfehler mit Satz, Pfade gekürzt | T0782_CodeLernen, T0782Lernen_Ui |
| PL-06 | Hinweise in Stufen ohne Lösung | Exercism Hints | umgesetzt | zwei Hinweise je Aufgabe nacheinander | T0782_CodeLernen |
| PL-07 | KI-Hinweis mit Vorschau, ein Rückgängig-Schritt; fertiger Code abgelehnt | Codecademy KI-Hinweise | umgesetzt | Code-Block und Link abgelehnt | T0782Lernen_Ui, T0782_CodeLernen |
| PL-08 | Bewertung nur durch Tests, KI ändert Code und Stand nicht | Exercism | umgesetzt | Versuche/gelöst nach KI-Hinweis unverändert | T0782Lernen_Ui |
| PL-09 | Fortschritt je Aufgabe, Versuche, Startcode zurücksetzen | freeCodeCamp | umgesetzt | Balken und Statuszeile nach grünem Lauf | T0782Lernen_Ui |
| PL-10 | Lösung mit Tests als .py, eigene .py öffnen oder ablegen | Exercism (lokal arbeiten) | umgesetzt | Export läuft im System-Python; Ablegen ersetzt Code | T0782Lernen_Ui, T0784CodeLernenImportTests |
| PL-11 | Kinderprofil: KI nur lokal, nie an Claude | – | umgesetzt | auch mit „Claude ohne Klicks“ lehnt die Studio-Leiste ab | T0782Gegenpruefung_Ui |
| PL-12 | Block-Programmierung für Einsteiger | Scratch | offen | – | – |
| PL-13 | Weitere Sprachen und mehr Aufgaben je Konzept | Exercism | offen | – | – |
| PL-14 | Programme mit Eingabe (Konsole) | Codecademy Terminal | offen | – | – |
| PL-15 | Lösungen anderer ansehen, Rückmeldung einer Mentorin | Exercism Mentoring | offen | – | – |
