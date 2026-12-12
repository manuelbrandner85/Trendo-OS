# STUDIO-CODEAI-01 – Code mit KI: Funktionskatalog

Funktionen nach den Vorbildern (Claude Code, GitHub Copilot, Cursor – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/code-ki-claudecode-copilot.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| CA-01 | Projektordner öffnen, Projektart und Testbefehl je Art erkennen | Claude Code | umgesetzt | dotnet, npm, Python, Cargo, Go; ungültiger Ordner | KreativKits4Tests, KreativStudios4_Ui |
| CA-02 | Datei ansehen, bearbeiten, speichern; fremde Datei außerhalb abgelehnt | Cursor | umgesetzt | Speichern mit Zeilenenden; Datei außerhalb wirft | KreativStudios4_Ui |
| CA-03 | Dateibaum: Umbenennen, neue Datei, Ziehen aus dem Explorer (kopiert) | Cursor | umgesetzt | Rechtsklick-Menü, Ablegen | T0806Kontextmenue_Ui, T0809DateibaumZiehen_Ui |
| CA-04 | Auftrag → Plan → Unterschied je Datei → Ja/Nein je Datei, ein Rückgängig-Schritt | Copilot Edits, Cursor | umgesetzt | nur Angenommenes geschrieben; Rückgängig stellt alles her | CodeAiKi_Ui, T0728_Bedienung_Ui |
| CA-05 | Tests nach der Änderung, bei Rot „zurücknehmen?“ | Claude Code | umgesetzt | echtes Python rot → alter Stand | CodeAiKi_Ui |
| CA-06 | Claude ändert im Projektordner mit Sicherung; Zurücknehmen je Datei oder alles | Claude Code Checkpoints | umgesetzt | Diff je Datei; Nein lässt Ordner byte-gleich | T0688_SoftwareStudio_Ui, T0814ZustimmungRest_Ui |
| CA-07 | Projektgrenzen, Not-Stopp, kein Testlauf ohne Ja; Kinder starten keine Tests | Claude Code Rechte | umgesetzt | nichts außerhalb; Rolle zuerst | CodeAiKi_Ui, RechteKernFix5Ui |
| CA-08 | Tests erst nach zweitem Klick, mit Zeitlimit | – | umgesetzt | erster Klick nennt nur den Befehl | KreativStudios4_Ui |
| CA-09 | Schnappschuss mit Prüfsummen, Zeilen-Diff, Export .patch und Bericht | – | umgesetzt | LCS-Diff, Kopfzeilen, Bauordner draußen | KreativKits4Tests, KreativStudios4_Ui |
| CA-10 | Datei erklären und Test schreiben lassen mit Claude | Claude Code, Copilot Chat | teilweise | nur Hinweis ohne Anmeldung getestet | KreativStudios4_Ui |
| CA-11 | Vervollständigen beim Tippen | Copilot, Cursor Tab | offen | – | – |
| CA-12 | Fragen an das ganze Projekt | Cursor, Claude Code | offen | – | – |
| CA-13 | Rote Tests selbst nachbessern (begrenzte Schleife mit Freigabe) | Claude Code | offen | – | – |
| CA-14 | Zurückspulen auf einen beliebigen früheren Auftrag | Claude Code /rewind | offen | – | – |
