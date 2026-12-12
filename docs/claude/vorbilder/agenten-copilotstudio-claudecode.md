# Vorbild-Analyse KI-Agenten bauen: Microsoft Copilot Studio, Claude-Code-Subagenten (Clean-Room)

- Programme: „KI-Agenten bauen“
- Vorbilder: Microsoft Copilot Studio (Anweisungen, Wissen, Werkzeuge, Auslöser, Testbereich, Testsätze mit vielen Fällen), Claude-Code-Subagenten (Agent als Markdown-Datei mit Werkzeugliste im Projekt)
- Werkzeug: Funktionsumfang aus öffentlicher Doku (Microsoft Learn) und dem offenen Dateiformat der Subagenten; kein fremder Code, keine fremden Texte. Quellen: https://learn.microsoft.com/en-us/microsoft-copilot-studio/overview, https://learn.microsoft.com/microsoft-copilot-studio/authoring-test-bot, https://learn.microsoft.com/microsoft-copilot-studio/advanced-plugin-actions (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-AGENTS-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Helfer beschreiben (Kurzname, Aufgabe, Anweisungen, Beispiele, Grenzen) mit Prüfung, auch auf Schlüssel im Text
- ✓ Werkzeuge nur aus einer festen Liste; „Befehle“ nur mit Warnung
- ✓ Lauf in Trendo: Plan → Werkzeug → Ergebnis, Protokoll live, Ergebnis als Datei im Projekt
- ✓ Rechte: nur erlaubte Werkzeuge, kein Ausbruch aus dem Projektordner; Wirkung nach außen nur mit Zustimmung, E-Mail nur als Entwurf
- ✓ Stopp-Knopf und Schrittgrenze
- ✓ Auslöser per Zeitplan oder neuer Datei über „Abläufe“ (Baustein „Agent ausführen“, mit Freigabe)
- ✓ Mehrere Rollen als Team mit Prüfer, Fortsetzen nach Abbruch
- ✓ Export und Einlesen als Claude-Code-Subagent; fremde Werkzeuge gemeldet; fremde Datei erst lesen; als Rolle ins KI-Team
- ◐ Mit Claude ausprobieren (nur die Warnung bei fremden Dateien ist getestet)
- ✗ Wissen als Grundlage anhängen (Ordner, „Wissen merken“)
- ✗ Testsätze mit erwarteten Antworten und Auswertung
- ✗ Fremde Dienste als Werkzeuge (z. B. MCP-Connectoren) mit eigener Freigabe

## Bedienkonzept
Links das Formular des Helfers mit Werkzeug-Häkchen, darunter „In Trendo ausführen“ mit Ziel, Trendo-Werkzeugen, Modell und Grenzen. Rechts Protokoll des Laufs und Liste der gespeicherten Agenten. Menüband: Lauf, Helfer, Übernehmen. Eine goldene Hauptaktion „Agent starten“.

## Nächste Schritte
1. Test für „Mit Claude ausprobieren“ mit ersetztem, angemeldetem Claude
2. Wissensquellen je Agent (nur lesen, im Protokoll sichtbar)
3. Testsätze: Eingabe + erwartete Antwort, Lauf über alle Fälle mit Ergebnisliste
