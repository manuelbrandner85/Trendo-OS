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

**Aufgefallen, nicht geändert.** Die Ansicht in „Punktwolke“ berechnet für jeden gezeichneten Punkt die Abmessungen der ganzen Wolke neu (`PointCloudView.Frame`). Bei großen Scans friert sie ein; der Test über alle Programme braucht deshalb für einen Teil 6 bis 9 Minuten. Behoben im „Nachtrag T-0830c“.

| Lauf (Oberfläche) | Ergebnis |
|---|---|
| Quiz, Kurse, T-0829d, alle Programme: Textverlust und Ungültiges, Bilddatei | 127 bestanden, 1 übersprungen |
| Briefe, Fotos, Tabelle, Präsentation und Nachbarn, vollständig wiederholt | 528 Tests: 522 bestanden, 6 übersprungen, 0 rot |
| Programme mit geänderten Bildstellen | 186 Tests: 180 bestanden, 6 übersprungen, 0 rot |

## Nachtrag T-0830c

**Umbenennen.** Ist eine Datei gesperrt, rollen Umbenennen, Rückgängig und „Downloads sortieren“ vollständig zurück; kein Foto bleibt unter einem Zwischennamen liegen. Das Protokoll liegt vor der ersten Umbenennung auf der Platte. Stürzt Trendo mittendrin ab, bekommen die Dateien beim nächsten Start ihre alten Namen, mit einer Meldung.

**Escape und Rückgängig.** Das Autosichern gehört jetzt zur laufenden Eingabe. Escape stellt den Wert vom Öffnen des Feldes wieder her, auch in der Datei. Beliebig viele Zwischenstände sind ein Rückgängig-Schritt. Der Weg ist zentral (`OffeneEingaben`) und gilt für alle Felder der Programmhülle, dazu Tabelle, Folie, Messwerte, Tagesplaner, Baukasten und Desktop-Editor.

Der Test über alle Programme zeigte dabei drei weitere Fehler, ebenfalls behoben: In Comic und Messwerte sprang der Cursor beim Autosichern aus dem Feld auf die Zeichenfläche. Anlagen-Monitor und Baukasten schrieben halb Getipptes seit T-0830 schon beim Autosichern in ihre Datei; es liegt jetzt wieder nur in der Notsicherung. Strg+Enter beendet den Text auf Folie und Baukasten-Seite, statt eine neue Zeile zu schreiben.

**Offenes Feld und sein Objekt.** Das Textfeld auf der Folie merkt sich das Objekt statt der Stelle in der Liste. Beim Zwischensichern wird nie etwas entfernt. Dasselbe Muster ist im Baukasten, bei Podcast-Kapiteln, Chatbot-Antworten und Gradtagen der Heizung behoben. Quiz, Karten, Stammbaum und Konsole sind durchgesehen: Dort entfernt ein geleertes Feld keinen Listeneintrag.

**Fremde Pfade.** `\\/server\share`, `\/\server\share` und `///server/share` werden erkannt, auch in Anführungszeichen. „//TODO Einkaufen“, „//---“ und „//cdn.beispiel.de/a.js“ lösen keinen Hinweis mehr aus.

**Zahlen.** „1.234,56“, „1,234.56“, „1.234.567“ und „0.125“ werden angenommen. „1.234“ bleibt mehrdeutig und wird gemeldet. Die Formeln der Tabelle und die Nachhilfe-Prüfung haben eigene Regeln und sind unverändert.

**Adressbuch.** Fehlt ein Foto (Netzlaufwerk, gelöscht), steht das auf der Karte und in der Meldung nach der Ausgabe. Meldungen und Fehler des Adressbuchs waren bisher überhaupt nicht zu sehen; sie stehen jetzt über der Liste.

**Reste.**
- Punktwolke: Die Maße werden einmal berechnet und bei einer Änderung neu. Messwerte unten.
- Helles Design: Warn-, Erfolgs-, Fehler- und Goldtexte kommen aus zentralen Farben (`TextWarn`, `TextGut`, `TextFehler`, `TextAkzent`). Zehn Programme sind in allen drei Stilen auf 4,5 : 1 geprüft.
- Beschädigte Sicherung: Wiederherstellen meldet es. Das offene Dokument bleibt, die Sicherung bleibt liegen. Gilt auch für ältere Fassungen.
- `null` in einem reinen Textfeld gilt als leer. Als Liste, Zahl, Kennung oder Art bleibt es ein Schaden.
- KI-Leiste: „Schließen“ steht oben rechts und ist auch bei 700 Pixel Höhe zu sehen.

