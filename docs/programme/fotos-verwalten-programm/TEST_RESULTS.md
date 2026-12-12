# Fotos verwalten – Testergebnisse

Studio: Fotos verwalten (STUDIO-PHOTOS-01) · Bereich: Kreativ & Medien · Seite: `fotos-verwalten-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Lauf: `api.trx, gruppe-1.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, kern.trx`

Bestanden 4 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Fotos verwalten: Ordner wählen, Probelauf ändert nichts, Einsortieren erst nach zweitem Klick, Rückgängig | ✓ bestanden |
| T-0725 Fotos verwalten: Ordner wählen, Probelauf → Raster mit echten Vorschaubildern (Doppeltes markiert), Klick zeigt das Foto groß, „In Bildbearbeitung öffnen“ übergibt es | ✓ bestanden |
| T-0808 Fotos ordnen: „Einsortieren …“ fragt in der Oberfläche nur nach, „Ja, 3 Fotos kopieren“ (photos-apply-yes) braucht Claudes Zustimmung – eine Rückfrage je Vorgang; ohne Ja entsteht im Ziel nichts; eigener Klick wie bisher | ✓ bestanden |
| T-0815 E2E Fotos ordnen: „Rückgängig“ – Karte nennt, wie viele Kopien wo entfernt werden und dass die Originale bleiben; Nein: Ziel und Quelle byte-gleich; Ja: Kopien weg, Originale da | ✓ bestanden |
