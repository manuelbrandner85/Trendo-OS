# T-0820a ECHT: KI-Fachaktionen in Mahnungen, Belege & Spesen, Preise kalkulieren

Datum: 2026-12-06 06:05 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Beträge, Zinsen und Preise rechnet der eigene Kern.

## Mahnungen: mahntext.formulieren
- Auftrag: Formuliere den Text des aktuellen Mahnschreibens neu, freundlich aber bestimmt.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ ersetzt der Text den Stufentext dieses einen Schreibens – ein Rückgängig-Schritt nimmt ihn wieder heraus.
- Plan (verstanden über: KI (Ollama, qwen3:14b), 18 s): Text des aktuellen Mahnschreibens neu formulieren (text = Brieftext ohne Anrede und Gruß, mit Platzhaltern {nummer} {datum} {betrag} {frist} {summe}) – Brieftext mit Platzhaltern: Wir möchten Sie höflich an unsere Rechnung {nummer} vom {datum} erinnern, die am {faellig} fällig war. Bitte überweisen Sie den offenen Betrag bis zum {frist}. Falls Sie bereits gezahlt haben, können Sie dieses Schreiben ignorieren., Ton (freundlich, sachlich, bestimmt): freundlich aber bestimmt
- KI-Antwort (roh): `{"steps":[{"action":"mahntext.formulieren","args":{"text":"Wir möchten Sie höflich an unsere Rechnung {nummer} vom {datum} erinnern, die am {faellig} fällig war. Bitte überweisen Sie den offenen Betrag bis zum {frist}. Falls Sie bereits gezahlt haben, können Sie dieses Schreiben ignorieren.","ton":"freundlich aber bestimmt"}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=79Z antwort=340Z wissen=0
  - Protokoll: assist.plan mahnungen-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: neuer Text für das Schreiben zu RE-2026-014 – Beträge, Frist und Zinsen setzt Trendo selbst ein. Prüfe den Text in der Vorschau.
  - Protokoll: assist.apply mahnungen-programm „Formuliere den Text des aktuellen Mahnschreibens…“
- Eigener Text: „Wir möchten Sie höflich an unsere Rechnung {nummer} vom {datum} erinnern, die am {faellig} fällig war. Bitte überweisen Sie den offenen Betrag bis zum {frist}. Falls Sie bereits gezahlt haben, können Sie dieses Schreiben ignorieren.“
- Brief mit eingesetzten Werten: „Wir möchten Sie höflich an unsere Rechnung RE-2026-014 vom 22.09.2026 erinnern, die am 06.10.2026 fällig war. Bitte überweisen Sie den offenen Betrag bis zum 07.11.2026. Falls Sie bereits gezahlt haben, können Sie dieses Schreiben ignorieren.“
- Rückgängig: Dokument wie vorher = True

## Belege & Spesen: beleg.zuordnen
- Auftrag: Ordne den offenen Beleg ein: Kopierpapier, Ordner und Kugelschreiber vom Bürobedarf Beispiel, 19 Prozent Mehrwertsteuer.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ ändern sich Kategorie, Steuersatz und Händler dieses Belegs – Betrag und Datum bleiben, ein Rückgängig-Schritt nimmt es zurück.
- Plan (verstanden über: KI (Ollama, qwen3:14b), 11 s): Kategorie, Steuersatz und Händler des offenen Belegs aus dem erkannten Text bestimmen (kategorie = eine der Kategorien, satz = 0, 7 oder 19) – Kategorie: Reisekosten, Übernachtung, Fahrtkosten, Bewirtung, Büromaterial, Software, Fachliteratur, Porto, Telefon & Internet, Werbung, Sonstiges: Büromaterial, Steuersatz (0, 7 oder 19): 19, Händler (kurz): Bürobedarf Beispiel
- KI-Antwort (roh): `{"steps":[{"action":"beleg.zuordnen","args":{"kategorie":"Büromaterial","satz":19,"haendler":"Bürobedarf Beispiel"}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=120Z antwort=129Z wissen=0
  - Protokoll: assist.plan spesen-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: Beleg als „Büromaterial“ mit 19 % eingeordnet (vorher „Sonstiges“).
  - Protokoll: assist.apply spesen-programm „Ordne den offenen Beleg ein: Kopierpapier, Ordne…“
- Beleg: Kategorie „Büromaterial“, Satz 19 %, Händler „Bürobedarf Beispiel“, Betrag 47,60 € (unverändert)
- Rückgängig: Dokument wie vorher = True

## Preise kalkulieren: variante.anlegen
- Auftrag: Lege eine neue Variante an: Gartenbank aus Lärche, 140 Euro Material, 5 Stunden Arbeit bei 40 Euro Stundenlohn, 15 Prozent Gewinn, 60 Stück geplant, 4000 Euro Fixkosten.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Variante in die Kalkulation – ein Rückgängig-Schritt nimmt sie wieder heraus. Rechnen tut Trendo selbst.
- Plan (verstanden über: KI (Ollama, qwen3:14b), 25 s): Neue Kalkulationsvariante anlegen (Zahlen ohne Einheit, Prozente als Zahl) – Name der Variante: Gartenbank aus Lärche, Materialkosten je Stück in Euro: 140, Arbeitsstunden je Stück: 5, Stundenlohn in Euro: 40, Gewinnzuschlag in Prozent: 15, Geplante Menge: 60, Fixkosten im Zeitraum in Euro: 4000, Marktpreis netto in Euro (0 = keiner): 0
- KI-Antwort (roh): `{"steps":[{"action":"variante.anlegen","args":{"name":"Gartenbank aus Lärche","material":140,"stunden":5,"stundenlohn":40,"gewinn":15,"menge":60,"fixkosten":4000,"marktpreis":0}}],"frage":"Marktpreis wurde nicht angegeben, wurde 0 gesetzt. Bitte prüfen Sie die Angaben."}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=169Z antwort=271Z wissen=0
  - Protokoll: assist.plan preise-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: Variante „Gartenbank aus Lärche“ – Trendo rechnet 815,54 € netto (970,49 € brutto), Deckungsbeitrag 459,23 € je Stück. Zuschläge bitte mit deinen Werten prüfen.
  - Protokoll: assist.apply preise-programm „Lege eine neue Variante an: Gartenbank aus Lärch…“
- Variante „Gartenbank aus Lärche“: Material 140,00 €, 5 Std × 40,00 €, Gewinn 15 %, Menge 60, Fixkosten 4.000,00 €
- Kern rechnet: Selbstkosten 683,10 €, Listenpreis netto 815,54 €, brutto 970,49 €, DB 459,23 € je Stück
- Rückgängig: Dokument wie vorher = True

Ergebnis: bestanden.