**Offen.**
- Die Zahlenfelder im Zeichenprogramm (Konturbreite, Ecken, Schriftgröße) geben den Cursor schon nach der ersten Ziffer ab. Das war vorher so und hat nichts mit dem Autosichern zu tun.
- Helles Design, Rest: Gemessen wurden alle Seiten im Mac-Stil nach dem Umbau der Schriftfarben, noch 346 Stellen unter 4,5 : 1. Zum Teil liegen sie knapp darunter (graue Schrift auf grauer Fläche, 3,95 : 1). Zum Teil ist es dunkle Schrift auf Flächen, die immer dunkel bleiben (3D-Druck, Code, Recherche, 3D-Scan, Erweiterungen, Lernkarte). Windows- und Trendo-Stil sind nach dem Umbau nicht noch einmal ganz vermessen.
- Das Laden sehr großer Dokumente (3,6 MB) ist nicht schneller geworden.

| Messung | vorher | nachher |
|---|---|---|
| Punktwolke, 10.000 Punkte, je Bild | 7430 und 6009 ms | 49 und 27 ms |
| Punktwolke, 30.000 Punkte, je Bild | 65.692 und 67.833 ms | 41 und 47 ms |
| Punktwolke, 1 Mio. Punkte | hochgerechnet 13.710 s | 537 ms, nach Drehen 228 ms |
| Programme im hellen Design, Stellen unter 4,5 : 1 (Mac, Windows, Trendo; vor dem Umbau der Schriftfarben) | 534, 534, 513 | 124, 124, 95 |

| Lauf | Ergebnis |
|---|---|
| Kern: T-0830, T-0829, T-0831, Dateien, Quiz, Business, Tabelle und Nachbarn | 981 bestanden, 1 übersprungen |
| App: T-0830, Nachbarn | 796 bestanden, 9 übersprungen |

## Nachtrag T-0830d (Gegenprüfung von 44436a5f)

Grundlage: T-0830c, main 0.9.152 (60b9cf9a) und `claude/T-0829f6-fix` (20c1c185).

**Autosicherung beim Leeren (Blocker).** Wer ein Feld leerte und weitertippte, verlor nach einer Autosicherung Cursor und Text. Grund: Beim Neuzeichnen übernahm das alte Feld seinen leeren Stand ein zweites Mal. Jetzt reicht das alte Feld seinen Stand an das neue weiter: leer, Text, Cursor, Auswahl und Ursprung. Endgültig übernommen wird nur beim echten Verlassen. Der Test geht durch alle Programme und alle Felder der ersten Ansicht: leeren oder halb tippen, sichern, weitertippen, auch mit Escape. Das Ergebnis muss dasselbe sein wie ohne Autosicherung. Von den vier Arten kommen je Feld zwei dran, mit `TRENDO_T0830D_ALLES=1` alle vier.

Der Test fand weitere Stellen, alle behoben: Holzbau legte für die halbe Zahl eine Platte im Lager an, Server ein halb getipptes Netz, Quellen eine halb getippte Sammlung (auch nach Escape). Außerdem konnte der gemerkte Text eines Feldes im gleichnamigen Feld eines anderen Dokuments landen, wenn man direkt nach der Autosicherung das Dokument wechselte. Das prüft die Stelle jetzt.

**Zwischenwerte beim Zeichnen (W1).** Eine zu kleine Stoffbreite ließ die ganze Seite mit einem Fehler enden. Jetzt steht ein Hinweis dort, wo sonst der Stoffplan liegt, und das Feld behält den Cursor. Die Hülle fängt das für Fläche, unteren Bereich, Eigenschaften und Statuszeile jedes Programms ab. Geprüft in allen Programmen mit leer, 0, -1, 0,01, 1 und 99999999. Betroffen war nur „Kleidung & Produkte“, dort fünf Felder: Größen, Farben, Stoffbreite, Material- und Lohnkosten.

**Umbenennen mit Namenskette (W2).** Jede Datei geht beim Zurückrollen über ihren Zwischennamen, und ihr Stand steht einzeln im Protokoll. Bleibt eine Datei gesperrt oder bricht Trendo ab, behält auch zweimaliges Aufräumen alle Namen.

**Abgelehnte Eingabe (W3).** War ein Zwischenstand schon gesichert (Raumhöhe „7“) und wird der fertige Text abgelehnt, kommt der Ursprung ins Dokument zurück. Der Text bleibt zum Verbessern im Feld. Im Garten wandert das Beet nicht mehr mit.

**Webadressen (K1).** „//cdn.beispiel.de/a.png“ ist in `url`, `link`, `website`, `webseite`, `homepage`, `adresse`, `webadresse`, `href` und Feldern auf `…Url` gewöhnlicher Text. Diese Felder gehen nur an den Browser. Netzpfade (`\\server\…`, `//server/share`, IP-Adressen, `c$`) bleiben auch dort gesperrt, und in Dateifeldern bleibt alles wie bisher.

**Beträge (K2, K3).** „1 234,56“ gilt, auch mit geschütztem oder schmalem Leerzeichen. „1.234“ ist als Betrag überall 1234: Geld, Rechnungen, Verträge, Bankdatei, KI-Aufträge. „12.50“ und „0.125“ bleiben Dezimalzahlen. Beim Einlesen einer Bankdatei geht dadurch keine Zeile verloren.

**Verträge.** Zahlen, Daten und Beträge melden sich wie in allen Programmen, und der falsche Text bleibt stehen. Die Ausnahme im Test ist gestrichen. Wer einen abgelehnten Wert auf den alten zurückstellt, sieht die Meldung auch nicht mehr; das gilt überall.

**Nach dem Zusammenführen.** Verträge und PDF-Werkstatt prüfen Netzpfade je Datei selbst (T-0829e2). Die allgemeine Sperre aus T-0830 griff dort zusätzlich und verdeckte „Zugriff erlauben“; sie ist für diese beiden Programme aus. Die neue PDF-Vorschau gab Skia einen Dateipfad, jetzt öffnet sie Bilder wie alle anderen.

**Programmfenster schließen.** Die Rückfrage folgt den Regeln aus T-0829f6: Der zweite Klick eines Doppelklicks ist keine Antwort. Dabei fiel eine Lücke auf: Bei einfachen Feldern (Stammbaum, Datum) nahm schon das Drücken auf „Schließen“ den Cursor weg, der Text wurde abgelehnt, und das Fenster ging ohne Frage zu. Jetzt kommt die Frage, und der Text steht wieder im Feld. Rückgängig, Wiederholen und „Stand zurückholen“ prüfen erst, ob die Eingabe passt, und übernehmen sie dann.

Nur im Test: Die Testuhr aus T-0829f6 begann vor der echten Uhr. Je nach Reihenfolge schlug deshalb der erste Test mit einer Rückfrage fehl. Sie schließt jetzt an die echte Uhr an.

**Offen.**
- „1.234“ gilt auch bei Mengen in Rechnungen als 1234. Wer 1,234 kg meint, muss das Komma benutzen.
- Auf den Geschäftsseiten Markt und Betrieb wird ein unlesbarer Betrag weiterhin still zu 0. Das war vorher so.
- Der Umbau der Schriftfarben betrifft rund 175 Dateien. Bei parallelen Zweigen sind Konflikte möglich.

| Lauf | Ergebnis |
|---|---|
| Vor den Korrekturen | rot: 7 in der App (Eingabe), 2 in der App (Zwischenwerte), 21 im Kern |
| Kern, nach dem Zusammenführen: T-0829 bis T-0831, Finanzen, Rechnungen, Bank, Verträge, Pod, Dateien und Nachbarn | 1778 bestanden, 1 übersprungen, 0 rot |
| App, nach dem Zusammenführen: T-0829, T-0830, T-0831, T-0825, T-0716, T-0774 und Nachbarn | 3 rot: 2 neue Tests zum Programmfenster, 1 Testuhr. Behoben und mit T-0829a2, a3 und f wiederholt: 310 bestanden, 0 rot |
| App, Endstand: T-0830, Geld, Verträge, Mode, Garten, Heizung, Holz, Server, Stammbaum, Comic und Nachbarn | 376 bestanden, 9 übersprungen, 1 rot: „HTTP-Quelle mit echtem Server“ lief in 10 s Zeitgrenze; danach dreimal einzeln bestanden. Der Test ist hier nicht geändert, im Programmteil nur die Prüfung auf Netzpfade bei Dateiquellen |
| App: Felder mit allen vier Arten (`TRENDO_T0830D_ALLES=1`), vor dem Zusammenführen | 87 bestanden, 1 rot (Sammlung in Quellen), behoben und mit eigenem Test belegt |
| App: Zwischenwerte in allen Programmen, vor dem Zusammenführen | alle Teile bestanden, nach der Korrektur auch „Kleidung & Produkte“ |

Nicht gelaufen: der Volltest.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0830
- Verwendete Sprachen: C# (.NET 10, Avalonia)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Korrekturen in vorhandenem C#; eine zweite Sprache brächte hier nichts.
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: verlorene Eingaben 142 von 297 auf 0; still verworfene Zahlen 44 von 149 auf 5, alle in Verträge
- Offene Probleme: Zahlenfelder in Verträge; Dateien, die fremde Programme selbst nachladen; Linux-Teil nicht auf einem Linux-Gerät geprüft

## Nachtrag T-0830e

Abnahme T-0830d: ein Blocker und zwei kleinere Punkte.

### 1. Zahlen aus KI- und Claude-Antworten (Blocker)

Ursache: JSON-Zahlen wurden als Rohtext weitergereicht. `{"stunden":1.250}` kam als „1.250“ an, und `Finance.ParseAmount` liest das seit T-0830d deutsch als 1250.

Behoben an einer Stelle: `Finance.JsonText` / `Finance.JsonZahl` lesen JSON-Zahlen invariant und geben sie so weiter, dass Beträge, Zahlenfelder und Leser mit Punkt den gleichen Wert sehen:
- 1.250 wird „1.25“
- 0.125 bleibt „0.125“
- 2.375 wird „2,375“
- 1250 bleibt „1250“

Angeschlossene Wege:
- Programm-Assistent und „Inhalt ändern“ (`Assist.cs`). Dazu gehören Preise, Heizung, Technik und alle Programme mit KI-Aktionen.
- Studio-Abläufe (`StudioWorkflow`). Alle Adapter lesen dort: Geld, Kalkulation, Reisekosten, DreiD, Modell, Spiele, Business.
- Claude-Brücke „feld_setzen“.

Weitere JSON-Leser, die nicht angeschlossen werden mussten:
- Spielbibel: Zahlen landen dort nur in Textfeldern.
- Datei-Leser: sie lesen eigene Dateien, keine KI-Antworten.

Sie lesen keine Beträge aus KI-Zahlen.

Eine Zeichenkette „1.250“ bleibt deutsch gelesen (1250). Die Vorschau zeigt sie jetzt eindeutig: „1.250 (als Zahl: 1250)“.

### 2. Markt und Betrieb

Unlesbare Eingaben werden nicht mehr still zu 0. Betroffen sind diese Felder:
- Mitbewerberpreis
- Testziel und Ergebnis
- Tarifpreis
- Kontaktwert
- Einkauf, Verkauf, Bestand, Liefertage, Verkauf je Tag

Das Feld wird mit einer Meldung abgelehnt. Der Text bleibt stehen, und der Cursor geht ins Feld. „50 %“ und „12,50 €“ werden richtig gelesen; ein leeres Feld bleibt 0. Gespeicherte Listen laden unverändert, weil sich ihr Format nicht ändert.

### 3. Kontrast im hellen Design

„Erlös“ (Preise) und „6 kW“ (Heizung) erreichten vorher 2,98 bis 3,17 : 1. Sie nutzen jetzt die Schriftfarbe für Gold. Gemessen werden die vier Stile hell; dunkel ist unverändert.

### Tests

- Rot vor der Korrektur:
  - Core `T0830eTests`: 13 von 23
  - App `T0830e_Ui`: 7 von 9 (Kontrast hell in vier Stilen, Markt, Betrieb, Claude-Brücke)
- Grün danach:
  - Core: T0830e, Assist, AssistChain, StudioWorkflow, PromptAction, Finance (129)
  - App: T0830e, Markt, Betrieb, BusinessFeedback, ClaudeBridge, T0820a, T0823a (69)
- `T0823a Netzplan_rechner` prüfte noch das alte Verhalten aus der Zeit vor T-0830d (Feld springt zurück). Jetzt prüft er, dass der abgelehnte Text im Feld bleibt.

Nicht gelaufen: der Volltest.

## Nachtrag T-0830f

Nachprüfung T-0830e: zwei Blocker und zwei kleinere Punkte.

### 1. Rückschritt bei „Inhalt im Dokument ändern“

T-0830e hatte JSON-Zahlen für diesen Weg in „2,375“ umgeschrieben. `AssistChain.ValueFor` las das als Text, und `CheckEdit` lehnte ab („die KI wollte Text eintragen“).

Jetzt bleibt die Zahl dort JSON-Text, wie auf 2c2bb59c. `ValueFor` liest sie als JSON: 2.375 ist 2,375. Die Vorschau dieses Wegs zeigt keine deutsche Lesart mehr, weil sie dort nicht gilt. Die übrigen KI-Wege (Assistent mit Feldern, Studio-Abläufe, Brücke) behalten die Umschreibung aus T-0830e.

### 2. Zahlenleser mit stillem Tausender-Irrtum

