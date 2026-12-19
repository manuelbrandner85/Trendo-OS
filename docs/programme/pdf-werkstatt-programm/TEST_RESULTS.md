# PDF-Werkstatt – Testergebnisse

Studio: PDF-Werkstatt (STUDIO-PDFTOOLS-01) · Bereich: Arbeiten & Büro · Seite: `pdf-werkstatt-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 62 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Großprojekt Ende-zu-Ende: Karte → Bücher schreiben → Druck-PDF zurück, nächste Karte → PDF-Werkstatt mit dieser PDF → Seitenzahlen-PDF zurück, mit Vorschau und Prüfsumme | ✓ bestanden |
| PDF-Werkstatt: eigene Seite im Studio, Werkzeugleiste mit allen Werkzeugen, Vorlage wählt das Werkzeug | ✓ bestanden |
| PW-01 UI: zwei PDFs hinzufügen, Reihenfolge tauschen, „Ausführen“ fügt zusammen; Ergebnis öffnet in Trendo PDF; Originale unverändert | ✓ bestanden |
| PW-01/03 UI: Teilen nach Bereichen und Bilder zu PDF über die Werkstatt | ✓ bestanden |
| PW-02 UI: Seiten ordnen – Seite anklicken, drehen, Seite löschen, nach vorn; Ergebnis hat die neue Folge | ✓ bestanden |
| PW-04 UI: Komprimieren mit JPEG (SkiaSharp) – gemessen kleiner, Bild als JPEG gespeichert, Meldung nennt vorher/nachher | ✓ bestanden |
| PW-05/06/07/08 UI: Stapel – Wasserzeichen und Seitenzahlen für jede Datei, Metadaten entfernen, Passwort setzen und mit Passwort entfernen | ✓ bestanden |
| PW-09 UI: Schwärzen per Maus – Balken ziehen, Ausführen; der Text unter dem Balken ist in der Ergebnisdatei nicht mehr lesbar | ✓ bestanden |
| PW-10 UI: Zwei PDFs vergleichen – Unterschiede mit Seitenangabe in der Arbeitsfläche und als Textdatei | ✓ bestanden |
| STUDIO-PDFTOOLS-01 Adapter: Arbeitsauftrag mit aufgelösten Seiten, Pflichtfeld Aktion, falsche Seitenangabe wird gemeldet | ✓ bestanden |
| T-0705 Absturz in allen sieben Büro-Studios: Änderung per Klick, Sicherungstakt (≤ 20 s), Fenster stirbt ohne Speichern – das neue Fenster bietet „Wiederherstellen“ an und bringt jede Änderung zurück | ✓ bestanden |
| T-0705 Echtlauf PDF-Werkstatt: LibreOffice-PDF (3 Seiten) ablegen, Seite 3 nach vorn ziehen, drehen, Seite löschen, Ausführen – qpdf prüft Struktur, Seitenzahl und Drehung, LibreOffice öffnet das Ergebnis | übersprungen |
| T-0705 Klick bis Datei – PDF-Werkstatt: leere Liste, „Dateien hinzufügen …“, Ausführen fügt zusammen; Ergebnis hat alle Seiten in Reihenfolge | ✓ bestanden |
| T-0705 PDF-Werkstatt: PDFs aus dem Explorer auf den ersten Schritt ziehen, Seite 4 mit der Maus an den Anfang ziehen, Rechtsklick „Nach rechts drehen“ und „Seite löschen“; Ausführen schreibt genau diese Reihenfolge | ✓ bestanden |
| T-0774 (PW-12): zwei KI-Teilläufe „alle n Seiten“ nacheinander, dann Rückgängig des zweiten – die Dateien des ersten Laufs bleiben unverändert liegen | ✓ bestanden |
| T-0774 2. Gegenprüfung H1: gesperrte Stelle „folder“ auch mit Leerzeichen, Tab und anderer Groß-/Kleinschreibung – abgelehnt, nichts geschrieben | ✓ bestanden |
| T-0774 2. Gegenprüfung M1: Fehler beim Übernehmen – eine fremde Datei, die währenddessen im Ergebnis-Ordner entsteht, bleibt liegen; nur eigene Dateien werden beiseitegelegt | ✓ bestanden |
| T-0774 2. Gegenprüfung N1: Rückgängig mit gesperrter KI-Datei wirft nicht – Schritt zurückgenommen, Meldung im Programm | ✓ bestanden |
| T-0774 2. Gegenprüfung N2: „pdf.ausfuehren“ ohne Werkzeug nach „tool=passwort“ fällt nicht still weg – deutlicher Fehler | ✓ bestanden |
| T-0774 3. Gegenprüfung M-a: Regel-Plan ohne KI mit unverstandenem Teil – Hinweis „Nicht verstanden und ausgelassen“, Ausführung läuft weiter bis zur PDF | ✓ bestanden |
| T-0774 3. Gegenprüfung M-b: Auswahlwerte ohne Rücksicht auf Groß-/Kleinschreibung („Komprimieren“, „Zusammenfügen“, „Dokument“) – zugeordnet statt Abbruch | ✓ bestanden |
| T-0774 3. Gegenprüfung N-a/N-b: Teilen meldet jedes Teil vor dem Schreiben; scheitert der Lauf, bleibt kein leerer, selbst angelegter „-teile“-Ordner zurück | ✓ bestanden |
| T-0774 Dokumente scannen: KI-Aktion „Fotos → PDF“ – Klick → Vorschau → Ja → PDF „Datum Titel.pdf“ mit 2 Seiten, EIN Rückgängig-Schritt, Rückgängig legt die PDF beiseite (KI ersetzt) | ✓ bestanden |
| T-0774 Dokumente scannen: der Knopf heißt ehrlich „Hinweis: Papier-Scanner“ (kein Scanner angeschlossen) und gibt weiter den Weg über Fotos an | ✓ bestanden |
| T-0774 ECHT: lokale KI (Ollama) – PDF-Werkstatt „Seiten 1–3 heraus“ und Scannen „Fotos → PDF“ im offenen Programm, echte PDFs, Rückgängig (nur mit TRENDO_T0774_ECHT) | übersprungen |
| T-0774 Gegenprüfung 1: zwei Fachaktionen („1-2“, dann „4-5“) oder „dokument.setzen“ danach – deutlicher Fehler, keine Datei, Dokument unverändert | ✓ bestanden |
| T-0774 Gegenprüfung 2: KI-Plan mit Werkzeug „Passwort“ (entfernen) – abgelehnt, keine entsperrte Kopie | ✓ bestanden |
| T-0774 Gegenprüfung 3: Vorschau-Zurückrollen bewegt keine KI-Datei – nach „Ergebnisliste leeren“ und neuer Vorschau mit „Nein“ liegt die PDF noch da | ✓ bestanden |
| T-0774 Gegenprüfung 4: KI setzt keinen Ablage-Ordner (absolut/UNC) für Scans – abgelehnt, keine PDF außerhalb | ✓ bestanden |
| T-0774 Gegenprüfung 5: Fehler beim Übernehmen (zweite PDF kaputt) – schon geschriebene Dateien werden zurückgenommen, Dokument unverändert | ✓ bestanden |
| T-0774 Gegenprüfung 6: Wiederholen bei belegtem Namen trifft keine fremde Datei – Meldung, beiseitegelegte Fassung bleibt | ✓ bestanden |
| T-0774 Gegenprüfung 8–10: „3 bis Ende“ → 3-z, Unbekanntes gemeldet; nach „Nein“ keine Meldung stehen; Regel-Planer setzt Modus „foto“ nicht ungefragt | ✓ bestanden |
| T-0774 PDF-Werkstatt: falsche Seiten („Seite 9“ bei 5 Seiten) – Fehler schon in der Vorschau, keine Datei, Dokument unverändert (KI ersetzt) | ✓ bestanden |
| T-0774 PDF-Werkstatt: „Seiten 1–3 heraus“ – Klick → KI-Plan → Vorschau ohne Datei → Ja → neue PDF mit 3 Seiten, EIN Rückgängig-Schritt, Rückgängig/Wiederholen bringen die Datei mit (KI ersetzt) | ✓ bestanden |
| T-0829e PDF-Start: zuletzt geöffnete PDFs im Netz stehen mit Namen da, ohne angesprochen zu werden | ✓ bestanden |
| T-0829e PDF-Werkstatt: 600 Seiten – nur der sichtbare Ausschnitt wird gebaut und gezeichnet, Rollen zeichnet nach, Ende ist erreichbar | ✓ bestanden |
| T-0829e PDF-Werkstatt: Arbeit im Hintergrund – Oberfläche bleibt bedienbar, Abbrechen wirkt sofort und lässt nichts liegen | ✓ bestanden |
| T-0829e PDF-Werkstatt: Barrierefreiheit und Aussehen in jedem Bedienstil, dunkel und hell, groß und klein | ✓ bestanden |
| T-0829e PDF-Werkstatt: Datei auf fremdem Netzrechner aus einem gespeicherten Dokument wird nicht angesprochen – Meldung in der Liste und bei „Ausführen“, nichts verschwindet | ✓ bestanden |
| T-0829e PDF-Werkstatt: Drehen, Löschen und Ziehen im Raster gelten für Zusammenfügen; Originale unverändert, neue Datei; Rückgängig und Wiederholen | ✓ bestanden |
| T-0829e PDF-Werkstatt: Tastatur – Pfeile, Leertaste, Umschalt, Strg+A, Entf; Fokus bleibt im Raster | ✓ bestanden |
| T-0829e PDF-Werkstatt: Teilen zeigt die Teile im Raster, „Hier trennen“ setzt den Schnitt; geteilt wird, was im Raster steht | ✓ bestanden |
| T-0829e PDF-Werkstatt: Umordnen der Dateien behält Drehungen und Löschungen; Entfernen nimmt nur die Seiten dieser Datei | ✓ bestanden |
| T-0829e PDF-Werkstatt: alte und beschädigte Dokumente öffnen; leere Seitenübersicht lässt sich aufbauen; unmögliche Seiten und Balken stören nicht | ✓ bestanden |
| T-0829e PDF-Werkstatt: geschützt, kaputt, leer und zu groß – verständlich gemeldet, nichts friert ein, der Rest geht weiter | ✓ bestanden |
| T-0829e PDF-Werkstatt: große Vorschau blättert, Doppelklick öffnet die Seite groß, zurück zur Übersicht; Zoom ändert die Kacheln | ✓ bestanden |
| T-0829e PDF-Werkstatt: offenes Feld geht auf keinem Weg verloren – Strg+S, Autosichern, Ausführen, Export, Werkzeugwechsel, Dokumentwechsel, Strg+W | ✓ bestanden |
| T-0829e PDF-Werkstatt: ohne Datei Startseite mit Ablagefläche und allen Werkzeugen, meldet ihre Arbeitsfläche selbst; Kachel wählt das Werkzeug | ✓ bestanden |
| T-0829e PDF-Werkstatt: trifft ein Ergebnis ein, während jemand schreibt, bleiben Feld, Text und Cursor stehen | ✓ bestanden |
| T-0829e PDF-Werkstatt: zwei Dokumente – Ergebnis, Meldung, Auswahl und Passwort bleiben beim richtigen; Schließen während der Arbeit meldet keinen Erfolg | ✓ bestanden |
| T-0829e2 B3: was eine PDF verliert oder behält, steht vor dem Ausführen im Fenster und danach in der Meldung – passend zum Werkzeug | ✓ bestanden |
| T-0829e2 B3: „Trendo PDF“ nennt nach Zusammenfügen, Auswählen und Teilen, was nicht übernommen wurde | ✓ bestanden |
| T-0829e2 B4 PDF-Werkstatt: Claude trägt weder Eingabedateien noch Ergebnisse ein und gibt keinen Netzzugriff frei; Ausführen und Einstellungen gehen weiter | ✓ bestanden |
| T-0829e2 B4 Verträge: Claude trägt keine Dokumentpfade ein und gibt keinen Netzzugriff frei, auch wenn die Zustimmung immer Ja sagt; andere Angaben darf es ändern | ✓ bestanden |
| T-0829e2 Verträge: ein offener Briefentwurf wird nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen | ✓ bestanden |
| T-0829e2 W2: hält PDFium eine Datei fest, bleiben „Trendo PDF“ und die PDF-Werkstatt bedienbar und sagen, worauf sie warten; danach erscheint die Seite von selbst | ✓ bestanden |
| T-0829e2 W5: kaputte Datei mitten in der Liste – die Meldung nennt genau sie und wird nie zum allgemeinen Programmfehler | ✓ bestanden |
| T-0829e2 W6: Vertragsordner mit falsch gefülltem Wert wird nicht leer geöffnet und nicht überschrieben; mehr als 2.000 Verträge bleiben vollständig | ✓ bestanden |
| T-0829e2 W8: Liste und Vertragsangaben sagen, dass die Kündigung bis zum Termin beim Anbieter sein muss | ✓ bestanden |
| T-0829e2: Anmerkung auf einer ausgeblendeten Ebene kommt beim Schwärzen nicht ins Seitenbild, die sichtbare daneben schon | ✓ bestanden |
| T-0829e2: in schmalen Fenstern bleiben „Speichern“ und das Hauptmenü ganz sichtbar, in jedem Bedienstil | ✓ bestanden |
| T-0829e2: „Verkleinern“ und jedes andere Werkzeug melden sich ohne doppelten Punkt | ✓ bestanden |
| T-0829e4 Bewerbung: ein offener Briefentwurf wird beim Übergeben nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen | ✓ bestanden |
| T-0830c KI-Leiste: „Schließen“ steht immer oben rechts im sichtbaren Teil, auch nach einem langen Plan in einem niedrigen Fenster, und schließt | ✓ bestanden |
