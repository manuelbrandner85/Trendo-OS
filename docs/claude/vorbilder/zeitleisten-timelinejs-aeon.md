# Vorbild-Analyse Zeitleisten: TimelineJS und Aeon Timeline (Clean-Room)

- Programme: „Zeitleisten“
- Vorbilder: TimelineJS (Knight Lab, frei – nur Vorbild: Zeitleiste aus einer Tabelle mit Gruppen, Bildern und Daten vor Christus), Aeon Timeline (kostenpflichtig: Ereignisse in Spuren, Beziehungen zu Personen und Handlungssträngen, mehrere Ansichten)
- Werkzeug: Funktionsumfang nur aus öffentlicher Doku und Anleitungen; kein fremder Code, keine fremden Vorlagen, Grafiken oder Texte. Das Tabellenformat von TimelineJS wird nur gelesen. Quellen: https://timeline.knightlab.com/docs/, https://aeontimeline.com/guides/the-different-views, https://www.aeontimeline.com/guides/story/track-story-arcs-or-plotlines (abgerufen 12.12.2026). Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Ereignisse und Zeiträume auf einer Achse, auch vor Christus (ohne Jahr 0) und mit ungefähren Daten (Jahrzehnt, Jahrhundert, Jahrtausend)
- ✓ Mehrere Spuren mit eigener Farbe; Beschriftungen überlappen nicht
- ✓ Mit der Maus in der Zeit verschieben, zoomen, Ansicht verschieben, Rechtsklick-Menü, Entf, Rückgängig
- ✓ Bild an ein Ereignis (verkleinert, eingebettet)
- ✓ Tabelle und JSON im Format von TimelineJS einlesen; eigene CSV und JSON hin und zurück; Zeilen aus Text einfügen
- ✓ Ausgabe als SVG, PNG und PDF mit echtem Text
- ✓ KI fügt Ereignisse aus einem Text als Vorschlag ein (ein Rückgängig-Schritt), unlesbare Daten abgelehnt
- ✗ Interaktive Webseite zum Durchblättern (wie TimelineJS)
- ✗ Personen und Handlungsstränge mit Beziehungen zu Ereignissen, Alter einer Person zum Ereignis
- ✗ Weitere Ansichten (Tabelle, Liste) und Filter/Suche über Spuren und Schlagwörter

## Bedienkonzept
Die Zeitachse ist die Arbeitsfläche, Spuren liegen als Bahnen übereinander; oben die Eingabe für Datum und Titel des gewählten Eintrags. Menüband „Einfügen“, „Bearbeiten“, „Ansicht“ (Zoom, Alles zeigen, früher/später). „Ereignis“ ist die einzige Hauptaktion.

## Nächste Schritte
1. Ausgabe als eigenständige, durchblätterbare HTML-Seite
2. Tabellenansicht mit Filter und Suche
3. Personen/Stränge mit Beziehungen und Altersangabe (Brücke zum „Stammbaum“)
