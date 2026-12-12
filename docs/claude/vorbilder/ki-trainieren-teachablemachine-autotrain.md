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
- ✗ Vortrainiertes Sprachmodell feinjustieren (AutoTrain/Model Maker), Kennzahl F1
- ✗ Kreuzvalidierung und Einstellen der Lernparameter in der Oberfläche
- ✗ Export in ein verbreitetes Modellformat (z. B. ONNX oder TFLite) zur Nutzung außerhalb von Trendo
- ✗ Nachlernen aus Fehlern: falsch eingeordnete Texte mit einem Klick als neues Beispiel übernehmen

## Bedienkonzept
Links die Beispieltabelle (Text | Kategorie) mit „Beispiel hinzufügen“, rechts nach dem Training die Auswertung mit Verwechslungstabelle und das Ausprobierfeld. Menüband: Training, Modell, Anwenden (CSV/Ordner einordnen, Vorhersagen speichern). Rechts Prüfanteil, Startwert und eine kurze Erklärung, wie die KI lernt.

## Nächste Schritte
1. Fehlerliste der Prüfung mit „Als Beispiel übernehmen“; F1 je Kategorie
2. Kreuzvalidierung (k-fach) und Glättung als Einstellung
3. Export in ein offenes Format; Bilder als zweite Datenart (mit lokalem Merkmalsmodell)
