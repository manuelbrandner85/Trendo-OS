# T-0825c ECHT: lokale KI in „Dokumentation schreiben“

Datum: 2026-12-08 15:52 · Ollama 127.0.0.1:11434 · Modell: qwen3:14b

- Auftrag: Leg bitte eine Seite an, wie man alle Notizen in der App sichert
- Nach 50 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt die Seite dazu.
- KI-Antwort (roh): `{"steps":[{"action":"seite.anlegen","args":{"titel":"Sicherung aller Notizen","text":"So sichern Sie alle Notizen in der App als Textdatei. Wählen Sie den Export-Ordner in den Einstellungen.","abschnitte":"Vorbereitung;Exportieren als Textdatei;Überprüfung"}],"frage":"Sollen weitere Schritte zur Sicherung hinzugefügt werden?"}`
- Nach „Ja, behalten“: fertig. Neue Seite: Sicherung aller Notizen

```
# Sicherung aller Notizen

So sichern Sie alle Notizen in der App als Textdatei. Wählen Sie den Export-Ordner in den Einstellungen.

## Vorbereitung

## Exportieren als Textdatei

## Überprüfung

```
- Rückgängig, Dokument wie vorher: True
- Ergebnis: bestanden
