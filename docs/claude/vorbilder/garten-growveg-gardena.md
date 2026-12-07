# Vorbild-Analyse Garten planen: GrowVeg Garden Planner, GARDENA myGarden, BUND-Mischkulturtafel (Clean-Room)

- Programme: „Garten planen“
- Vorbilder: GrowVeg Garden Planner (proprietär), GARDENA myGarden (proprietär, kostenlos), Mischkulturtafel des BUND (geschützte Broschüre). Nur Funktionsumfang und Bedienung aus Anleitungen und Produktseiten – kein Code, keine Grafiken, keine Texte, keine Pflanzendaten übernommen.
- Quellen (abgerufen 07.12.2026): growveg.com/guides/using-the-garden-planner-to-make-the-most-of-your-garden/ (gelesen) · gardena.com/de/mygarden, gardena.com/at/gartenmagazin/my-garden/sprinklersystem-planer/ und heise.de/-5027560 (nur als Suchauszug) · Mischkultur-Broschüre des BUND (gelesen)
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Haus/Garten.cs`, `GartenKatalog.cs`). Zahlen für Abstände, Pflanzfenster und Reifetage aus USDA Home and Garden Bulletin 202 und USDA Yearbook 1977 (Werke der US-Bundesregierung, in den USA gemeinfrei). Haupt-Vorbild: GrowVeg.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| GrowVeg | Plan zeichnen, Pflanzenzahl aus dem Abstand, Termine aus dem Frostdatum, Warnung bei der Fruchtfolge, Folgeplan, Pflanzenliste | Anleitung |
| GARDENA myGarden | maßstäblicher Plan mit Rasen, Wegen und Objekten, Beispielgärten, Planung der Beregnung mit Einkaufsliste | Produktseite, Suchauszug |
| BUND-Broschüre | gute und ungünstige Nachbarn im Gemüsebeet | Broschüre |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Maßstäblicher Plan mit Beeten, Wegen, Bäumen, Rasen, Gebäuden und Kompost
- ✓ Pflanzenzahl aus Reihen- und Pflanzabstand
- ✓ Aussaat, Auspflanzen und Ernte zum letzten Frost
- ✓ Mischkultur-Hinweise mit Quelle
- ✓ Fruchtfolge über mehrere Jahre und Folgejahr planen
- ✓ Aufgabenliste mit Kalenderdatei (ICS)
- ✓ Erde, Mulch und Wasser mit Rechenweg
- ✓ Eigene Pflanzen, CSV-Import, PDF und SVG
- ✓ KI legt ein Beet an (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt)
- ◐ Frostdatum: Eingabe von Hand statt Wetterstation (kein Netzabruf)
- ◐ Pflanzen: 34 Gemüsearten und Kräuter statt mehrerer hundert; eigene lassen sich ergänzen
- ✗ Planung der Beregnung mit Leitungen und Düsen
- ✗ Quadratbeet-Ansicht, Schattenverlauf, runde Flächen außer Bäumen

## Bedienkonzept (wie GrowVeg)
Links Gartenjahr, Frostdatum und Pflanzensuche, in der Mitte der Plan zum Ziehen, rechts das gewählte Beet mit Pflanzstreifen und Hinweisen. Fruchtfolge, Aufgaben, Mengen und Quellen liegen in eigenen Ansichten. Eine goldene Hauptaktion je Ansicht.

## Nächste Schritte
1. Mehr Pflanzen aus freien Quellen mit deutschen Aussaatzeiten
2. Frühbeet und Vlies verschieben die Termine
3. Frei geformte Beete
