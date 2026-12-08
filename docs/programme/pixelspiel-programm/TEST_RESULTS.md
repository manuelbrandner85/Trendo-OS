# Pixel-Spiele – Testergebnisse

Studio: Pixel-Spiele (STUDIO-PIXELGAME-01) · Bereich: 3D & Spiele · Seite: `pixelspiel-programm` · Stand: 0.9.141 (Stand 715433a)

Lauf: `app-waechter.trx, kern.trx`

Bestanden 10 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0824a ECHT: lokale KI (Ollama) – nur mit TRENDO_T0824A_ECHT | übersprungen |
| T-0824a Einlesen: PNG und Tiled kommen dazu statt zu ersetzen, Herkunft ist Pflicht, Kaputtes ändert nichts; während die KI bedient, geht es nicht | ✓ bestanden |
| T-0824a Exporte: HTML, Godot-ZIP, Bilderbogen mit JSON | ✓ bestanden |
| T-0824a KI: Regel erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; KI sieht keine Bildpunkte und darf sonst nichts ändern; Claude kann nichts einlesen | ✓ bestanden |
| T-0824a Karte, Figuren, Regeln: Kacheln malen, Figur und Start setzen, Größe ändern, Figur und Regel einstellen – und das Spiel verhält sich danach so | ✓ bestanden |
| T-0824a Pixel-Spiele: Im Kinderprofil startet kein Godot, spielen im Studio geht | ✓ bestanden |
| T-0824a Pixel-Spiele: Knopfleiste aus → Regel, Bild, Level, Kachel, Figur, Ansichten und Spielen über das Menü | ✓ bestanden |
| T-0824a Pixel-Spiele: „In Godot spielen“ schreibt das Projekt und startet das gefundene Godot; fehlendes Godot, Startfehler, KI und Kinderprofil mit klarer Antwort | ✓ bestanden |
| T-0824a Spielen: Pfeiltaste und Controller-Ersatz bewegen die Figur, P hält an, Meldungen setzen das Spiel nicht zurück, Band bis zum Ziel, Esc zurück zur Karte | ✓ bestanden |
| T-0824a Zeichnen: Maus und Tastatur malen, Spiegel, Ebene, Einzelbild, Füllen, Aufnehmen, Farbe; jeder Strich ist ein Rückgängig-Schritt | ✓ bestanden |
| T-0824a „Ist es schaffbar?“: findet den Weg und spielt ihn vor; ohne Ziel sagt Trendo ehrlich, was das heißt; abbrechen geht | ✓ bestanden |
