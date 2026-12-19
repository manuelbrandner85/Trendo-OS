# Tagesplaner – Testplan

Studio: Tagesplaner (STUDIO-DAYPLAN-01) · Bereich: KI & Automatik · Seite: `tagesplaner-programm` · Stand: 0.9.154 (Stand 8272234)

24 Tests sprechen dieses Programm an.

- T-0707 ECHT: lokale KI (Ollama, bestes Modell nach T-0703) ändert in drei Programmen das offene Dokument, Datei auf der Platte, Rückgängig (nur mit TRENDO_ASSIST_ECHT)
- T-0707: Drei Programme aus drei Fächern – Auftrag → KI-Plan → Vorschau → Ja → ein Rückgängig-Schritt im offenen Dokument → echte Datei → Rückgängig (KI ersetzt)
- T-0707: KI liefert nicht reparierbares JSON – die Kette fragt einmal nach und arbeitet mit der Korrektur weiter
- T-0707: KI-Befehl im Menüband („Weiterschreiben mit Claude“) ohne Claude – vorher still nichts, jetzt dieselbe Kette ins offene Dokument
- T-0707: Programme außerhalb der Hülle (Text, Tabelle, Geld …) – einheitlich „Noch nicht im Dokument möglich“, Liste aus dem Katalog
- T-0707: Rechte in der Kette – beim Not-Stopp ändert die KI nichts; Claude-Brücke prüft mit derselben Regel (Text bleibt Text)
- T-0719 Karten: GPX im Garmin-Aufbau auf die Karte ziehen – jede Spur/Route einzeln, ein Rückgängig-Schritt; alte Karten-Datei öffnen und bearbeiten; Assistenzweg schreibt einen Wegpunkt ins Dokument
- T-0719 Karten: leere Karte → erster Schritt → Route mit der Maus, Punkt ziehen, Punkt aus der Mitte einfügen, Rechtsklick löschen, Wegpunkt setzen/ziehen/umbenennen, Rückgängig je Schritt, GPX-Datei
- T-0719 Tagesplaner: alte Datei (Plan mit Termin-Kopien) öffnen – Zeitleiste zeigt alles, Termin ziehen hält Plan und Termin gleich; Assistenzweg schreibt einen Block, der in der Zeitleiste steht
- T-0719 Tagesplaner: leerer Tag → erster Block, im Block benennen, ziehen (verschieben), Kante ziehen (Dauer), Doppelklick neu, Rechtsklick Termin/länger, Pfeiltaste, Entf, Rückgängig je Schritt, Kalenderdatei mit Ical.Net geprüft
- T-0728 C3: Claude ändert über die Brücke in drei Zügen – am Ende des Laufs ist es EIN Rückgängig-Schritt „Claude-Auftrag“; Strg+Z nimmt alles zurück (Claude selbst ersetzt durch die Werkzeugaufrufe)
- T-0730 Tagesplaner: beim Umbenennen im Block verschieben Pfeil hoch/runter den Block nicht, Entf/F2 wirken nur im Textfeld, Enter übernimmt den Namen
- T-0730 Vektor: Strg+G und „Gruppieren“ mit nur einer Form werfen nicht, ändern nichts und geben einen Hinweis; zwei Formen werden gruppiert
- T-0830 (3) Tagesplaner: der Name im Block, in dem noch der Cursor steht, geht bei Strg+S, Autosichern und Strg+W nicht verloren
- T-0830c (2) Alle Programme der Hülle: drei Autosicherungen während einer Eingabe ergeben höchstens einen Rückgängig-Schritt, und Escape wirkt danach wie ohne Autosicherung
- T-0830c (2) Escape verwirft das Getippte auch nach einer oder mehreren Autosicherungen, im Dokument und in der Datei; es bleibt kein Rückgängig-Schritt zurück
- T-0830c (2) Fünf Autosicherungen während einer Eingabe sind ein Rückgängig-Schritt, ob mit Enter oder mit einem Klick daneben beendet; danach beginnt ein neuer
- T-0830c (2) Nach einer Autosicherung wieder den alten Wert getippt und verlassen: der alte Wert gilt
- T-0830c (3) Baukasten: wird ein anderer Baustein eingefügt, solange ein Text offen ist, schreibt das Feld weiter in seinen eigenen Baustein
- T-0830c (3) Folie: ein geleerter Bild-Platzhalter verschwindet erst beim Verlassen; weder Autosichern noch Weitertippen trifft das nächste Objekt
- T-0830c (3) Folie: wird die Reihenfolge der Objekte geändert, solange ein Textfeld offen ist (Claude, Handy), schreibt es weiter in sein eigenes Objekt; ist das Objekt weg, in keins
- T-0830c (3) Tabelle: kommt eine Zeile dazu oder wechselt das Blatt, solange die Zelle offen ist, landet der Text in der richtigen Zelle
- Tagesplaner: Beispieltag planen, Pause und Morgen-Liste, abhaken, Kalenderdatei, Termine und Aufgaben aus dem Kalender, auf morgen schieben
- V-01: der kurze Hinweis („Vorlage … geöffnet.“) steht in der Kopfzeile; lange Ergebnisse und Fehler bleiben eine Karte; „?“ zeigt die Hilfe; ab zwei Dokumenten erscheinen die Reiter
