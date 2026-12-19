# Code mit KI – Testergebnisse

Studio: Code mit KI (STUDIO-CODEAI-01) · Bereich: KI & Automatik · Seite: `code-ki-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 29 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Code mit KI: Ordner öffnen, Datei bearbeiten und speichern, Schnappschuss und Zeilen-Diff, Tests erst nach zweitem Klick, Exporte | ✓ bestanden |
| T-0688 Code mit KI: ohne Claude-Anmeldung klare Meldung, keine Datei geändert, keine Sicherung offen | ✓ bestanden |
| T-0688 Code mit KI: „Mit Claude ändern“ – Claude (ersetzt) läuft im Projektordner und ändert Dateien, Diff je Datei, eine Datei zurücknehmen, Rest übernehmen | ✓ bestanden |
| T-0723 ECHT: lokale KI (Ollama, bestes Modell nach T-0703) ergänzt im Python-Beispielprojekt eine Funktion mit Test → Diff → Ja → echtes unittest → Rückgängig (nur mit TRENDO_CODEKI_ECHT) | übersprungen |
| T-0723: Auftrag → Plan → Diff je Datei → Ja → ein Rückgängig-Schritt → echtes Python rot → „zurücknehmen?“ → alter Stand, Wiederholen (KI ersetzt) | ✓ bestanden |
| T-0723: Nein zu einer Datei – nur Angenommenes wird geschrieben, Tests grün; Rückgängig der Hülle stellt alles her (KI ersetzt, Python echt) | ✓ bestanden |
| T-0723: Projektgrenzen, Not-Stopp und keine Freigabe – nichts außerhalb des Projekts, KI nicht gefragt, kein Testlauf ohne Ja (KI ersetzt) | ✓ bestanden |
| T-0728 C2: „Los“ in der Auftragszeile von „Code mit KI“ geht über „Mit KI ändern“ – Plan mit Dateiblöcken, Vorschau als Unterschied, nichts geändert vor dem Ja (KI ersetzt) | ✓ bestanden |
| T-0764 M1: Kind – „Code mit KI“ mit eingetipptem Autostart-Ordner legt keine start.bat an; Erwachsene wie bisher | ✓ bestanden |
| T-0764 M2: Kind – „Viele Dateien umbenennen“: spiel → spiel.cmd nicht (auch nicht in der Vorschau), nichts außerhalb der Freigabe; Muster ohne neue Endung geht; Erwachsene wie bisher | ✓ bestanden |
| T-0775 ECHT Code mit KI: „Mit Claude ändern“ ändert im Projektordner eine Python-Datei, Diff, „Zurücknehmen“ stellt sie her (nur mit TRENDO_ECHT_CLAUDE) | übersprungen |
| T-0805 P2: Code mit KI – Exit 0 mit unvollständiger Ausgabe zeigt den echten Grund, nie „✕ Exit 0“ | ✓ bestanden |
| T-0806 Gegenprüfung M1: Claude über die Brücke – Löschen und Umbenennen im Dateibaum (Code mit KI und Code-Editor) fragen in Windows-, Mac- und GNOME-Stil immer nach; ohne Ja bleibt die Datei; die Meldung nennt das Ergebnis | ✓ bestanden |
| T-0806 N2: Code mit KI – derselbe Dateibaum-Rechtsklick: Umbenennen der offenen Datei, Neue Datei; Claude erreicht die Einträge und legt per Plan eine Datei an | ✓ bestanden |
| T-0809 Punkt 2: Dateien aus dem Explorer in den Baum ziehen = in den Zielordner kopieren (Original bleibt), gleiche Kollisionsregel; Code mit KI genauso | ✓ bestanden |
| T-0809 Punkt 4: Claude über die Brücke – „Verschieben nach …“ als benannter Weg; Bestätigen, Rückgängig, Wiederholen und Ersetzen nur mit Zustimmung, ohne Ja bleibt alles | ✓ bestanden |
| T-0810 K1 H4: Ziehen vom Code-Editor in den Baum von „Code mit KI“ – der Quell-Baum meldet nicht „ein anderes Programm hat verschoben“ | ✓ bestanden |
| T-0810 K1 M1: Zustimmung nennt die tatsächliche Menge – Löschen von 2 markierten, „Ersetzen“ mit „Für alle übernehmen“ nennt alle gleichnamigen | ✓ bestanden |
| T-0810 K2 H7: Claude – „Alle markieren“, dann „Löschen“ (mit Zustimmung) wirkt in beiden Bäumen; vorher nichts gesperrt | ✓ bestanden |
| T-0810 K2 M1-Rest: Zustimmung zu „Ja, endgültig löschen“ nennt alle 3 Einträge und „endgültig … nicht rückgängig“; ohne Ja bleibt alles | ✓ bestanden |
| T-0810 K3 H: Code mit KI – Rettung entsteht unter freiem Namen (belegter Name übersprungen), nichts überschrieben | ✓ bestanden |
| T-0810 Punkt 4: Claude markiert mehrere über „Mehrere markieren …“ (ohne Zustimmung, ändert nichts), Löschen aller und Abbrechen eines laufenden Kopierens nur mit Zustimmung | ✓ bestanden |
| T-0811 K1 H6: Strg+Leertaste in einem Baum verschluckt nicht die Leertaste im anderen Baum | ✓ bestanden |
| T-0811 Punkt 1: Rahmen im leeren Bereich aufziehen markiert alle berührten Einträge (Dunkel-Gold, halbtransparent); mit Strg dazu/umschalten; öffnet nichts | ✓ bestanden |
| T-0811 Punkt 2: Pfeil rechts/links klappt auf/zu bzw. springt zum ersten Eintrag/Eltern-Ordner, Eingabe öffnet bzw. klappt; Fokus bleibt nach dem Neuzeichnen | ✓ bestanden |
| T-0811 Punkt 3: Claude markiert einen Bereich („src/hilfe.py bis b.txt“) ohne Zustimmung – Löschen danach weiter nur mit Zustimmung | ✓ bestanden |
| T-0812 Punkt 1: Rahmen rechts neben dem Namen aufziehen – ohne Strg ersetzt er, mit Strg schaltet er um (auch bei Einzelauswahl); öffnet nichts, startet kein Ziehen; auch in Code mit KI | ✓ bestanden |
| T-0812 Punkt 3: „Bereich markieren …“ über mehr als 800 Einträge – Claude bekommt über die Brücke die Grenze („nur die ersten 800 von …“), nichts still gekürzt; Hinweis unter dem Baum, „Alle markieren“ nennt die Grenze | ✓ bestanden |
| T-0812 Punkt 4 H-a: Wechselt Claude in ein anderes Dokument, landet der gemerkte Fokus nicht im gleichnamigen Feld des neuen Dokuments – Tippen ändert es nicht; bei demselben Dokument kommt er zurück | ✓ bestanden |
| T-0814 E2E Code mit KI: Änderungen von Claude zurücknehmen (eine Datei, dann alle) – Nein: Projektordner byte-gleich; Ja: genau die genannten Dateien wie vor Claude; Karte nennt Ordner und Dateien | ✓ bestanden |
| T-0815 E2E Dateibaum (Code mit KI): „Beide behalten“ und „Ja, endgültig löschen“ beim Rückgängig – Karte nennt Eintrag, Ordner und neuen Namen bzw. die Datei; Nein: Projekt byte-gleich; Ja: genau das | ✓ bestanden |
