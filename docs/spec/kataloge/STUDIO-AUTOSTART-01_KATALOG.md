# STUDIO-AUTOSTART-01 – Autostart aufräumen: Funktionskatalog

Funktionen nach den Vorbildern (Sysinternals Autoruns, Task-Manager „Autostart-Apps“, Windows-Einstellungen „Autostart“ – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/autostart-autoruns-taskmanager.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821a_Aufraeumen = Kern, T0821aAufraeumen_Ui = Oberfläche, T0821a_Fremd = Prüfung im Zielprogramm).

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| AS-01 | Einlesen: Run und RunOnce (Benutzer, alle Benutzer, 32-Bit), Autostart-Ordner (eigener und alle), geplante Aufgaben, automatisch startende Dienste – nur lesen | Autoruns | umgesetzt | T0821a_Aufraeumen (Echtlauf nur lesen) |
| AS-02 | Herausgeber und Signatur je Datei (eingebettet oder Katalog), Datei fehlt; Bewertung bekannt / unbekannt / fehlt, fehlende zuerst | Autoruns | umgesetzt | T0821a_Aufraeumen |
| AS-03 | Filter: Alle, Zu prüfen, Änderbar, Ohne Microsoft | Autoruns „Hide Microsoft Entries“ | umgesetzt | T0821aAufraeumen_Ui |
| AS-04 | Ausschalten und Einschalten nur für eigene Einträge (Run des Benutzers, eigener Autostart-Ordner) – wie der Task-Manager über „StartupApproved“, ohne Einträge zu löschen | Task-Manager | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| AS-05 | Plan → Vorschau → Ja; vor jeder Änderung eine Sicherung (im Dokument und als Datei), „Wiederherstellen“ stellt den alten Wert | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| AS-06 | Nach der Änderung nachlesen – übernimmt Windows sie nicht, gibt es einen klaren Fehler, die Sicherung bleibt | – | umgesetzt | T0821a_Aufraeumen |
| AS-07 | Fremde Einträge (alle Benutzer, Aufgaben, Dienste): ehrlicher Hinweis und der Windows-Weg (Einstellungen, Aufgabenplanung, Dienste) – kein stilles Hochstufen | Windows | umgesetzt | T0821aAufraeumen_Ui |
| AS-08 | Liste als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) | Autoruns „Save“ | umgesetzt | T0821a_Aufraeumen, T0821a_Fremd |
| AS-09 | Vergleich mit gespeichertem Stand – eigene CSV oder CSV von Autoruns (Entry, Launch String, Image Path): neu, weg, geändert | Autoruns „Compare“ | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| AS-10 | KI erklärt einen Eintrag als Notiz (Vorschau, „Ja, behalten“, Rückgängig); Befehle und Links abgelehnt, geschaltet wird nichts | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| AS-11 | Kinderprofil und Nicht-Verwalter: nur ansehen, Protokoll rbac.denied | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| AS-12 | Speichern und Laden der Liste mit Notizen und Sicherungen | – | umgesetzt | T0821a_Aufraeumen |
| AS-13 | Startauswirkung messen (Zeit beim Anmelden) | Task-Manager | fehlt | – |
| AS-14 | Prüfsumme an einen Online-Virenscanner schicken | Autoruns (VirusTotal) | bewusst nicht (keine Daten ins Internet ohne eigenes Ja) | – |
