# Terminbuchung – Anforderungen (Clean-Room)

Freigabe: Paket T-0820c „Kunden & Reichweite“ (Paket-Brief 0820, 06.12.2026). Id `STUDIO-BOOKING-01`, Programm „Terminbuchung“.

## Vorbilder (nur Verhalten und Bedienung, kein Code, keine Grafiken)

| Vorbild | Warum | Lizenz / Zugang | Quelle (Stand 06.12.2026) |
|---|---|---|---|
| Calendly | Termintypen mit Dauer, Puffer, Vorlauf, Tagesgrenze | proprietär, Konto | calendly.com, Hilfe-Center |
| Google Kalender „Terminplan“ | Verfügbarkeit je Wochentag, Abgleich mit eigenem Kalender | proprietär, Konto | support.google.com/calendar |
| Cal.com | Ausnahmen, Buchungsseite | AGPL – nur Bedienkonzept aus der Doku, kein Code | cal.com/docs |
| SimplyBook.me | Bestätigen/Absagen durch den Anbieter | proprietär, Konto | simplybook.me |
| iCalendar RFC 5545 | Austauschformat für Anfragen und Termine | offener Standard | rfc-editor.org/rfc/rfc5545 |

## Anforderungen

| ID | Funktion | Erwartetes Verhalten | Prüfung | Stufe |
|---|---|---|---|---|
| BK-01 | Plan als Daten | Termintypen, Wochenzeiten, Ausnahmen, Buchungen als JSON speicherbar und ladbar; Eingaben geprüft | Core `T0820c_Termine` | 1 |
| BK-02 | Freie Zeiten | Raster, Vorlauf, Tage im Voraus, Tagesgrenze; Termin samt Puffer schneidet keine Belegung | Core `T0820c_Termine` | 1 |
| BK-03 | Ausnahmen | Tag geschlossen oder eigene Zeiten mit Grund | Core `T0820c_Termine` | 1 |
| BK-04 | Eigener Kalender | Termine aus „E-Mails & Termine“ belegen Zeit (abschaltbar); Bestätigen prüft erneut | Core `T0820c_Termine`, UI `T0820cKunden_Ui` | 1 |
| BK-05 | Bestätigen/Absagen | Bestätigen trägt in den Kalender ein; Absagen gibt die Zeit frei | UI `T0820cKunden_Ui` | 1 |
| BK-06 | E-Mail-Entwurf | Entwurf in „E-Mails & Termine“ und als .eml – nichts wird verschickt | UI `T0820cKunden_Ui` (.eml über MailCenter gelesen) | 1 |
| BK-07 | Buchungsseite | eine HTML-Datei ohne fremde Dateien, Namen sicher maskiert; Anfrage als ICS oder mailto | Core `T0820c_Termine` | 1 |
| BK-08 | Testserver | nur 127.0.0.1, nur GET, endet mit dem Fenster | Core `T0820c_Termine`, UI `T0820cKunden_Ui` | 1 |
| BK-09 | ICS | Export liest sich zurück; Import: Anfragen werden Buchungen, fremde Termine belegen Zeit, Doppelte übersprungen | Core `T0820c_Termine` | 1 |
| BK-10 | KI-Termintyp | „termintyp.anlegen“ mit Vorschau und Rückgängig; Buchungen legt die KI nie an | UI `T0820cKunden_Ui` (KI ersetzt) und Echtlauf lokale KI | 1 |

## Nicht gebaut (nächste Schritte)
- Öffentliche Buchungsseite mit Live-Abgleich (Server, nur nach Ja), Bezahlung, SMS-Erinnerung
- Mehrere Ressourcen (Personen, Räume)
