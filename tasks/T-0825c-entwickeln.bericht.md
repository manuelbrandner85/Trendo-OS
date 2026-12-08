# T-0825c Server & Wissen – Bericht

Zweig `claude/T-0825c-entwickeln`, Basis `f817b6a02` (0.9.141). Nicht nach main, kein Merge, kein Release.

## Was gebaut wurde

### STUDIO-SERVER-01 „Server & Container“ (`server-programm`)
- Kern `src/Trendo.Core/Entwickeln/Server/`: Plan, Compose-Datei, Dockerfile, Prüfung, Geheimnisse, Aufruf von Docker oder Podman.
- Oberfläche `MainWindow.Server.cs`: Plan, Liste, Prüfung, Dateien, Betrieb. KI-Aktion `dienste.anlegen`.

### STUDIO-GAMESERVER-01 „Spiele-Server & Bestenlisten“ (`spielserver-programm`)
- Server `src/Trendo.Api/Spielserver/SpielServer.cs`. Dieselbe Datei läuft im Studio und liegt im exportierten Projekt.
- Oberfläche `MainWindow.Spielserver.cs`: Bestenlisten, Schutz, Server, Lasttest, Anbindung. KI-Aktion `bestenliste.anlegen`.

### STUDIO-CHATBOT-01 „Chatbots bauen“ (`chatbot-programm`)
- Kern `src/Trendo.Core/Entwickeln/Chatbot/`: Gesprächsplan, Suche, Gespräch, `chatbot.js` für die fertige Seite.
- Oberfläche `MainWindow.Chatbot.cs`: Ablauf, Wissen, Testgespräch, Testfälle, offene Fragen, Aussehen. KI-Aktion `frage.anlegen`.

### STUDIO-DOCS-01 „Dokumentation schreiben“ (`doku-programm`)
- Kern `src/Trendo.Core/Entwickeln/Doku/`: Markdown-Leser, Seitenbaum, Versionen, Quelltext-Gerüst, Ausgaben.
- Oberfläche `MainWindow.Doku.cs`: Schreiben mit Vorschau, Prüfung, Versionen, Bilder. KI-Aktion `seite.anlegen`.

## Anforderungen je Studio

| Server & Container | Stand |
|---|---|
| Dienste als Bausteine, Plan und Liste | erfüllt |
| Compose-Datei und Dockerfile erzeugen und einlesen | erfüllt, Unbekanntes bleibt erhalten, Kommentare fallen weg |
| Prüfung aller geforderten Regeln | erfüllt |
| Starten, Stoppen, Protokoll, Auslastung, Daten löschen nur mit Ja | **nur mit Ersatzprogramm geprüft**, auf diesem PC gibt es kein Docker |

| Spiele-Server & Bestenlisten | Stand |
|---|---|
| Bestenlisten, Namen, Spielstände, Räume | erfüllt |
| Server als Projekt und im Studio auf 127.0.0.1, Verwaltung, Lasttest | erfüllt, Projekt mit dotnet gebaut und gestartet, Dockerfile ungeprüft |
| Schutz vor Schummeln samt ehrlicher Grenzen, Auskunft und Löschen | erfüllt |
| Anbindung für Browserspiele und Godot, echter Durchlauf | erfüllt in Edge, Chrome und Godot 4.7.1 |
| Anbindung für „Pixel-Spiele“ | **teilweise**: Einbautext mit nachgestellter Seite geprüft, kein echter Export |

| Chatbots bauen | Stand |
|---|---|
| Gesprächsplan mit Bedingungen und Werten, Wissen mit Fundstelle | erfüllt |
| Läuft ohne KI, im Testgespräch wahlweise mit lokaler KI | erfüllt, der fertige Bot läuft immer ohne KI |
| Testfälle, offene Fragen, Übergabe an einen Menschen | erfüllt, die E-Mail schickt der Besucher selbst ab |
| Seite ohne Internet und Einbau, Hinweis auf den Bot | erfüllt in Edge und Chrome |
| Anweisungen in Wissenstexten steuern nichts | erfüllt |

