# STUDIO-NETPLAN-01 – Netzwerk planen: Funktionskatalog

Funktionen nach den Vorbildern (NetBox, draw.io, Subnetz-Rechner – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/netzplan-netbox-drawio.md`), Stand 07.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823a_Haus = Kern, T0823aHaus_Ui = Oberfläche mit Test-Ersatz oder Testserver auf 127.0.0.1).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| NP-01 | Zeichenfläche: Geräte einsetzen, ziehen, zoomen, anordnen | draw.io | Maus im Test | umgesetzt | T0823aHaus_Ui |
| NP-02 | Kabel von Port zu Port, rechtwinklig mit Portnummern; Typ und Länge | NetBox | Portnummern überdecken sich nicht | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-03 | Netze mit VLAN, Gateway, DHCP-Bereich, IPv4 und IPv6 | NetBox | Klickweg | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-04 | Subnetz-Rechner für IPv4 (auch /31, /32) und IPv6 | Subnetz-Rechner | feste Beispiele | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-05 | Netz aufteilen: gleich große Teile oder nach Bedarf | Subnetz-Rechner | 50, 100, 10, 2 Geräte | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-06 | Adressplan, nächste freie Adresse | NetBox | nicht Gateway, nicht DHCP | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-07 | Prüfung: doppelte Adresse, Überschneidung, VLAN, Port, DHCP, Strecke über 100 m (auch durch Patchfelder), Ring | NetBox | je Fehler ein Fund | umgesetzt | T0823a_Haus |
| NP-08 | PoE-Bedarf gegen Budget des Switches, auch durch das Patchfeld | – | 82,4 W gegen 80 W | umgesetzt | T0823a_Haus |
| NP-09 | Materialliste mit Kabelreserve | – | 108 m + 10 % = 119 m | umgesetzt | T0823a_Haus |
| NP-10 | Geräteliste einlesen (eigene CSV, NetBox-Spalten) | NetBox | schlechte Zeilen gemeldet | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-11 | Export SVG, PDF, CSV | draw.io | Dateien wieder lesbar | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-12 | KI setzt Geräte ein und schließt sie an (Vorschau, Ja, Rückgängig) | – | KiCheck, Echtlauf | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| NP-13 | Netz durchsuchen, Geräte einrichten, Überwachung | NetBox-Erweiterungen | – | fehlt (bewusst) | – |
