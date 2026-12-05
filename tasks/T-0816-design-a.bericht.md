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

## Korrekturen nach Gegenprüfung (Urteil NACHBESSERN)

Neuer Commit auf demselben Zweig, kein force, kein amend. Je Befund ein Test, der rot wird, sobald die alte Fassung wieder eingesetzt wird (Mutation). Ablauf je Mutation: alte Stelle einsetzen, bauen, nur diesen Test laufen lassen, Datei zurücksetzen. Jede Log-Datei beginnt mit der eingesetzten Änderung (`-` neu, `+` alt) und endet mit dem roten Ergebnis. Die Mutationen liefen im Verlauf der Korrektur jeweils gegen den damaligen Stand; alle 24 sind rot. Rohlogs: `reports/T-0816/logs/mutation-*.log`.

Neue Testklasse: `tests/Trendo.App.Tests/T0816KorrekturUiTests.cs` (`T0816Korrektur_Ui`, 15 Tests). Dazu Kern `T0816LeisteKern.Verschoben_bleibt_auch_nach_Resize`.

### Blocker

| Befund | Behebung | Test | Mutation (rot) |
|---|---|---|---|
| **B1** Karte „Angeheftet“ und Startmenü-Kacheln schneiden Beschriftungen ab | `FitLeftColumn` rastet auf ganze Zeilen ein (`PinRowsHeight`, je Zeile die höchste Kachel), die feste Grenze 150 ist weg, der freie Platz wird genutzt. Beschriftungen in Karte und Startmenü-Kacheln brechen um, kein `MaxHeight`, kein „…“. | `Angeheftet_ganze_Zeilen` (130 %, 1366 × 768 und 1920 × 1080), `Ganze_Namen_in_Kacheln` | `mutation-B1-zeilen.log` (alte Grenze 150), `mutation-B1-namen.log` (`MaxHeight = 32`) |
| B1 – Prüfung | `ShellAudit` meldet Einträge, die in `pins-scroll` nur teilweise sichtbar sind (ganz außerhalb = rollbar, in Ordnung). Das Startmenü prüft `ShellAudit` über den neuen Textbereich `start-menu`. | Gegenprobe in `Angeheftet_ganze_Zeilen`: halbe Zeile → Befund „nur teilweise sichtbar“ | `mutation-B1-pruefung.log` |
| B1 – Wort mitten getrennt (beim Nachher-Bild selbst gefunden) | Die Karte zeigte „Präsentatione / n gestalten“. Namen in Kacheln brechen jetzt nur zwischen Wörtern um: Die Kachel gibt dem Namen die volle Breite, und ist ein einzelnes Wort breiter, wird die Schrift im Fenster gemessen und bis höchstens 9 pt verkleinert (`WholeWords`, Karte und Startmenü). `ShellAudit` meldet mit echter Schrift jedes mitten im Wort getrennte Wort (`WordSplit`). | `T0816Leiste_Ui.Texte_echte_Schrift` (36 Fälle) | `mutation-B1-wortmitte.log` (12 Befunde „Präsentationen … mitten im Wort getrennt“) |
| **B2** Schrift auf Gold stimmt erst durch das Netz | In der Quelle umgestellt: Einstellungen (Bedienstil-Kacheln samt Unterzeile, Design, Energie, Größe, Seitenleiste mit Symbol), Startmenü-Bereiche, Studios-Filter, „＋ Erstes Projekt anlegen“, „Freie Projekte auf GitHub finden“, „Startbildschirm übernehmen“, KI-Pfeil `desk-prompt-go`, Farbkreise, Freigabe- und Installationsknöpfe → `OnAccent`. Das Netz zählt jetzt jeden Eingriff (`CalmLook.GoldFixes`) und lässt sich abschalten (`CalmLook.GoldNet`). | `Quelle_ohne_Netz_lesbar`: Netz aus → Start, Einstellungen (alle Bereiche), Projekte, Studios, Startmenü ≥ 4,5 : 1; Netz an → **0 Eingriffe** | `mutation-B2-quelle.log` |
| B2 – Wechsel ohne Seitenwechsel | Klassen-Handler auf `Background` (Knöpfe und Rahmen): wird eine Fläche golden, wird die Schrift sofort dunkel; wird sie wieder dunkel, kehrt die eigene Schrift zurück. Wird jetzt schon im Konstruktor angemeldet. | `Netz_ohne_Seitenwechsel` | `mutation-B2-ohne-seitenwechsel.log` |
| B2 – Hover, gedrückt, deaktiviert | **Echter Fehler gefunden:** Die Fluent-Vorlage setzt beim Darüberfahren eine weiße Fläche mit weißer Schrift ein (gemessen 1,00 : 1 am KI-Pfeil), gedrückt und deaktiviert eine halbdurchsichtige graue. Neu: `CalmLook.AccentStates` gibt jedem Knopf auf der Akzentfläche eigene Zustandsfarben (darüber etwas heller, gedrückt leicht heller, deaktiviert gleiche Fläche mit blasserer Schrift, Schrift gemessen über `A11y.TextOn`). | `Zustaende_auf_Gold` (Fläche bleibt, ≥ 4,5 : 1, deaktiviert ≥ 3 : 1, prüft mindestens 6 Fälle) | `mutation-B2-zustaende.log` |
| **B3** Test übersprungen, wenn das Render-Werkzeug fehlt | `tools/Trendo.Render` ist jetzt in `Trendo.sln` und als `ProjectReference` (ohne Assembly) im App-Testprojekt – es wird mit den Tests gebaut. Kein `Assert.Skip` mehr: fehlt das Werkzeug oder enthält es eine andere `TrendoOS.dll` als der Testlauf (SHA-256-Vergleich), schlägt der Test fehl. Die Fallzahl 36 wird geprüft (4 Stile × 2 Größen × 2 Skalierungen × Szenen: Trendo 3, sonst 2 = 12 + 24). | `T0816Leiste_Ui.Texte_echte_Schrift` | `mutation-B3-werkzeug-fehlt.log`, `mutation-B3-werkzeug-veraltet.log` |

