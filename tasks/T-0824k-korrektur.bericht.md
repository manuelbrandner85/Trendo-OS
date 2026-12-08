# T-0824k Korrekturrunde 3D & Spiele – Bericht

Zweig `claude/T-0824i-spiele`, Basis `be5562476`. Nicht nach main, kein Release, kein Volltest.

Alle 32 Befunde ließen sich nachvollziehen und sind behoben.

## Schwer

| Nr. | Jetzt |
|---|---|
| 1 Mixamo | Jede Bewegung merkt sich ihre Herkunft, auch nach Umwandeln, Kopieren, Überblenden, Speichern und Laden. GLB, .blend, Unreal und Godot sind dann gesperrt. Beim Einlesen gibt man die Herkunft an, der Hinweis sagt, dass Trendo umbenannte Knochen nicht sicher erkennt. Getestet für GLB, BVH, FBX und DAE (FBX und DAE mit Ersatz für assimp) |
| 2 Claude | Claude speichert und exportiert in Pixel-Spiele, Mods, Materialien, Figuren, Spiel-Sound und Brettspiele. Exporte bekommen einen freien Namen, eine fremde Datei wird nur mit Ja ersetzt. Godot startet Claude über den Abo-Weg. Der Rundgang bleibt geschützt, die Mixamo-Sperre gilt auch für Claude. `rg-film` läuft höchstens 8 Stunden, mit Fortschritt und Abbruch |

Grenzen bei 2: Claudes Änderungen prüft weiter der vorhandene Rechtekern. Persönliche Dateien einlesen bleibt der Person vorbehalten. Kein Schutz anderer Seiten ist geändert.

## Wichtig

| Nr. | Jetzt |
|---|---|
| 3 Blender | Dokument oder Trendo schließen bricht ab. Der eigene Prozess hängt an einem Job-Objekt und endet auch bei Fehlern |
| 4 Zurückspringen | Fertige Berechnungen melden sich nur, wenn die Person woanders ist |
| 5 Mikrofon | Endet beim Verlassen und Schließen, hat eine Höchstdauer und einen Hinweis. Beim Verlassen liegt die Aufnahme im Dokument, in dem sie begann |
| 6 Anhören | Endet beim Verlassen der Seite |
| 7 GLB | Primitives × Instanzen vorab begrenzt, Einlesen im Hintergrund mit Abbruch |
| 8 Mods | Alle Sieger werden gesetzt, dann einmal geprüft. Die Meldung nennt den richtigen Mod |
| 9 Tiled | Die vier Fälle aus dem Befund stimmen |
| 10 Kartennamen | Die letzte passende Wortmarke zählt |
| 11 Unreal-Normalen | Prüft den Dateinamen |
| 12 Schachtel | Pappe und Laschen eingerechnet, mit 0,5, 1 und 2 mm gegen eine getrennte Rechnung geprüft |
| 13 Zu hoher Wurf | Feldwirkung nur nach einem Zug |

## Klein und Sichtprüfung

| Nr. | Jetzt |
|---|---|
| 14, 15, 16 | Verständliche Meldung bei `null`, CSV-Rückweg und Tabulator-Dateien, Farbkarten linear verkleinert und Normalen normiert |
| 17 | Laufen bis 5 m/s in den Gelenkgrenzen, schnelle Bewegungen mit 60 Hz |
| 18, 19, 20 | `tone()` nur als echter Aufruf. Godot-Klangskript wie das Studio. Nach „gewonnen“ kein „verloren“, Schüsse prüfen ihre Fläche, gleich in C#, HTML und Godot |
| 21 | Die Anzeige sagt, in welcher Runde Schluss ist. Minuten zählen gespielte Züge |
| 22, 23, 24, 25 | Zwischenordner erst nach der Prüfung, .blend-Export mit Abbruch, FFmpeg im Hintergrund ohne Teildateien, Klangpaket vor dem Umrechnen begrenzt, jedes PNG nur einmal geladen |
| 26, 27 | Frage vor dem Browser-Export (mit Namen, ohne, abbrechen). Frage bei verschiedenen Nordrichtungen |
| 28 | Lange Namen mit „…“ und Tooltip, gleich aussehende mit Nummer. Beim Ansehen des Bildes gefunden: „Baumkrone oben“ und „Baumkrone unten“ hatten beide Nr. 1 und 2. Jetzt 1 bis 4 |
| 29 | Stuhl neu: vier Beine, Pfosten aus einem Stück, Zargen, gebogene Lehne dazwischen, Fasen, Kissen mit Keder. Die Figur sinkt 10 bis 37 mm ins 40 mm dicke Kissen (`sitz-messung.txt`). Gilt auch in „Wohnung planen“ und im Rundgang |
| 30, 31 | Zeichenwerkzeuge nur in „Zeichnen“ und „Karte“. „Mod auswählen …“ oder eine Erklärung |
| 32 | Platzhalter in Textfeldern aller Programme: vorher 2,09 bis 2,71:1, jetzt 5,55 bis 7,37:1. Gemessen in 5 Stilen × 3 Designs, mit und ohne Fokus (`kontrast-nachher.txt`) |

