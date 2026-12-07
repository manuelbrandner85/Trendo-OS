# Vorbild-Analyse Renovieren & Material: Handwerker-Aufmaß, magicplan, Baumarkt-Rechner (Clean-Room)

- Programme: „Renovieren & Material“
- Vorbilder: Handwerker-Aufmaß (Arbeitsweise), magicplan (proprietär), Tapetenrechner von Hornbach und Farbrechner von toom (proprietär), deutschland-rechner.de. Nur Funktionsumfang, Bedienung und allgemeine Formeln – kein Code, keine Grafiken, keine Texte übernommen. Keine Werte aus kostenpflichtigen Normen.
- Quellen (abgerufen 07.12.2026): clean-invoice.com/wissen/allgemein/aufmass-erstellen-handwerk (gelesen) · deutschland-rechner.de: Wandfarbe, Tapeten, Fliesen (gelesen) · apps.apple.com magicplan, hornbach.de/services/tapetenrechner, toom.de/planungshilfen (nur als Suchauszug)
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Haus/Renovieren.cs`). Alle Formeln und Richtwerte stehen mit Quelle und Stand im Programm unter „Quellen“. Haupt-Vorbild: Handwerker-Aufmaß.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| Handwerker-Aufmaß | nachvollziehbare Maße, Abzug der Öffnungen, Skizze, einheitliches Runden | Fachartikel |
| magicplan | Räume mit Fenstern und Türen, Flächen je Raum, Arbeiten und Material mit Kosten, Export | Beschreibung im App-Store |
| Baumarkt-Rechner | wenige Eingaben, sofort Rollen oder Eimer | Produktseite |
| deutschland-rechner.de | Formel und Rechenbeispiele offen genannt | Webseite |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Raumblatt mit Fenstern, Türen, Schrägen und sichtbarem Rechenweg
- ✓ Öffnungen voll abziehen oder bis 2,5 m² übermessen
- ✓ Farbe, Grundierung, Tapete mit Rapport, Fliesen, Boden, Putz, Sockelleisten
- ✓ Verlegeplan für Fliesen und Dielen mit weiterverwendeten Reststücken
- ✓ Ganze Packungen, günstigste Mischung, Einkauf über alle Räume zusammen
- ✓ Kosten je Raum aus eigenen Preisen
- ✓ Ablauf mit Trockenzeiten
- ✓ Räume aus „Wohnung planen“, CSV-Import, PDF, CSV und SVG
- ✓ KI legt einen Raum an (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt)
- ◐ Verlegeplan nur für rechteckige Räume; diagonal nur als Überschlag
- ✗ Messen mit Kamera oder Laser, Fotos am Aufmaß
- ✗ Marktpreise und Bestellung (bewusst: Preise trägt die Person ein)
- ✗ Abrechnung nach VOB/C

## Bedienkonzept (wie ein Aufmaßblatt)
Links die Räume, in der Mitte Zeichnung, Maße und Rechenweg, rechts die Arbeiten mit Verbrauch, Packungen und Preis. Einkaufsliste, Ablauf und Quellen liegen in eigenen Ansichten. Eine goldene Hauptaktion je Ansicht.

## Nächste Schritte
1. Räume mit Nischen und L-Form im Verlegeplan
2. Arbeitszeit je Arbeit aus eigener Eingabe
3. Fotos am Raumblatt
