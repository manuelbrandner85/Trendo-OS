# Belege & Spesen – Umsetzungsstand

Studio: Belege & Spesen (STUDIO-EXPENSE-01) · Bereich: Business & Geld · Seite: `spesen-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| SP-01 | Beleg aus Foto, PDF oder Scan; Original bleibt, Kopie im Dokumentordner | Implementiert | `T0820aGeld_Ui` |
| SP-02 | Text aus PDF (eingebautes PDFium), Scan-PDF und Foto per Tesseract lokal; ohne Tesseract ehrlich von Hand | Implementiert | `T0820aGeld_Ui` |
| SP-03 | Datum, Summe, Steuersatz, Händler und Kategorie aus dem Belegtext; Netto und Vorsteuer | Implementiert | `T0820a_Geld` |
| SP-04 | Prüfung: Belegdatei fehlt, Bewirtung, doppelte Belege | Implementiert | `T0820a_Geld` |
| SP-05 | Reise mit Beginn/Ende; Verpflegung 14 €/28 €, eintägig über 8 Stunden | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| SP-06 | Gestellte Mahlzeiten kürzen (Frühstück 20 %, Mittag/Abend 40 %) | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| SP-07 | Kilometerpauschale 0,30 €/0,20 €; alle Werte mit Stand und Quelle änderbar | Implementiert | `T0820a_Geld` |
| SP-08 | Bezahlart privat/Firmenkonto – nur Privatauslagen werden erstattet | Implementiert | `T0820aGeld_Ui` |
| SP-09 | Abrechnung als PDF (qpdf geprüft) | Implementiert | `T0820a_Geld, T0820a_Fremd` |
| SP-10 | Belegliste als CSV (in LibreOffice Calc geöffnet) | Implementiert | `T0820a_Fremd` |
| SP-11 | DATEV-Buchungsstapel EXTF 700 (Kopf, Spalten, Soll/Haben, Summe, ohne BOM, Umlaute) | Implementiert | `T0820a_Geld, T0820a_Fremd` |
| SP-12 | Speichern und Laden der Abrechnung | Implementiert | `T0820a_Geld` |
| SP-13 | KI ordnet Kategorie, Steuersatz und Händler zu (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); erfundene Kategorie abgelehnt | Implementiert | `T0820aGeld_Ui` |
| SP-14 | Belegdatei nur im Ordner „Spesen/Belege“: gespeichert wird der Dateiname; UNC-, Geräte- und fremde Pfade aus dem Dokument werden ohne Dateizugriff abgelehnt; CSV-Freitexte entschärft | Implementiert | `T0820a_Sicherheit, T0820aGeld_Ui` |
| SP-15 | Auslandspauschalen je Land | Geplant | `–` |

0 von 15 Funktionen getestet.
