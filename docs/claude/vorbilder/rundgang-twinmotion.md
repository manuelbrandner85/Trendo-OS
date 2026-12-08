# Vorbild-Analyse Architektur-Rundgang: Twinmotion, Enscape, Sweet Home 3D (Clean-Room)

- Programme: „Architektur-Rundgang“
- Vorbilder (Stand 08.12.2026, öffentliche Seiten und Suchergebnisse gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Twinmotion | Sonne nach Datum, Uhrzeit, Ort und Nordrichtung, Kamerapunkte, Bild und Video | Handbuch | dev.epicgames.com/documentation/twinmotion (Ambience settings, Creating and exporting media, Export settings for videos) |
| Enscape | Rundgang als eigenständige Datei für den Browser | Hilfeseiten | learn.enscape3d.com (Web Standalone Export) |
| Sweet Home 3D | Rundgang im eigenen Grundriss, Augenhöhe einstellbar | Produktseite | sweethome3d.com/features.jsp |

- Gewählt: Sonne und Kamerapunkte wie Twinmotion, Browser-Rundgang wie Enscape, Grundriss und Augenhöhe wie Sweet Home 3D. Kein Code, keine Modelle und keine Texturen übernommen.
- Bewusst anders: Wände, Möbel und geschlossene Türen halten auf. Der Grundriss kommt als Kopie aus „Wohnung planen“. Alles läuft auf dem eigenen PC, die HTML-Datei lädt nichts nach.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Grundriss mit mehreren Geschossen, Türen, Fenstern, Treppe und Möbeln übernehmen
- ✓ Gehen mit Tastatur und Maus, Augenhöhe, Kollision, Türen, Treppe
- ✓ Sonnenstand nach Datum, Uhrzeit, Ort und Nordrichtung, Lampen
- ✓ Boden und Wandfarbe je Raum
- ✓ Kamerapunkte, Kamerafahrt durch die Türen, Ansichten als Bild
- ✓ Fotoreales Bild mit Blender, Video mit Blender oder schneller Vorschau und FFmpeg
- ✓ Ausgabe als GLB und als HTML-Rundgang ohne Internet
- ◐ Umgebung: Rasen, Hecke und Himmel, kein echtes Grundstück
- ◐ Dach: gerade Decken, keine Dachschrägen
- ✗ VR-Brille, Wetter, Personen, eigene Möbelmodelle

## Bedienkonzept
Vier Ansichten in Arbeitsreihenfolge, links die Einstellungen, rechts das Bild mit Karte.

## Nächste Schritte
1. Dachschrägen aus dem Grundriss
2. Eigene Möbel als GLB
