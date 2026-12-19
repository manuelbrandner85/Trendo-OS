# Trendo 3D-Druck – Architektur

Studio: 3D-Modelle erstellen (CORE-05) · Bereich: 3D & Spiele · Seite: `3d-druck` · Stand: 0.9.154 (Stand 8272234)

## Präsentation (Trendo.App)
- `src/Trendo.App/MainWindow.Print3D.cs`
- `src/Trendo.App/MainWindow.W4Studio3D.cs`

## Bedienelemente der Arbeitsfläche
- Druckplatte (3D) mit Schichten

## Fach-Engine (Trendo.Core)
- `Mesh3D`
- `Scene3D`
- `BambuFleet`
- `FriendlyError`
- `BambuIpChange`
- `Part3D`
- `AtomicFile`
- `BambuSerial`
- `Studio3D`
- `AmsPlan`

## Dateiformate (im Code belegt)
- .fbx
- .gcode
- .glb
- .gltf
- .jpg
- .json
- .obj
- .png
- .stl

## Externe Programme und Dienste
- Blender (optional, 3D-Fotos/Render)
- Ollama – lokale KI (optional)
- FFmpeg
- ambientCG (freie Materialien)
- Node.js (optional)

## Bausteine (Masterprompt 131 / 5)
Eigene Arbeitsseite ohne die gemeinsame Programm-Hülle – Dokumentmodell, Rückgängig und Bedienstufen sind hier nicht einheitlich.
