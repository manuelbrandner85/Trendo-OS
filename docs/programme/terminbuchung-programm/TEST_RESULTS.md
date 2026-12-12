# Terminbuchung – Testergebnisse

Studio: Terminbuchung (STUDIO-BOOKING-01) · Bereich: Business & Geld · Seite: `terminbuchung-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Lauf: `api.trx, gruppe-1.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, kern.trx`

Bestanden 25 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) ECHT: lokale KI (Ollama) – Beitrag entwerfen, Bildtext schreiben, Termintyp anlegen in den offenen Dokumenten (nur mit TRENDO_T0820C_ECHT) | übersprungen |
| T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) Stufe Einfach: je Studio genau eine goldene Hauptaktion, Kernbedienung sichtbar | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Auftrag außerhalb des Studios: Termin, Dauer und Zeiten → Buchungsseite (HTML) im Projekt, ohne Veröffentlichung | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Sonntagabend ist die Woche voll vorbei – Hinweis nennt die nächste freie Zeit, Knopf springt in die Woche mit freien Zeiten | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Testserver endet mit dem Fenster | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung KI: „termintyp.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt den Typ an; Buchungen anlegen darf die KI nicht (KI ersetzt) | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Ausnahmen (geschlossen oder eigene Zeiten) und Tagesgrenze | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Buchungsseite ist eigenständig, Daten lesbar, Namen sicher maskiert | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Puffer nach einer Buchung sperrt die Zeit davor und danach | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Termintyp anlegen prüft Eingaben, Dokument speichern und laden | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Testserver lauscht nur auf 127.0.0.1, liefert die Seite und nimmt nichts an | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: eigener Kalender belegt Zeiten, Bestätigen prüft erneut | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: freie Zeiten im Wochenplan, Vorlauf und Raster | ✓ bestanden |
| T-0820k K2/K9 (UI): X-Zähler sagt „gewichtet“, Terminbuchung spricht von „Probe-Ansicht“ und „Kalenderdatei“, Platzhalter widerspruchsfrei, Beschriftungen umbrechen | ✓ bestanden |
| T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche | ✓ bestanden |
| T-0823i Terminbuchung: Claude sieht die Tage mit Namen und kann einen anderen Tag wählen | ✓ bestanden |
| T-0823i Terminbuchung: an jedem Wochentag höchstens 40 Knöpfe in „Einfach“ (feste Uhr) | ✓ bestanden |
| T-0823i Terminbuchung: anderen Tag wählen, letzte Zeit des Tages nehmen, Buchung eintragen – als Knopf und aus der Liste | ✓ bestanden |
| T-0823i Terminbuchung: jede freie Zeit der Woche bleibt wählbar – Tag für Tag genau die Zeiten des Fachkerns, auch bei 5-Minuten-Raster | ✓ bestanden |
| T-0823k 20: Außer im Videoschnitt verdeckt der erste Schritt in keinem Programm Knöpfe oder Felder des leeren Dokuments (1600 × 1000, Einfach, ganzes Fenster) | ✓ bestanden |
| T-0823k 20: Der erste Schritt liegt als Streifen über der Woche und verdeckt nichts | ✓ bestanden |
| T-0823k 20: Im normalen Fenster mit Knopfleiste nimmt der Streifen höchstens 110 px und höchstens ein Viertel der Arbeitsfläche – in allen Programmen mit Streifen | ✓ bestanden |
| T-0823k 27: In der Zeitenliste wandern die Pfeiltasten, Enter übernimmt, Esc und Weggehen lassen alles beim Alten; auch aufgeklappt | ✓ bestanden |
| T-0823k 27: „1 freie Zeit“ in der Einzahl; ein voller Tag ist per Taste erreichbar, Vorleser und Anzeige nennen das Belegte | ✓ bestanden |
