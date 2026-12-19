# Speicher & Leistung – Testergebnisse

Studio: Leistung anzeigen (X-09) · Bereich: System & Sicherheit · Seite: `ressourcen` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 9 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| SYS-11/X-09: Apps hat genau eine Unterebene; Programme und Speicher-Seite öffnen | ✓ bestanden |
| Speicherplatz-Karte UI: Ordner einlesen, Kachel anklicken wählt, zweiter Klick geht hinein, Papierkorb erst nach Ja | ✓ bestanden |
| T-0813 E2E Speicherplatz: „In den Papierkorb“ eines Ordners – Nein: Ordner byte-gleich; Ja: genau dieser Ordner im Papierkorb; Karte nennt den Pfad (Windows-Papierkorb ersetzt) | ✓ bestanden |
| Task-Manager: Reiter Leistung mit Kurven, Prozesse sortierbar und durchsuchbar, Beenden nur für eigenes Trendo-Werkzeug nach Rückfrage | ✓ bestanden |
| X-09 (T-0763): Grafiklast je Programm aus „GPU Engine“-Instanzen – je Prozess die höchste Grafik-Einheit, wie im Windows-Task-Manager | ✓ bestanden |
| X-09 (T-0763): Spalte Grafik je Programm, sortierbar; Netzlast je Programm ehrlich als nicht vorhanden gekennzeichnet | ✓ bestanden |
| X-09 (T-0763, echt): Lastprobe – Prozessorlast eines ausgelasteten Prozesses weicht höchstens 5 Prozentpunkte von den Windows-Leistungsindikatoren ab | ✓ bestanden |
| X-09 (T-0763, echt): hängendes Trendo-Werkzeug nach Rückfrage beenden (echter Prozess, per Kennung); fremdes Programm bleibt unberührt | ✓ bestanden |
| X-09: Prozesse werden nach Namen gruppiert, nach Speicher sortiert und Studios zugeordnet | ✓ bestanden |
