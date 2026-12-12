# Vorbild-Analyse Stammbaum: Gramps (Clean-Room)

- Programme: „Stammbaum“
- Vorbilder: Gramps (frei, GPL – nur Vorbild): Personen, Familien, Ereignisse, Orte und Quellen; Vorfahren- und Fächerdiagramm; Berichte als PDF/ODF; GEDCOM 5.5.1 ein und aus; Schutz lebender Personen
- Werkzeug: Funktionsumfang nur aus öffentlicher Beschreibung und Handbuch-Übersicht; kein fremder Code, keine fremden Grafiken oder Texte. GEDCOM nach der öffentlichen Spezifikation 5.5.1. Quellen: https://gramps-project.org/, https://en.wikipedia.org/wiki/Gramps_(software), https://www.linuxlinks.com/gramps (abgerufen 12.12.2026). Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Personen, Familien, Ereignisse mit Datum und Ort, Quellen mit Fundstelle
- ✓ Baum der Vorfahren (Platzhalter für fehlende Eltern) und Nachkommen mit Partnern; Klick wählt, Mausrad zoomt, Ziehen verschiebt, „In die Mitte“
- ✓ Verwandte direkt im Baum oder im Menüband anlegen (Vater, Mutter, Partner, Kind)
- ✓ GEDCOM 5.5.1 lesen (UTF-8, UTF-16, ANSEL, ANSI) und ohne Datenverlust schreiben, unbekannte Angaben bleiben erhalten; kaputte Zeilen mit Zeilennummer
- ✓ Ungefähre und GEDCOM-Datumsformen lesen und deutsch anzeigen
- ✓ Prüfung auf Widersprüche (Geburt nach Tod, Eltern jünger als Kind, eigener Vorfahre …) ohne Fehlalarme bei ungefähren Daten
- ✓ Lebende erkennen und in allen Ausgaben ausblenden
- ✓ Bericht als PDF, DOCX, ODT; Baum als SVG und PNG; Personenliste als CSV
- ✓ KI liest Personen aus einem Text als Vorschlag (ein Rückgängig-Schritt), vorhandene Personen und Quellen bleiben unberührt
- ◐ Orte: Ortsverzeichnis mit Koordinaten als Liste und im Bericht, aber keine Karte
- ✗ Fächerdiagramm und Sanduhr-Diagramm
- ✗ Fotos und Dokumente an Personen anzeigen und anhängen (Medien-Datensätze bleiben nur beim GEDCOM erhalten)
- ✗ Verwandtschaft zwischen zwei Personen berechnen
- ✗ Doppelte Personen finden und zusammenführen

## Bedienkonzept
Oben die Personenzeile der gewählten Person, darunter der Baum als Arbeitsfläche mit „+ Vater/Mutter“ direkt an den Karten; Ansichten Vorfahren, Nachkommen, Orte, Quellen über das Menüband. „Person“ ist die einzige Hauptaktion.

## Nächste Schritte
1. Fächerdiagramm als zusätzliche Ansicht und Ausgabe
2. Fotos an Personen (eingebettet, im Bericht) und Verwandtschaftsrechner
3. Doppelte finden und zusammenführen; Orte auf der Karte (OpenStreetMap, Namensnennung)