### SOLLTE

| Nr. | Befund | Behebung | Test | Mutation (rot) |
|---|---|---|---|---|
| S1 | „Weitere“ und `os-more` verlieren die Kontextmenüs | Jeder Eintrag in „Weitere“ bzw. „•••“ hat ein Untermenü: „Öffnen“ bzw. „Wechseln zu“ und dieselben Befehle wie der Rechtsklick (Lösen, Fenster schließen) – `OverflowItem` für beide Leisten. | `Weitere_und_Rechtsklick` | `mutation-S1-weitere.log` |
| S2 | Hinweis „Viele Fenster sind offen“ kann verschwinden | Überlauf nimmt nur Knöpfe (`.OfType<Button>()`). | `Hinweis_bleibt` | `mutation-S2-hinweis.log` |
| S3 | Aktive und laufende Fenster vor Angehefteten sichtbar | Trendo: Rangfolge `DockRank` (zuerst Angeheftete, dann Web-Apps, feste, feste mit Fenster, Fenster; das aktive nie). Windows: zuerst Programme ohne Fenster, dann laufende, das vordere bleibt. Laufend = Strich, aktiv = langer goldener Strich; feste Programme und ihr Fenster sind ein Knopf, der wie der Fenster-Eintrag wirkt (nach vorn, minimieren, wiederherstellen). Dabei gefunden: lag der feste Knopf schon in „•••“, wurde das Fenster doppelt gezeigt – behoben. | `Offene_Fenster_zuerst_sichtbar` (Trendo und Windows, zehn Fenster, 130 %) | `mutation-S3-offene-zuerst.log`, `mutation-S4-fest-zusammen.log` |
| S4 | Doppelte Wörter („Texte“, „Einstellungen“) | Offene Fenster fester Programme stehen nicht mehr doppelt in der Leiste. `DockShortWord` wählt ein noch freies Hauptwort („Texte & Tabellen“ neben „Texte“ → „Tabellen“, „Neues Projekt starten“ → „Projekt“). Beim Nachher-Bild 05 selbst gefunden und behoben: das Fotoalbum-Fenster hieß wie das feste „Medien“ (jetzt „Fotos“), und „Werkzeuge:“ trug den Doppelpunkt des Titels. | `Woerter_einmalig` | `mutation-S4-woerter.log` |
| S5 | Einheitliche Wortgröße, Alltagswörter, voller Name im Hinweis | Alltagswörter für zu lange Hauptwörter (Präsentationen → Folien, Einladungen → Karten, Automatisieren → Abläufe, Lebenslauf → Bewerbung). Der volle Name bleibt Hinweis und Bildschirmleser-Name. Mit echter Schrift meldet `ShellAudit` jedes Wort unter 11 pt. | `Woerter_einmalig`, `Texte_echte_Schrift` | wie S4 |
| S6 | Blau-Reste, bunte Symbole | Seitenspalte der Einstellungen-App `#F20E131C` (Marineblau) → `#F2161618`, Bereichs-Navigation `#55101830` → `#33000000`, Startmenü-Profil `#332F6BFF` → neutral, Profilzeichen einfarbig. Die Gruppen-Überschriften der Einstellungen zeigten farbige Emoji (🖥, 🛡 erschienen blau) – jetzt einfarbige Linien-Symbole. Karte „Angeheftet“, Startmenü (Kacheln und Listen) und Fenstertitel nutzen das einfarbige `CalmGlyph`. | `Keine_Blau_Reste` | `mutation-S6-blau.log`, `mutation-S6-seitenspalte.log`, `mutation-S6-emoji.log` |
| S7 | Event-Leck bei `SizeChanged` (Mac-Dock) | Der Handler wird beim Aushängen abgemeldet und beim Einhängen nur einmal angemeldet. | `Mac_kein_Handler_Leck` (fünfmal aus- und eingehängt, ein Größenwechsel = 1–2 Einpassungen) | `mutation-S7-leck.log` |
| S8 | Fehlende Leiste galt als „sauber“ | `ShellAudit` erwartet je Stil seine Leisten (Trendo `top-bar`/`dock-bar`, Windows `os-taskbar`, Mac `os-menubar`/`os-dock`, GNOME `os-topbar`) und meldet eine fehlende als Befund; ohne Oberfläche ebenfalls. | `Fehlende_Leiste_ist_Befund` (Gegenprobe je Stil) | `mutation-S8-leiste.log` |
| S9 | Fehlende Tests | verschobenes Fenster nach Resize (Kern); „Weitere“ öffnet genau dieses Studio; Rechtsklick `dock-pin-toggle-*` und `dock-close-*`; `pinbar-*` in der Leiste (dazu Prüfung in `ShellAudit`); Hell und Hoher Kontrast (Leisten und Schrift auf Gold, Netz aus) | `T0816LeisteKern.Verschoben_bleibt_auch_nach_Resize`, `Weitere_und_Rechtsklick`, `Angeheftete_in_der_Leiste`, `Hell_und_Kontrast` | `mutation-S9-kern-verschoben.log` (`!w.Moved` entfernt), `mutation-S9-pinbar.log`, `mutation-S9-hell-kontrast.log` |

