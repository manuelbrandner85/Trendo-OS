# Dokumentation schreiben – Testplan

Studio: Dokumentation schreiben (STUDIO-DOCS-01) · Bereich: Entwickeln · Seite: `doku-programm` · Stand: 0.9.142 (Stand 3f8856d)

9 Tests sprechen dieses Programm an.

- T-0825c Doku Gegenprobe: Notiz, Freigabe, Bilder, eingefrorene Versionen und Einlesen bleiben für Claude gesperrt
- T-0825c Doku: Claude legt über die echte Brücke eine Seite an, ändert Text, speichert und exportiert
- T-0825c Doku: Claude sieht eingelesene Seiten erst nach Freigabe und ändert sie vorher nicht; Bilder sieht Claude nie
- T-0825c Doku: Die lokale KI legt eine Seite erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI
- T-0825c Doku: Ein Klick auf den Verweis in der Vorschau öffnet die Seite, ein Klick daneben nicht
- T-0825c Doku: Gerüst, Ordner und Bild einlesen; Einlesen ersetzt kein Dokument, kaputte Dateien ändern nichts; alle Exporte entstehen
- T-0825c Doku: Getipptes bleibt beim Seitenwechsel, beim Wechsel des Dokuments, beim Sichern und im Export; Rückgängig erscheint im Editor
- T-0825c Doku: Über die Menüleiste Seiten anlegen, ordnen, Bausteine einfügen und prüfen; falsche Dateinamen ändern nichts
- T-0825c ECHT: lokale KI in „Dokumentation schreiben“
