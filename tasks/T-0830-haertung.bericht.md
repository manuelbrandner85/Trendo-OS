# T-0830 – Bekannte Schwächen quer durch die Programme

Zweig `claude/T-0830-haertung` ab `claude/T-0829-etappe1b` (013af2d4, 0.9.146). Eingemischt ist `origin/main` mit 502adb14 (0.9.147 und T-0831). Keine neuen Programme, kein Umbau. Je Punkt ein eigener Commit, je Punkt Tests, die ohne die Änderung rot sind.

## Punkte

| Nr. | Schwäche | Stand | Was jetzt gilt | Test |
|---|---|---|---|---|
| 1 | Absturz „Collection was modified“ beim Minimieren | behoben | Getipptes wird übernommen, bevor ein Fenster verschwindet. Das Neuzeichnen wartet, bis die Fenster stehen. Gleichartige Schleifen laufen über Kopien. | `T0830Absturz` (vorher 4 von 4 rot) |
| 2 | Pfad im Dokument öffnet einen anderen Rechner | behoben | Siehe „Pfade“. | `T0830_Fremdpfad`, `T0830Pfad_Ui` |
| 3 | Getipptes geht verloren, solange der Cursor im Feld steht | behoben | Siehe „Offene Eingaben“. | `T0830Textverlust_Ui`, `T0830Felder_Ui` |
| 4 | Ungültiges wird still verworfen | behoben, außer Verträge (Quiz und Kurse seit T-0830b) | Siehe „Ungültige Eingaben“. | `T0830Textverlust_Ui.Ungueltig`, `T0830Felder_Ui` |
| 5 | Brief mit Arabisch oder Hebräisch ergibt ein falsches PDF | behoben | Es entsteht kein PDF. Trendo nennt den Grund und speichert die Word-Datei. Ein älteres PDF wird nicht zum Senden angeboten. | `Brief_von_rechts`, `T0830Rest_Ui.Brief` |
| 6 | Fotos und ihre `.xmp` werden getrennt | behoben | Rückgängig überspringt gesperrte Kopien, lässt Foto und Seitendatei zusammen und kann wiederholt werden. „Medien“ und „Fotos ordnen“ nehmen die Seitendatei mit, „Umbenennen“ auch. Braucht ein anderes Foto sie noch (RAW neben JPG), bleibt sie liegen. | `Rueckgaengig_*`, `Ordnen_mit_seitendatei`, `T0830Rest_Ui.Medien` |
| 7 | Verknüpfungen umgehen das Kinderprofil unter Linux | behoben | `ChildWrite` und `ProtectedFolders` prüfen das echte Ziel. Lässt es sich nicht feststellen (Kreis), ist der Ort gesperrt. „Bilder erkennen“ und die Doppelte-Suche folgen keiner Verknüpfung. | `Zielpfad`, `Kind_linux`, `Doppelte`, `T0830Rest_Ui.Erkennen` |

## Pfade (Punkt 2)

Es gibt jetzt eine gemeinsame Prüfung der Schreibweise: `SichererPfad.Form`. `SichererPfad`, `Dokumentdatei` und `KreativSafe` (LocalPath, LocalFile, LocalDir) nutzen sie. Gesperrt sind `\\server`, `//server`, `/\server`, `\/server`, `\\?\UNC\`, `\\.\`, `\??\UNC\`, `\??\C:\`, `file:`, GLOBALROOT, Gerätenamen und alternative Datenströme. Ohne die neue Prüfung waren 16 von 60 Schreibweisen-Tests rot.

Dazu kommt eine Sperre für alle Programme mit Dokumenten (`Fremdpfad`): Steht in einer geöffneten Datei ein Pfad auf einen anderen Rechner, wird er vor dem ersten Zugriff außer Kraft gesetzt und oben im Programm genannt. Er bleibt lesbar im Dokument. Dateien im Netz, die jemand selbst auswählt oder selbst einträgt, gehen weiter.

Nachweis ohne Netz: Die Tests legen statt eines Servers eine lokale Falle an, die jeden Zugriff zählt.

### Geprüft und sicher

- 3D: `MeshIO`, `GlbDatei` (eingebettete Daten, Begleitdateien nur daneben)
- Web: `WebDesignModel`, Schriften und Medien, `WebDesignImport`, `WebsiteFiles`
- Bild und Grafik: `VectorKit` (nur eingebettete Bilder), `SvgSauber`
- Büro: Bilder in Odt, Odp, Docx, Pptx (nur aus dem Paket), Bewerbung, Karten, Shop
- Post und Kontakte: HTML-Mails, vCard-Fotos
- System: Vollpaket, Trendo-Abbild, Erweiterungen, Einstellungs-Import, Download-Verwaltung (nur http und https)
- CAD, Text, Tabelle, Präsentation: keine Pfade im Dokument
- Musikbibliothek, Foley, Briefvorlagen, Sammlungen, Zwischenspeicher für TV und Karten: eigene Daten im Datenordner
- Importe von Markdown, GPX, DXF, KiCad, CSV: nur die selbst gewählte Datei

### Behoben

- Brief: PDF, Word, Vorschau; Adressbuch
- alle Programme mit Trendo-Dokumenten über die gemeinsame Sperre (nachgestellt an Scannen, Formulare, Brief)
- Kreativprogramme über `KreativSafe`
- glTF-Bildverweise in `XrModels2`, Senderlisten, SVG-Pfad in W6, Links aus Dokumenten
- Datenordner-Umzug, Scan-Eingang, Mod-Werkstatt, Zwilling-Datenquellen, Web-Erweiterungen

### Offen

- Fremde Programme laden selbst nach: Blender, assimp, FFmpeg-Listen, LibreOffice. Trendo prüft nur die Datei, die es übergibt.
- Ein verbundenes Netzlaufwerk wie `Z:` gilt als eigener Ort.
- Der überwachte Ordner in „Abläufe“ ist eine eigene Einstellung und wird nicht eingeschränkt.
- In mehrzeiligen Textfeldern mit einem Pfad je Zeile steht kein Hinweis am Feld.
- Im Test über alle Programme lehnen sieben Programme die präparierte Datei ganz ab (doku, material, pixelspiel, server, erweiterung, figuren, mods). Dort ist nur belegt, dass dabei kein Zugriff entsteht.
- `\\?\C:\…` war in Dokumenten schon vorher gesperrt und bleibt es. Sehr lange gewöhnliche Pfade gehen.

Während der Arbeit fiel ein eigener Fehler auf: Tondaten in „Pixel-Spiele“ können zufällig mit `//` beginnen und wurden gesperrt. Das ist behoben. Ein Test öffnet jetzt alle Vorlagen und verlangt, dass keine gesperrt wird.

