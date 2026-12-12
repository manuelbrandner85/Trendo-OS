# T-0828a (V1) – Katalog-Erkennung der Arbeitsfläche

Stand: Ausgangspunkt main 1e124ba0c (Release 0.9.143), Zweig `claude/T-0828a-erkenner`. Freigabe vom 12.12.2026.

## Was

1. **Selbstmeldung der Arbeitsfläche** (`src/Trendo.App/WorkSurface.cs`)
   - `IWorkSurface { string WorkSurfaceKind }` für eigene Flächen-Klassen. 30 Klassen melden sich jetzt selbst: die 24 aus der alten Liste
     (CadView, MeshView, … VectorEditor) und neu `PaintCanvas`, `ComicPageView`, `FamilyTreeCanvas`, `TimelineCanvas`, `DayTimeline`, `TextPageView`.
   - Angehängte Eigenschaft `WorkSurface.KindProperty` (mit `WorkSurface.Mark(...)`) für zusammengesetzte Flächen ohne eigene Klasse.
     Alle benannten Flächen der alten Liste (`mn-work`, `inbox-columns`, `todo-board`, `ms-library`, `an-work`/`tu-work`, `settings-shell`/`ki-shell` …)
     setzen sie an der Stelle, an der sie gebaut werden. Neu: `pod-board` (Print on Demand), `cs-root` (Kurse), Drehbuch-Fläche von „Filme machen“
     (`film-script-work`), `podc-workspace` (Podcast, immer vorhandener Behälter der Mehrspur-Aufnahme), `pw-page-grid` (PDF-Werkstatt).
   - Vorrang: angehängte Eigenschaft vor Klasse (genauer, z. B. „Druckplatte (3D) mit Schichten“ statt „CAD-/3D-Zeichenfläche“).
2. **Erkenner** (`MainWindow.ProgramCatalog.cs`)
   - `ProgramCatalogInspect` nutzt zuerst die Selbstmeldung, die alte Liste bleibt unverändert als Rückfall (`ProgramCatalogLegacyKind`).
   - Prüfung in der Stufe „Professionell“; die Stufe der Person wird danach zurückgestellt. Der Katalog-Lauf (`tools/Trendo.Render`) stellt einmal vor
     der Schleife auf „Professionell“ (auch die Öffnungszeiten werden dort gemessen).
   - Texteditor-Regel nach tatsächlicher Höhe (`Bounds.Height ≥ 100` nach `UpdateLayout`) statt `MinHeight/Height`.
   - Leerzustände: Nur im eigenen Datenordner (`AppOptions.Isolated` – Katalog-Lauf, Tests) legt `ProgramCatalogSample` Beispieldaten an und räumt
     sie danach wieder weg: drei Aufgaben (Aufgabentafel), zwei Kopfzeilen im Posteingang ohne Konto (nur im Speicher), eine echte PDF mit drei Seiten
     (Seitenübersicht der PDF-Werkstatt). In echten Daten einer Person passiert nichts.
   - `ProgramCatalogSelfReported` zeigt, welche Arten sich bei der letzten Prüfung selbst gemeldet haben.
3. **Wächter-Test** (`tests/Trendo.App.Tests/T0828aErkennerUiTests.cs`): jedes Programm mit `FillHeight` muss eine Fläche haben, außer den
   13 bekannten Ausnahmen (Gruppen B/C, Kommentar „Ausbau V2/V3 geplant“). Eine Ausnahme, die doch erkannt wird, lässt den Test ebenfalls scheitern
   (dann aus der Liste nehmen) – so wird nichts als erkannt gefälscht.

## Warum

Die Ampel (QualityLight: Arbeitsfläche 30 Punkte, rot ohne Fläche) bewertete 14 Programme mit echter Fläche als „noch Formular“. Ursachen laut
Prüfung T-0827 (hier nachvollzogen): feste Klassen-/Namensliste ohne die neuen Flächen, veralteter Name `text-paper`, Prüfung in „Einfach“
(blendet `game-sections` aus), Texteditor-Regel nach `MinHeight`, Leerzustände ohne Daten. Die Selbstmeldung hält Fläche und Katalog an einer Stelle.

## Tests

| Lauf | Ergebnis |
|---|---|
| `T0828aErkenner_Ui` (5 neu), `T0820iNamen_Ui`, `T0820kKorrektur_Ui.W7` | 7/7 bestanden (Wächter 4 min, 62 Programme mit voller Höhe) |
| Fachtests der geänderten Programme: FilmStudio, Kuenstlerstudio, MusikStudio, PodDesign, BueroAusbau (PDF-Werkstatt), KreativStudios (Podcast), T0779QuizKurse, T0825bGeraete | 62 bestanden, 4 übersprungen (vorher schon), 0 Fehler |
| Trendo.Core.Tests: QualityLight, Catalog, T0777 | 43/43 bestanden |
| `dotnet build tools/Trendo.Render -c Release --no-incremental` | 0 Fehler, 93 Warnungen – gleich viele wie auf main (keine neue) |

