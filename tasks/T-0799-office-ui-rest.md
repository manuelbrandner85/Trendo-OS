# T-0799: Office- und Oberflächen-Restpunkte (Ziel 0.9.121)

**Ziel:** Restliste: DOCX mit Tabelle am Ende (T-0788), goldene Knöpfe auf „Pflegen“ (T-0764), Werkzeugleiste des App-Baukastens bei 1600 px (T-0765), Wächter-Kleinfunde (T-0796), Sprünge im Graphen und zusammengefasster Definitionsbereich (T-0798).
**Branch:** claude/T-0799-office-ui-rest (Basis main 520f217fd, 0.9.120)
**Freigabe:** Nutzer am 30.11.2026 („Ja weiter“)
**Fertig, wenn:**
- [x] Jeder DOCX-Schreiber in src/ endet nach einer Schluss-Tabelle mit einem Absatz; LibreOffice-Kopie liest beide Fälle
- [x] Eine goldene Hauptaktion auf „Pflegen“ und den Systemseiten aus T-0763/T-0764
- [x] Baukasten-Leiste bei 1600 px einzeilig, Rest im Überlauf „Mehr“
- [x] Wächter-Muster geschärft, `Nur_lokal` grün
- [x] Sprünge/log-Pole im Graphen getrennt, Definitionsbereich exakt zusammengefasst
- [x] Rot-Grün je Punkt
**Nicht tun:** requirements.yaml, Version, TrendoOS; TrendoWerkzeuge nur lesen/kopieren; kein Claude-Echtlauf; kein Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0799-office-ui-rest.bericht.md`.
