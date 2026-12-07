# T-0823b – Elektronik & Werkstatt: Mikrocontroller, Werkstatt & Holzbau (Ziel 0.9.140)

Zweig `claude/T-0823b-technik`, Basis e789c1610 (0.9.139). Stand 07.12.2026.

Es wurde kein Board beschrieben und kein serieller Anschluss geöffnet. Hochladen, Monitor und Board-Suche laufen in den Tests gegen einen Ersatz. Echt gelaufen sind das Übersetzen mit arduino-cli und die lokale KI.

## Anforderungen je Studio

Vollständige Tabellen mit Prüfung: `docs/spec/kataloge/STUDIO-MCU-01_KATALOG.md` und `STUDIO-WOODWORK-01_KATALOG.md`. Vorbild-Analysen (Clean-Room): `docs/claude/vorbilder/mikrocontroller-arduino-ide.md` und `holzbau-cutlist.md`.

### Mikrocontroller (`STUDIO-MCU-01`, `mikrocontroller-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| MC-01 | Uno, Nano, ESP32 DevKitC und Pico mit Stiftfolge und Grenzwerten, eigene Zeichnung | erfüllt |
| MC-02 | Bauteil hinzufügen, freien Pin vorschlagen, Pin per Klick aufs Board | erfüllt |
| MC-03 | Konflikte: doppelt, nur Eingang, Boot-Pin, WLAN und ADC2, Spannung | erfüllt |
| MC-04 | Strom je Pin und Summe gegen den Grenzwert | erfüllt |
| MC-05 | Sketch aus dem Pinplan, Beispiele, Editor | erfüllt |
| MC-06 | Bibliotheksliste, Laden nach Ja | erfüllt (Laden nur mit Ersatz) |
| MC-07 | Übersetzen mit Fehlerzeilen und Speicherbedarf | erfüllt, echt für Uno und Nano; ESP32 und Pico nicht echt übersetzt |
| MC-08 | Boards suchen, Hochladen nach Vorschau und Ja | erfüllt (nur mit Ersatz) |
| MC-09 | Serieller Monitor nach Ja, Ausgabe nur im Arbeitsspeicher | erfüllt (nur mit Ersatz) |
| MC-10 | Arduino-Ordner und ZIP schreiben, .ino einlesen | erfüllt |
| MC-11 | Zugangsdaten nie in Dokument, Export, KI-Sicht oder Protokoll | erfüllt |
| MC-12 | Pinplan als PDF und CSV | erfüllt |
| MC-13 | KI legt Bauteile an, mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |

### Werkstatt & Holzbau (`STUDIO-WOODWORK-01`, `holzbau-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| HB-01 | Regal, Tisch und Kasten nach Maß, eigene Teile | erfüllt |
| HB-02 | 3D-Ansicht und Maßzeichnung | erfüllt |
| HB-03 | Stückliste mit Kanten, Maserung und Zuschnittmaß | erfüllt |
| HB-04/05 | Zuschnitt für Platten und Leisten mit Sägeblatt und Besäumschnitt | erfüllt |
| HB-06 | Unabhängige Kontrolle: keine Überlappung, alle Teile, durchgehende Schnitte | erfüllt |
| HB-07 | Schnittfolge | erfüllt |
| HB-08 | Reststücke ins Lager, zuerst verbraucht | erfüllt |
| HB-09 | Dübel und Schrauben mit Bohrmaßen und Quelle | erfüllt |
| HB-10 | Beschläge, Einkaufsliste, Kosten aus eigenen Preisen | erfüllt |
| HB-11/12 | Werkstattplan (PDF), CSV, DXF; Stückliste aus CSV einlesen | erfüllt |
| HB-13 | KI legt ein Möbel an, mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |

## Sicherheit

