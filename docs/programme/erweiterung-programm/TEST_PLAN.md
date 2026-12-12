# Browser-Erweiterungen – Testplan

Studio: Browser-Erweiterungen (STUDIO-BROWSEREXT-01) · Bereich: Entwickeln · Seite: `erweiterung-programm` · Stand: 0.9.142 (Stand 51ca3f0)

13 Tests sprechen dieses Programm an.

- T-0825b Claude baut eine Erweiterung über die Brücke: anlegen, ändern, speichern, exportieren, rückgängig; alle Seiten, Kennung und auffälliger Code sind gesperrt, Ausprobieren geht im eigenen Projekt
- T-0825b ECHT im Browser: Erweiterung lädt, Testseite wie in der Vorschau, Fenster öffnen sich
- T-0825b ECHT im Browser: Pausieren stellt die Seite wieder her, neue Inhalte werden bearbeitet, keine Endlosschleife, Eingaben bleiben, Rechtsklick-Menü angelegt, Merkliste, Skriptfehler wird gemeldet
- T-0825b ECHT lokale KI Browser-Erweiterungen
- T-0825b Erweiterung bauen: Baustein einstellen, Testseite ändert sich, Fenster, Rechte-Ampel mit Warnung, Code live mit Prüfung, ungültige Eingabe ändert nichts
- T-0825b Erweiterung exportieren: alle vier Arten nacheinander, jede mit eigenem Namen, Firefox anders als Chrome
- T-0825b Erweiterung von der Platte ist fremd: Claude startet sie nicht, die Person wird gefragt; gestartet wird nur der bestätigte Stand; Abbrechen und Schließen beenden den Browser
- T-0825b Erweiterung: Knopfleiste aus, jeder Befehl geht über die Menüleiste
- T-0825i 7: Läuft etwas, ist im Fenster immer genau ein „Abbrechen“ ganz zu sehen, auch klein, nicht maximiert und mit Knopfleiste; es bricht wirklich ab
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht
- T-0825k C5: „Bausteine an“ in der Vorschau der Erweiterung hat einen hellen Haken
- T-0825k Erweiterung: Claude trägt keine Muster über ganze Endungen ein; bei der Person sind sie rot, und die Anleitung nennt denselben Ordner für neue Fassungen
