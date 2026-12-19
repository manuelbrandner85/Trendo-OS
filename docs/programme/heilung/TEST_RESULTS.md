# Selbstheilung – Testergebnisse

Studio: Einrichten & Reparieren (X-02) · Bereich: System & Sicherheit · Seite: `heilung` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 10 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| X-02 (T-0763 Fix F4): Verknüpfung im Programmordner erscheint als eigener Hinweis in der Karte und gelb in „Alles prüfen“ | ✓ bestanden |
| X-02 (T-0763): beiseitegelegte Datei zurückholen – an den alten Ort, bisherige Datei bleibt als .bak, wird nicht erneut beiseitegelegt; alte Quarantäne ohne Herkunft ehrlich | ✓ bestanden |
| X-02 (T-0763): fehlendes Zusatzprogramm mit einem Klick nachholen – erst eigene Rückfrage, dann Einrichtung; Nein ändert nichts | ✓ bestanden |
| X-02 (T-0763): gelöschte Programmdatei erkannt und nach Rückfrage aus dem Installationspaket ersetzt | ✓ bestanden |
| X-02 (T-0763): gelöschte und veränderte Programmdatei werden gegen das Installationspaket erkannt und daraus ersetzt | ✓ bestanden |
| X-02 (T-0763): kaputte Einstellungsdatei wird beiseitegelegt und lässt sich per Knopf (mit Rückfrage) zurückholen | ✓ bestanden |
| X-02 (T-0763): ohne Installation ehrlich „nur installierte Version“, ohne Paket „Setup erneut ausführen“; Pfade aus dem Paket bleiben im Programmordner | ✓ bestanden |
| X-02 (T-0763, echt): installiertes Trendo dieses PCs gegen sein Paket prüfen; auf einer Kopie Datei löschen, verändern und ersetzen | übersprungen |
| X-02 UI: Beim Start automatisch geprüft, Seite zeigt Ergebnis, erneut prüfen | ✓ bestanden |
| X-02: Fehlende Ordner, kaputte Dateien, verwaiste Pfade und alte Zwischendateien werden repariert | ✓ bestanden |
| X-02: Verändertes Protokoll wird gemeldet, aber bewusst nicht „repariert“ | ✓ bestanden |
