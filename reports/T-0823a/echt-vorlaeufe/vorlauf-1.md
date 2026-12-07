# T-0823a ECHT: Haus & Netz

Datum: 2026-12-07 01:12 +01:00
Ollama auf diesem PC, Modell: qwen3:14b. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.

## Heimautomation: ablauf.anlegen
- Auftrag: Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten
- Phase (12 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Ablauf im Dokument, ausgeschaltet. Es wird nichts geschaltet. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"ablauf.anlegen","args":{"ausloeser":"zeit","wert":"22:00","dann_geraet":"Licht Flur","aktion":"aus","name":"22:00 Licht Flur ausschalten"}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: Ablauf „22:00 Licht Flur ausschalten“ angelegt, noch ausgeschaltet.
- Ergebnis: „22:00 Licht Flur ausschalten“: Um 22:00 Uhr → Licht Flur ausschalten, ausgeschaltet
- Rückgängig: Dokument wie vorher = True

## Heizung & Energie: raum.anlegen
- Auftrag: Leg einen Raum an: Büro mit 14 m² Fläche, 10 m² Außenwand und 2 m² Fenster
- Phase (19 s): fehler – Die KI hat etwas geplant, das es hier so nicht gibt: Einen neuen Raum anlegen: name, flaeche in m², optional aussenwand und fenster in m², hoehe in m, innen in °C: das Feld „ausenwand“ gibt es nicht – gemeint ist wohl „aussenwand“ (Außenwandfläche ohne Fenster in m²). Der Wert wurde nicht übernommen.. Es wurde nichts ausgeführt – bitte den Auftrag genauer formulieren.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Büro","flaeche":14,"ausenwand":10,"fenster":2}}],"frage":"Sollen Standardwerte für Hoehe und Innenraumtemperatur übernommen werden?"}`

FEHLER: Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "vorschau"
Actual:   "fehler"
           ↑ (pos 0)
