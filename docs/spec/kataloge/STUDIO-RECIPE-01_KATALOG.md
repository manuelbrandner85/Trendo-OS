# STUDIO-RECIPE-01 – Rezepte & Ernährung: Funktionskatalog

Funktionen nach den Vorbildern Paprika Recipe Manager, Mealie und Tandoor (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/rezepte-paprika-mealie.md`, Anforderungen `docs/nachbau/rezepte/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| RZ-01 | Rezeptbuch mit Suche, Kategorien, Rechtsklick-Menü | Paprika, Mealie | umgesetzt | Rezept anlegen bis zur Datei, Rechtsklick | T0787Rezepte_Ui |
| RZ-02 | Zutaten erkennen (Menge, Brüche, Bereiche, Einheit, Hinweis, Zwischenüberschrift) | Mealie-Parser | umgesetzt | Zeilen wie im Kochbuch gelesen | T0787_Rezepte |
| RZ-03 | Portionen umrechnen (Ansicht und übernehmen), Einheiten umrechnen | Paprika Scale & Convert | umgesetzt | für 8 anzeigen und übernehmen, ein Rückgängig-Schritt | T0787_Rezepte, T0787Rezepte_Ui |
| RZ-04 | Nährwerte je Portion als Richtwert mit Quelle | Tandoor, Paprika | umgesetzt | gegen USDA-Tabellenwerte nachgerechnet | T0787_Rezepte |
| RZ-05 | Zuordnung „gerechnet als“ von Hand ändern | Tandoor | umgesetzt | bessere Treffer oder „Nicht mitrechnen“ | T0787Rezepte_Ui |
| RZ-06 | Keine Gesundheitsversprechen | – | umgesetzt | Heilaussage in KI-Text abgelehnt | T0787_Rezepte, T0787Rezepte_Ui |
| RZ-07 | Wochenplan mit Mahlzeiten und Portionen | Paprika, Mealie | umgesetzt | Woche blättern, Rechtsklick, gelöschtes Rezept fällt heraus | T0787Rezepte_Ui |
| RZ-08 | Einkaufsliste zusammengefasst und nach Abteilung, abhaken | Paprika | umgesetzt | gleiche Zutaten über Rezepte addiert | T0787_Rezepte, T0787Rezepte_Ui |
| RZ-09 | Import/Export schema.org (JSON-LD, Rezeptseite), Rezept aus Text | Mealie, Google-Doku | umgesetzt | hin und zurück gleich; kaputtes JSON gemeldet | T0787_Rezepte, T0787Rezepte_Ui |
| RZ-10 | Druck/PDF, DOCX/ODT, Einkaufsliste TXT/CSV | Paprika Druck | umgesetzt | Dateien entstehen mit Inhalt | T0787_Rezepte, T0787Rezepte_Ui |
| RZ-11 | KI legt ein Rezept an (Vorschau, ein Rückgängig-Schritt) | – | umgesetzt | Plan und Liste gesperrt, Nährwerte vom Kern | T0787Rezepte_Ui |
| RZ-12 | Ziehen zum Umsortieren, Dateien ablegen | Paprika | teilweise | über gemeinsame Bausteine, nicht eigens getestet | – |
| RZ-13 | Monatsansicht und gespeicherte Menüs | Paprika | offen | – | – |
| RZ-14 | Vorrat und Abgleich mit der Einkaufsliste | Paprika Pantry | offen | – | – |
| RZ-15 | Bilder im Rezept, Allergene, Mikronährstoffe | Mealie, Tandoor | offen | – | – |
