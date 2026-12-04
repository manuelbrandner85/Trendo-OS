# T-0816 Bericht: Design-Etappe A – Leiste, Schrift auf Gold, ruhige Farben, keine abgeschnittenen Texte, ruhigere Startseite (D1, D2, D4, D9, D13)

Basis: main 70d74e5d2 (0.9.133). Zweig: `claude/T-0816-design-a`. Kein Volltest, nur gezielte Läufe (Zahlen unten).
Bilder: `reports/T-0816/vorher/` (aus der Analyse) und `reports/T-0816/nachher/` (dieselben Fälle, mit `tools/Trendo.Render` gerendert, alle selbst angesehen).
Rohlogs mit SHA-256: `reports/T-0816/logs/`.

## Was je Punkt umgesetzt ist

### D1 – Leiste unten

- **Keine schwebende Chip-Reihe mehr.**
  - Offene Fenster und angeheftete Studios stehen jetzt in der Leiste selbst, hinter den festen Programmen (`MainWindow.Windows.cs` `RenderTaskbar`).
  - Ein angeheftetes Studio, das offen ist, erscheint nur einmal.
  - Ein Strich darunter zeigt, dass es läuft. Ist es aktiv, wird der Strich lang und golden.
  - Weitere offene Fenster folgen danach, mit Symbol und kurzem ganzem Wort (z. B. „Präsentationen“). Ein „Wissen…“ gibt es nicht mehr.
- **Überlauf „Weitere (n)“.** Passt die Leiste nicht in die Breite, wandern die letzten Einträge in eine Liste (`dock-more`, `FitDock`). Jeder Listeneintrag löst genau den Klick seines Knopfes aus.
- **Funktionen bleiben erhalten:**
  - Rechtsklick auf einen Eintrag: „Von der Leiste lösen“ bzw. „An die Leiste anheften“ und „Fenster schließen“.
  - Fensterwechsel per Klick: aktiv → minimieren, sonst nach vorn.
  - Not-Stopp und Kontextmenüs sind unverändert.
- **Hover:** Der Eintrag hebt sich um 2 Punkte an und bekommt eine leichte Hinterlegung. Er wird nicht mehr vergrößert und überdeckt keine Nachbarn.
- **Layout:**
  - Die Leiste liegt in einer eigenen Zeile über die ganze Breite. Sie liegt nie mehr über der linken oder rechten Spalte.
  - Fenster, die Trendo selbst platziert, enden über der Leiste (`WindowManager.Clamp`: Y + H ≤ Fläche). Selbst verschobene Fenster bleiben, wo sie hingezogen wurden.
  - Das Startmenü öffnet über der Leiste, nicht auf ihr.
  - Die Karte „Angeheftet“ links bekommt nur den freien Platz (sie scrollt) und blendet sich aus, wenn keine Zeile mehr hineinpasst. Die Studios bleiben dann über die Leiste und das Startmenü erreichbar.
- **Windows-Stil:**
  - Die Taskleiste hat ein Raster aus drei Spalten (`*,Auto,*`): Widgets links, Start/Suche/Programme in der Mitte, Infobereich rechts.
  - Die Mitte bekommt nur den Platz, der zwischen beiden Seiten frei bleibt. Der Rest geht ins Überlaufmenü „•••“ (`os-more`).
  - Die Leiste ist deckend: `#FF1C1C1C` bzw. `#FFF3F3F3` im hellen Design.
- **Mac-Stil:** Ausgeblendete Programme hinterlassen keine Lücke mehr, weil die Hülle ihre Sichtbarkeit vom Knopf übernimmt. Bei Platzmangel verkleinert sich das Dock (0,5–1).
- **Zwei Messfehler gefunden und behoben:**
  - Leiste und Windows-Taskleiste wurden mit zwischengespeicherten Größen gemessen.
  - Folge: Nach dem Öffnen eines Fensters landete alles in „Weitere“, obwohl genug Platz war.
  - Jetzt wird frisch gemessen, und zwar erst, wenn die Leiste im Fenster hängt.

### D2 – Schrift auf Gold

- **Zentrale Hilfe:**
  - `A11y.TextOn(hintergrund)` in `Trendo.Core.Sys` wählt Dunkel (`#1B1B1B`), dann Weiß, sonst die bessere von beiden. Dafür ist `A11y.OnAccentDark` neu.
  - In der App liefert `MainWindow.OnAccent` den passenden, unveränderlichen Pinsel zur gerade gewählten Akzentfarbe.
