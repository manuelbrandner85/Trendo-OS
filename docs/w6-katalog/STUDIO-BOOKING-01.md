# STUDIO-BOOKING-01 Terminbuchung – Funktionskatalog

Katalog-Status: **APPROVED** – Umfang aus dem freigegebenen Paket T-0820c „Kunden & Reichweite“ (Paket-Brief 0820, 06.12.2026). Anzahl: 12.
Grenze (ehrlich): Die Buchungsseite ist eine einzelne HTML-Datei. Kundinnen und Kunden erreichen sie erst, wenn die Person sie selbst veröffentlicht (nach ihrem Ja). Der Testserver lauscht nur auf 127.0.0.1. Anfragen kommen als ICS-Datei oder E-Mail zurück; Trendo verschickt nichts.
Vorbild-Recherche (Clean-Room, nur Arbeitsweise): [docs/claude/vorbilder/terminbuchung.md](../claude/vorbilder/terminbuchung.md) · Anforderungen: [docs/nachbau/terminbuchung/anforderungen.md](../nachbau/terminbuchung/anforderungen.md)

| Nr | Funktion | Beschreibung | Stand | Test |
|---|---|---|---|---|
| F01 | Termintypen | Name, Dauer, Puffer vorher/nachher, Raster, Vorlauf, Tage im Voraus, Tagesgrenze, Ort | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: Termintyp anlegen prüft Eingaben, Dokument speichern und laden` |
| F02 | Wochen-Verfügbarkeit | Zeitfenster je Wochentag („09:00-12:00, 13:00-17:00“) | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: freie Zeiten im Wochenplan, Vorlauf und Raster` |
| F03 | Ausnahmen | Tag geschlossen oder eigene Zeiten mit Grund | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: Ausnahmen (geschlossen oder eigene Zeiten) und Tagesgrenze` |
| F04 | Freie Zeiten mit Puffer | Termin samt Puffer darf keine Belegung schneiden | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: Puffer nach einer Buchung sperrt die Zeit davor und danach` |
| F05 | Abgleich mit eigenem Kalender | Termine aus „E-Mails & Termine“ zählen als belegt (abschaltbar) | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: eigener Kalender belegt Zeiten, Bestätigen prüft erneut` |
| F06 | Buchungen verwalten | Eintragen per Klick auf freie Zeit, bestätigen (prüft erneut, trägt in den Kalender ein), absagen | gebaut | `T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück` |
| F07 | Antwort als E-Mail-Entwurf | Entwurf in „E-Mails & Termine“ und als .eml – nichts wird verschickt | gebaut | `T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück` |
| F08 | Buchungsseite (HTML) | Eigenständige Datei ohne fremde Dateien; Anfrage als ICS-Datei oder E-Mail-Entwurf (mailto) | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: Buchungsseite ist eigenständig, Daten lesbar, Namen sicher maskiert` |
| F09 | Testserver nur auf diesem PC | 127.0.0.1, Port frei gewählt, nur GET, endet mit dem Fenster | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: Testserver lauscht nur auf 127.0.0.1, liefert die Seite und nimmt nichts an` |
| F10 | ICS-Export | Alle nicht abgesagten Buchungen | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt` |
| F11 | ICS-Import | Anfragen der Buchungsseite werden Buchungen, andere Termine belegte Zeiten, Doppelte übersprungen | gebaut | `T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt` |
| F12 | KI-Termintyp | „termintyp.anlegen“: Vorschau und Rückgängig; Buchungen legt die KI nie an | gebaut | `T-0820c STUDIO-BOOKING-01 Terminbuchung KI: „termintyp.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt den Typ an; Buchungen anlegen darf die KI nicht (KI ersetzt)` |
