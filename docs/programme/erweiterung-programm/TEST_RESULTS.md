# Browser-Erweiterungen – Testergebnisse

Studio: Browser-Erweiterungen (STUDIO-BROWSEREXT-01) · Bereich: Entwickeln · Seite: `erweiterung-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 12 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825b Claude baut eine Erweiterung über die Brücke: anlegen, ändern, speichern, exportieren, rückgängig; alle Seiten, Kennung und auffälliger Code sind gesperrt, Ausprobieren geht im eigenen Projekt | ✓ bestanden |
| T-0825b ECHT im Browser: Erweiterung lädt, Testseite wie in der Vorschau, Fenster öffnen sich | ✓ bestanden |
| T-0825b ECHT im Browser: Pausieren stellt die Seite wieder her, neue Inhalte werden bearbeitet, keine Endlosschleife, Eingaben bleiben, Rechtsklick-Menü angelegt, Merkliste, Skriptfehler wird gemeldet | ✓ bestanden |
| T-0825b ECHT lokale KI Browser-Erweiterungen | übersprungen |
| T-0825b Erweiterung bauen: Baustein einstellen, Testseite ändert sich, Fenster, Rechte-Ampel mit Warnung, Code live mit Prüfung, ungültige Eingabe ändert nichts | ✓ bestanden |
| T-0825b Erweiterung exportieren: alle vier Arten nacheinander, jede mit eigenem Namen, Firefox anders als Chrome | ✓ bestanden |
| T-0825b Erweiterung von der Platte ist fremd: Claude startet sie nicht, die Person wird gefragt; gestartet wird nur der bestätigte Stand; Abbrechen und Schließen beenden den Browser | ✓ bestanden |
| T-0825b Erweiterung: Knopfleiste aus, jeder Befehl geht über die Menüleiste | ✓ bestanden |
| T-0825i 7: Läuft etwas, ist im Fenster immer genau ein „Abbrechen“ ganz zu sehen, auch klein, nicht maximiert und mit Knopfleiste; es bricht wirklich ab | ✓ bestanden |
| T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich | ✓ bestanden |
| T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht | ✓ bestanden |
| T-0825k C5: „Bausteine an“ in der Vorschau der Erweiterung hat einen hellen Haken | ✓ bestanden |
| T-0825k Erweiterung: Claude trägt keine Muster über ganze Endungen ein; bei der Person sind sie rot, und die Anleitung nennt denselben Ordner für neue Fassungen | ✓ bestanden |
