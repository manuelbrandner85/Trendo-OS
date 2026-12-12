# Systemprotokolle – Funktionsmatrix

Studio: Systemprotokolle (STUDIO-EVENTLOG-01) · Bereich: System & Sicherheit · Seite: `ereignisse-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Quelle: `docs/spec/kataloge/STUDIO-EVENTLOG-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| EV-01 | Protokolle System, Anwendung und Setup dieses PCs lesen (Zeitraum 1 bis 365 Tage, Höchstzahl je Protokoll) – nur lesen | Vorhanden | umgesetzt |
| EV-02 | Gruppen „Was ist passiert“: Bluescreen, unerwartet ausgeschaltet, Programmabsturz, Dienst- und Treiberfehler – Wichtiges zuerst | Vorhanden | umgesetzt |
| EV-03 | Filter nach Ebene, Protokoll, Quelle, Ereignis-IDs, Zeitraum und Text | Vorhanden | umgesetzt |
| EV-04 | Detail mit Zeit samt Zeitzone, ganzem Text und „Nur diese Art zeigen“ | Vorhanden | umgesetzt |
| EV-05 | Gefilterte Einträge als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) | Vorhanden | umgesetzt |
| EV-06 | Protokoll-Kopie als EVTX (Windows-Export); ehrlicher Hinweis, dass eingebettete Meldungstexte fehlen | Vorhanden | umgesetzt |
| EV-07 | Gespeicherte .evtx (nur Windows) und .csv öffnen – auch CSV der Ereignisanzeige; Pfad geprüft, aus der Datei wird nichts gestartet | Vorhanden | umgesetzt |
| EV-08 | Nur lesen: Trendo löscht und leert keine Protokolle | Vorhanden | umgesetzt |
| EV-09 | Nicht lesbares Protokoll (Rechte) wird genannt, der Rest gelesen; alle nicht lesbar → klare Meldung | Vorhanden | umgesetzt |
| EV-10 | Zeit mit Zeitzone; Zeitumstellung (doppelte Stunde) richtig eingeordnet | Vorhanden | umgesetzt |
| EV-11 | KI erklärt einen Eintrag in Alltagswörtern (Vorschau, „Ja, behalten“, Rückgängig); nur zu vorhandenen Einträgen, ohne Befehle und Links | Vorhanden | umgesetzt |
| EV-12 | Speichern und Laden der Auswertung mit Filter und Erklärungen | Vorhanden | umgesetzt |
| EV-13 | Eigene Ansichten mit XML-Abfrage | Noch zu entwickeln | fehlt |
| EV-14 | Aufgabe an ein Ereignis anhängen | Noch zu entwickeln | bewusst nicht (würde das System ändern) |

## Werkzeuge der Oberfläche
- Protokolle lesen (Lesen)
- Datei öffnen … (Lesen)
- Gefilterte Einträge (CSV) (Exportieren)
- Protokoll-Kopie (EVTX, für die Ereignisanzeige) (Exportieren)