- Übersetzen und Boards suchen darf jedes Profil. Hochladen, Monitor, Board-Pakete und Bibliotheken gehen nur für Erwachsene und nur nach „Ja“ auf der Plan-Karte (`mc-plan-ja`).
- Claude und die KI lösen nichts davon aus, auch nicht die Importe. Geprüft über die echte Brücke: `T0823bTechnik_Ui.Claude_loest_board_nicht_aus`, dazu `Ki_loest_nichts_aus` und `Kind_kein_eingriff`.
- arduino-cli 1.6.0 (GPL-3.0) läuft als getrenntes Programm. Es liegt Trendo nicht bei und wird erst nach Ja vom Hersteller geladen, mit fester SHA-256 (`THIRD_PARTY.md`).

## Quellen der Formeln (Abruf 07.12.2026)

- **Uno und Nano:** Arduino-Pinout A000066 und A000005 (20 mA je Pin, 50 mA am 3,3-V-Stift), ArduinoCore-avr, Datenblatt ATmega328P (200 mA gesamt).
- **ESP32:** Espressif Datasheet v5.3 (Boot-Pins, 1200 mA), DevKitC V4 User Guide, arduino-esp32.
- **Pico:** Pico- und RP2040-Datasheet (12 mA je Pin, Summe 50 mA), ArduinoCore-mbed.
- **Schrauben:** USDA Wood Handbook FPL-GTR-190 (2010), Kapitel 8: vorbohren mit 70 % (Weichholz) und 90 % (Hartholz) des Kerndurchmessers.
- **Dübel:** hausjournal.net „Holzdübel bohren“; Fine Woodworking „James Krenov’s dowel joint“ (nur über den Auszug im Suchergebnis gelesen, nicht im Volltext).
- **Keine Norm:** Kerndurchmesser 0,6 × Schraubendurchmesser, Randabstand 40 mm und Lochabstand 160 mm sind Trendo-Vorgaben zum Ändern. So steht es auch im Programm.

## Tests

Pflichtrunde ohne Volltest, Beleg `reports/T-0823b/logs/endlauf.txt`:

- **App:** 49 Klassen, 418 Tests: 415 grün, 2 übersprungen, 1 rot.
  - Rot ist `UebersichtEinfach_Ui.Every_view_stays_clear`, einzige Meldung: Terminbuchung mit 77 Knöpfen. Das Programm ist in diesem Paket unverändert. Es zeigt die freien Zeiten der laufenden Woche, und am Montag sind das am meisten.
  - Gegenprobe (nicht eingecheckt): Mit Sonntag, 06.12.2026, als „jetzt“ ist derselbe Test grün. Auf dem Ausgangsstand selbst wurde er nicht ausgeführt.
- **Kern:** 703 Tests: 700 grün, 2 übersprungen, 1 rot (Prüfsumme, weil der Beleg noch nicht geschrieben war).
- **Nach dem Katalog-Lauf:** Kern 80 Tests (79 grün, 1 übersprungen), darin der Beleg-Test; App 7 von 7 (`ProgramCatalog_Ui`, `StudioOrder_Ui`, `StudioFolds_Ui`, `StudioImagesTests`). Ampel 100 für beide Programme.
- **Eigene Klassen:** `T0823b_Holz` und `T0823b_Mcu` (Kern), `T0823bTechnik_Ui` (App, 12 Tests, davon 1 Echtlauf im Sammellauf übersprungen und einzeln bestanden).

Rot-Nachweise:
- `reports/T-0823b/rot/mcu-kern-erstlauf.txt`: Das Entfernen von Zugangsdaten aus Internetadressen beschädigte den Code. Vor der Korrektur rot.
- `reports/T-0823b/rot/holz-saegeblatt-gegenprobe.txt`: Mit Sägeblattbreite 0 im Verfahren schlägt der unabhängige Prüfer an (Gegenprobe, danach zurückgesetzt).

Echtläufe:
- `reports/T-0823b/logs/echtlauf-lokale-ki.md`: qwen3:14b über Ollama, beide Studios bestanden (34 s und 20 s).
- `reports/T-0823b/logs/arduino-cli-echtlauf.txt`: Uno mit allen Bauteilen 5.714 von 32.256 Byte, Nano 5.714 von 30.720 Byte, vier Beispiele, eine Fehlerzeile erkannt.

## Rust-Prüfung

