# Werkstatt & Holzbau – Testergebnisse

Studio: Werkstatt & Holzbau (STUDIO-WOODWORK-01) · Bereich: Technik & Fachgebiete · Seite: `holzbau-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 15 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0823b Claude-Weg Ende zu Ende: Claude klickt über die echte Brücke „Ja“ beim Hochladen, „Übersetzen“, „Boards suchen“ (auch den Seitenknopf) und die Importe – nichts davon läuft | ✓ bestanden |
| T-0823b ECHT: lokale KI (Ollama) in beiden Studios – nur mit TRENDO_T0823B_ECHT | übersprungen |
| T-0823b Holzbau: Knopfleiste aus → Menü „Möbel hinzufügen“, „Zuschnitt berechnen“ → geprüfter Plan | ✓ bestanden |
| T-0823b Holzbau: erster Schritt → Maß ändern → Reste → Verbindung → Einkauf → PDF, CSV, Einkauf, DXF → CSV-Import in neues Werkstück | ✓ bestanden |
| T-0823b KI-Sperre: Während Claude oder die KI bedient, lösen Übersetzen, Suchen, Hochladen, Monitor, „Ja“ und beide Importe nichts aus; danach wirkt es für die Person | ✓ bestanden |
| T-0823b KI: Möbel und Bauteile erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; KI sieht weder Notiz noch Code; Vorhandenes ist geschützt | ✓ bestanden |
| T-0823b Mikrocontroller: Fehler im Sketch, fehlendes Board-Paket und fehlendes arduino-cli werden ehrlich gemeldet | ✓ bestanden |
| T-0823b Mikrocontroller: Hochladen und Monitor zeigen erst eine Vorschau; „Nein“ ruft nichts auf, „Ja“ lädt (Ersatz); Monitor liest mit und stoppt; Protokoll ohne Anschluss | ✓ bestanden |
| T-0823b Mikrocontroller: Knopfleiste aus → Menü „Bauteil hinzufügen“, „Sketch aus Pinplan“, „Übersetzen“ (Ersatz) | ✓ bestanden |
| T-0823b Mikrocontroller: erster Schritt → doppelter Pin wird rot gemeldet → anderer Pin → Sketch → Ordner, PDF, CSV, ZIP → .ino wieder einlesen | ✓ bestanden |
| T-0823b Rechte: Kinderprofil darf nicht hochladen, mitlesen oder Pakete laden – Satz, Protokoll „rbac.denied“, kein Aufruf | ✓ bestanden |
| T-0823b Zugangsdaten: getipptes WLAN-Passwort kommt nie in Dokument, Export, KI-Sicht oder Protokoll; nur der Übersetzer bekommt es | ✓ bestanden |
| T-0823i Terminbuchung: Claude sieht die Tage mit Namen und kann einen anderen Tag wählen | ✓ bestanden |
| T-0823i: Auch mit Zustimmung liest und füllt Claude keine Zugangsdaten – Token der Heimautomation, WLAN-Passwort des Mikrocontrollers | ✓ bestanden |
| T-0823i: Heimautomation, Heizung, Netzplan und Mikrocontroller sind private Seiten – ohne Zustimmung gibt die Claude-Brücke weder Adressen noch Gerätenamen heraus | ✓ bestanden |
| T-0823i: alle sieben Technik-Studios sind Hüllen-Programme (also in T-0822 „alle Hüllen-Programme“ enthalten); ab Werk ist kein Befehl der Knopfleiste sichtbar, jeder steht im Menü | ✓ bestanden |
