# Heimautomation – Umsetzungsstand

Studio: Heimautomation (STUDIO-SMARTHOME-01) · Bereich: Technik & Fachgebiete · Seite: `heimautomation-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| HA-01 | Räume und Geräte (Licht, Steckdose, Rollladen, Heizung, Sensoren) anlegen, ordnen, umbenennen | Implementiert | `T0823aHaus_Ui` |
| HA-02 | Abläufe mit Wenn, Und, Dann; Wiederholmodus | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HA-03 | Auslöser: Uhrzeit, Sonne mit Abstand, Zustand „seit“, Grenzwert | Implementiert | `T0823a_Haus` |
| HA-04 | Bedingungen: Wochentag, Zeitfenster über Mitternacht, Zustand | Implementiert | `T0823a_Haus` |
| HA-05 | Probelauf eines gedachten Tages mit Zeitachse und Verlauf, schaltet nichts | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HA-06 | Endlosschleife zwischen Abläufen wird abgebrochen und gemeldet | Implementiert | `T0823a_Haus` |
| HA-07 | YAML für Home Assistant schreiben und zurücklesen | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HA-08 | Fremde YAML lesen; Unbekanntes lässt den ganzen Ablauf aus, mit Grund | Implementiert | `T0823a_Haus` |
| HA-09 | Geräte über Home Assistant (REST) oder MQTT lesen | Implementiert | `T0823aHaus_Ui` |
| HA-10 | Gerät schalten nur nach Vorschau und Ja der Person | Implementiert | `T0823aHaus_Ui` |
| HA-11 | Zugangsschlüssel nur im Arbeitsspeicher, nie gespeichert; gilt nicht für eine andere Adresse; keine Weiterleitung | Implementiert | `T0823aHaus_Ui` |
| HA-12 | KI legt einen ausgeschalteten Ablauf an (Vorschau, Ja, Rückgängig); Türschloss abgelehnt | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HA-13 | Dauerbetrieb der Abläufe in Trendo, Szenen, Vorlagen (Blueprints) | Geplant | `–` |

0 von 13 Funktionen getestet.
