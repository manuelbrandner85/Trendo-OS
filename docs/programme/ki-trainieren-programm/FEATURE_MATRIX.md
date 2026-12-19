# Eigene KI trainieren – Funktionsmatrix

Studio: Eigene KI trainieren (STUDIO-TRAIN-01) · Bereich: KI & Automatik · Seite: `ki-trainieren-programm` · Stand: 0.9.154 (Stand 8272234)

Quelle: `docs/spec/kataloge/STUDIO-TRAIN-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| TR-01 | Beispiele je Kategorie eintragen, CSV einlesen, Hinweise bei zu wenigen Beispielen | Vorhanden | umgesetzt |
| TR-02 | Training lokal (Naive Bayes) mit fester Lern-/Prüfaufteilung | Vorhanden | umgesetzt |
| TR-03 | Genauigkeit, Verwechslungstabelle, Präzision und Trefferquote | Vorhanden | umgesetzt |
| TR-04 | Ausprobieren mit Sicherheit; Änderung verlangt neues Training | Vorhanden | umgesetzt |
| TR-05 | Modell speichern und laden (JSON) | Vorhanden | umgesetzt |
| TR-06 | CSV oder Ordner einordnen mit Fortschritt und Abbrechen | Vorhanden | umgesetzt |
| TR-07 | Vorhersagen als CSV, Formeln entschärft, Windows-1252 gelesen | Vorhanden | umgesetzt |
| TR-08 | Auswertung als Markdown, Beispiele als CSV | Vorhanden | umgesetzt |
| TR-09 | Bilder, Töne, Körperhaltungen klassifizieren | Noch zu entwickeln | offen |
| TR-10 | Vortrainiertes Sprachmodell feinjustieren; F1-Wert | Teilweise vorhanden | teilweise |
| TR-11 | Kreuzvalidierung und Lernparameter in der Oberfläche | Vorhanden | umgesetzt |
| TR-12 | Export in offenes Modellformat (ONNX/TFLite) | Noch zu entwickeln | offen |
| TR-13 | Falsch eingeordnete Texte als Beispiel nachlernen | Vorhanden | umgesetzt |
| TR-14 | Drei Spalten Beispiele, Training, Ausprobieren; schmal untereinander | Vorhanden | umgesetzt |
| TR-15 | Kategorien anlegen, umbenennen, löschen; Beispiele zwischen Kategorien ziehen | Vorhanden | umgesetzt |
| TR-16 | TXT, CSV oder Ordner auf eine Kategorie ziehen | Vorhanden | umgesetzt |
| TR-17 | Trainingsfortschritt mit Abbrechen; altes Modell bleibt bei Abbruch | Vorhanden | umgesetzt |

## Werkzeuge der Oberfläche
- Trainieren (Training)
- Kategorie hinzufügen (Training)
- Beispiel hinzufügen (Training)
- CSV importieren … (Training)
- Modell laden … (Modell)
- CSV einordnen … (Anwenden)
- Ordner einordnen … (Anwenden)
- Vorhersagen speichern … (Anwenden)
- Modell (.json) (Exportieren)
- Auswertung (.md) (Exportieren)
- Vorhersagen (.csv) (Exportieren)
- Beispiele (.csv) (Exportieren)
