# KI-Modelle vergleichen – Umsetzungsstand

Studio: KI-Modelle vergleichen (STUDIO-MODELS-01) · Bereich: KI & Automatik · Seite: `modelle-vergleichen-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| MV-01 | KI-Quellen finden und mehrere Modelle wählen; fehlende Quelle ohne Absturz | Implementiert | `KreativStudios3_Ui` |
| MV-02 | Antworten gemischt und verdeckt, Reihenfolge je Blindfrage neu ausgelost und mit der Runde gespeichert | Implementiert | `T0829b2Tests, T0829b2Arena_Ui` |
| MV-03 | Sterne 1–5, Aufdecken erst nach allen Sternen (zuschaltbar, alte Vergleiche behalten sie) | Implementiert | `KreativKits3Tests, KreativStudios3_Ui, T0829bArena_Ui` |
| MV-04 | Dauer und Wörter je Sekunde je Antwort | Implementiert | `KreativKits3Tests` |
| MV-05 | Ergebnistabelle mit Schnitt und Siegen | Implementiert | `KreativKits3Tests` |
| MV-06 | Bericht (.md) und Rohdaten (.csv), verdeckte Runden bleiben verdeckt | Implementiert | `KreativKits3Tests, T0829b2Tests` |
| MV-07 | Fragenreihe aus CSV/TXT an jedes Modell, Fehler je Frage | Implementiert | `ModelBatchTests, ModelsBatch_Ui` |
| MV-08 | Fragenreihe abbrechen und fortsetzen | Implementiert | `ModelBatchTests, ModelsBatch_Ui` |
| MV-09 | Gemeinsame Anweisung an alle Modelle | Implementiert | `T0829bArena_Ui` |
| MV-10 | Rangliste nach Elo-Art aus Paarvergleichen | Implementiert | `T0829bTests, T0829bArena_Ui` |
| MV-11 | Mehrrunden-Gespräch nebeneinander | Implementiert | `T0829bTests, T0829bArena_Ui, T0829b2Arena_Ui` |
| MV-12 | Temperatur und Länge je Modell; Musterantwort-Vergleich | In Arbeit | `T0829bTests, T0829bArena_Ui` |
| MV-13 | Bilder als Teil der Frage | Implementiert | `T0829bArena_Ui` |
| MV-14 | Antworten nebeneinander, laufend eintreffend, Abbrechen ohne Übernahme | Implementiert | `T0829bArena_Ui` |
| MV-15 | Abstimmen: A besser, B besser, gleich gut, beide schlecht; danach Namen | Implementiert | `T0829bTests, T0829bArena_Ui` |
| MV-16 | Verlauf der Vergleiche; offen oder blind | Implementiert | `T0829bArena_Ui, T0829b2Arena_Ui` |
| MV-17 | Große Modelle nacheinander laden, wenn der Grafikspeicher nicht für beide reicht | Implementiert | `T0829bTests, T0829bArena_Ui` |

0 von 17 Funktionen getestet.
