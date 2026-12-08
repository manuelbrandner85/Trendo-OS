# Spiel-Sound & Musik – Testergebnisse

Studio: Spiel-Sound & Musik (STUDIO-GAMEAUDIO-01) · Bereich: 3D & Spiele · Seite: `spielklang-programm` · Stand: 0.9.140 (Stand 921ab90)

Lauf: `app.trx, kern.trx`

Bestanden 10 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0824c (STUDIO-GAMEAUDIO-01) ECHT: lokale KI (Ollama) legt Schritte an (nur mit TRENDO_T0824C_ECHT) | übersprungen |
| T-0824c STUDIO-GAMEAUDIO-01 Adapter: 4 Takte bei 120 Schlägen je Minute sind 8,000 Sekunden oder 352.800 Samples; unmögliches Tempo wird abgelehnt | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Dateien: alle Exporte vom Klick bis zur Datei; Aufnahme ohne Lizenz sperrt das Paket, mit Lizenz steht sie in lizenzen.csv; MIDI hin und zurück; Mikrofon-Ersatz wird ein Klang, KI darf nicht aufnehmen | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 KI „klang.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Notiz geht nicht an die KI; auch mit Befehlsnamen als Art | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 KiCheck: nur neue erzeugte Klänge und Ereignisse; Änderungen, Löschen und Aufnahmen abgelehnt; Notiz, Pfade und Urheber fehlen in der KI-Sicht | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Klang: erster Schritt, Regler per Taste ist ein Rückgängig-Schritt, Würfeln ändert die Samples, Liste mit Pfeiltasten, Anhören liefert genau die gerechneten Samples; falsche Saat ändert nichts | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Menüleiste: Knopfleiste aus → jede Klangart, Varianten, Ereignis, Musik und alle Ansichten über das Menü; goldener Hauptschritt ist der nächste Schritt | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Musik: Klick und Ziehen im Raster, Pfeile und Enter, kürzere Takte melden verlorene Noten; Probelauf live mit Lage-Regler und Ereignis; Durchrechnen zeigt Lautheit und Protokoll | ✓ bestanden |
| T-0824c Vorschläge beider Studios haben mindestens 8 Wörter und gehen damit an die KI statt in Rückfragen | ✓ bestanden |
| T-0824i KI-Sichten der sieben Studios: keine Namen und Texte aus eingelesenen Dateien; Figur bleibt über ihre Nummer ansprechbar; Rundgang gilt als private Seite | ✓ bestanden |
| T-0824i Pixel-Spiele: Klänge aus „Spiel-Sound & Musik“ und aus der Paketdatei, ein Rückgängig-Schritt, kaputtes Paket ändert nichts, während die KI bedient geht nichts, Export trägt Ton und Lizenz | ✓ bestanden |
