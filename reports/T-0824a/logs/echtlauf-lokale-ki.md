# T-0824a ECHT: Spiele zum Bauen mit lokaler KI
Datum: 2026-12-08 01:23 +01:00
Ollama 127.0.0.1:11434 · Modell qwen3:14b. Bedienung über die Oberfläche, Fenster headless. Claude nicht beteiligt.

## Pixel-Spiele: regel.anlegen
- Auftrag: Füge eine Regel hinzu: Wenn der Spieler „Münze“ berührt, bekommt er 50 Punkte.
- Phase nach 23 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Regel dazu. Alles andere im Spiel bleibt, wie es ist. Ein Rückgängig-Schritt nimmt sie zurück.
- KI-Antwort (roh): `{"steps":[{"action":"regel.anlegen","args":{"wenn":"beruehrt","figur":"M\u00FCnze","dann":"punkte","folge_zahl":50}}],"frage":"Soll die Regel \u201E10 Punkte\u201C durch \u201E50 Punkte\u201C ersetzt werden?"}`
- Nach „Ja, behalten“: fertig – KI: Wenn der Spieler „Münze“ berührt, dann gibt es 50 Punkte.
- Ergebnis: Wenn der Spieler „Münze“ berührt, dann gibt es 50 Punkte.
- Rückgängig: Dokument wie vorher = True

## Mods für eigene Spiele: mod.wert
- Auftrag: Gib der Spielfigur im gewählten Mod bitte 5 Leben.
- Phase nach 17 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ ändert sich der Mod. Das Originalspiel bleibt, wie es ist. Ein Rückgängig-Schritt nimmt alles zurück.
- KI-Antwort (roh): `{"steps":[{"action":"mod.wert","args":{"ziel":"Leben der Spielfigur","zahl":5,"feld":"leben"}}],"frage":"Welche Spielfigur im Mod soll geändert werden?"}`
- Nach „Ja, behalten“: fertig – KI: Leben der Spielfigur ist im Mod „Leichter Einstieg“ jetzt 5.
- Ergebnis: Leben der Spielfigur im Mod „Leichter Einstieg“ = 5
- Rückgängig: Dokument wie vorher = True