- **Gemessen:**
  - Weiß auf Gold `#B38B22` = 3,17 : 1 (zu wenig).
  - Dunkel (`#1B1B1B`) auf `#B38B22` = 5,44 : 1, auf `#C9A227` = 7,12 : 1.
  - Alle 7 Akzentfarben und 3 weitere Gold-Töne erreichen mit `TextOn` mindestens 4,5 : 1 (Test).
- **Umgestellt:**
  - Rund 115 Stellen in rund 70 Dateien setzten helle Schrift auf die Akzentfläche. Sie nutzen jetzt `OnAccent`, und zwar überall dort, wo die Fläche wirklich `Accent` ist.
  - Bewusst **nicht** umgestellt: das Orange von Claude (`ClaudeAccent`). Es hat eine eigene Farbe, siehe „Offene Reste“.
- **Sicherheitsnetz in `CalmLook`:**
  - Nach jedem Seitenwechsel bekommen Texte, Symbole und Knöpfe auf goldener Fläche unter 4,5 : 1 die dunkle Schrift.
  - Das gilt auch für Knöpfe mit geerbter Schrift.
  - Verliert ein Knopf später die Goldfläche (Auswahl aufgehoben), bekommt er seine vorige Schrift zurück.
  - Rot, Grün und Blau der Statusfarben bleiben unangetastet.

### D4 – ruhige Farbwelt

- **Blau-Reste entfernt:**
  - `axaml.cs` (Startpinsel `Edge`/`Muted`/`Text`).
  - `Shell.cs` (`NavyEdge` → neutraler Rand).
  - Hintergrund-Überlagerungen `#040A18` → neutral.
  - Fensterhintergrund `#121212`.
- **Symbole:**
  - In Kopfzeile, Seitenleiste und Ökosystem-Kachel sind die Symbole einfarbig.
  - Angeheftete Studios und offene Fenster in der Leiste nutzen einfarbige Zeichen (`DockGlyph`, `DockInk`).
  - „Weitere“ hat ein einfarbiges „•••“.
- **Leuchtring:** Der Leuchtring um den Avatar ist weg, es bleibt ein schlichter Goldrand. Deko-Rahmen der Chips und Karten sind neutral.
- **Hintergründe:**
  - Neuer ruhiger Standard-Hintergrund „Graphit“ (`Assets/wallpapers/graphit.jpg`, 2560 × 1440, warmes dunkles Graphit, selbst erzeugt, keine fremde Quelle).
  - Gold-Orbit, Orbit, Abendrot, Bergsee, Polarlicht, Wellen und Morgen bleiben in der Auswahl.
  - Wer schon einen Hintergrund gespeichert hat, behält ihn. Der neue Standard gilt für neue Einstellungen.
- **Nebenbei behoben:** „Gold-Orbit“ stand nicht in `UserSettings.Wallpapers` und fiel deshalb jede Minute auf „Orbit“ zurück. Das ist jetzt behoben, mit Test.
- **Bewusst nicht in A:** Die Fotosymbole der festen Leistenprogramme (Dateien, Einstellungen …) bleiben. Das ist D3, also der Umschalter „Foto | Schlicht“, und braucht die eigene Entscheidung.

### D9 – keine abgeschnittenen Texte

- **Neue Prüfung `MainWindow.ShellAudit`** (für Tests und das Render-Werkzeug). Sie prüft in Designpunkten der skalierten Oberfläche:
  - Teile ragen über eine Leistenkante.
  - Fenster-Einträge stehen außerhalb der Leiste.
  - Die Leiste liegt über den Spalten.
  - Teile der linken Spalte reichen unter die Leiste.
  - Fenster oder Startmenü reichen unter die Leiste.
  - Windows-Symbole liegen über dem Infobereich.
  - Die Windows-Taskleiste ist durchsichtig.
  - Das Mac-Dock hat Lücken.
  - Optional: abgeschnittene Texte, also Text breiter als sein Feld, zu viele Zeilen oder von Hand mit „…“ gekürzt.
- **Echte Schrift:**
  - Die App-Tests laufen headless mit Ersatzschrift. Dort taugen Textbreiten nicht.
  - Deshalb startet der Test `Texte_echte_Schrift` das gebaute Render-Werkzeug (Skia + Inter) mit `TRENDO_LEISTE_AUDIT=1`.
  - Abgedeckt: alle vier Stile × 1366 × 768 / 1920 × 1080 × Größe 100 / 130 %, Startseite (Trendo zusätzlich ohne Web-Apps) und zehn Fenster, zusammen 36 Fälle.
