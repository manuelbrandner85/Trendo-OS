# T-0829a (V2) – „Bewerbung“ und „Karten“ als echte Arbeitsflächen

Ausgangspunkt `main` c78953d45 (0.9.144), Zweig `claude/T-0829a-bewerbung-karten`. Vorbilder nur als Bedienkonzept (Reactive Resume, Canva), kein fremder Code, keine neuen Pakete.

## Bewerbung & Lebenslauf

- **Mitte: die gesetzte A4-Seite.** Lebenslauf, Anschreiben und Deckblatt werden einmal gesetzt (`src/Trendo.Core/Buero/CvSatz.cs`). Aus denselben Teilen entstehen
  Bildschirm (`src/Trendo.App/SatzBlatt.cs`) und PDF (`SatzPdf`). Umbruch und Seitenzahl sind deshalb gleich.
- Text auf der Seite anklicken und dort schreiben. Eingabe übernimmt, Tab und Umschalt+Tab gehen weiter, Esc oder ein Klick daneben übernimmt auch.
  In mehrzeiligen Angaben macht Eingabe einen Absatz, Strg+Eingabe übernimmt. Foto anklicken wechselt es, Sprachstufe anklicken öffnet die Auswahl.
- **Links:** Abschnitte am Griff ziehen (oder Pfeiltasten), mit dem Auge ausblenden, umbenennen, eigene anlegen. Darunter alle Angaben des gewählten Abschnitts.
  Stationen und Ausbildung lassen sich ziehen, „Neueste zuerst“ stellt die alte Sortierung wieder her.
- **Rechts (im Trendo-Stil links, wie bei allen Programmen):** Vorlagen als Seitenbilder, Farbe auch als Hex, Schrift, Größe, Abstände, Überschriften Deutsch oder Englisch, Prüfung, Fristen.
  In „Einfach“ öffnet „Vorlage und Farbe“ diesen Bereich.
- Anschreiben und Mappe zeigen ihre echten Seiten, der Brief wird auf der Seite geschrieben.
- JSON Resume einlesen und schreiben.

## Karten & Einladungen

- Die vorhandene Zeichenfläche `VectorEditor` (Logo, Animation, Flyer) wird weitergenutzt und erweitert, keine zweite gebaut. Neues ist einzeln zuschaltbar.
- Text, Bilder und Formen ziehen, skalieren, drehen; Einrasten an Mitte, Rand und anderen Elementen mit sichtbarer Linie (Alt: frei); Mehrfachauswahl, Gruppen,
  Pfeiltasten in Millimetern, Text mit Doppelklick auf der Karte schreiben.
- Links Vorlagen, Text, Bilder, Formen mit eigenen Ornamenten, Ebenen (ziehen, ausblenden, sperren). Rechts der Inspektor.
- Seiten und Druck-PDF nutzen dasselbe Dokument wie die Fläche. Neu: Umschläge C6/DL mit Anschrift aus der Gästeliste.

## Alte Funktionen – alle vorhanden

Bewerbung:
- [x] Vorlagen leer, Beispiel, Ausbildung; erster Schritt „Namen eintragen“
- [x] alle Angaben zu Person, Stationen (mit Art), Ausbildung (mit Note), Kenntnissen, Interessen, Sprachen mit Stufe, Unterschrift, Foto
- [x] hinzufügen, löschen, umsortieren (▲/▼ ersetzt durch Ziehen und Pfeiltasten)
- [x] drei Layouts (Auswahlliste ersetzt durch Seitenbilder), Akzentfarben, Prüfung, Fristen
- [x] Stelle, Stichwort-Abgleich, Entwurf, KI-Entwurf, Wortzahl, Übergabe an „Briefe schreiben“
- [x] Mappe mit Deckblatt und Anlagen, Übersicht mit Status, Fristen, Nachfassen
- [x] Exporte PDF, Word, ATS-Text, Anschreiben, Mappe, CSV; Ablegen von Foto und Anlagen

Karten:
- [x] alle Vorlagen und Formate, Seiten mit Miniaturen, erster Schritt
- [x] Text mit Schrift, Größe, Farbe, Ausrichtung, fett, kursiv, Höhe (jetzt „Oben (mm)“ und Ziehen), löschen
- [x] Seitenhintergrund, Hintergrundbild mit Lage, Grundfarbe, Datum, Ort, Antwort bis
- [x] Beschnitt, Marken, Prüfung, Gästeliste mit Schnelleintrag, Antworten, CSV
- [x] Exporte Druck-PDF, Serienkarten, CSV; Ablegen von Foto und Gästeliste

Weggefallen: keine.

## Alte Dateien

