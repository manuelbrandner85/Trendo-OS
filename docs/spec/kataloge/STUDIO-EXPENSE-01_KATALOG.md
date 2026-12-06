# STUDIO-EXPENSE-01 – Belege & Spesen: Funktionskatalog

Funktionen nach den Vorbildern (Pleo, Candis, Circula, Lexware Office, SAP Concur – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/spesen-pleo-candis.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0820a_Geld = Kern, T0820aGeld_Ui = Oberfläche, T0820a_Fremd = Prüfung im Zielprogramm bzw. strenger Parser).

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| SP-01 | Beleg aus Foto, PDF oder Scan; Original bleibt, Kopie im Dokumentordner | Pleo, Lexware | umgesetzt | T0820aGeld_Ui |
| SP-02 | Text aus PDF (eingebautes PDFium), Scan-PDF und Foto per Tesseract lokal; ohne Tesseract ehrlich von Hand | Candis-Erfassung | umgesetzt (Foto und Scan nur auf PCs mit Tesseract) | T0820aGeld_Ui |
| SP-03 | Datum, Summe, Steuersatz, Händler und Kategorie aus dem Belegtext; Netto und Vorsteuer | Candis | umgesetzt | T0820a_Geld |
| SP-04 | Prüfung: Belegdatei fehlt, Bewirtung, doppelte Belege | SAP Concur Richtlinien | umgesetzt | T0820a_Geld |
| SP-05 | Reise mit Beginn/Ende; Verpflegung 14 €/28 €, eintägig über 8 Stunden | Pleo, § 9 Abs. 4a EStG | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| SP-06 | Gestellte Mahlzeiten kürzen (Frühstück 20 %, Mittag/Abend 40 %) | Pleo | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| SP-07 | Kilometerpauschale 0,30 €/0,20 €; alle Werte mit Stand und Quelle änderbar | Pleo, § 5 BRKG | umgesetzt | T0820a_Geld |
| SP-08 | Bezahlart privat/Firmenkonto – nur Privatauslagen werden erstattet | Pleo | umgesetzt | T0820aGeld_Ui |
| SP-09 | Abrechnung als PDF (qpdf geprüft) | Circula | umgesetzt | T0820a_Geld, T0820a_Fremd |
| SP-10 | Belegliste als CSV (in LibreOffice Calc geöffnet) | – | umgesetzt | T0820a_Fremd |
| SP-11 | DATEV-Buchungsstapel EXTF 700 (Kopf, Spalten, Soll/Haben, Summe, ohne BOM, Umlaute) | Candis, Circula | umgesetzt | T0820a_Geld, T0820a_Fremd |
| SP-12 | Speichern und Laden der Abrechnung | – | umgesetzt | T0820a_Geld |
| SP-13 | KI ordnet Kategorie, Steuersatz und Händler zu (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); erfundene Kategorie abgelehnt | – | umgesetzt | T0820aGeld_Ui |
| SP-14 | Belegdatei nur im Ordner „Spesen/Belege“: gespeichert wird der Dateiname; UNC-, Geräte- und fremde Pfade aus dem Dokument werden ohne Dateizugriff abgelehnt; CSV-Freitexte entschärft | – | umgesetzt | T0820a_Sicherheit, T0820aGeld_Ui |
| SP-15 | Auslandspauschalen je Land | SAP Concur | fehlt (Hinweis im Programm) | – |
