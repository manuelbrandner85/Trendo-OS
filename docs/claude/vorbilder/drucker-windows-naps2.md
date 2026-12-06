# Vorbild-Analyse Drucker & Scanner: Windows „Drucker & Scanner“, Windows-Druckerhilfe, NAPS2, VueScan (Clean-Room)

- Programme: „Drucker & Scanner“
- Vorbilder (Stand 06.12.2026, öffentliche Seiten gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Windows 11 „Drucker & Scanner“ | Warteschlange, Standarddrucker, Testseite, offline verwenden | Einstellungen, Hilfe | support.microsoft.com, 06.12.2026 |
| Windows-Druckerhilfe | Fehlerkatalog: offline, Warteschlange hängt, Spooler, Treiber | Hilfe-Artikel „Fix printer connection and printing problems“ | support.microsoft.com, 06.12.2026 |
| NAPS2 | WIA/TWAIN/eSCL-Scan, Seiten sortieren, drehen, als PDF speichern | Produktseite (kostenlos, offen) | naps2.com, 06.12.2026 |
| VueScan | viele Scanner, Zuschneiden, mehrseitige PDF | Startseite (Funktionsseite lieferte 404) | hamrick.com, 06.12.2026 |

- Gewählt: Windows „Drucker & Scanner“ samt Druckerhilfe für das Drucken, NAPS2 als Vorbild für den Scan-Ablauf (nur Bedienkonzept, kein Code).
- Kein fremder Code, keine fremden Grafiken oder Texte. Trendo-Stand aus Code und Tests (T-0821b).

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Drucker mit Zustand, Anschluss, Treiber und Warteschlange
- ✓ Standarddrucker nach Ja, mit Rückweg zum bisherigen
- ✓ Testseite nach Ja
- ✓ Hängenden Auftrag abbrechen nach Ja
- ✓ Fehlersuche: Warteschlange hängt (Fehler, blockiert, Eingriff nötig, älter als 15 Minuten), offline, Papier, Toner, kein Standard
- ✓ Scannen über WIA nach Ja, Seiten aufbereiten (Dokument, Graustufen, Foto), als PDF speichern
- ✓ Bilder als Seiten übernehmen (Original bleibt)
- ◐ Druckwarteschlange neu starten – braucht Verwalterrechte, Trendo nennt den Windows-Weg
- ✗ Texterkennung im Scan (gibt es im Studio „Dokumente scannen“), Duplex/Einzug, TWAIN
- ✗ Drucker hinzufügen oder Treiber installieren – bewusst nur in Windows

## Bedienkonzept
Druckerliste links, Drucker mit Warteschlange rechts; Ansichten Drucker, Scannen, Fehlersuche. Eine goldene Hauptaktion „Drucker lesen“. Kein Druck und kein Scan ohne Klick und Ja.

## Nächste Schritte
1. Einzug und Duplex bei WIA-Scannern
2. Texterkennung direkt nach dem Scan (Anbindung „Dokumente scannen“)
