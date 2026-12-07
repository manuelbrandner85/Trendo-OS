# T-0823c ECHT: lokale KI in „Garten planen“ und „Renovieren & Material“

Datum: 2026-12-07 01:08 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

## garten-programm
- Auftrag: Leg ein Beet „Wurzelbeet“ an, 1,2 m breit und 3 m lang, mit Möhre und Steckzwiebel.
- Nach 94 s: fehler – „Neues Beet mit Pflanzen anlegen – Name des Beets: Wurzelbeet, Breite in Metern: 120, Länge in Metern: 300, Pflanzen mit Komma getrennt, z. B. Möhre, Steckzwiebel: Möhre,Steckzwiebel“ hat nicht geklappt: Breite und Länge bitte ab 20 cm.
- KI-Antwort (roh): `{"steps":[{"action":"beet.anlegen","args":{"name":"Wurzelbeet","breite":120,"laenge":300,"pflanzen":"Möhre,Steckzwiebel"}}],"frage":""}`
- KEINE Vorschau

- Auftrag: Leg ein Beet „Wurzelbeet“ an, 1,2 m breit und 3 m lang, mit Möhre und Steckzwiebel.
- Nach 42 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt das Beet in den Plan. Ein Rückgängig-Schritt nimmt es wieder heraus.
- KI-Antwort (roh): `{"steps":[{"action":"beet.anlegen","args":{"name":"Wurzelbeet","breite":1.2,"laenge":3,"pflanzen":"Möhre,Steckzwiebel"}}],"frage":""}`
- Nach „Ja, behalten“: fertig. Beet „Wurzelbeet“ 120 × 300 cm, moehre, zwiebel
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden

## renovieren-programm
- Auftrag: Leg ein Arbeitszimmer an, 4 m lang, 3 m breit, 2,5 m hoch, eine Tür, zwei Fenster. Ich will streichen und den Boden neu verlegen.
- Nach 18 s: fehler – „Neuen Raum mit Arbeiten anlegen – Name des Raums: Arbeitszimmer, Länge in Metern: 4, Breite in Metern: 3, Höhe in Metern: 2.5, Anzahl Türen: 1, Anzahl Fenster: 2, Mit Komma getrennt: farbe, tapete, fliesen, boden, putz, grund, sockel: a-farbe, a-boden“ hat nicht geklappt: „a-farbe“ ist keine bekannte Arbeit. Nichts übernommen.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Arbeitszimmer","laenge":4,"breite":3,"hoehe":2.5,"tueren":1,"fenster":2,"arbeiten":"a-farbe, a-boden"}}],"frage":""}`
- KEINE Vorschau

- Auftrag: Leg ein Arbeitszimmer an, 4 m lang, 3 m breit, 2,5 m hoch, eine Tür, zwei Fenster. Ich will streichen und den Boden neu verlegen.
- Nach 10 s: fragen – 
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Arbeitszimmer","laenge":4,"breite":3,"hoehe":2.5,"tueren":1,"fenster":2,"arbeiten":["a-farbe","a-boden"]}}],"frage":""}`
- KEINE Vorschau

