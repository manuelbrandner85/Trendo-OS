# Systemprotokolle – Umsetzungsstand

Studio: Systemprotokolle (STUDIO-EVENTLOG-01) · Bereich: System & Sicherheit · Seite: `ereignisse-programm` · Stand: 0.9.139 (Stand ca18bce)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| EV-01 | Protokolle System, Anwendung und Setup dieses PCs lesen (Zeitraum 1 bis 365 Tage, Höchstzahl je Protokoll) – nur lesen | Implementiert | `T0821a_Aufraeumen (Echtlauf nur lesen), T0821aAufraeumen_Ui` |
| EV-02 | Gruppen „Was ist passiert“: Bluescreen, unerwartet ausgeschaltet, Programmabsturz, Dienst- und Treiberfehler – Wichtiges zuerst | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| EV-03 | Filter nach Ebene, Protokoll, Quelle, Ereignis-IDs, Zeitraum und Text | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| EV-04 | Detail mit Zeit samt Zeitzone, ganzem Text und „Nur diese Art zeigen“ | Implementiert | `T0821aAufraeumen_Ui` |
| EV-05 | Gefilterte Einträge als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) | Implementiert | `T0821a_Aufraeumen, T0821a_Fremd, T0821aAufraeumen_Ui` |
| EV-06 | Protokoll-Kopie als EVTX (Windows-Export); ehrlicher Hinweis, dass eingebettete Meldungstexte fehlen | Implementiert | `T0821a_Aufraeumen (Echtlauf), T0821aAufraeumen_Ui` |
| EV-07 | Gespeicherte .evtx (nur Windows) und .csv öffnen – auch CSV der Ereignisanzeige; Pfad geprüft, aus der Datei wird nichts gestartet | Implementiert | `T0821a_Aufraeumen, T0821a_Fremd, T0821aAufraeumen_Ui` |
| EV-08 | Nur lesen: Trendo löscht und leert keine Protokolle | Implementiert | `T0821a_Aufraeumen` |
| EV-09 | Nicht lesbares Protokoll (Rechte) wird genannt, der Rest gelesen; alle nicht lesbar → klare Meldung | Implementiert | `T0821a_Aufraeumen` |
| EV-10 | Zeit mit Zeitzone; Zeitumstellung (doppelte Stunde) richtig eingeordnet | Implementiert | `T0821a_Aufraeumen` |
| EV-11 | KI erklärt einen Eintrag in Alltagswörtern (Vorschau, „Ja, behalten“, Rückgängig); nur zu vorhandenen Einträgen, ohne Befehle und Links | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| EV-12 | Speichern und Laden der Auswertung mit Filter und Erklärungen | Implementiert | `T0821a_Aufraeumen` |
| EV-13 | Eigene Ansichten mit XML-Abfrage | Geplant | `–` |
| EV-14 | Aufgabe an ein Ereignis anhängen | Geplant | `–` |

0 von 14 Funktionen getestet.
