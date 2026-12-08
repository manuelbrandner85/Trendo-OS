# T-0825a ECHT: lokale KI in „Kommandozeilen-Programme“

Datum: 2026-12-08 13:53 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Bau einen Befehl, der aus Breite und Höhe eine Fläche rechnet
- Nach 118 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Befehl dazu. Ein Rückgängig-Schritt nimmt ihn wieder heraus.
- KI-Antwort (roh): `{"steps":[{"action":"befehl.anlegen","args":{"name":"flaeche","hilfe":"Berechnet eine Fläche aus Breite und Höhe","angaben":"breite: zahl: Breite in Metern|hoehe: zahl: Höhe in Metern","rechnung":"ergebnis = rund(breite * hoehe, 2)","ausgabe":"{ergebnis} Quadratmeter"}],"frage":""}`
- Nach „Ja, behalten“: fertig. `notizen flaeche 2,5 4` ergibt „10 Quadratmeter“
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
