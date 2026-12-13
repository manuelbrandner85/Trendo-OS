# STUDIO-CITE-01 – Recherche mit Quellen: Funktionskatalog

Funktionen nach den Vorbildern (Zotero, Citavi – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/quellen-zotero-citavi.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| QU-01 | Quellen anlegen (Buch, Buchbeitrag, Artikel, Webseite), Pflichtangaben je Stil | Zotero Eintragsarten | umgesetzt | fehlende Pflichtfelder je Stil gemeldet | KreativKits4Tests, KreativStudios4_Ui |
| QU-02 | Zitierstile APA 7, Harvard, DIN ISO 690; deutsche Sortierung | Zotero/Citavi Stile | umgesetzt | erwarteter Text je Art und Stil | KreativKits4Tests |
| QU-03 | Zitate mit Seite sammeln, Verzeichnis mit Zitaten (.md, .txt) | Citavi Wissensorganisation | umgesetzt | Zitat mit Seite im Export | KreativStudios4_Ui |
| QU-04 | Doppelte über DOI, ISBN, Adresse oder Titel; zusammenführen mit Auswahl | Zotero Duplikate | umgesetzt | widersprüchliche Angaben gelten nie als doppelt, keine Kette über einen Dritten; Unterschiede werden gezeigt, Nichtgewähltes steht danach in den Notizen | T0829f2Quellen, T0829f2_Ui, KreativKits4Tests |
| QU-05 | BibTeX ein und aus (robust) | Zotero Import/Export | umgesetzt | Rundlauf mit Umlauten; kaputter Eintrag übersprungen; große und präparierte Dateien im Hintergrund, höchstens 30 Sekunden, 5000 Einträge | KreativKits4Tests, KreativStudios4_Ui, T0829f2Quellen, T0829f2_Ui |
| QU-06 | RIS ein und aus, CSL-JSON aus | Zotero, Citavi, EndNote | umgesetzt | Rundlauf RIS samt „12-15, 20-22“, „o. J.“ und Notizen; CSL nach Schema; über 5000 Einträge wird die Zahl der ausgelassenen genannt | CiteFormatsTests, RechercheQuellen_Ui, T0829f2Quellen |
| QU-07 | Quelle aus DOI (Crossref) mit Herkunft | Zotero „Add by Identifier“ | umgesetzt | Felder gefüllt, Rückgängig; Echtlauf mit Internet | CiteFormatsTests, RechercheQuellen_Ui |
| QU-08 | Webseiten aus „Sicher recherchieren“ übernehmen | Zotero Connector | umgesetzt | gelesene Seite wird Quelle | KreativStudios4_Ui |
| QU-09 | Weitergabe an „Referate & Hausarbeiten“ | Zotero Textverarbeitungs-Plugin | umgesetzt | Kennungen bleiben, keine Doppelten | WissenStudios_Ui |
| QU-10 | Mit Claude prüfen, ob die Quelle die Aussage belegt | – | teilweise | Knopf vorhanden, kein eigener Test | – |
| QU-11 | Frei ladbare Zitierstile (CSL) | Zotero Style Repository | offen | – | – |
| QU-12 | Abruf über ISBN; Speichern aus dem Browser | Zotero Connector, ISBN | offen | – | – |
| QU-13 | Sammlungen, Schlagwörter, Notizen, Anhänge; Volltext der Anhänge | Zotero | teilweise | anlegen, umbenennen, auflösen, filtern; Anhang öffnen, fehlende benannt. Volltextsuche in Anhängen fehlt | T0829fQuellen_Ui, T0829fQuellenBilder |
| QU-14 | Zitieren direkt in „Trendo Text“ | Zotero Word/LibreOffice-Plugin | offen | – | – |
| QU-16 | Liste sortieren und durchsuchen, Unvollständige, Doppelte und Ungeprüfte filtern | Zotero | umgesetzt | Sortierung deutsch, Suche beim Tippen, 3000 Quellen | T0829fQuellen_Ui, T0829fQuellenBilder |
| QU-17 | Herkunft je Quelle; Angaben der KI gelten bis zur Bestätigung als ungeprüft | – | umgesetzt | ungekennzeichnete KI-Angaben werden abgelehnt; Zitate und Notizen der Person kann die KI weder ändern noch löschen; Entwürfe, Anhänge, Zusammenführen und „geprüft“ sind für sie gesperrt | T0829fQuellen_Ui, T0829fKiWege_Ui, T0829f2_Ui, T0829f2Quellen |
| QU-15 | Abgleich zwischen Geräten, Gruppenbibliothek | Zotero Sync | offen | – | – |
