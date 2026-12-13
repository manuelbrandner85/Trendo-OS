# T-0829c – „Mathe-Helfer“ und „Naturwissenschaft“ als echte Arbeitsflächen

Stand 13.12.2026, Zweig `claude/T-0829c-mathe-natur`, Ausgangspunkt main 4411c278. Nach der Abnahme geändert: siehe `T-0829c2-fix.bericht.md`, dessen Aussagen gelten.
Nur Bedienkonzepte übernommen (Grafikrechner, interaktives Periodensystem), kein fremder Code, keine fremden Symbole oder Texte, keine neuen Pakete.

## Was neu ist

### Mathe-Helfer (Aufbau wie GeoGebra)
- Oben die Eingabezeile mit mathematischen Zeichen („Zeichen ▾“), „Rechnen“ und „Zeichnen“.
- Links die Algebra-Liste: Funktionen, Punkte, Werte, Schieberegler, Strecken, Geraden, Kreise, Vielecke. Ein- und ausblenden, Farbe, ändern, löschen.
  Darunter das Rechenblatt mit allen Rechnungen.
- Mitte: Zeichenfläche mit Ziehen, Zoom zum Mauszeiger, Achsen, Nullstellen, Extrema, Schnittpunkten, Polstellen und Definitionslücken.
  Punkte lassen sich mit Maus und Pfeiltasten ziehen, Abhängiges folgt.
- Rechts die Eigenschaften des gewählten Objekts oder Ergebnis, Rechenweg („Warum?“ je üblichem Schritt) und Probe.
- Neu gerechnet werden Matrizen, Vektoren und Statistik. Gedruckter Text aus einem Foto wird über die vorhandene lokale Texterkennung angeboten und
  erst nach Bestätigung gerechnet.
- Der vorhandene Rechenkern (`MatheKern`) ist auch der Parser der Zeichenfläche; es gibt keinen zweiten Ausdrucksparser.

### Naturwissenschaft (Aufbau wie ein interaktives Periodensystem)
- Hauptfläche mit 118 Elementen in allen Stufen (in „Einfach“ war die Tabelle bisher ausgeblendet). Färben nach Art, Gruppe, Block, Aggregatzustand
  bei einstellbarer Temperatur, Elektronegativität, Atommasse, Radius, Ionisierungsenergie, Schmelz- und Siedepunkt, Dichte. Suche, Pfeiltasten.
- Rechts oben der Steckbrief mit Messwerten, Isotopen und häufigen Verbindungen, darunter das Laborheft mit freien Notizen und änderbarer Reihenfolge.
- Rechner als eigene Bereiche: Molmasse, Reaktionen ausgleichen, Stoffmengen (neu: begrenzender Stoff, Rest, theoretische Ausbeute), Physik-Formeln mit
  durchsuchbarer Formelliste, Einheiten. Stoffmengen rechnet nur; Versuchsanleitungen gibt es keine.
- Quellen stehen im Code (`Elemente.cs`, `ElementDaten.cs`) und im Steckbrief. Werte ohne gesicherte Angabe heißen „unbekannt“.
- Als Arbeitsfläche meldet sich nur das Periodensystem. Die Rechner sind Eingabemasken und melden sich nicht.

### Offener Text
Jeder Tastendruck steht sofort im Dokument (`LaufenderSchritt`: eine Schreibphase ist ein Rückgängig-Schritt). Ungültige Zwischenstände der Algebra-Liste
werden als Entwurf im Dokument gehalten. Alle Felder, die ins Dokument schreiben, laufen über einen Helfer (`FlaechenFeld`) und sind bei
`OffeneEingaben` angemeldet (Zweig `claude/T-0829a2-fix`, 1116a7c8, eingemischt). Das ist nötig, weil Avalonia `TextChanged` verzögert meldet: Ohne die
Anmeldung sind alle 14 neuen Testfälle `Ungemeldeter_Text` rot (Gegenprobe), mit ihr grün. `MainWindow.ProgramShell.cs` ist von diesem Auftrag nicht
geändert, nur durch die Einmischung. Beide Programme nutzen `BandAnteil`, weil die Arbeitsfläche sonst bei eingeschaltetem Menüband dessen unteren Rand überdeckte.

## Funktionen der alten Seiten – alle noch da

Mathe-Helfer: [x] Eingabezeile mit Aufgabenart und Automatik · [x] Beispiel einsetzen · [x] Zeichenknöpfe · [x] von/bis und Variable · [x] Rechnen mit
Lösungsweg und Probe · [x] Rechnung wählen, löschen, kopieren, nach oben, nach unten (Menü, Entf, Rechtsklick) · [x] Graph zur Rechnung, Bereich
einstellbar · [x] Aufgabenblatt öffnen, auch durch Ziehen aufs Fenster · [x] Titel · [x] PDF, LaTeX, Markdown · [x] KI übersetzt Textaufgaben, fertige
Ergebnisse werden abgelehnt · [x] alle vier Vorlagen · [x] Rechenzeitgrenze und Verwerfen überholter Rechnungen.

