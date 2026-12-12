# STUDIO-REFERAT-01 – Referate & Hausarbeiten: Funktionskatalog

Funktionen nach den Vorbildern Scrivener, Citavi und Zotero (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/referate-scrivener-citavi.md`, Anforderungen `docs/nachbau/referate/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| RF-01 | Arbeitskette Thema → Gliederung → Text → Literatur → Folien | Scrivener, Citavi | umgesetzt | Klickweg bis zu den Dateien | WissenStudios_Ui |
| RF-02 | Deckblatt mit allen Angaben, leere Felder fallen weg | Formvorgaben | umgesetzt | Titel und „vorgelegt von …“ im DOCX/ODT | WissenStudiosTests |
| RF-03 | Gliederung in drei Ebenen, Nummern, aus Zeilen übernehmen | Scrivener Binder | umgesetzt | „1 Einleitung“, „##“, Einrückung erkannt | WissenStudiosTests |
| RF-04 | Umsortieren mit der Maus, Rechtsklick-Menü, Rückgängig | Scrivener | umgesetzt | echte Mausereignisse, „Ebene tiefer“ wirkt | WissenStudios_Ui |
| RF-05 | Zitieren per Klick, Kurzbeleg im gewählten Stil (APA 7, Harvard, DIN ISO 690 nah) | Citavi, Zotero | umgesetzt | Verweis wird Kurzbeleg; APA und DIN geprüft | WissenStudios_Ui, WissenStudiosTests |
| RF-06 | Verweis ohne Quelle sperrt jede Ausgabe | – | umgesetzt | Meldung statt Datei | WissenStudiosTests, WissenStudios_Ui |
| RF-07 | Quellen aus „Recherche mit Quellen“, RIS und BibTeX (auch Ablegen) | Zotero, Citavi Export | umgesetzt | keine Doppelten, Kennungen bleiben | WissenStudios_Ui |
| RF-08 | DOCX/ODT/PDF mit Inhaltsverzeichnis, Seitenzahlen, Literaturverzeichnis | Scrivener Compile | umgesetzt | LibreOffice öffnet beide, „Seite 2 von N“ | WissenStudiosTests, T0780_Fremdnachlauf |
| RF-09 | Folien PPTX/ODP mit Sprechernotizen und Quellenfolie | – | umgesetzt | Impress öffnet beide | WissenStudiosTests, T0780_Fremdnachlauf |
| RF-10 | Formvorgaben prüfen | Citavi Aufgaben | umgesetzt | leere Abschnitte und unvollständige Quellen gemeldet | WissenStudiosTests, WissenStudios_Ui |
| RF-11 | KI schlägt Gliederung oder Abschnitt vor, erfindet keine Quellen | – | umgesetzt | Vorschau ändert nichts, ein Rückgängig-Schritt; erfundener Beleg abgelehnt | WissenStudios_Ui |
| RF-12 | In Trendo Text/Präsentation weiterbearbeiten | – | teilweise | Befehl vorhanden, nicht eigens getestet | – |
| RF-13 | Deckblatt ohne Seitenzahl, Fußnoten-Zitierweise | Formvorgaben | offen | – | – |
| RF-14 | Wortziel je Abschnitt und gesamt, Schnappschüsse von Abschnitten | Scrivener | offen | – | – |
| RF-15 | Zitate und Notizen je Quelle Abschnitten zuordnen, Aufgaben mit Termin | Citavi Wissen, Aufgabenplanung | offen | – | – |
