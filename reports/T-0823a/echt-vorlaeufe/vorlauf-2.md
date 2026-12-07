# T-0823a ECHT: Haus & Netz

Datum: 2026-12-07 01:14 +01:00
Ollama auf diesem PC, Modell: qwen3:14b. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.

## Heimautomation: ablauf.anlegen
- Auftrag: Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten
- Phase (23 s): fehler – „Inhalt im Dokument ändern – Stelle: ablaeufe, Neuer Inhalt: [{"name":"Licht Flur um 22:00 ausschalten","ausloeser":"zeit","wert":"22:00","aktion":"aus","dann_geraet":"Licht Flur"}]“ hat nicht geklappt: Nach „Einen neuen, ausgeschalteten Ablauf anlegen: ausloeser (zeit, sonnenuntergang, sonnenaufgang, geraet), wert, wenn_geraet, dann_geraet, aktion (ein, aus), name“ darf in einem Auftrag nichts mehr folgen – die KI erzeugt je Auftrag höchstens eine neue Datei, als letzten Schritt. Bitte den Auftrag aufteilen.
- KI-Antwort (roh): `{"steps":[{"action":"ablauf.anlegen","args":{"ausloeser":"zeit","wert":"22:00","dann_geraet":"Licht Flur","aktion":"aus","name":"Licht Flur um 22:00 ausschalten"}},{"action":"dokument.setzen","args":{"pfad":"ablaeufe","wert":[{"name":"Licht Flur um 22:00 ausschalten","ausloeser":"zeit","wert":"22:00","aktion":"aus","dann_geraet":"Licht Flur"}]}}],"frage":"Ist der Ablauf korrekt konfiguriert?"}`

FEHLER: Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "vorschau"
Actual:   "fehler"
           ↑ (pos 0)
