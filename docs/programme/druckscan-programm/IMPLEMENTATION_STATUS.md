# Drucker & Scanner – Umsetzungsstand

Studio: Drucker & Scanner (STUDIO-PRINTSCAN-01) · Bereich: System & Sicherheit · Seite: `druckscan-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| DS-01 | Drucker und Warteschlangen lesen (Zustand, Aufträge mit Zeitzone) | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| DS-02 | Standarddrucker nach Ja, Rückweg zum bisherigen | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| DS-03 | Testseite nur nach Ja | Implementiert | `T0821bGeraete_Ui` |
| DS-04 | Hängenden Auftrag abbrechen nach Ja | Implementiert | `T0821bGeraete_Ui` |
| DS-05 | Fehlersuche: hängt, blockiert, offline, Papier, Toner, kein Standard | Implementiert | `T0821b_Geraete` |
| DS-06 | Warteschlange neu starten: Verwalterrechte ehrlich, Windows-Weg | Implementiert | `T0821b_Geraete` |
| DS-07 | Scannen über WIA nach Ja | Implementiert | `T0821bGeraete_Ui` |
| DS-08 | Bilder als Seiten übernehmen, kaputtes Bild mit Satz | Implementiert | `T0821bGeraete_Ui` |
| DS-09 | Seiten aufbereiten und als PDF speichern | Implementiert | `T0821bGeraete_Ui` |
| DS-10 | Drucker-CSV mit entschärften Formeln; Seiten nur aus dem Scan-Ordner | Implementiert | `T0821b_Geraete` |
| DS-11 | KI-Diagnose (Vorschau, Ja, Rückgängig); unbekannter Drucker abgelehnt | Implementiert | `T0821bGeraete_Ui` |
| DS-12 | Kinderprofile drucken und scannen nicht | Implementiert | `T0821bGeraete_Ui` |
| DS-13 | Texterkennung, Duplex, TWAIN | Geplant | `–` |

0 von 13 Funktionen getestet.
