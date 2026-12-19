# Grundriss & Wohnen – Testergebnisse

Studio: Wohnung planen (SPEC-01) · Bereich: Technik & Fachgebiete · Seite: `architektur` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 36 · Fehlgeschlagen 0 · Übersprungen 3 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| IFC-Ansicht: Menüband „IFC ansehen“ exportiert und öffnet die 3D-Ansicht; bereit → Datei als Base64; geladen → Bauteile; nochmal klicken schließt | ✓ bestanden |
| IFC-Oberfläche: ohne Einrichtung klarer Hinweis; mit IfcOpenShell → .ifc im Ordner Grundrisse, Kontrollbericht, Hilfsdateien aufgeräumt | ✓ bestanden |
| SPEC-01 F08: Fliesenbedarf | ✓ bestanden |
| SPEC-01 F09: Tapetenrollen | ✓ bestanden |
| SPEC-01 F10: Möbel-Stellprüfung | ✓ bestanden |
| SPEC-01 F11: Heizlast-Schätzung | ✓ bestanden |
| SPEC-01 F12: Licht-Bedarf | ✓ bestanden |
| SPEC-01 F13: Kostenschätzung Renovierung | ✓ bestanden |
| SPEC-01 F14: Treppe berechnen | ✓ bestanden |
| SPEC-01 F15: Wohnfläche nach WoFlV | ✓ bestanden |
| SPEC-01 F16: Raumliste als CSV | ✓ bestanden |
| SPEC-01 UI Ausbau: Material, Tapete, Heizung, Licht, Treppe und Wohnfläche direkt in den Eigenschaften | ✓ bestanden |
| SPEC-01 UI: Bogenwand – Anfang und Ende klicken, Wölbung eintippen, Radius stimmt; Nordrichtung dreht den Nordpfeil; Rückgängig | ✓ bestanden |
| SPEC-01 UI: Grundriss – Vorlage, Raum auswählen und umbenennen, Boden wählen, Wandlänge eintippen, Plan prüfen, 3D, Exporte | ✓ bestanden |
| SPEC-01 UI: Grundriss – leerer Plan, Raum mit der Maus aufziehen, Tür und Fenster setzen, Möbel stellen und ziehen, Entf, Rückgängig | ✓ bestanden |
| SPEC-01 UI: Wand-Werkzeug – Wandzug Punkt für Punkt, Länge tippen + Enter, Esc beendet | ✓ bestanden |
| SPEC-01: Raumplaner rechnet Fläche, Farbe, Boden, Leisten und speichert dauerhaft | ✓ bestanden |
| Studio-Seiten: Überschrift ist der Name aus dem Studio-Katalog | ✓ bestanden |
| T-0257 UI: Doppelklick erkennt Raum, Raum Punkt für Punkt (Enter), Bemaßen mit drei Klicks, Text setzen und ändern | ✓ bestanden |
| T-0257 UI: Geschoss anlegen und wechseln, Vorlage-Bild laden und Maßstab über zwei Klicks festlegen, OBJ-Export | ✓ bestanden |
| T-0280 UI: 3D-Ansicht zeigt echte Möbelmodelle statt Kisten | ✓ bestanden |
| T-0280 UI: Foto-Ansicht – Raumansicht mit gewähltem Raum, Fortschritt, Abbrechen, Bild zeigen und speichern | ✓ bestanden |
| T-0280 UI: Modell aus der 3D-Bibliothek im Möbelkatalog wählen und stellen – Maße aus dem Modell, in 3D als Modell | ✓ bestanden |
| T-0280 UI: Ohne Blender klare Meldung statt Absturz | ✓ bestanden |
| T-0747 UI: CNC – „Aus DXF/SVG …“ → Bahnen mit Versatz; Haltestege eintippen; Rückgängig; Rechtsklick-Menü; Export .nc | ✓ bestanden |
| T-0747 UI: Grundriss – „DXF einlesen …“ → Wände, Tür, Räume; Rückgängig; Wand ändern; Export DXF liest sich wieder | ✓ bestanden |
| T-0747-fix UI: Fräser-Ø/Vorschub geändert → Bahnen aus der Zeichnung neu (ein Schritt); geht es nicht, ist der Export gesperrt | ✓ bestanden |
| T-0747-fix UI: große DXF (12 000 Linien) im Hintergrund – Karte mit Abbrechen, Ergebnis als ein Schritt; Abbrechen ändert nichts | ✓ bestanden |
| T-0747-fix2 UI: Trendo CAD zeigt, dass eine Zoll-DXF in mm umgerechnet wurde | ✓ bestanden |
| T-0775 ECHT Technik: Claude verschiebt im Programm „Grundriss & Wohnen“ eine Wand im offenen Plan – Strg+Z nimmt es zurück (nur mit TRENDO_ECHT_CLAUDE) | übersprungen |
| T-0776 echt: Wohnung planen (SPEC-01) – fremde Wohnungs-DXF in Trendo bearbeitet und als DXF exportiert; FreeCAD 1.1 liest Wände und Umriss in Plangröße | übersprungen |
| T-0824b ECHT: lokale KI (Ollama) in allen drei Studios – nur mit TRENDO_T0824B_ECHT | übersprungen |
| T-0824b Rundgang KI: Kamerapunkt erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Standort bleibt unsichtbar; Vorhandenes ist geschützt | ✓ bestanden |
| T-0824b Rundgang Video: Abbruch speichert nichts und räumt auf; FFmpeg-Fehler steht verständlich da; ohne FFmpeg ein nächster Schritt; mit echtem FFmpeg entsteht ein MP4 | ✓ bestanden |
| T-0824b Rundgang: Grundriss aus „Wohnung planen“ kommt als Kopie, offen und aus Datei; kaputte und leere Pläne ändern nichts; das Original bleibt | ✓ bestanden |
| T-0824b Rundgang: KI-Sperre und Claude-Brücke – den Grundriss übernimmt nur die Person | ✓ bestanden |
| T-0824b Rundgang: Knopfleiste aus → Menü „Beispielwohnung begehen“, „Kamerapunkt merken“, „Bild rechnen“ (Blender-Ersatz) → Bild | ✓ bestanden |
| T-0824b Rundgang: gehen mit Taste, Tür zu hält auf und geht beim Berühren auf, Karte und Raumwahl springen, Licht und Raum ändern, Export HTML, GLB, Ansicht, Bilder | ✓ bestanden |
| Wohnung UI: Uhrzeit und Monat gehen als echter Sonnenstand in die Szene, ohne Wahl bleibt das Licht wie bisher | ✓ bestanden |
