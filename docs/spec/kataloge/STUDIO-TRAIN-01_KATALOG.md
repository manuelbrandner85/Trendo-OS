# STUDIO-TRAIN-01 – Eigene KI trainieren: Funktionskatalog

Funktionen nach den Vorbildern (Teachable Machine, MediaPipe Model Maker, Hugging Face AutoTrain – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/ki-trainieren-teachablemachine-autotrain.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| TR-01 | Beispiele je Kategorie eintragen, CSV einlesen, Hinweise bei zu wenigen Beispielen | Teachable Machine, AutoTrain CSV | umgesetzt | Kopfzeile, Anführungszeichen, Hinweise | KreativKits3Tests, KreativStudios3_Ui |
| TR-02 | Training lokal (Naive Bayes) mit fester Lern-/Prüfaufteilung | Model Maker | umgesetzt | Lehrbuch-Beispiel ergibt erwartete Wahrscheinlichkeit; Aufteilung je Kategorie; gleiche Texte stehen nie auf beiden Seiten | KreativKits3Tests, T0829b2Tests |
| TR-03 | Genauigkeit, Verwechslungstabelle, Präzision und Trefferquote | AutoTrain-Kennzahlen | umgesetzt | Werte von Hand nachgerechnet | KreativKits3Tests, KreativStudios3_Ui |
| TR-04 | Ausprobieren mit Sicherheit; Änderung verlangt neues Training | Teachable Machine Preview | umgesetzt | Hinweis nach Änderung | KreativStudios3_Ui |
| TR-05 | Modell speichern und laden (JSON) | Teachable Machine Export | umgesetzt | Rundlauf gleich | KreativKits3Tests, KreativStudios3_Ui |
| TR-06 | CSV oder Ordner einordnen mit Fortschritt und Abbrechen | – | umgesetzt | je Zeile Vorhersage + Sicherheit, Abbruch ohne Teilergebnis | T0740Tests, T0740_Ui |
| TR-07 | Vorhersagen als CSV, Formeln entschärft, Windows-1252 gelesen | – | umgesetzt | Umlaute, Hochkomma vor Formeln | T0740Tests, T0740Gegenpruefung_Ui |
| TR-08 | Auswertung als Markdown, Beispiele als CSV | – | umgesetzt | Exportdateien; Formeln entschärft, beim Einlesen kommen die Texte unverändert zurück, auch ähnliche wie „C++ lernen“ und „C# lernen“ | KreativStudios3_Ui, T0829b2Train_Ui |
| TR-09 | Bilder, Töne, Körperhaltungen klassifizieren | Teachable Machine | offen | – | – |
| TR-10 | Vortrainiertes Sprachmodell feinjustieren; F1-Wert | AutoTrain, Model Maker | teilweise | F1 je Kategorie vorhanden; Feinjustieren eines Sprachmodells fehlt | T0829bTests |
| TR-11 | Kreuzvalidierung und Lernparameter in der Oberfläche | AutoTrain-Parameter | umgesetzt | Durchgänge, Glättung, Füllwörter; Ergebnis nachgerechnet | T0829bTests, T0829bTrain_Ui |
| TR-12 | Export in offenes Modellformat (ONNX/TFLite) | Model Maker Export | offen | – | – |
| TR-13 | Falsch eingeordnete Texte als Beispiel nachlernen | – | umgesetzt | ein Klick legt das Beispiel an, nach neuem Training richtig erkannt | T0829bTrain_Ui |
| TR-14 | Drei Spalten Beispiele, Training, Ausprobieren; schmal untereinander | Teachable Machine | umgesetzt | Lage der Spalten | T0829bTrain_Ui |
| TR-15 | Kategorien anlegen, umbenennen, löschen; Beispiele zwischen Kategorien ziehen | Teachable Machine | umgesetzt | Maus, Esc, Mehrfachauswahl, Rückgängig | T0829bTests, T0829bTrain_Ui |
| TR-16 | TXT, CSV oder Ordner auf eine Kategorie ziehen | Teachable Machine | umgesetzt | Datei, CSV mit Kategorien, Ordner mit Unterordnern; Doppelte (genau derselbe Text in derselben Kategorie) und Übersprungenes mit Anzahl und Grund | T0829bTrain_Ui, T0829b2Tests, T0829b2Train_Ui |
| TR-17 | Trainingsfortschritt mit Abbrechen; altes Modell bleibt bei Abbruch | Teachable Machine | umgesetzt | Schritte zählen, Abbruch ohne Verlust | T0829bTests, T0829bTrain_Ui |