| Dokumentation schreiben | Stand |
|---|---|
| Seitenbaum, Markdown mit Vorschau, Code, Hinweise, Tabellen, Bilder, Verweise, Versionen | erfüllt |
| Gerüst aus C#, Python und JavaScript, ohne zu bauen | erfüllt |
| Prüfung aller geforderten Punkte | erfüllt |
| Webseite mit Suche, PDF, Markdown für GitHub, MkDocs einlesen | erfüllt, Emoji fehlen im PDF |
| Fremdes Markdown und HTML sicher darstellen | erfüllt |

## Sicherheitsbefunde: alle sechs trafen zu und sind behoben

| Nr | Befund | Lösung |
|---|---|---|
| 1 | Prüfung las Felder, gestartet wurde anderes YAML | `ServerRisiko.cs` prüft denselben Baum, aus dem die Datei entsteht. Zusatzangaben, die ein Feld verdecken oder abweichen, werden abgelehnt. Claude ändert keine Roh-Angaben und öffnet nichts ins Netz. |
| 2 | Variablennamen aus der Datei landeten beim Docker-Aufruf | Namen werden immer erzeugt, reservierte Namen ohne Rücksicht auf Groß/klein abgelehnt |
| 3 | Verschachtelte Platzhalter und Durchreichen übersehen | Docker und Podman starten mit geleerter Umgebung: Systemwerte, Geheimnisse und im Startdialog bestätigte Werte |
| 4 | KI sah Roh-Angaben und Vorgabetexte fremder Pläne | Sicht ist eine Positivliste |
| 5 | `Origin: null` wurde angenommen | Wird immer abgelehnt. Eine Ausnahme für `file://` gibt es bewusst nicht. |
| 6 | Journal wuchs ohne Grenze | Verdichten ab 16 MB Zuwachs, 30 Sicherungen je Spieler und Minute, 512 MB für alle Stände, Laden zeilenweise mit Längengrenze |

### So erreicht ein exportiertes HTML-Spiel den Server
1. „Server“, „Ordner für eigene Spiele“ öffnet den Ordner `www`. Dort die HTML-Datei ablegen, `spielserver.js` liegt nach dem ersten Start schon da.
2. `http://127.0.0.1:<port>/name.html` öffnen, nicht per Doppelklick. Im Spiel `new SpielServer(location.origin)` verwenden.
3. Für „Pixel-Spiele“ muss die Content-Security-Policy des Exports `script-src 'self' 'unsafe-inline'; connect-src 'self'` enthalten. Der Einbautext im Studio zeigt die Zeile. `index.html` überschreibt Trendo bei jedem Start.

## Echte Läufe (`reports/T-0825c/logs/`)
- Spiele-Server: Edge und Chrome melden 10 und 19 Punkte, die Liste stimmt. Godot 4.7.1 sichtbar: melden, sichern, laden, Raum, löschen.
- Lasttest auf demselben PC: 50 Spieler, 145.439 Anfragen in 5 s, 99 von 100 unter 5,29 ms, 0 Fehler.
- Chatbot und Doku in Edge und Chrome ohne Netz: Konsole leer, kein Zugriff nach außen, keine Ziele unter 24 px. Doku: 11 Seiten, keine zu breit.
- Lokale KI qwen3:14b: alle vier Studios je ein Lauf bestanden, mit Vorschau, Ja und Rückgängig.

## Tests (gezielt, kein Volltest)
- Eigene Kerntests: 78 grün. Eigene UI-Tests: 45, davon 41 grün und 4 übersprungen. Übersprungen sind die KI-Echtläufe, die getrennt liefen.
- Kern, gezielter Filter: 214 Tests, 213 grün, 0 rot, 1 übersprungen.
- App, 46 gezielte Klassen samt den eigenen: 459 Tests, 455 grün, 0 rot, 4 übersprungen. Release-Build ohne Fehler.