## Offene Eingaben (Punkt 3)

Angeschlossen sind die gemeinsamen Feld-Helfer (`BueroBox`, `GeldFeld`, `GsField`) und alle Felder, die erst beim Verlassen übernehmen. Eigene Anmeldungen haben die Zelle in „Tabelle“, der Text auf der Folie, Messwerte, Blöcke im Tagesplaner, Baukasten und Desktop-Editor. Der Weg ist überall `OffeneEingaben`; einen zweiten gibt es nicht.

Geprüft sind Strg+S, Autosichern, Notsicherung, Rückgängig und Wiederholen, Strg+W und Dokumentwechsel.

- Autosichern nimmt den Cursor nicht weg. Es wartet eine Sekunde Tipppause ab.
- Strg+S wirkt jetzt auch, solange eine Zelle oder ein Folientext offen ist. Bisher geschah dort nichts.

Der neue Test geht durch alle Programme, findet ihre Felder, tippt und liest die gespeicherte Datei. Vorher gingen dabei 142 von 297 Eingaben verloren, jetzt keine. Ein zweiter Test macht das für die Seiten ohne Trendo-Dokument.

Grenzen des Tests: höchstens 10 Felder je Programm aus der ersten Ansicht, je Feld ein Weg im Wechsel. Felder in anderen Ansichten laufen über dieselben Helfer, sind aber nicht einzeln belegt.

## Ungültige Eingaben (Punkt 4)

Text in einem Zahlenfeld wird mit Feldname und erlaubtem Bereich gemeldet. Er bleibt stehen, der Cursor steht in diesem Feld, gespeichert wird nicht. Beim Reiterwechsel nennt die Meldung das Dokument.

Umgestellt: Flyer (Beschnitt, Sicherheitsabstand), Film, POD, Spiele, Mode, Nähen, Architektur, CNC, Punktwolke, Animation, Prognose, Geldprogramme. Vorher sprangen 44 von 149 geprüften Zahlenfeldern still zurück.

Eine gemeldete Angabe hält die Arbeit nicht auf: Wer in ein anderes Feld klickt, behält dort den Cursor, und andere Befehle laufen nach der Meldung. Speichern und Export weisen sie weiter ab.

Offen sind 5 Felder in Verträge (`con-f-frist`, `con-f-kosten`, `con-f-laufzeit`, `con-f-verl`, `con-lead`). Das Programm wird in T-0829e2 umgebaut. Der Test nennt es in `NochStill`; nach der Umstellung dort streichen.

## Weitere Hinweise

- Die Prüfung von Verknüpfungen unter Linux ist mit nachgestellten Zielen unter Windows getestet, nicht auf einem Linux-Gerät.
- Verträge bekommen die Sperre für Arabisch und Hebräisch über `LetterPdf.Write`.
- `T0815Einzelaktionen` war schon auf dem Ausgangsstand rot: Die Zählung kannte „Fotos verwalten“ aus T-0828b nicht. Die Zahlen sind angepasst (118, 48, 113).
- Im alten Test „Preise“ (T-0820a) steht jetzt eine Zeile mehr: Die ungültige Angabe wird vor dem Export verbessert, weil sie den Export nun aufhält.

