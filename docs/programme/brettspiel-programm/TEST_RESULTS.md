# Brettspiele entwerfen – Testergebnisse

Studio: Brettspiele entwerfen (STUDIO-BOARDGAME-01) · Bereich: 3D & Spiele · Seite: `brettspiel-programm` · Stand: 0.9.140 (Stand 921ab90)

Lauf: `app.trx, kern.trx`

Bestanden 10 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0824c (STUDIO-BOARDGAME-01) ECHT: lokale KI (Ollama) schreibt Karten (nur mit TRENDO_T0824C_ECHT) | übersprungen |
| T-0824c STUDIO-BOARDGAME-01 Dateien: alle Exporte vom Klick bis zur Datei, PNG hat 300 dpi, kein Benutzerpfad in den Dateien; leeres Regelheft wird abgelehnt; die KI gibt nichts an den 3D-Druck | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 KI „karten.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Notiz geht nicht an die KI; auch mit JSON-Liste | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 KI-Antwort mit ausgeschriebenen Feldnamen (Echtlauf qwen3:14b) wird zu 2 Karten statt 10, die Wirkung steht auch im Text; unbekannte Wirkung entfällt | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 Karten und Regeltext: Tabelle wird eine neue Serie, SVG ein Symbol, kaputte Dateien ändern nichts; getippter Regeltext überlebt Ansichtswechsel und ist ein Rückgängig-Schritt | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 KiCheck: nur neue Serien; Änderungen und Löschen abgelehnt; Notiz und Namen der Mitspielenden fehlen in der KI-Sicht | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 Menüleiste: Knopfleiste aus → Plan, Karten, Regelheft, Partie, Schachtel und alle Ansichten über das Menü; der goldene Hauptschritt wandert mit | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 Plan: erster Schritt, Klick setzt ein Feld, Ziehen verschiebt es, Umschalt und Klick verbindet, Pfeile wandern, Enter setzt, Entf entfernt; Rastergröße bei belegtem Plan ändert nichts | ✓ bestanden |
| T-0824c STUDIO-BOARDGAME-01 Spielen: Partie für drei Personen mit Protokoll und Zurücknehmen, Hand bleibt verdeckt; Chancen zeigen 58,3 % für 2W6 ab 7; Simulation zeigt Streubereich und verschwindet nach Regeländerung | ✓ bestanden |
| T-0824c Vorschläge beider Studios haben mindestens 8 Wörter und gehen damit an die KI statt in Rückfragen | ✓ bestanden |
| T-0824i KI-Sichten der sieben Studios: keine Namen und Texte aus eingelesenen Dateien; Figur bleibt über ihre Nummer ansprechbar; Rundgang gilt als private Seite | ✓ bestanden |
