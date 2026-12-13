# STUDIO-TUTOR-01 – Nachhilfe mit KI: Funktionskatalog

Funktionen nach dem Vorbild Khan Academy mit Khanmigo (nur Arbeitsweise, Clean-Room; Analyse `docs/claude/vorbilder/nachhilfe-khanmigo.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| NH-01 | Lernpfad je Fach und Klasse | Khan Academy Kurse | umgesetzt | Mathe 6 hat Brüche, Deutsch 3 hat Wortarten, nichts Fremdes | T0782_Nachhilfe |
| NH-02 | Antwort prüfen (Komma, Bruch, Rest, Groß/klein) | Khan Academy Übungen | umgesetzt | ungekürzter Bruch zählt nicht; ganze und gemischte Zahlen, übliche Einheiten und natürliche Formen („im Februar“) gelten, falsche Einheiten nicht | T0782_Nachhilfe, T0829d2Tests |
| NH-03 | Hinweise; Lösungsweg erst nach eigenem Versuch | Khanmigo | umgesetzt | falsch → Hinweis → Lösungsweg erst nach Versuch | T0782_Nachhilfe, T0782Lernen_Ui |
| NH-04 | Beherrschungsstufen je Thema | Khan Academy Mastery | umgesetzt | steigt an zwei Tagen, fällt wieder | T0782_Nachhilfe |
| NH-05 | Wiederholung nach FSRS, „Heute wiederholen“ | – | umgesetzt | Runde von 5 Übungen setzt einen Termin | T0782_Nachhilfe |
| NH-06 | Lokale KI erklärt, Lösung wird zurückgehalten, Links entfernt | Khanmigo | umgesetzt | verratende Antwort zurückgehalten | T0782_Nachhilfe, T0782Lernen_Ui |
| NH-07 | KI erzeugt Übung als Vorschlag, ein Rückgängig-Schritt | Khanmigo | umgesetzt | Vorschau ändert nichts; Link oder fehlende Antwort abgelehnt | T0782Lernen_Ui |
| NH-08 | Eigene Übungen per CSV (auch Ablegen), CSV-Ausgabe | – | umgesetzt | CSV hin und zurück | T0782_Nachhilfe, T0782Lernen_Ui |
| NH-09 | Arbeitsblatt als ODT und DOCX | – | umgesetzt | Dateien mit Trendos Lesern gelesen | T0782_Nachhilfe, T0782_Belege |
| NH-10 | Kinderprofil: sokratischer Modus nicht abschaltbar | Khanmigo für Kinder | umgesetzt | Umschalten im Kinderprofil wirkungslos | T0782Lernen_Ui |
| NH-11 | Breites Fächerangebot über alle Klassen | Khan Academy | teilweise | sieben Fächer, 50 Themen; Mathe für jede Klasse von 1 bis 13, die anderen Fächer nur für einen Teil der Klassen | T0782_Nachhilfe, T0829dNachhilfeTests |
| NH-12 | Einstufungstest zum Start | Khan Academy Course Challenge | umgesetzt | je zwei Aufgaben aus bis zu sechs Themen, schlägt den Startpunkt vor, zählt nicht für den Fortschritt | T0829dNachhilfeTests, T0829dNachhilfe_Ui |
| NH-13 | Bericht für Eltern und Lehrkräfte | Khan Academy Elternbereich | umgesetzt | PDF, DOCX und ODT mit Stand, Übungstagen und offenen Aufgaben; eine Übungszeit wird nicht gemessen | T0829dNachhilfeTests, T0829dNachhilfe_Ui |
| NH-14 | Vorlesen und Spracheingabe | – | teilweise | liest die Aufgabe, nicht die Antwortknöpfe; Sprechen nur bei Aufgaben zum Eintippen, geprüft wird erst nach „Prüfen“. Getestet mit ersetzter Stimme und ersetztem Mikrofon, nicht mit echtem Ton | T0829dNachhilfeTests, T0829dNachhilfe_Ui |
| NH-15 | Nicht auf Anhieb Gelöstes nochmal üben | Khan Academy Übungen | umgesetzt | genau dieselbe Aufgabe, erledigt bei richtig im ersten Versuch | T0829dNachhilfeTests, T0829dNachhilfe_Ui |
| NH-16 | Große Übungsfläche mit Auswahlknöpfen; angefangener Text bleibt erhalten | Khan Academy Übungen | umgesetzt | Speichern, Autosichern, Rückgängig, Dokumentwechsel, Schließen | T0829dNachhilfe_Ui |
