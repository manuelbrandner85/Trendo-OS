# Vorbild-Analyse Belege & Spesen: Pleo, Candis, Circula, Lexware Office, SAP Concur (Clean-Room)

- Programme: „Belege & Spesen“
- Vorbilder: Pleo (Verpflegungs- und Kilometerpauschale, Privatauslagen), Candis (Belegerfassung, DATEV-Export), Circula (Reisekosten, DATEV), Lexware Office (Beleg-Upload), SAP Concur (Tagespauschalen, Richtlinienprüfung) – alle proprietär; nur Funktionsumfang aus Produktseiten, Hilfe und DATEV-Marktplatz
- Quellen (abgerufen 06.12.2026): blog.pleo.io/de/verpflegungsmehraufwand-anleitung · blog.pleo.io/de/mileage · candis.io/funktionen/datev-schnittstelle · datev.de/web/de/marktplatz/circula · help.lexware.de (Verpflegungsmehraufwand); Werte: § 9 Abs. 4a EStG (Verpflegung 14 €/28 €, Kürzung 20 %/40 %), § 9 Abs. 1 Satz 3 Nr. 4a EStG mit § 5 BRKG (0,30 €/km Pkw, 0,20 €/km andere) – gesetze-im-internet.de
- Werkzeug: kein fremder Code, keine fremden Texte. Texterkennung mit Tesseract (Apache-2.0) aus dem Trendo-Werkzeugordner, PDF-Text über das eingebaute PDFium. DATEV-Format über den vorhandenen Weg `Business/GeldAuswertung.cs`. Haupt-Vorbild: Pleo für Reisen und Pauschalen, Candis für Belege und Export. Stand 06.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Beleg aus Foto, PDF oder Scan (Original bleibt, Kopie im Dokumentordner)
- ✓ Texterkennung lokal (Tesseract; PDF mit Text direkt, Scan-PDF per Seitenbild); ohne Tesseract ehrlich „von Hand eintragen“
- ✓ Datum, Betrag, Händler, Steuersatz und Kategorie vorschlagen; Netto und Vorsteuer
- ✓ Prüfung: fehlende Belegdatei, Bewirtung, doppelte Belege
- ✓ Reise mit Beginn/Ende, Verpflegungspauschale je Tag, Kürzung für gestellte Mahlzeiten, Kilometerpauschale – Werte mit Stand und Quelle, änderbar
- ✓ Bezahlart (privat/Firmenkonto): nur Privatauslagen werden erstattet
- ✓ Abrechnung als PDF, Belegliste als CSV, DATEV-Buchungsstapel (EXTF)
- ✓ KI ordnet Kategorie, Steuersatz und Händler zu (Vorschau, Ja, ein Rückgängig-Schritt)
- ◐ Auslandspauschalen (BMF-Schreiben je Land) nicht eingetragen – Hinweis im Programm
- ✗ Firmenkarten, mehrstufige Freigabe, Erstattung per Überweisung (Trendo ist ein Einzelplatz-Programm)

## Bedienkonzept (wie Pleo / Candis)
Ansichten Belege, Reisen und Abrechnung als Reiter mit Zahl; links die Liste mit Stand („bitte prüfen“), rechts Belegbild und Felder bzw. Reise mit Tagestabelle (Mahlzeiten ankreuzen, Pauschale je Tag). Abrechnung: Kennzahlen oben, Summe nach Kategorie, Prüfhinweise. Inspektor: Person, Zeitraum, Pauschalen mit Stand und Quelle. Erster Schritt im Leerzustand: „Ersten Beleg hinzufügen“.

## Nächste Schritte
1. Auslandspauschalen als Tabelle mit Stand (BMF-Schreiben)
2. Belege aus einem überwachten Ordner (z. B. Scanner-Ausgabe) übernehmen
3. Übernachtungspauschale
