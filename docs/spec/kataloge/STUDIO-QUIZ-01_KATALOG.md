# STUDIO-QUIZ-01 – Quiz erstellen: Funktionskatalog

Funktionen nach den Vorbildern Kahoot! und Moodle-Test/GIFT (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/quiz-kahoot-moodle.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| QZ-01 | Fragearten Auswahl, Mehrfach, Wahr/Falsch, Lückentext, Zuordnen | Kahoot!, Moodle | umgesetzt | alle fünf Typen angelegt und gespielt | T0779QuizKurse_Ui |
| QZ-02 | Bewertung je Fragetyp mit Abzug, Tippfehler-Toleranz, anteilig | Moodle-Test | umgesetzt | Zahlen und kurze Wörter ohne Toleranz | T0779QuizKurseTests |
| QZ-03 | Spielmodus mit Zeit, Punkten, Tempo-Bonus, Auswertung | Kahoot! | umgesetzt | Zeitlimit läuft ab; Prozent ohne Bonus | T0779QuizKurseTests, T0779QuizKurse_Ui |
| QZ-04 | Fragen und Antworten mischen (gleicher Startwert, gleiche Reihenfolge) | Moodle-Test | umgesetzt | Reihenfolge mit Startwert | T0779QuizKurseTests |
| QZ-05 | Prüfen vor der Ausgabe | – | umgesetzt | fehlende Antwort, Lücke, doppelte Zuordnung, Zeit | T0779QuizKurseTests |
| QZ-06 | Duplizieren, verschieben, löschen, Rückgängig, Rechtsklick | – | umgesetzt | Rechtsklick duplizieren/löschen + Rückgängig | T0779QuizKurse_Ui |
| QZ-07 | GIFT ein und aus (auch fremde Dateien) | Moodle GIFT | umgesetzt | Escapes, Prozente, {T}, Kurzantwort | T0779QuizKurseTests, T0779QuizKurse_Ui |
| QZ-08 | HTML-Quiz zum Weitergeben, ohne fremde Quellen | Kahoot! Teilen | umgesetzt | Chrome spielt das Quiz (Fremdprüfung) | T0779QuizKurseTests, T0779_Fremd |
| QZ-09 | PDF zum Ausdrucken mit Lösungsblatt | – | umgesetzt | PDFium liest Fragen und Lösungen | T0779QuizKurse_Ui |
| QZ-10 | Aus Karteikarten und in Karteikarten | – | umgesetzt | CSV-Karten werden Auswahlfragen | T0779QuizKurse_Ui |
| QZ-11 | KI macht Fragen aus einem Text (Vorschau, ein Rückgängig-Schritt) | Kahoot! KI-Generator | umgesetzt | Original unverändert bis „Ja“ | T0779QuizKurse_Ui |
| QZ-12 | Fragearten Reihenfolge (Puzzle) und Schieberegler | Kahoot! Puzzle, Slider | offen | – | – |
| QZ-13 | Umfrage ohne richtige Antwort | Kahoot! Poll | offen | – | – |
| QZ-14 | Bilder in Fragen und Antworten | Kahoot! | offen | – | – |
| QZ-15 | Live-Spiel für Gruppen mit Beitrittscode und Bestenliste | Kahoot! Live | offen | – | – |
