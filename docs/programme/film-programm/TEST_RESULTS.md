# Filme machen – Testergebnisse

Studio: Filme machen (STUDIO-FILM-01) · Bereich: Kreativ & Medien · Seite: `film-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 8 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Film mit echtem FFmpeg, vom Klick bis zur Datei: Beispiel-Kurzfilm, Clips über die Dateiauswahl, Foto auf eine Einstellung gelegt, Musik, Klick auf „Film rendern“ → MP4 und SRT; ffprobe prüft Dauer, Spuren, Auflösung; danach „Im Videoschnitt weiterbearbeiten“ | ✓ bestanden |
| Film rendern: Fortschritt und Abbrechen (Export und Tafeln im Test ersetzt) – der Balken erscheint, „Abbrechen“ beendet den Lauf, es bleibt keine Datei | ✓ bestanden |
| Film-KI: „Drehbuch mit KI schreiben“ schreibt Drehbuch und Shotliste ins offene Dokument (KI im Test ersetzt), ein Schritt, rückgängig; unbrauchbare Antwort ändert nichts; der KI-Auftrag „Drehbuch-Gerüst“ landet im Dokument; Rendern startet dabei nie | ✓ bestanden |
| Film: Beispiel öffnen, Drehbuch als Seite, Einstellungen vorschlagen, Figuren übernehmen, Beschreibung bleibt, Export und Rückgängig | ✓ bestanden |
| Film: Drehbuch aus einer fremden Fountain-Datei öffnen; ein Dokument aus Teil 1 (ohne Material und Schnitt-Einstellungen) bleibt lesbar | ✓ bestanden |
| Film: Leerzustand zeigt den ersten Schritt; Fotos ohne Drehbuch werden zu Einstellungen; Auswahl, Tastatur (Pfeile, Alt+Pfeil, Entf), Rechtsklick-Menü, Dauer ändern, Rückgängig | ✓ bestanden |
| Film: PDF ohne typst meldet verständlich, was fehlt | ✓ bestanden |
| T-0790 M2b Storyboard (Film): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ beendet sd-cli, kein Bild | ✓ bestanden |
