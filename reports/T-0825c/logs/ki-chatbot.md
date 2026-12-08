# T-0824c ECHT: lokale KI in „Chatbots bauen“

Datum: 2026-12-08 15:10 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Leg bitte eine Frage an, ob der Besucher ein neues oder ein gebrauchtes Rad sucht
- Nach 84 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Frage in den Plan.
- KI-Antwort (roh): `{"steps":[{"action":"frage.anlegen","args":{"text":"Suchst du ein neues oder gebrauchtes Rad?","antworten":"neues, gebrauchtes"}}],"frage":"falls etwas unklar ist"}`
- Nach „Ja, behalten“: fertig. Neue Frage: Suchst du ein neues oder gebrauchtes Rad? (neues, gebrauchtes)
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
