# Vorbild-Analyse Eigene KI trainieren: Teachable Machine, MediaPipe Model Maker, Hugging Face AutoTrain (Clean-Room)

- Programme: „Eigene KI trainieren“
- Vorbilder: Google Teachable Machine (Klassen mit Beispielen anlegen, trainieren, ausprobieren, exportieren – für Bild, Ton, Pose), MediaPipe/TensorFlow Lite Model Maker (Textklassifikator mit Training, Prüfung auf Testdaten, Export), Hugging Face AutoTrain (Textklassifikation aus CSV/JSONL, Kennzahlen Genauigkeit, Präzision, Trefferquote, F1)
- Werkzeug: Funktionsumfang aus öffentlicher Doku; kein fremder Code, keine fremden Modelle. Trendo nutzt einen eigenen Naive-Bayes-Klassifikator. Quellen: https://teachablemachine.withgoogle.com/train, https://ai.google.dev/edge/mediapipe/solutions/customization/text_classifier, https://huggingface.co/docs/autotrain/en/tasks/text_classification_regression (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-TRAIN-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Beispiele je Kategorie eintragen oder als CSV einlesen (Kopfzeile, Anführungszeichen); Hinweise bei zu wenigen Beispielen
- ✓ Training auf diesem Rechner mit fester Aufteilung Lernen/Prüfen (Prüfanteil und Startwert einstellbar)
- ✓ Ehrliche Auswertung: Genauigkeit, Verwechslungstabelle, Präzision und Trefferquote je Kategorie; Auswertung als Markdown
- ✓ Ausprobieren mit Sicherheit; Änderung der Beispiele verlangt neues Training
- ✓ Modell als JSON speichern und wieder laden
- ✓ Stapel: CSV oder ganzen Ordner einordnen, mit Fortschritt und Abbrechen; Vorhersagen als CSV (Formeln entschärft)
- ✗ Bilder, Töne oder Körperhaltungen klassifizieren (Teachable Machine)
- ✗ Vortrainiertes Sprachmodell feinjustieren (AutoTrain/Model Maker)
- ✓ Kennzahl F1 je Kategorie
- ✓ Kreuzvalidierung und Einstellen der Lernparameter in der Oberfläche
- ✗ Export in ein verbreitetes Modellformat (z. B. ONNX oder TFLite) zur Nutzung außerhalb von Trendo
- ✓ Nachlernen aus Fehlern: falsch eingeordnete Texte mit einem Klick als neues Beispiel übernehmen

## Bedienkonzept
Drei Spalten von links nach rechts: Kategorien als Karten mit ihren Beispielen (tippen, einfügen, ziehen, Dateien ablegen) → Training mit Fortschritt, Abbrechen und aufklappbaren Einstellungen → Ausprobieren mit Balken je Kategorie und der Güte auf zurückgehaltenen Beispielen. Schmal stehen die Spalten untereinander.

## Nächste Schritte
1. Export in ein offenes Format
2. Bilder als zweite Datenart (mit lokalem Merkmalsmodell)
