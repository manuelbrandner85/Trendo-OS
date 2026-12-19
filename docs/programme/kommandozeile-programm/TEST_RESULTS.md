# Kommandozeilen-Programme – Testergebnisse

Studio: Kommandozeilen-Programme (STUDIO-CLI-01) · Bereich: Entwickeln · Seite: `kommandozeile-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 16 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825a (STUDIO-CLI-01) ECHT: lokale KI (Ollama) legt einen Befehl an (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a Fremdes Projekt: Öffnen baut und startet nichts, „Bauen und starten“ und der Programm-Export sind gesperrt, Claude kann nicht vertrauen; nach dem Ja der Person läuft es; eigene Projekte gelten nach dem Wiederöffnen weiter als eigene | ✓ bestanden |
| T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht | ✓ bestanden |
| T-0825a STUDIO-CLI-01 Auftrag: Formel wird eine Python-Datei, die allein läuft und richtig rechnet; falsche Namen und Formeln werden abgelehnt | ✓ bestanden |
| T-0825a STUDIO-CLI-01 Bauen per Klick: erster Schritt, Namen, Angabe mit Grenzen, Rechnung und Text; Getipptes überlebt den Ansichtswechsel; ein Fehler springt an seine Stelle; Probelauf zeigt Ausgabe, Fehlerkanal und Exitcode | ✓ bestanden |
| T-0825a STUDIO-CLI-01 Claude baut: Befehl anlegen, ändern, ausprobieren, testen, speichern, exportieren ohne Karte; alles rückgängig zu machen; Antworten ohne vollen Pfad; Dateien außerhalb des Übungsordners startet Claude nicht | ✓ bestanden |
| T-0825a STUDIO-CLI-01 Dateien: alle Exporte nacheinander, jede Datei bleibt, kein Benutzerpfad; das fertige Programm aus dem ZIP läuft | ✓ bestanden |
| T-0825a STUDIO-CLI-01 ECHT gebaut: derselbe Aufruf läuft in C#, Python und Rust mit gleichem Ergebnis, alle Testfälle stimmen in allen Sprachen, ein geänderter Testfall fällt auf; Verlassen der Seite springt nicht zurück; Abbrechen endet sofort | ✓ bestanden |
| T-0825a STUDIO-CLI-01 KI „befehl.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Namen mit Umlaut, Großschreibung und Klammern ergeben denselben laufenden Befehl | ✓ bestanden |
| T-0825a STUDIO-CLI-01 KI-Grenzen: nur ein neuer Befehl, Vorhandenes bleibt; doppelte Namen, unbekannte Werte und fehlende Ausgabe werden abgelehnt; die Vorschläge haben genug Wörter | ✓ bestanden |
| T-0825a STUDIO-CLI-01 Menüleiste: Knopfleiste aus → Befehle, Angaben, Bausteine, Probe, Testfälle und alle Ansichten über das Menü; der goldene Hauptschritt ist der nächste Schritt | ✓ bestanden |
| T-0825a Sicherheit: Eigen ist nur, was in Trendo neu entstand. Fremder Inhalt bleibt fremd nach Abkoppeln, Neuladen, Übernehmen, alter Version, Einfügen und Wiederholen; Rückgängig zum eigenen Stand gilt wieder; ein fremdes Dokument mit „help“ führt beim Öffnen nichts aus | ✓ bestanden |
| T-0825a Sicherheit: Vorher, Nachher, Behalten, KI-Vorschau und Claudes Arbeitsdatei machen aus fremdem Inhalt kein eigenes Projekt | ✓ bestanden |
| T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich | ✓ bestanden |
| T-0825k C1: Gewählte Zeile in Listen mit zwei Zeilen hat in jedem Stil für beide Zeilen mindestens 4,5:1, auch mit Fokus | ✓ bestanden |
| T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht | ✓ bestanden |
| T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld | ✓ bestanden |
