# KI-Agenten bauen – Umsetzungsstand

Studio: KI-Agenten bauen (STUDIO-AGENTS-01) · Bereich: KI & Automatik · Seite: `agenten-bauen-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| AG-01 | Helfer beschreiben mit Prüfung von Kurzname, Pflichtfeldern und Schlüsseln im Text | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| AG-02 | Werkzeuge aus fester Liste, „Befehle“ nur mit Warnung | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| AG-03 | Lauf in Trendo mit Protokoll live und Ergebnisdatei | Implementiert | `AgentRunTests, AgentRun_Ui` |
| AG-04 | Nur erlaubte Werkzeuge, kein Ausbruch aus dem Projektordner | Implementiert | `AgentRunTests` |
| AG-05 | Wirkung nach außen nur mit Zustimmung; E-Mail nur Entwurf, Web nur Lesemodus | Implementiert | `AgentRunTests, AgentRun_Ui` |
| AG-06 | Stopp-Knopf und Schrittgrenze | Implementiert | `AgentRunTests, AgentRun_Ui` |
| AG-07 | Auslöser per Zeitplan oder neuer Datei (Baustein „Agent ausführen“) | Implementiert | `AgentRun_Ui, AgentRunTests` |
| AG-08 | Team aus Rollen mit Prüfer; Fortsetzen nach Abbruch | Implementiert | `AgentRunTests, AgentTeamT0741Tests, AgentRun_Ui` |
| AG-09 | Export und Einlesen als Claude-Code-Subagent; fremde Werkzeuge gemeldet | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| AG-10 | Speichern in .claude/agents erst nach Ordnerwahl, nie überschreiben; als Rolle ins KI-Team | Implementiert | `KreativKits3Tests, KreativStudios3_Ui` |
| AG-11 | Mit Claude ausprobieren | In Arbeit | `KreativStudios3_Ui` |
| AG-12 | Wissen als Grundlage anhängen | Geplant | `–` |
| AG-13 | Testsätze mit erwarteten Antworten und Auswertung | Geplant | `–` |
| AG-14 | Fremde Dienste als Werkzeuge (MCP-Connectoren) mit Freigabe | Geplant | `–` |

0 von 14 Funktionen getestet.
