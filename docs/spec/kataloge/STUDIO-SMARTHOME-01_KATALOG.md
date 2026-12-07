# STUDIO-SMARTHOME-01 – Heimautomation: Funktionskatalog

Funktionen nach den Vorbildern (Home Assistant, openHAB, Node-RED – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/heimautomation-home-assistant.md`), Stand 07.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823a_Haus = Kern, T0823aHaus_Ui = Oberfläche mit Test-Ersatz oder Testserver auf 127.0.0.1).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| HA-01 | Räume und Geräte (Licht, Steckdose, Rollladen, Heizung, Sensoren) anlegen, ordnen, umbenennen | Home Assistant | Feld und Kachel stimmen | umgesetzt | T0823aHaus_Ui |
| HA-02 | Abläufe mit Wenn, Und, Dann; Wiederholmodus | Home Assistant | Klickweg | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HA-03 | Auslöser: Uhrzeit, Sonne mit Abstand, Zustand „seit“, Grenzwert | Home Assistant | Probelauf | umgesetzt | T0823a_Haus |
| HA-04 | Bedingungen: Wochentag, Zeitfenster über Mitternacht, Zustand | Home Assistant, openHAB | Probelauf | umgesetzt | T0823a_Haus |
| HA-05 | Probelauf eines gedachten Tages mit Zeitachse und Verlauf, schaltet nichts | Home Assistant (Spurenansicht) | Schaltzeiten von Hand geprüft | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HA-06 | Endlosschleife zwischen Abläufen wird abgebrochen und gemeldet | – | Zwei Abläufe, die sich gegenseitig starten | umgesetzt | T0823a_Haus |
| HA-07 | YAML für Home Assistant schreiben und zurücklesen | Home Assistant | Hin und zurück gleicher Probelauf | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HA-08 | Fremde YAML lesen; Unbekanntes lässt den ganzen Ablauf aus, mit Grund | Home Assistant | Vorlagen, !secret, unbekannte Schlüssel | umgesetzt | T0823a_Haus |
| HA-09 | Geräte über Home Assistant (REST) oder MQTT lesen | Home Assistant | Testserver auf 127.0.0.1 | umgesetzt | T0823aHaus_Ui |
| HA-10 | Gerät schalten nur nach Vorschau und Ja der Person | – | Claude, KI und Kinderprofil abgelehnt | umgesetzt | T0823aHaus_Ui |
| HA-11 | Zugangsschlüssel nur im Arbeitsspeicher, nie gespeichert; gilt nicht für eine andere Adresse; keine Weiterleitung | – | Dokument, Export und Protokoll ohne Schlüssel | umgesetzt | T0823aHaus_Ui |
| HA-12 | KI legt einen ausgeschalteten Ablauf an (Vorschau, Ja, Rückgängig); Türschloss abgelehnt | – | KiCheck, Echtlauf | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HA-13 | Dauerbetrieb der Abläufe in Trendo, Szenen, Vorlagen (Blueprints) | Home Assistant | – | fehlt (bewusst) | – |
