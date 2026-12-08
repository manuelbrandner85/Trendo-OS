# STUDIO-DOCS-01 „Dokumentation schreiben“: Funktionskatalog

Stand 08.12.2026, T-0825c. Vorbilder: `docs/claude/vorbilder/doku-mkdocs-docusaurus.md`.

| ID | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| DK-01 | Seitenbaum: anlegen, verschieben, einrücken, entfernen | GitBook | umgesetzt | über die Menüleiste bedient | T0825cDoku_Ui |
| DK-02 | Markdown-Editor mit Vorschau, Getipptes bleibt beim Wechsel und Schließen | GitBook | umgesetzt | Seite, Dokument, Sicherung und Export | T0825cDoku_Ui |
| DK-03 | Code mit Farben, Hinweise, Tabellen, Listen, Bilder, Querverweise | Material for MkDocs | umgesetzt | fünfzehn Ausgaben verglichen | T0825cDokuTests |
| DK-04 | Versionen einfrieren, alte Versionen bleiben lesbar | Docusaurus | umgesetzt | alter Text bleibt | T0825cDokuTests |
| DK-05 | Gerüst aus C#, Python und JavaScript, ohne zu bauen | – | umgesetzt | Öffentliches gefunden, Text und Kommentare täuschen nicht | T0825cDokuTests |
| DK-06 | Prüfung: tote Verweise, fehlende Bilder, leere Seiten, übersprungene Überschriften, lange Sätze | Docusaurus | umgesetzt | acht Fehlerarten gefunden, Beispiel ohne Fund | T0825cDokuTests |
| DK-07 | Webseite mit Suche ohne Internet, hell und dunkel, Handy | Material for MkDocs | umgesetzt | Edge und Chrome ohne Netz, jeder Verweis hat ein Ziel | `reports/T-0825c/logs/doku-browser.txt` |
| DK-08 | Handbuch als PDF mit Inhalt und Seitenzahlen | – | umgesetzt | Seiten angesehen, lange Codezeilen passen | T0825cDokuTests |
| DK-09 | Markdown für GitHub mit Startseite und Hinweisen | GitBook | umgesetzt | Hinweise umgeschrieben | T0825cDokuTests |
| DK-10 | MkDocs-Ordner einlesen und ausgeben | Material for MkDocs | umgesetzt | hin und zurück gleich | T0825cDokuTests |
| DK-11 | Fremdes Markdown, HTML und `mkdocs.yml` bleiben wirkungslos | – | umgesetzt | zehn Angriffe, riesige Texte, vier böse YAML-Dateien | T0825cDokuTests |
| DK-12 | Lokale KI legt Seiten nach Ja an, Claude baut mit; Einlesen, Bilder, Freigabe und alte Versionen nur die Person | – | umgesetzt | echte Brücke mit Gegenproben | T0825cDoku_Ui |
| DK-13 | Gemeinsam schreiben, Kommentare, Übersetzungen, Veröffentlichen | GitBook | offen | – | – |
