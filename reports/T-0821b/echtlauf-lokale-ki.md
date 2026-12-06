# T-0821b ECHT: Geräte & Verbindung

Datum: 2026-12-06 16:13 +01:00
Teil 1 – echtes Windows, nur lesen (Nur-lesen-Ersatz lehnt jeden Eingriff ab). Gerätenamen werden nicht protokolliert.
- Bluetooth lesen (3,2 s): 2 gekoppelte Geräte, davon 2 verbunden, 0 mit Akku; Funk an, Dienst läuft; Arten: Maus 1, Tastatur 1
- Drucker lesen (1,9 s): 2 Drucker (1 virtuell), 1 Standard, 0 Aufträge, 1 WIA-Scanner; Windows verwaltet Standard: True; Befunde: 0
- Dieser PC (0,3 s): Remotedesktop möglich: True, eingeschaltet: False, Adressen: 2; mstsc vorhanden: True, ssh vorhanden: True

Teil 2 – KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.). Bedienung über die Oberfläche (Vorlage „Beispiel“, Auftragszeile, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt.

## Bluetooth: geraet.einordnen
- Auftrag: Ordne das gewählte Gerät ein: ein Bluetooth-Lautsprecher in der Küche. Gib ihm einen kurzen Namen.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ ändern sich Art, eigener Name und Notiz dieses Geräts – in Windows ändert sich nichts, ein Rückgängig-Schritt nimmt es zurück.
- Plan (36 s): Das gewählte Bluetooth-Gerät einordnen: art = eine der Arten, name = kurzer eigener Name, notiz = ein Satz (optional) – Art: Kopfhörer, Lautsprecher, Maus, Tastatur, Controller, Handy, Computer, Uhr & Fitness, Drucker, Auto, Sonstiges: Lautsprecher, Eigener Name (kurz, z. B. „Kopfhörer Arbeitszimmer“): Küche
- KI-Antwort (roh): `{"steps":[{"action":"geraet.einordnen","args":{"art":"Lautsprecher","name":"Küche","notiz":""}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=98Z antwort=108Z wissen=0
  - Protokoll: assist.plan bluetooth-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: „Küche“ als Lautsprecher eingeordnet.
  - Protokoll: assist.apply bluetooth-programm „Ordne das gewählte Gerät ein: ein Bluetooth-Laut…“
- Gerät: Art „Lautsprecher“, eigener Name „Küche“, Notiz „“, gekoppelt False (unverändert)
- Rückgängig: Dokument wie vorher = True

## Drucker & Scanner: drucker.diagnose
- Auftrag: Stell eine Diagnose für den Laserdrucker Flur, der offline ist.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht die Diagnose in der Liste – gedruckt, gescannt oder umgestellt wird nichts; ein Rückgängig-Schritt nimmt sie zurück.
- Plan (7 s): Eine Diagnose für einen Drucker anlegen: drucker = Name aus der Liste, ursache = eine der Ursachen, hinweis = nächster Schritt in einem Satz – Name des Druckers (genau wie in der Liste): Laserdrucker Flur, Ursache: Warteschlange hängt, Drucker offline, Papier fehlt oder Stau, Toner oder Tinte leer, Klappe offen, Treiber oder Anschluss, Kein Standarddrucker, Keine Störung erkennbar: Drucker offline, Nächster Schritt in einem Satz: Prüfen Sie die Netzwerkverbindung und den Stromzustand des Druckers.
- KI-Antwort (roh): `{"steps":[{"action":"drucker.diagnose","args":{"drucker":"Laserdrucker Flur","ursache":"Drucker offline","hinweis":"Prüfen Sie die Netzwerkverbindung und den Stromzustand des Druckers."}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=63Z antwort=200Z wissen=0
  - Protokoll: assist.plan druckscan-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: „Laserdrucker Flur“ – Drucker offline.
  - Protokoll: assist.apply druckscan-programm „Stell eine Diagnose für den Laserdrucker Flur, d…“
- Diagnose: Drucker „Laserdrucker Flur“, Ursache „Drucker offline“, Hinweis „Prüfen Sie die Netzwerkverbindung und den Stromzustand des Druckers.“
- Rückgängig: Dokument wie vorher = True

## Fernzugriff: profil.anlegen
- Auftrag: Leg eine SSH-Verbindung zum NAS im Keller an: Adresse 192.168.178.40, Benutzer admin.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht die neue Verbindung in der Liste – verbunden wird nicht, Passwörter und Schlüssel trägst du selbst ein; ein Rückgängig-Schritt nimmt sie zurück.
- Plan (10 s): Eine neue Verbindung anlegen: art = rdp oder ssh, name, host = Rechnername oder IP, port (optional), benutzer (optional) – rdp (Remotedesktop, Windows) oder ssh (Linux, Raspberry Pi, NAS): ssh, Name der Verbindung: NAS im Keller, Rechnername oder IP-Adresse: 192.168.178.40, Port (leer = Standard 3389 bzw. 22): 22, Benutzername: admin
- KI-Antwort (roh): `{"steps":[{"action":"profil.anlegen","args":{"art":"ssh","name":"NAS im Keller","host":"192.168.178.40","port":22,"benutzer":"admin"}}],"frage":"Ist der Benutzer 'admin' für das NAS im Keller korrekt?"}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=85Z antwort=202Z wissen=0
  - Protokoll: assist.plan fernzugriff-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: Verbindung „NAS im Keller“ (SSH, 192.168.178.40:22) angelegt – verbunden wird erst mit „Verbinden …“.
  - Protokoll: assist.apply fernzugriff-programm „Leg eine SSH-Verbindung zum NAS im Keller an: Ad…“
- Verbindung: ssh „NAS im Keller“ 192.168.178.40:22, Benutzer „admin“, Schlüssel leer: True
- Rückgängig: Dokument wie vorher = True

Ergebnis: bestanden.
