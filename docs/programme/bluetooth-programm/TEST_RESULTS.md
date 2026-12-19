# Bluetooth – Testergebnisse

Studio: Bluetooth (STUDIO-BLUETOOTH-01) · Bereich: System & Sicherheit · Seite: `bluetooth-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 16 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0821b Bluetooth: erster Schritt liest Geräte → suchen → Lautsprecher koppeln: Vorschau ändert nichts, „Nein“ ruft nichts auf, „Ja“ koppelt (Ersatz) → Fehlersuche → CSV/JSON → Import aus Windows-CSV | ✓ bestanden |
| T-0821b Claude-Weg Ende zu Ende: Claude klickt „Ja, ausführen“ und die Importe über die echte Brücke – Karte nennt die Wirkung, „Nein“ lässt alles gleich, auch nach „Ja“ wird nichts gekoppelt, gedruckt, verbunden oder importiert | ✓ bestanden |
| T-0821b Drucker: lesen → Standard nach Ja (Rückweg angeboten) → Testseite „Nein“ druckt nicht → hängender Auftrag aus der Fehlersuche abbrechen nach Ja → Scannen nach Ja → Bild als Seite → PDF mit zwei Seiten, CSV | ✓ bestanden |
| T-0821b ECHT: lokale KI (Ollama) in allen drei Studios und nur-lesende Abfrage des echten Systems (Bluetooth, Drucker, dieser PC) – nur mit TRENDO_T0821B_ECHT | übersprungen |
| T-0821b Fernzugriff: Import .rdp mit Passwort und Startbefehl (verworfen, gemeldet, Original unverändert), SSH-config mit ProxyCommand, kaputte Datei mit Satz; Export .rdp, JSON, SSH-config, CSV | ✓ bestanden |
| T-0821b Fernzugriff: erste Verbindung anlegen → Adresse und Benutzer tippen → Verbinden: Vorschau schreibt nichts und startet nichts → Ja schreibt .rdp ohne Passwort und startet mstsc (Ersatz) → Erreichbar? → Dieser PC nur anzeigen | ✓ bestanden |
| T-0821b KI Bluetooth: „geraet.einordnen“ – Vorschau ändert nichts, „Ja, behalten“ setzt Art und Namen (ein Rückgängig-Schritt), Rückgängig nimmt es heraus; erfundene Art wird abgelehnt | ✓ bestanden |
| T-0821b KI Drucker: „drucker.diagnose“ – Diagnose erst nach Ja, Rückgängig entfernt sie; unbekannter Drucker und erfundene Ursache werden abgelehnt, gedruckt wird nie | ✓ bestanden |
| T-0821b KI Fernzugriff: „profil.anlegen“ – neue SSH-Verbindung erst nach Ja, verbunden wird nicht, Rückgängig entfernt sie; Host mit „-“ am Anfang wird abgelehnt | ✓ bestanden |
| T-0821b KI-Sperre: Während Claude oder die KI bedient, lösen „Ja, ausführen“ (koppeln, Testseite, verbinden) und die Importe nichts aus – Satz, Protokoll „geraete.ki-abgelehnt“, Plan bleibt für die Person; die Knöpfe stehen in PlattenKnoepfe | ✓ bestanden |
| T-0821b KiCheck: Bluetooth nur Art/Name/Notiz, Drucker nur neue Diagnosen, Fernzugriff nur eine neue Verbindung ohne Schlüssel – Fremdänderungen werden abgelehnt | ✓ bestanden |
| T-0821b Rechte: Kinderprofil sieht alles, ändert aber nichts – Koppeln, Standarddrucker, Testseite, Scannen und Verbinden werden mit Satz abgelehnt (Protokoll „rbac.denied“), der Ersatz wird nie aufgerufen | ✓ bestanden |
| T-0821b Rechte: Profilwechsel zwischen Vorschau und „Ja“ – die zweite Prüfung beim Ausführen lehnt ab, nichts wird aufgerufen | ✓ bestanden |
| T-0821i Nachtrag 3: Plan eines anderen Programms – wechselt während des Plans die Seite, endet er; der Hauptschritt der neuen Seite wird nicht geklickt | ✓ bestanden |
| T-0821i Nachtrag 4: Knopf in der Seite („Ordner einlesen …“ in Speicher aufräumen) – Claude öffnet die Ordnerwahl nicht | ✓ bestanden |
| T-0821i Nachtrag 4: „Geräte lesen“ (nur für die Person) – Claude erreicht es weder über den ersten Schritt noch über einen Plan noch als KI-Schritt direkt; nichts gelesen | ✓ bestanden |
| T-0821k K8 Bluetooth: Knopfleiste aus → Menü „Geräte lesen“ liest die gekoppelten Geräte (Ersatz) | ✓ bestanden |
