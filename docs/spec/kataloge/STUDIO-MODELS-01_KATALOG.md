# STUDIO-MODELS-01 – KI-Modelle vergleichen: Funktionskatalog

Funktionen nach den Vorbildern (LMArena/Chatbot Arena – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/modelle-vergleichen-lmarena.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| MV-01 | KI-Quellen finden und mehrere Modelle wählen; fehlende Quelle ohne Absturz | LMArena Side-by-Side | umgesetzt | fehlende Quelle ohne Absturz | KreativStudios3_Ui |
| MV-02 | Antworten gemischt und verdeckt, Reihenfolge je Blindfrage neu ausgelost und mit der Runde gespeichert | LMArena Battle | umgesetzt (bis T-0829b vorhersagbar: fester Startwert) | jede Reihenfolge etwa gleich oft, kein Zusammenhang mit der vorigen Frage | T0829b2Tests, T0829b2Arena_Ui |
| MV-03 | Sterne 1–5, Aufdecken erst nach allen Sternen (zuschaltbar, alte Vergleiche behalten sie) | LMArena Abstimmung | umgesetzt | Aufdecken vorher abgelehnt | KreativKits3Tests, KreativStudios3_Ui, T0829bArena_Ui |
| MV-04 | Dauer und Wörter je Sekunde je Antwort | – | umgesetzt | 5 Wörter in 2 s = 2,5 | KreativKits3Tests |
| MV-05 | Ergebnistabelle mit Schnitt und Siegen | LMArena Leaderboard | umgesetzt | Schnitt und Siege der Tabelle | KreativKits3Tests |
| MV-06 | Bericht (.md) und Rohdaten (.csv), verdeckte Runden bleiben verdeckt | – | umgesetzt (bis T-0829b verrieten Dauer und Tempo im Bericht das Modell) | vor dem Aufdecken weder Quelle noch Dauer, Tempo oder Fehlertext; Stimmen stehen in den Rohdaten | KreativKits3Tests, T0829b2Tests |
| MV-07 | Fragenreihe aus CSV/TXT an jedes Modell, Fehler je Frage | – | umgesetzt | Import, Lauf, Tabelle, Export | ModelBatchTests, ModelsBatch_Ui |
| MV-08 | Fragenreihe abbrechen und fortsetzen | – | umgesetzt | Erhaltenes bleibt, nur Fehlendes wird gefragt | ModelBatchTests, ModelsBatch_Ui |
| MV-09 | Gemeinsame Anweisung an alle Modelle | LMArena (gleiche Bedingungen) | umgesetzt | jede Quelle bekommt dieselbe Anweisung | T0829bArena_Ui |
| MV-10 | Rangliste nach Elo-Art aus Paarvergleichen | LMArena Leaderboard | umgesetzt | Werte nachgerechnet, nur Blindstimmen wählbar, Hinweis unter 10 Vergleichen | T0829bTests, T0829bArena_Ui |
| MV-11 | Mehrrunden-Gespräch nebeneinander | LMArena Side-by-Side-Chat | umgesetzt | jede KI bekommt nur ihren eigenen Verlauf; eine Nachfrage zu einem älteren Gespräch bleibt dort (bis T-0829b landete sie im letzten) | T0829bTests, T0829bArena_Ui, T0829b2Arena_Ui |
| MV-12 | Temperatur und Länge je Modell; Musterantwort-Vergleich | – | teilweise | Regler gehen je Modell mit (Ersatzserver); Musterantwort fehlt | T0829bTests, T0829bArena_Ui |
| MV-13 | Bilder als Teil der Frage | LMArena Vision | umgesetzt | Bild nur an Bildmodelle auf diesem PC, nur für eine Frage | T0829bArena_Ui |
| MV-14 | Antworten nebeneinander, laufend eintreffend, Abbrechen ohne Übernahme | LMArena Battle | umgesetzt | erstes Stück sichtbar, Abbruch lässt die Frage stehen | T0829bArena_Ui |
| MV-15 | Abstimmen: A besser, B besser, gleich gut, beide schlecht; danach Namen | LMArena Battle | umgesetzt | Knopf und Alt+Ziffer, vorher kein Name sichtbar | T0829bTests, T0829bArena_Ui |
| MV-16 | Verlauf der Vergleiche; offen oder blind | LMArena Side-by-Side | umgesetzt | altes Gespräch öffnen, löschen, zurückholen; die Stimme deckt nur das eigene Gespräch auf | T0829bArena_Ui, T0829b2Arena_Ui |
| MV-17 | Große Modelle nacheinander laden, wenn der Grafikspeicher nicht für beide reicht | – | umgesetzt | 2 × 8 GB auf 12 GB, nie beide geladen (Ersatzserver) | T0829bTests, T0829bArena_Ui |
