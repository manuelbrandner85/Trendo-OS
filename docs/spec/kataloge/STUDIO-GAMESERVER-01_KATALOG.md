# STUDIO-GAMESERVER-01 „Spiele-Server & Bestenlisten“: Funktionskatalog

Stand 08.12.2026, T-0825c. Vorbilder: `docs/claude/vorbilder/spielserver-nakama-lootlocker.md`.

| ID | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| GS-01 | Bestenlisten: mehr oder weniger ist besser; bester, letzter oder alle Läufe zählen | Nakama | umgesetzt | Reihenfolge mit Gleichstand nachgerechnet | T0825cSpielbuch_Ui |
| GS-02 | Heute, diese Woche, immer; Wechsel um Mitternacht der gewählten Zeitzone | Nakama | umgesetzt | Sonntag 23:58 und Montag 0:01 in Berlin | T0825cSpielbuch_Ui |
| GS-03 | Spielernamen ohne Konto, eindeutig, gesperrte Wörter | LootLocker | umgesetzt | sieben ungültige Namen abgelehnt | T0825cSpielbuch_Ui |
| GS-04 | Spielstände, ein altes Gerät überschreibt keinen neueren Stand | Nakama | umgesetzt | falsche Nummer wird abgelehnt | T0825cSpielbuch_Ui |
| GS-05 | Räume für 2 bis 16 Spieler, der Server reicht Nachrichten weiter | Nakama | umgesetzt | zwei reden, der dritte passt nicht hinein | T0825cSpielbuch_Ui |
| GS-06 | Schutz: unterschriebene Läufe, Grenzwerte, Begrenzung je Zeit, Sperrliste; Hinweis auf die Grenzen | Nakama | umgesetzt | gefälscht, doppelt, fremd, zu schnell, zu hoch abgelehnt | T0825cSpielbuch_Ui |
| GS-07 | Datensparsam: Auskunft und Löschen, auch auf der Platte | – | umgesetzt | Name und Kennung stehen danach nicht mehr in der Datei | T0825cSpielbuch_Ui |
| GS-08 | Server im Studio starten, nur auf diesem PC, mit Verwaltung; endet mit dem Dokument | Nakama-Konsole | umgesetzt | Port antwortet nach dem Schließen nicht mehr | T0825cSpielserver_Ui |
| GS-09 | Lasttest mit Messwerten und Abgleich der Liste | – | umgesetzt | echte Anfragen, Liste stimmt | T0825cSpielserver_Ui |
| GS-10 | Server-Projekt als ZIP mit Dockerfile und Anleitung | Nakama | umgesetzt | mit dotnet gebaut, gestartet, neu gestartet; Dockerfile ungeprüft | T0825cSpielserver_Ui |
| GS-11 | Anbindung für Browserspiele, Pixel-Spiele und Godot, dazu ein Beispielspiel | LootLocker | umgesetzt | Edge, Chrome und Godot 4.7.1 haben wirklich gemeldet | `reports/T-0825c/logs` |
| GS-12 | Lokale KI legt Listen nach Ja an, Claude baut mit; Starten und weitere Webseiten nur die Person | – | umgesetzt | echte Brücke mit Gegenproben | T0825cSpielserver_Ui |
| GS-13 | Freunde, Chat, Turniere, Spielsuche, Regeln auf dem Server | Nakama | offen | – | – |
| GS-14 | Eigene HTML-Spiele im Ordner `www` liefert der Server selbst aus; fremde Seiten und per Doppelklick geöffnete Dateien lehnt er ab | – | umgesetzt | Edge und Chrome, Herkunft „null“ abgewiesen | T0825cSpielserver_Ui |
| GS-15 | Die Datendatei bleibt begrenzt: Verdichten, Höchstzahl je Spieler und Minute, Obergrenze für alle Spielstände | – | umgesetzt | vorher wuchs sie im Test auf 42 MB | T0825cSpielbuch_Ui |
