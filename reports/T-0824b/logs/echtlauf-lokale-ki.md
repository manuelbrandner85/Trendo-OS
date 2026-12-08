# T-0824b ECHT: 3D-Studios mit lokaler KI
Datum: 2026-12-08 04:01 +01:00
Ollama 127.0.0.1:11434 · Modell qwen3:14b. Bedienung über die Oberfläche, Fenster headless. Claude nicht beteiligt.

## Materialien & Texturen: schicht.anlegen
- Auftrag: Füge auf dem Stahl noch eine Schicht Rost hinzu.
- Phase nach 120 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Schicht oben dazu. Vorhandene Schichten bleiben. Ein Rückgängig-Schritt nimmt sie zurück.
- KI-Antwort (roh): `{"steps":[{"action":"schicht.anlegen","args":{"art":"rost","farbe":"#7A4527"}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: „Rost“ hinzugefügt.
- Ergebnis: 2 → 3 Schichten, oben: rost
- Rückgängig: Dokument wie vorher = True
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=48Z antwort=91Z wissen=0
  - Protokoll: assist.plan material-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
  - Protokoll: assist.apply material-programm „Füge auf dem Stahl noch eine Schicht Rost hinzu.“

## Figuren & Animation: bewegung.anlegen
- Auftrag: Lass die Figur danach noch mit 3 Metern pro Sekunde laufen.
- Phase nach 28 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Bewegung dazu. Vorhandene Bewegungen bleiben. Ein Rückgängig-Schritt nimmt sie zurück.
- KI-Antwort (roh): `{"steps":[{"action":"bewegung.anlegen","args":{"art":"laufen","wert":3}}],"frage":"Ist die Laufgeschwindigkeit von 3 m/s innerhalb des zulässigen Bereichs?"}`
- Nach „Ja, behalten“: fertig – KI: „Laufen“ hinzugefügt.
- Ergebnis: laufen, 3 m/s
- Rückgängig: Dokument wie vorher = True
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=59Z antwort=157Z wissen=0
  - Protokoll: assist.plan figuren-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
  - Protokoll: assist.apply figuren-programm „Lass die Figur danach noch mit 3 Metern pro Seku…“

## Architektur-Rundgang: kamerapunkt.anlegen
- Auftrag: Setze bitte noch einen weiteren Kamerapunkt in das Badezimmer.
- Phase nach 49 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Kamerapunkt dazu. Vorhandene Punkte bleiben. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"kamerapunkt.anlegen","args":{"raum":"Bad"}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: Kamerapunkt in „Bad“ hinzugefügt.
- Ergebnis: 4 → 5 Kamerapunkte, neu: Bad
- Rückgängig: Dokument wie vorher = True
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=62Z antwort=77Z wissen=0
  - Protokoll: assist.plan rundgang-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
  - Protokoll: assist.apply rundgang-programm „Setze bitte noch einen weiteren Kamerapunkt in d…“

Ergebnis: bestanden.
