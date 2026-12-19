# Dateien – Testergebnisse

Studio: Desktop einrichten (CORE-01) · Bereich: System & Sicherheit · Seite: `dateien` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 23 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| CORE-01: Dateisuche begrenzt Tiefe und Anzahl | ✓ bestanden |
| CORE-01: Desktop im Windows-, Mac- und GNOME-Stil ohne verschwommene Glasfläche über dem Hintergrund | ✓ bestanden |
| CORE-01: Desktop-Symbole – Seite schaltet jedes Symbol hin und zurück (Knopftext folgt), doppeltes Hinzufügen legt kein zweites Symbol an | ✓ bestanden |
| CORE-01: Desktop-Symbole – Studio und Kernfunktion gleichzeitig, Reihenfolge wie hinzugefügt, Klick öffnet das Studio | ✓ bestanden |
| CORE-01: Desktop-Symbole – unbekannte oder nicht installierte Einträge erscheinen nicht als Symbol, der Desktop bleibt aufgeräumt | ✓ bestanden |
| CORE-01: Projekte – lesbarer Name wird Ordnername (Umlaute, belegte Namen mit Nummer), Dateien und Ordner anlegen, Notiz, Umbenennen behält den Ordner, nichts außerhalb des Projekts | ✓ bestanden |
| CORE-01: Stil Trendo behält sein Milchglas hinter den Flächen | ✓ bestanden |
| CORE-01: Suche findet mit Umlauten, Wortanfang und mehreren Wörtern; sortiert nach Treffergüte | ✓ bestanden |
| CORE-01: Suchfeld + Enter zeigt Treffer, Klick öffnet die Seite; Strg+Umschalt+F fokussiert die Suche, Strg+K öffnet die Befehlsleiste | ✓ bestanden |
| Dateimanager-Verhalten je System: Ziehen verschiebt (Strg kopiert), Kopiename je System, Finder-Zeilenschalter benennt um, Entf/⌘⌫ legt in den Papierkorb, Leertaste zeigt Vorschau | ✓ bestanden |
| T-0754 Gegenprüfung UI: Laufwerk ohne Papierkorb – Entf fragt „endgültig löschen?“, Abbrechen lässt alles stehen, Ja löscht und sagt „endgültig gelöscht“; Schutzseite nennt sich nicht „gut geschützt“ | ✓ bestanden |
| T-0754 UI: Verschieben, Umbenennen, Löschen per Strg+Z zurück, Strg+Y wieder; Knopf und Rechtsklick „Rückgängig“; extern geändert → ehrliche Meldung, nichts überschrieben | ✓ bestanden |
| T-0754 Zweitprüfung 4: Gemischte Auswahl – Rückfrage nennt, was endgültig gelöscht wird und was in den Papierkorb geht | ✓ bestanden |
| T-0808 Dateien (Windows, Mac, GNOME): Claude darf ausschneiden; Einfügen (auch über die Beschriftung „Einfügen“ im „⋯“/„☰“-Menü) und In den Papierkorb nur mit Ja; ohne Ja bleibt alles; eigene Klicks wie bisher | ✓ bestanden |
| T-0808 Korrektur M1/S4: Menüeintrag ohne Namen fragt immer („keine feste Kennung“); Spiegel-Eintrag im Systemmenü (OsSpiegel) eines Plattenknopfs fragt wie der Knopf – ohne Ja passiert nichts | ✓ bestanden |
| T-0815 Dateien: Rechtsklick „Einfügen“ (Fläche) und „Löschen“ am Eintrag sind für Claude nicht erreichbar – keine Karte, nichts geändert; der Knopf daneben (fb-paste) fragt mit Ziel | ✓ bestanden |
| T-0815 E2E Dateien (Mac-Menü „⋯“): Rückgängig, Wiederholen und „bis hier (2 Schritte)“ – Karte nennt Schritte und Dateien; Nein: byte-gleich; Ja: genau diese Schritte | ✓ bestanden |
| T-0815 E2E Dateien (Windows): Rückgängig und Wiederholen – Karte nennt den Schritt und alle betroffenen Dateien; Nein: byte-gleich; Ja: genau dieser Schritt | ✓ bestanden |
| T-0815 E2E Dateien: „endgültig löschen?“ (Laufwerk ohne Papierkorb, nachgebildet) – Karte nennt die Datei und „ohne Papierkorb“; Nein: byte-gleich; Ja: genau diese Datei weg | ✓ bestanden |
| T-0816c D10: Dateien – Befehle in Gruppen mit Trennern, Bearbeiten-Befehle als Linien-Symbole mit Hinweis und Namen, „Neu“ und „Ansicht“ mit Wort | ✓ bestanden |
| T-0816c D10: Laufwerk heißt „Lokaler Datenträger (C:)“ – ohne Pfad und ohne Abschneiden, in der Seitenleiste und auf „Dieser PC“ | ✓ bestanden |
| T-0816c2 K5: in Dateien („Einfach“) und im Fensterkopf liegen zwischen Wort und nächstem Symbol mindestens 6 px; in Windows, Mac und GNOME zeigen die Fensterknöpfe nur das Symbol (mit Hinweis und Namen) | ✓ bestanden |
| T-0816c2 K6: „Lokaler Datenträger (C:)“ steht in der Seitenleiste einzeilig wie im Windows-Explorer | ✓ bestanden |