### KANN

- **Mac „‹ Zurück“ grau auf grau:** ohne vorige Seite jetzt ohne grauen Kasten, Zeichen blass in `Muted` (≥ 3 : 1). Test `Mac_Titel_und_Zurueck`, Mutation `mutation-KANN-mac-zurueck.log`.
- **Fenstertitel „Desktop einrichten“ über „Projekte“:** Die Titelzeile im Mac- und GNOME-Stil nimmt den Seitentitel (`PageTitle`), nicht den Modulnamen. Test `Mac_Titel_und_Zurueck`, Mutation `mutation-KANN-mac-titel.log`.
- **SemiBold auf Gold:** nicht geändert. Die dunkle Schrift erreicht auf Gold `#B38B22` 5,4 : 1 auch in normaler Stärke, die Schriftstärke ist dafür nicht nötig. Wo SemiBold steht (z. B. Titel der Bedienstil-Kacheln), war es schon vorher Teil der Gestaltung.
- **Luma entfernt** (`CalmLook`).
- **`GoldLike` richtig beschrieben:** Der Name täuscht. Es greift für jede deckende Fläche (Deckkraft ≥ 230), die der gerade gewählten Akzentfarbe entspricht (Summe der Abweichungen in Rot, Grün und Blau unter 24), **und** unabhängig vom Akzent für goldene Töne (Farbton 30–60°, Helligkeit ≥ 45 %, kräftig gesättigt). Bei blauem Akzent behandelt es also blaue Akzentflächen und weiterhin goldene Flächen. Die Schrift wird nicht fest dunkel gesetzt: `AccentStates` misst sie über `A11y.TextOn` (auf Blau wird sie weiß); das Netz selbst setzt dunkle Schrift nur, wenn die vorhandene unter 4,5 : 1 liegt. Eine blaue Statusfläche, die fast genau der blauen Akzentfarbe gleicht, würde mitbehandelt – das ist gewollt, weil dort dieselbe Lesbarkeitsfrage gilt.
- **Testcode:** `catch` fängt `IOException` und `UnauthorizedAccessException`; jede Testklasse räumt ihre eigenen `trendo-ui-*`-Ordner in `Reset()` weg.

