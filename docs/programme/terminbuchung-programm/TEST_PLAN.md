# Terminbuchung – Testplan

Studio: Terminbuchung (STUDIO-BOOKING-01) · Bereich: Business & Geld · Seite: `terminbuchung-programm` · Stand: 0.9.137 (Stand fbd489d)

15 Tests sprechen dieses Programm an.

- T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) ECHT: lokale KI (Ollama) – Beitrag entwerfen, Bildtext schreiben, Termintyp anlegen in den offenen Dokumenten (nur mit TRENDO_T0820C_ECHT)
- T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) Stufe Einfach: je Studio genau eine goldene Hauptaktion, Kernbedienung sichtbar
- T-0820c STUDIO-BOOKING-01 Auftrag außerhalb des Studios: Termin, Dauer und Zeiten → Buchungsseite (HTML) im Projekt, ohne Veröffentlichung
- T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Sonntagabend ist die Woche voll vorbei – Hinweis nennt die nächste freie Zeit, Knopf springt in die Woche mit freien Zeiten
- T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Testserver endet mit dem Fenster
- T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück
- T-0820c STUDIO-BOOKING-01 Terminbuchung KI: „termintyp.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt den Typ an; Buchungen anlegen darf die KI nicht (KI ersetzt)
- T-0820c STUDIO-BOOKING-01 Termine: Ausnahmen (geschlossen oder eigene Zeiten) und Tagesgrenze
- T-0820c STUDIO-BOOKING-01 Termine: Buchungsseite ist eigenständig, Daten lesbar, Namen sicher maskiert
- T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt
- T-0820c STUDIO-BOOKING-01 Termine: Puffer nach einer Buchung sperrt die Zeit davor und danach
- T-0820c STUDIO-BOOKING-01 Termine: Termintyp anlegen prüft Eingaben, Dokument speichern und laden
- T-0820c STUDIO-BOOKING-01 Termine: Testserver lauscht nur auf 127.0.0.1, liefert die Seite und nimmt nichts an
- T-0820c STUDIO-BOOKING-01 Termine: eigener Kalender belegt Zeiten, Bestätigen prüft erneut
- T-0820c STUDIO-BOOKING-01 Termine: freie Zeiten im Wochenplan, Vorlauf und Raster
