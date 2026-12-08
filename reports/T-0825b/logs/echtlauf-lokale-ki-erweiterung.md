# T-0825b ECHT: lokale KI in „Browser-Erweiterungen“

Datum: 2026-12-08 14:46 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Ersetze auf der Seite „Möhren“ durch „Karotten“.
- Nach 22 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Baustein dazu. Rechte und Seiten bleiben, wie sie sind. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"baustein.hinzufuegen","args":{"art":"ersetzen","suche":"Möhren","ersatz":"Karotten","ganz":true,"gross":true}}],"frage":"Wird der Austausch auf allen Seiten durchgeführt oder nur auf der Seite „Möhren“?"}`
- Nach „Ja, behalten“: fertig. „Möhren“ durch „Karotten“ ersetzen
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
