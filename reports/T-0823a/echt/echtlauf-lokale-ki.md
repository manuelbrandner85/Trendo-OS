# T-0823a ECHT: Haus & Netz

Datum: 2026-12-07 02:15 +01:00
Ollama auf diesem PC, Modell: qwen3:14b. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.

## Heimautomation: ablauf.anlegen
- Auftrag: Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten
- Phase (27 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Ablauf im Dokument, ausgeschaltet. Es wird nichts geschaltet. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"ablauf.anlegen","args":{"ausloeser":"zeit","wert":"22:00","wenn_geraet":"","dann_geraet":"Licht Flur","aktion":"aus","name":"Licht Flur ausschalten um 22:00"}}],"frage":"Ist der Ablauf korrekt konfiguriert?"}`
- Nach „Ja, behalten“: fertig – KI: Ablauf „Licht Flur ausschalten um 22:00“ angelegt, noch ausgeschaltet.
- Ergebnis: „Licht Flur ausschalten um 22:00“: Um 22:00 Uhr → Licht Flur ausschalten, ausgeschaltet
- Rückgängig: Dokument wie vorher = True

## Heizung & Energie: raum.anlegen
- Auftrag: Leg einen Raum an: Büro mit 14 m² Fläche, 10 m² Außenwand und 2 m² Fenster
- Phase (4 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Raum im Haus. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Büro","flaeche":14,"wand":10,"fenster":2}}],"frage":"Keine Frage"}`
- Nach „Ja, behalten“: fertig – KI: Raum „Büro“ angelegt. Die U-Werte kommen aus der Tabelle zum Baujahr.
- Ergebnis: „Büro“ 14 m², Heizlast 658 W
- Rückgängig: Dokument wie vorher = True

## Netzwerk planen: geraete.anlegen
- Auftrag: Setz vier Kameras in den Plan und schließ sie an
- Phase (22 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ stehen die Geräte im Plan. Ein Rückgängig-Schritt nimmt sie zurück.
- KI-Antwort (roh): `{"steps":[{"action":"geraete.anlegen","args":{"art":"Kamera","anzahl":4,"verbinden":"ja"}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: 4 Geräte in den Plan gesetzt.
- Ergebnis: 4 Kameras, angeschlossen: Kamera 1, Kamera 2, Kamera 3, Kamera 4
- Rückgängig: Dokument wie vorher = True

Ergebnis: bestanden.
