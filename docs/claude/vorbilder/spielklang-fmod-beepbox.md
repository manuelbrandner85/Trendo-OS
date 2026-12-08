# Vorbild-Analyse Spiel-Sound & Musik: FMOD Studio, Wwise, sfxr, BeepBox (Clean-Room)

- Programme: „Spiel-Sound & Musik“
- Vorbilder: FMOD Studio und Wwise (proprietär), sfxr und BeepBox (offen). Nur Funktionsumfang und Bedienung – kein Code, keine Klänge, keine Grafiken, keine Texte übernommen.
- Quellen (abgerufen 07.12.2026): beepbox.co (gelesen) · fmod.com/docs/studio/event-macro-controls-reference.html (nur als Suchauszug) · ITU-R BS.2217 und EBU R128 (nur als Suchauszug). Wwise und sfxr wurden nicht nachgesehen; was hier zu ihnen steht, ist allgemeines Fachwissen.
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Spiele/Klang/`). Haupt-Vorbild: FMOD Studio.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| FMOD Studio | Ereignisse mit Höchstzahl, Verhalten bei voller Zahl und Wichtigkeit; Musik nach Spielwerten | Suchauszug, Fachwissen |
| Wwise | Mischpult mit Absenken, Lautheit | Fachwissen |
| sfxr | Geräusch auf Knopfdruck, Regler, Zufall | Fachwissen |
| BeepBox | Notenraster je Spur, unterste Reihe Schlagzeug, Schleife wählbar | Webseite |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Klang-Erzeuger mit Reglern, Sorten und fester Saat
- ✓ Ereignisse mit Varianten, Zufall, Wichtigkeit, Höchstzahl und Mindestabstand
- ✓ Musik in Abschnitten und Spuren, taktgenauer Wechsel nach Spiellage
- ✓ Noten- und Schlagzeugraster, MIDI
- ✓ Mischpult mit Gruppen, Absenken bei Sprache, Lautheit nach EBU R128
- ✓ Probelauf mit Lage-Regler und Protokoll
- ✓ Lizenzliste, Export mit WAV, OGG und JSON-Plan
- ✓ KI legt ein Ereignis an (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt)
- ◐ Anbindung an Godot und Unreal: Skripte liegen bei; das für Godot ist in Godot 4.7.2 gelaufen (T-0824i), das für Unreal in keiner Engine
- ◐ Spielwerte: eine Lage von 0 bis 100 statt beliebig vieler Parameter
- ✗ Räumlicher Klang mit Entfernung und Richtung
- ✗ Live-Verbindung zum laufenden Spiel
- ✗ Eigene Übergangsstücke zwischen Abschnitten

## Bedienkonzept (wie FMOD Studio)
Links die Liste, rechts der gewählte Klang oder das gewählte Ereignis. Musik, Mischpult, Probelauf und Lizenzen liegen in eigenen Ansichten. Eine goldene Hauptaktion zeigt den nächsten Schritt.

## Nächste Schritte
1. Skripte in Godot und Unreal ausführen und prüfen
2. Entfernung und Richtung je Ereignis
3. Übergangsstücke
