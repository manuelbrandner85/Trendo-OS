# T-0823c ECHT: lokale KI in „Garten planen“ und „Renovieren & Material“

Datum: 2026-12-07 01:17 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

## garten-programm
- Auftrag: Leg ein Beet „Wurzelbeet“ an, 1,2 m breit und 3 m lang, mit Möhre und Steckzwiebel.
- Nach 11 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt das Beet in den Plan. Ein Rückgängig-Schritt nimmt es wieder heraus.
- KI-Antwort (roh): `{"steps":[{"action":"beet.anlegen","args":{"name":"Wurzelbeet","breite":1.2,"laenge":3,"pflanzen":"Möhre,Steckzwiebel"}],"frage":"Sollen die Pflanzen im Beet mit bestimmten Abständen angeordnet werden?"}`
- Nach „Ja, behalten“: fertig. Beet „Wurzelbeet“ 120 × 300 cm, moehre, zwiebel
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden

## renovieren-programm
- Auftrag: Leg ein Arbeitszimmer an, 4 m lang, 3 m breit, 2,5 m hoch, eine Tür, zwei Fenster. Ich will streichen und den Boden neu verlegen.
- Nach 20 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Raum dazu. Ein Rückgängig-Schritt nimmt ihn wieder heraus. Flächen und Material rechnet Trendo.
- KI-Antwort (roh): `{"steps":[{"action":"raum.anlegen","args":{"name":"Arbeitszimmer","laenge":4,"breite":3,"hoehe":2.5,"tueren":1,"fenster":2,"arbeiten":"farbe, boden"}}],"frage":"Sollen spezifische Materialien f\u00FCr Farbe oder Boden gew\u00E4hlt werden?"}`
- Nach „Ja, behalten“: fertig. Raum „Arbeitszimmer“ 400 × 300 × 250 cm, 3 Öffnungen, farbe, boden
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden

