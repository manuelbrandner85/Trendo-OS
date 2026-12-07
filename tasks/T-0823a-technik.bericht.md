# T-0823a Haus & Netz – Bericht

Zweig `claude/T-0823a-technik`, Basis `e789c1610` (0.9.139). Nicht nach main, kein Release, kein Volltest.

## Anforderungen je Studio

| Anforderung | Heimautomation | Heizung & Energie | Netzwerk planen |
|---|---|---|---|
| Funktionen umgesetzt (Katalog) | 12 (HA-01 bis HA-12) | 13 (HZ-01 bis HZ-13) | 12 (NP-01 bis NP-12) |
| Fachkern mit Speichern/Laden | Wenn/Und/Dann, Probelauf eines Tages | Heizlast, Zähler, Witterung, Vergleiche | Zeichenfläche, IPv4/IPv6, VLAN, PoE, Prüfung |
| Dateiwege | YAML hin und zurück, CSV | CSV hin und zurück, PDF | CSV hin und zurück, SVG, PDF |
| KI-Aktion mit Vorschau, Ja, Rückgängig | `ablauf.anlegen` | `raum.anlegen` | `geraete.anlegen` |
| Eingriff nur durch die Person | Lesen und Schalten: Vorschau und Ja; Claude, KI, Kinderprofil abgelehnt | reine Planung | reine Planung, kein Netzscan |
| Ansicht in „Einfach“ (Grenze 40 Knöpfe, 400 Wörter) | 18 / 88 | 19 / 84 | 22 / 84 |
| Katalog-Ampel 0.9.140 | grün (99) | grün (99) | grün (99) |

Einzelheiten je Funktion: `docs/spec/kataloge/STUDIO-{SMARTHOME,HEATING,NETPLAN}-01_KATALOG.md`.

## Quellen der Formeln (abgerufen 07.12.2026)

- U-Werte nach Baujahr: BAnz AT 04.12.2020 B1. Temperatur-Korrekturfaktoren: EnEV 2007 Anlage 1.
- Gradtage: DWD (hdd_3807), Bereinigungsfaktoren Berlin. Warmwasser: HeizkostenV § 9. CO2 und Energieträger: GModG Anlage 9.
- PoE-Klassen: Wikipedia „Power over Ethernet“ und Ethernet Alliance. Adressen: RFC 3021 und RFC 4291 gelesen.
- Nur aus Fachwissen, nicht nachgelesen: RFC 4632, 1918, 4193, 6598, Grenzen aus 802.1Q und 802.3.

Formel, Quelle und Stand der Heizungsrechnung stehen im Programm unter „Rechenwege“.

## Tests und Rot-Nachweise

Alle Zahlen: `reports/T-0823a/ergebnis.txt`.

- Eigene Tests: Kern 49 grün, Oberfläche 25 grün, 1 übersprungen (Echtlauf).
- `reports/T-0823a/rot-ui.txt`: 6 rote Oberflächentests vor der Korrektur. Der Probetag lehnte „auf“ und „an“ ab, der goldene Knopf der Heizung legte immer neue Maßnahmen an, und im Netzplan passten „ihn“ und „es“ nicht zum Gerät.
- `reports/T-0823a/echt-vorlaeufe/`: fünf rote Läufe mit der lokalen KI. Sie verschrieb Feldnamen, hängte Schritte an oder plante vier Kameras als vier Schritte. Trendo lehnte jeweils ab. Nach klareren KI-Hinweisen 3 von 3 Läufen grün (`reports/T-0823a/echt/`).

## Ehrlich

- Ein Test bleibt rot und gehört nicht zu diesem Paket: `UebersichtEinfach` meldet `terminbuchung-programm (Dokument)` mit 75 bis 77 Knöpfen (Grenze 40). Die freien Termine der laufenden Woche zählen als Knöpfe, zu Wochenbeginn sind das viele.
- Home Assistant und MQTT liefen nur gegen Testserver auf 127.0.0.1, nie gegen echte Geräte.
- Der Import der DWD-Tageswerte ist nach Spaltennamen gebaut und nicht mit einer echten DWD-Datei geprüft.
- Die Heizlast ist ein Überschlag und ersetzt keine Berechnung nach DIN EN 12831.
- Abläufe laufen nicht dauerhaft in Trendo, sondern in Home Assistant.
- Die Heizungs-Vorbilder sind nur über Websuche ausgewertet; Node-RED und draw.io sind nur als Vergleich genannt.
- Parallele Pakete ändern dieselben Zähler (Studiozahl, Matrix, Katalog). Beim Zusammenführen addieren.

## Neuerungen-Vorschlag 0.9.140

- **Heimautomation:** Abläufe fürs Zuhause aus Wenn, Und, Dann bauen, an einem gedachten Tag durchspielen und an Home Assistant geben.
- **Heizung & Energie:** Heizlast je Raum überschlagen, Zählerstände auswerten, Heizarten und Dämmung vergleichen.
- **Netzwerk planen:** Geräte und Kabel zeichnen, Adressen vergeben und den Plan auf Fehler prüfen.
- **Ehrlich:** Mit echten Geräten ist die Heimautomation noch nicht geprüft. Die Heizlast ist ein Überschlag. Der Netzplan sucht nichts in deinem Netz.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0823a
- Verwendete Sprachen: C# (.NET 10, Avalonia 12), Python nur für das Studiobild-Werkzeug
- Rust eingesetzt: NEIN; Rust-Komponenten: keine
- Grund der Sprachwahl: kleine Rechnungen und Oberfläche im bestehenden C#-Programm; Rust brächte nur eine zusätzliche Schnittstelle
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: Echtlauf der lokalen KI von 5 aus 10 auf 3 aus 3 Läufen (kleine Stichprobe)
- Offene Probleme: siehe „Ehrlich“