- **Wörter unter den Leisten-Symbolen:**
  - Zu lange Wörter werden jetzt erst im Fenster mit der dort geltenden Schrift gemessen und nur so weit verkleinert, dass sie ganz passen.
  - Vorher wurde losgelöst gemessen, und „Präsentationen“ verlor sein „n“.
  - Es gibt keine Kürzung mit „…“ mehr in der Leiste.

### D13 – ruhigere Startseite

- **Desktop-Hinweis:** Statt eines langen Satzes steht dort „Noch keine Symbole auf dem Desktop.“ und ein leiser Link „Symbol hinzufügen“. Die Erklärung steht im Hinweis.
- **Projekte:** Ohne Projekte gibt es keine leere Karte mehr, nur einen ruhigen Knopf „＋ Erstes Projekt anlegen“ (`btn-first-project`). Mit Projekten erscheint die Karte wie bisher.
- **Profilkarte:**
  - Die Profilkarte unten links (`btn-owner`) ist entfernt.
  - Profil und Einstellungen erreicht man über das Profilsymbol oben rechts (`btn-user`).
  - Es heißt für Bildschirmleser „Dein Profil – Einstellungen öffnen“ bzw. „Profil: Name – …“.

## Tests: vorher rot, jetzt grün

| Fehler | Test | Beleg rot |
|---|---|---|
| Chip-Reihe außerhalb der Leiste, Leiste über den Spalten, Web-Apps ragen über, Windows-Symbole über dem Infobereich, durchsichtige Taskleiste, Mac-Lücken, Fenster unter der Leiste | `T0816Leiste_Ui.Startseite_mit_Anheftungen` (4 Stile), `Zehn_Fenster` (4 Stile) | `logs/rot-1-leiste.log` (7 rot) |
| Abgeschnittene Texte mit echter Schrift (Papierkorb, „Wissen…“ …) | `T0816Leiste_Ui.Texte_echte_Schrift` | `logs/rot-1-leiste.log` |
| Fenster enden nicht über der Leiste (Kern) | `T0816LeisteKern.Fenster_bleiben_ueber_der_Leiste` | Kompilierfehler, dann „Fenster 2: Y 64 + H 540 = 604 > 600“ |
| Schrift auf Gold unter 4,5 : 1 (Kern) | `T0816LeisteKern.Schrift_auf_Akzent_ist_lesbar`, `Auf_Gold_dunkel` | Kompilierfehler (keine Hilfe vorhanden) |
| Schrift auf Gold unter 4,5 : 1 in Start, Einstellungen, Projekte, Office, KI, Werkzeuge, Brief | `T0816Design_Ui.Schrift_auf_Gold_ist_lesbar` | `logs/rot-2-d2-d13.log` (alter Stand per Worktree) |
| Profilkarte unten links, Profilsymbol ohne Namen | `T0816Design_Ui.Profil_nur_oben` | `logs/rot-2-d2-d13.log` |
| Leere Projektkarte, langer Desktop-Hinweis | `T0816Design_Ui.Leere_Startseite_dezent` | `logs/rot-2-d2-d13.log` |
| Unruhiger Standard-Hintergrund, Gold-Orbit fällt zurück | `T0816LeisteKern.Ruhiger_Standard_Hintergrund` | `logs/rot-3-hintergrund.log` |
| Startmenü über der Leiste, Karte „Angeheftet“ unter der Leiste (130 %), „Präsentationen“ abgeschnitten | `Startmenue_ueber_der_Leiste`, `Startseite_mit_Anheftungen`, `Texte_echte_Schrift` | `logs/rot-4-startmenue-spalte-wort.log` |
| Windows-Taskleiste legt nach dem Öffnen alles in „•••“ | `T0816Leiste_Ui.Windows_Leiste_nutzt_den_Platz` | `logs/rot-5-windows-ueberlauf.log` („nur 0 Symbole sichtbar“) |
| Trendo-Leiste bleibt nach Fensterwechsel eingeklappt | `T0816Leiste_Ui.Ueberlauf_und_Hover` | im Lauf vor der Korrektur rot (`logs/gezielt-app-1.log`) |

Gegenproben, damit die Prüfung nicht wirkungslos ist:

- `Pruefung_schlaegt_an`: Ein künstlich breiter Eintrag wird als „ragt“ erkannt.
- `Handgekuerzt_wird_erkannt`: „Wissen…“ wird erkannt, „Lädt…“ und ganze Wörter nicht.
- `Schrift_auf_Gold_ist_lesbar`: bricht ab, wenn keine Goldfläche gefunden wurde.

