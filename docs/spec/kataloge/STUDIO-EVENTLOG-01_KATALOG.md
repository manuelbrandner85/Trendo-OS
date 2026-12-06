# STUDIO-EVENTLOG-01 – Systemprotokolle: Funktionskatalog

Funktionen nach den Vorbildern (Windows-Ereignisanzeige, Zuverlässigkeitsüberwachung, NirSoft BlueScreenView – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/systemprotokolle-ereignisanzeige.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821a_Aufraeumen = Kern, T0821aAufraeumen_Ui = Oberfläche, T0821a_Fremd = Prüfung im Zielprogramm).

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| EV-01 | Protokolle System, Anwendung und Setup dieses PCs lesen (Zeitraum 1 bis 365 Tage, Höchstzahl je Protokoll) – nur lesen | Ereignisanzeige | umgesetzt | T0821a_Aufraeumen (Echtlauf nur lesen), T0821aAufraeumen_Ui |
| EV-02 | Gruppen „Was ist passiert“: Bluescreen, unerwartet ausgeschaltet, Programmabsturz, Dienst- und Treiberfehler – Wichtiges zuerst | Zuverlässigkeitsüberwachung, BlueScreenView | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| EV-03 | Filter nach Ebene, Protokoll, Quelle, Ereignis-IDs, Zeitraum und Text | Ereignisanzeige „Filtern“ | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| EV-04 | Detail mit Zeit samt Zeitzone, ganzem Text und „Nur diese Art zeigen“ | Ereignisanzeige | umgesetzt | T0821aAufraeumen_Ui |
| EV-05 | Gefilterte Einträge als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) | Ereignisanzeige „Speichern“ | umgesetzt | T0821a_Aufraeumen, T0821a_Fremd, T0821aAufraeumen_Ui |
| EV-06 | Protokoll-Kopie als EVTX (Windows-Export); ehrlicher Hinweis, dass eingebettete Meldungstexte fehlen | Ereignisanzeige, wevtutil epl | umgesetzt | T0821a_Aufraeumen (Echtlauf), T0821aAufraeumen_Ui |
| EV-07 | Gespeicherte .evtx (nur Windows) und .csv öffnen – auch CSV der Ereignisanzeige; Pfad geprüft, aus der Datei wird nichts gestartet | Ereignisanzeige „Gespeichertes Protokoll öffnen“ | umgesetzt | T0821a_Aufraeumen, T0821a_Fremd, T0821aAufraeumen_Ui |
| EV-08 | Nur lesen: Trendo löscht und leert keine Protokolle | – | umgesetzt | T0821a_Aufraeumen |
| EV-09 | Nicht lesbares Protokoll (Rechte) wird genannt, der Rest gelesen; alle nicht lesbar → klare Meldung | – | umgesetzt | T0821a_Aufraeumen |
| EV-10 | Zeit mit Zeitzone; Zeitumstellung (doppelte Stunde) richtig eingeordnet | – | umgesetzt | T0821a_Aufraeumen |
| EV-11 | KI erklärt einen Eintrag in Alltagswörtern (Vorschau, „Ja, behalten“, Rückgängig); nur zu vorhandenen Einträgen, ohne Befehle und Links | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| EV-12 | Speichern und Laden der Auswertung mit Filter und Erklärungen | – | umgesetzt | T0821a_Aufraeumen |
| EV-13 | Eigene Ansichten mit XML-Abfrage | Ereignisanzeige | fehlt | – |
| EV-14 | Aufgabe an ein Ereignis anhängen | Ereignisanzeige | bewusst nicht (würde das System ändern) | – |
