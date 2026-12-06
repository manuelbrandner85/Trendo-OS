# Belege & Spesen – Funktionsmatrix

Studio: Belege & Spesen (STUDIO-EXPENSE-01) · Bereich: Business & Geld · Seite: `spesen-programm` · Stand: 0.9.137 (Stand 6d74388)

Quelle: `docs/spec/kataloge/STUDIO-EXPENSE-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| SP-01 | Beleg aus Foto, PDF oder Scan; Original bleibt, Kopie im Dokumentordner | Vorhanden | umgesetzt |
| SP-02 | Text aus PDF (eingebautes PDFium), Scan-PDF und Foto per Tesseract lokal; ohne Tesseract ehrlich von Hand | Vorhanden | umgesetzt (Foto und Scan nur auf PCs mit Tesseract) |
| SP-03 | Datum, Summe, Steuersatz, Händler und Kategorie aus dem Belegtext; Netto und Vorsteuer | Vorhanden | umgesetzt |
| SP-04 | Prüfung: Belegdatei fehlt, Bewirtung, doppelte Belege | Vorhanden | umgesetzt |
| SP-05 | Reise mit Beginn/Ende; Verpflegung 14 €/28 €, eintägig über 8 Stunden | Vorhanden | umgesetzt |
| SP-06 | Gestellte Mahlzeiten kürzen (Frühstück 20 %, Mittag/Abend 40 %) | Vorhanden | umgesetzt |
| SP-07 | Kilometerpauschale 0,30 €/0,20 €; alle Werte mit Stand und Quelle änderbar | Vorhanden | umgesetzt |
| SP-08 | Bezahlart privat/Firmenkonto – nur Privatauslagen werden erstattet | Vorhanden | umgesetzt |
| SP-09 | Abrechnung als PDF (qpdf geprüft) | Vorhanden | umgesetzt |
| SP-10 | Belegliste als CSV (in LibreOffice Calc geöffnet) | Vorhanden | umgesetzt |
| SP-11 | DATEV-Buchungsstapel EXTF 700 (Kopf, Spalten, Soll/Haben, Summe, ohne BOM, Umlaute) | Vorhanden | umgesetzt |
| SP-12 | Speichern und Laden der Abrechnung | Vorhanden | umgesetzt |
| SP-13 | KI ordnet Kategorie, Steuersatz und Händler zu (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); erfundene Kategorie abgelehnt | Vorhanden | umgesetzt |
| SP-14 | Belegdatei nur im Ordner „Spesen/Belege“: gespeichert wird der Dateiname; UNC-, Geräte- und fremde Pfade aus dem Dokument werden ohne Dateizugriff abgelehnt; CSV-Freitexte entschärft | Vorhanden | umgesetzt |
| SP-15 | Auslandspauschalen je Land | Noch zu entwickeln | fehlt (Hinweis im Programm) |

## Werkzeuge der Oberfläche
- Beleg hinzufügen … (Erfassen)
- Beleg von Hand (Erfassen)
- Beleg löschen (Erfassen)
- Neue Reise (Reise)
- Belege (Ansicht)
- Reisen (Ansicht)
- Abrechnung (Ansicht)
- Spesenabrechnung (PDF) (Exportieren)
- Belegliste (CSV für Calc/Excel) (Exportieren)
- DATEV-Buchungsstapel (EXTF, CSV) (Exportieren)
