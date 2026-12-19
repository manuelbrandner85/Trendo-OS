# PDF-Werkstatt – Umsetzungsstand

Studio: PDF-Werkstatt (STUDIO-PDFTOOLS-01) · Bereich: Arbeiten & Büro · Seite: `pdf-werkstatt-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| PW-01 | Zusammenfügen in wählbarer Reihenfolge; Teilen nach Bereichen („1-3; 4-z“) oder alle n Seiten | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui, T0829e2PdfTests, T0829e2_Ui` |
| PW-02 | Seitenraster mit echten Vorschauen: drehen, löschen, verschieben, auch über mehrere Dateien; gilt für jedes Werkzeug außer „Vergleichen“ | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui, T0829ePdfRasterTests, T0829ePdfWerkstatt_Ui` |
| PW-03 | Bilder zu PDF (A4 eingepasst oder Seite in Bildgröße) | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui` |
| PW-04 | Komprimieren in drei Stufen, Größe vorher/nachher gemessen | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui` |
| PW-05 | Wasserzeichen und Stempel mit Datum | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui` |
| PW-06 | Seitenzahlen mit Format, Lage, Startzahl, Deckblatt auslassen | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui` |
| PW-07 | Metadaten setzen und vollständig entfernen | Implementiert | `PdfWerkstattTests` |
| PW-08 | Passwort setzen (AES-256) und mit bekanntem Passwort entfernen | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui` |
| PW-09 | Vergleichen zweier PDFs (Text, mit Seitenangabe) | Implementiert | `PdfWerkstattTests, PdfWerkstatt_Ui` |
| PW-10 | Stapel: ein Werkzeug auf alle Dateien der Liste; Original bleibt unverändert | Implementiert | `PdfWerkstatt_Ui` |
| PW-11 | Schwärzen: Inhalt unter dem Balken wird wirklich entfernt | In Arbeit | `PdfWerkstattTests, PdfWerkstatt_Ui, T0832PdfKernTests, T0832PdfSchwaerzen_Ui, T0829e2_Ui` |
| PW-12 | Dateien aus dem Explorer ziehen und ablegen | Implementiert | `T0829ePdfWerkstatt_Ui, BueroAusbau_Ui` |
| PW-13 | PDF/A umwandeln (Langzeitarchiv) | Geplant | `–` |
| PW-14 | Texterkennung (OCR) als Stapel-Werkzeug | Geplant | `–` |
| PW-15 | Office ↔ PDF direkt in der Werkstatt | Geplant | `–` |
| PW-16 | Startseite mit Ablagefläche und allen Werkzeugen | Implementiert | `T0829ePdfWerkstatt_Ui` |
| PW-17 | Große Vorschau mit Blättern, eine Seite groß in der Mitte | Implementiert | `T0829ePdfWerkstatt_Ui` |
| PW-18 | Teilen im Raster: jede Seite zeigt ihren Teil, „Hier trennen“ | Implementiert | `T0829ePdfRasterTests, T0829ePdfWerkstatt_Ui` |
| PW-19 | Arbeit im Hintergrund mit Abbrechen; Ergebnis erscheint erst fertig | Implementiert | `T0829ePdfWerkstatt_Ui` |
| PW-20 | Geschützte, beschädigte, leere und zu große Dateien verständlich melden | Implementiert | `T0829ePdfRasterTests, T0829ePdfWerkstatt_Ui` |

0 von 20 Funktionen getestet.