Gemessen in C#: 600 Stücke in 339 ms (18 Tafeln, 91,0 % genutzt); 150 Zufallspläne je höchstens 2 ms. Rust brächte hier keinen spürbaren Vorteil. Rust eingesetzt: nein.

## Bilder

Alle unter `reports/T-0823b/bilder/`, alle angesehen. SHA-256 (Anfang):

| Bild | SHA-256 |
|---|---|
| `holz-1-werkstueck.png` | 052077910116887a |
| `holz-2-zuschnitt.png` | 7e1f6a2a0036818e |
| `holz-3-verbindungen.png` | 4f028b4fc752a521 |
| `holz-4-einkauf.png` | 76bd96d8d6fda428 |
| `mcu-1-pins.png` | d289b5507c4550a3 |
| `mcu-2-konflikt.png` | 264977633e7512d2 |
| `mcu-3-code.png` | f3681697659591f9 |
| `mcu-4-board.png` | 3b211b3a5655d952 |

Die Studiobilder `STUDIO-MCU-01.jpg` und `STUDIO-WOODWORK-01.jpg` stammen aus FLUX.2 klein 4B, lokal erzeugt.

## Ehrliche Reste

- Kein echtes Board geprüft. Hochladen, Monitor und Board-Suche liefen nur mit Ersatz.
- ESP32 und Pico wurden nicht echt übersetzt, weil dafür große Board-Pakete nötig sind.
- Nano mit altem Bootloader wird nicht unterstützt.
- Keine Bibliothekssuche, keine Schaltungssimulation.
- Holzbau ohne Türen und Schubladen als Baugruppe, ohne Etiketten und Gehrungen.
- „4 Böden“ heißt beim Regal: 4 Böden zwischen oben und unten. Auch die KI rechnet so.
- Außerhalb dieses Pakets: Die Terminbuchung überschreitet montags die Grenze von 40 Knöpfen in „Einfach“ (siehe Tests). Das sollte ein eigener Auftrag beheben.

## Zusammenführung: Zähler addieren

| Stelle | vorher | jetzt |
|---|---|---|
| `PromptBarTests` :138 | 110 | 112 |
| `StudioFoldsUiTests` :16, :30 | 88 | 90 |
| `PromptActionTests` :1690 | 134 | 136 |
| `PromptActionTests` :1717 | 105 | 107 |
| `Tests.cs` QA-015 :201, :205 | 110 | 112 |
| `T0815EinzelaktionenTests` :31 | 114 | 115 |
| `T0815EinzelaktionenTests` :136 | 44 | 45 |
| `T0815EinzelaktionenTests` :137 | 109 | 110 |

Dazu kommen je zwei Einträge in `studio-capability-matrix.md`, `requirements.yaml`, `katalog.json` und `KATALOG.md`, 19 Zeilen in `einfach-vorher-ausgeblendet.txt` und eine Zeile in `T0813ZustimmungAbdeckungTests`.

## Neuerungen-Vorschlag 0.9.140

- **Mikrocontroller:** Plane, was an Arduino, ESP32 oder Pico angeschlossen wird. Trendo warnt vor doppelten Pins, falscher Spannung und zu viel Strom und schreibt den Anfang des Programms.
- **Werkstatt & Holzbau:** Regal, Tisch oder Kasten nach Maß, mit Stückliste, geprüftem Zuschnittplan, Bohrmaßen und Einkaufsliste.
- **Ehrlich:** Das Hochladen auf ein echtes Board ist noch nicht an Geräten geprüft. Zum Übersetzen lädt Trendo nach deinem Ja das Programm arduino-cli. Die Holzmaße sind für Möbel und Hobby, nicht für tragende Teile.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0823b
- Verwendete Sprachen: C# (Avalonia), etwas Python für das Bildwerkzeug
- Rust eingesetzt: NEIN
- Grund der Sprachwahl: gleiche Hülle wie alle Programme; Zuschnitt gemessen schnell genug
- Durchgeführte Tests: siehe „Tests“, kein Volltest
- Gemessene Verbesserungen: keine, es sind neue Studios
- Offene Probleme: siehe „Ehrliche Reste“
