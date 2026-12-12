# Server & Container – Funktionsmatrix

Studio: Server & Container (STUDIO-SERVER-01) · Bereich: Entwickeln · Seite: `server-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Quelle: `docs/spec/kataloge/STUDIO-SERVER-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| SV-01 | Dienste als Bausteine: Webserver, PostgreSQL, MariaDB, Zwischenspeicher, eigene App mit Node.js oder Python, eigener Dienst | Vorhanden | umgesetzt |
| SV-02 | Plan mit Verbindungen, Ziehen, Ordnen, Tastatur; dieselben Daten als Liste | Vorhanden | umgesetzt |
| SV-03 | Ports, Speicherorte, Werte, Netze, Grenzen, Neustart und Reihenfolge je Dienst | Vorhanden | umgesetzt |
| SV-04 | Compose-Datei erzeugen und einlesen; Unbekanntes bleibt als YAML-Stück erhalten, Kommentare fallen weg | Vorhanden | umgesetzt |
| SV-05 | Dockerfile erzeugen, einlesen und bearbeiten | Vorhanden | umgesetzt |
| SV-06 | Prüfung: doppelte und offene Ports, fehlende Version, root, Grenzen, Zustandsprüfung, Klartext-Passwörter, gefährliche Ordner, Kreise; eindeutige Funde per Klick beheben | Vorhanden | umgesetzt |
| SV-07 | Geheime Werte im Geheimnis-Speicher, in der Datei nur Platzhalter | Vorhanden | umgesetzt |
| SV-08 | Starten, Stoppen, Neustart, Stand, Protokoll, Auslastung mit Docker oder Podman, erst nach Ja | Vorhanden | umgesetzt |
| SV-09 | Container entfernen lässt Daten stehen, Daten löschen hat eine eigene Frage | Vorhanden | umgesetzt |
| SV-10 | Projektordner, der Dateien der Person nie überschreibt; Export als ZIP | Vorhanden | umgesetzt |
| SV-11 | Plan als SVG und PDF, Prüfbericht als Markdown | Vorhanden | umgesetzt |
| SV-12 | Lokale KI legt Dienste nach Ja an, Claude baut mit und startet eigene Pläne ohne schwere Funde; Ports ins Netz und Passwörter nur die Person | Vorhanden | umgesetzt |
| SV-13 | Konsole im Container, mehrere Rechner, Abbilder verwalten | Noch zu entwickeln | offen |
| SV-14 | Geprüft wird die Datei, die wirklich startet, samt Zusatzangaben; offene Netze, Zugriff auf diesen Rechner und nachgeladene Dateien werden genannt | Vorhanden | umgesetzt |
| SV-15 | Docker oder Podman bekommt nur Systemwerte, hinterlegte Geheimnisse und bestätigte Werte von diesem PC | Vorhanden | umgesetzt |

## Werkzeuge der Oberfläche
- Webserver (Dienste)
- Datenbank (PostgreSQL) (Dienste)
- Datenbank (MariaDB) (Dienste)
- Zwischenspeicher (Dienste)
- Eigene App (Node.js) (Dienste)
- Eigene App (Python) (Dienste)
- Anderer Dienst (Dienste)
- Verbinden (Dienste)
- Dienst entfernen (Dienste)
- Plan ordnen (Dienste)
- Datei einlesen … (Dienste)
- Funde beheben (Prüfen)
- Starten … (Betrieb)
- Stoppen … (Betrieb)
- Stand aktualisieren (Betrieb)
- Container entfernen … (Betrieb)
- Daten löschen … (Betrieb)
- Projektordner öffnen (Betrieb)
- Plan (Ansehen)
- Liste (Ansehen)
- Prüfung (Ansehen)
- Dateien (Ansehen)
- Betrieb (Ansehen)
- Compose-Datei (YAML) (Exportieren)
- Projektordner (ZIP) (Exportieren)
- Dockerfile (Text) (Exportieren)
- Plan (SVG) (Exportieren)
- Plan (PDF) (Exportieren)
- Prüfbericht (Markdown) (Exportieren)
