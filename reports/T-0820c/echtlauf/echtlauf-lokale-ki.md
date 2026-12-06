# T-0820c ECHT: lokale KI schreibt in die offenen Dokumente der drei Studios

Datum: 2026-12-06 06:09 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Namen frei erfunden.

## social-programm – Versuch 1
- Auftrag: Schreib einen Beitrag für Instagram und LinkedIn: Unser Café am Markt hat ab Montag, 08.03.2027, eine neue Frühlingskarte mit Bärlauchsuppe und Rhabarberkuchen. Termin 08.03.2027 09:00, höchstens drei Hashtags.
- Phase nach 16 s: vorschau – So sieht es aus. Behalten? Der Entwurf steht nach „Ja, behalten“ im Plan (Status Entwurf) – „Rückgängig“ nimmt ihn heraus. Veröffentlicht wird nichts.
- Plan: Beitrag entwerfen – Titel: Neue Frühlingskarte, Text: Instagram: Frühling trifft auf Gaumenfreude! 🌿 Unser Café am Markt präsentiert ab Montag, 08.03.2027, eine brandneue Frühlingskarte! Probieren Sie unsere leckere Bärlauchsuppe und den hausgemachten Rhabarberkuchen. 🥣🍰 Termin: 08.03.2027, 09:00 Uhr. #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen

LinkedIn: Wir freuen uns, Sie ab Montag, 08.03.2027, mit unserer neuen Frühlingskarte zu verwöhnen! Unser Café am Markt bietet jetzt Bärlauchsuppe und Rhabarberkuchen an. Ein perfekter Start in den Frühling! 🌸 #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen, Kanäle: instagram,linkedin, Hashtags: #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen, Termin: 08.03.2027 09:00
- KI-Antwort (roh): `{"steps":[{"action":"beitrag.entwerfen","args":{"titel":"Neue Frühlingskarte","text":"Instagram: Frühling trifft auf Gaumenfreude! 🌿 Unser Café am Markt präsentiert ab Montag, 08.03.2027, eine brandneue Frühlingskarte! Probieren Sie unsere leckere Bärlauchsuppe und den hausgemachten Rhabarberkuchen. 🥣🍰 Termin: 08.03.2027, 09:00 Uhr. #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen\n\nLinkedIn: Wir freuen uns, Sie ab Montag, 08.03.2027, mit unserer neuen Frühlingskarte zu verwöhnen! Unser Café am Markt bietet jetzt Bärlauchsuppe und Rhabarberkuchen an. Ein perfekter Start in den Frühling! 🌸 #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen","kanaele":"instagram,linkedin","hashtags":"#Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen","zeit":"08.03.2027 09:00"}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=210Z antwort=787Z wissen=0
  - Protokoll: assist.plan social-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: „Neue Frühlingskarte“ · instagram, linkedin · 2027-03-08T09:00 · entwurf · Instagram: Frühling trifft auf Gaumenfreude! 🌿 Unser Café am Markt präsentiert ab Montag, 08.03.2027, eine brandneue Frühlingskarte! Probieren Sie unsere leckere Bärlauchsuppe und den hausgemachten Rhabarberkuchen. 🥣🍰 Termin: 08.03.2027, 09:00 Uhr. #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen  LinkedIn: Wir freuen uns, Sie ab Montag, 08.03.2027, mit unserer neuen Frühlingskarte zu verwöhnen! Unser Café am Markt bietet jetzt Bärlauchsuppe und Rhabarberkuchen an. Ein perfekter Start in den Frühling! 🌸 #Fruehlingskarte #Baelraechsuppe #Rhabarberkuchen · Befunde: keine
- Rückgängig-Liste: 0 → 1
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## produktfoto-programm – Versuch 1
- Auftrag: Schreib für das gewählte Foto eine Bildbeschreibung und einen Dateinamen: eine rote Keramiktasse mit Henkel vor hellem Hintergrund.
- Phase nach 7 s: vorschau – So sieht es aus. Behalten? Bildbeschreibung und Dateiname stehen nach „Ja, behalten“ beim Foto; der Dateiname gilt ab der nächsten Verarbeitung. „Rückgängig“ nimmt beides zurück.
- Plan: Bildtext schreiben – Bildbeschreibung: Rote Keramiktasse mit Henkel vor hellem Hintergrund, Dateiname: rode-keramiktasse-mit-henkel
- KI-Antwort (roh): `{"steps":[{"action":"bildtext.schreiben","args":{"bildtext":"Rote Keramiktasse mit Henkel vor hellem Hintergrund","datei":"rode-keramiktasse-mit-henkel"}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=131Z antwort=166Z wissen=0
  - Protokoll: assist.plan produktfoto-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: Bildtext „Rote Keramiktasse mit Henkel vor hellem Hintergrund“ (51 Zeichen) · Dateiname rode-keramiktasse-mit-henkel
- Rückgängig-Liste: 1 → 2
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## terminbuchung-programm – Versuch 1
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
- Social: True
- Produktfoto: True
- Termine: True
