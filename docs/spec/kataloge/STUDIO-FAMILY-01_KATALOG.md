# STUDIO-FAMILY-01 – Stammbaum: Funktionskatalog

Funktionen nach dem Vorbild Gramps (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/stammbaum-gramps.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| SB-01 | Personen, Familien, Ereignisse, Quellen mit Fundstelle | Gramps | umgesetzt | Fremddatei mit Umlauten vollständig gelesen | T0788StammbaumTests |
| SB-02 | Vorfahren- und Nachkommen-Baum, Platzhalter, Partner | Gramps Pedigree | umgesetzt | SVG ist gültiges XML | T0788StammbaumTests |
| SB-03 | Im Baum wählen, zoomen, verschieben, Rechtsklick, „In die Mitte“, Entf, Rückgängig | Gramps | umgesetzt | Maus und Tasten wirken | T0788Stammbaum_Ui |
| SB-04 | Verwandte anlegen (Vater, Mutter, Partner, Kind) | Gramps | umgesetzt | Menüband und „+ Mutter“ im Baum | T0788Stammbaum_Ui |
| SB-05 | GEDCOM 5.5.1 lesen (UTF-8/16, ANSEL, ANSI), Fehler mit Zeilennummer | Gramps GEDCOM | umgesetzt | Kodierungen, kaputte Zeilen | T0788StammbaumTests, T0788Stammbaum_Ui |
| SB-06 | GEDCOM schreiben ohne Datenverlust (unbekannte Tags, CONC) | Gramps GEDCOM | umgesetzt | Rundreise zeichengleich | T0788StammbaumTests |
| SB-07 | Datumsformen (ungefähr, zwischen) deutsch lesen und schreiben | Gramps Datum | umgesetzt | GEDCOM-Formen hin und zurück | T0788StammbaumTests |
| SB-08 | Prüfung auf Widersprüche, keine Fehlalarme | Gramps Verify | umgesetzt | fünf Widerspruchsarten mit Namen | T0788StammbaumTests |
| SB-09 | Lebende erkennen und ausblenden | Gramps Privacy | umgesetzt | auch Schätzung über Kinder | T0788StammbaumTests |
| SB-10 | Bericht PDF, DOCX, ODT; Baum SVG, PNG; CSV | Gramps Reports | umgesetzt | acht Ausgaben als echte Dateien | T0788Stammbaum_Ui, T0788StammbaumTests |
| SB-11 | KI liest Personen aus Text (Vorschau, ein Rückgängig-Schritt) | – | umgesetzt | Änderung vorhandener Daten abgelehnt | T0788Stammbaum_Ui, T0788StammbaumTests |
| SB-12 | Orte auf einer Karte | Gramps Geography | teilweise | Ortsverzeichnis mit Koordinaten, keine Karte | T0788StammbaumTests |
| SB-13 | Fächer- und Sanduhr-Diagramm | Gramps Fan Chart | offen | – | – |
| SB-14 | Fotos und Dokumente an Personen | Gramps Media | offen | – | – |
| SB-15 | Verwandtschaftsrechner, Doppelte zusammenführen | Gramps Relationship/Merge | offen | – | – |
