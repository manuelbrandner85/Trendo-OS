# Spiele-Server & Bestenlisten – Funktionsmatrix

Studio: Spiele-Server & Bestenlisten (STUDIO-GAMESERVER-01) · Bereich: Entwickeln · Seite: `spielserver-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Quelle: `docs/spec/kataloge/STUDIO-GAMESERVER-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| GS-01 | Bestenlisten: mehr oder weniger ist besser; bester, letzter oder alle Läufe zählen | Vorhanden | umgesetzt |
| GS-02 | Heute, diese Woche, immer; Wechsel um Mitternacht der gewählten Zeitzone | Vorhanden | umgesetzt |
| GS-03 | Spielernamen ohne Konto, eindeutig, gesperrte Wörter | Vorhanden | umgesetzt |
| GS-04 | Spielstände, ein altes Gerät überschreibt keinen neueren Stand | Vorhanden | umgesetzt |
| GS-05 | Räume für 2 bis 16 Spieler, der Server reicht Nachrichten weiter | Vorhanden | umgesetzt |
| GS-06 | Schutz: unterschriebene Läufe, Grenzwerte, Begrenzung je Zeit, Sperrliste; Hinweis auf die Grenzen | Vorhanden | umgesetzt |
| GS-07 | Datensparsam: Auskunft und Löschen, auch auf der Platte | Vorhanden | umgesetzt |
| GS-08 | Server im Studio starten, nur auf diesem PC, mit Verwaltung; endet mit dem Dokument | Vorhanden | umgesetzt |
| GS-09 | Lasttest mit Messwerten und Abgleich der Liste | Vorhanden | umgesetzt |
| GS-10 | Server-Projekt als ZIP mit Dockerfile und Anleitung | Vorhanden | umgesetzt |
| GS-11 | Anbindung für Browserspiele, Pixel-Spiele und Godot, dazu ein Beispielspiel | Vorhanden | umgesetzt |
| GS-12 | Lokale KI legt Listen nach Ja an, Claude baut mit; Starten und weitere Webseiten nur die Person | Vorhanden | umgesetzt |
| GS-13 | Freunde, Chat, Turniere, Spielsuche, Regeln auf dem Server | Noch zu entwickeln | offen |
| GS-14 | Eigene HTML-Spiele im Ordner `www` liefert der Server selbst aus; fremde Seiten und per Doppelklick geöffnete Dateien lehnt er ab | Vorhanden | umgesetzt |
| GS-15 | Die Datendatei bleibt begrenzt: Verdichten, Höchstzahl je Spieler und Minute, Obergrenze für alle Spielstände | Vorhanden | umgesetzt |

## Werkzeuge der Oberfläche
- Liste: mehr ist besser (Listen)
- Liste: weniger ist besser (Listen)
- Bestenliste entfernen (Listen)
- Server starten (Server)
- Server stoppen (Server)
- Beispielspiel öffnen (Server)
- Ordner für eigene Spiele (Server)
- Lasttest (Server)
- Bestenlisten (Ansehen)
- Schutz (Ansehen)
- Server (Ansehen)
- Lasttest (Ansehen)
- Anbindung (Ansehen)
- Server-Projekt (ZIP) (Exportieren)
- Anbindung für Browser (JavaScript) (Exportieren)
- Anbindung für Godot (GDScript) (Exportieren)
- Einstellungen (JSON) (Exportieren)
- Bestenliste (CSV) (Exportieren)
- Lasttest (Markdown) (Exportieren)