## Tests

Kein Volltest. Kein Ton, kein Netz, kein echter Papierkorb.

| Lauf | Ergebnis |
|---|---|
| Kern: T-0830 und alle geänderten Bereiche, nach dem Einmischen | 973 bestanden, 3 übersprungen |
| Oberfläche: T-0830, T-0829, T-0831, Programm-Erkenner (T-0828a), Geld, Barrierefreiheit, nach dem Einmischen | 387 Tests: 382 bestanden, 1 übersprungen, 4 rot (siehe unten) |
| Oberfläche: Hülle, Fenster, Film, POD, Spiele, Nähen, CNC, Architektur, Punktwolke, CAD, Notizen, Projektmappe, Kasse, Studios, vor dem Einmischen | 425 bestanden, 1 übersprungen |
| Oberfläche: Briefe, Fotos, Dateien, Rechte, Tabelle, Präsentation, Baukasten, Tagesplaner, Messen, Gestalten, vor dem Einmischen | 525 Tests: 515 bestanden, 6 übersprungen, 4 rot |

- Die 4 roten im letzten Lauf hatten eine Ursache in dieser Arbeit: Eine falsche Angabe hielt danach jeden Befehl auf. Das ist behoben, die vier Tests sind grün. Die Wiederholung des ganzen Blocks steht im „Nachtrag T-0830b“.
- Von den 4 roten nach dem Einmischen waren 3 der Test für ungültige Eingaben, der dort absichtlich auch Quiz, Kurse und Verträge prüfte. Quiz und Kurse sind seit T-0830b umgestellt.
- Der vierte, `T0829a2Bilder_Ui.Drehung`, konnte beim Aufräumen einmal seine eigene Testdatei nicht löschen, weil sie kurz gesperrt war. In den anderen drei Läufen war er grün. Ursache: siehe „Nachtrag T-0830b“.
- Übersprungen sind Tests, die Werkzeuge brauchen, die hier fehlen (zum Beispiel typst und das Wörterbuch).

## Nachtrag T-0830b

**Quiz und Kurse.** Punkte, Zeit der Frage, „Bestanden ab“, die Zahlen der Schätzfrage, Dauer der Lektion und „Quiz bestanden ab“ melden Ungültiges mit dem Feldnamen. Der Text bleibt stehen, Speichern und Export warten. Beim Tippen bleibt es im Quiz wie bisher beim roten Rand. Kommazahlen bei ganzen Werten (Sekunden, Prozent, Minuten) wurden im Quiz still abgeschnitten; sie werden jetzt ebenfalls gemeldet.

**Gesperrte Bilddatei.** Ja, Trendo hielt Bilder unter Umständen fest. Gibt man Skia einen Dateipfad, öffnet es die Datei mit einem vererbbaren Griff. Startet Trendo im selben Augenblick ein Hilfsprogramm, erbt es diesen Griff, und das Foto bleibt gesperrt, bis das Hilfsprogramm endet. Nachgestellt: gesperrt über die ganze Laufzeit des Hilfsprogramms, danach frei. Ohne Hilfsprogramm war in 8.800 Durchläufen keine Datei gesperrt. Dass genau das den einmaligen Fehlschlag von `Drehung` ausgelöst hat, ist wahrscheinlich, aber nicht beobachtet.
Alle 19 Stellen öffnen Bilder jetzt über `SkBild`. Tests (`T0830bBilddatei_Ui`): sofort löschbar auf acht Ladewegen mit heilen, gedrehten und kaputten Bildern; ein Hilfsprogramm hält nichts fest; kein Programm gibt Skia noch einen Pfad. Die beiden letzten waren vorher rot.

**Aufgefallen, nicht geändert.** Die Ansicht in „Punktwolke“ berechnet für jeden gezeichneten Punkt die Abmessungen der ganzen Wolke neu (`PointCloudView.Frame`). Bei großen Scans friert sie ein; der Test über alle Programme braucht deshalb für einen Teil 6 bis 9 Minuten.

| Lauf (Oberfläche) | Ergebnis |
|---|---|
| Quiz, Kurse, T-0829d, alle Programme: Textverlust und Ungültiges, Bilddatei | 127 bestanden, 1 übersprungen |
| Briefe, Fotos, Tabelle, Präsentation und Nachbarn, vollständig wiederholt | 528 Tests: 522 bestanden, 6 übersprungen, 0 rot |
| Programme mit geänderten Bildstellen | 186 Tests: 180 bestanden, 6 übersprungen, 0 rot |

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0830
- Verwendete Sprachen: C# (.NET 10, Avalonia)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Korrekturen in vorhandenem C#; eine zweite Sprache brächte hier nichts.
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: verlorene Eingaben 142 von 297 auf 0; still verworfene Zahlen 44 von 149 auf 5, alle in Verträge
- Offene Probleme: Zahlenfelder in Verträge; Dateien, die fremde Programme selbst nachladen; Linux-Teil nicht auf einem Linux-Gerät geprüft
