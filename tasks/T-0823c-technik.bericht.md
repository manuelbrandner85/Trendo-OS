# T-0823c Garten und Renovieren – Bericht

Zweig `claude/T-0823c-technik`, Basis `e789c1610` (0.9.139). Nicht nach main, kein Merge, kein Release.

## Was gebaut wurde

### STUDIO-GARDEN-01 „Garten planen“ (`garten-programm`)
- Kern `src/Trendo.Core/Haus/Garten.cs`, `GartenKatalog.cs`: Flächen im Maßstab, 34 Pflanzen mit Abstand, Pflanzfenster und Reifetagen, Pflanzstreifen je Jahr, Mischkultur, Fruchtfolge, Aufgaben, Erde, Mulch, Wasser; PDF, SVG, ICS, CSV mit Import.
- Oberfläche `src/Trendo.App/MainWindow.Garten.cs`, `HausCanvas.cs`: Plan zum Ziehen und Vergrößern, Pflanzensuche, Beet-Eigenschaften; Ansichten Plan, Fruchtfolge, Aufgaben, Mengen, Pflanzen und Quellen.
- KI-Aktion `beet.anlegen`: genau ein neues Beet. Vorhandenes bleibt gleich, Notizen und eigene Aufgaben sieht die KI nicht.

### STUDIO-RENOVATE-01 „Renovieren & Material“ (`renovieren-programm`)
- Kern `src/Trendo.Core/Haus/Renovieren.cs`: Räume mit Öffnungen und Schrägen, Rechenweg, Farbe, Grundierung, Tapete mit Rapport, Fliesen und Dielen mit Verlegeplan, Putz, Sockelleisten, ganze Packungen, Kosten, Ablauf mit Trockenzeiten; PDF, zwei CSV, SVG, CSV-Import.
- Oberfläche `src/Trendo.App/MainWindow.Renovieren.cs`: Raumblatt, Einkaufsliste, Ablauf, Quellen. Räume kommen auf Wunsch aus „Wohnung planen“; der Grundriss dort bleibt unverändert.
- KI-Aktion `raum.anlegen`: genau ein neuer Raum mit Arbeiten, nie Preise.

### Gemeinsam
- Auftrags-Adapter `src/Trendo.Core/PromptAction/HausPromptAdapters.cs` (`garten.bedarf`, `renovieren.farbe`).
- `FamilyTreeCanvas.cs`: Zeichenroutine `Draw` herausgezogen, damit beide Pläne sie mitnutzen; der Stammbaum zeichnet wie vorher.
- Listen am Ende ergänzt: StudioCatalog, StudioIcons, PromptChips, W6, ProgramCatalog, CapabilityCatalog, StudioKnowledge, StudioProfiles, StudioTeams, IntelligencePromptModel, `requirements.yaml`, Fähigkeiten-Matrix. Zähl-Tests auf 136/107, 112, 112 und 90.
- Studiobilder lokal mit FLUX.2 [klein] 4B erzeugt, Herkunft in `docs/design/STUDIOBILDER.json`.

## Anforderungen je Studio

| Anforderung | Garten planen | Renovieren & Material |
|---|---|---|
| Kern mit Speichern und Laden | erfüllt | erfüllt |
| Funktionskatalog (8 bis 15) | 13 (GA-01 bis GA-13) | 14 (RE-01 bis RE-14) |
| Menüleiste statt Knopfleiste | erfüllt, UI-Test | erfüllt, UI-Test |
| Fremdformat geprüft | ICS mit ical.net, CSV mit fremdem Parser, PDF mit pdftotext, SVG als XML | CSV mit fremdem Parser, PDF mit pdftotext, SVG als XML |
| KI-Aktion mit `KiCheck` | `beet.anlegen` | `raum.anlegen` |
| Echtlauf lokale KI (qwen3:14b) | bestanden, 11 s | bestanden, 20 s |
| Rot-Nachweis | ja | ja |
| Bilder angesehen | 5 | 6 |
| Programmordner, Katalog 0.9.140, Ampel | 11 Dateien, grün | 11 Dateien, grün |

## Tests (gezielt, kein Volltest)
- Eigene Kerntests `T0823c_Haus`: 33 grün. Eigene UI-Tests `T0823cHaus_Ui`: 9 grün, 1 übersprungen (Echtlauf nur mit `TRENDO_T0823C_ECHT`; einzeln gelaufen, grün).
- Kern, gezielter Filter (T0823c, T0788, T0771, T0777, T0813, T0815, RechteKern, NoFixedUser, PromptAction, QA0, Vorbild, Evidence, StudioTeams, StudioKnowledge, Catalog, Katalog, MP131, Lizenz): 635 grün, 0 rot.
- App, 37 gezielte Klassen: 343 Tests, 338 grün, 1 übersprungen, 4 rot. Davon zwei, weil das Render-Werkzeug mit anderer Versionsnummer gebaut war (neu gebaut, grün), und zwei in `UebersichtEinfach_Ui`.
- Nachlauf (`UebersichtEinfach_Ui`, `T0820iKopfzeile_Ui`, `ProgramCatalog_Ui`, `DeadButtonTests`, `ProgramHeadDesign_Ui`, `Density_Ui`): 127 Tests, 126 grün, **1 rot**. Dazu `T0816Leiste_Ui.Texte_echte_Schrift` einzeln grün.
- **Rot und nicht aus diesem Paket:** `UebersichtEinfach_Ui.Every_view_stays_clear` meldet „Terminbuchung“ mit 76 statt höchstens 40 Knöpfen. Die Seite zeigt je freier Zeit der laufenden Woche einen Knopf; der Lauf war in der Nacht auf Montag, also war fast die ganze Woche frei. Vermutlich ist der Test deshalb am Wochenanfang rot. Dieses Paket ändert die Terminbuchung nicht; auf der Basis habe ich ihn nicht gegengeprüft.

