# STUDIO-TRAIN-01 – Eigene KI trainieren: Funktionskatalog

Funktionen nach den Vorbildern (Teachable Machine, MediaPipe Model Maker, Hugging Face AutoTrain – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/ki-trainieren-teachablemachine-autotrain.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| TR-01 | Beispiele je Kategorie eintragen, CSV einlesen, Hinweise bei zu wenigen Beispielen | Teachable Machine, AutoTrain CSV | umgesetzt | Kopfzeile, Anführungszeichen, Hinweise | KreativKits3Tests, KreativStudios3_Ui |
| TR-02 | Training lokal (Naive Bayes) mit fester Lern-/Prüfaufteilung | Model Maker | umgesetzt | Lehrbuch-Beispiel ergibt erwartete Wahrscheinlichkeit; Aufteilung je Kategorie | KreativKits3Tests |
| TR-03 | Genauigkeit, Verwechslungstabelle, Präzision und Trefferquote | AutoTrain-Kennzahlen | umgesetzt | Werte von Hand nachgerechnet | KreativKits3Tests, KreativStudios3_Ui |
| TR-04 | Ausprobieren mit Sicherheit; Änderung verlangt neues Training | Teachable Machine Preview | umgesetzt | Hinweis nach Änderung | KreativStudios3_Ui |
| TR-05 | Modell speichern und laden (JSON) | Teachable Machine Export | umgesetzt | Rundlauf gleich | KreativKits3Tests, KreativStudios3_Ui |
| TR-06 | CSV oder Ordner einordnen mit Fortschritt und Abbrechen | – | umgesetzt | je Zeile Vorhersage + Sicherheit, Abbruch ohne Teilergebnis | T0740Tests, T0740_Ui |
| TR-07 | Vorhersagen als CSV, Formeln entschärft, Windows-1252 gelesen | – | umgesetzt | Umlaute, Hochkomma vor Formeln | T0740Tests, T0740Gegenpruefung_Ui |
| TR-08 | Auswertung als Markdown, Beispiele als CSV | – | umgesetzt | Exportdateien | KreativStudios3_Ui |
| TR-09 | Bilder, Töne, Körperhaltungen klassifizieren | Teachable Machine | offen | – | – |
| TR-10 | Vortrainiertes Sprachmodell feinjustieren; F1-Wert | AutoTrain, Model Maker | offen | – | – |
| TR-11 | Kreuzvalidierung und Lernparameter in der Oberfläche | AutoTrain-Parameter | offen | – | – |
| TR-12 | Export in offenes Modellformat (ONNX/TFLite) | Model Maker Export | offen | – | – |
| TR-13 | Falsch eingeordnete Texte als Beispiel nachlernen | – | offen | – | – |
