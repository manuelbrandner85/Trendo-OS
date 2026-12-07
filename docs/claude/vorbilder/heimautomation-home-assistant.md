# Vorbild-Analyse Heimautomation: Home Assistant, openHAB, Node-RED (Clean-Room)

- Programme: „Heimautomation“
- Vorbilder (Stand 07.12.2026):

| Kandidat | Was ihn ausmacht | Beobachtet über | Quelle |
|---|---|---|---|
| Home Assistant | Editor mit Wenn/Und/Dann, YAML, viele Geräte, quelloffen | Dokumentation | home-assistant.io/docs/automation (editor, trigger, yaml), 07.12.2026 |
| openHAB | Regeln mit Auslösern und Bedingungen, eigene Regelsprache | Dokumentation | openhab.org/docs/configuration/rules-dsl, 07.12.2026 |
| Node-RED | Abläufe als Knoten und Linien | nur als Vergleich genannt, Seite nicht ausgewertet | nodered.org |

- Gewählt: Home Assistant als Bedienvorbild und für das YAML-Format.
- Bewusst anders: Trendo plant und prüft Abläufe, die dann in Home Assistant laufen. Der Probelauf zeigt vorher, was an einem Tag passieren würde. Kein Code und keine Texte übernommen.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Räume, Geräte, Abläufe mit Wenn/Und/Dann
- ✓ Probelauf mit Zeitachse, ohne zu schalten
- ✓ YAML hin und zurück, fremde YAML mit Begründung je Ablauf
- ✓ Lesen und Schalten über REST und MQTT, Schalten nur nach Ja
- ◐ Aktionen: Schalten und Warten, keine Szenen oder Benachrichtigungen
- ✗ Dauerbetrieb in Trendo – bewusst, das macht Home Assistant

## Bedienkonzept
Räume als Kacheln, Abläufe als Wenn/Und/Dann-Karten, Probelauf als Zeitachse. Goldene Hauptaktion „Probelauf“.

## Nächste Schritte
1. Lauf gegen ein echtes Home Assistant
2. Szenen und Benachrichtigungen
