# STUDIO-CARDS-01 – Karten & Einladungen: Funktionskatalog

Funktionen nach den Vorbildern (Canva, Greetings Island, Paperless Post – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/karten-canva-greetings-island.md`, Anforderungen `docs/nachbau/karten/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| KA-01 | Vorlagen für Geburtstag, Hochzeit, Einladung, Danke, Weihnachten | Canva, Greetings Island | umgesetzt | alle fünf Vorlagen bauen gültige Bögen | BueroTests |
| KA-02 | Formate Klappkarte A6/A5, quadratisch, Postkarte mit Seiten vorne, innen, hinten | Canva Karten | umgesetzt | Bogenaufteilung außen/innen, Postkarte zwei Seiten; Format wechseln | BueroTests, BueroStudios_Ui |
| KA-03 | Text anklicken und gestalten (Schrift, Größe, Farbe, Ausrichtung, fett, kursiv), neuer Text | Canva Editor | umgesetzt | Text gewählt, geändert, neuer Text angelegt | BueroStudios_Ui |
| KA-04 | Bild auf jeder Seite, bis in den Beschnitt | Canva | umgesetzt | Bild reicht in die Beschnittzugabe | BueroTests |
| KA-05 | Platzhalter {Name}, {Datum}, {Ort}, {AntwortBis} | Greetings Island | umgesetzt | Platzhalter gefüllt, {Name} für Serien nötig | BueroTests |
| KA-06 | Gästeliste mit Zu- und Absagen, Personenzahl, Gruppe; CSV hin und zurück | Greetings Island RSVP | umgesetzt | Personen nur bei Zusage gezählt, Umlaute und Anführungszeichen | BueroTests, BueroStudios_Ui |
| KA-07 | Serienkarten mit Namen aus der Gästeliste | Paperless Post | umgesetzt | eine Karte je Gast ohne Absagen | BueroTests, BueroStudios_Ui |
| KA-08 | Druck-PDF mit Beschnitt, Schnitt- und Falzmarken, TrimBox/BleedBox | Druckerei-Vorgaben | umgesetzt | Seitengröße = Endformat + Beschnitt + Markenrand | BueroTests, BueroStudios_Ui |
| KA-09 | Prüfung: Kontrast, Schriftgröße, Rand, Bildauflösung, fehlende Angaben | Canva Druckprüfung | umgesetzt | Kontrast, Rand und fehlendes Datum gemeldet | BueroTests |
| KA-10 | Text frei mit der Maus verschieben und drehen | Canva | teilweise | nur die Höhe ist einstellbar | – |
| KA-11 | Online-Antwortseite für Gäste | Greetings Island, Paperless Post | offen | – | – |
| KA-12 | Umschläge (C6/DL) mit Anschrift aus der Gästeliste | Paperless Post | offen | – | – |
| KA-13 | Rahmen und Ornamente als eigene Vektorgrafiken | Canva Elemente | offen | – | – |
