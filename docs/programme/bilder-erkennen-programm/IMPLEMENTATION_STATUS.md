# Bilder erkennen – Umsetzungsstand

Studio: Bilder erkennen (STUDIO-VISION-01) · Bereich: KI & Automatik · Seite: `bilder-erkennen-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| VI-01 | Bildfakten: Format aus den ersten Bytes, Größe, EXIF mit Kamera, Belichtung, Datum; kaputte Daten ohne Absturz | Implementiert | `KreativKits4Tests` |
| VI-02 | Hauptfarben (fester Startwert), Helligkeit, Schärfe mit Urteil | Implementiert | `KreativKits4Tests, KreativStudios4_Ui` |
| VI-03 | Ordner prüfen: unscharf, zu dunkel, zu hell, unlesbar | Implementiert | `KreativStudios4_Ui` |
| VI-04 | Objekte und Personen mit Rahmen, lokal | Implementiert | `VisionVideoT0699_Ui` |
| VI-05 | Beschreibung und Schlagworte mit lokalem Bildverstehens-Modell | Implementiert | `VisionVideoT0699_Ui, KiModelT0703_Ui` |
| VI-06 | Text im Bild (Tesseract), ohne Tesseract klarer Hinweis | Implementiert | `KreativStudios4_Ui, VisionVideoT0699_Ui` |
| VI-07 | Suche in Alltagssprache über Schlagworte, Objekte und Text | Implementiert | `VisionVideoT0699_Ui` |
| VI-08 | Ergebnisse dauerhaft; Bildbericht (.md) und Liste (.csv mit BOM) | Implementiert | `VisionVideoT0699_Ui, KreativStudios4_Ui` |
| VI-09 | Ohne jedes Werkzeug ehrlicher Hinweis mit Einrichten-Weg, nichts erfunden | Implementiert | `VisionVideoT0699_Ui` |
| VI-10 | Ordnerlauf anhalten, Erkanntes bleibt | In Arbeit | `–` |
| VI-11 | Bild mit Claude beschreiben (Bild angehängt, keine Namen von Personen) | In Arbeit | `KreativStudios4_Ui` |
| VI-12 | Ähnliche Bilder und Duplikate über Bild-Einbettungen | Geplant | `–` |
| VI-13 | Gesichter zu Personen gruppieren (nur mit Einwilligung, lokal) | Geplant | `–` |
| VI-14 | Aufnahmeort aus GPS-Daten auf einer Karte | Geplant | `–` |

0 von 14 Funktionen getestet.
