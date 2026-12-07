# T-0823a ECHT: Haus & Netz

Datum: 2026-12-07 01:26 +01:00
Ollama auf diesem PC, Modell: qwen3:14b. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.

## Heimautomation: ablauf.anlegen
- Auftrag: Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten
- Phase (17 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Ablauf im Dokument, ausgeschaltet. Es wird nichts geschaltet. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"ablauf.anlegen","args":{"ausloeser":"zeit","wert":"22:00","wenn_geraet":"Licht Flur","dann_geraet":"Licht Flur","aktion":"aus","name":"Licht Flur um 22:00 ausschalten"}}],"frage":"Ist das Gerät „Licht Flur“ im Dokument vorhanden?"}`
- Nach „Ja, behalten“: fertig – KI: Ablauf „Licht Flur um 22:00 ausschalten“ angelegt, noch ausgeschaltet.
- Ergebnis: „Licht Flur um 22:00 ausschalten“: Um 22:00 Uhr → Licht Flur ausschalten, ausgeschaltet
- Rückgängig: Dokument wie vorher = True

## Heizung & Energie: raum.anlegen
- Auftrag: Leg einen Raum an: Büro mit 14 m² Fläche, 10 m² Außenwand und 2 m² Fenster
- Phase (18 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Raum im Haus. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Büro","flaeche":14,"wand":10,"fenster":2}}],"frage":"Ist die Hoehe des Raumes bekannt?"}`
- Nach „Ja, behalten“: fertig – KI: Raum „Büro“ angelegt. Die U-Werte kommen aus der Tabelle zum Baujahr.
- Ergebnis: „Büro“ 14 m², Heizlast 658 W
- Rückgängig: Dokument wie vorher = True

## Netzwerk planen: geraete.anlegen
- Auftrag: Setz vier Kameras in den Plan und schließ sie an
- Phase (14 s): fehler – „Geräte in den Plan setzen: art, anzahl (1 bis 20), optional name, ort und verbinden (ja: an Switch oder Router anschließen) – Router, Firewall, Switch, Patchfeld, Access Point, Server, NAS, PC, Drucker, Kamera, Telefon oder Sonstiges: Kamera, 1 bis 20: 4, Name der Geräte: Gerät 11, ja oder nein: ja“ hat nicht geklappt: Nach „Geräte in den Plan setzen: art, anzahl (1 bis 20), optional name, ort und verbinden (ja: an Switch oder Router anschließen)“ darf in einem Auftrag nichts mehr folgen – die KI erzeugt je Auftrag höchstens eine neue Datei, als letzten Schritt. Bitte den Auftrag aufteilen.
- KI-Antwort (roh): `{"steps":[{"action":"geraete.anlegen","args":{"art":"Kamera","anzahl":4,"name":"Ger\u00E4t 10","ort":"","verbinden":"ja"}},{"action":"geraete.anlegen","args":{"art":"Kamera","anzahl":4,"name":"Ger\u00E4t 11","ort":"","verbinden":"ja"}},{"action":"geraete.anlegen","args":{"art":"Kamera","anzahl":4,"name":"Ger\u00E4t 12","ort":"","verbinden":"ja"}},{"action":"geraete.anlegen","args":{"art":"Kamera","anzahl":4,"name":"Ger\u00E4t 13","ort":"","verbinden":"ja"}}],"frage":"Sollen die Kameras an einen bestimmten Ort oder Switch angeschlossen werden?"}`

FEHLER: Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "vorschau"
Actual:   "fehler"
           ↑ (pos 0)
