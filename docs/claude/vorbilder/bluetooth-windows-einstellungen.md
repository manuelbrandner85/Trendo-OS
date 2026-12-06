# Vorbild-Analyse Bluetooth: Windows-Einstellungen, Windows-Fehlerbehebung, Bluetooth Command Line Tools (Clean-Room)

- Programme: „Bluetooth“
- Vorbilder (Stand 06.12.2026, öffentliche Seiten gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Windows 11 „Bluetooth & Geräte“ | eigene und neue Geräte getrennt, Kopplung mit Abschluss-Schritt, Akku je Gerät | Hilfe-Artikel „Pair a Bluetooth device in Windows“ | support.microsoft.com, 06.12.2026 |
| Windows-Fehlerbehebung Bluetooth | feste Prüfreihenfolge: Funk an, Flugmodus, entfernen und neu koppeln, Treiber | Hilfe-Artikel „Fix Bluetooth problems in Windows“ | support.microsoft.com, 06.12.2026 |
| Bluetooth Command Line Tools | Geräte finden, koppeln, Dienste, alles skriptbar | Produktseite (Freeware, Stand 2012) | bluetoothinstaller.com, 06.12.2026 |

- Gewählt: Windows-Einstellungen mit der Windows-Fehlerbehebung – das kennen die Leute, und es ändert nur, was Windows ohne Verwalterrechte erlaubt.
- Werkzeug: Funktionsumfang aus öffentlicher Hilfe. Kein fremder Code, keine fremden Grafiken oder Texte. Trendo-Stand aus Code und Tests (T-0821b).

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Gekoppelte Geräte mit Art, Verbindung und Akku (wenn das Gerät ihn meldet)
- ✓ Sichtbare Geräte in der Nähe suchen
- ✓ Koppeln und Entkoppeln – erst Vorschau, dann „Ja, ausführen“
- ◐ Kopplung mit Zahl/PIN-Bestätigung: Trendo erkennt den Fall und schickt zum Windows-Weg (kein eigener Bestätigungsdialog)
- ✓ Fehlersuche in fester Reihenfolge wie die Windows-Hilfe (Funk, Dienst, gekoppelt, verbunden, Akku, Treiber, Abstand)
- ✓ Bluetooth-Seite der Windows-Einstellungen öffnen
- ✓ Geräteliste als CSV und JSON, Import aus Windows (`Get-PnpDevice | Export-Csv`)
- ✗ Bluetooth ein- und ausschalten, Treiber tauschen – bewusst nur in Windows
- ✗ Dateien per Bluetooth senden – gibt es im Studio „Handy“

## Bedienkonzept
Geräteliste links, Gerät rechts mit Kennzahlen. Eine goldene Hauptaktion „Geräte lesen“. Eingriffe zeigen eine Plan-Karte mit Schritten, Rückweg und Windows-Weg.

## Nächste Schritte
1. Eigener Bestätigungsdialog für Zahl/PIN (WinRT Custom Pairing)
2. Akku-Verlauf je Gerät
