# Vorhaben – Testergebnisse

Studio: Neues Projekt starten (X-11) · Bereich: Arbeiten & Büro · Seite: `vorhaben` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 10 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0308: Gantt – Balken ziehen verschiebt um Tage, Kante ziehen verlängert, Punkt auf anderen Balken = Abhängigkeit mit Nachrücken, Rückgängig, Beginn/Ende/„kommt nach“ im Feld | ✓ bestanden |
| T-0717 Vorhaben: Zeitplan – Rückgängig/Wiederholen der Hülle (vorher eigener Stapel ohne Wiederholen) über mehrere Schritte, gespeichert nach dem Schließen | ✓ bestanden |
| T-0725 Echtlauf Neues Projekt: LibreOffice Calc öffnet die Schritte-CSV (Semikolon, UTF-8), Ical.Net liest die Kalenderdatei; Messwerte: LibreOffice öffnet das Diagramm-PNG | übersprungen |
| T-0725 Neues Projekt: Beispiel-Vorhaben → „Schritte als Tabelle (.csv)“ und „Zeitplan als Kalenderdatei (.ics)“ landen in der Mappe; Ical.Net liest jeden Schritt mit Zeitraum | ✓ bestanden |
| T-0814 E2E Kreativ-Suite: Mappe umbenennen – Nein: Ordner byte-gleich (alter Name); Ja: genau diese Mappe heißt neu; Karte nennt alten und neuen Namen | ✓ bestanden |
| Vorhaben: „Beispiel ansehen“ legt ein Beispielprojekt an und öffnet den Planer mit Übersicht, Liste, Tafel, Zeitplan, Dateien | ✓ bestanden |
| Vorhaben: „In den Kalender“ trägt die Fälligkeiten ein, zweites Mal ohne Doppelte, erledigter Schritt verschwindet wieder aus dem Kalender | ✓ bestanden |
| X-11 (UI): Vorhaben anlegen, Schritt abhaken, Fortschritt steigt | ✓ bestanden |
| X-11 F1/F2/U1/U2: Vorhaben mit Ring, Kanban verschieben, Zeitplan mit Meilenstein, Dateien des Vorhabens | ✓ bestanden |
| X-11 F1/U1: Vorhaben mit Startdatum – Fälligkeiten, Meilenstein, Kanban-Zustände, alte Listen lesbar | ✓ bestanden |
| X-11: Jedes Vorhaben legt Ordner, Startdateien und Schrittliste an; Abhaken und Fortschritt | ✓ bestanden |
