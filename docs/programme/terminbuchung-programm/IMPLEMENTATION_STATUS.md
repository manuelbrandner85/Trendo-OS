# Terminbuchung – Umsetzungsstand

Studio: Terminbuchung (STUDIO-BOOKING-01) · Bereich: Business & Geld · Seite: `terminbuchung-programm` · Stand: 0.9.137 (Stand fbd489d)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| F01 | Termintypen | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: Termintyp anlegen prüft Eingaben, Dokument speichern und laden` |
| F02 | Wochen-Verfügbarkeit | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: freie Zeiten im Wochenplan, Vorlauf und Raster` |
| F03 | Ausnahmen | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: Ausnahmen (geschlossen oder eigene Zeiten) und Tagesgrenze` |
| F04 | Freie Zeiten mit Puffer | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: Puffer nach einer Buchung sperrt die Zeit davor und danach` |
| F05 | Abgleich mit eigenem Kalender | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: eigener Kalender belegt Zeiten, Bestätigen prüft erneut` |
| F06 | Buchungen verwalten | Getestet | `T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück` |
| F07 | Antwort als E-Mail-Entwurf | Getestet | `T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück` |
| F08 | Buchungsseite (HTML) | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: Buchungsseite ist eigenständig, Daten lesbar, Namen sicher maskiert` |
| F09 | Testserver nur auf diesem PC | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: Testserver lauscht nur auf 127.0.0.1, liefert die Seite und nimmt nichts an` |
| F10 | ICS-Export | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt` |
| F11 | ICS-Import | Getestet | `T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt` |
| F12 | KI-Termintyp | Getestet | `T-0820c STUDIO-BOOKING-01 Terminbuchung KI: „termintyp.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt den Typ an; Buchungen anlegen darf die KI nicht (KI ersetzt)` |

12 von 12 Funktionen getestet.
