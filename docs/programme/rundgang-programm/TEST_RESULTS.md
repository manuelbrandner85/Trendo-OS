# Architektur-Rundgang – Testergebnisse

Studio: Architektur-Rundgang (STUDIO-ARCHTOUR-01) · Bereich: 3D & Spiele · Seite: `rundgang-programm` · Stand: 0.9.141 (Stand 2b4152d)

Lauf: `app.trx, kern.trx`

Bestanden 6 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0824b ECHT: lokale KI (Ollama) in allen drei Studios – nur mit TRENDO_T0824B_ECHT | übersprungen |
| T-0824b Rundgang KI: Kamerapunkt erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Standort bleibt unsichtbar; Vorhandenes ist geschützt | ✓ bestanden |
| T-0824b Rundgang Video: Abbruch speichert nichts und räumt auf; FFmpeg-Fehler steht verständlich da; ohne FFmpeg ein nächster Schritt; mit echtem FFmpeg entsteht ein MP4 | ✓ bestanden |
| T-0824b Rundgang: Grundriss aus „Wohnung planen“ kommt als Kopie, offen und aus Datei; kaputte und leere Pläne ändern nichts; das Original bleibt | ✓ bestanden |
| T-0824b Rundgang: KI-Sperre und Claude-Brücke – den Grundriss übernimmt nur die Person | ✓ bestanden |
| T-0824b Rundgang: Knopfleiste aus → Menü „Beispielwohnung begehen“, „Kamerapunkt merken“, „Bild rechnen“ (Blender-Ersatz) → Bild | ✓ bestanden |
| T-0824b Rundgang: gehen mit Taste, Tür zu hält auf und geht beim Berühren auf, Karte und Raumwahl springen, Licht und Raum ändern, Export HTML, GLB, Ansicht, Bilder | ✓ bestanden |
