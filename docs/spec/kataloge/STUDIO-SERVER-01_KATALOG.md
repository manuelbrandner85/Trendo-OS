# STUDIO-SERVER-01 – Server & Container: Funktionskatalog

Funktionen nach den Vorbildern (Portainer, Docker Desktop, Dockge – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/server-portainer-dockge.md`), Stand 08.12.2026.
Abgrenzung: Hier entsteht die Beschreibung eines Servers. Den Quelltext der eigenen App schreibst du im Code-Studio.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0825cServerTests = Kern, T0825cServer_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| SV-01 | Dienste als Bausteine: Webserver, PostgreSQL, MariaDB, Zwischenspeicher, eigene App mit Node.js oder Python, eigener Dienst | Portainer-Vorlagen | umgesetzt | Anlegen über die Menüleiste | T0825cServerTests, T0825cServer_Ui |
| SV-02 | Plan mit Verbindungen, Ziehen, Ordnen, Tastatur; dieselben Daten als Liste | – | umgesetzt | N, P, Pfeile, Fokus bleibt | T0825cServer_Ui |
| SV-03 | Ports, Speicherorte, Werte, Netze, Grenzen, Neustart und Reihenfolge je Dienst | Portainer | umgesetzt | falsche Angabe ändert nichts | T0825cServer_Ui |
| SV-04 | Compose-Datei erzeugen und einlesen; Unbekanntes bleibt als YAML-Stück erhalten, Kommentare fallen weg | Dockge | umgesetzt | Rundlauf, Gegenprobe mit PyYAML | T0825cServerTests |
| SV-05 | Dockerfile erzeugen, einlesen und bearbeiten | Docker Desktop | umgesetzt | App-Vorlagen ohne Container echt gestartet | T0825cServerTests |
| SV-06 | Prüfung: doppelte und offene Ports, fehlende Version, root, Grenzen, Zustandsprüfung, Klartext-Passwörter, gefährliche Ordner, Kreise; eindeutige Funde per Klick beheben | – | umgesetzt | je Regel ein Fall | T0825cServerTests, T0825cServer_Ui |
| SV-07 | Geheime Werte im Geheimnis-Speicher, in der Datei nur Platzhalter | – | umgesetzt | Passwort weder im Dokument noch im Export, Protokoll geschwärzt | T0825cServerTests, T0825cServer_Ui |
| SV-08 | Starten, Stoppen, Neustart, Stand, Protokoll, Auslastung mit Docker oder Podman, erst nach Ja | Portainer, Dockge | umgesetzt | nur mit Ersatzprogramm, kein echtes Docker | T0825cServerTests, T0825cServer_Ui |
| SV-09 | Container entfernen lässt Daten stehen, Daten löschen hat eine eigene Frage | Portainer | umgesetzt | ohne eigenes Ja kein `--volumes` | T0825cServer_Ui |
| SV-10 | Projektordner, der Dateien der Person nie überschreibt; Export als ZIP | Dockge | umgesetzt | eigene Datei bleibt byte-gleich | T0825cServerTests |
| SV-11 | Plan als SVG und PDF, Prüfbericht als Markdown | – | umgesetzt | Datei gelesen | T0825cServer_Ui |
| SV-12 | Lokale KI legt Dienste nach Ja an, Claude baut mit und startet eigene Pläne ohne schwere Funde; Ports ins Netz und Passwörter nur die Person | – | umgesetzt | echte Brücke mit Gegenproben | T0825cServer_Ui |
| SV-13 | Konsole im Container, mehrere Rechner, Abbilder verwalten | Portainer, Komodo | offen | – | – |
| SV-14 | Geprüft wird die Datei, die wirklich startet, samt Zusatzangaben; offene Netze, Zugriff auf diesen Rechner und nachgeladene Dateien werden genannt | – | umgesetzt | 20 feindliche Pläne, vorher 19 rot | T0825cServerSicherTests |
| SV-15 | Docker oder Podman bekommt nur Systemwerte, hinterlegte Geheimnisse und bestätigte Werte von diesem PC | – | umgesetzt | Ersatzprogramm schreibt seine Umgebung mit | T0825cServerSicherTests, T0825cServer_Ui |
