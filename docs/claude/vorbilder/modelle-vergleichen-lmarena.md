# Vorbild-Analyse KI-Modelle vergleichen: LMArena (früher Chatbot Arena), Vergleichsansichten lokaler KI-Programme (Clean-Room)

- Programme: „KI-Modelle vergleichen“
- Vorbilder: LMArena (anonymer Paarvergleich mit Abstimmung, Rangliste nach Elo-Art, Modus „Side-by-Side“ mit selbst gewählten Modellen, Direkt-Chat), Vergleichsansichten in Programmen für lokale Sprachmodelle
- Werkzeug: Funktionsumfang aus der öffentlichen Beschreibung des Dienstes und Fachartikeln; kein fremder Code, keine fremden Daten. Quellen: https://news.lmarena.ai/about, https://arena.ai/blog/hello-from-lmarena (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-MODELS-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Eingerichtete KI-Quellen finden (lokal und Claude) und mehrere Modelle für den Vergleich anhaken; eine fehlende Quelle bricht nichts ab
- ✓ Blindtest: Antworten gemischt als A, B, C (fester Startwert), bewerten mit 1–5 Sternen, erst danach aufdecken
- ✓ Dauer und Tempo (Wörter je Sekunde) je Antwort; Ergebnistabelle mit Schnitt und Siegen über alle Fragen
- ✓ Fragenreihe aus CSV oder TXT an alle Modelle, Fehler je Frage sichtbar, Abbrechen und Fortsetzen
- ✓ Berichte als Markdown und CSV (Formeln entschärft)
- ◐ Gemeinsame Anweisung an alle Modelle (Feld vorhanden, ohne eigenen Test)
- ✗ Rangliste nach Elo-Art aus vielen Paarvergleichen
- ✗ Gesprächsverlauf über mehrere Runden nebeneinander (Side-by-Side-Chat)
- ✗ Einstellungen je Modell (Temperatur, Antwortlänge) und Vergleich mit einer Musterantwort
- ✗ Bilder als Teil der Frage (Vergleich bildverstehender Modelle)

## Bedienkonzept
Oben Quellenwahl mit „Quellen suchen“, darunter Frage und „Frage stellen“, dann die Antworten nebeneinander als verdeckte Karten mit Sternen und „Aufdecken“, unten die wachsende Ergebnistabelle. Menüband: Vergleich, Fragenreihe, KI-Quellen. Rechts die gemeinsame Anweisung und der Startwert fürs Mischen.

## Nächste Schritte
1. Test für die gemeinsame Anweisung; Musterantwort je Frage der Fragenreihe mit Treffer-Anzeige
2. Paarvergleich-Modus mit Rangliste (Elo-Art) über alle bisherigen Runden
3. Mehrrunden-Gespräch nebeneinander; Temperatur und Länge je Modell
