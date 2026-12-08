# T-0825c ECHT: lokale KI in „Spiele-Server & Bestenlisten“

Datum: 2026-12-08 14:18 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Leg bitte eine Bestenliste für die schnellste Rundenzeit in meinem Rennspiel an
- Nach 84 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Bestenliste dazu. Gestartet wird nichts.
- KI-Antwort (roh): `{"steps":[{"action":"bestenliste.anlegen","args":{"name":"Schnellste Rundenzeit","besser":"weniger"}}],"frage":"Ist die Bestenliste für die schnellste Rundenzeit korrekt angelegt?"}`
- Nach „Ja, behalten“: fertig. Neue Bestenliste: Schnellste Rundenzeit, weniger ist besser
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
