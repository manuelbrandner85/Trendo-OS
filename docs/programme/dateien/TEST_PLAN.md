# Dateien – Testplan

Studio: Desktop einrichten (CORE-01) · Bereich: System & Sicherheit · Seite: `dateien` · Stand: 0.9.131 (Stand 35003bf)

15 Tests sprechen dieses Programm an.

- CORE-01: Dateisuche begrenzt Tiefe und Anzahl
- CORE-01: Desktop im Windows-, Mac- und GNOME-Stil ohne verschwommene Glasfläche über dem Hintergrund
- CORE-01: Desktop-Symbole – Seite schaltet jedes Symbol hin und zurück (Knopftext folgt), doppeltes Hinzufügen legt kein zweites Symbol an
- CORE-01: Desktop-Symbole – Studio und Kernfunktion gleichzeitig, Reihenfolge wie hinzugefügt, Klick öffnet das Studio
- CORE-01: Desktop-Symbole – unbekannte oder nicht installierte Einträge erscheinen nicht als Symbol, der Desktop bleibt aufgeräumt
- CORE-01: Projekte – lesbarer Name wird Ordnername (Umlaute, belegte Namen mit Nummer), Dateien und Ordner anlegen, Notiz, Umbenennen behält den Ordner, nichts außerhalb des Projekts
- CORE-01: Stil Trendo behält sein Milchglas hinter den Flächen
- CORE-01: Suche findet mit Umlauten, Wortanfang und mehreren Wörtern; sortiert nach Treffergüte
- CORE-01: Suchfeld + Enter zeigt Treffer, Klick öffnet die Seite; Strg+Umschalt+F fokussiert die Suche, Strg+K öffnet die Befehlsleiste
- Dateimanager-Verhalten je System: Ziehen verschiebt (Strg kopiert), Kopiename je System, Finder-Zeilenschalter benennt um, Entf/⌘⌫ legt in den Papierkorb, Leertaste zeigt Vorschau
- T-0754 Gegenprüfung UI: Laufwerk ohne Papierkorb – Entf fragt „endgültig löschen?“, Abbrechen lässt alles stehen, Ja löscht und sagt „endgültig gelöscht“; Schutzseite nennt sich nicht „gut geschützt“
- T-0754 UI: Verschieben, Umbenennen, Löschen per Strg+Z zurück, Strg+Y wieder; Knopf und Rechtsklick „Rückgängig“; extern geändert → ehrliche Meldung, nichts überschrieben
- T-0754 Zweitprüfung 4: Gemischte Auswahl – Rückfrage nennt, was endgültig gelöscht wird und was in den Papierkorb geht
- T-0808 Dateien (Windows, Mac, GNOME): Claude darf ausschneiden; Einfügen (auch über die Beschriftung „Einfügen“ im „⋯“/„☰“-Menü) und In den Papierkorb nur mit Ja; ohne Ja bleibt alles; eigene Klicks wie bisher
- T-0808 Korrektur M1/S4: Menüeintrag ohne Namen fragt immer („keine feste Kennung“); Spiegel-Eintrag im Systemmenü (OsSpiegel) eines Plattenknopfs fragt wie der Knopf – ohne Ja passiert nichts