## Offen gebliebene Fragen

- **Fragt jeder Export vor dem Überschreiben? Nein.** Der Knopf „Exportieren“ der gemeinsamen Hülle (`ExportRun`, Ziel aus `ProgramExportTarget`) schreibt auf Titel plus Endung im Programmordner und ersetzt eine vorhandene Datei in allen Programmen ohne Frage. Claude fragt oder nimmt einen freien Namen. Das ist gemeinsamer Kern und hier nicht umgebaut. Es braucht eine Entscheidung: fragen oder durchnummerieren.
- **A-Pose und Z oben:** geprüft, Test grün.
- **`spielklang.json`:** Ein Test vergleicht jetzt jedes Feld mit `SCHEMA.md`. Die Felder stimmten, zwei Regeln aus Nr. 19 sind ergänzt.
- **Ton-Tests:** `T0824iTonTests` läuft im Kern-Testprojekt. Die App-Datei `T0824iTonUiTests.cs` gehört zur Klasse `T0824aSpiele_Ui` und läuft dort mit.

## Rot auf der Basis

`reports/T-0824k/rot/`: Kern 32 von 50 (`kern-1`), 41 von 63 (`kern-2`, enthält die Tests aus `kern-1`), 14 von 22 (`kern-3`), 2 von 3 (`kern-4`), App 39 von 39 (`app-1`) und 1 von 1 (`app-2-stuhl`). Die grünen Fälle sichern Verhalten, das schon stimmte.

## Tests

Rohlogs: `reports/T-0824k/logs/`.

| Lauf nach der letzten Codeänderung | Ergebnis | Log |
|---|---|---|
| Release-Build | 0 Fehler | `build-release.txt` |
| App, 165 Klassen | 980 Tests: 963 grün, 0 rot, 17 übersprungen | `app-hauptlauf.txt` |
| Kern, gezielter Filter | 1832 Tests: 1820 grün, 1 rot, 11 übersprungen | `kern.txt` |
| Godot 4.7.2 und Edge ohne Fenster, echt | 22 Tests: 22 grün | `echt-godot-browser.txt` |

- Die Läufe begannen vor dem letzten Commit und nennen im Kopf noch `6e63c96d7`. Gebaut war schon derselbe Code.
- Rot im Kern: `T0823k_Reno.Nie_schlechter_als_vorher…` misst Rechenzeit (95 % unter 53,9 ms, längster 178 ms) und fiel unter der Last des großen Laufs. Der Code dort ist unverändert. Allein dreimal grün (`reno-einzeln.txt`).
- Übersprungen im Kern: 6 Echtläufe mit Godot und Browser (im eigenen Lauf grün). Ohne eigene Umgebung bleiben pytiled-parser, Messung T-0821c, Systemabfrage T-0821a, Claude echt T-0688 und arduino-cli T-0823b.
- Übersprungen in der App: 12 Echtläufe mit lokaler KI und 5 mit dem Claude-Abo, jeweils nur mit eigener Umgebungsvariable.
- `Claude_Ui.Test_mode_starts_nothing` fiel in einem früheren Zwischenlauf, weil er systemweit neue Prozesse zählt und eine fremde PowerShell sah. Im Endlauf grün.

## Bilder

`reports/T-0824k/bilder/`, alle angesehen, Prüfsummen in `SHA256SUMS`.

## Ehrlich

- Kein Volltest. Einmal lief ein App-Testlauf ohne Klassenfilter rund 3 Minuten als ungewollter Volltest und wurde gestoppt.
- Mikrofon, Lautsprecher, Unreal, echtes assimp und echte Mixamo-Dateien sind nicht geprüft.
- Die neuen Wege zum Blender-Abbruch sind mit einem Ersatzprogramm geprüft, nicht mit echtem Blender.
- Das Cycles-Bild entstand mit den Produktskripten in einem sichtbaren Blender. Trendo selbst startet Blender ohne Fenster.
- Die Beispielfigur wirkt auch im neuen Bild nicht ganz echt, vor allem Hände und Haare.
- Eingelesene Bewegungen aus GLB und BVH werden mit rund 30 Hz abgetastet.
- Ein eigener Blender-Start schrieb beim Beenden Blenders Wiederherstellungsdatei `quit.blend` im Temp-Ordner neu. Danach abgestellt.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Etappe 3D & Spiele
- Verwendete Sprachen: C#, Python (Blender), JavaScript, GDScript
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Korrekturen an vorhandenem Code, kein gemessener Engpass, den Rust lösen würde
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: Platzhalter-Kontrast von mindestens 2,09 auf mindestens 5,55:1
- Offene Probleme: Überschreiben beim Export der gemeinsamen Hülle
