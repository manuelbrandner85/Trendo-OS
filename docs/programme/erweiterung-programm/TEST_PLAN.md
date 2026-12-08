# Browser-Erweiterungen – Testplan

Studio: Browser-Erweiterungen (STUDIO-BROWSEREXT-01) · Bereich: Entwickeln · Seite: `erweiterung-programm` · Stand: 0.9.141 (Stand f9018ed)

8 Tests sprechen dieses Programm an.

- T-0825b Claude baut eine Erweiterung über die Brücke: anlegen, ändern, speichern, exportieren, rückgängig; alle Seiten, Kennung und auffälliger Code sind gesperrt, Ausprobieren nur Person
- T-0825b ECHT im Browser: Erweiterung lädt, Testseite wie in der Vorschau, Fenster öffnen sich
- T-0825b ECHT im Browser: Pausieren stellt die Seite wieder her, neue Inhalte werden bearbeitet, keine Endlosschleife, Eingaben bleiben, Rechtsklick-Menü angelegt, Merkliste, Skriptfehler wird gemeldet
- T-0825b ECHT lokale KI Browser-Erweiterungen
- T-0825b Erweiterung bauen: Baustein einstellen, Testseite ändert sich, Fenster, Rechte-Ampel mit Warnung, Code live mit Prüfung, ungültige Eingabe ändert nichts
- T-0825b Erweiterung exportieren: alle vier Arten nacheinander, jede mit eigenem Namen, Firefox anders als Chrome
- T-0825b Erweiterung von der Platte ist fremd: Claude startet sie nicht, die Person wird gefragt; gestartet wird nur der bestätigte Stand; Abbrechen und Schließen beenden den Browser
- T-0825b Erweiterung: Knopfleiste aus, jeder Befehl geht über die Menüleiste
