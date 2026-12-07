# Vorbild-Analyse Netzwerk planen: NetBox, draw.io, Subnetz-Rechner (Clean-Room)

- Programme: „Netzwerk planen“
- Vorbilder (Stand 07.12.2026):

| Kandidat | Was ihn ausmacht | Beobachtet über | Quelle |
|---|---|---|---|
| NetBox | Adressverwaltung, Geräte, Kabel mit Ports, quelloffen | Dokumentation | netboxlabs.com/docs (IPAM, devices-cabling), 07.12.2026 |
| draw.io | freie Zeichenfläche für Netzpläne | nur als Vergleich genannt, Seite nicht ausgewertet | drawio.com |
| Subnetz-Rechner im Browser | Netz, Maske, Bereich auf einen Blick | allgemein bekannte Funktion, gerechnet nach RFC | RFC 3021 und RFC 4291 gelesen, 07.12.2026 |

- Gewählt: NetBox für Adressen und Kabel, die Zeichenfläche wie in einem Zeichenprogramm.
- Bewusst anders: Reine Planung: Trendo sucht nichts im Netz und richtet nichts ein. Kein Code und keine Symbole übernommen.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Zeichenfläche mit Ports und Kabeln
- ✓ IPv4, IPv6, VLAN, Adressplan
- ✓ Prüfung von Adressen, Ports, Kabeln, PoE
- ✓ Material, SVG, PDF, CSV
- ◐ Einlesen: Geräteliste ja, Kabel und Netze nein
- ✗ Netzsuche und Einrichten von Geräten – bewusst

## Bedienkonzept
Plan in der Mitte, Eigenschaften rechts; Adressen, Rechner, Prüfung und Material als eigene Ansichten. Goldene Hauptaktion „Plan prüfen“.

## Nächste Schritte
1. Kabel und Netze aus CSV einlesen
2. Schrankansicht (Rack)
