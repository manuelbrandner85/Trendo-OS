# STUDIO-VISION-01 – Bilder erkennen: Funktionskatalog

Funktionen nach den Vorbildern (Immich, Google Fotos, Google Lens – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/bilder-erkennen-immich-lens.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| VI-01 | Bildfakten: Format aus den ersten Bytes, Größe, EXIF mit Kamera, Belichtung, Datum; kaputte Daten ohne Absturz | Immich Info-Leiste | umgesetzt | EXIF-Werte und kaputte Datei | KreativKits4Tests |
| VI-02 | Hauptfarben (fester Startwert), Helligkeit, Schärfe mit Urteil | – | umgesetzt | Schachbrett scharf gegen weich, dunkel/hell | KreativKits4Tests, KreativStudios4_Ui |
| VI-03 | Ordner prüfen: unscharf, zu dunkel, zu hell, unlesbar | – | umgesetzt | Liste mit ⚠/✓ je Datei | KreativStudios4_Ui |
| VI-04 | Objekte und Personen mit Rahmen, lokal | Google Lens, Immich | umgesetzt | Rahmen in der Ansicht; Echtlauf erkennt Hund und Fahrrad | VisionVideoT0699_Ui |
| VI-05 | Beschreibung und Schlagworte mit lokalem Bildverstehens-Modell | Immich Smart Search | umgesetzt | Beschreibung und Schlagworte gespeichert; Echtlauf mit Modell | VisionVideoT0699_Ui, KiModelT0703_Ui |
| VI-06 | Text im Bild (Tesseract), ohne Tesseract klarer Hinweis | Immich OCR, Google Lens | umgesetzt | Hinweis ohne Werkzeug; Echtlauf liest gedruckten Text | KreativStudios4_Ui, VisionVideoT0699_Ui |
| VI-07 | Suche in Alltagssprache über Schlagworte, Objekte und Text | Immich Smart Search | umgesetzt | „zeig alle Fotos mit Hund“ findet das Foto | VisionVideoT0699_Ui |
| VI-08 | Ergebnisse dauerhaft; Bildbericht (.md) und Liste (.csv mit BOM) | – | umgesetzt | nach Neustart noch da; CSV-Kopf und BOM | VisionVideoT0699_Ui, KreativStudios4_Ui |
| VI-09 | Ohne jedes Werkzeug ehrlicher Hinweis mit Einrichten-Weg, nichts erfunden | – | umgesetzt | keine erfundenen Schlagworte | VisionVideoT0699_Ui |
| VI-10 | Ordnerlauf anhalten, Erkanntes bleibt | Immich Aufträge | teilweise | Knopf vorhanden, ohne eigenen Test | – |
| VI-11 | Bild mit Claude beschreiben (Bild angehängt, keine Namen von Personen) | Google Lens | teilweise | nur der Fall ohne Anmeldung getestet | KreativStudios4_Ui |
| VI-12 | Ähnliche Bilder und Duplikate über Bild-Einbettungen | Immich Smart Search | offen | – | – |
| VI-13 | Gesichter zu Personen gruppieren (nur mit Einwilligung, lokal) | Immich Facial Recognition | offen | – | – |
| VI-14 | Aufnahmeort aus GPS-Daten auf einer Karte | Google Fotos, Immich Karte | offen | – | – |
