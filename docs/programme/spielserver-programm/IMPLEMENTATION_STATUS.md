# Spiele-Server & Bestenlisten – Umsetzungsstand

Studio: Spiele-Server & Bestenlisten (STUDIO-GAMESERVER-01) · Bereich: Entwickeln · Seite: `spielserver-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| GS-01 | Bestenlisten: mehr oder weniger ist besser; bester, letzter oder alle Läufe zählen | Implementiert | `T0825cSpielbuch_Ui` |
| GS-02 | Heute, diese Woche, immer; Wechsel um Mitternacht der gewählten Zeitzone | Implementiert | `T0825cSpielbuch_Ui` |
| GS-03 | Spielernamen ohne Konto, eindeutig, gesperrte Wörter | Implementiert | `T0825cSpielbuch_Ui` |
| GS-04 | Spielstände, ein altes Gerät überschreibt keinen neueren Stand | Implementiert | `T0825cSpielbuch_Ui` |
| GS-05 | Räume für 2 bis 16 Spieler, der Server reicht Nachrichten weiter | Implementiert | `T0825cSpielbuch_Ui` |
| GS-06 | Schutz: unterschriebene Läufe, Grenzwerte, Begrenzung je Zeit, Sperrliste; Hinweis auf die Grenzen | Implementiert | `T0825cSpielbuch_Ui` |
| GS-07 | Datensparsam: Auskunft und Löschen, auch auf der Platte | Implementiert | `T0825cSpielbuch_Ui` |
| GS-08 | Server im Studio starten, nur auf diesem PC, mit Verwaltung; endet mit dem Dokument | Implementiert | `T0825cSpielserver_Ui` |
| GS-09 | Lasttest mit Messwerten und Abgleich der Liste | Implementiert | `T0825cSpielserver_Ui` |
| GS-10 | Server-Projekt als ZIP mit Dockerfile und Anleitung | Implementiert | `T0825cSpielserver_Ui` |
| GS-11 | Anbindung für Browserspiele, Pixel-Spiele und Godot, dazu ein Beispielspiel | Implementiert | `reports/T-0825c/logs` |
| GS-12 | Lokale KI legt Listen nach Ja an, Claude baut mit; Starten und weitere Webseiten nur die Person | Implementiert | `T0825cSpielserver_Ui` |
| GS-13 | Freunde, Chat, Turniere, Spielsuche, Regeln auf dem Server | Geplant | `–` |
| GS-14 | Eigene HTML-Spiele im Ordner `www` liefert der Server selbst aus; fremde Seiten und per Doppelklick geöffnete Dateien lehnt er ab | Implementiert | `T0825cSpielserver_Ui` |
| GS-15 | Die Datendatei bleibt begrenzt: Verdichten, Höchstzahl je Spieler und Minute, Obergrenze für alle Spielstände | Implementiert | `T0825cSpielbuch_Ui` |

0 von 15 Funktionen getestet.
