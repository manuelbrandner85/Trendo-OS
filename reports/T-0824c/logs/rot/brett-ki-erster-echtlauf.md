# T-0824c ECHT: lokale KI in „Brettspiele entwerfen“

Datum: 2026-12-08 01:07 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Mach sechs Ereigniskarten für ein Wanderspiel, jede zweimal.
- Nach 29 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Serie dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus.
- KI-Antwort (roh): `{"steps":[{"action":"karten.anlegen","args":{"name":"Ereigniskarten","karten":"Titel: Wetterumschwung|Text: Ein plötzlicher Sturm wirbelt Sand und Steine. |Symbol: wind|Wirkung: vor|Wert: 3|Titel: Bergführer|Text: Ein erfahrener Bergführer zeigt dir den besten Weg. |Symbol: berg|Wirkung: vor|Wert: 2|Titel: Wildtier|Text: Ein Bär blockiert deinen Weg. |Symbol: baer|Wirkung: aussetzen|Wert: 1|Titel: Verpflegung|Text: Du findest eine versteckte Vorratskammer. |Symbol: brot|Wirkung: nochmal|Wert: 0|Titel: Steinschlag|Text: Ein Steinbruch stürzt ein. |Symbol: stein|Wirkung: zurueck|Wert: 4|Titel: Kurzpause|Text: Du machst eine Pause, um die Landschaft zu bewundern. |Symbol: uhr|Wirkung: aussetzen|Wert: 1","symbol":"berg","anzahl":2}}],"frage":"Sollen die Ereigniskarten farblich anders gestaltet werden?"}`
- Nach „Ja, behalten“: fertig. Serie „Ereigniskarten“, 30 Karten, 60 Stück: Titel / Text / Symbol / Wirkung / Wert / Titel / Text / Symbol / Wirkung / Wert / Titel / Text / Symbol / Wirkung / Wert / Titel / Text / Symbol / Wirkung / Wert / Titel / Text / Symbol / Wirkung / Wert / Titel / Text / Symbol / Wirkung / Wert
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
