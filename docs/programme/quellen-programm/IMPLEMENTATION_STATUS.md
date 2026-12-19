# Recherche mit Quellen – Umsetzungsstand

Studio: Recherche mit Quellen (STUDIO-CITE-01) · Bereich: KI & Automatik · Seite: `quellen-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| QU-01 | Quellen anlegen (Buch, Buchbeitrag, Artikel, Webseite), Pflichtangaben je Stil | Implementiert | `KreativKits4Tests, KreativStudios4_Ui` |
| QU-02 | Zitierstile APA 7, Harvard, DIN ISO 690; deutsche Sortierung | Implementiert | `KreativKits4Tests` |
| QU-03 | Zitate mit Seite sammeln, Verzeichnis mit Zitaten (.md, .txt) | Implementiert | `KreativStudios4_Ui` |
| QU-04 | Doppelte über DOI, ISBN, Adresse oder Titel; zusammenführen mit Auswahl | Implementiert | `T0829f2Quellen, T0829f2_Ui, KreativKits4Tests` |
| QU-05 | BibTeX ein und aus (robust) | Implementiert | `KreativKits4Tests, KreativStudios4_Ui, T0829f2Quellen, T0829f2_Ui` |
| QU-06 | RIS ein und aus, CSL-JSON aus | Implementiert | `CiteFormatsTests, RechercheQuellen_Ui, T0829f2Quellen` |
| QU-07 | Quelle aus DOI (Crossref) mit Herkunft | Implementiert | `CiteFormatsTests, RechercheQuellen_Ui` |
| QU-08 | Webseiten aus „Sicher recherchieren“ übernehmen | Implementiert | `KreativStudios4_Ui` |
| QU-09 | Weitergabe an „Referate & Hausarbeiten“ | Implementiert | `WissenStudios_Ui` |
| QU-10 | Mit Claude prüfen, ob die Quelle die Aussage belegt | In Arbeit | `–` |
| QU-11 | Frei ladbare Zitierstile (CSL) | Geplant | `–` |
| QU-12 | Abruf über ISBN; Speichern aus dem Browser | Geplant | `–` |
| QU-13 | Sammlungen, Schlagwörter, Notizen, Anhänge; Volltext der Anhänge | In Arbeit | `T0829fQuellen_Ui, T0829fQuellenBilder` |
| QU-14 | Zitieren direkt in „Trendo Text“ | Geplant | `–` |
| QU-16 | Liste sortieren und durchsuchen, Unvollständige, Doppelte und Ungeprüfte filtern | Implementiert | `T0829fQuellen_Ui, T0829fQuellenBilder` |
| QU-17 | Herkunft je Quelle; Angaben der KI gelten bis zur Bestätigung als ungeprüft | Implementiert | `T0829fQuellen_Ui, T0829fKiWege_Ui, T0829f2_Ui, T0829f2Quellen` |
| QU-15 | Abgleich zwischen Geräten, Gruppenbibliothek | Geplant | `–` |

0 von 17 Funktionen getestet.