Alte Lebensläufe und Karten laden unverändert. Neue Angaben stehen nur in der Datei, wenn sie benutzt werden.
(Berichtigt mit T-0829a2: Für Karten stimmte das in diesem Paket noch nicht. Kennung, Art, Drehung, Deckkraft, Zeilenabstand, Gruppe, gesperrt und ausgeblendet
standen nach bloßem Laden und Speichern auch mit ihren Standardwerten in der Datei. Seit T-0829a2 bleiben sie weg, mit Test.)
Einmaliger Vergleich alter gegen neuer PDF-Satz (3 Vorlagen, kurz und lang, je 6 PDFs): gleiche Seitenzahl, Wörter höchstens 0,25 pt verschoben. Einzige gewollte Abweichung:
der Aufzählungspunkt bleibt beim Seitenumbruch bei seiner Zeile.

## Tests

| Lauf | Ergebnis |
|---|---|
| Oberfläche `T0829a` (Bewerbung und Karten, mit echten Pixeln) | 22 grün |
| Oberfläche „Einfach“-Wächter, Export-Wächter, `BueroStudios`, `BueroAusbau`, `T0828aErkenner`, `VectorStudios`, Flyer (Endstand) | 36 grün |
| Oberfläche breit: Logo, Briefe, Menüleiste, Sichern, `DesignPaket1`, Einfachheit, Barrierefreiheit, Symbole u. a. | 157 grün, 3 rot, 3 übersprungen. Die 3 roten sind behoben und im Lauf darüber grün; der breite Lauf wurde danach nicht wiederholt |
| Oberfläche Bewerbung, Karten und alle mit diesen Wörtern im Namen (vor den letzten Korrekturen) | 85 grün, 2 übersprungen (brauchen lokale KI) |
| Core: `T0829a`, Büro, Briefe, Vektor, Vorbilder, Kataloge (Endstand) | 137 grün, 5 übersprungen (alte Tests mit eigener Voraussetzung) |

Seitenvergleich: alle drei Vorlagen mehrseitig, jedes Textstück auf dem Bildschirm gegen das PDF, Abweichung höchstens 0,6 mm.

Durch die Wächter gefunden und behoben: zu viele Knöpfe in „Einfach“ (Ziehgriffe sind jetzt keine Knöpfe mehr), Gestaltung in „Einfach“ ohne eigenen Weg (neuer Knopf),
ein Foto in die Lücke zwischen zwei Kartenseiten gezogen wurde nicht angenommen.

Angepasste Bestandstests, jeweils weil die Bedienung jetzt anders ist: `BueroStudios_Ui` wählt die Vorlage über ihr Seitenbild statt über die Auswahlliste, prüft den Betreff
in der gesetzten Seite statt in einem Textfeld der Vorschau und klickt Karten-Text auf der neuen Fläche an. Im Erkenner-Wächter sind die Ausnahmen für beide Programme entfernt.
Im „Einfach“-Wächter stehen die neuen Bedienelemente mit ihrem Ersatzweg, im Export-Wächter bekommt der Umschlag-Export Beispielgäste.

Bilder: beide Programme leer und mit Inhalt gezeichnet und angesehen, über alle vier Stile, dunkel und hell, 1600 × 1000 und 1280 × 800 verteilt (nicht jede Kombination).
Dabei behoben: Wörter neben Griff und Auge in „Einfach“, dunkle Übersicht im hellen Modus, zu blasse Ampelfarben in Hell, springende Kartenfläche beim Anklicken.
Neuzeichnen einer offenen Seite, gemessen neben einem laufenden Testlauf: meist 33 bis 118 ms, einmal 224 ms (Gästeliste). Die erste Öffnung nach dem Programmstart ist nicht gemessen.

## Offen und nicht geprüft

- LinkedIn-Export einlesen (CV-13 bleibt „teilweise“), Lebenslauf-Webseite (CV-15) und Online-Antwortseite für Gäste (KA-11).
- Englisch betrifft Überschriften, Sprachstufen und Zeiträume; eigene Texte übersetzt Trendo nicht.
- „Einfach“ zeigt beim leeren Lebenslauf rund 36 Knöpfe (Grenze 40).
- Kein Volltest (nach Vorgabe). Nicht gelaufen: `BueroEchtlauf_Ui`, weil es LibreOffice startet. Word-Dateien sind nur mit dem eigenen Leser geprüft.
- Keine Bedienung am installierten Programm, kein echter Druck.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Programme Bewerbung und Karten
- Verwendete Sprachen: C#
- Rust eingesetzt: NEIN. Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende Avalonia-Oberfläche und PDFsharp-Satz, kein Leistungsengpass
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: Seite und PDF decken sich auf 0,6 mm; vorher war die Vorschau eine Nachbildung mit geschätzter Seitenzahl
- Offene Probleme: siehe „Offen und nicht geprüft“
