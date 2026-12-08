# Vorbild-Analyse Materialien & Texturen: Substance 3D, Material Maker, Materialize (Clean-Room)

- Programme: „Materialien & Texturen“
- Vorbilder (Stand 08.12.2026, öffentliche Seiten und Suchergebnisse gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Substance 3D Painter und Sampler | Schichten, Foto zu Material, nahtlos machen, Ausgabevorlagen je Zielprogramm | Hilfeseiten | helpx.adobe.com/substance-3d-painter, helpx.adobe.com/substance-3d-sampler |
| Material Maker | Prozedurale Materialien, Ausgabe für Spiele-Engines, MIT | Projektseite | godotengine.org/showcase/material-maker |
| Materialize | Foto zu Höhe, Metall, Glätte, Normalen und Schattierung, nahtlos | Produktberichte | cgchannel.com/2018/10/free-tool-materialize-converts-photos-to-pbr-materials |

- Gewählt: Schichten wie Painter, Foto-Weg wie Materialize. Kein Code und keine Vorlagen übernommen.
- Bewusst anders: Jede Kachel hat ein echtes Maß in Zentimetern. Alle Karten werden auf Naht, Farbbereich, Metall und Normalen geprüft. Werte aus einem Foto heißen „geschätzt“.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Schichten aus prozeduralen Materialien, Schmutz, Kratzern und Kantenabrieb, nahtlos
- ✓ Farbe, Normalen (OpenGL und DirectX), Rauheit, Metall, Höhe, Schattierung
- ✓ Eigenes Foto: entzerren, Licht angleichen, nahtlos machen
- ✓ Kartensatz einlesen und prüfen
- ✓ Vorschau auf Kugel, Platte und eigenem Modell, fotoreal über Blender
- ✓ Ausgabe als PNG-Satz, GLB, Blender, Unreal (ORM) und Godot
- ✗ Freies Malen auf einem 3D-Modell
- ✗ Knotengraph

## Bedienkonzept
Vier Ansichten in Arbeitsreihenfolge: Schichten, Foto, Karten, Fotoreal.

## Nächste Schritte
1. Masken je Schicht malen
2. Eigene Schichtvorlagen speichern
