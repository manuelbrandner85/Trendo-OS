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
- ✓ Gemeinsame Anweisung an alle Modelle
- ✓ Abstimmung je Frage (A besser, B besser, gleich gut, beide schlecht) und Rangliste nach Elo-Art
- ✓ Gesprächsverlauf über mehrere Runden nebeneinander (Side-by-Side-Chat)
- ◐ Einstellungen je Modell (Temperatur, Antwortlänge); der Vergleich mit einer Musterantwort fehlt
- ✓ Bilder als Teil der Frage (Vergleich bildverstehender Modelle)

## Bedienkonzept
Links Bereiche (Vergleichen, Rangliste, Fragenreihe, Einstellungen) und der Verlauf. In der Mitte das Gespräch: Frage, darunter die Antworten nebeneinander, die laufend eintreffen. Unten das Eingabefeld mit „Blind“/„Offen“, „Nachfrage“ und „Frage stellen“, darüber nach den Antworten die Abstimmung. Oben eine Zeile mit den gewählten Modellen.

## Nächste Schritte
1. Musterantwort je Frage der Fragenreihe mit Treffer-Anzeige
