# Fotos verwalten – Testplan

Studio: Fotos verwalten (STUDIO-PHOTOS-01) · Bereich: Kreativ & Medien · Seite: `fotos-verwalten-programm` · Stand: 0.9.154 (Stand 8272234)

27 Tests sprechen dieses Programm an.

- Fotos verwalten: Ordner wählen, Probelauf ändert nichts, Einsortieren erst nach zweitem Klick, Rückgängig
- T-0725 Fotos verwalten: Ordner wählen, Probelauf → Raster mit echten Vorschaubildern (Doppeltes markiert), Klick zeigt das Foto groß, „In Bildbearbeitung öffnen“ übergibt es
- T-0808 Fotos ordnen: „Einsortieren …“ fragt in der Oberfläche nur nach, „Ja, 3 Fotos kopieren“ (photos-apply-yes) braucht Claudes Zustimmung – eine Rückfrage je Vorgang; ohne Ja entsteht im Ziel nichts; eigener Klick wie bisher
- T-0815 E2E Fotos ordnen: „Rückgängig“ – Karte nennt, wie viele Kopien wo entfernt werden und dass die Originale bleiben; Nein: Ziel und Quelle byte-gleich; Ja: Kopien weg, Originale da
- T-0828b 2.000 Fotos: nur sichtbare Kacheln entstehen, Rollen bis ans Ende, Filtern; Zeiten im Protokoll
- T-0828b Alben: neues Album aus der Auswahl, im Baum wählbar, herausnehmen, auflösen; Fotos bleiben
- T-0828b Auswahl: Klick, Strg+Klick, Umschalt+Klick, Strg+A, Pfeile, Pos1/Ende, Esc
- T-0828b Baum: Ordner, Monat und „Alle Fotos“ grenzen das Raster ein
- T-0828b Belegbilder: Bibliothek, Lupe, Ähnliche, Karte, Einsortieren und Start lassen sich zeichnen
- T-0828b Beschädigte Seitendatei: wird gemeldet und nicht überschrieben
- T-0828b Bibliothek: Ordner hinzufügen, echte Vorschaubilder, Baum mit Anzahlen und Zeitachse; Programm meldet seine Arbeitsfläche
- T-0828b E2E Papierkorb über Claude: erster Klick fragt nur, die Karte nennt das Foto; Nein: Ordner byte-gleich; Ja: Foto im Papierkorb
- T-0828b EXIF-Lage: alle acht Lagen erscheinen aufrecht, die Größe stimmt, Nicht-Bilder stören nicht
- T-0828b Einsortieren als eigener Bereich: Verschieben nimmt Sterne und Album mit, Rückgängig holt alles zurück
- T-0828b Filter: Suchfeld, Sterne, Farbe, Kamera, Zeitraum, Ort; „Filter aus“ zeigt wieder alles
- T-0828b Filter: eine ausgeblendete Auswahl wird aufgehoben, nichts Unsichtbares wird bewertet
- T-0828b Infos: Kamera, Objektiv, Belichtung, Ort; Ordner zeigen und Bildbearbeitung mit diesem Foto
- T-0828b Karte: zwei Stellen, ein Klick zeigt nur die Fotos dort; ohne Orte ein klarer Hinweis
- T-0828b Lupe: Enter öffnet groß, Pfeile blättern, Zoom, Sterne, Esc zurück auf dasselbe Foto
- T-0828b Ordner aus der Bibliothek nehmen: nur die Ansicht ändert sich, die Dateien bleiben
- T-0828b Papierkorb: fragt erst, „Nein“ ändert nichts, „Ja“ nimmt Foto und Seitendatei, Rest bleibt
- T-0828b Schlagwörter für mehrere Fotos: tippen, Enter, wieder entfernen; andere Wörter bleiben
- T-0828b Schmales Fenster: nichts ragt hinaus, Infos und Baum lassen sich ein- und ausblenden
- T-0828b Screenreader: Kacheln nennen Name, Datum, Sterne, Auswahl und Platz in der Liste; jeder Knopf hat einen Namen
- T-0828b Sterne und Farbe per Taste: steht in der Seitendatei, Original unverändert, Strg+Z nimmt zurück, nach Neueinlesen noch da
- T-0828b Ähnliche Fotos: findet die verkleinerte Fassung, schlägt die große zum Behalten vor, löscht nichts von selbst
- T-0828e Gesperrtes Foto und verschwundener Ordner: Hinweis mit Anzahl und Grund, Eintrag lässt sich herausnehmen
