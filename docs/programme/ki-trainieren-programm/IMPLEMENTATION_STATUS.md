# Eigene KI trainieren – Umsetzungsstand

Studio: Eigene KI trainieren (STUDIO-TRAIN-01) · Bereich: KI & Automatik · Seite: `ki-trainieren-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| TR-01 | Beispiele je Kategorie eintragen, CSV einlesen, Hinweise bei zu wenigen Beispielen | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| TR-02 | Training lokal (Naive Bayes) mit fester Lern-/Prüfaufteilung | Implementiert | `KreativKits3Tests, T0829b2Tests` |
| TR-03 | Genauigkeit, Verwechslungstabelle, Präzision und Trefferquote | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| TR-04 | Ausprobieren mit Sicherheit; Änderung verlangt neues Training | Implementiert | `KreativStudios3_Ui` |
| TR-05 | Modell speichern und laden (JSON) | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| TR-06 | CSV oder Ordner einordnen mit Fortschritt und Abbrechen | Implementiert | `T0740Tests, T0740_Ui` |
| TR-07 | Vorhersagen als CSV, Formeln entschärft, Windows-1252 gelesen | Implementiert | `T0740Tests, T0740Gegenpruefung_Ui` |
| TR-08 | Auswertung als Markdown, Beispiele als CSV | Implementiert | `KreativStudios3_Ui, T0829b2Train_Ui` |
| TR-09 | Bilder, Töne, Körperhaltungen klassifizieren | Geplant | `–` |
| TR-10 | Vortrainiertes Sprachmodell feinjustieren; F1-Wert | In Arbeit | `T0829bTests` |
| TR-11 | Kreuzvalidierung und Lernparameter in der Oberfläche | Implementiert | `T0829bTests, T0829bTrain_Ui` |
| TR-12 | Export in offenes Modellformat (ONNX/TFLite) | Geplant | `–` |
| TR-13 | Falsch eingeordnete Texte als Beispiel nachlernen | Implementiert | `T0829bTrain_Ui` |
| TR-14 | Drei Spalten Beispiele, Training, Ausprobieren; schmal untereinander | Implementiert | `T0829bTrain_Ui` |
| TR-15 | Kategorien anlegen, umbenennen, löschen; Beispiele zwischen Kategorien ziehen | Implementiert | `T0829bTests, T0829bTrain_Ui` |
| TR-16 | TXT, CSV oder Ordner auf eine Kategorie ziehen | Implementiert | `T0829bTrain_Ui, T0829b2Tests, T0829b2Train_Ui` |
| TR-17 | Trainingsfortschritt mit Abbrechen; altes Modell bleibt bei Abbruch | Implementiert | `T0829bTests, T0829bTrain_Ui` |

0 von 17 Funktionen getestet.
