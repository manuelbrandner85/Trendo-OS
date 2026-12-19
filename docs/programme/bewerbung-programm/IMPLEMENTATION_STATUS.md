# Bewerbung & Lebenslauf – Umsetzungsstand

Studio: Bewerbung & Lebenslauf (STUDIO-CV-01) · Bereich: Arbeiten & Büro · Seite: `bewerbung-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| CV-01 | Lebenslauf als strukturierte Daten (Person, Stationen, Ausbildung, Kenntnisse, Sprachen mit GER-Stufe, Interessen), als JSON speicherbar | Implementiert | `BueroTests` |
| CV-02 | Datumsangaben MM.JJJJ, M/JJJJ, JJJJ-MM, JJJJ; leer oder „heute“ = läuft noch; Unsinn wird erkannt | Implementiert | `BueroTests, BueroStudios_Ui` |
| CV-03 | Prüfung: Kontaktdaten, Wohnort, Ende vor Beginn, Lücken ab 3 Monaten, Länge über 2 Seiten, GER-Stufe | Implementiert | `BueroTests, BueroStudios_Ui` |
| CV-04 | Echte A4-Seite in der Mitte (derselbe Satz wie das PDF): Text anklicken und dort schreiben, Tab zur nächsten Angabe; links Abschnitte und Angaben, rechts Vorlage (klassisch, modern, kompakt als Seitenbilder), Farbe, Schrift, Größe, Abstände | Implementiert | `T0829a_Bewerbung, T0829aBewerbung_Ui, BueroTests` |
| CV-05 | Export PDF (Seitenumbruch, Seitenzahlen) und Word über „Trendo Text“ | Implementiert | `BueroTests, BueroAusbau_Ui, BueroEchtlauf_Ui` |
| CV-06 | ATS-Textfassung: Standard-Überschriften, keine Tabellen, neueste Station zuerst | Implementiert | `BueroTests` |
| CV-07 | Stichwort-Abgleich mit der Stellenanzeige (schon drin / fehlt noch, Akronyme zählen) | Implementiert | `BueroTests` |
| CV-08 | Anschreiben-Entwurf ohne erfundene Angaben (Platzhalter), mit KI nach Regel „nichts erfinden“; DIN-5008-Brief; Übergabe an „Briefe schreiben“ | Implementiert | `BueroTests, BueroStudios_Ui` |
| CV-09 | Bewerbungsmappe als eine PDF (Deckblatt, Anschreiben, Lebenslauf, Anlagen aus PDF oder Bild) | Implementiert | `BueroTests, BueroStudios_Ui` |
| CV-10 | Übersicht der Bewerbungen mit Status, Fristen (7 Tage), Nachfassen (14 Tage) und CSV | Implementiert | `BueroTests, BueroStudios_Ui` |
| CV-11 | Bewerbungsfoto einfügen, wechseln und entfernen (Knopf, Klick auf das Foto oder Ablegen) | Implementiert | `T0829a_Bewerbung, T0829aBewerbung_Ui` |
| CV-12 | Abschnitte ziehen, ausblenden, umbenennen und selbst anlegen; Stationen und Ausbildung ziehen oder „Neueste zuerst“ | Implementiert | `T0829a_Bewerbung, T0829aBewerbung_Ui` |
| CV-13 | Import aus JSON Resume oder LinkedIn-Export | In Arbeit | `T0829a_Bewerbung, T0829aBewerbung_Ui` |
| CV-14 | Englischer Lebenslauf: Überschriften, Sprachstufen, Zeiträume; eigene Texte übersetzt die Person selbst | Implementiert | `T0829a_Bewerbung, T0829aBewerbung_Ui` |
| CV-15 | Öffentliche Lebenslauf-Webseite zum Teilen per Link | Geplant | `–` |

0 von 15 Funktionen getestet.