## Gezielte Läufe (Endstand)

- **App** (`Trendo.App.Tests.exe`, 49 Klassen):
  - Klassen: T0816Leiste_Ui, T0816Design_Ui, OsStyles_Ui, DockLookUiTests, DesignPaket1/3/4_Ui, StartMenu_Ui, StartMenu_StudioFenster, Fenster_Ui, Fenster_Behalten_Ui, Fenster_Erscheint_Ui, WindowStayTests, WindowBackTests, DesktopIconsUiTests, W0b_Look, W0b_Hintergrund_Farbe_Ui, Modern_Ui, Sys10_Office_Ui, Sys12_Bedienung_Ui, GlassBlurTests, DesktopBlur_Ui, Density_Ui, RechteKernUi, ProgrammSeiteUi, W1_Apps, DesignHonesty, QA017_Keyboard, ProgramHeadDesign_Ui, PlanPhoto_Ui, DiskMap_Ui, Studio3DViewport_Ui, W5_X10_Ui, UebersichtEinfach_Ui, Einfachheit_Ui, StyleAndBrand_Ui, NotStopp_Ui, W45_Tabs_Ui, T0806Kontextmenue_Ui, ProgramShellUiTests, ProfiRahmen_Ui, TvPlus_Ui, W0_SetupWizard, MusikStudio_Ui, ClaudeDock_Ui, T0710_MenuBar_Ui, SimpleMode_Ui, EinfachBedienen_Ui.
  - Ergebnis: **231 bestanden, 0 Fehler, 0 übersprungen** (`logs/gezielt-app-final.log`, rund 11 Minuten).
- **Kern** (`dotnet test` mit Filter T0816LeisteKern, W0b, Sys10, Sys12, Sys13, T0777, NoFixedUser, RechteKern, WindowManager, Wave0_Setup):
  - Ergebnis: **340 bestanden, 2 übersprungen** (SYS-10 LibreOffice/Tesseract, wie bisher), 0 Fehler (`logs/gezielt-kern.log`).
- **Tempo-Paket:**
  - `DeadButtonTests` nur ausgeführt, nicht angefasst: **93 bestanden, 0 Fehler** (`logs/tempo-deadbutton.log`).
  - Die übrigen Testdateien des Tempo-Pakets habe ich weder angefasst noch laufen lassen.
- **Angepasste bestehende Tests**, begründet, keiner geschwächt:
  - `OsStylesUiTests` (Zeile 329): erwartete weiße Schrift auf dem GNOME-„Speichern“. Jetzt wird `OnAccent` erwartet und zusätzlich ≥ 4,5 : 1 geprüft (D2).
  - `Tests.cs` `Wave0_Setup` und `W0bLookTests.Accent`: Standard-Hintergrund jetzt „graphit“ statt „orbit“ (D4).
  - Die Migration „Abendrot → Orbit“ (T-0224) ist unverändert getestet.

## Bilder (vorher → nachher)

| Fall | vorher | nachher |
|---|---|---|
| 00 alle Stile, 4 Größen | `vorher/00-matrix-leisten-alle-stile.png` | `nachher/00-matrix-leisten-alle-stile.png` |
| 01 Trendo 1366, 10 Anheftungen | `vorher/01-…-zeile-ragt-heraus.png` | `nachher/01-trendo-1366-angeheftet.png`: alles in der Leiste, „Weitere (4)“ |
| 03 Größe 115 %, 5 Web-Apps | `vorher/03-…-webapps-abgeschnitten.png` | `nachher/03-trendo-1366-groesse115-webapps.png`: Papierkorb und Facebook sichtbar |
| 04 1920, Größe 130 % | `vorher/04-…-leiste-ueber-spalten.png` | `nachher/04-trendo-1920-groesse130.png`: Leiste in eigener Zeile, Karte „Angeheftet“ scrollt über der Leiste |
| 05 zehn Fenster | `vorher/05-trendo-1366-zehn-fenster.png` | `nachher/05-…`: Fenster enden über der Leiste, laufend markiert |
| 06 Windows 130 %, zehn Fenster | `vorher/06-…-ueberlappung-infobereich.png` | `nachher/06-…`: Infobereich frei, „•••“, deckend |
| 07/08 Mac-Dock | `vorher/07-…`, `vorher/08-mac-dock-luecken.png` | `nachher/07-…`, `nachher/08-mac-1920-dock-ohne-luecken.png` |
| 09 Hover | `vorher/09-trendo-hover-anheben.png` | `nachher/09-trendo-hover.png`: leicht angehoben, keine Vergrößerung |
| 20 Desktop 1920 | `vorher/20-desktop-trendo-1920.png` | `nachher/20-desktop-trendo-1920.png`: Graphit, kein Blau, keine Profilkarte |
| 21 Startmenü | `vorher/21-startmenue-trendo.png` | `nachher/21-startmenue-trendo.png`: über der Leiste |
| 24 Einstellungen | `vorher/24-seite-einstellungen.png` | `nachher/24-seite-einstellungen.png`: dunkle Schrift auf Gold |