### Bilder nach den Korrekturen

Alle Nachher-Bilder unter `reports/T-0816/nachher/` sind mit dem Endstand neu gerendert (dieselben 12 Fälle, dazu neu `10-trendo-1366-groesse130-angeheftet.png` als Gegenprobe für die Karte bei 130 %) und selbst angesehen:

- 01: Karte „Angeheftet“ zeigt drei ganze Zeilen, „Präsentationen gestalten“ ungetrennt; der Rest ist rollbar.
- 10 (130 %): genau eine ganze Zeile, keine halbe Beschriftung.
- 05: jedes Wort einmal („Werkzeuge“, „Fotos“, „Projekte“ …), das aktive Fenster mit langem goldenem Strich, „Weitere (9)“.
- 06 (Windows): laufende Programme mit Strich, das aktive hinterlegt, Infobereich frei.
- 07/08 (Mac): Titel „Projekte“ bzw. „Einstellungen“ passt zum Inhalt; „‹ Zurück“ ohne grauen Kasten.
- 21: Startmenü mit ganzen Namen in den Kacheln, Bereich „Alle“ mit dunkler Schrift auf Gold, Profil ohne Blau.
- 24: Bedienstil-Kachel „Trendo“ mit dunkler Unterzeile, Seitenspalte neutral statt Marineblau, Gruppen-Symbole einfarbig.

### Gezielte Läufe nach den Korrekturen

- **App** (dieselben 49 Klassen wie oben plus `T0816Korrektur_Ui`): erster Lauf 246 Tests, 2 rot (`logs/korrektur-gezielt-app-1.log`: `Fenster_Behalten_Ui` und `Fenster_Ui` erwarteten `task-settings`, siehe unten) – nach Anpassung und auf dem Endstand **246 bestanden, 0 Fehler, 0 übersprungen** (`logs/korrektur-gezielt-app-final.log`, rund 12 Minuten).
- **Kern** (Filter wie oben): **341 bestanden, 2 übersprungen** (SYS-10 LibreOffice/Tesseract), 0 Fehler (`logs/korrektur-gezielt-kern.log`).
- **Tempo-Paket:** `DeadButtonTests` nur ausgeführt, nicht angefasst: **93 bestanden, 0 Fehler** (`logs/korrektur-tempo-deadbutton.log`). Die übrigen Tempo-Testdateien (T0807, FilePick/T0201, PathPickAudit, StudioClick, T0814Vorfrage, ClaudeBridge, ButtonProbe, Rundgang) weder angefasst noch gelaufen.
- **Bau:** `dotnet build Trendo.sln -c Release` 0 Fehler; `tools/Trendo.Render` wird jetzt mitgebaut.

