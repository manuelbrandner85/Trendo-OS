# Verträge-Ordner – Testplan

Studio: Verträge-Ordner (STUDIO-CONTRACTS-01) · Bereich: Arbeiten & Büro · Seite: `vertraege-programm` · Stand: 0.9.154 (Stand 8272234)

34 Tests sprechen dieses Programm an.

- Arbeiten & Büro A: alle drei Studios haben eine eigene Seite und öffnen ihre Vorlagen
- STUDIO-CONTRACTS-01 Adapter: spätestes Kündigungsdatum mit Ampel und Kosten – ohne Nebenwirkung, Pflichtfeld Beginn
- T-0705 Absturz in allen sieben Büro-Studios: Änderung per Klick, Sicherungstakt (≤ 20 s), Fenster stirbt ohne Speichern – das neue Fenster bietet „Wiederherstellen“ an und bringt jede Änderung zurück
- T-0705 Echtlauf Karten und Verträge: Druck-PDF der Karte und Kündigungsschreiben – qpdf prüft, LibreOffice öffnet beide; Kalenderdatei mit Erinnerung protokolliert
- T-0705 Formulare, Verträge, Bewerbung, Karten: Datei auf die Arbeitsfläche ziehen öffnet bzw. hängt an; Rechtsklick am Vertrag schreibt die Kündigung als PDF
- T-0705 Klick bis Datei – Verträge: leerer Ordner, „Ersten Vertrag eintragen“, Felder getippt, Erinnerung als Kalenderdatei mit Alarm und Kündigung als PDF
- T-0829e Verträge: Barrierefreiheit und Aussehen in jedem Bedienstil, dunkel und hell
- T-0829e Verträge: Dokument auf fremdem Netzrechner wird nie von selbst angesprochen – klare Meldung, erst „Zugriff erlauben“ oder eigene Auswahl gibt es frei
- T-0829e Verträge: Dokument in den Ordner kopieren – Original bleibt, Vertrag zeigt auf die Kopie; die Auswahl gilt für den Vertrag, bei dem sie geöffnet wurde
- T-0829e Verträge: Kalender zeigt letzten Kündigungstag, Ende und Zahltage am richtigen Tag; blättern und Eintrag anklicken
- T-0829e Verträge: Kosten je Monat und Jahr stimmen mit der Rechnung überein, Jahr und Monat lassen sich wählen
- T-0829e Verträge: Kündigung zum Quartalsende wählbar; verstrichene Frist wird gesagt; gekündigt, Datum ändern, zurücknehmen
- T-0829e Verträge: Suche und Kategorie filtern Liste und Zeitstrahl, das Suchfeld behält den Cursor; 400 Verträge öffnen zügig und nur 150 Zeilen werden gebaut
- T-0829e Verträge: Zeitstrahl – Klick und Pfeiltasten wählen den Vertrag, die Raute steht am letzten Kündigungstag
- T-0829e Verträge: alte und beschädigte Ordner öffnen ohne Absturz; unbekannte Fassung verliert keinen Vertrag
- T-0829e Verträge: erster Klick nach dem Schreiben wirkt (Zeile, Monat, Kalender) und das Geschriebene steht im richtigen Vertrag
- T-0829e Verträge: leerer Ordner ist schon die echte Arbeitsfläche; ein Klick legt den ersten Vertrag an
- T-0829e Verträge: offenes Feld geht auf keinem Weg verloren – Strg+S, Autosichern, Export, Dokumentwechsel, Strg+W; Rückgängig und Wiederholen
- T-0829e Verträge: schmales Programmfenster – Bereiche wechseln über Reiter, nichts ragt heraus, alles bleibt erreichbar
- T-0829e Verträge: unverständliche Eingaben werden gemeldet und ändern nichts; nach der Korrektur verschwindet die Meldung
- T-0829e2 B3: was eine PDF verliert oder behält, steht vor dem Ausführen im Fenster und danach in der Meldung – passend zum Werkzeug
- T-0829e2 B3: „Trendo PDF“ nennt nach Zusammenfügen, Auswählen und Teilen, was nicht übernommen wurde
- T-0829e2 B4 PDF-Werkstatt: Claude trägt weder Eingabedateien noch Ergebnisse ein und gibt keinen Netzzugriff frei; Ausführen und Einstellungen gehen weiter
- T-0829e2 B4 Verträge: Claude trägt keine Dokumentpfade ein und gibt keinen Netzzugriff frei, auch wenn die Zustimmung immer Ja sagt; andere Angaben darf es ändern
- T-0829e2 Verträge: ein offener Briefentwurf wird nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen
- T-0829e2 W2: hält PDFium eine Datei fest, bleiben „Trendo PDF“ und die PDF-Werkstatt bedienbar und sagen, worauf sie warten; danach erscheint die Seite von selbst
- T-0829e2 W5: kaputte Datei mitten in der Liste – die Meldung nennt genau sie und wird nie zum allgemeinen Programmfehler
- T-0829e2 W6: Vertragsordner mit falsch gefülltem Wert wird nicht leer geöffnet und nicht überschrieben; mehr als 2.000 Verträge bleiben vollständig
- T-0829e2 W8: Liste und Vertragsangaben sagen, dass die Kündigung bis zum Termin beim Anbieter sein muss
- T-0829e2: Anmerkung auf einer ausgeblendeten Ebene kommt beim Schwärzen nicht ins Seitenbild, die sichtbare daneben schon
- T-0829e2: in schmalen Fenstern bleiben „Speichern“ und das Hauptmenü ganz sichtbar, in jedem Bedienstil
- T-0829e2: „Verkleinern“ und jedes andere Werkzeug melden sich ohne doppelten Punkt
- T-0829e4 Bewerbung: ein offener Briefentwurf wird beim Übergeben nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen
- Verträge: Liste mit Ampel und Kosten, Vertrag wählen und Frist ändern, Erinnerungen als Kalenderdatei, Kündigung an „Briefe schreiben“, als gekündigt markieren
