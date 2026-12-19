# Messdaten & Auswertung – Testergebnisse

Studio: Messwerte auswerten (SPEC-05) · Bereich: Wissen & Lernen · Seite: `wissenschaft` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 35 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Bedienstufen: Einfach blendet Fachwerkzeuge aus, Erweitert zeigt alle, Wechsel lässt das Dokument unverändert; Einstellung bleibt gespeichert | ✓ bestanden |
| SPEC-05 F05: Zusammenhang deuten | ✓ bestanden |
| SPEC-05 F07: Gepaarter t-Test | ✓ bestanden |
| SPEC-05 F08: Quartile & Ausreißer | ✓ bestanden |
| SPEC-05 F09: Histogramm | ✓ bestanden |
| SPEC-05 F10: Konfidenzintervall | ✓ bestanden |
| SPEC-05 F11: Chi²-Test | ✓ bestanden |
| SPEC-05 F12: Fehlerfortpflanzung | ✓ bestanden |
| SPEC-05 F13: Stichprobengröße | ✓ bestanden |
| SPEC-05 F14: Streudiagramm | ✓ bestanden |
| SPEC-05 F15: Glätten | ✓ bestanden |
| SPEC-05 F16: Standardisieren | ✓ bestanden |
| SPEC-05 UI: Werte in die Tabelle tippen (Enter/Tab), Spalte per Kopf wählen, Kennzahlen, Diagrammart, Ausgleich, Export | ✓ bestanden |
| SPEC-05 UI: Zwei Gruppen vergleichen (t-Test), neue Spalte aus Glättung, CSV laden, Rechner rechnen sofort | ✓ bestanden |
| SPEC-05: CSV mit deutschen Zahlen, Kennzahlen, Regression, Welch-t-Test mit p-Wert | ✓ bestanden |
| T-0201: Datei aufs Feld oder aufs Studio ziehen füllt das passende Feld | ✓ bestanden |
| T-0201: Mausklick auf „Datei wählen …“ füllt das Feld, die Datei steht danach unter „Zuletzt“; Eintippen geht weiter | ✓ bestanden |
| T-0315: Rückfrage als Knöpfe mit Empfehlung zuerst, „Immer so“ merkt die Antwort; gemerkte Vorliebe sichtbar und löschbar | ✓ bestanden |
| T-0315: Verwerfen lässt alles, wie es war; Unverstandenes geht an den Studio-Ablauf; Echtzeit-Vorschau beim Tippen zeigt, was passieren würde | ✓ bestanden |
| T-0315: „Füge 3 Zeilen hinzu und zwei Spalten“ → Plan, Live-Haken, Vorschau ohne Änderung am Original; Übernehmen = ein Schritt, Rückgängig nimmt ihn zurück | ✓ bestanden |
| T-0707 ECHT: lokale KI (Ollama, bestes Modell nach T-0703) ändert in drei Programmen das offene Dokument, Datei auf der Platte, Rückgängig (nur mit TRENDO_ASSIST_ECHT) | übersprungen |
| T-0707: Drei Programme aus drei Fächern – Auftrag → KI-Plan → Vorschau → Ja → ein Rückgängig-Schritt im offenen Dokument → echte Datei → Rückgängig (KI ersetzt) | ✓ bestanden |
| T-0707: KI liefert nicht reparierbares JSON – die Kette fragt einmal nach und arbeitet mit der Korrektur weiter | ✓ bestanden |
| T-0707: KI-Befehl im Menüband („Weiterschreiben mit Claude“) ohne Claude – vorher still nichts, jetzt dieselbe Kette ins offene Dokument | ✓ bestanden |
| T-0707: Programme außerhalb der Hülle (Text, Tabelle, Geld …) – einheitlich „Noch nicht im Dokument möglich“, Liste aus dem Katalog | ✓ bestanden |
| T-0707: Rechte in der Kette – beim Not-Stopp ändert die KI nichts; Claude-Brücke prüft mit derselben Regel (Text bleibt Text) | ✓ bestanden |
| T-0725 Echtlauf Neues Projekt: LibreOffice Calc öffnet die Schritte-CSV (Semikolon, UTF-8), Ical.Net liest die Kalenderdatei; Messwerte: LibreOffice öffnet das Diagramm-PNG | übersprungen |
| T-0725 Messwerte: leere Messreihe → „CSV öffnen …“ (Dateiauswahl) und CSV auf die Tabelle ziehen, Rückgängig; Diagramm als PNG-Bild | ✓ bestanden |
| T-0830 (3) Messreihe: ein Wert, in dem noch der Cursor steht, geht bei Strg+S, Autosichern und Strg+W nicht verloren | ✓ bestanden |
| T-0830c (2) Alle Programme der Hülle: drei Autosicherungen während einer Eingabe ergeben höchstens einen Rückgängig-Schritt, und Escape wirkt danach wie ohne Autosicherung | ✓ bestanden |
| T-0830c (2) Escape verwirft das Getippte auch nach einer oder mehreren Autosicherungen, im Dokument und in der Datei; es bleibt kein Rückgängig-Schritt zurück | ✓ bestanden |
| T-0830c (2) Fünf Autosicherungen während einer Eingabe sind ein Rückgängig-Schritt, ob mit Enter oder mit einem Klick daneben beendet; danach beginnt ein neuer | ✓ bestanden |
| T-0830c (2) Nach einer Autosicherung wieder den alten Wert getippt und verlassen: der alte Wert gilt | ✓ bestanden |
| T-0830c (3) Baukasten: wird ein anderer Baustein eingefügt, solange ein Text offen ist, schreibt das Feld weiter in seinen eigenen Baustein | ✓ bestanden |
| T-0830c (3) Folie: ein geleerter Bild-Platzhalter verschwindet erst beim Verlassen; weder Autosichern noch Weitertippen trifft das nächste Objekt | ✓ bestanden |
| T-0830c (3) Folie: wird die Reihenfolge der Objekte geändert, solange ein Textfeld offen ist (Claude, Handy), schreibt es weiter in sein eigenes Objekt; ist das Objekt weg, in keins | ✓ bestanden |
| T-0830c (3) Tabelle: kommt eine Zeile dazu oder wechselt das Blatt, solange die Zelle offen ist, landet der Text in der richtigen Zelle | ✓ bestanden |
