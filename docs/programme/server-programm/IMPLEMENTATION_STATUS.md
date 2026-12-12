# Server & Container – Umsetzungsstand

Studio: Server & Container (STUDIO-SERVER-01) · Bereich: Entwickeln · Seite: `server-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| SV-01 | Dienste als Bausteine: Webserver, PostgreSQL, MariaDB, Zwischenspeicher, eigene App mit Node.js oder Python, eigener Dienst | Implementiert | `T0825cServerTests, T0825cServer_Ui` |
| SV-02 | Plan mit Verbindungen, Ziehen, Ordnen, Tastatur; dieselben Daten als Liste | Implementiert | `T0825cServer_Ui` |
| SV-03 | Ports, Speicherorte, Werte, Netze, Grenzen, Neustart und Reihenfolge je Dienst | Implementiert | `T0825cServer_Ui` |
| SV-04 | Compose-Datei erzeugen und einlesen; Unbekanntes bleibt als YAML-Stück erhalten, Kommentare fallen weg | Implementiert | `T0825cServerTests` |
| SV-05 | Dockerfile erzeugen, einlesen und bearbeiten | Implementiert | `T0825cServerTests` |
| SV-06 | Prüfung: doppelte und offene Ports, fehlende Version, root, Grenzen, Zustandsprüfung, Klartext-Passwörter, gefährliche Ordner, Kreise; eindeutige Funde per Klick beheben | Implementiert | `T0825cServerTests, T0825cServer_Ui` |
| SV-07 | Geheime Werte im Geheimnis-Speicher, in der Datei nur Platzhalter | Implementiert | `T0825cServerTests, T0825cServer_Ui` |
| SV-08 | Starten, Stoppen, Neustart, Stand, Protokoll, Auslastung mit Docker oder Podman, erst nach Ja | Implementiert | `T0825cServerTests, T0825cServer_Ui` |
| SV-09 | Container entfernen lässt Daten stehen, Daten löschen hat eine eigene Frage | Implementiert | `T0825cServer_Ui` |
| SV-10 | Projektordner, der Dateien der Person nie überschreibt; Export als ZIP | Implementiert | `T0825cServerTests` |
| SV-11 | Plan als SVG und PDF, Prüfbericht als Markdown | Implementiert | `T0825cServer_Ui` |
| SV-12 | Lokale KI legt Dienste nach Ja an, Claude baut mit und startet eigene Pläne ohne schwere Funde; Ports ins Netz und Passwörter nur die Person | Implementiert | `T0825cServer_Ui` |
| SV-13 | Konsole im Container, mehrere Rechner, Abbilder verwalten | Geplant | `–` |
| SV-14 | Geprüft wird die Datei, die wirklich startet, samt Zusatzangaben; offene Netze, Zugriff auf diesen Rechner und nachgeladene Dateien werden genannt | Implementiert | `T0825cServerSicherTests` |
| SV-15 | Docker oder Podman bekommt nur Systemwerte, hinterlegte Geheimnisse und bestätigte Werte von diesem PC | Implementiert | `T0825cServerSicherTests, T0825cServer_Ui` |

0 von 15 Funktionen getestet.
