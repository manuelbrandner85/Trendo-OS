# Vorbild-Analyse Filme machen: StudioBinder, Celtx, Fountain-Editoren (Clean-Room)

- Programme: „Filme machen“
- Vorbilder: StudioBinder (Drehbuch, Auszug, Drehplan, Dispo; proprietär), Celtx (Drehbuch und Planung; proprietär), Fountain als offenes Drehbuchformat (Spezifikation frei)
- Werkzeug: Funktionsumfang aus Produktseiten und Spezifikation; kein fremder Code, keine fremden Vorlagen oder Texte. Quellen: https://www.studiobinder.com/film-scheduling-software, https://studiobinder.com/film-production-software, https://www.studiobinder.com/blog/production-scheduling, https://fountain.io/syntax (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-FILM-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Drehbuch im Fountain-Format mit deutschen Szenenköpfen, Figuren, Regie, Rede, Übergängen; Seitenansicht daneben
- ✓ Fountain-Datei öffnen und speichern, Drehbuch als PDF (Filmsatz über typst, ehrliche Meldung, wenn es fehlt)
- ✓ Figuren und Orte aus dem Drehbuch in eine Mappe übernehmen; Beschreibungen bleiben
- ✓ Shotliste: Einstellungen je Szene vorschlagen, Codes (SZ01-E02), Dauer, CSV-Export
- ✓ Drehbuchauszug: Figuren, Orte, Wörter, geschätzte Länge; ähnliche Figurennamen werden gemeldet
- ✓ Material je Einstellung (eigene Clips, Fotos, Storyboard-Bild, Texttafel), Rohschnitt und „Film rendern“ als MP4 mit Untertiteln, Abbrechen
- ✓ KI schreibt Drehbuch und Shotliste ins offene Dokument (ein Schritt, rückgängig); Storyboard-Bild mit lokaler Bild-KI
- ✓ Übergabe in den Videoschnitt als Zeitleiste
- ✗ Drehplan (Stripboard) mit Drehtagen, Sortierung nach Ort, Tag/Nacht, Innen/Außen
- ✗ Tagesdispo (Call Sheet) mit Zeiten je Person und Ort
- ✗ Elemente-Auszug je Szene (Requisiten, Kostüm, Effekte) und Budget
- ✗ Drehbuch-Fassungen mit Revisionsfarben; Import aus Final Draft (.fdx)

## Bedienkonzept
Drei Schritte über der Fläche: 1 Drehbuch (links schreiben, rechts fertige Seite), 2 Figuren & Orte, 3 Einstellungen & Film (Liste der Einstellungen mit Material, Rendern mit Fortschritt). Menüband: Film, Drehbuch, KI. Exporte: Fountain, PDF, Shotliste CSV, Drehbuchauszug.

## Nächste Schritte
1. Drehplan aus den Szenen: Drehtage, automatische Sortierung nach Ort und Tageszeit
2. Tagesdispo aus Drehtag, Figuren und Orten als PDF
3. Elemente je Szene markieren (Requisite, Kostüm, Effekt) und Final-Draft-Import
