# STUDIO-FILESYNC-01 – Dateien synchronisieren: Funktionskatalog

Funktionen nach den Vorbildern (FreeFileSync, SyncToy, Syncthing, GoodSync – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/abgleich-freefilesync.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821c_Sichern = Kern, T0821cSichern_Ui = Oberfläche, T0821c_Fremd = fremder Parser).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| FS-01 | Ordnerpaare anlegen, benennen, wechseln, löschen; links und rechts über „Ordner …“ wählen (Umlaute, Pfade über 260 Zeichen) | FreeFileSync, SyncToy | umgesetzt | Paar anlegen, beide Ordner wählen, Vergleichen zeigt die Dateien | T0821cSichern_Ui |
| FS-02 | Vergleich nach Änderungszeit und Größe oder nach Inhalt (SHA-256) | FreeFileSync | umgesetzt | geänderte Datei mit gleicher Zeit nur im Inhaltsvergleich erkannt | T0821c_Sichern |
| FS-03 | Zeitumstellung: 1 Stunde Unterschied (FAT) auf Wunsch gleich; Zeiten mit Abstand zu UTC | FreeFileSync | umgesetzt | Datei mit +1 h gilt als gleich, Anzeige im Sommer und Winter mit Zone | T0821c_Sichern |
| FS-04 | Spiegeln: rechts wird gleich links, Überzähliges rechts entfernt | FreeFileSync, SyncToy | umgesetzt | nach Ja ist rechts byte-gleich links | T0821c_Sichern, T0821cSichern_Ui |
| FS-05 | Aktualisieren: nur Neues und Neueres nach rechts, rechts nichts löschen, rechts Neueres ist Konflikt | FreeFileSync | umgesetzt | rechts neuere Datei bleibt unverändert | T0821c_Sichern |
| FS-06 | Zweiseitig mit gemerktem Stand: Löschen, Änderungen je Seite, Konflikte; erster Lauf löscht nie | FreeFileSync, Syncthing | umgesetzt | zweiter Lauf erkennt Löschen links und überträgt es | T0821c_Sichern |
| FS-07 | Vorschau jeder Aktion mit Kategorien; Richtung je Zeile per Kontextmenü; nichts geändert vor „Ja, synchronisieren“ | FreeFileSync | umgesetzt | Vorschau ändert keinen Ordner, Richtung umgestellt wird ausgeführt | T0821cSichern_Ui |
| FS-08 | Altes in den Papierkorb; ohne Papierkorb in den Versionsordner mit Zeit und Zone im Namen | Syncthing, FreeFileSync | umgesetzt | ersetzte Datei liegt im (Ersatz-)Papierkorb bzw. Versionsordner | T0821c_Sichern |
| FS-09 | Filter: Ausschlussmuster und „nur diese“; Laufwerks- und „..“-Muster abgelehnt | GoodSync, FreeFileSync | umgesetzt | ausgeschlossene Datei bleibt unberührt, „C:\…“ als Muster abgelehnt | T0821c_Sichern |
| FS-10 | Sicherheit: seit der Vorschau geänderte Datei übersprungen; Verknüpfungen nicht verfolgt, auch nicht nach der Vorschau eingeschoben; Netz-, Geräte- und Windows-Ordner und Ordner, die sie enthalten, abgelehnt | – | umgesetzt | Junction im Ordner wird gemeldet, Ziel bleibt unberührt | T0821c_Sichern, T0821c_Lehre |
| FS-11 | Protokoll je Lauf; Vorschau und Protokoll als CSV (entschärft, Zeit mit Zone) | FreeFileSync | umgesetzt | fremder CSV-Parser liest gleich viele Spalten, keine Formel | T0821c_Sichern, T0821c_Fremd |
| FS-12 | Profile ohne Dateien als JSON speichern und laden, fremde Profile geprüft | FreeFileSync (Stapelaufträge) | umgesetzt | fremdes Profil mit „..“ abgelehnt, gutes übernommen | T0821c_Sichern |
| FS-13 | Erinnerung „alle N Tage“ nur in Trendo, keine Windows-Aufgabe | – | umgesetzt | fällig nach N Tagen seit dem letzten Lauf | T0821c_Sichern |
| FS-14 | Nur Erwachsene gleichen ab; Kinderprofil vergleicht nur, und nur freigegebene Ordner (Rechte-Kern, Protokoll „rbac.denied“) | – | umgesetzt | Kinderprofil: Ja gesperrt, Aufruf abgelehnt, fremder Ordner abgelehnt, nichts geändert | T0821c_Sichern, T0821cSichern_Ui |
| FS-15 | KI schlägt Ausschlussmuster vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); den Abgleich löst die KI nie aus – Zustimmungskarte, danach lehnt der Knopf während des KI-Schritts ab | – | umgesetzt | Vorschau ändert nichts, Ja ergänzt nur Muster; Claude-Klick: Ordner byte-gleich, „ki.denied“ | T0821cSichern_Ui |
