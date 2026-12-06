# Terminbuchung – Testergebnisse

Studio: Terminbuchung (STUDIO-BOOKING-01) · Bereich: Business & Geld · Seite: `terminbuchung-programm` · Stand: 0.9.138

Lauf: `api.trx, app-gruppe-1.trx, app-gruppe-2.trx, app-gruppe-3.trx, kern.trx`

Bestanden 16 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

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