### Angepasste bestehende Tests (begründet, nicht geschwächt)

- `WindowStayTests` (Zeilen 51/55): Das Einstellungs-Fenster steht jetzt im festen Knopf `dock-settings`, nicht als zweiter Eintrag `task-settings` (S4).
- `StartMenuWindowTests.Jedes_Studio`: Für Studios fester Programme (Medien, Webseite, Schutz) vertritt der feste Knopf das Fenster. Der Test holt den zuständigen Knopf über `DockButtonNameForTests` und prüft dort, dass der Hinweis mit dem Studionamen beginnt und der Klick minimieren und wiederherstellen kann. Für alle anderen Studios unverändert.
- `T0816Leiste_Ui`: Überlauf-Test klickt jetzt „Öffnen“ im Untermenü und prüft, dass genau das Studio aufgeht.
- `WindowsUiTests` (`Fenster_Ui.SwitchMaxClose`, `Fenster_Behalten_Ui.ReopenKeepsWindows`): klicken das Einstellungs-Fenster über seinen Leisten-Knopf (`DockButtonNameForTests`, jetzt `dock-settings`); `ReopenKeepsWindows` prüft weiter, dass alle drei Fenster ihren Knopf haben, und zusätzlich, dass genau zwei als `task-*` stehen.

## Nacharbeit nach Nachprüfung (Urteil FREIGABE, N2–N5)

Neuer Commit auf demselben Zweig, kein force, kein amend. N1 (farbige Symbole im Windows- und Mac-Stil) ist bewusst nicht geändert – darüber entscheidet der Nutzer. Je Fix eine Mutation (Stelle zurückgesetzt, gebaut, nur der zugehörige Test): alle rot, Logs `reports/T-0816/logs/mutation-N*.log` und `mutation-KANN-symbole.log`.

