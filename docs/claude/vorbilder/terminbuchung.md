# Vorbild-Analyse Terminbuchung: Calendly, Cal.com, Google-Terminplan, SimplyBook (Clean-Room)

- Programme: „Terminbuchung“
- Vorbilder: Calendly, Google Kalender „Terminplan“ (Konto nötig), SimplyBook.me (kostenpflichtig), Cal.com (AGPL – nur Bedienkonzept aus der öffentlichen Doku, kein Code) – Arbeitsweise aus öffentlicher Hilfe und Produktseiten
- Werkzeug: Funktionsumfang aus öffentlicher Doku und dem offenen Format iCalendar (RFC 5545). Kein fremder Code, keine fremden Grafiken oder Texte. Trendo-Stand aus Code und Tests (T-0820c), Stand 06.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Termintypen mit Dauer, Puffer vorher/nachher, Raster, Vorlauf, Tage im Voraus, Tagesgrenze, Ort
- ✓ Wochen-Verfügbarkeit mit mehreren Zeitfenstern je Tag
- ✓ Ausnahmen: Tag geschlossen oder eigene Zeiten
- ✓ Abgleich mit dem eigenen Kalender („E-Mails & Termine“), abschaltbar
- ✓ Buchungen eintragen, bestätigen (prüft erneut auf Überschneidung), absagen
- ✓ Antwort als E-Mail-Entwurf (auch .eml) – nichts wird verschickt
- ✓ Buchungsseite als eigenständige HTML-Datei; Anfrage kommt als ICS-Datei oder E-Mail-Entwurf zurück
- ✓ Testserver nur auf 127.0.0.1, endet mit dem Fenster
- ✓ ICS-Export und -Import (Anfragen werden Buchungen, fremde Termine belegen Zeit, Doppelte übersprungen)
- ✓ KI legt Termintypen an (Vorschau, Rückgängig); Buchungen legt die KI nie an
- ✗ Öffentliche Buchungsseite im Netz mit Live-Abgleich – braucht einen Server, nur nach Ja der Person
- ✗ Bezahlung bei der Buchung, Erinnerungs-SMS
- ✗ Mehrere Personen/Räume als Ressourcen

## Bedienkonzept
Termintypen und Verfügbarkeit links, freie Zeiten der Woche in der Mitte, Buchung rechts. Eine goldene Hauptaktion „Buchungsseite (HTML)“ (Export); „Bestätigen“ steht im Menüband unter „Buchung“. Die Buchungsseite veröffentlicht die Person selbst.

## Nächste Schritte
1. Mehrere Ressourcen (Personen, Räume) je Termintyp
2. Veröffentlichung der Buchungsseite über einen freigegebenen Weg (nur nach Ja)
