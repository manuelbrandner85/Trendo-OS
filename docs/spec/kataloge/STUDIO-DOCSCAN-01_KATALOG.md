# STUDIO-DOCSCAN-01 – Dokumente scannen: Funktionskatalog

Funktionen nach den Vorbildern (Microsoft Lens, Adobe Scan, NAPS2 – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/scannen-lens-adobe-naps2.md`, Anforderungen `docs/nachbau/scannen/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (DocScanTests = Kern, DocScan_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| SC-01 | Blattkanten automatisch finden | Adobe Scan | umgesetzt | selbst erzeugtes Testfoto, Ecken gefunden | DocScanTests |
| SC-02 | Ecken ordnen, DIN-A-Verhältnis einrasten | Microsoft Lens | umgesetzt | Seitenverhältnis nahe 1 : 1,414 wird genau DIN A | DocScanTests |
| SC-03 | Perspektive entzerren | Lens, Adobe Scan | umgesetzt | Tisch verschwindet, Zeilen waagrecht | DocScanTests |
| SC-04 | Modus Dokument (adaptiver Schwellwert, Schatten weg) | Lens „Dokument“ | umgesetzt | nur Schwarz/Weiß, Schatten entfernt | DocScanTests |
| SC-05 | Modi Whiteboard, Graustufen, Foto, Original | Lens, Adobe Scan | umgesetzt | Tafelhintergrund herausgerechnet | DocScanTests |
| SC-06 | Drehen, Zuschneiden, Reihenfolge, Seite entfernen | NAPS2 | umgesetzt | 90°-Schritte, Ziehen mit der Maus | DocScanTests, DocScan_Ui |
| SC-07 | Mehrseitige PDF (A4 oder wie das Bild), leere Seiten weglassen | NAPS2, Adobe Scan | umgesetzt | Seitenzahl, leere Seite fehlt | DocScanTests, DocScan_Ui |
| SC-08 | Ablage „JJJJ-MM-TT Titel.pdf“, Ordner nach Art, nie überschreiben | Lens | umgesetzt | verbotene Zeichen raus, zweiter Name mit Zähler | DocScanTests, DocScan_Ui |
| SC-09 | Ecken von Hand ziehen | Adobe Scan | umgesetzt | zu dichte Ecken melden sich | DocScan_Ui |
| SC-10 | Ganzen Ordner einlesen, natürlich sortiert | NAPS2 | umgesetzt | „2“ vor „10“ | DocScan_Ui |
| SC-11 | Texterkennung → durchsuchbare PDF | Adobe Scan OCR | teilweise | nur mit eingerichtetem Tesseract; im Test ersetzt | DocScan_Ui |
| SC-12 | Papier-Scanner (WIA/TWAIN, SANE) direkt ansprechen | NAPS2 | offen | heute nur ehrlicher Hinweis „über Fotos“ | – |
| SC-13 | Aufnahme mit der Kamera im Programm | Lens | offen | – | – |
| SC-14 | Wölbung von Buchseiten ausgleichen | Adobe Scan | offen | – | – |
| SC-15 | Visitenkarten erkennen und als Kontakt übernehmen | Lens | offen | – | – |