Kein Volltest (nach Vorgabe). Der Katalog wurde lokal ohne TRX erzeugt (`TRENDO_KATALOG=.`, eigener `TRENDO_RENDER_ROOT`), vorher und nachher;
die erzeugten `docs/programme`-Dateien sind NICHT committet (neuer Katalog nach dem nächsten Volltest). Der lokale Vorher-Lauf war in der Spalte
„Arbeitsfläche“ identisch mit dem Katalog von 0.9.143.

## Vorher/Nachher – Spalte „Arbeitsfläche“ der 14 A-Programme

| Programm | Vorher (0.9.143) | Nachher |
|---|---|---|
| Künstlerstudio | keine eigene Arbeitsfläche erkannt | Malfläche mit Stift, Ebenen und Hilfslinien (wie Krita) |
| Comics & Storyboards | keine eigene Arbeitsfläche erkannt | Comicseite mit Bildfeldern, Sprechblasen und Pinsel (wie Clip Studio Paint) |
| Stammbaum | keine eigene Arbeitsfläche erkannt | Stammbaum-Zeichenfläche (Vorfahren, Nachkommen, Zoom – wie Ahnenblatt) |
| Zeitleisten | keine eigene Arbeitsfläche erkannt | Zeitleiste zum Ziehen und Zoomen (wie Preceden) |
| Tagesplaner | keine eigene Arbeitsfläche erkannt | Tages-Zeitleiste mit Blöcken zum Ziehen (wie ein Kalenderprogramm) |
| Print on Demand | keine eigene Arbeitsfläche erkannt | Gestaltungsfläche mit Druckbereich, Ebenen und Hilfslinien (wie der Printful-Designer) |
| Kurse erstellen | keine eigene Arbeitsfläche erkannt | Kurs-Editor mit Gliederung, Lektionsbausteinen und Lernansicht (wie Teachable) |
| Trendo Text | keine eigene Arbeitsfläche erkannt | Dokumentseite (Textverarbeitung) |
| Filme machen | keine eigene Arbeitsfläche erkannt | Drehbuch-Editor mit Seitenvorschau im Fountain-Format (wie Highland) · Texteditor |
| Spiele bauen | keine eigene Arbeitsfläche erkannt | Spiel-Editor (Bereiche, Level, Figuren, Test) · Spieleprojekt (Übersicht, Spielbibel, Figuren, Welt, Missionen, Level, Bauen) |
| Aufgaben | keine eigene Arbeitsfläche erkannt | Aufgabentafel |
| Posteingang | keine eigene Arbeitsfläche erkannt | Posteingang (Ordner, Liste, Lesebereich) |
| Podcast aufnehmen | keine eigene Arbeitsfläche erkannt | Mehrspur-Aufnahme mit Wellenformen, Schnitt und Kapiteln (wie Audacity und Descript) · Texteditor |
| PDF-Werkstatt | keine eigene Arbeitsfläche erkannt | Bildansicht · Seitenübersicht mit Vorschaubildern zum Ordnen, Drehen und Löschen (wie PDF24) |

Programme ohne erkannte Fläche: vorher 27, nachher 13 – genau die Ausnahmenliste (Bewerbung, Karten, Verträge, Fotos verwalten, Mathe-Helfer,
Nachhilfe, Naturwissenschaft, Quiz, Bilder mit KI, KI trainieren, Modelle vergleichen, Recherche mit Quellen, Desktop-Symbole).

Nebenwirkungen bei anderen Programmen (alle hatten schon eine Fläche, die Ampel-Punkte für „Arbeitsfläche“ ändern sich nicht):
- „Texteditor“ neu bei Mahnungen, Verkaufsseiten, Videoschnitt, CNC, Erweiterungen, Desktop-Apps, Kommandozeile, Abgleich, Datensicherung
  (mehrzeilige Felder, die nach dem Anordnen mindestens 100 px hoch sind).
- „Texteditor“ entfällt bei Brief und Musik-Studio: Das zählende Feld hat dort nach dem Anordnen keine 100 px Höhe (vorher nur über `MinHeight`
  gezählt; welches Feld genau, ist nicht einzeln untersucht). Beide behalten ihre eigentliche Fläche (Briefseite, Liederliste).
- 3D-Druck: „Druckplatte (3D) mit Schichten“ statt „CAD-/3D-Zeichenfläche“ (der vorhandene, bisher nie erreichte Eintrag greift jetzt).
- Pixelspiel: zusätzlich „Bildansicht“ (Stufe „Professionell“).

## Offen

- Die 13 Ausnahmen bleiben ehrlich rot; Ausbau V2/V3 geplant.
- Die alte Liste bleibt als Rückfall; Einträge ohne Fundstelle im Code (`text-paper`, `car-trip-table`) und die Desktop-/Assistenten-Regeln
  (`desk-pin-*`, `btn-all-projects`, `wiz-*`, `game-sec-level`) melden sich nicht selbst – sie sind Desktop, Einrichtung oder Knöpfe, keine
  Programmflächen. Entfernen erst nach Rücksprache.
- „Bildansicht“ zählt weiterhin jedes sichtbare `Image` (alte Regel, unverändert); eine strengere Regel wäre ein eigener Auftrag.
- Katalog und Ampel in `docs/programme` werden erst mit dem nächsten Volltest neu erzeugt.
- Rust: nicht eingesetzt – Avalonia-Oberflächencode in C#, kein Leistungsengpass.
