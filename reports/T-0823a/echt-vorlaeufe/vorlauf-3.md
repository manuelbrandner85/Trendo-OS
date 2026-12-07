# T-0823a ECHT: Haus & Netz

Datum: 2026-12-07 01:16 +01:00
Ollama auf diesem PC, Modell: qwen3:14b. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.

## Heimautomation: ablauf.anlegen
- Auftrag: Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten
- Phase (16 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Ablauf im Dokument, ausgeschaltet. Es wird nichts geschaltet. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"ablauf.anlegen","args":{"ausloeser":"zeit","wert":"22:00","wenn_geraet":"Licht Flur","dann_geraet":"Licht Flur","aktion":"aus","name":"Licht Flur um 22:00 ausschalten"}}],"frage":"Ist das Gerät \"Licht Flur\" im Dokument als \"Licht 1\" oder ein anderes Gerät hinterlegt?"}`
- Nach „Ja, behalten“: fertig – KI: Ablauf „Licht Flur um 22:00 ausschalten“ angelegt, noch ausgeschaltet.
- Ergebnis: „Licht Flur um 22:00 ausschalten“: Um 22:00 Uhr → Licht Flur ausschalten, ausgeschaltet
- Rückgängig: Dokument wie vorher = True

## Heizung & Energie: raum.anlegen
- Auftrag: Leg einen Raum an: Büro mit 14 m² Fläche, 10 m² Außenwand und 2 m² Fenster
- Phase (10 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Raum im Haus. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Büro","flaeche":14,"wand":10,"fenster":2}}],"frage":"Ist die Raumhöhe und die gewünschte Innentemperatur für den Büro-Raum vorzugeben?"}`
- Nach „Ja, behalten“: fertig – KI: Raum „Büro“ angelegt. Die U-Werte kommen aus der Tabelle zum Baujahr.
- Ergebnis: „Büro“ 14 m², Heizlast 658 W
- Rückgängig: Dokument wie vorher = True

## Netzwerk planen: geraete.anlegen
- Auftrag: Setz vier Kameras in den Plan und schließ sie an
- Phase (10 s): fehler – „Inhalt im Dokument ändern – Stelle: titel, Neuer Inhalt: Netzwerkplan mit 4 neuen Kameras“ hat nicht geklappt: Nach „Geräte in den Plan setzen: art, anzahl (1 bis 20), optional name, ort und verbinden (ja: an Switch oder Router anschließen)“ darf in einem Auftrag nichts mehr folgen – die KI erzeugt je Auftrag höchstens eine neue Datei, als letzten Schritt. Bitte den Auftrag aufteilen.
- KI-Antwort (roh): `{"steps":[{"action":"geraete.anlegen","args":{"art":"Kamera","anzahl":4,"verbinden":"ja"}},{"action":"dokument.setzen","args":{"pfad":"titel","wert":"Netzwerkplan mit 4 neuen Kameras"}},{"action":"dokument.setzen","args":{"pfad":"reserve","wert":6}}],"frage":"Sollen die Kameras automatisch an den nächsten verfügbaren Switch angeschlossen werden?"}`

FEHLER: Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "vorschau"
Actual:   "fehler"
           ↑ (pos 0)
