# STUDIO-CV-01 – Bewerbung & Lebenslauf: Funktionskatalog

Funktionen nach den Vorbildern (Reactive Resume, Europass-Lebenslauf, Canva-Lebenslauf – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/bewerbung-reactive-resume-europass.md`, Anforderungen `docs/nachbau/bewerbung/anforderungen.md`; Quellen rxresu.me, docs.rxresu.me, europass.europa.eu, canva.com, gegengeprüft 12.12.2026), Stand 13.12.2026.
Abgrenzung: „Briefe schreiben“ (STUDIO-LETTER-01) setzt den fertigen Brief; hier entstehen Lebenslauf, Anschreiben-Entwurf, Mappe und Übersicht.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (BueroTests = Kern, BueroStudios_Ui / BueroAusbau_Ui = Oberfläche, BueroEchtlauf_Ui = Gegenprobe mit LibreOffice).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| CV-01 | Lebenslauf als strukturierte Daten (Person, Stationen, Ausbildung, Kenntnisse, Sprachen mit GER-Stufe, Interessen), als JSON speicherbar | Reactive Resume, Europass | umgesetzt | JSON hin und zurück gleich | BueroTests |
| CV-02 | Datumsangaben MM.JJJJ, M/JJJJ, JJJJ-MM, JJJJ; leer oder „heute“ = läuft noch; Unsinn wird erkannt | Europass | umgesetzt | Formate und Fehlerfälle einzeln geprüft | BueroTests, BueroStudios_Ui |
| CV-03 | Prüfung: Kontaktdaten, Wohnort, Ende vor Beginn, Lücken ab 3 Monaten, Länge über 2 Seiten, GER-Stufe | Personaler-Praxis | umgesetzt | Tippen im Editor löst die Prüfung aus | BueroTests, BueroStudios_Ui |
| CV-04 | Echte A4-Seite in der Mitte (derselbe Satz wie das PDF): Text anklicken und dort schreiben, Tab zur nächsten Angabe; links Abschnitte und Angaben, rechts Vorlage (klassisch, modern, kompakt als Seitenbilder), Farbe, Schrift, Größe, Abstände | Reactive Resume, Canva | umgesetzt | Umbruch, Seitenzahl und Lage jedes Textstücks im PDF gegen die Seite geprüft | T0829a_Bewerbung, T0829aBewerbung_Ui, BueroTests |
| CV-05 | Export PDF (Seitenumbruch, Seitenzahlen) und Word über „Trendo Text“ | Reactive Resume | umgesetzt | LibreOffice öffnet die Word-Datei, Text im PDF lesbar | BueroTests, BueroAusbau_Ui, BueroEchtlauf_Ui |
| CV-06 | ATS-Textfassung: Standard-Überschriften, keine Tabellen, neueste Station zuerst | ATS-Leitfäden | umgesetzt | Reihenfolge und Überschriften geprüft | BueroTests |
| CV-07 | Stichwort-Abgleich mit der Stellenanzeige (schon drin / fehlt noch, Akronyme zählen) | Jobportale | umgesetzt | SAP und Fachwörter erkannt | BueroTests |
| CV-08 | Anschreiben-Entwurf ohne erfundene Angaben (Platzhalter), mit KI nach Regel „nichts erfinden“; DIN-5008-Brief; Übergabe an „Briefe schreiben“ | Bewerbungsratgeber | umgesetzt | keine doppelte Anrede, Platzhalter bei Fehlendem | BueroTests, BueroStudios_Ui |
| CV-09 | Bewerbungsmappe als eine PDF (Deckblatt, Anschreiben, Lebenslauf, Anlagen aus PDF oder Bild) | Online-Bewerbung | umgesetzt | Seitenzahl stimmt, fehlende Anlage meldet sich | BueroTests, BueroStudios_Ui |
| CV-10 | Übersicht der Bewerbungen mit Status, Fristen (7 Tage), Nachfassen (14 Tage) und CSV | Bewerbungs-Tabellen | umgesetzt | Zählung, CSV mit Anführungszeichen | BueroTests, BueroStudios_Ui |
| CV-11 | Bewerbungsfoto einfügen, wechseln und entfernen (Knopf, Klick auf das Foto oder Ablegen) | Reactive Resume, Canva | umgesetzt | Foto in allen Vorlagen auf der Seite und als Bild im PDF, fehlende Datei stört nicht | T0829a_Bewerbung, T0829aBewerbung_Ui |
| CV-12 | Abschnitte ziehen, ausblenden, umbenennen und selbst anlegen; Stationen und Ausbildung ziehen oder „Neueste zuerst“ | Reactive Resume | umgesetzt | Reihenfolge gleich auf Seite, in ATS-Text und Word; Ziehen mit Maus und Tastatur | T0829a_Bewerbung, T0829aBewerbung_Ui |
| CV-13 | Import aus JSON Resume oder LinkedIn-Export | Reactive Resume | teilweise | JSON Resume lesen und schreiben mit Rundreise und Fehlermeldung; LinkedIn-Export fehlt | T0829a_Bewerbung, T0829aBewerbung_Ui |
| CV-14 | Englischer Lebenslauf: Überschriften, Sprachstufen, Zeiträume; eigene Texte übersetzt die Person selbst | Europass | umgesetzt | keine deutschen Standardwörter auf Seite und im ATS-Text | T0829a_Bewerbung, T0829aBewerbung_Ui |
| CV-15 | Öffentliche Lebenslauf-Webseite zum Teilen per Link | Reactive Resume | offen | – | – |
