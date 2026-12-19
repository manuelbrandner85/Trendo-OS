# KI-Agenten bauen – Funktionsmatrix

Studio: KI-Agenten bauen (STUDIO-AGENTS-01) · Bereich: KI & Automatik · Seite: `agenten-bauen-programm` · Stand: 0.9.154 (Stand 8272234)

Quelle: `docs/spec/kataloge/STUDIO-AGENTS-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| AG-01 | Helfer beschreiben mit Prüfung von Kurzname, Pflichtfeldern und Schlüsseln im Text | Vorhanden | umgesetzt |
| AG-02 | Werkzeuge aus fester Liste, „Befehle“ nur mit Warnung | Vorhanden | umgesetzt |
| AG-03 | Lauf in Trendo mit Protokoll live und Ergebnisdatei | Vorhanden | umgesetzt |
| AG-04 | Nur erlaubte Werkzeuge, kein Ausbruch aus dem Projektordner | Vorhanden | umgesetzt |
| AG-05 | Wirkung nach außen nur mit Zustimmung; E-Mail nur Entwurf, Web nur Lesemodus | Vorhanden | umgesetzt |
| AG-06 | Stopp-Knopf und Schrittgrenze | Vorhanden | umgesetzt |
| AG-07 | Auslöser per Zeitplan oder neuer Datei (Baustein „Agent ausführen“) | Vorhanden | umgesetzt |
| AG-08 | Team aus Rollen mit Prüfer; Fortsetzen nach Abbruch | Vorhanden | umgesetzt |
| AG-09 | Export und Einlesen als Claude-Code-Subagent; fremde Werkzeuge gemeldet | Vorhanden | umgesetzt |
| AG-10 | Speichern in .claude/agents erst nach Ordnerwahl, nie überschreiben; als Rolle ins KI-Team | Vorhanden | umgesetzt |
| AG-11 | Mit Claude ausprobieren | Teilweise vorhanden | teilweise |
| AG-12 | Wissen als Grundlage anhängen | Noch zu entwickeln | offen |
| AG-13 | Testsätze mit erwarteten Antworten und Auswertung | Noch zu entwickeln | offen |
| AG-14 | Fremde Dienste als Werkzeuge (MCP-Connectoren) mit Freigabe | Noch zu entwickeln | offen |

## Werkzeuge der Oberfläche
- Agent starten (Lauf)
- Stopp (Lauf)
- Prüfen (Helfer)
- Kurzname vorschlagen (Helfer)
- Agent-Datei öffnen … (Helfer)
- In Projektordner speichern … (Übernehmen)
- Als Rolle ins KI-Team (Übernehmen)
- Mit Claude ausprobieren (Übernehmen)
- Claude-Code-Agent (.md) (Exportieren)
- Trendo-Rolle (.json) (Exportieren)
