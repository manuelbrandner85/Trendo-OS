# T-0823a ECHT: Haus & Netz

Datum: 2026-12-07 01:20 +01:00
Ollama auf diesem PC, Modell: qwen3:14b. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.

## Heimautomation: ablauf.anlegen
- Auftrag: Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten
- Phase (43 s): vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht der Ablauf im Dokument, ausgeschaltet. Es wird nichts geschaltet. Ein Rückgängig-Schritt nimmt ihn zurück.
- KI-Antwort (roh): `{"steps":[{"action":"ablauf.anlegen","args":{"ausloeser":"zeit","wert":"22:00","wenn_geraet":"","dann_geraet":"Licht Flur","aktion":"aus","name":"Licht Flur um 22:00 ausschalten"}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: Ablauf „Licht Flur um 22:00 ausschalten“ angelegt, noch ausgeschaltet.
- Ergebnis: „Licht Flur um 22:00 ausschalten“: Um 22:00 Uhr → Licht Flur ausschalten, ausgeschaltet
- Rückgängig: Dokument wie vorher = True

## Heizung & Energie: raum.anlegen
- Auftrag: Leg einen Raum an: Büro mit 14 m² Fläche, 10 m² Außenwand und 2 m² Fenster
- Phase (33 s): fehler – Die KI hat etwas geplant, das es hier so nicht gibt: Einen neuen Raum anlegen: name, flaeche in m², optional wand und fenster in m², hoehe in m, innen in °C: das Feld „bauteile“ gibt es nicht. Der Wert wurde nicht übernommen.. Es wurde nichts ausgeführt – bitte den Auftrag genauer formulieren.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Büro","flaeche":14,"wand":10,"fenster":2,"bauteile":[{"art":"wand-massiv","flaeche":10,"u":1,"grenze":"aussen"},{"art":"fenster-kunststoff","flaeche":2,"u":3,"grenze":"aussen"}]}}],"frage":"Wird der neue Raum mit Standardhöhe 2,5 m und Standardinnentemperatur 20 °C ausgestattet?"}`

FEHLER: Assert.Equal() Failure: Strings differ
           ↓ (pos 0)
Expected: "vorschau"
Actual:   "fehler"
           ↑ (pos 0)
