# T-0825a ECHT: lokale KI in „Desktop-Programme“

Datum: 2026-12-08 15:56 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Leg ein Formular mit Feldern für Vorname, Nachname und E-Mail und einem Knopf zum Speichern an
- Nach 29 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommen die Elemente dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus.
- KI-Antwort (roh): `{"steps":[{"action":"elemente.anlegen","args":{"elemente":"feld:Vorname|feld:Nachname|feld:E-Mail|knopf:Speichern"}}],"frage":""}`
- Nach „Ja, behalten“: fertig. Elemente: Vorname (feld), Nachname (feld), E-Mail (feld), Speichern (knopf)
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