## Rot-Nachweise (`reports/T-0823c/logs/rot/`)
- `kern-erster-lauf.txt`: 4 von 33 rot. Garten: eine Pflanze ohne gültige Angabe, Studio noch nicht eingetragen. Renovieren: kaputte CSV-Datei wurde angenommen, Studio noch nicht eingetragen.
- `ui-erster-lauf.txt`: 3 rot. Eine Tür höher als der Raum wurde angenommen; das Beet der KI fand im Beispielgarten keinen Platz; der Einlese-Weg im Test fehlte.
- Übersicht „Einfach“: Garten hatte 56 statt höchstens 40 Knöpfe. Die Pflanzen stehen jetzt in einer echten Liste mit Pfeiltasten statt in 34 Knöpfen.
- `echtlauf-lokale-ki-erster-lauf.md`: Das Modell lieferte einmal Zentimeter statt Meter und die Arbeiten als Liste mit „a-farbe“. Beides nimmt das Programm jetzt an; genau diese Antworten stehen als Testfall in `Ki_vorschau_ja_rueckgaengig(krumm: true)`.

## Quellen der Formeln (im Programm sichtbar, mit Stand)

| Wert | Quelle |
|---|---|
| Abstände, Pflanzfenster, Wasser | USDA Home and Garden Bulletin 202 (in den USA gemeinfrei) |
| Tage bis zur Ernte | USDA Yearbook of Agriculture 1977 (in den USA gemeinfrei) |
| Mischkultur | Broschüre des BUND, nur einzelne Aussagen |
| Anbaupausen | Stuttgarter Zeitung, nur Jahreszahlen |
| Farbe, Tapete, Fliesen, Kleber | deutschland-rechner.de (05.06.2026) |
| Fugenmörtel | miniwebtool.com, Dichte nach omnicalculator.com |
| Boden | toom „Laminat verlegen“, letzte Reihe nach hausjournal.net |
| Putz | Knauf P113 (August 2019) |
| Grundierung, Trockenzeiten | Murexin LF 14, Caparol TI 342 (März 2022), SAKRET Flexkleber universal |

## Bilder
`reports/T-0823c/bilder/`, Prüfsummen in `SHA256SUMS`: garten-plan, -folge, -aufgaben, -mengen, -pflanzen; renovieren-raum, -einkauf, -ablauf, -quellen, -a-fliesen, -a-tapete. Die Preise darin sind Beispielzahlen des Render-Werkzeugs.

## Katalog
Mit `TRENDO_KATALOG` und den TRX der T-0823c-Läufe erzeugt. Übernommen sind nur die zwei eigenen Einträge in `katalog.json` und `KATALOG.md` (Kopfzeile angepasst) und die zwei neuen Ordner unter `docs/programme/`. Alles andere ist zurückgesetzt.

## Ehrlich
- Pflanzdaten stammen aus US-Quellen. Aussaatfenster für hiesige Sorten können abweichen; die Samentüte geht vor. Es gibt keinen Wetterabruf, den letzten Frost trägt die Person ein.
- Mischkultur ist Erfahrungswissen, Ratgeber widersprechen sich.
- Verlegepläne gelten für rechteckige Räume; diagonal bleibt ein Überschlag.
- Zahlen ab 50 in KI-Maßen gelten als Zentimeter. Die Maße stehen vor „Ja, behalten“ in der Vorschau.
- Die Seiten von GARDENA, magicplan, Hornbach und toom (Rechner) sind nur als Suchauszug gelesen.
- Mit eingeschalteter Knopfleiste in „Professionell“ bleibt im kleinen Fenster wenig Platz für Plan und Pflanzenliste. Ab Werk ist die Knopfleiste aus.
- Kein Volltest. Beim Zusammenführen mit T-0823a und b müssen die Zähl-Tests und die Kopfzeile von `KATALOG.md` erneut angepasst werden.

## Vorschlag für die Neuerungen (0.9.140)
- **Garten planen:** Beete im Maßstab zeichnen, Pflanzen setzen, Termine zum letzten Frost, Fruchtfolge über Jahre, Aufgaben für den Kalender.
- **Renovieren & Material:** Räume ausmessen, Farbe, Tapete, Fliesen und Boden berechnen, Verlegeplan, Einkaufsliste mit deinen Preisen, Ablauf mit Trockenzeiten.
- **Ehrlich:** Alles ist ein Überschlag. Samentüte und Merkblatt gehen vor. Trendo kennt keine Marktpreise und bestellt nichts. Strom, Gas, Heizung und tragende Teile gehören in Fachhände.

## Rust-Prüfung
Rust eingesetzt: NEIN. Die Rechnungen sind klein (alle 33 Kerntests zusammen rund 1 s), die Seiten öffnen warm in 14 und 16 ms. Eine zweite Sprache brächte nur Aufwand.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, T-0823c
- Verwendete Sprachen: C# (Avalonia), Python nur im vorhandenen Bildskript
- Rust eingesetzt: NEIN / Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende C#-Programmhülle, kein Leistungsengpass
- Durchgeführte Tests: siehe „Tests“
- Gemessene Verbesserungen: keine (neue Funktionen)
- Offene Probleme: siehe „Ehrlich“
