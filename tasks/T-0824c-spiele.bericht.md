# T-0824c Klang & Tisch – Bericht

Zweig `claude/T-0824c-spiele`, Basis `3604e1e01` (0.9.140). Nicht nach main, kein Merge, kein Release.

## Was gebaut wurde

### STUDIO-GAMEAUDIO-01 „Spiel-Sound & Musik“ (`spielklang-programm`)
- Kern `src/Trendo.Core/Spiele/Klang/`: Klang-Erzeuger mit 14 Arten und fester Saat, Ereignisse, Musik nach Spiellage, Mischpult, Lautheit, MIDI, Klangpaket.
- Oberfläche `MainWindow.Spielklang.cs`, `MainWindow.SpielklangAnsicht.cs`, `SpielklangCanvas.cs`: Klänge, Ereignisse, Musik, Mischpult, Probelauf, Lizenzen.
- KI-Aktion `klang.anlegen`: ein neues Ereignis mit Klängen, Vorhandenes bleibt gleich.

### STUDIO-BOARDGAME-01 „Brettspiele entwerfen“ (`brettspiel-programm`)
- Kern `src/Trendo.Core/Spiele/Brett/`: Plan in Millimetern, Kartenserien, Symbole, Regelheft, exakte Chancen, Partie, Simulation, Druckbogen, Schachtel, 3D-Teile.
- Oberfläche `MainWindow.Brettspiel.cs`, `MainWindow.BrettspielAnsicht.cs`, `BrettspielCanvas.cs`: neun Ansichten vom Plan bis zum 3D-Teil.
- KI-Aktion `karten.anlegen`: eine neue Kartenserie. Notiz und Namen der Spielenden sieht die KI nicht.

### Gemeinsam
- Exporte beider Studios bekommen eigene Dateinamen („Titel – Druckbogen Wegkarten.pdf“). Vorher überschrieben sich Exporte mit gleicher Endung.
- Gemeinsame Listen am Ende ergänzt, Zähl-Tests auf 119, 97, 143 und 114.
- Studiobilder lokal mit FLUX.2 [klein] 4B erzeugt, Herkunft in `docs/design/STUDIOBILDER.json`.
- Schema für die Anbindung an „Pixel-Spiele“: `docs/programme/spielklang-programm/SCHEMA.md`. Die Anbindung selbst macht die Zusammenführung.

## Anforderungen je Studio

| Spiel-Sound & Musik | Stand |
|---|---|
| Klang-Erzeuger mit Reglern, Varianten mit fester Saat | erfüllt |
| Ereignisse mit Varianten, Zufall in Grenzen, Wichtigkeit, Höchstzahl | erfüllt |
| Musik in Ebenen und Abschnitten, taktgenauer Wechsel, Probelauf mit Lage-Regler | erfüllt |
| Noten- und Schlagzeugraster, nahtlose Schleifen | erfüllt |
| Mischpult, Absenken bei Sprache, Lautheit nach EBU R128 | erfüllt, Prüfton −23 dBFS misst −23,0 LUFS |
| Eigene Aufnahmen und freie Klänge mit Lizenzliste | erfüllt, ohne Lizenz kein Export |
| WAV, OGG und `spielklang.json` | erfüllt |
| Beigaben für Godot und Unreal | **teilweise**: Skripte liegen bei, in keiner Engine ausgeführt |

| Brettspiele entwerfen | Stand |
|---|---|
| Plan-Editor in mm, Quadrat- und Sechseckraster, Wege | erfüllt |
| Karten, Plättchen, Marker aus Vorlage und CSV, eigene Symbole | erfüllt |
| Regelheft mit Prüfung auf Lücken | erfüllt |
| Würfel, Beutel, Stapel exakt gerechnet | erfüllt, Werte unten |
| Testpartie an einem PC, Zugprotokoll, Rückgängig | erfüllt |
| Simulation mit fester Saat und Streuung | erfüllt, ohne Entscheidungen der Spielenden |
| Druckbogen mit Beschnitt, Schnittmarken, Duplex | erfüllt, im PDF gemessen, nicht ausgedruckt |
| Faltschachtel, 3D-Teile, PDF, PNG, CSV, STL, 3MF | erfüllt, nicht gedruckt |

Beide Studios: 15 Katalogfunktionen, Speichern und Laden, Menüleiste, Programmordner mit Katalogeintrag 0.9.141, Ampel grün.

## Nachgerechnet und gemessen
- Chancen gegen getrennt gerechnete Werte: 7/12, 21/1296, Erwartungswert 15869/1296, Beutel 3903/9139 und 70/210, Stapel 0,3483. Simulation gegen drei exakt gerechnete Rennen.
- PDF mit pypdf 7.1.1: A4 210,00 × 297,00 mm, Kontrolllinie 100,00 mm, Karte 63,0 × 88,0 mm, Plan 277 × 190 mm.
- STL und 3MF mit getrenntem Leser: 0 offene Kanten, 2,176 cm³, 16 × 16 × 28 mm (`reports/T-0824c/logs/brett-fremde-leser.txt`).
- Klänge als Samples: Länge, Spitze, Gleichanteil, Ende, Schleifennaht, Wechsel auf das Sample. Nichts wurde abgespielt.
- Klangpakete (WAV, OGG, Godot, Unreal) und Brettspiel-Exporte (7 PDF, PNG, 3MF, STL, CSV) ohne Benutzername und Benutzerpfad; beim Klang als dauerhafter Test.

