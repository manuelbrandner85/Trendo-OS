# Vorbild-Analyse Plugins & Add-ons bauen: Yeoman, Blender Extensions (Clean-Room)

- Programme: „Plugins & Add-ons bauen“
- Vorbilder: Yeoman (Generatoren für Erweiterungen), Blender Extensions. Nur Funktionsumfang und Verhalten – kein Code, keine Texte übernommen.
- Quellen (08.12.2026): Blender-Handbuch „Extensions“, VS Code „Extension Manifest“, Godot „Making plugins“, Obsidian „Manifest“. Was hier zu Yeoman steht, ist allgemeines Fachwissen.
- Werkzeuge: Blender (GPL), Godot (MIT), VS Code und Node.js (MIT) ruft Trendo nur auf, wenn sie auf dem PC sind; nichts davon liegt Trendo bei. Erzeugung, Prüfung und Verpackung: eigener Kern in C# (`src/Trendo.Core/Entwickeln/Addon/`).

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Gerüst mit Manifest, Befehlen, Einstellungen und Oberfläche je Programm
- ✓ Prüfung des Manifests nach den aktuellen Regeln, Versionsbereich
- ✓ Installierbares Paket (ZIP, VSIX)
- ✓ Echte Probe in Blender, Godot und VS Code mit leerem Profil
- ◐ Obsidian: Probe nur gegen eine nachgebaute Schnittstelle
- ◐ Oberfläche: Knöpfe und Einstellungen, keine frei gestalteten Fenster
- ✗ Fremde Pakete einbinden (Python Wheels, npm)
- ✗ Veröffentlichen in Sammlungen und Marktplätzen (bewusst nicht)

## Bedienkonzept
Fünf Ansichten: Add-on, Befehle, Einstellungen, Code, Prüfen. Ein Befund oder Fehler springt zur Stelle.

## Nächste Schritte
1. Symbolbild für das Add-on
2. Probe in Obsidian selbst, wenn es installiert ist
3. Weitere Programme wie Krita oder GIMP
