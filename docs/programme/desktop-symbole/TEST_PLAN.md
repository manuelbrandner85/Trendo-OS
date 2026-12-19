# Desktop-Symbole – Testplan

Studio: Desktop einrichten (CORE-01) · Bereich: System & Sicherheit · Seite: `desktop-symbole` · Stand: 0.9.154 (Stand 8272234)

31 Tests sprechen dieses Programm an.

- CORE-01: Dateisuche begrenzt Tiefe und Anzahl
- CORE-01: Desktop im Windows-, Mac- und GNOME-Stil ohne verschwommene Glasfläche über dem Hintergrund
- CORE-01: Desktop-Symbole – Seite schaltet jedes Symbol hin und zurück (Knopftext folgt), doppeltes Hinzufügen legt kein zweites Symbol an
- CORE-01: Desktop-Symbole – Studio und Kernfunktion gleichzeitig, Reihenfolge wie hinzugefügt, Klick öffnet das Studio
- CORE-01: Desktop-Symbole – unbekannte oder nicht installierte Einträge erscheinen nicht als Symbol, der Desktop bleibt aufgeräumt
- CORE-01: Projekte – lesbarer Name wird Ordnername (Umlaute, belegte Namen mit Nummer), Dateien und Ordner anlegen, Notiz, Umbenennen behält den Ordner, nichts außerhalb des Projekts
- CORE-01: Stil Trendo behält sein Milchglas hinter den Flächen
- CORE-01: Suche findet mit Umlauten, Wortanfang und mehreren Wörtern; sortiert nach Treffergüte
- CORE-01: Suchfeld + Enter zeigt Treffer, Klick öffnet die Seite; Strg+Umschalt+F fokussiert die Suche, Strg+K öffnet die Befehlsleiste
- Desktop: anfangs keine Symbole; über Startmenü, Seite „Desktop-Symbole“ und Studio Manager hinzufügen; Rechtsklick entfernt; bleibt gespeichert
- T-0828c Desktop: Auswahlrahmen, Rechtsklick-Menü und Menüleiste bieten dieselben Befehle
- T-0828c Desktop: Entfernen nimmt nur das Symbol weg, das Programm bleibt im Startmenü; Rückgängig und Wiederholen stellen jeden Schritt her
- T-0828c Desktop: Größe, Beschriftung und doppelte Größe wirken in Vorschau und echtem Desktop gleich; Zurück auf Werk fragt erst und lässt sich zurücknehmen
- T-0828c Desktop: Programm aus der Bibliothek auf die Vorschau ziehen legt es an die gezeigte Stelle – sofort auf dem echten Desktop und gespeichert
- T-0828c Desktop: alles bleibt nach einem Neustart – Ordner, Namen, freie Plätze, Größe, Anheften
- T-0828c Desktop: auf die Leiste ziehen oder rechts schalten heftet an und löst wieder; Systemseiten werden mit Grund abgelehnt; Höchstzahl wird gemeldet
- T-0828c Desktop: automatisch anordnen – Verschieben ändert die Reihenfolge lückenlos, mehrere Symbole zusammen
- T-0828c Desktop: außerhalb der Vorschau losgelassen oder mit Esc abgebrochen ändert das Ziehen nichts
- T-0828c Desktop: ein Symbol auf ein anderes ziehen legt einen Ordner an; hineinlegen, umbenennen, herausnehmen, auflösen; der echte Ordner öffnet die Programme
- T-0828c Desktop: in jedem Bedienstil zeigt die Vorschau genau die Plätze des echten Desktops, Leiste und Verschieben stimmen
- T-0828c Desktop: nur mit der Tastatur – Pfeile, Umschalt, Strg+Pfeil, Strg+A, Strg+G, F2, Entf; der Fokus bleibt im Editor
- T-0828c Desktop: ohne automatisches Anordnen bleibt ein Symbol auf seinem Rasterfeld, ohne Raster genau an der Stelle; belegte Felder weichen aus
- T-0828c Katalog: die Seite meldet ihre Arbeitsfläche selbst
- T-0830c (2) Alle Programme der Hülle: drei Autosicherungen während einer Eingabe ergeben höchstens einen Rückgängig-Schritt, und Escape wirkt danach wie ohne Autosicherung
- T-0830c (2) Escape verwirft das Getippte auch nach einer oder mehreren Autosicherungen, im Dokument und in der Datei; es bleibt kein Rückgängig-Schritt zurück
- T-0830c (2) Fünf Autosicherungen während einer Eingabe sind ein Rückgängig-Schritt, ob mit Enter oder mit einem Klick daneben beendet; danach beginnt ein neuer
- T-0830c (2) Nach einer Autosicherung wieder den alten Wert getippt und verlassen: der alte Wert gilt
- T-0830c (3) Baukasten: wird ein anderer Baustein eingefügt, solange ein Text offen ist, schreibt das Feld weiter in seinen eigenen Baustein
- T-0830c (3) Folie: ein geleerter Bild-Platzhalter verschwindet erst beim Verlassen; weder Autosichern noch Weitertippen trifft das nächste Objekt
- T-0830c (3) Folie: wird die Reihenfolge der Objekte geändert, solange ein Textfeld offen ist (Claude, Handy), schreibt es weiter in sein eigenes Objekt; ist das Objekt weg, in keins
- T-0830c (3) Tabelle: kommt eine Zeile dazu oder wechselt das Blatt, solange die Zelle offen ist, landet der Text in der richtigen Zelle
