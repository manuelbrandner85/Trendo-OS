# Videoschnitt – Testergebnisse

Studio: Videos & Fotos bearbeiten (CORE-08) · Bereich: Kreativ & Medien · Seite: `schnitt` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 52 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| CORE-08 (UI): Datei wählen, Ton herausholen – echte Ausgabedatei | ✓ bestanden |
| CORE-08 Videoschnitt Profi: Look Schwarzweiß, Ton 50 %, Übergang Wischen, Titel oben – als ein Schritt rückgängig; Logo auf die zweite Bildspur, Ecke unten links, entfernen | ✓ bestanden |
| CORE-08 Videoschnitt echt mit FFmpeg: Schwarzweiß auf Stück 1 macht die Pixel grau, Stück 2 bleibt farbig, Logo auf der zweiten Spur erscheint, Länge stimmt | ✓ bestanden |
| CORE-08 Videoschnitt: Farbe, Tonpegel, Übergang und Titellage je Stück landen im Export-Befehl; alte Projekte ohne Zusatzwerte bleiben gleich | ✓ bestanden |
| CORE-08: Alle Aufgaben laufen mit echtem FFmpeg, Original bleibt, nichts wird überschrieben | ✓ bestanden |
| CORE-08: Fehlende Datei gibt verständliche Meldung, Argumente ohne Shell | ✓ bestanden |
| K1: Musikspur im Videoschnitt zeigt die echte Wellenform der Tondatei (laut/leise erkennbar); ohne lesbare Datei nur Mittellinie statt erfundener Welle | ✓ bestanden |
| S3-01/S3-03 Videoschnitt: Shotliste aus dem Drehbuch (CSV), Storyboard-Tafeln mit Shot-IDs in die Zeitleiste; nicht erzeugbare Tafel steht im Fehlprotokoll, der Rest wird übernommen | ✓ bestanden |
| S3-02 Multicam: zwei echte Kameradateien über den Ton synchronisieren (echtes FFmpeg), Wechsel 0:1, 3:2, 6:1 → drei Bild-Abschnitte mit richtigen Einstiegspunkten, Ton von Kamera 1 durchgehend; Unsinn bei den Wechseln wird gemeldet | ✓ bestanden |
| S3-02 Videoschnitt: Proxys erstellen (echtes FFmpeg) – Vorschau nutzt den Proxy, Export bleibt beim Original; ausschalten geht | ✓ bestanden |
| S3-09 Videoschnitt: Sprachaufnahme + Wortzeiten → Mundbilder (JSON, Moho), Prüfung OK, Vergleichsvorschau (echtes FFmpeg) in die Zeitleiste; Gesichtsvideo 150 ms versetzt → FAIL, nichts eingefügt; fehlende Aufnahme → FAIL | ✓ bestanden |
| S3-11 Videoschnitt: LUT setzen (beschädigte abgelehnt, Stück unverändert), Scopes mit Messwerten und Vergleich mit einem anderen Stück | ✓ bestanden |
| S3-12 Videoschnitt: Bild verbessern berechnet eine Fassung mit Messwerten; „verwenden“ tauscht die Datei, Rückgängig holt das Original; Hochskalieren mit Artefakten bietet kein Übernehmen an | ✓ bestanden |
| S3-13 Videoschnitt: KI-Clip mit Zufallswert in die Zeitleiste, Herkunftsnachweis daneben (rückgängig machbar); ohne Modell nur Hinweis; liefert die KI nichts, wird nichts eingefügt | ✓ bestanden |
| S3-17 Videoschnitt: Abspann aus „Rolle: Name“ als Clip ans Ende (rückgängig machbar); Schrift mit Einbett-Verbot wird vor der Freigabe abgewiesen | ✓ bestanden |
| S3-18 Videoschnitt: drei Fassungen in die Warteschlange (YouTube, Hochformat, ProRes) laufen nacheinander; entfernte Fassung läuft nicht; ein Fehler hält die Schlange nicht an | ✓ bestanden |
| S3-18/S3-20 Videoschnitt: „Film ausliefern“ legt einen Ordner mit Film, Stems, EDL, OTIO, Cue-Liste und Prüfbericht an; fehlendes Medium wird gemeldet statt verschleiert | ✓ bestanden |
| T-0695 mit echtem FFmpeg, vom Ablegen bis zur Datei: Schwarzweiß-Look und Titel sind in der Vorschau zu sehen, beim Scrubben kommt die letzte Stelle, F zeigt Vollbild, die goldene Hauptaktion exportiert – Vorschau gleich dem Bild im MP4 | ✓ bestanden |
| T-0695: Dateien ablegen – Video an der Abwurfstelle in die Bildspur, Ton auf die Musikspur ab der Stelle, ein Schritt für Rückgängig; eine goldene Hauptaktion „Video exportieren“; Vollbild-Knopf | ✓ bestanden |
| T-0728 C1: Videoschnitt S/Entf/Leertaste und Wiedergabe J K L I O M in der Menüleiste und als echte Taste (auch ohne Fokus auf der Zeitleiste), nie beim Tippen; Bildbearbeitung B wählt den Pinsel | ✓ bestanden |
| T-0800 K1 (b): „Löschen“ aus der Menüleiste von „Schnitt“ läuft bei „ohne Klicks“ nicht von selbst | ✓ bestanden |
| T-0808 Dateien (Windows, Mac, GNOME): Claude darf ausschneiden; Einfügen (auch über die Beschriftung „Einfügen“ im „⋯“/„☰“-Menü) und In den Papierkorb nur mit Ja; ohne Ja bleibt alles; eigene Klicks wie bisher | ✓ bestanden |
| T-0808 Fotos ordnen: „Einsortieren …“ fragt in der Oberfläche nur nach, „Ja, 3 Fotos kopieren“ (photos-apply-yes) braucht Claudes Zustimmung – eine Rückfrage je Vorgang; ohne Ja entsteht im Ziel nichts; eigener Klick wie bisher | ✓ bestanden |
| T-0808 Korrektur H1: MCP-Werkzeug „exportieren“ überschreibt keine vorhandene Datei – zweiter Export bekommt „name (2)“ | ✓ bestanden |
| T-0808 Korrektur M1/S4: Menüeintrag ohne Namen fragt immer („keine feste Kennung“); Spiegel-Eintrag im Systemmenü (OsSpiegel) eines Plattenknopfs fragt wie der Knopf – ohne Ja passiert nichts | ✓ bestanden |
| T-0808 Korrektur M2: Alltag › Dateien „Viele Dateien umbenennen“ – Claude nur mit Ja; ohne Ja bleiben die Namen; eigener Klick auf „Rückgängig“ wie bisher | ✓ bestanden |
| T-0808 Plan-Weg: Claude plant „🗑“ bei Meine Exporte – auch im Modus „ohne Klicks“ erst die Plan-Karte mit „⚠ ändert Dateien: …“; vor „Ausführen“ bleibt die Datei, danach liegt sie im Papierkorb | ✓ bestanden |
| T-0808 Punkt 5: Zustimmungskarte im Claude-Bereich sagt in Alltagswörtern, was auf der Platte passiert („Claude möchte … – erlauben?“), Ja/Nein wie bisher | ✓ bestanden |
| T-0808 Runde 2 (H1): Menüeintrag ohne Namen – allgemeiner Kartentext ohne „Das ändert Dateien auf deinem PC.“, Nein lässt alles stehen | ✓ bestanden |
| T-0808 Runde 2 (H1): Trendo Musik „⋯“ – Untereinträge von Playlist/Album/Arbeitsbereich haben feste Namen (ms-menu-<n>-<menü>-<id>), kein unbenannter Eintrag | ✓ bestanden |
| T-0808 Videoschnitt: „🗑“ bei Meine Exporte – Claude über die Brücke nur mit Ja („Claude möchte ein exportiertes Video in den Papierkorb legen – erlauben?“); ohne Ja bleibt die Datei; der eigene Klick löscht ohne Rückfrage | ✓ bestanden |
| V2: Einblendungen erscheinen auf der Zeitleiste und lassen sich auf eine zweite Bildspur ziehen | ✓ bestanden |
| V2: Tonspur hinzufügen, Musik mit der Maus auf die neue Spur ziehen, Stumm-Knopf greift, Rückgängig holt sie zurück | ✓ bestanden |
| V3: Pfeiltaste springt um genau ein Bild der Projekt-Bildrate, Anzeige zeigt den Zeitcode, Klick im Lineal rastet ein | ✓ bestanden |
| V4: Slip- und Rolling-Werkzeug über die Zeitleiste; Löschen-und-Aufrücken verlangt eine Tonauswahl | ✓ bestanden |
| V5: Keyframe über die Oberfläche setzen und entfernen; Abspielkopf bestimmt die Stelle im Stück | ✓ bestanden |
| V6: Effekt hinzufügen, abschalten, entfernen | ✓ bestanden |
| V7: Farbrad wirkt auf den Export und lässt sich zurücksetzen | ✓ bestanden |
| V8: Mischpult zeigt alle Tonspuren; Pegel, Stumm und Solo wirken aufs Dokument | ✓ bestanden |
| V9: Rechtsklick-Menü passt zum Stück; Aktionen wirken; Zeitleiste hat einen Höhen-Griff | ✓ bestanden |
| Videoschnitt Export X1/X11/X16: Vorlage Hochformat per Klick, Bereich und Lautheit gehen an den Export, Dateiname mit Vorlage, EDL und FCPXML werden geschrieben | ✓ bestanden |
| Videoschnitt UI: Medien auf die Spuren, Stück ziehen ordnet um, Kante ziehen kürzt, Lineal setzt Abspielkopf, S teilt, Strg+Z, Entf, Export, Einfach-Stufe | ✓ bestanden |
| Videoschnitt UI: falsche Dateien und leere Bildspur geben klare Meldungen | ✓ bestanden |
| Videoschnitt UI: Überblenden und Titel setzen (Länge kürzer, Titel in der Vorschau), Abspielen zeigt Bilder und Titel, Hintergrund-Export mit Fortschritt, Abbrechen | ✓ bestanden |
| Videoschnitt X10: Untertitel erzeugen (Whisper ersetzt), Anzahl und Beispiel sichtbar, Einbrennen geht an den Export, SRT liegt neben dem Video | ✓ bestanden |
| Videoschnitt X15: verschobene Datei wird gemeldet und per Ordnerwahl neu verknüpft (Rückgängig möglich) | ✓ bestanden |
| Videoschnitt X5: L spielt (zweimal = 2×), J rückwärts, K hält an, I/O setzen den Export-Bereich, M setzt eine Marke, Pos1/Ende springen | ✓ bestanden |
| Videoschnitt übersichtlich: Spurnamen, Abspielleiste unter der Vorschau, rechts Medien · Auswahl · Export – Auswahl öffnet sich beim Anklicken eines Stücks | ✓ bestanden |
| Videoschnitt „Meine Exporte“: fertiges Video bleibt in der Liste, Abspielen startet es, Ordner öffnen markiert die Datei im Explorer, Löschen in den Papierkorb | ✓ bestanden |
| Vorschau V1: Abspielen nimmt die Bildquelle, zeigt Bilder, spielt die Ton-Mischung; Anhalten beendet Quelle und Ton und setzt den Abspielkopf | ✓ bestanden |
| Vorschau V1: Ohne Bildquelle (Tests, Abschottung) bleibt die bisherige Wiedergabe; schnelleres Tempo wechselt dorthin | ✓ bestanden |
| Vorschläge UI: Kalender plant fällige Aufgabe ein (Ja, Rückgängig), Aufgaben aus E-Mails (Nein bleibt gemerkt), Abläufe, Videoschnitt-Stille | ✓ bestanden |