Diese Leser lasen deutsch mit Tausenderpunkt, ohne die Dreiergruppe zu prüfen („0.5“ wurde 5, „29.99“ wurde 2999). Sie folgen jetzt der Regel von `Finance.ParseAmount`, über das neue `Finance.TryParseAmount`:
- POD-Preis-Adapter
- Tabellen-Adapter (KI-Zellen)
- Kasse: Rabatt und gegebener Betrag
- POD-Studio: Wunschgewinn. Unlesbares meldet sich jetzt, statt still nichts zu tun.
- Alltag: Minuten, Einheiten, Geld umrechnen. Beim Geldumrechnen steht die Lesart von „1.085“ sichtbar dabei.

Gesucht habe ich systematisch nach `NumberStyles.Number`, `AllowThousands` und `double.Parse(…, De)`. Leser mit `Replace('.', ',')` oder `NumberStyles.Float` lehnen „1.25“ ab statt es falsch zu lesen; sie bleiben, wie sie sind.

Neu ist außerdem: „1.25,5“ und „1,23.5“ sind in `ParseAmount` und in der Tabellen-Formel keine Zahl mehr, statt still 125,5. Tausenderstellen gelten nur in Dreiergruppen.

### 3. Claude-Brücke „feld_setzen“

Die Brücke prüft das Feld sofort. Lehnt das Programm ab (geworfen oder als eigene Meldung), bekommt Claude den Satz zurück: „Das Programm hat … nicht übernommen: … Der Text steht noch im Feld, gesetzt ist er nicht.“

### 4. Pflichtwerte in Markt und Betrieb

Tarifpreis, Mitbewerberpreis und Testziel werden verlangt, wenn sie leer sind. Kontaktwert, Einkauf, Verkauf, Bestand, Liefertage und Tagesabsatz dürfen leer 0 bleiben.

### Tests

- Rot vor der Korrektur:
  - Core `T0830fTests` und `T0830eTests`: 23 rot
  - App `T0830f_Ui`: 4 von 4
- Grün danach:
  - Core: T0830, Assist, PromptAction, Sheet, Finance, Pod, Kasse, Haushalt, Rechnung, Bank, Zahl (721)
  - App: T0830e/f, Markt, Betrieb, BusinessFeedback, ClaudeBridge, Helfer, PodStudio, Kasse, T0780, AssistChain, T0823a, StudiosAlle, T0820a (256 bestanden). Dazu 3 Echt-KI-Läufe, die nur mit Schalter laufen; sie werden sichtbar als übersprungen gemeldet.
- `BusinessFeedbackTests.Tier_add_confirms` trägt jetzt einen Preis ein, weil er Pflicht ist.

Nicht gelaufen: der Volltest.

## Nachtrag T-0830g

Nachprüfung T-0830f: ein vorbestehender Blocker und ein kleiner Punkt.

### 1. „Inhalt ändern“ mit Zeichenketten in Zahlenfeldern

Schrieb die KI eine Zeichenkette wie "1.250" an eine Stelle mit einer Zahl, las `AssistChain.ValueFor` sie als JSON-Zahl (1,25). Die Vorschau zeigte nur „1.250“.

Jetzt gilt:
- `Assist.cs` merkt sich, dass eine Zeichenkette kam (`AssistChain.WertIstText`).
- An einer Stelle mit einer Zahl liest Trendo die Zeichenkette nach der Trendo-Regel (`ParseAmount`): „1.250“ ist 1250, „1.500,00“ ist 1500.
- Mehrdeutiges („1.25,5“, „1,23.5“, „12..5“) wird mit einem Satz abgelehnt, nichts wird geändert.
- Die Vorschau zeigt den gelesenen Wert: „„1.250“ → 1250 in einem Zahlenfeld“ oder „… keine eindeutige Zahl, wird abgelehnt“.
- Zeichenketten in Textfeldern bleiben Text. JSON-Zahlen bleiben wie in T-0830f.

### 2. Bank-CSV (`Finance.ImportCsv`)

`Finance.ImportCsvGeprueft` meldet übersprungene Zeilen mit Anzahl und Zeilennummern, im Satz wie bei der Bank-CSV. `ImportCsv` behält seine Schnittstelle. Fehlt die Datumsspalte, gibt es jetzt eine verständliche Meldung statt eines Absturzes. Ein Aufrufer in der Oberfläche fehlt im Code; die Meldung steht für den ersten bereit.

### Tests

- Rot vor der Korrektur: Core `T0830gTests` 9 von 14.
- Grün danach:
  - Core: T0830, Assist, Finance, W5Finance, PromptAction, Bank (602)
  - App: Assist, T0780, T0707, T0830e/f, ProgramKi (38). Dazu 1 Echt-KI-Lauf, der nur mit Schalter läuft; er wird sichtbar als übersprungen gemeldet.

Nicht gelaufen: der Volltest.
