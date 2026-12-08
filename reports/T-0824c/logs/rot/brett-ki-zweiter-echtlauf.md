# T-0824c ECHT: lokale KI in „Brettspiele entwerfen“

Datum: 2026-12-08 01:12 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Mach sechs Ereigniskarten für ein Wanderspiel, jede zweimal.
- Nach 24 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Serie dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus.
- KI-Antwort (roh): `{"steps":[{"action":"karten.anlegen","args":{"name":"Ereigniskarten","karten":"Waldbrand: Geh 3 Felder zur\u00FCck.|Bergf\u00FChrer: Zieh 1 Feld vor.|Wetterumschwung: W\u00FCrfle noch einmal.|Wildtier: Setz eine Runde aus.|Verpflegung: Zieh 2 Felder vor.|Steinschlag: Falle auf Feld 12. Waldbrand: Geh 3 Felder zur\u00FCck.|Bergf\u00FChrer: Zieh 1 Feld vor.|Wetterumschwung: W\u00FCrfle noch einmal.|Wildtier: Setz eine Runde aus.|Verpflegung: Zieh 2 Felder vor.|Steinschlag: Falle auf Feld 12.","symbol":"berg","anzahl":2}}],"frage":""}`
FEHLER: Assert.Equal() Failure: Values differ
Expected: Tuple (6, 12)
Actual:   Tuple (11, 22)