Keine Benutzer- oder PC-Namen in den Bildern: Avatar „T“, Besitzer „Trendo“, Pfade nicht sichtbar.

## Selbstprüfung (von Hand)

- Die Agenten `ecc:csharp-reviewer` und `silent-failure-hunter` standen in dieser Sitzung nicht als Werkzeug zur Verfügung. Ich habe den Diff von Hand nach denselben Punkten geprüft.
- Geprüft und gefunden:
  - Keine leeren `catch`.
  - Das Löschen des Prüfordners im Render-Werkzeug meldet Fehler auf stderr.
  - Klick-Handler der Leiste rufen dieselben Wege wie vorher auf (`ActivateOrOpenStudio`, `TaskbarClick`).
  - Neue statische Pinsel sind unveränderlich.
  - `CalmLook` merkt sich die vorige Schrift je Knopf über eine `ConditionalWeakTable`, ohne Speicherleck.
- Zwei echte Befunde aus der Bildprüfung sind behoben: die zwischengespeicherte Messung in Leiste und Windows-Taskleiste sowie die losgelöste Wortmessung.

## Offene Reste (ehrlich)

- **Leiste und Fenster:**
  - Feste Programme (z. B. Einstellungen) werden nicht mit ihrem offenen Fenster zusammengeführt. „Einstellungen“ steht dann als festes Programm und als laufendes Fenster in der Leiste. So bleiben die bestehenden Tests mit `task-settings` gültig.
  - Im Windows-Stil werden angeheftete Studios und laufende Fenster noch nicht zusammengeführt.
  - Ein aktives Fenster kann bei sehr schmaler Fläche in „Weitere“ landen. Windows 11 hält das aktive sichtbar.
- **Linke Spalte:** Die Kachel „Angeheftet“ links bleibt zusätzlich zur Leiste. Sie wegzunehmen wäre eine eigene Entscheidung.
- **Farben:**
  - Das Orange von Claude (`ClaudeAccent`) mit weißer Schrift ist nicht geändert.
  - Fotosymbole der festen Leistenprogramme bleiben bis D3.
- **Prüfabdeckung:**
  - Die Textprüfung mit echter Schrift deckt Leiste, Seitenleiste und Startseite ab, nicht jede Studio-Seite.
  - Heller Modus und Hoher Kontrast sind nicht gerendert.
- **Werkzeuge:**
  - Plugins, Agenten und MCP-Werkzeuge (unslop, frontend-design, Context7, csharp-reviewer …) waren in meiner Sitzung nicht aufrufbar.
  - Die Skill-Datei von unslop habe ich gelesen und als Leitlinie befolgt: ruhig, keine Verläufe, kein Leuchten, ganze Wörter.

## Vorschlag für „Neuerungen“

> **Ruhigere Oberfläche und eine Leiste, die passt.**
>
> Offene Fenster und angeheftete Studios stehen jetzt direkt in der Leiste unten. Ein Strich zeigt, was läuft, ein goldener Strich zeigt das aktive Fenster. Wird es eng, kommt der Rest in „Weitere“. Fenster und Startmenü enden über der Leiste, nichts ragt mehr heraus. Das gilt auch im Windows-, Mac- und GNOME-Stil.
>
> Schrift auf goldenen Knöpfen ist jetzt dunkel und gut lesbar. Neuer, ruhiger Standard-Hintergrund „Graphit“; alle bisherigen Hintergründe bleiben wählbar. Die Startseite ist aufgeräumter. Profil und Einstellungen erreichst du über das Profilsymbol oben rechts.
>
> **Ehrlich:** Die Fotosymbole der festen Programme in der Leiste bleiben vorerst. Ein Umschalter „Foto | Schlicht“ kommt in einer späteren Etappe. Ein offenes Einstellungsfenster kann noch neben dem festen Knopf „Einstellungen“ stehen.
