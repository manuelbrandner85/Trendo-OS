# STUDIO-PIXELGAME-01 – Pixel-Spiele: Funktionskatalog

Funktionen nach den Vorbildern (GB Studio, Aseprite, PICO-8, TIC-80 – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/pixelspiele-pico8.md`), Stand 08.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824aPixelTests = Kern, T0824aSpiele_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| PG-01 | Zeichnen mit sieben Werkzeugen, Spiegel, Drehen, Maus und Tastatur | Aseprite | Punkte einzeln verglichen, ein Strich = ein Rückgängig-Schritt | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-02 | Palette, Ebenen, Einzelbilder, Zwiebelhaut, Vorschau | Aseprite | Reihenfolge und Grenzen geprüft | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-03 | Kachelkarte mit zwei Schichten, Kollision und Größe | GB Studio | Gemalte Felder im Spiel fest, einseitig oder gefährlich | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-04 | Figuren mit Verhalten, Leben, Tempo und Schuss, Plätze auf der Karte | GB Studio | Jedes Verhalten im Vergleichsspiel | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-05 | Regeln aus Wenn und Dann, als Satz lesbar | GB Studio | Regel angelegt, Spiel verhält sich danach so | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-06 | Vorlagen Jump ’n’ Run, Abenteuer von oben, Weltraum und leeres Spiel mit eigenen Grafiken | PICO-8 | Bis zum Ziel gespielt; die drei Vorlagen auch bis zur Niederlage | umgesetzt | T0824aPixelTests |
| PG-07 | Sofort spielen mit Tastatur und Controller, Pause, ab Level | PICO-8 | Echte Tasten, Controller nur mit Ersatz | umgesetzt | T0824aSpiele_Ui |
| PG-08 | Feste Zeitschritte: gleiche Eingaben, gleicher Verlauf | – | Zwei Läufe und Kopien mittendrin gleich | umgesetzt | T0824aPixelTests |
| PG-09 | „Ist es schaffbar?“ mit Vorspielen des Wegs | – | Gefundener Weg führt zum Ziel, Abbrechen geht | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-10 | Export als eine HTML-Datei ohne Internet | PICO-8 | Code der Datei Schritt für Schritt gleich wie im Studio | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-11 | Export als Godot-Projekt, „In Godot spielen“ startet das vorhandene Godot | – | Echter Lauf des Projekts in Godot 4.7.1: jeder Schritt und das letzte Bild gleich | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-12 | Bilderbogen als PNG mit JSON | Aseprite | Maße, Anzahl und Lizenzen geprüft | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-13 | PNG und Tiled-Karten einlesen, immer als neuer Teil | PICO-8, Tiled | Kaputte, riesige und feindliche Dateien ändern nichts | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-14 | KI fügt eine Regel hinzu (Vorschau, Ja, Rückgängig) | – | Alles andere geschützt | umgesetzt | T0824aPixelTests, T0824aSpiele_Ui |
| PG-15 | Ton zu acht Ereignissen: eigene Klänge, Klänge aus „Spiel-Sound & Musik“ oder einem Klangpaket, Ton aus mit M, Lizenzliste im Export | PICO-8 | Verlauf mit und ohne Ton gleich; feindliche Pakete ändern nichts; echter Godot-Lauf ohne Lautsprecher | umgesetzt | T0824iTonTests, T0824aSpiele_Ui |