Naturwissenschaft: [x] fünf Ansichten · [x] Färben nach Art, Elektronegativität, Atommasse (Befehle `nw-farbe-…`) · [x] Legende · [x] Suche · [x] Elementwahl
als Liste · [x] Steckbrief · [x] Molmasse aus Element (Knopf und Rechtsklick) · [x] Molmasse · [x] Reaktionen · [x] Physik mit gesuchter Größe, Werten,
Zieleinheit · [x] Formelliste (vorher im Seitenbereich, jetzt links) · [x] Einheiten · [x] Laborheft mit Rechenweg, Löschen, Entf · [x] Titel ·
[x] Messreihe auswerten · [x] PDF, CSV, Markdown, Periodensystem-CSV · [x] KI-Formelwahl · [x] drei Vorlagen, dazu neu „Beispiel: Elemente“.

Weggefallen: keine. Abgleich: Alle Steuerelement-Namen der alten Seiten gibt es weiter, außer dem Behälter `nw-props` (Inhalt umgezogen).

## Im Aussehen und Verhalten geändert
- Naturwissenschaft bleibt beim Elementwechsel stehen (nur Markierung und Steckbrief ändern sich) und hat keinen eigenen Seitenbereich mehr.
- Die Farben der Elementarten wurden kräftiger, weil Übergangs-, Halb- und Nichtmetalle im Dunkeln kaum zu unterscheiden waren.
- Neue Vorlagen „Beispiel: Funktionen und Graph“ und „Beispiel: Elemente“. Die zweite steht bewusst vor „Beispiel: Chemie“: Der Programmkatalog öffnet
  die erste Vorlage mit Inhalt, und „Chemie“ startet in einem Rechner, der sich ehrlicherweise nicht als Arbeitsfläche meldet.
- Beide Ausnahmen in `T0828aErkennerUiTests.cs` sind entfernt. Kataloge und Vorbild-Analysen sind angepasst.

## Tests (Release, ohne Netz, ohne Ton)

| Lauf | Ergebnis |
|---|---|
| **Endstand**, Oberfläche im Standardmodus: T0829 (alle), T0781, T0828a, Uebersicht, Einfachheit, Kontrast, Sys12, Rechner | 243 grün, 0 rot, 2 übersprungen |
| **Endstand**, Oberfläche im Bildmodus (`TRENDO_TEST_BILDER=1`): T0829c, T0781 | 102 grün, 0 rot, 2 übersprungen |
| **Endstand**, Trendo.Core: T0829, Rechenkerne, T0781, T0804, Programmdokument, NoFixedUser, ExportZelle | 521 grün, 0 rot, 4 übersprungen |

Frühere Läufe (vor Sicherheitsprüfung und Einmischung):

| Lauf | Ergebnis |
|---|---|
| Oberfläche: T0829c (alle), T0781, T0828a-Wächter, Einfachheit, UebersichtEinfach, T0828d | 86 grün, 0 rot, 2 übersprungen |
| danach, nach der letzten Änderung am Aufbau rechts: T0829c, T0781 (Hauptklasse), Kontrast-Tests, Sys12 | 85 grün, 0 rot, 2 übersprungen |
| Barrierefreiheit beider Programme, neu (Name und Tastatur für jedes Element, alle Ansichten, Einfach und Profi) | 2 grün |
| Trendo.Core: T0829c, Rechenkerne, T0781, Programmdokument, NoFixedUser | 339 grün, 0 rot, 1 übersprungen |

- Drei Tests waren im Standardmodus rot und nur im Bildmodus grün (zwei eigene, einer aus T0781); das hatten die früheren Läufe nicht gezeigt. Behoben: Band-Überdeckung
  im Produkt (siehe oben), dazu ein Klickpunkt und die PNG-Größe im Test, die nur beim echten Zeichnen geprüft werden kann.
- Übersprungen sind Bestandstests, die nur mit eigener Umgebungsvariable laufen (echte lokale KI, Fremdprogramm), dazu ein Bestandstest im Core.
- Offener Text: je Programm acht Wege (Strg+S, Menü, Autosichern, Export, Rückgängig, Strg+W, Dokumentwechsel, Fenster schließen), dazu der erste Klick
  nach dem Tippen. Alte Dokumente beider Programme laden unverändert.
- Rot war unterwegs der T-0828a-Wächter (Vorlage, siehe oben); behoben und danach grün.
- Bilder: je acht Kombinationen aus Trendo, Windows, Mac, GNOME, hell und dunkel, 1600 × 1000 und 1280 × 760, drei Stufen, leer und mit Inhalt gezeichnet;
  eine Auswahl je Stil und Größe angesehen. Behoben: einfarbige Legende, zu ähnliche und zu blasse Farben, verdecktes Laborheft. Nicht committet.
