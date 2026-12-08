# T-0825c ECHT: lokale KI in „Server & Container“

Datum: 2026-12-08 14:20 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Leg bitte eine Python-App mit einer Datenbank im Plan an
- Nach 158 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommen die Dienste in den Plan. Gestartet wird nichts.
- KI-Antwort (roh): `{"steps":[{"action":"dienste.anlegen","args":{"bausteine":"python, db"}}],"frage":"Soll die Python-App auf einem bestimmten Port laufen oder mit speziellen Umgebungsvariablen konfiguriert werden?"}`
- Nach „Ja, behalten“: fertig. Neu im Plan: datenbank2 (postgres:18-alpine), app2 (eigener Bau)
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
