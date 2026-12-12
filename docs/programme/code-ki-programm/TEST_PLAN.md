# Code mit KI – Testplan

Studio: Code mit KI (STUDIO-CODEAI-01) · Bereich: KI & Automatik · Seite: `code-ki-programm` · Stand: 0.9.142 (Stand 51ca3f0)

31 Tests sprechen dieses Programm an.

- Code mit KI: Ordner öffnen, Datei bearbeiten und speichern, Schnappschuss und Zeilen-Diff, Tests erst nach zweitem Klick, Exporte
- T-0688 Code mit KI: ohne Claude-Anmeldung klare Meldung, keine Datei geändert, keine Sicherung offen
- T-0688 Code mit KI: „Mit Claude ändern“ – Claude (ersetzt) läuft im Projektordner und ändert Dateien, Diff je Datei, eine Datei zurücknehmen, Rest übernehmen
- T-0723 ECHT: lokale KI (Ollama, bestes Modell nach T-0703) ergänzt im Python-Beispielprojekt eine Funktion mit Test → Diff → Ja → echtes unittest → Rückgängig (nur mit TRENDO_CODEKI_ECHT)
- T-0723: Auftrag → Plan → Diff je Datei → Ja → ein Rückgängig-Schritt → echtes Python rot → „zurücknehmen?“ → alter Stand, Wiederholen (KI ersetzt)
- T-0723: Nein zu einer Datei – nur Angenommenes wird geschrieben, Tests grün; Rückgängig der Hülle stellt alles her (KI ersetzt, Python echt)
- T-0723: Projektgrenzen, Not-Stopp und keine Freigabe – nichts außerhalb des Projekts, KI nicht gefragt, kein Testlauf ohne Ja (KI ersetzt)
- T-0728 C2: „Los“ in der Auftragszeile von „Code mit KI“ geht über „Mit KI ändern“ – Plan mit Dateiblöcken, Vorschau als Unterschied, nichts geändert vor dem Ja (KI ersetzt)
- T-0764 M1: Kind – „Code mit KI“ mit eingetipptem Autostart-Ordner legt keine start.bat an; Erwachsene wie bisher
- T-0764 M2: Kind – „Viele Dateien umbenennen“: spiel → spiel.cmd nicht (auch nicht in der Vorschau), nichts außerhalb der Freigabe; Muster ohne neue Endung geht; Erwachsene wie bisher
- T-0775 ECHT Code mit KI: „Mit Claude ändern“ ändert im Projektordner eine Python-Datei, Diff, „Zurücknehmen“ stellt sie her (nur mit TRENDO_ECHT_CLAUDE)
- T-0805 P2: Code mit KI – Exit 0 mit unvollständiger Ausgabe zeigt den echten Grund, nie „✕ Exit 0“
- T-0806 Gegenprüfung M1: Claude über die Brücke – Löschen und Umbenennen im Dateibaum (Code mit KI und Code-Editor) fragen in Windows-, Mac- und GNOME-Stil immer nach; ohne Ja bleibt die Datei; die Meldung nennt das Ergebnis
- T-0806 N2: Code mit KI – derselbe Dateibaum-Rechtsklick: Umbenennen der offenen Datei, Neue Datei; Claude erreicht die Einträge und legt per Plan eine Datei an
- T-0809 Punkt 2: Dateien aus dem Explorer in den Baum ziehen = in den Zielordner kopieren (Original bleibt), gleiche Kollisionsregel; Code mit KI genauso
- T-0809 Punkt 4: Claude über die Brücke – „Verschieben nach …“ als benannter Weg; Bestätigen, Rückgängig, Wiederholen und Ersetzen nur mit Zustimmung, ohne Ja bleibt alles
- T-0810 K1 H4: Ziehen vom Code-Editor in den Baum von „Code mit KI“ – der Quell-Baum meldet nicht „ein anderes Programm hat verschoben“
- T-0810 K1 M1: Zustimmung nennt die tatsächliche Menge – Löschen von 2 markierten, „Ersetzen“ mit „Für alle übernehmen“ nennt alle gleichnamigen
- T-0810 K2 H7: Claude – „Alle markieren“, dann „Löschen“ (mit Zustimmung) wirkt in beiden Bäumen; vorher nichts gesperrt
- T-0810 K2 M1-Rest: Zustimmung zu „Ja, endgültig löschen“ nennt alle 3 Einträge und „endgültig … nicht rückgängig“; ohne Ja bleibt alles
- T-0810 K3 H: Code mit KI – Rettung entsteht unter freiem Namen (belegter Name übersprungen), nichts überschrieben
- T-0810 Punkt 4: Claude markiert mehrere über „Mehrere markieren …“ (ohne Zustimmung, ändert nichts), Löschen aller und Abbrechen eines laufenden Kopierens nur mit Zustimmung
- T-0811 K1 H6: Strg+Leertaste in einem Baum verschluckt nicht die Leertaste im anderen Baum
- T-0811 Punkt 1: Rahmen im leeren Bereich aufziehen markiert alle berührten Einträge (Dunkel-Gold, halbtransparent); mit Strg dazu/umschalten; öffnet nichts
- T-0811 Punkt 2: Pfeil rechts/links klappt auf/zu bzw. springt zum ersten Eintrag/Eltern-Ordner, Eingabe öffnet bzw. klappt; Fokus bleibt nach dem Neuzeichnen
- T-0811 Punkt 3: Claude markiert einen Bereich („src/hilfe.py bis b.txt“) ohne Zustimmung – Löschen danach weiter nur mit Zustimmung
- T-0812 Punkt 1: Rahmen rechts neben dem Namen aufziehen – ohne Strg ersetzt er, mit Strg schaltet er um (auch bei Einzelauswahl); öffnet nichts, startet kein Ziehen; auch in Code mit KI
- T-0812 Punkt 3: „Bereich markieren …“ über mehr als 800 Einträge – Claude bekommt über die Brücke die Grenze („nur die ersten 800 von …“), nichts still gekürzt; Hinweis unter dem Baum, „Alle markieren“ nennt die Grenze
- T-0812 Punkt 4 H-a: Wechselt Claude in ein anderes Dokument, landet der gemerkte Fokus nicht im gleichnamigen Feld des neuen Dokuments – Tippen ändert es nicht; bei demselben Dokument kommt er zurück
- T-0814 E2E Code mit KI: Änderungen von Claude zurücknehmen (eine Datei, dann alle) – Nein: Projektordner byte-gleich; Ja: genau die genannten Dateien wie vor Claude; Karte nennt Ordner und Dateien
- T-0815 E2E Dateibaum (Code mit KI): „Beide behalten“ und „Ja, endgültig löschen“ beim Rückgängig – Karte nennt Eintrag, Ordner und neuen Namen bzw. die Datei; Nein: Projekt byte-gleich; Ja: genau das