- Öffnen (warm, Median aus 7, Rechner durch andere Läufe belastet, drei Messungen): Mathe-Helfer 75, 92 und 92 ms. Naturwissenschaft 125, 243 und 145 ms,
  das Ziel 150 ms wird dort unter Last also nicht immer erreicht.

## Sicherheitsprüfung (Nachtrag)
Alle Punkte mit Test in `T0829cGrenzenTests` (Kern, auf einem Thread mit nur 768 KB Stapel) und `T0829cGrenzen_Ui` (gespeicherte Dokumente im Fenster).

1. **CSV:** Das Laborheft schreibt alle Textzellen über `ExportZelle.Csv`, die eigene Funktion ist weg. Notizen mit `=`, `+`, `-`, `@`, Tab, `\r` und Zeilenumbruch werden Text; `-12,5`, `+3`, `42` bleiben Zahlen.
2. **Matrix und Statistik:** Länge vor dem Lesen begrenzt (20.000 Zeichen für Messwerte, sonst 5.000), Verschachtelung höchstens 100 (Klammern, `det`, Vorzeichenketten), höchstens 200 Rechenschritte, Zeitprüfung in den Schleifen.
3. **Graphwelt:** Festlegung höchstens 2.000 Zeichen, geprüft vor jedem Lesen; Verweisketten und Verschachtelung zusammen höchstens 100; Kreise werden gemeldet; der ganze Aufbau hat eine Zeitgrenze von 1 s.
4. **Einsetzen:** Größe wird vor jedem Einsetzen berechnet und begrenzt (4.000 Knoten, Tiefe 200). Regler und Werte werden auf ihre genaue Zahl zusammengefasst; Wurzeln, π usw. bleiben als Term. 40 verdoppelte Werte ergeben genau 2³⁹, 40 verdoppelte Funktionen enden mit einer Meldung.
5. **Potenzen:** Die Grenze 12 gilt für die ganze Kette, dazu höchstens rund 300 Stellen je Eintrag nach jeder Multiplikation. `2^3^2` war in Matrizen falsch (64) und ergibt jetzt 512 wie im übrigen Mathe-Helfer.

Zusätzlich gefunden und behoben:
- Der Term-Leser war trotz Klammergrenze gefährdet (Debug: rund 5 KB Stapel je Klammer) und hatte keine Grenze für `-----…`, `√√√…`, `2^2^…` und `x²²²…`. Jetzt: 100 Klammern, 250 Schritte, Prüfung des freien Stapels, Tiefe des Ergebnisses höchstens 200.
- `Calc.Eval` (Taschenrechner, Bereich der Graphfläche) hatte gar keine Grenze: jetzt 5.000 Zeichen und 300 Ebenen.
- Summenformeln: zu große Zahlen liefen über und rechneten falsch weiter; jetzt Meldung. Reaktionen höchstens 1.000 Zeichen und 26 Stoffe.
- Einheiten, Formelwerte und Mengenangaben haben Längengrenzen. Eine innere Zeitgrenze verlängert die äußere nicht mehr.
- Sehr lange gespeicherte Texte werden gekürzt angezeigt (vorher rund 14 s zum Öffnen, jetzt rund 1 bis 2 s). Im Dokument bleiben sie vollständig, bis jemand das Feld ändert.

## Offen
- Foto: nur gedruckter Text; Handschrift, Kamera und gesetzte Formeln fehlen. Die Tests ersetzen die Texterkennung, mit echtem Foto nicht geprüft.
- „Warum?“ deckt nicht jeden Schritt ab, keine Animationen. Keine Konstruktionswerkzeuge (Lot, Parallele, Winkel), keine Wertetabelle, kein 3D.
- Naturwissenschaft: keine Molekülansicht, kleine Verbindungssammlung, keine vollständige Nuklidkarte. Der Aggregatzustand gilt bei Normaldruck.
- Isotope und Messwerte sind gegen die Quellen nur in Stichproben und auf Plausibilität geprüft, nicht jeder Wert einzeln.
- Kein Volltest (nach Vorgabe), kein Echtlauf mit Claude oder lokaler KI, nicht auf einem echten Bildschirm mit Vorleser geprüft.

ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, T-0829c
- Verwendete Sprachen: C# (Avalonia)
- Rust eingesetzt: NEIN. Rust-Komponenten: keine
- Grund der Sprachwahl: Rechenkern und Oberfläche sind C#, kein gemessener Engpass
- Durchgeführte Tests: siehe Tabelle
- Gemessene Verbesserungen: keine Vorher-Messung; Öffnungszeiten siehe oben
- Offene Probleme: siehe „Offen“
