# Videoschnitt – Testplan

Studio: Videos & Fotos bearbeiten (CORE-08) · Bereich: Kreativ & Medien · Seite: `schnitt` · Stand: 0.9.132 (Stand fe56875)

52 Tests sprechen dieses Programm an.

- CORE-08 (UI): Datei wählen, Ton herausholen – echte Ausgabedatei
- CORE-08 Videoschnitt Profi: Look Schwarzweiß, Ton 50 %, Übergang Wischen, Titel oben – als ein Schritt rückgängig; Logo auf die zweite Bildspur, Ecke unten links, entfernen
- CORE-08 Videoschnitt echt mit FFmpeg: Schwarzweiß auf Stück 1 macht die Pixel grau, Stück 2 bleibt farbig, Logo auf der zweiten Spur erscheint, Länge stimmt
- CORE-08 Videoschnitt: Farbe, Tonpegel, Übergang und Titellage je Stück landen im Export-Befehl; alte Projekte ohne Zusatzwerte bleiben gleich
- CORE-08: Alle Aufgaben laufen mit echtem FFmpeg, Original bleibt, nichts wird überschrieben
- CORE-08: Fehlende Datei gibt verständliche Meldung, Argumente ohne Shell
- K1: Musikspur im Videoschnitt zeigt die echte Wellenform der Tondatei (laut/leise erkennbar); ohne lesbare Datei nur Mittellinie statt erfundener Welle
- S3-01/S3-03 Videoschnitt: Shotliste aus dem Drehbuch (CSV), Storyboard-Tafeln mit Shot-IDs in die Zeitleiste; nicht erzeugbare Tafel steht im Fehlprotokoll, der Rest wird übernommen
- S3-02 Multicam: zwei echte Kameradateien über den Ton synchronisieren (echtes FFmpeg), Wechsel 0:1, 3:2, 6:1 → drei Bild-Abschnitte mit richtigen Einstiegspunkten, Ton von Kamera 1 durchgehend; Unsinn bei den Wechseln wird gemeldet
- S3-02 Videoschnitt: Proxys erstellen (echtes FFmpeg) – Vorschau nutzt den Proxy, Export bleibt beim Original; ausschalten geht
- S3-09 Videoschnitt: Sprachaufnahme + Wortzeiten → Mundbilder (JSON, Moho), Prüfung OK, Vergleichsvorschau (echtes FFmpeg) in die Zeitleiste; Gesichtsvideo 150 ms versetzt → FAIL, nichts eingefügt; fehlende Aufnahme → FAIL
- S3-11 Videoschnitt: LUT setzen (beschädigte abgelehnt, Stück unverändert), Scopes mit Messwerten und Vergleich mit einem anderen Stück
- S3-12 Videoschnitt: Bild verbessern berechnet eine Fassung mit Messwerten; „verwenden“ tauscht die Datei, Rückgängig holt das Original; Hochskalieren mit Artefakten bietet kein Übernehmen an
- S3-13 Videoschnitt: KI-Clip mit Zufallswert in die Zeitleiste, Herkunftsnachweis daneben (rückgängig machbar); ohne Modell nur Hinweis; liefert die KI nichts, wird nichts eingefügt
- S3-17 Videoschnitt: Abspann aus „Rolle: Name“ als Clip ans Ende (rückgängig machbar); Schrift mit Einbett-Verbot wird vor der Freigabe abgewiesen
- S3-18 Videoschnitt: drei Fassungen in die Warteschlange (YouTube, Hochformat, ProRes) laufen nacheinander; entfernte Fassung läuft nicht; ein Fehler hält die Schlange nicht an
- S3-18/S3-20 Videoschnitt: „Film ausliefern“ legt einen Ordner mit Film, Stems, EDL, OTIO, Cue-Liste und Prüfbericht an; fehlendes Medium wird gemeldet statt verschleiert
- T-0695 mit echtem FFmpeg, vom Ablegen bis zur Datei: Schwarzweiß-Look und Titel sind in der Vorschau zu sehen, beim Scrubben kommt die letzte Stelle, F zeigt Vollbild, die goldene Hauptaktion exportiert – Vorschau gleich dem Bild im MP4
- T-0695: Dateien ablegen – Video an der Abwurfstelle in die Bildspur, Ton auf die Musikspur ab der Stelle, ein Schritt für Rückgängig; eine goldene Hauptaktion „Video exportieren“; Vollbild-Knopf
- T-0728 C1: Videoschnitt S/Entf/Leertaste und Wiedergabe J K L I O M in der Menüleiste und als echte Taste (auch ohne Fokus auf der Zeitleiste), nie beim Tippen; Bildbearbeitung B wählt den Pinsel
- T-0800 K1 (b): „Löschen“ aus der Menüleiste von „Schnitt“ läuft bei „ohne Klicks“ nicht von selbst
- T-0808 Dateien (Windows, Mac, GNOME): Claude darf ausschneiden; Einfügen (auch über die Beschriftung „Einfügen“ im „⋯“/„☰“-Menü) und In den Papierkorb nur mit Ja; ohne Ja bleibt alles; eigene Klicks wie bisher
- T-0808 Fotos ordnen: „Einsortieren …“ fragt in der Oberfläche nur nach, „Ja, 3 Fotos kopieren“ (photos-apply-yes) braucht Claudes Zustimmung – eine Rückfrage je Vorgang; ohne Ja entsteht im Ziel nichts; eigener Klick wie bisher
- T-0808 Korrektur H1: MCP-Werkzeug „exportieren“ überschreibt keine vorhandene Datei – zweiter Export bekommt „name (2)“
- T-0808 Korrektur M1/S4: Menüeintrag ohne Namen fragt immer („keine feste Kennung“); Spiegel-Eintrag im Systemmenü (OsSpiegel) eines Plattenknopfs fragt wie der Knopf – ohne Ja passiert nichts
- T-0808 Korrektur M2: Alltag › Dateien „Viele Dateien umbenennen“ – Claude nur mit Ja; ohne Ja bleiben die Namen; eigener Klick auf „Rückgängig“ wie bisher
- T-0808 Plan-Weg: Claude plant „🗑“ bei Meine Exporte – auch im Modus „ohne Klicks“ erst die Plan-Karte mit „⚠ ändert Dateien: …“; vor „Ausführen“ bleibt die Datei, danach liegt sie im Papierkorb
- T-0808 Punkt 5: Zustimmungskarte im Claude-Bereich sagt in Alltagswörtern, was auf der Platte passiert („Claude möchte … – erlauben?“), Ja/Nein wie bisher
- T-0808 Runde 2 (H1): Menüeintrag ohne Namen – allgemeiner Kartentext ohne „Das ändert Dateien auf deinem PC.“, Nein lässt alles stehen
- T-0808 Runde 2 (H1): Trendo Musik „⋯“ – Untereinträge von Playlist/Album/Arbeitsbereich haben feste Namen (ms-menu-<n>-<menü>-<id>), kein unbenannter Eintrag
- T-0808 Videoschnitt: „🗑“ bei Meine Exporte – Claude über die Brücke nur mit Ja („Claude möchte ein exportiertes Video in den Papierkorb legen – erlauben?“); ohne Ja bleibt die Datei; der eigene Klick löscht ohne Rückfrage
- V2: Einblendungen erscheinen auf der Zeitleiste und lassen sich auf eine zweite Bildspur ziehen
- V2: Tonspur hinzufügen, Musik mit der Maus auf die neue Spur ziehen, Stumm-Knopf greift, Rückgängig holt sie zurück
- V3: Pfeiltaste springt um genau ein Bild der Projekt-Bildrate, Anzeige zeigt den Zeitcode, Klick im Lineal rastet ein
- V4: Slip- und Rolling-Werkzeug über die Zeitleiste; Löschen-und-Aufrücken verlangt eine Tonauswahl
- V5: Keyframe über die Oberfläche setzen und entfernen; Abspielkopf bestimmt die Stelle im Stück
- V6: Effekt hinzufügen, abschalten, entfernen
- V7: Farbrad wirkt auf den Export und lässt sich zurücksetzen
- V8: Mischpult zeigt alle Tonspuren; Pegel, Stumm und Solo wirken aufs Dokument
- V9: Rechtsklick-Menü passt zum Stück; Aktionen wirken; Zeitleiste hat einen Höhen-Griff
- Videoschnitt Export X1/X11/X16: Vorlage Hochformat per Klick, Bereich und Lautheit gehen an den Export, Dateiname mit Vorlage, EDL und FCPXML werden geschrieben
- Videoschnitt UI: Medien auf die Spuren, Stück ziehen ordnet um, Kante ziehen kürzt, Lineal setzt Abspielkopf, S teilt, Strg+Z, Entf, Export, Einfach-Stufe
- Videoschnitt UI: falsche Dateien und leere Bildspur geben klare Meldungen
- Videoschnitt UI: Überblenden und Titel setzen (Länge kürzer, Titel in der Vorschau), Abspielen zeigt Bilder und Titel, Hintergrund-Export mit Fortschritt, Abbrechen
- Videoschnitt X10: Untertitel erzeugen (Whisper ersetzt), Anzahl und Beispiel sichtbar, Einbrennen geht an den Export, SRT liegt neben dem Video
- Videoschnitt X15: verschobene Datei wird gemeldet und per Ordnerwahl neu verknüpft (Rückgängig möglich)
- Videoschnitt X5: L spielt (zweimal = 2×), J rückwärts, K hält an, I/O setzen den Export-Bereich, M setzt eine Marke, Pos1/Ende springen
- Videoschnitt übersichtlich: Spurnamen, Abspielleiste unter der Vorschau, rechts Medien · Auswahl · Export – Auswahl öffnet sich beim Anklicken eines Stücks
- Videoschnitt „Meine Exporte“: fertiges Video bleibt in der Liste, Abspielen startet es, Ordner öffnen markiert die Datei im Explorer, Löschen in den Papierkorb
- Vorschau V1: Abspielen nimmt die Bildquelle, zeigt Bilder, spielt die Ton-Mischung; Anhalten beendet Quelle und Ton und setzt den Abspielkopf
- Vorschau V1: Ohne Bildquelle (Tests, Abschottung) bleibt die bisherige Wiedergabe; schnelleres Tempo wechselt dorthin
- Vorschläge UI: Kalender plant fällige Aufgabe ein (Ja, Rückgängig), Aufgaben aus E-Mails (Nein bleibt gemerkt), Abläufe, Videoschnitt-Stille
