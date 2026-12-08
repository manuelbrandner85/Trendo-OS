# Vorbild-Analyse Figuren & Animation: Cascadeur, Mixamo, Rigify (Clean-Room)

- Programme: „Figuren & Animation“
- Vorbilder (Stand 08.12.2026, öffentliche Seiten und Suchergebnisse gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Cascadeur | Haltungen mit wenigen Griffen, Schwerpunkt, Zeitleiste; braucht ein Rig | Hilfeseiten | cascadeur.com/help/autoposing, cascadeur.com/help/rig/advanced_rigging |
| Mixamo | Figur hochladen, fertige Bewegungen übertragen, am Platz oder vorwärts | Produktbeschreibung | mixamo.com |
| Rigify | Skelett aus Bausteinen in Blender | Blender-Erweiterung | Handbuchseite nicht belegt gelesen |

- Gewählt: Griffe und Zeitleiste wie Cascadeur, Übertragen wie Mixamo. Kein Code, keine Bewegungsdaten und keine Figuren übernommen.
- Bewusst anders: Gehen, Laufen, Sitzen und Springen werden für die Maße der Figur gerechnet und gemessen (Füße, Boden, Gelenke, Schleife). Alles läuft auf dem eigenen PC.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ GLB lesen, FBX und DAE über assimp, Skelett erkennen und von Hand zuordnen
- ✓ Prüfung von Gewichten, Maßstab, Namen, Ausrichtung und Lizenz
- ✓ Haltung mit Griffen und Winkeln, Gelenkgrenzen, Schwerpunkt
- ✓ Zeitleiste mit Schlüsselbildern und Kurven
- ✓ Stehen, Gehen, Laufen, Sitzen, Springen
- ✓ BVH und GLB-Bewegungen übertragen, Bewegungen verketten und überblenden
- ✓ Ausgabe als GLB, Blender, Unreal und Godot
- ✗ Skelett für eine Figur ohne Knochen bauen (Auto-Rigging)
- ✗ Gesichtsmimik, einzelne Finger, Stoff
- ✗ Sprung- und Wurfphysik für eigene Haltungen

## Bedienkonzept
Vier Ansichten in Arbeitsreihenfolge: Figur, Haltung, Bewegung, Bild.

## Nächste Schritte
1. Skelett für Figuren ohne Knochen
2. Mimik über Formschlüssel
