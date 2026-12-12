# Autostart aufräumen – Testplan

Studio: Autostart aufräumen (STUDIO-AUTOSTART-01) · Bereich: System & Sicherheit · Seite: `autostart-programm` · Stand: 0.9.142 (Stand 51ca3f0)

23 Tests sprechen dieses Programm an.

- Jedes Programm: Claude sieht alle Befehle aller Stufen, die Seite und die Daten
- T-0821a Autostart KI: „autostart.erklaeren“ schreibt nur eine Notiz (Vorschau → Ja, behalten → Rückgängig), schaltet nichts; Links in der Erklärung werden abgelehnt
- T-0821a Autostart: Einlesen (Ersatz) → fehlende zuerst → eigenen Eintrag ausschalten → Vorschau → Ja → Sicherung → Wiederherstellen; fremde nur Windows-Weg (Testmodus öffnet nichts); CSV und Vergleich
- T-0821a E2E über die Brücke: Claude klickt „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“, „Zurückholen“ – Karte nennt die Wirkung; Nein: nichts geändert; selbst mit Ja ändert die KI nichts (nur der Mensch)
- T-0821a ECHT: lokale KI (Ollama) in allen drei Studios – Aufräumen vorschlagen, Autostart erklären, Ereignis erklären; je Vorschau, „Ja, behalten“, Prüfung, Rückgängig (nur mit TRENDO_T0821A_ECHT; Systemteile bleiben Ersatz)
- T-0821a RechteKern Autostart: Kinderprofil liest, ändert aber nichts – „Plan ausführen“ verweigert, Ersatz-System ohne Schreibzugriff
- T-0821a RechteKern Speicher: Kinderprofil sieht und plant, „Plan ausführen“ verweigert mit klarem Satz – kein Ja-Knopf, nichts verschoben, Audit rbac.denied
- T-0821a Sicherheit 3: Kinderprofil liest nur freigegebene Ordner – fremder Ordner abgelehnt (rbac.denied), keine Laufwerksknöpfe, keine Temp-Kategorien
- T-0821a Sicherheit 4/5: die KI löst keine Systemänderung aus – „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“ und „Zurückholen“ nur durch den Menschen; Autostart und Protokolle sind sensible Seiten
- T-0821a Sicherheit 7: Programmwerkzeuge der Brücke (dokument_lesen, befehl, werkzeug, exportieren, speichern, dokument_setzen) fragen bei Autostart und Systemprotokollen zuerst; „nur für die Person“-Befehle laufen nie über Claude; Export und Speichern nur als geschwärzte Sicht
- T-0821a Sicherheit 7: andere Programme bleiben gleich – ohne private Seite keine Rückfrage, Lesen und Speichern wie bisher, Arbeitsdatei erlaubt
- T-0821a Sichtprüfung: Zahlenfelder im Speicher-Inspektor ohne „Datei wählen …“, Filter-Chips der Systemprotokolle gewählt nur mit goldenem Rand (eine goldene Fläche je Ansicht)
- T-0821a Speicher KI: „aufraeumen.vorschlagen“ merkt nur vor (Vorschau → Ja, behalten → Rückgängig); ein gesperrter Pfad der KI wird abgelehnt, nichts übernommen
- T-0821a Speicher: Ordner einlesen → Kacheln, groß, doppelt (SHA-256), Temp → In den Plan → Vorschau → Ja → Papierkorb (Testbereich) → Zurückholen → CSV und PDF; gesperrte Ordner bleiben gesperrt
- T-0821a Systemprotokolle KI: „ereignis.erklaeren“ speichert die Erklärung beim Eintrag (Vorschau → Ja, behalten → Rückgängig); das Protokoll bleibt unverändert
- T-0821a Systemprotokolle: Lesen (Ersatz) → Bluescreen zuerst → Filter Ebene/Protokoll/ID/Text → Eintrag wählen → CSV und EVTX (mit ehrlichem Hinweis) → CSV-Datei wieder öffnen
- T-0821i Befund 1: Hauptschritt „prog-next“ und Spiegel im Windows-Stil führen auf ihren Befehl zurück – bei jedem Programm, dessen Hauptbefehl nur für die Person ist
- T-0821i Befund 1: Plan-Weg – ein [[trendo:klick]] auf einen „nur für die Person“-Befehl läuft nie ohne Klick (ClaudePlanSafe) und wird auch nach „Ausführen“ abgelehnt
- T-0821i Befund 1: bei „nur die Sicht“ (Speicher aufräumen) lehnt „klicken“ Speichern, Speichern unter und Exporte ab – Claude nutzt „exportieren“/„speichern“ mit der geschwärzten Sicht
- T-0821i Befund 1: „klicken“ auf einen „nur für die Person“-Befehl – als Knopf, als Menüeintrag (ohne Knopfleiste) und als Hauptschritt – lehnt die Brücke ab; nichts ändert sich
- T-0821i Befund 2: Werkzeug für ein freies Programm, während eine private Seite offen ist – der Seiteninhalt geht ohne Zustimmung nicht zurück (BridgeDone, seite_lesen)
- T-0821k K8 Autostart: Knopfleiste aus → Menü „Einlesen“ liest die Einträge (Ersatz-System, nichts geschrieben)
- T-0821k4: Speicher, Autostart, Systemprotokolle – im leeren Dokument ist der Hauptschritt das Einlesen, nicht der CSV-Export; golden ist genau der erste Schritt