| Nr. | Befund | Behebung | Test | Mutation (rot) |
|---|---|---|---|---|
| N2 | `PinsCard()` meldete `_pinsPanel.SizeChanged` bei jedem Aufbau neu an; die Liste überlebt jeden Neuaufbau | Handler nur einmal (`_pinsSizeHooked`). Neu `RebuildPinsCard()` (Karte neu aufbauen und an ihren Platz setzen) und der Zähler `FitLeftColumnRuns` für Tests. | `Angeheftet_kein_Handler_Leck`: viermal neu aufgebaut, ein Größenwechsel der Liste = genau 1 Einpassen | `mutation-N2-handler-leck.log` |
| N3 | `CalmLook._goldFixes` wuchs im Betrieb ohne Grenze | Die Liste sammelt nur bei `CalmLook.RecordGoldFixes` (Test-Schalter, Standard aus). Es bleibt der Zähler `GoldFixCount`. | `Netz_Liste_nur_im_Test`: Schalter aus → Zähler 2, Liste leer; an → 1 Eintrag | `mutation-N3-liste-waechst.log` |
| N4 | Mindestzahl gemessener Goldflächen | `LowOnGold` zählt die gemessenen Texte und Symbole auf Gold. `Quelle_ohne_Netz_lesbar` verlangt ≥ 50 (gemessen 70), `Hell_und_Kontrast` je Design und Stil ≥ 12 (gemessen z. B. 31 hell/Trendo, 19 hell/Windows). Fehlt ein Bereich der Einstellungen, schlägt der Test fehl (`NavPress`), statt ihn still zu überspringen. | beide Tests | `mutation-N4-mindestzahl.log` (Messung findet nichts → rot), `mutation-N4-bereich-fehlt.log` |
| N4 | `GoldNet` im finally | `GoldNet = false` steht in beiden Tests in einem eigenen `try … finally { GoldNet = true; }`; `RecordGoldFixes` ebenso. | – (Aufbau, nicht per Mutation belegbar) | – |
| N4 | Klasse mit `GoldNet` nicht parallel | `[Collection(nameof(GoldNetAllein))]` mit `CollectionDefinition(DisableParallelization = true)` – die Klasse läuft allein. | – (Aufbau) | – |
| N4 | Rückweg beim Rahmen | **Fehler bestätigt:** Wurde ein Rahmen wieder dunkel, blieb die vom Netz dunkel gesetzte Schrift dunkel (dunkel auf dunkel). Neu `RestoreInk`: Das Netz merkt sich die eigene Schrift (`ConditionalWeakTable`, schwach gehalten) und gibt sie zurück, sobald die Fläche nicht mehr golden ist; läuft nur über die gemerkten Elemente. Gilt für Rahmen und Knöpfe, auch bei abgeschaltetem Netz. | `Netz_ohne_Seitenwechsel`: Rahmen golden → dunkel, wieder dunkel → eigene helle Schrift, wieder golden → dunkel | `mutation-N4-rueckweg-rahmen.log` |
| N4 | Bedingte Asserts in `Offene_Fenster_zuerst_sichtbar` | Bei acht Fenstern jetzt fest: Angeheftete liegen in „Weitere“, kein Fenster. Danach werden weitere Fenster geöffnet, bis auch Fenster überlaufen. Dieser Fall **muss** eintreten (sonst rot), und dann ist kein Angeheftetes (Trendo) bzw. kein ruhendes Programm (Windows) mehr sichtbar; das aktive Fenster bleibt sichtbar. | `Offene_Fenster_zuerst_sichtbar` | `mutation-N4-reihenfolge-trendo.log`, `mutation-N4-reihenfolge-windows.log` |
| N5 | Name `sm-pins-scroll` gab es nicht | Rollbereich des Startmenüs heißt `sm-pins-scroll`. `ShellAudit` prüft dort nur die angehefteten Kacheln (`sm-pin-*` samt Inhalt); „Zuletzt verwendet“ und die Liste A–Z rollen fortlaufend und bleiben ausgenommen. | `Startmenue_Kacheln_geprueft`: ungerollt sauber; halb herausgerollte Kachel → Befund | `mutation-N5-name.log`, `mutation-N5-pruefung.log` |
| KANN | Teilbaumlauf vor der Gold-Prüfung | Beide Klassen-Handler prüfen erst, ob die Fläche golden ist; nur dann laufen sie über den Teilbaum. | Verhalten unverändert (`Netz_ohne_Seitenwechsel`) | – (reine Einsparung) |
| KANN | „Werkzeuge“ und „Fotos“ mit gleichem Symbol (beide Modul SYS-02) | Das Fenster der Seite `medien` („Fotos“) bekommt in der Leiste das Bild-Symbol (`DockPageGlyph`). | `Werkzeuge_und_Fotos_eigene_Symbole` (Form als Raster verglichen) | `mutation-KANN-symbole.log` |

**Läufe nach der Nacharbeit (Endstand):**
- Bau `dotnet build Trendo.sln -c Release`: 0 Fehler.
- App, gezielt (`T0816Korrektur_Ui`, `T0816Leiste_Ui`, `T0816Design_Ui`, `WindowStayTests`, `StartMenu_Ui`, `StartMenu_StudioFenster`, `Fenster_Ui`, `Fenster_Behalten_Ui`, `Fenster_Erscheint_Ui`, `Fenster_Automation_Ui`, `OsStyles_Ui`, `DeadButtonTests`): **159 bestanden, 0 Fehler, 0 übersprungen** (`logs/nacharbeit-gezielt-app.log`). `T0816Korrektur_Ui` hat jetzt 19 Tests.
- Kern `T0816*`: **15 bestanden, 0 übersprungen** (`logs/nacharbeit-gezielt-kern.log`).
- Kein Volltest. `DeadButtonTests` nur ausgeführt, die übrigen Tempo-Testdateien weder angefasst noch gelaufen.

## Offene Reste (ehrlich)

Stand nach den Korrekturen:

