# Heimautomation – Funktionsmatrix

Studio: Heimautomation (STUDIO-SMARTHOME-01) · Bereich: Technik & Fachgebiete · Seite: `heimautomation-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Quelle: `docs/spec/kataloge/STUDIO-SMARTHOME-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| HA-01 | Räume und Geräte (Licht, Steckdose, Rollladen, Heizung, Sensoren) anlegen, ordnen, umbenennen | Vorhanden | umgesetzt |
| HA-02 | Abläufe mit Wenn, Und, Dann; Wiederholmodus | Vorhanden | umgesetzt |
| HA-03 | Auslöser: Uhrzeit, Sonne mit Abstand, Zustand „seit“, Grenzwert | Vorhanden | umgesetzt |
| HA-04 | Bedingungen: Wochentag, Zeitfenster über Mitternacht, Zustand | Vorhanden | umgesetzt |
| HA-05 | Probelauf eines gedachten Tages mit Zeitachse und Verlauf, schaltet nichts | Vorhanden | umgesetzt |
| HA-06 | Endlosschleife zwischen Abläufen wird abgebrochen und gemeldet | Vorhanden | umgesetzt |
| HA-07 | YAML für Home Assistant schreiben und zurücklesen | Vorhanden | umgesetzt |
| HA-08 | Fremde YAML lesen; Unbekanntes lässt den ganzen Ablauf aus, mit Grund | Vorhanden | umgesetzt |
| HA-09 | Geräte über Home Assistant (REST) oder MQTT lesen | Vorhanden | umgesetzt |
| HA-10 | Gerät schalten nur nach Vorschau und Ja der Person | Vorhanden | umgesetzt |
| HA-11 | Zugangsschlüssel nur im Arbeitsspeicher, nie gespeichert; gilt nicht für eine andere Adresse; keine Weiterleitung | Vorhanden | umgesetzt |
| HA-12 | KI legt einen ausgeschalteten Ablauf an (Vorschau, Ja, Rückgängig); Türschloss abgelehnt | Vorhanden | umgesetzt |
| HA-13 | Dauerbetrieb der Abläufe in Trendo, Szenen, Vorlagen (Blueprints) | Noch zu entwickeln | fehlt (bewusst) |

## Werkzeuge der Oberfläche
- Gerät hinzufügen (Haus)
- Raum hinzufügen (Haus)
- Geräte lesen (Haus)
- Ablauf hinzufügen (Ablauf)
- Probelauf (Ablauf)
- Abläufe einlesen … (Ablauf)
- Räume (Ansicht)
- Abläufe (Ansicht)
- Probelauf (Ansicht)
- Verbindung (Ansicht)
- Abläufe für Home Assistant (YAML) (Exportieren)
- Geräteliste (CSV) (Exportieren)
