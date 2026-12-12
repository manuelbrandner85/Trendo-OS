# Vorbild-Analyse Code mit KI: Claude Code, GitHub Copilot, Cursor (Clean-Room)

- Programme: „Code mit KI“
- Vorbilder: Claude Code (Agent arbeitet im Projektordner, Prüfpunkte vor jedem Auftrag mit Zurückspulen, Rechte je Werkzeug), GitHub Copilot und Cursor (Vervollständigen beim Tippen, Änderungen als Unterschied annehmen oder ablehnen, Fragen an das ganze Projekt)
- Werkzeug: Funktionsumfang aus öffentlicher Doku und Produktseiten; kein fremder Code, keine fremden Texte. Quellen: https://code.claude.com/docs/en/checkpointing, https://code.claude.com/docs/en/agent-sdk/file-checkpointing (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-CODEAI-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Projektordner öffnen, Projektart und Testbefehl erkennen (.NET, npm, Python, Cargo, Go)
- ✓ Dateibaum, Datei ansehen, bearbeiten und speichern (Zeilenenden bleiben); Umbenennen, neue Datei, Ziehen aus dem Explorer
- ✓ Auftrag an die KI → Plan → Unterschied je Datei → Ja oder Nein je Datei; ein Rückgängig-Schritt für alles
- ✓ Nach der Änderung Tests (erst nach Freigabe); bei roten Tests „zurücknehmen?“
- ✓ Claude ändert direkt im Projektordner mit Sicherung vorher; Zurücknehmen je Datei oder alles
- ✓ Projektgrenzen, Not-Stopp, keine Ausführung ohne Ja; Kinderkonten starten keine Tests
- ✓ Schnappschuss mit Prüfsummen und Zeilen-Diff; Export als .patch und Bericht
- ◐ Datei erklären und Test schreiben lassen mit Claude (Auftrag geht raus, nur der Fall ohne Anmeldung ist getestet)
- ✗ Vervollständigen beim Tippen
- ✗ Fragen an das ganze Projekt (Suche über alle Dateien als Grundlage)
- ✗ Rote Tests selbst nachbessern lassen (Schleife Fehler → Änderung → Test) und Zurückspulen auf einen beliebigen früheren Auftrag

## Bedienkonzept
Links Dateibaum, Mitte Editor mit der offenen Datei, darüber die Auftragszeile „Mit KI ändern“. Vorschläge erscheinen als Unterschied mit Ja/Nein je Datei, danach die Testzeile mit grün/rot. Menüband: Projekt, KI, Prüfen. Rechts Projektart, Testbefehl, Zeitlimit und Schnappschuss.

## Nächste Schritte
1. Test für „Erklären“ und „Test schreiben“ mit ersetztem, angemeldetem Claude
2. Nachbessern bei roten Tests als begrenzte Schleife (höchstens drei Runden, jede mit Ja)
3. Fragen an das Projekt mit lokaler Volltextsuche; Verlauf der Aufträge mit Zurückspulen
