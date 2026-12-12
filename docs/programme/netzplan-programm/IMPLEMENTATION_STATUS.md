# Netzwerk planen – Umsetzungsstand

Studio: Netzwerk planen (STUDIO-NETPLAN-01) · Bereich: Technik & Fachgebiete · Seite: `netzplan-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| NP-01 | Zeichenfläche: Geräte einsetzen, ziehen, zoomen, anordnen | Implementiert | `T0823aHaus_Ui` |
| NP-02 | Kabel von Port zu Port, rechtwinklig mit Portnummern; Typ und Länge | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-03 | Netze mit VLAN, Gateway, DHCP-Bereich, IPv4 und IPv6 | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-04 | Subnetz-Rechner für IPv4 (auch /31, /32) und IPv6 | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-05 | Netz aufteilen: gleich große Teile oder nach Bedarf | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-06 | Adressplan, nächste freie Adresse | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-07 | Prüfung: doppelte Adresse, Überschneidung, VLAN, Port, DHCP, Strecke über 100 m (auch durch Patchfelder), Ring | Implementiert | `T0823a_Haus` |
| NP-08 | PoE-Bedarf gegen Budget des Switches, auch durch das Patchfeld | Implementiert | `T0823a_Haus` |
| NP-09 | Materialliste mit Kabelreserve | Implementiert | `T0823a_Haus` |
| NP-10 | Geräteliste einlesen (eigene CSV, NetBox-Spalten) | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-11 | Export SVG, PDF, CSV | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-12 | KI setzt Geräte ein und schließt sie an (Vorschau, Ja, Rückgängig) | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| NP-13 | Netz durchsuchen, Geräte einrichten, Überwachung | Geplant | `–` |

0 von 13 Funktionen getestet.