## Rot-Nachweise (`reports/T-0825c/logs/rot/`)
- `sicherheit-vorher.txt`: Stand vor der Korrektur, 19 von 20 Kernfällen rot, KI-Sicht rot, Journal 42 MB, `Origin: null` angenommen.
- `chatbot-doku-ohne-schutz.txt`: Maskierung und Claude-Sperren absichtlich ausgebaut, 13 Kerntests und beide Gegenproben rot. Danach byte-gleich wiederhergestellt.

## Quellen und Lizenzen
- Keine neue Bibliothek, kein fremder Code. Beispieltexte selbst geschrieben, Studiobilder lokal mit FLUX.2 [klein] 4B erzeugt (`docs/design/STUDIOBILDER.json`).
- Vorbild-Analysen mit Quellen in `docs/claude/vorbilder/`: `server-portainer-dockge.md`, `spielserver-nakama-lootlocker.md`, `chatbot-voiceflow-typebot.md`, `doku-mkdocs-docusaurus.md`. Die Doku von Botpress wurde nicht gelesen, stattdessen Typebot.

## Bilder
`reports/T-0825c/bilder/`: 6 zu Server, 8 zu Spiele-Server, 10 zu Chatbot, 10 zu Doku. Prüfsummen in `SHA256SUMS`.

## Ehrlich
- Kein echtes Docker oder Podman: Starten, Stoppen, Protokoll und Auslastung liefen nur gegen ein Ersatzprogramm. Das Dockerfile des Spiele-Servers wurde nie gebaut.
- Ein Spiel, das beim Spieler läuft, lässt sich nie ganz gegen Schummeln schützen. Das steht auch im Studio.
- Emoji erscheinen im PDF als leeres Kästchen.
- Die lokale KI brauchte 50 bis 158 Sekunden je Auftrag. Sie legt Doku-Seiten mit leeren Abschnitten an.
- Offen laut Katalog: Konsole im Container und mehrere Rechner; Freunde, Chat und Turniere; WhatsApp und Telegram; gemeinsames Schreiben und Übersetzungen.
- Beim Zusammenführen mit a, b und d müssen Zähl-Tests und Kopfzeile von `KATALOG.md` erneut angepasst werden.

## Vorschlag für die Neuerungen (0.9.142)
- **Server & Container:** Dienste als Plan zusammenstellen, Compose-Datei und Dockerfile erzeugen, Schwachstellen finden, mit Docker oder Podman starten.
- **Spiele-Server & Bestenlisten:** Bestenlisten, Spielstände und Räume für eigene Spiele, auf diesem PC oder als fertiges Server-Projekt.
- **Chatbots bauen:** Gespräche planen, eigene Texte als Wissen, testen, als Webseite ohne Internet weitergeben.
- **Dokumentation schreiben:** Seiten mit Vorschau, Gerüst aus dem Quelltext, Webseite mit Suche, PDF und Markdown.
- **Ehrlich:** Der Betrieb mit echtem Docker ist noch nicht erprobt. Emoji fehlen im PDF. Spiele aus „Pixel-Spiele“ brauchen eine geänderte Zeile, bevor sie Punkte melden.

## Rust-Prüfung
Rust eingesetzt: NEIN. Der Server schafft 29.072 Anfragen je Sekunde in C#, das reicht weit.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, T-0825c
- Verwendete Sprachen: C# (Avalonia, ASP.NET Core), JavaScript und CSS für die Exporte, GDScript für Godot
- Rust eingesetzt: NEIN / Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende C#-Programmhülle, kein Leistungsengpass
- Durchgeführte Tests: siehe „Tests“
- Gemessene Verbesserungen: keine (neue Funktionen)
- Offene Probleme: siehe „Ehrlich“
