# STUDIO-AGENTS-01 – KI-Agenten bauen: Funktionskatalog

Funktionen nach den Vorbildern (Microsoft Copilot Studio, Claude-Code-Subagenten – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/agenten-copilotstudio-claudecode.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| AG-01 | Helfer beschreiben mit Prüfung von Kurzname, Pflichtfeldern und Schlüsseln im Text | Copilot Studio Anweisungen | umgesetzt | fehlende Felder und Geheimnisse gemeldet | KreativKits3Tests, KreativStudios3_Ui |
| AG-02 | Werkzeuge aus fester Liste, „Befehle“ nur mit Warnung | Copilot Studio Tools | umgesetzt | Warnung am Häkchen | KreativKits3Tests, KreativStudios3_Ui |
| AG-03 | Lauf in Trendo mit Protokoll live und Ergebnisdatei | Copilot Studio Orchestrierung | umgesetzt | echte Datei angelegt, gelesen, verbessert | AgentRunTests, AgentRun_Ui |
| AG-04 | Nur erlaubte Werkzeuge, kein Ausbruch aus dem Projektordner | – | umgesetzt | Schreibversuch ohne Recht abgewiesen | AgentRunTests |
| AG-05 | Wirkung nach außen nur mit Zustimmung; E-Mail nur Entwurf, Web nur Lesemodus | – | umgesetzt | Ablehnen blockiert, Zustimmen führt aus | AgentRunTests, AgentRun_Ui |
| AG-06 | Stopp-Knopf und Schrittgrenze | – | umgesetzt | Zustand „gestoppt“, Ergebnis bleibt | AgentRunTests, AgentRun_Ui |
| AG-07 | Auslöser per Zeitplan oder neuer Datei (Baustein „Agent ausführen“) | Copilot Studio Triggers | umgesetzt | Baustein gespeichert, braucht Freigabe | AgentRun_Ui, AgentRunTests |
| AG-08 | Team aus Rollen mit Prüfer; Fortsetzen nach Abbruch | Copilot Studio Multi-Agent | umgesetzt | Prüfer gibt höchstens zweimal zurück | AgentRunTests, AgentTeamT0741Tests, AgentRun_Ui |
| AG-09 | Export und Einlesen als Claude-Code-Subagent; fremde Werkzeuge gemeldet | Claude-Code-Subagenten | umgesetzt | Rundlauf gleich; NotebookEdit gemeldet | KreativKits3Tests, KreativStudios3_Ui |
| AG-10 | Speichern in .claude/agents erst nach Ordnerwahl, nie überschreiben; als Rolle ins KI-Team | – | umgesetzt | vorhandene Datei bleibt | KreativKits3Tests, KreativStudios3_Ui |
| AG-11 | Mit Claude ausprobieren | Copilot Studio Testbereich | teilweise | nur Warnung bei fremder Datei getestet | KreativStudios3_Ui |
| AG-12 | Wissen als Grundlage anhängen | Copilot Studio Knowledge | offen | – | – |
| AG-13 | Testsätze mit erwarteten Antworten und Auswertung | Copilot Studio Evaluation | offen | – | – |
| AG-14 | Fremde Dienste als Werkzeuge (MCP-Connectoren) mit Freigabe | Copilot Studio Connectors | offen | – | – |
