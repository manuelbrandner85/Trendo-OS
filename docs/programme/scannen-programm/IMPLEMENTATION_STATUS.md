# Dokumente scannen – Umsetzungsstand

Studio: Dokumente scannen (STUDIO-DOCSCAN-01) · Bereich: Arbeiten & Büro · Seite: `scannen-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| SC-01 | Blattkanten automatisch finden | Implementiert | `DocScanTests` |
| SC-02 | Ecken ordnen, DIN-A-Verhältnis einrasten | Implementiert | `DocScanTests` |
| SC-03 | Perspektive entzerren | Implementiert | `DocScanTests` |
| SC-04 | Modus Dokument (adaptiver Schwellwert, Schatten weg) | Implementiert | `DocScanTests` |
| SC-05 | Modi Whiteboard, Graustufen, Foto, Original | Implementiert | `DocScanTests` |
| SC-06 | Drehen, Zuschneiden, Reihenfolge, Seite entfernen | Implementiert | `DocScanTests, DocScan_Ui` |
| SC-07 | Mehrseitige PDF (A4 oder wie das Bild), leere Seiten weglassen | Implementiert | `DocScanTests, DocScan_Ui` |
| SC-08 | Ablage „JJJJ-MM-TT Titel.pdf“, Ordner nach Art, nie überschreiben | Implementiert | `DocScanTests, DocScan_Ui` |
| SC-09 | Ecken von Hand ziehen | Implementiert | `DocScan_Ui` |
| SC-10 | Ganzen Ordner einlesen, natürlich sortiert | Implementiert | `DocScan_Ui` |
| SC-11 | Texterkennung → durchsuchbare PDF | In Arbeit | `DocScan_Ui` |
| SC-12 | Papier-Scanner (WIA/TWAIN, SANE) direkt ansprechen | Geplant | `–` |
| SC-13 | Aufnahme mit der Kamera im Programm | Geplant | `–` |
| SC-14 | Wölbung von Buchseiten ausgleichen | Geplant | `–` |
| SC-15 | Visitenkarten erkennen und als Kontakt übernehmen | Geplant | `–` |

0 von 15 Funktionen getestet.
