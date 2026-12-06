# T-0820c ECHT: lokale KI schreibt in die offenen Dokumente der drei Studios

Datum: 2026-12-06 06:03 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Namen frei erfunden.

## social-programm
- Auftrag: Schreib einen Beitrag für Instagram und LinkedIn: Unser Café am Markt hat ab Montag, 08.03.2027, eine neue Frühlingskarte mit Bärlauchsuppe und Rhabarberkuchen. Termin 08.03.2027 09:00, höchstens drei Hashtags.
- Phase nach 31 s: fehler – „Nächster Schritt“ hat nicht geklappt: Nach „Beitrag entwerfen“ darf in einem Auftrag nichts mehr folgen – die KI erzeugt je Auftrag höchstens eine neue Datei, als letzten Schritt. Bitte den Auftrag aufteilen.
- Plan: Beitrag entwerfen – Titel: Neue Frühlingskarte im Café am Markt, Text: 🌸 Unser Café am Markt präsentiert ab Montag, 08.03.2027, die neue Frühlingskarte! Genießen Sie unsere Bärlauchsuppe und köstlichen Rhabarberkuchen. Termin: 08.03.2027, 09:00 Uhr. Kommt vorbei!, Kanäle: instagram,linkedin, Hashtags: #Fruehlingskarte #Baelrauchsuppe #Rhabarberkuchen, Termin: 08.03.2027 09:00 → Nächster Schritt
- KI-Antwort (roh): `{"steps":[{"action":"beitrag.entwerfen","args":{"titel":"Neue Frühlingskarte im Café am Markt","text":"🌸 Unser Café am Markt präsentiert ab Montag, 08.03.2027, die neue Frühlingskarte! Genießen Sie unsere Bärlauchsuppe und köstlichen Rhabarberkuchen. Termin: 08.03.2027, 09:00 Uhr. Kommt vorbei!","kanaele":"instagram,linkedin","hashtags":"#Fruehlingskarte #Baelrauchsuppe #Rhabarberkuchen","zeit":"08.03.2027 09:00"}},{"action":"soc-next","args":{"name":""}}],"frage":"Brauchen Sie ein Bild zur Veröffentlichung? Falls ja, bitte laden Sie es hoch und ich schneide es auf das Format der Kanäle zu."}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=210Z antwort=600Z wissen=0
  - Protokoll: assist.plan social-programm schritte=2 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Ergebnis: KEINE Vorschau – die KI hat keinen gültigen Plan geliefert.

## produktfoto-programm
- Auftrag: Schreib für das gewählte Foto eine Bildbeschreibung und einen Dateinamen: eine rote Keramiktasse mit Henkel vor hellem Hintergrund.
- Phase nach 8 s: vorschau – So sieht es aus. Behalten? Bildbeschreibung und Dateiname stehen nach „Ja, behalten“ beim Foto; der Dateiname gilt ab der nächsten Verarbeitung. „Rückgängig“ nimmt beides zurück.
- Plan: Bildtext schreiben – Bildbeschreibung: Eine rote Keramiktasse mit Henkel vor hellem Hintergrund., Dateiname: Rote Keramiktasse mit Henkel
- KI-Antwort (roh): `{"steps":[{"action":"bildtext.schreiben","args":{"alttext":"Eine rote Keramiktasse mit Henkel vor hellem Hintergrund.","dateiname":"Rote Keramiktasse mit Henkel"}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=131Z antwort=175Z wissen=0
  - Protokoll: assist.plan produktfoto-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: Bildtext „Eine rote Keramiktasse mit Henkel vor hellem Hintergrund.“ (57 Zeichen) · Dateiname rote-keramiktasse-mit-henkel
- Rückgängig-Liste: 1 → 2
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## terminbuchung-programm
- Auftrag: Leg einen neuen Termintyp an: Kurzberatung am Telefon, 20 Minuten, danach 5 Minuten Puffer, Ort Telefon.
- Phase nach 8 s: vorschau – So sieht es aus. Behalten? Der Termintyp steht nach „Ja, behalten“ in der Liste und auf der nächsten Buchungsseite – „Rückgängig“ nimmt ihn heraus.
- Plan: Termintyp anlegen – Name: Kurzberatung am Telefon, Dauer (Minuten): 20, Puffer vorher: 0, Puffer nachher: 5, Ort: Telefon
- KI-Antwort (roh): `{"steps":[{"action":"termintyp.anlegen","args":{"name":"Kurzberatung am Telefon","dauer":20,"puffer_vor":0,"puffer_nach":5,"ort":"Telefon","beschreibung":""}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=104Z antwort=171Z wissen=0
  - Protokoll: assist.plan terminbuchung-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: „Kurzberatung am Telefon“ · 20 min · Puffer 0/5 · Ort Telefon · 
- Rückgängig-Liste: 0 → 1
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## Zusammenfassung
- Social: False
- Produktfoto: True
- Termine: True