## Tests (gezielt, kein Volltest)
- Eigene Kerntests: `T0824c_Klang` 58 grün, `T0824c_Brett` 17 grün.
- Eigene UI-Tests: `T0824cKlang_Ui` 7 grün und 1 übersprungen, `T0824cBrett_Ui` 12 grün und 1 übersprungen. Übersprungen ist jeweils der Echtlauf, der getrennt lief.
- Echtlauf mit qwen3:14b: Klang 1 von 1, Brettspiel nach den Korrekturen 3 von 3 (13, 25 und 106 s).
- Kern, gezielter Filter: 741 Tests, 740 grün, 0 rot, 1 übersprungen.
- App, 54 gezielte Klassen: 447 Tests, 443 grün, 2 übersprungen, 2 rot. `ProgramCatalog_Ui` lief gegen einen Build von vor dem Katalog, `UebersichtEinfach_Ui` brauchte die neuen Studios in `einfach-vorher-ausgeblendet.txt`.
- Nachlauf: beide Klassen plus die eigenen UI-Tests, 27 Tests, 25 grün, 0 rot, 2 übersprungen (Echtläufe).

## Rot-Nachweise (`reports/T-0824c/logs/rot/`)
- `klang-kern-erster-lauf.txt`: 9 von 57 rot, darunter der erzeugte Klang „Sprung“ außerhalb der Vorgabe.
- `klang-raster-springt.txt`: Das Notenraster sprang nach der ersten Note um eine Oktave.
- `brett-ui-erster-lauf.txt`: Exporte und KI-Aktion rot, der kurze KI-Auftrag führte zu Rückfragen.
- `brett-exporte-ueberschreiben-sich.txt`: Exporte mit gleicher Endung überschrieben sich.
- `brett-ki-erster-echtlauf.md`, `brett-ki-zweiter-echtlauf.md`: Das Modell schrieb Feldnamen aus, daraus wurden 30 unsinnige Karten. Der Test meldete trotzdem „bestanden“. Einlesen, Anweisung und Prüfung sind verbessert, die Antwort ist ein Testfall.

## Quellen und Lizenzen
- Klänge, Symbole, Beispielspiel und Regeltexte sind selbst erzeugt. Keine neue Bibliothek, keine fremden Klänge, nichts aus bekannten Spielen.
- Vorbild-Analysen: `docs/claude/vorbilder/spielklang-fmod-beepbox.md` und `brettspiel-nandeck-componentstudio.md`. Gelesen wurden beepbox.co und nandeck.com; FMOD, EBU R128, ITU-R BS.2217 und Component.Studio nur als Suchauszug. Wwise, sfxr und Tabletop-Werkzeuge wurden nicht nachgesehen.

## Bilder
`reports/T-0824c/bilder/`: 8 zu Klang, 13 zu Brettspiel, Prüfsummen in `SHA256SUMS`. Gezeigt wird die Oberfläche bei 1600 × 1000, ausgewählte Ansichten auch bei 1100 × 700.

## Katalog
Mit `TRENDO_KATALOG` und den TRX der eigenen Läufe erzeugt. Übernommen sind nur die zwei eigenen Einträge und Ordner, die Kopfzeile ist angepasst (159 Programme in 116 Studios), die Version von Hand auf die Zielversion 0.9.141 gesetzt.

## Ehrlich
- Die Godot- und Unreal-Skripte sind ungetestet, weil dieses Paket keine Engine starten durfte.
- Kein Bogen wurde ausgedruckt und nachgemessen, kein Teil 3D-gedruckt.
- Karten tragen Text, Symbole und Flächen, keine Fotos. Die Partie läuft an einem PC, nicht über das Netz.
- Kurze KI-Aufträge unter acht Wörtern beantwortet der gemeinsame Planer mit Rückfragen. Ihn habe ich nicht geändert, nur die Vorschläge verlängert.
- Kleine Modelle schreiben Karten, die nicht zum Spiel passen können (etwa „Erhalte 1 Münze“ ohne Münzen). Vor „Ja, behalten“ ansehen.
- Beim Zusammenführen mit T-0824a und b müssen Zähl-Tests und Kopfzeile von `KATALOG.md` erneut angepasst werden.

## Vorschlag für die Neuerungen (0.9.141)
- **Spiel-Sound & Musik:** Geräusche mit Reglern bauen, Ereignisse mit Varianten, Musik, die zur Spiellage wechselt, Mischpult und fertiges Klangpaket.
- **Brettspiele entwerfen:** Spielplan in Millimetern, Karten aus einer Tabelle, Regelheft, Chancen, Testpartie, Simulation, Druckbogen, Schachtel und 3D-Teile.
- **Ehrlich:** Die Skripte für Godot und Unreal sind noch nicht in den Programmen erprobt. Vor dem großen Druck einen Bogen ausdrucken und die 100-mm-Linie nachmessen. Die Simulation kennt keine Entscheidungen der Spielenden.

## Rust-Prüfung
Rust eingesetzt: NEIN. Gemessen: 10.000 Partien in 383 ms, 60 s Ton in 50 bis 75 ms. C# reicht.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, T-0824c
- Verwendete Sprachen: C# (Avalonia); GDScript (Godot) und Python (Unreal) nur als Beigabe im Klangpaket; Python für Bildskript und Gegenprüfung
- Rust eingesetzt: NEIN / Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende C#-Programmhülle, kein Leistungsengpass
- Durchgeführte Tests: siehe „Tests“
- Gemessene Verbesserungen: keine (neue Funktionen)
- Offene Probleme: siehe „Ehrlich“
