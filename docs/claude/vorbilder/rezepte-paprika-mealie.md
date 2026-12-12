# Vorbild-Analyse Rezepte & Ernährung: Paprika, Mealie, Tandoor (Clean-Room)

- Programme: „Rezepte & Ernährung“
- Vorbilder: Paprika Recipe Manager 3 (Rezeptbuch, Tages-/Wochen-/Monatsplan, wiederverwendbare Menüs, Einkaufsliste fasst zusammen und sortiert nach Abteilung, Vorrat, Skalieren und Umrechnen), Mealie (Zutaten-Erkennung, Essensplan, Import schema.org; AGPL-3.0 – nur Vorbild), Tandoor (Nährwerte je Rezept, Einheitenumrechnung)
- Werkzeug: Funktionsumfang nur aus Produktseiten, Hilfe und Fachvergleichen beschrieben; kein fremder Code, keine fremden Rezepte, Texte oder Grafiken. Nährwerte aus USDA FoodData Central SR Legacy (CC0). Ausführliche Anforderungen mit Prüfungen: `docs/nachbau/rezepte/anforderungen.md`. Quellen: https://apps.apple.com/us/app/-/id1303222868, https://paprikaapp.com/help/windows, https://docs.mealie.io, https://schema.org/Recipe (abgerufen 12.12.2026). Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Rezeptbuch mit Suche, Kategorien, Stichwörtern; Rechtsklick (Plan, Kopieren, Löschen)
- ✓ Zutaten wie im Kochbuch: Menge (auch Brüche und Bereiche), Einheit, Name, Hinweis, Zwischenüberschriften
- ✓ Portionen umrechnen (Ansicht oder ins Rezept übernehmen), Einheiten umrechnen (Löffel/Tasse → g bzw. ml)
- ✓ Nährwerte je Portion als Richtwert mit Quelle; nicht erfasste Zutaten werden genannt; Zuordnung von Hand änderbar
- ✓ Keine Gesundheitsversprechen: eindeutige Heilaussagen werden in KI-Text abgelehnt, im eigenen Text gemeldet
- ✓ Wochenplan mit Mahlzeiten und Portionen, Einkaufsliste fasst gleiche Zutaten zusammen und sortiert nach Abteilung, abhaken
- ✓ Import und Export schema.org-Rezept (JSON-LD, gespeicherte Rezeptseite), Rezept aus eingefügtem Text
- ✓ Druck/PDF (Rezept, Kochbuch, Wochenplan mit Einkaufsliste), DOCX/ODT, Einkaufsliste als TXT/CSV
- ✓ KI legt ein Rezept an (Vorschau, ein Rückgängig-Schritt), Nährwerte rechnet der Kern
- ◐ Umsortieren per Ziehen und Ablegen von Dateien – über gemeinsame Bausteine vorhanden, nicht eigens getestet
- ✗ Monatsansicht und gespeicherte Menüs zum Wiederverwenden (Paprika)
- ✗ Vorrat (Pantry) und Abgleich mit der Einkaufsliste
- ✗ Bilder im Rezept, Allergene und Mikronährstoffe
- ✗ Rezept direkt von einer Webadresse laden (bewusst nicht gebaut: Netzabruf fremder Inhalte)

## Bedienkonzept
Links die Rezeptliste mit Suche, in der Mitte das Rezept (Zutaten als Tabelle mit „gerechnet als“, Gramm und kcal; Schritte), rechts Portionen, Nährwerte je Portion mit Quelle. Reiter für Wochenplan und Einkaufsliste.

## Nächste Schritte
1. Monatsansicht und gespeicherte Menüs
2. Vorrat mit Abgleich gegen die Einkaufsliste
3. Bild je Rezept und Allergen-Kennzeichnung aus der Zutatenliste
