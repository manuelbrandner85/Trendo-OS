# Vorbild-Analyse Pixel-Spiele: GB Studio, Aseprite, PICO-8, TIC-80 (Clean-Room)

- Programme: „Pixel-Spiele“
- Vorbilder (Stand 07.12.2026, öffentliche Seiten gelesen; TIC-80 nur aus der Projektbeschreibung bekannt, nicht neu gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| GB Studio | Szenen, Figuren und Auslöser ohne Code, Kollision malen, Spiel sofort testen, Web-Export | Handbuch | gbstudio.dev/docs, 07.12.2026 |
| Aseprite | Ebenen × Einzelbilder, Zwiebelhaut, Bilderbogen als PNG mit JSON | Projektseite | github.com/aseprite/aseprite, 07.12.2026 |
| PICO-8 | Zeichnen, Karte und Spiel in einem Programm, feste Palette, HTML- und PNG-Export, Controller | Handbuch | lexaloffle.com/dl/docs/pico-8_manual.html, 07.12.2026 |
| TIC-80 | wie PICO-8, quelloffen (MIT) | Projektseite | tic80.com, nicht neu gelesen |

- Gewählt: GB Studio für Regeln ohne Code, Aseprite für das Zeichnen, PICO-8 für „alles in einem Fenster“.
- Bewusst anders: keine Programmiersprache, kein eigenes Cartridge-Format. Spiel, HTML-Datei und Godot-Projekt rechnen mit denselben Regeln und werden Schritt für Schritt verglichen. Trendo prüft auf Wunsch, ob ein Spiel schaffbar ist.
- Alle Grafiken, Level und Namen der Vorlagen sind selbst gemacht.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Stift, Radierer, Füllen, Linie, Rechteck, Aufnehmen, Verschieben, Spiegeln, Drehen
- ✓ Palette bis 48 Farben, Ebenen, Einzelbilder, Zwiebelhaut, laufende Vorschau
- ✓ Kachelkarte mit zwei Schichten, Kollision, Figuren und Startpunkt
- ✓ Regeln aus Wenn und Dann, ohne Code
- ✓ Drei spielbare Vorlagen und ein leeres Spiel
- ✓ Sofort spielen mit Tastatur und Controller, feste Zeitschritte
- ✓ HTML-Datei, Godot-Projekt, Bilderbogen mit JSON; PNG und Tiled einlesen
- ✓ Ton: eigene Klänge für acht Ereignisse im Studio, in HTML und Godot, andere aus „Spiel-Sound & Musik“ (T-0824i); keine Musik im Spiel
- ✗ Musik-Editor, Auswahlrahmen, Farbzyklen, Gespräche mit Auswahl, Spielstand speichern

## Bedienkonzept
Sechs Ansichten: Zeichnen, Karte, Figuren, Regeln, Spielen, Klänge.

## Nächste Schritte
1. Klänge aus „Spielklang“ in Studio, HTML und Godot
2. Auswahlrahmen und Kopieren im Zeichenfeld
3. Gespräche mit Auswahl
