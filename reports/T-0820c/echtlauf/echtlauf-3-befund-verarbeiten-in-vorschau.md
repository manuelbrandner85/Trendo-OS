# T-0820c ECHT: lokale KI schreibt in die offenen Dokumente der drei Studios

Datum: 2026-12-06 06:06 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Namen frei erfunden.

## social-programm
- Auftrag: Schreib einen Beitrag für Instagram und LinkedIn: Unser Café am Markt hat ab Montag, 08.03.2027, eine neue Frühlingskarte mit Bärlauchsuppe und Rhabarberkuchen. Termin 08.03.2027 09:00, höchstens drei Hashtags.
- Phase nach 18 s: vorschau – So sieht es aus. Behalten? Der Entwurf steht nach „Ja, behalten“ im Plan (Status Entwurf) – „Rückgängig“ nimmt ihn heraus. Veröffentlicht wird nichts.
- Plan: Beitrag entwerfen – Titel: Neue Frühlingskarte im Café am Markt, Text: Unser Café am Markt freut sich auf die neue Frühlingskarte! Ab Montag, 08.03.2027, können Sie Bärlauchsuppe und Rhabarberkuchen genießen. Termine: 08.03.2027 um 09:00. Besuchen Sie uns am Markt!, Kanäle: instagram,linkedin, Hashtags: #Fruehlingskarte #Baelrauchsuppe #Rhabarberkuchen, Termin: 2027-03-08 09:00
- KI-Antwort (roh): `{"steps":[{"action":"beitrag.entwerfen","args":{"titel":"Neue Frühlingskarte im Café am Markt","text":"Unser Café am Markt freut sich auf die neue Frühlingskarte! Ab Montag, 08.03.2027, können Sie Bärlauchsuppe und Rhabarberkuchen genießen. Termine: 08.03.2027 um 09:00. Besuchen Sie uns am Markt!","kanaele":"instagram,linkedin","hashtags":"#Fruehlingskarte #Baelrauchsuppe #Rhabarberkuchen","zeit":"2027-03-08 09:00"}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=210Z antwort=434Z wissen=0
  - Protokoll: assist.ki.nachfrage social-programm
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=156Z antwort=433Z wissen=0
  - Protokoll: assist.plan social-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: „Neue Frühlingskarte im Café am Markt“ · instagram, linkedin · 2027-03-08T09:00 · entwurf · Unser Café am Markt freut sich auf die neue Frühlingskarte! Ab Montag, 08.03.2027, können Sie Bärlauchsuppe und Rhabarberkuchen genießen. Termine: 08.03.2027 um 09:00. Besuchen Sie uns am Markt!  #Fruehlingskarte #Baelrauchsuppe #Rhabarberkuchen · Befunde: keine
- Rückgängig-Liste: 0 → 1
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## produktfoto-programm
- Auftrag: Schreib für das gewählte Foto eine Bildbeschreibung und einen Dateinamen: eine rote Keramiktasse mit Henkel vor hellem Hintergrund.
- Phase nach 18 s: vorschau – So sieht es aus. Behalten? Bildbeschreibung und Dateiname stehen nach „Ja, behalten“ beim Foto; der Dateiname gilt ab der nächsten Verarbeitung. „Rückgängig“ nimmt beides zurück.
- Plan: Dieses Foto → Bildtext schreiben – Bildbeschreibung: Rote Keramiktasse mit Henkel auf hellem Hintergrund, Dateiname: Rote Keramiktasse mit Henkel
- KI-Antwort (roh): `{"steps":[{"action":"pf-one","args":{"id":"p773542eb"}},{"action":"bildtext.schreiben","args":{"bildtext":"Rote Keramiktasse mit Henkel auf hellem Hintergrund","datei":"Rote Keramiktasse mit Henkel"}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=131Z antwort=213Z wissen=0
  - Protokoll: assist.plan produktfoto-programm schritte=2 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: Bildtext „Rote Keramiktasse mit Henkel auf hellem Hintergrund“ (51 Zeichen) · Dateiname rote-keramiktasse-mit-henkel
- Rückgängig-Liste: 1 → 2
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## terminbuchung-programm
- Auftrag: Leg einen neuen Termintyp an: Kurzberatung am Telefon, 20 Minuten, danach 5 Minuten Puffer, Ort Telefon.
- Phase nach 6 s: vorschau – So sieht es aus. Behalten? Der Termintyp steht nach „Ja, behalten“ in der Liste und auf der nächsten Buchungsseite – „Rückgängig“ nimmt ihn heraus.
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