- **Leiste und Fenster:**
  - Erledigt (Gegenprüfung S3/S4): feste Programme und ihr offenes Fenster sind ein Knopf; das aktive Fenster bleibt sichtbar, zuerst wandern Angeheftete in „Weitere“.
  - Im Windows-Stil zeigt die Taskleiste angeheftete Studios nicht als eigene Symbole (das war schon vor T-0816 so); zusammengeführt werden dort die festen Programme mit ihrem Fenster. Angeheftete Studios in der Windows-Taskleiste wären eine eigene Entscheidung.
  - Mehrere Fenster desselben festen Programms: der feste Knopf vertritt das erste, weitere stehen als eigene Einträge daneben (Windows gruppiert sie hinter einem Symbol).
- **Linke Spalte:** Die Kachel „Angeheftet“ links bleibt zusätzlich zur Leiste. Sie wegzunehmen wäre eine eigene Entscheidung.
- **Farben:**
  - Das Orange von Claude (`ClaudeAccent`) mit weißer Schrift ist nicht geändert.
  - Fotosymbole der festen Leistenprogramme bleiben bis D3.
  - Nachprüfung N1: Im Windows- und Mac-Stil sind die Symbole der Leiste farbig wie beim Original. Ob sie ruhig einfarbig werden, entscheidet der Nutzer – bewusst nicht geändert. **Entschieden – Nutzer 05.12.2026: Original lassen.**
  - Außerhalb der Kernseiten (Start, Einstellungen, Projekte, Studios, Startmenü) kann das Netz noch eingreifen; dort ist die Quelle nicht Stelle für Stelle umgestellt. Die Zahl der Eingriffe liefert `CalmLook.GoldFixCount` (die Liste `GoldFixes` nur mit dem Test-Schalter `RecordGoldFixes`).
- **Prüfabdeckung:**
  - Die Textprüfung mit echter Schrift deckt Leiste, Seitenleiste und Startseite ab, nicht jede Studio-Seite.
  - Die Prüfung auf halb sichtbare Einträge gilt für die Karte „Angeheftet“ (`pins-scroll`) und seit der Nacharbeit N5 für die angehefteten Kacheln im Startmenü (`sm-pins-scroll`).
  - Heller Modus und Hoher Kontrast sind in headless-Tests geprüft (`Hell_und_Kontrast`), aber nicht als Bild gerendert.
- **Werkzeuge:**
  - Plugins, Agenten und MCP-Werkzeuge (unslop, frontend-design, Context7, csharp-reviewer …) waren in meiner Sitzung nicht aufrufbar.
  - Die Skill-Datei von unslop habe ich gelesen und als Leitlinie befolgt: ruhig, keine Verläufe, kein Leuchten, ganze Wörter.

## Vorschlag für „Neuerungen“

> **Ruhigere Oberfläche und eine Leiste, die passt.**
>
> Offene Fenster und angeheftete Studios stehen jetzt direkt in der Leiste unten. Ein Strich zeigt, was läuft, ein goldener Strich zeigt das aktive Fenster. Ist ein festes Programm wie Einstellungen offen, steht es nur einmal da. Wird es eng, kommt zuerst Angeheftetes in „Weitere“, offene Fenster bleiben sichtbar. Auch in „Weitere“ kannst du lösen und schließen. Fenster und Startmenü enden über der Leiste, nichts ragt mehr heraus. Das gilt auch im Windows-, Mac- und GNOME-Stil.
>
> Schrift auf goldenen Knöpfen ist dunkel und gut lesbar, auch beim Darüberfahren und Drücken. Neuer, ruhiger Standard-Hintergrund „Graphit“; alle bisherigen Hintergründe bleiben wählbar. Die Startseite ist aufgeräumter, angeheftete Studios zeigen ihren ganzen Namen. Profil und Einstellungen erreichst du über das Profilsymbol oben rechts.
>
> **Ehrlich:** Die Fotosymbole der festen Programme in der Leiste bleiben vorerst. Ein Umschalter „Foto | Schlicht“ kommt in einer späteren Etappe. In der Windows-Taskleiste stehen angeheftete Studios weiterhin nicht als eigene Symbole.
