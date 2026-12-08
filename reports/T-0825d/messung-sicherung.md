# T-0825d Messung Sicherung – 2026-12-08 14:45:30 +01:00

2 000 Dateien à 50 KB Zufallsdaten (nicht packbar), internes Laufwerk, 16 logische Prozessoren, Release.
Platz = belegter Platz des freien Speichers vorher minus nachher.

| Format | Art | 1. Lauf | 2. Lauf ohne Änderung | neuer Platz 2. Lauf | 2. Lauf „alles prüfen“ |
|---|---|---|---|---|---|
| ordner | bisher | 15995 ms | 2095 ms | 96,2 MB | – |
| ordner | nur Geändertes | 15051 ms | 1750 ms | 1,1 MB | 2657 ms |
| zip | bisher | 4196 ms | 2988 ms | 98,3 MB | – |
| zip | nur Geändertes | 4324 ms | 338 ms | 25,1 MB | 810 ms |
| tresor | bisher | 3006 ms | 3074 ms | 98,1 MB | – |
| tresor | nur Geändertes | 3692 ms | 371 ms | 0,1 MB | 986 ms |
