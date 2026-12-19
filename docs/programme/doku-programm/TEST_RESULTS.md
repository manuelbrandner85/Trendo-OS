# Dokumentation schreiben – Testergebnisse

Studio: Dokumentation schreiben (STUDIO-DOCS-01) · Bereich: Entwickeln · Seite: `doku-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 12 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825c Doku Gegenprobe: Notiz, Freigabe, Bilder, eingefrorene Versionen und Einlesen bleiben für Claude gesperrt | ✓ bestanden |
| T-0825c Doku: Claude legt über die echte Brücke eine Seite an, ändert Text, speichert und exportiert | ✓ bestanden |
| T-0825c Doku: Claude sieht eingelesene Seiten erst nach Freigabe und ändert sie vorher nicht; Bilder sieht Claude nie | ✓ bestanden |
| T-0825c Doku: Die lokale KI legt eine Seite erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI | ✓ bestanden |
| T-0825c Doku: Ein Klick auf den Verweis in der Vorschau öffnet die Seite, ein Klick daneben nicht | ✓ bestanden |
| T-0825c Doku: Gerüst, Ordner und Bild einlesen; Einlesen ersetzt kein Dokument, kaputte Dateien ändern nichts; alle Exporte entstehen | ✓ bestanden |
| T-0825c Doku: Getipptes bleibt beim Seitenwechsel, beim Wechsel des Dokuments, beim Sichern und im Export; Rückgängig erscheint im Editor | ✓ bestanden |
| T-0825c Doku: Über die Menüleiste Seiten anlegen, ordnen, Bausteine einfügen und prüfen; falsche Dateinamen ändern nichts | ✓ bestanden |
| T-0825c ECHT: lokale KI in „Dokumentation schreiben“ | übersprungen |
| T-0825i 7: Der Installer sagt, dass das schnelle Setup den Lizenztext nicht anzeigt; die Dokumentation nennt fehlende PDF-Zeichen schon vor dem Export in der Statusleiste | ✓ bestanden |
| T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich | ✓ bestanden |
| T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht | ✓ bestanden |
| T-0825k: Eine Zeitüberschreitung bei einem Muster wird zur Meldung statt zum Absturz | ✓ bestanden |
