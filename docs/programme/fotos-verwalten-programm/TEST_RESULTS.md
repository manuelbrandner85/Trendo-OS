# Fotos verwalten – Testergebnisse

Studio: Fotos verwalten (STUDIO-PHOTOS-01) · Bereich: Kreativ & Medien · Seite: `fotos-verwalten-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 27 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Fotos verwalten: Ordner wählen, Probelauf ändert nichts, Einsortieren erst nach zweitem Klick, Rückgängig | ✓ bestanden |
| T-0725 Fotos verwalten: Ordner wählen, Probelauf → Raster mit echten Vorschaubildern (Doppeltes markiert), Klick zeigt das Foto groß, „In Bildbearbeitung öffnen“ übergibt es | ✓ bestanden |
| T-0808 Fotos ordnen: „Einsortieren …“ fragt in der Oberfläche nur nach, „Ja, 3 Fotos kopieren“ (photos-apply-yes) braucht Claudes Zustimmung – eine Rückfrage je Vorgang; ohne Ja entsteht im Ziel nichts; eigener Klick wie bisher | ✓ bestanden |
| T-0815 E2E Fotos ordnen: „Rückgängig“ – Karte nennt, wie viele Kopien wo entfernt werden und dass die Originale bleiben; Nein: Ziel und Quelle byte-gleich; Ja: Kopien weg, Originale da | ✓ bestanden |
| T-0828b 2.000 Fotos: nur sichtbare Kacheln entstehen, Rollen bis ans Ende, Filtern; Zeiten im Protokoll | ✓ bestanden |
| T-0828b Alben: neues Album aus der Auswahl, im Baum wählbar, herausnehmen, auflösen; Fotos bleiben | ✓ bestanden |
| T-0828b Auswahl: Klick, Strg+Klick, Umschalt+Klick, Strg+A, Pfeile, Pos1/Ende, Esc | ✓ bestanden |
| T-0828b Baum: Ordner, Monat und „Alle Fotos“ grenzen das Raster ein | ✓ bestanden |
| T-0828b Belegbilder: Bibliothek, Lupe, Ähnliche, Karte, Einsortieren und Start lassen sich zeichnen | ✓ bestanden |
| T-0828b Beschädigte Seitendatei: wird gemeldet und nicht überschrieben | ✓ bestanden |
| T-0828b Bibliothek: Ordner hinzufügen, echte Vorschaubilder, Baum mit Anzahlen und Zeitachse; Programm meldet seine Arbeitsfläche | ✓ bestanden |
| T-0828b E2E Papierkorb über Claude: erster Klick fragt nur, die Karte nennt das Foto; Nein: Ordner byte-gleich; Ja: Foto im Papierkorb | ✓ bestanden |
| T-0828b EXIF-Lage: alle acht Lagen erscheinen aufrecht, die Größe stimmt, Nicht-Bilder stören nicht | ✓ bestanden |
| T-0828b Einsortieren als eigener Bereich: Verschieben nimmt Sterne und Album mit, Rückgängig holt alles zurück | ✓ bestanden |
| T-0828b Filter: Suchfeld, Sterne, Farbe, Kamera, Zeitraum, Ort; „Filter aus“ zeigt wieder alles | ✓ bestanden |
| T-0828b Filter: eine ausgeblendete Auswahl wird aufgehoben, nichts Unsichtbares wird bewertet | ✓ bestanden |
| T-0828b Infos: Kamera, Objektiv, Belichtung, Ort; Ordner zeigen und Bildbearbeitung mit diesem Foto | ✓ bestanden |
| T-0828b Karte: zwei Stellen, ein Klick zeigt nur die Fotos dort; ohne Orte ein klarer Hinweis | ✓ bestanden |
| T-0828b Lupe: Enter öffnet groß, Pfeile blättern, Zoom, Sterne, Esc zurück auf dasselbe Foto | ✓ bestanden |
| T-0828b Ordner aus der Bibliothek nehmen: nur die Ansicht ändert sich, die Dateien bleiben | ✓ bestanden |
| T-0828b Papierkorb: fragt erst, „Nein“ ändert nichts, „Ja“ nimmt Foto und Seitendatei, Rest bleibt | ✓ bestanden |
| T-0828b Schlagwörter für mehrere Fotos: tippen, Enter, wieder entfernen; andere Wörter bleiben | ✓ bestanden |
| T-0828b Schmales Fenster: nichts ragt hinaus, Infos und Baum lassen sich ein- und ausblenden | ✓ bestanden |
| T-0828b Screenreader: Kacheln nennen Name, Datum, Sterne, Auswahl und Platz in der Liste; jeder Knopf hat einen Namen | ✓ bestanden |
| T-0828b Sterne und Farbe per Taste: steht in der Seitendatei, Original unverändert, Strg+Z nimmt zurück, nach Neueinlesen noch da | ✓ bestanden |
| T-0828b Ähnliche Fotos: findet die verkleinerte Fassung, schlägt die große zum Behalten vor, löscht nichts von selbst | ✓ bestanden |
| T-0828e Gesperrtes Foto und verschwundener Ordner: Hinweis mit Anzahl und Grund, Eintrag lässt sich herausnehmen | ✓ bestanden |
