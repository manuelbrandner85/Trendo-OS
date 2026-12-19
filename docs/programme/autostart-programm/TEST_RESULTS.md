# Autostart aufräumen – Testergebnisse

Studio: Autostart aufräumen (STUDIO-AUTOSTART-01) · Bereich: System & Sicherheit · Seite: `autostart-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 22 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Jedes Programm: Claude sieht alle Befehle aller Stufen, die Seite und die Daten | ✓ bestanden |
| T-0821a Autostart KI: „autostart.erklaeren“ schreibt nur eine Notiz (Vorschau → Ja, behalten → Rückgängig), schaltet nichts; Links in der Erklärung werden abgelehnt | ✓ bestanden |
| T-0821a Autostart: Einlesen (Ersatz) → fehlende zuerst → eigenen Eintrag ausschalten → Vorschau → Ja → Sicherung → Wiederherstellen; fremde nur Windows-Weg (Testmodus öffnet nichts); CSV und Vergleich | ✓ bestanden |
| T-0821a E2E über die Brücke: Claude klickt „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“, „Zurückholen“ – Karte nennt die Wirkung; Nein: nichts geändert; selbst mit Ja ändert die KI nichts (nur der Mensch) | ✓ bestanden |
| T-0821a ECHT: lokale KI (Ollama) in allen drei Studios – Aufräumen vorschlagen, Autostart erklären, Ereignis erklären; je Vorschau, „Ja, behalten“, Prüfung, Rückgängig (nur mit TRENDO_T0821A_ECHT; Systemteile bleiben Ersatz) | übersprungen |
| T-0821a RechteKern Autostart: Kinderprofil liest, ändert aber nichts – „Plan ausführen“ verweigert, Ersatz-System ohne Schreibzugriff | ✓ bestanden |
| T-0821a RechteKern Speicher: Kinderprofil sieht und plant, „Plan ausführen“ verweigert mit klarem Satz – kein Ja-Knopf, nichts verschoben, Audit rbac.denied | ✓ bestanden |
| T-0821a Sicherheit 3: Kinderprofil liest nur freigegebene Ordner – fremder Ordner abgelehnt (rbac.denied), keine Laufwerksknöpfe, keine Temp-Kategorien | ✓ bestanden |
| T-0821a Sicherheit 4/5: die KI löst keine Systemänderung aus – „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“ und „Zurückholen“ nur durch den Menschen; Autostart und Protokolle sind sensible Seiten | ✓ bestanden |
| T-0821a Sicherheit 7: Programmwerkzeuge der Brücke (dokument_lesen, befehl, werkzeug, exportieren, speichern, dokument_setzen) fragen bei Autostart und Systemprotokollen zuerst; „nur für die Person“-Befehle laufen nie über Claude; Export und Speichern nur als geschwärzte Sicht | ✓ bestanden |
| T-0821a Sicherheit 7: andere Programme bleiben gleich – ohne private Seite keine Rückfrage, Lesen und Speichern wie bisher, Arbeitsdatei erlaubt | ✓ bestanden |
| T-0821a Sichtprüfung: Zahlenfelder im Speicher-Inspektor ohne „Datei wählen …“, Filter-Chips der Systemprotokolle gewählt nur mit goldenem Rand (eine goldene Fläche je Ansicht) | ✓ bestanden |
| T-0821a Speicher KI: „aufraeumen.vorschlagen“ merkt nur vor (Vorschau → Ja, behalten → Rückgängig); ein gesperrter Pfad der KI wird abgelehnt, nichts übernommen | ✓ bestanden |
| T-0821a Speicher: Ordner einlesen → Kacheln, groß, doppelt (SHA-256), Temp → In den Plan → Vorschau → Ja → Papierkorb (Testbereich) → Zurückholen → CSV und PDF; gesperrte Ordner bleiben gesperrt | ✓ bestanden |
| T-0821a Systemprotokolle KI: „ereignis.erklaeren“ speichert die Erklärung beim Eintrag (Vorschau → Ja, behalten → Rückgängig); das Protokoll bleibt unverändert | ✓ bestanden |
| T-0821a Systemprotokolle: Lesen (Ersatz) → Bluescreen zuerst → Filter Ebene/Protokoll/ID/Text → Eintrag wählen → CSV und EVTX (mit ehrlichem Hinweis) → CSV-Datei wieder öffnen | ✓ bestanden |
| T-0821i Befund 1: Hauptschritt „prog-next“ und Spiegel im Windows-Stil führen auf ihren Befehl zurück – bei jedem Programm, dessen Hauptbefehl nur für die Person ist | ✓ bestanden |
| T-0821i Befund 1: Plan-Weg – ein [[trendo:klick]] auf einen „nur für die Person“-Befehl läuft nie ohne Klick (ClaudePlanSafe) und wird auch nach „Ausführen“ abgelehnt | ✓ bestanden |
| T-0821i Befund 1: bei „nur die Sicht“ (Speicher aufräumen) lehnt „klicken“ Speichern, Speichern unter und Exporte ab – Claude nutzt „exportieren“/„speichern“ mit der geschwärzten Sicht | ✓ bestanden |
| T-0821i Befund 1: „klicken“ auf einen „nur für die Person“-Befehl – als Knopf, als Menüeintrag (ohne Knopfleiste) und als Hauptschritt – lehnt die Brücke ab; nichts ändert sich | ✓ bestanden |
| T-0821i Befund 2: Werkzeug für ein freies Programm, während eine private Seite offen ist – der Seiteninhalt geht ohne Zustimmung nicht zurück (BridgeDone, seite_lesen) | ✓ bestanden |
| T-0821k K8 Autostart: Knopfleiste aus → Menü „Einlesen“ liest die Einträge (Ersatz-System, nichts geschrieben) | ✓ bestanden |
| T-0821k4: Speicher, Autostart, Systemprotokolle – im leeren Dokument ist der Hauptschritt das Einlesen, nicht der CSV-Export; golden ist genau der erste Schritt | ✓ bestanden |
