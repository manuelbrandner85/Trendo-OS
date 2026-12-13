# STUDIO-QUIZ-01 – Quiz erstellen: Funktionskatalog

Funktionen nach den Vorbildern Kahoot! und Moodle-Test/GIFT (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/quiz-kahoot-moodle.md`), Stand 13.12.2026.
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
| QZ-12 | Fragearten Reihenfolge (Puzzle) und Schieberegler | Kahoot! Puzzle, Slider | umgesetzt | richtige Plätze zählen anteilig, Spielraum und Einheit; mit der Maus gespielt; GIFT kennt keine Reihenfolge, das wird gemeldet | T0829dQuizTests, T0829dQuiz_Ui |
| QZ-13 | Umfrage ohne richtige Antwort | Kahoot! Poll | umgesetzt | nie Punkte, nicht gemischt, nicht nach GIFT | T0829dQuizTests, T0829dQuiz_Ui |
| QZ-14 | Bilder in Fragen und Antworten | Kahoot! | umgesetzt | verkleinert im Quiz gespeichert, in HTML und PDF; kaputte und riesige Dateien abgelehnt. Antworten nur aus einem Bild heißen überall „Bild A“, „Bild B“; GIFT und Text enthalten nur diesen Namen, die fehlenden Bilder werden gemeldet | T0829dQuizTests, T0829dQuiz_Ui, T0829d2Tests, T0829d2_Ui |
| QZ-15 | Live-Spiel für Gruppen mit Beitrittscode und Bestenliste | Kahoot! Live | umgesetzt | nur im Heimnetz, nur nach Freigabe; im Test 30 Beitritte über echtes HTTP auf 127.0.0.1. Bilder lädt jedes Gerät einmal je Frage. Mit echten Handys im WLAN noch nicht geprüft | T0829dQuizTests, T0829dQuiz_Ui, T0829d2Tests, T0829d2_Ui |
| QZ-16 | Editor mit Fragenleiste, Bühne und Einstellungen; Schreiben direkt auf der Bühne | Kahoot! Editor | umgesetzt | ziehen, kopieren, löschen; offener Text bleibt bei Speichern, Export, Dokumentwechsel und Schließen | T0829dQuiz_Ui |
