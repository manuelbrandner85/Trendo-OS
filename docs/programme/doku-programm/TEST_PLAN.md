# Dokumentation schreiben – Testplan

Studio: Dokumentation schreiben (STUDIO-DOCS-01) · Bereich: Entwickeln · Seite: `doku-programm` · Stand: 0.9.142 (Stand 51ca3f0)

13 Tests sprechen dieses Programm an.

- T-0825c Doku Gegenprobe: Notiz, Freigabe, Bilder, eingefrorene Versionen und Einlesen bleiben für Claude gesperrt
- T-0825c Doku: Claude legt über die echte Brücke eine Seite an, ändert Text, speichert und exportiert
- T-0825c Doku: Claude sieht eingelesene Seiten erst nach Freigabe und ändert sie vorher nicht; Bilder sieht Claude nie
- T-0825c Doku: Die lokale KI legt eine Seite erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI
- T-0825c Doku: Ein Klick auf den Verweis in der Vorschau öffnet die Seite, ein Klick daneben nicht
- T-0825c Doku: Gerüst, Ordner und Bild einlesen; Einlesen ersetzt kein Dokument, kaputte Dateien ändern nichts; alle Exporte entstehen
- T-0825c Doku: Getipptes bleibt beim Seitenwechsel, beim Wechsel des Dokuments, beim Sichern und im Export; Rückgängig erscheint im Editor
- T-0825c Doku: Über die Menüleiste Seiten anlegen, ordnen, Bausteine einfügen und prüfen; falsche Dateinamen ändern nichts
- T-0825c ECHT: lokale KI in „Dokumentation schreiben“
- T-0825i 7: Der Installer sagt, dass das schnelle Setup den Lizenztext nicht anzeigt; die Dokumentation nennt fehlende PDF-Zeichen schon vor dem Export in der Statusleiste
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht
- T-0825k: Eine Zeitüberschreitung bei einem Muster wird zur Meldung statt zum Absturz
