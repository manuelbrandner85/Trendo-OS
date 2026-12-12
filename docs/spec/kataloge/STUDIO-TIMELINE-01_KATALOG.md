# STUDIO-TIMELINE-01 – Zeitleisten: Funktionskatalog

Funktionen nach den Vorbildern TimelineJS und Aeon Timeline (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/zeitleisten-timelinejs-aeon.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| ZL-01 | Daten v. Chr., ungefähr, Jahrzehnt bis Jahrtausend; ungültige abgelehnt | TimelineJS | umgesetzt | kein Jahr 0, kein 30. Februar | WissenStudiosTests |
| ZL-02 | Lage auf der Achse ohne Jahr 0, Schaltjahre | – | umgesetzt | 1 v. Chr. direkt vor 1 n. Chr. | WissenStudiosTests, T0780GegenpruefungTests |
| ZL-03 | Ereignisse und Zeiträume anlegen, Spuren | Aeon Timeline | umgesetzt | leere Vorlage → Ereignis → Zeitraum → Spur | WissenStudios_Ui |
| ZL-04 | Verschieben mit der Maus, Zoom, Ansicht ziehen, Rechtsklick, Entf, Rückgängig | Aeon Timeline | umgesetzt | Maus und Tasten wirken | WissenStudios_Ui |
| ZL-05 | Beschriftungen ohne Überlappung je Spur | – | umgesetzt | Bild geprüft, Rand eingehalten | WissenStudiosTests |
| ZL-06 | Bild an Ereignis, verkleinert und eingebettet | TimelineJS Media | umgesetzt | Bild im SVG | WissenStudios_Ui |
| ZL-07 | TimelineJS-Tabelle und -JSON einlesen | TimelineJS | umgesetzt | negative Jahre = v. Chr. | WissenStudiosTests, WissenStudios_Ui |
| ZL-08 | CSV und JSON hin und zurück; Zeilen aus Text | – | umgesetzt | gleiche Einträge; Unlesbares genannt | WissenStudiosTests |
| ZL-09 | Ausgabe SVG, PNG, PDF mit echtem Text | – | umgesetzt | gültiges XML, PDF mit Text | WissenStudiosTests, WissenStudios_Ui |
| ZL-10 | KI fügt Ereignisse aus Text ein (Vorschau, ein Rückgängig-Schritt) | – | umgesetzt | unlesbare Daten abgelehnt | WissenStudios_Ui |
| ZL-11 | Interaktive HTML-Seite zum Durchblättern | TimelineJS | offen | – | – |
| ZL-12 | Personen/Handlungsstränge mit Beziehungen, Alter zum Ereignis | Aeon Timeline Relationships | offen | – | – |
| ZL-13 | Tabellen- und Listenansicht, Filter und Suche | Aeon Timeline Views | offen | – | – |
