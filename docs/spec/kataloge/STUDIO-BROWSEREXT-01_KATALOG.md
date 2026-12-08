# STUDIO-BROWSEREXT-01 – Browser-Erweiterungen: Funktionskatalog

Funktionen nach den Vorbildern (WXT, Plasmo, Extensionizr – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/browser-erweiterungen-wxt-plasmo.md`), Stand 08.12.2026.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| EW-01 | Manifest V3 für Chrome, Edge und Firefox aus einem Projekt | WXT | umgesetzt | Felder je Browser; Firefox nur am Manifest geprüft, nicht im Browser | T0825bErweiterungTests |
| EW-02 | Text ersetzen, hervorheben, Bereiche ausblenden, leichter lesen | – | umgesetzt | Vorschau gleich Browser, Pausieren stellt die Seite wieder her | T0825bErweiterung_Ui |
| EW-03 | Seite merken und Notiz zur Seite, nur im Browser gespeichert | – | umgesetzt | Merkliste im echten Browser | T0825bErweiterung_Ui |
| EW-04 | Kleines Fenster, Seitenleiste, Einstellungen | Plasmo | umgesetzt | Fenster öffnen sich im echten Browser | T0825bErweiterung_Ui |
| EW-05 | Rechtsklick-Menü und Tastenkürzel | Plasmo | umgesetzt | Menü im Browser angelegt; Tastenkürzel nur am Manifest geprüft | T0825bErweiterungTests, T0825bErweiterung_Ui |
| EW-06 | Rechte-Ampel mit Begründung, Warnung bei allen Seiten | Extensionizr | umgesetzt | jede Vorlage fragt nur nach nötigen Rechten | T0825bErweiterungTests |
| EW-07 | Eigener Code mit grober Prüfung | – | umgesetzt | bekannte Muster rot oder gelb; kein Ersatz für einen Blick in den Code | T0825bErweiterungTests |
| EW-08 | Testseite im Studio, mit und ohne Erweiterung | – | umgesetzt | eigener Text, Klassen und Felder | T0825bErweiterungTests |
| EW-09 | Echter Lauf in Edge und Chrome mit leerem Profil | WXT | umgesetzt | unsichtbar geprüft; der sichtbare Start ist nur mit Ersatz geprüft | T0825bErweiterung_Ui |
| EW-10 | ZIP je Browser, Ordner und Store-Checkliste | WXT | umgesetzt | eigene Namen, nichts überschrieben | T0825bErweiterung_Ui |
| EW-11 | KI fügt einen Baustein hinzu; Claude baut mit | – | umgesetzt | alle Seiten und auffälliger Code gesperrt | T0825bErweiterung_Ui |
