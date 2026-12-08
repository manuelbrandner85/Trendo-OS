# T-0825b ECHT: lokale KI in „TV- & Uhr-Apps“

Datum: 2026-12-08 14:12 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Füg einen Knopf „+10“ hinzu, der 10 zum Stand dazuzählt.
- Nach 74 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Knopf dazu. Alles andere in der App bleibt, wie es ist. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"knopf.anlegen","args":{"text":"+10","tat":"plus","ziel":"stand","wert":10,"seite":"s1"}}],"frage":""}`
- Nach „Ja, behalten“: fertig. Wenn „+10 (Zähler)“ gedrückt wird: 10 zu stand dazuzählen.
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
