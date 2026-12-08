# T-0825b ECHT: lokale KI in „Android-Apps“

Datum: 2026-12-08 14:19 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Füg einen Knopf „Liste leeren“ hinzu, der die ganze Einkaufsliste leert.
- Nach 152 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Knopf dazu. Alles andere in der App bleibt, wie es ist. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"knopf.anlegen","args":{"text":"Liste leeren","tat":"liste_leeren","ziel":"einkauf"}}],"frage":""}`
- Nach „Ja, behalten“: fertig. Wenn „Liste leeren (Einkauf)“ gedrückt wird: einkauf leeren.
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
