# 3D-Druck-Studio: Prüfliste am echten Drucker (T-0819)

Die automatischen Tests laufen mit einem nachgebauten Drucker auf 127.0.0.1. Diese Liste prüft das, was nur am echten Gerät geht.
Alles mit einem Bambu-Lab-Drucker im eigenen Heimnetz. Trendo spricht nie die Bambu-Cloud an.

## Vorbereitung

- [ ] Drucker im selben WLAN wie der PC (2,4 GHz), Windows-Netzwerkprofil „Privates Netzwerk“.
- [ ] Am Drucker: Einstellungen ▸ Netzwerk ▸ „Nur LAN“ an, Zugangscode notieren.
- [ ] Optional für Steuern und Drucken: Entwicklermodus an (Bambu Handy geht dann nicht mehr).
- [ ] In Trendo unter „Programme von GitHub“ Bambu Studio einrichten (oder OrcaSlicer installiert).

## 1 Einrichten (Assistent)

- [ ] 3D-Druck ▸ „Drucker einrichten“: Schritt 1 findet den Drucker, „Übernehmen“ trägt Name, IP, Seriennummer und Modell ein.
- [ ] Schritt 2: Zugangscode speichern. Schritt 3 zeigt die Warnung zu Bambu Handy.
- [ ] Schritt 4 „Verbindung testen“: alle sechs Punkte grün (Netz, Port 8883, Anmeldung, Status, Dateiübertragung, Kamera).
- [ ] Falscher Zugangscode: Punkt „Anmeldung“ rot mit Hinweis „Zugangscode stimmt nicht“.

## 2 Verbinden

- [ ] „Verbinden“: oben „● Verbunden“. Status, Fortschritt, Temperaturen laufen mit, die Seite flackert nicht.
- [ ] Drucker-WLAN kurz trennen (Router oder Drucker aus/an): „● Getrennt – verbinde neu …“, danach „Wieder verbunden“.
- [ ] Drucker über DHCP eine neue IP geben (Router-Neustart): „Verbinden“ findet ihn per Seriennummer und übernimmt die neue IP.
- [ ] Nach einem Firmware-Update: Hinweis auf geändertes Zertifikat, „Zertifikat zurücksetzen“, dann verbindet es wieder.

## 3 Vorbereiten und Drucken

- [ ] Stufe „Einfach“: Würfel laden, Qualität „Standard“, „Drucken“. Trendo bereitet mit Bambu Studio vor. Dauer, Gramm und € erscheinen.
- [ ] Bestätigen: Datei wird übertragen, Druck startet mit dem passenden AMS-Fach.
- [ ] Licht an/aus und Tempo: Hinweis „der Drucker hat es übernommen“. Ohne Entwicklermodus: Hinweis „hat nicht reagiert“.
- [ ] Druck fertig: Windows-Meldung „Druck fertig“, Eintrag im Druckverlauf mit Gramm und €.
- [ ] Ohne Verbindung: „An Bambu Connect übergeben“ öffnet Bambu Connect mit der Datei (nur wenn installiert).

## 4 Modelle

- [ ] „Modell suchen“ ▸ NASA, Suchwort „rocket“: Treffer, „Auf die Platte“ lädt das Modell.
- [ ] Thingiverse oder Smithsonian mit eigenem Schlüssel.
- [ ] Printables im eingebauten Browser: Modell herunterladen, Trendo bietet die Datei an, Lizenz wählen, „Übernehmen“.

## 5 Kamera und Zeitraffer

- [ ] Profi ▸ „Live-Kamera“: Bild aktualisiert alle 2 s ohne Flackern (A1/P1: Port 6000; X1: RTSPS 322 mit FFmpeg).
- [ ] „Zeitraffer holen“: Video erscheint in der Liste, „Abspielen“ öffnet es.

Ergebnis mit Datum, Druckermodell und Firmware hier eintragen.
