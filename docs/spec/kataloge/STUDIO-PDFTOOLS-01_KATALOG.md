# STUDIO-PDFTOOLS-01 – PDF-Werkstatt: Funktionskatalog

Funktionen nach den Vorbildern (PDF24 Creator/Tools, PDFsam Basic, Stirling-PDF, Adobe-Acrobat-Werkzeuge – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/buero-pdf24-pdfsam.md`, Anforderungen `docs/nachbau/pdf-werkstatt/anforderungen.md`; Quellen tools.pdf24.org, pdfsam.org, github.com/Stirling-Tools/Stirling-PDF, helpx.adobe.com/acrobat, gegengeprüft 12.12.2026), Stand 12.12.2026.
Abgrenzung: „Trendo PDF“ (SYS-10) liest, kommentiert und füllt einzelne PDFs; hier laufen Werkzeuge über eine Dateiliste und schreiben neue Dateien.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (PdfWerkstattTests = Kern, PdfWerkstatt_Ui = Oberfläche, BueroEchtlauf_Ui = Gegenprobe mit LibreOffice/qpdf).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| PW-01 | Zusammenfügen in wählbarer Reihenfolge; Teilen nach Bereichen („1-3; 4-z“) oder alle n Seiten | PDFsam, PDF24 | umgesetzt | Seitenzahl und Reihenfolge der Ergebnisse | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-02 | Seiten ordnen mit Vorschaubildern: drehen, löschen, verschieben, auch über mehrere Dateien | PDF24 „Seiten sortieren“ | umgesetzt | Mausklicks mit Strg/Umschalt, Ergebnis in neuer Datei | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-03 | Bilder zu PDF (A4 eingepasst oder Seite in Bildgröße) | PDF24 „Bilder zu PDF“ | umgesetzt | eine Seite je Bild, Hoch-/Querformat nach Bild | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-04 | Komprimieren in drei Stufen, Größe vorher/nachher gemessen | PDF24 „Komprimieren“ | umgesetzt | Ergebnis kleiner als ein Drittel, JPEG im Ergebnis | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-05 | Wasserzeichen und Stempel mit Datum | Acrobat | umgesetzt | Text auf den gewählten Seiten vorhanden | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-06 | Seitenzahlen mit Format, Lage, Startzahl, Deckblatt auslassen | PDF24 „Seitenzahlen“ | umgesetzt | Text „Seite 2 von 2“ im Ergebnis | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-07 | Metadaten setzen und vollständig entfernen | Stirling-PDF | umgesetzt | Titel/Verfasser gesetzt, danach auch Erzeuger und XMP weg | PdfWerkstattTests |
| PW-08 | Passwort setzen (AES-256) und mit bekanntem Passwort entfernen | Acrobat „Schützen“ | umgesetzt | falsches Passwort meldet sich verständlich | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-09 | Vergleichen zweier PDFs (Text, mit Seitenangabe) | Acrobat „Dateien vergleichen“ | umgesetzt | Unterschiede mit Seite A/B, TXT-Bericht | PdfWerkstattTests, PdfWerkstatt_Ui |
| PW-10 | Stapel: ein Werkzeug auf alle Dateien der Liste; Original bleibt unverändert | PDF24 | umgesetzt | 2 Dateien → 2 Ergebnisse, SHA-256 des Originals gleich | PdfWerkstatt_Ui |
| PW-11 | Schwärzen: Inhalt unter dem Balken wird wirklich entfernt | Acrobat „Schwärzen“ | teilweise | Text ist weg, aber die ganze Seite wird zum Bild (nicht mehr durchsuchbar) | PdfWerkstattTests, PdfWerkstatt_Ui, T0832PdfKernTests, T0832PdfSchwaerzen_Ui |
| PW-12 | Dateien aus dem Explorer ziehen und ablegen | PDF24 | teilweise | im Code vorhanden (PDF und Bilder), kein eigener Test | – |
| PW-13 | PDF/A umwandeln (Langzeitarchiv) | PDF24, Acrobat | offen | – | – |
| PW-14 | Texterkennung (OCR) als Stapel-Werkzeug | PDF24, Stirling-PDF | offen | – (einzeln nur in „Trendo PDF“) | – |
| PW-15 | Office ↔ PDF direkt in der Werkstatt | PDF24 | offen | – (geht über „Trendo Text“) | – |
