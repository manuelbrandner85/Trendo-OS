# STUDIO-PRINTSCAN-01 – Drucker & Scanner: Funktionskatalog

Funktionen nach den Vorbildern (Windows „Drucker & Scanner“, Windows-Druckerhilfe, NAPS2, VueScan – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/drucker-windows-naps2.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821b_Geraete = Kern, T0821bGeraete_Ui = Oberfläche mit Test-Ersatz für Windows).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| DS-01 | Drucker und Warteschlangen lesen (Zustand, Aufträge mit Zeitzone) | Windows | Ausgabe lesen, Speichern/Laden | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| DS-02 | Standarddrucker nach Ja, Rückweg zum bisherigen | Windows | Plan nennt bisherigen Standard | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| DS-03 | Testseite nur nach Ja | Windows | Nein druckt nicht | umgesetzt | T0821bGeraete_Ui |
| DS-04 | Hängenden Auftrag abbrechen nach Ja | Windows-Druckerhilfe | Ersatz bekommt Drucker und Auftrag | umgesetzt | T0821bGeraete_Ui |
| DS-05 | Fehlersuche: hängt, blockiert, offline, Papier, Toner, kein Standard | Windows-Druckerhilfe | Ursache aus fester Liste | umgesetzt | T0821b_Geraete |
| DS-06 | Warteschlange neu starten: Verwalterrechte ehrlich, Windows-Weg | Windows-Druckerhilfe | Rückgabe 5 = Verwalter | umgesetzt | T0821b_Geraete |
| DS-07 | Scannen über WIA nach Ja | NAPS2 | Seite liegt im Ordner Scans | umgesetzt | T0821bGeraete_Ui |
| DS-08 | Bilder als Seiten übernehmen, kaputtes Bild mit Satz | NAPS2 | Original unverändert | umgesetzt | T0821bGeraete_Ui |
| DS-09 | Seiten aufbereiten und als PDF speichern | NAPS2, VueScan | PDF mit zwei Seiten | umgesetzt | T0821bGeraete_Ui |
| DS-10 | Drucker-CSV mit entschärften Formeln; Seiten nur aus dem Scan-Ordner | – | kein „..“, kein Netzpfad | umgesetzt | T0821b_Geraete |
| DS-11 | KI-Diagnose (Vorschau, Ja, Rückgängig); unbekannter Drucker abgelehnt | – | KiCheck | umgesetzt | T0821bGeraete_Ui |
| DS-12 | Kinderprofile drucken und scannen nicht | – | rbac.denied | umgesetzt | T0821bGeraete_Ui |
| DS-13 | Texterkennung, Duplex, TWAIN | NAPS2 | – | fehlt | – |
