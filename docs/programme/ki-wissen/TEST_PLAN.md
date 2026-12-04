# Wissen für die KI – Testplan

Studio: Wissen merken (CORE-10) · Bereich: Wissen & Lernen · Seite: `ki-wissen` · Stand: 0.9.132 (Stand fe56875)

12 Tests sprechen dieses Programm an.

- CORE-10 UI: Merken, Suchen, Löschen und Korrektur aus dem Gespräch
- CORE-10: Korrektur wird Wissen und fließt in die nächste KI-Antwort
- CORE-10: Ordner einlesen nur Textdateien, keine Doppelten
- CORE-10: Suche findet Wissen trotz Umlauten und Mehrzahl, bleibt nach Neustart erhalten
- Dokumente einlesen: ohne Einrichtung Einrichten-Knopf; 2 Dokumente → 2 Wissensseiten mit Titel und Quelle; zweites Mal übersprungen; kaputte Datei gemeldet
- Notiz-Wiki: Seite mit Verweis anlegen, Verweis auf fehlende Seite legt sie an, Rückverweis führt zurück, Bearbeiten, Papierkorb und Wiederherstellen, Frag dein Wissen mit Quellen
- T-0201: Datei aufs Feld oder aufs Studio ziehen füllt das passende Feld
- T-0711 Wissen: Seiten-Editor – Rückgängig, Notsicherung, Karte öffnet den Editor mit dem Entwurf
- T-0725 Wissen merken: „Als Markdown sichern …“ schreibt je Seite eine .md, „Einlesen“ in einem frischen Trendo holt alle Seiten mit Verweisen zurück
- T-0813 E2E Wissen: Seite in den Papierkorb – Nein: Wissensdateien byte-gleich; Ja: Seite weg; Karte nennt den Titel
- W3: Wissensnetz – Seiten als Punkte, [[Verweise]] als Linien (ungerichtet, ohne Doppelte, fehlende Ziele nicht), Klick öffnet die Seite; leer mit Leerzustand
- Wochenrückblick UI: Knopf öffnet den Rückblick mit Kacheln und Lerntagen, KI-Zusammenfassung (ersetzt) erscheint, „Als Seite speichern“ legt die Seite an
