# T-0823b ECHT: Elektronik & Werkstatt mit lokaler KI
Datum: 2026-12-07 01:15 +01:00
Ollama 127.0.0.1:11434 · Modell qwen3:14b. Bedienung über die Oberfläche, Fenster headless. Claude nicht beteiligt, kein Board, kein Anschluss.

## Werkstatt & Holzbau: moebel.anlegen
- Auftrag: Plane ein Regal, 80 cm breit, 1,80 m hoch, 30 cm tief, mit 4 Böden aus Buche Leimholz.
- Phase nach 34 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt das Möbel dazu. Vorhandene Teile bleiben, wie sie sind. Ein Rückgängig-Schritt nimmt es zurück.
- KI-Antwort (roh): `{"steps":[{"action":"moebel.anlegen","args":{"art":"regal","breite":800,"hoehe":1800,"tiefe":300,"boeden":4,"material":"Buche Leimholz"}}],"frage":"Ist die Dicke der Regalb\u00DFden vorgegeben oder soll sie automatisch gew\u00E4hlt werden?"}`
- Nach „Ja, behalten“: fertig – KI: „Regal“ hinzugefügt.
- Ergebnis: 8 Stücke, außen 800 × 300 × 1800 mm, Material Buche Leimholz, Zuschnitt geprüft: True (1 Platten)
- Rückgängig: Dokument wie vorher = True
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=86Z antwort=245Z wissen=0
  - Protokoll: assist.ki.nachfrage holzbau-programm
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=156Z antwort=241Z wissen=0
  - Protokoll: assist.plan holzbau-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
  - Protokoll: assist.apply holzbau-programm „Plane ein Regal, 80 cm breit, 1,80 m hoch, 30 cm…“

## Mikrocontroller: bauteile.anlegen
- Auftrag: Ich möchte an einem ESP32 zwei LEDs und einen Taster anschließen.
- Phase nach 20 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommen die Bauteile dazu. Auf ein Board wird nichts geladen. Ein Rückgängig-Schritt nimmt es zurück.
- KI-Antwort (roh): `{"steps":[{"action":"bauteile.anlegen","args":{"teile":"led, led, taster","board":"esp32"}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: 3 Bauteile hinzugefügt.
- Ergebnis: esp32, led an GPIO4; led an GPIO13; taster an GPIO14, Fehler: 0
- Rückgängig: Dokument wie vorher = True
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=65Z antwort=104Z wissen=0
  - Protokoll: assist.plan mikrocontroller-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
  - Protokoll: assist.apply mikrocontroller-programm „Ich möchte an einem ESP32 zwei LEDs und einen Ta…“

Ergebnis: bestanden.
