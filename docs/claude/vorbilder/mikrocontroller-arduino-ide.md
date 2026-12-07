# Vorbild-Analyse Mikrocontroller: Arduino IDE, PlatformIO, Wokwi (Clean-Room)

- Programme: „Mikrocontroller“
- Vorbilder (Stand 07.12.2026, öffentliche Seiten gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Arduino IDE 2 | Board und Anschluss wählen, prüfen, hochladen, serieller Monitor, Bibliotheken | Handbuch | docs.arduino.cc, 07.12.2026 |
| arduino-cli | dasselbe als Kommandozeile mit JSON-Ausgabe, GPL-3.0 | Handbuch | docs.arduino.cc/arduino-cli, 07.12.2026 |
| PlatformIO | Projektordner mit Einstellungen, viele Boards | Handbuch | docs.platformio.org, 07.12.2026 |
| Wokwi | Bauteile am gezeichneten Board, Simulation im Browser | Handbuch | docs.wokwi.com, 07.12.2026 |

- Gewählt: Arduino IDE für den Ablauf prüfen, hochladen, mitlesen; Wokwi für den Blick aufs Board.
- Bewusst anders: Trendo prüft die Belegung vor dem Übersetzen. arduino-cli wird nur als getrenntes Programm aufgerufen, nie mitgeliefert. Board-Zeichnungen sind eigene.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Uno R3, Nano, ESP32 DevKitC V4 und Pico mit Stiftfolge nach Herstellerunterlagen
- ✓ Pin-Planer mit Prüfung auf doppelte Belegung, reine Eingänge, Boot-Pins, Spannung und Strom
- ✓ Testprogramm aus dem Pinplan, Beispiele, Code-Editor
- ✓ Übersetzen mit Fehlerzeilen und Speicherbedarf
- ✓ Hochladen und serieller Monitor nach Vorschau und Ja
- ✓ Arduino-Ordner schreiben und einlesen
- ◐ Bibliotheken: feste Liste und eigener Name, keine Suche im Verzeichnis
- ✗ Simulation der Schaltung, Debugger, alter Nano-Bootloader, weitere Boards

## Bedienkonzept
Links Board und Bauteile, rechts Prüfung und Board von oben. Drei Ansichten: Pins, Code, Board.

## Nächste Schritte
1. Bibliotheken im Arduino-Verzeichnis suchen
2. Alter Nano-Bootloader als Auswahl
