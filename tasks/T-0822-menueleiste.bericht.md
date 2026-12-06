# T-0822 – Oben nur die Leisten wie bei Windows (Menüband aus)

Zweig `claude/T-0822-menueleiste`, Basis main 957c0ea26. Stand 06.12.2026.

Wunsch: „oben die leiste wo datei usw ist reicht die knöpfe untendrunter sind zuviel daher mache alles so das oben nur die leisten sind wie bei windows“.

## Ursache

Die Programm-Hülle (`MainWindow.ProgramShell.cs`) baute für jedes Programm unter der Menüleiste (T-0710) ein Menüband `prog-ribbon` mit 7 bis 37 sichtbaren Knöpfen. Dazu kamen Blocker-Chip, Exporte, Vorlagen, Profi-Gruppe und Hilfe. Fast alle Befehle standen damit doppelt: einmal in der Menüleiste und einmal im Band. Im Windows-Stil kam die Knopfzeile von `OsProgramChrome` dazu, im Mac-Stil die Werkzeugzeile und bei GNOME die Werkzeugreihe. Gemessen: Die Arbeitsfläche begann im Trendo-Stil Profi bei 309–390 px, mit Band bei 7–37 sichtbaren Knöpfen.

## Umsetzung

- **Neue Einstellung `UserSettings.Knopfleiste`** (Standard `false`). In der App heißt sie `MainWindow.ProgramBand`: speichern, Audit-Eintrag `program.band` und die offene Ansicht neu aufbauen.
- **Das Band bleibt im Baum, nur unsichtbar.** `BandOff` setzt `IsVisible=false` und die Klasse `knopfleiste-aus`. Das gilt für das Trendo-Band, die Windows-Knopfzeile, die Mac-Werkzeugzeile (`prog-toolbar`) und die GNOME-Werkzeugreihe. Die Kopfleiste mit ☰ bei GNOME und die globale Menüleiste beim Mac bleiben unverändert.
- **Menüleiste in eigener Zeile.** Ohne Band steht die Menüleiste (Datei, Bearbeiten, Ansicht …) in voller Breite unter der Kopfzeile (`prog-head-rows`). So rutscht kein Menü mehr unter „…“; vorher geschah das im Künstlerstudio.
- **Kopfzeile kompakter, mit Hauptschritt.** Neben „Speichern“ steht ein Knopf `prog-next` mit dem ersten Hauptbefehl des Programms, zum Beispiel „+ Ebene“ oder „Neue Reise“. Er löst denselben Befehl aus wie das Band. Golden ist er nur ohne Blocker, und es bleibt beim Grundsatz „ein goldener Knopf je Ansicht“ (V-03). Hat ein Programm keinen ausgewiesenen Hauptbefehl, kommt der erste Befehl nach `SimplePrefer`, und der ist nicht golden.
- **Blocker.** „Jetzt einrichten …“ steht als Hinweiszeile `prog-blocker` über der Arbeitsfläche. Zusätzlich gibt es den Menüeintrag `prog-blocker-setup` nach dem Hauptbefehl, sonst am Ende des ersten Fachmenüs, sonst im Hilfe-Menü.
- **Einfach.** Erster Schritt (`prog-first-step`) bzw. Hauptschritt und Blocker bleiben sichtbar. Alles aus „Mehr“ steht in der Menüleiste.
- **Umschalter.** „Ansicht ▸ Knopfleiste anzeigen“ (`view-band`) ist ein Häkchen-Eintrag. Er wird gemerkt und gilt auch nach einem Neustart.
- **Klappfelder.** Knöpfe mit Klappfeld (Exporte, Vorlagen, „Mehr“) öffnen aus dem Menü (`ShowFlyoutOf`), auch wenn das Band unsichtbar ist. Als Anker dient die Menüleiste. `FromButton` sperrt solche Einträge nicht mehr.
- **Claude.** `ClaudeSichtbar` zählt Knöpfe im ausgeblendeten Band als bedienbar. Claude kann dieselben Befehle also weiter auslösen, und `ClaudeBedienbar(prog-undo)` bleibt wahr.
- **Tastenkürzel** (Strg+S/Z/Y usw.) verarbeitet der Tastatur-Handler der Programmansicht, unabhängig vom Band. Er ist unverändert, die Kürzel wirken weiter.

Geänderte Dateien: `src/Trendo.Core/UserSettings.cs`, `src/Trendo.App/MainWindow.ProgramShell.cs`, `MainWindow.MenuBar.cs`, `MainWindow.OsPrograms.cs`, `MainWindow.ClaudeOperate.cs`, `tools/Trendo.Render/Program.cs` (Modus `TRENDO_T0822_BILDER`), Tests siehe unten.

## Tests

### Neu: `T0822Menueleiste_Ui` (4 Tests), vorher rot

Rot-Nachweis gegen den Stand ohne Umsetzung: `reports/T-0822/logs/rot-vorher-T0822Menueleiste.log`, 4 von 4 rot (Knopfleiste sichtbar, kein Umschalter, kein Hinweis zum Anfangen).

1. `Band_off_by_default_menu_has_all_toggle_remembered`: Standard aus. Für 6 typische Programme in 3 Stufen gilt: Band unsichtbar, Menüleiste sichtbar, Band-Befehle sind eine Teilmenge der Menüeinträge, ein Hinweis zum Anfangen ist sichtbar, und die Arbeitsfläche liegt höher als mit Band. Der Umschalter über `menu-view-band` wird gespeichert und wirkt auch in einem neuen Fenster.
2. `Every_band_command_is_in_the_menu_for_all_programs`: **alle Hüllen-Programme in allen drei Stufen**. Band-Ids sind eine Teilmenge der Menü-Ids (Befehle, Exporte, Vorlagen, Profi, Hilfe, Team, KI, Blocker, „Mehr“). Jeder Menüeintrag hat eine Wirkung, je Ansicht gibt es höchstens einen goldenen Knopf und einen sichtbaren Hinweis zum Anfangen.
3. `Main_step_blocker_flyouts_and_claude_without_band`: Belege & Spesen: echter Klick auf `prog-next` in Einfach und Profi. Bild-KI: Blocker-Hinweis und Menüeintrag führen zur KI-Bibliothek. Verlauf und Projektdaten öffnen aus dem Menü, Claude kann bedienen.
4. `Os_styles_without_band`: Windows (Menüleiste, keine Knopfzeile, „Verlauf …“ öffnet aus dem Menü), Mac (globale Menüleiste, keine Werkzeugzeile), GNOME (☰, keine Werkzeugreihe).

### Angepasste Tests und Gründe

| Test | Anpassung | Grund |
|---|---|---|
| `UiTests.Ui.Open` | Neuer Parameter `knopfleiste = true`; der Testrahmen schaltet das Band für bestehende Tests ein. | Vorbild ist der bestehende Vorrang der Stufe Erweitert in `Ui.Open`. Rund 60 Tests klicken über `RealClick`, `V<>` und `Get<>` echte, sichtbare Band-Knöpfe. Ohne diese Einstellung fielen in einem Probelauf 13 von 68 Tests in 10 Klassen, und zwar nur, weil die Knöpfe unsichtbar sind, nicht wegen einer fehlenden Funktion. So prüfen diese Tests die Funktionen weiter, ohne aufgeweicht zu werden. Den Standard „aus“ prüfen T0822 und V-01/V-03 (beide Zustände). |
| `ProgramHeadDesign_Ui` V-03 `One_gold_button_per_view` | Läuft jetzt mit Band aus **und** an. Ohne Band wird `prog-next` als goldener Knopf erwartet statt prog-cmd/prog-export. | Neue Regel: Der Hauptschritt steht in der Kopfzeile. Die Prüfung „genau ein goldener“ bleibt gleich streng und gilt jetzt doppelt. |
| `ProgramHeadDesign_Ui` V-01 `Workspace_starts_in_upper_third` | Läuft mit Band aus und an. Neu wird geprüft, dass `prog-next` nicht aus dem Fenster ragt. | Die Grenze „oberes Drittel“ bleibt unverändert; die Prüfung wurde nur erweitert. |
| `GrossprojektUebergabe_Ui.Open` | `w.ProgramBand = true` nach `ProgramSetLevel(Erweitert)` | Wie `Ui.Open`: eigener Fenster-Helfer, klickt echte Export-Knöpfe (`prog-export-pdf/-docx`). 5 von 7 Tests fielen nur, weil der Knopf unsichtbar war; Übergabe und Export blieben unverändert. |
| `T0782Lernen_Ui.Tutor_drop_context_child` | `k.ProgramBand = true` für das zweite Fenster (Kinderprofil) | Gleicher Grund: `BueroAusbau_Ui.Cmd` klickt den echten Band-Knopf `prog-cmd-nh-socratic`. Die Prüfung „Kinderprofil kann sokratisch nicht ausschalten“ ist unverändert. |
| DeadButton, Density, UebersichtEinfach V10, V-01…V-10, T0816*, ProfiRahmen | **Nicht geändert.** | Laufen über `Ui.Open` mit Band an und sind grün. Bei DeadButton gilt: Unsichtbare Knöpfe zählen nicht; jeden Menüeintrag prüft T0822 Test 2. |

### Testläufe (Release-Build, gezielt, kein Volltest)

Release-Bau `dotnet build Trendo.sln -c Release`: **0 Fehler** (`reports/T-0822/logs/build-release.txt`).

| Lauf | Ergebnis | Rohlog |
|---|---|---|
| Hülle, Kopf, Einfach, Stile: T0822Menueleiste_Ui, ProgramHeadDesign_Ui, T0710_MenuBar_Ui, OsStyles_Ui, SimpleMode_Ui, EinfachBedienen_Ui, DeadButtonTests, Density_Ui, UebersichtEinfach_Ui, UebersichtVorschlaege_Ui, alle 8 T0816*-Klassen, ProfiRahmen_Ui, ProgramShellUiTests, ProgramLevel_Ui, DesignPaket1/3/4_Ui | **312 von 312 grün** | `logs/gezielt-huelle.log` |
| Kern: T0777StilleTests, NoFixedUserTests, T0777KatalogBeleg | **12 von 12 grün** | `logs/core-stille-nofixeduser.log` |
| Eigene Fenster (`new MainWindow`, Band aus) und Stichproben: 53 Klassen, darunter alle RechteKern*, Hüllen-Etappen T0708–T0717, AudioPro, FilmStudio, Kuenstlerstudio, T0820aGeld, LetterPro, MailFull | 328 Tests: 317 grün, **7 rot**, 4 mit Grund übersprungen (Echt-Läufe mit Ollama/LibreOffice) | `logs/gezielt-eigenes-fenster-stichproben.log` |
| Nachlauf nach der Anpassung: GrossprojektUebergabe_Ui, T0782Lernen_Ui, MailFull_Ui | **20 von 20 grün**, 1 mit Grund übersprungen | `logs/gezielt-nachlauf.log` |

Die 7 roten Tests im dritten Lauf: 5× GrossprojektUebergabe und 1× T0782Lernen klickten unsichtbare Band-Knöpfe; angepasst wie oben und im Nachlauf grün. Dazu kam 1× MailFull `Read_program`: Der Knopf „Ältere laden“ war direkt nach dem Nachladen noch da. Die Mail-Ansicht ist eine eigene Seite ohne Programm-Hülle, also ohne Bezug zu diesem Umbau. Im Nachlauf war der Test unverändert grün; er fällt also nur gelegentlich aus.

Rot-Nachweis vorher: `logs/rot-vorher-T0822Menueleiste.log` (4 von 4 rot).

## Bilder (Vorher/Nachher)

`reports/T-0822/bilder/`: 24 PNG, `messung.tsv` und `SHA256SUMS`. Erzeugt mit `tools/Trendo.Render` (`TRENDO_T0822_BILDER`), 1600×1000.

- Trendo-Stil, Einfach und Professionell: `trendo-{bewerbung,kuenstler,spesen,terminbuchung}-{einfach,profi}-{vorher-knopfleiste,nachher-menueleiste}.png`
- Windows-Stil, Professionell: `windows-{bewerbung,kuenstler,spesen,terminbuchung}-profi-{vorher-knopfleiste,nachher-menueleiste}.png`

Ich habe jedes Bild selbst angesehen. Nichts ist abgeschnitten, die Menüleiste läuft in voller Breite, der Hauptschritt steht golden in der Kopfzeile, und die Arbeitsfläche beginnt deutlich höher.

Messung (Oberkante der Arbeitsfläche in px, vorher → nachher; sichtbare Band-Knöpfe):

| Stil/Stufe | Oberkante | Band-Knöpfe |
|---|---|---|
| Trendo Einfach | 206–228 → 173–190 | 7–9 → 0 |
| Trendo Profi | 309–390 → 173–190 | 21–37 → 0 |
| Windows Profi | 259–279 → 203–222 | 21–37 → 0 |

Die Zahl der Menüeinträge ist vorher und nachher gleich (46–76). HeadAudit meldet in allen 24 Bildern keine Befunde.

## Ehrliche Reste

- **Text/Brief:** Der Brief (`LetterPro`) ist eine eigene Seite und läuft nicht über die Programm-Hülle; dieser Auftrag ändert nur die Hülle. Für die Bilder habe ich deshalb „Bewerbung“ als Textprogramm der Hülle genommen.
- **„Vorher“-Bilder** entstanden mit dem neuen Code und eingeschaltetem Band, nicht mit dem alten Build. Das Band ist dasselbe Steuerelement wie vorher, nur die Kopfzeile trägt zusätzlich den Hauptschritt.
- **Startseite, Studios außerhalb der Hülle** (eigene Seiten mit eigenen Leisten) sind unverändert.
- **Tests mit eigenem `new MainWindow`** laufen mit dem neuen Standard (Band aus). Alle 53 Klassen mit eigenem Fenster liefen gezielt mit. Weitere Programm-Tests, die `RealClick` über eigene Helfer ohne `Ui.Open` nutzen, sind ohne Volltest nicht ausgeschlossen. Sie fallen dann sichtbar mit „Sequence contains no matching element“ und lassen sich wie oben mit `ProgramBand = true` im Helfer anpassen.
- **MailFull `Read_program`** fällt gelegentlich aus (siehe oben), ohne Bezug zu diesem Umbau. Nicht behoben, weil das außerhalb des Auftrags liegt.
- Kein Gerätetest mit echtem Screenreader. Die AutomationNames sind gesetzt (`prog-next` = Befehlsname, Menüeinträge wie bisher).

## Neuerungen (Vorschlag für die Versionshinweise)

- Programme zeigen oben nur noch die Menüleiste (Datei, Bearbeiten, Ansicht …) wie unter Windows. Die Knopfreihe darunter ist weg, und die Arbeitsfläche beginnt bis zu 200 Pixel höher.
- Der wichtigste nächste Schritt steht als goldener Knopf neben „Speichern“.
- Wer die Knopfleiste möchte, schaltet sie unter „Ansicht ▸ Knopfleiste anzeigen“ ein. Trendo merkt sich die Wahl.

**Ehrlich:** Die Befehle sind nicht neu, sie stehen nur an einer Stelle statt doppelt. Programme mit eigener Seite (zum Beispiel der Brief) haben ihre eigenen Leisten behalten.

## Rust-Prüfung

NEIN. Das ist ein reiner UI-Umbau in Avalonia/C#: Sichtbarkeit, Menümodell, Einstellung. Rust brächte hier weder Tempo noch Sicherheit, und eine Sprachgrenze in der Oberfläche würde die Wartung nur erschweren.

---

# T-0822b – Dieselbe Regel für Programme ohne Programm-Hülle

Auftrag: Wunsch „mache alles so“ auch auf Brief, die Studios mit eigener Seite und die übrigen Programme anwenden. Oben steht nur die Menüleiste. Die Knopfreihe darunter ist standardmäßig aus und lässt sich mit derselben Einstellung `UserSettings.Knopfleiste` („Ansicht ▸ Knopfleiste anzeigen“) wieder einschalten. Jeder Befehl steht im Menü, keine Funktion geht verloren.

## Bestandsaufnahme (Stand `2839592c1`)

| Programm (Seite) | Knopfreihe unter der Menüleiste | Datei:Zeile (Basis) | Umgebaut |
|---|---|---|---|
| Text (`text`) | Reiter-Band Start/Einfügen/… | `MainWindow.TextPro.cs:233` | ja, jeder Reiter ist ein eigenes Menü (wie Word: Einfügen, Entwurf, Layout, Referenzen, Sendungen, Überprüfen) |
| | Dateireihe Speichern · Rückgängig · Wiederholen · Neu · Öffnen · Als PDF · Drucken | `MainWindow.Text.cs:235` | ja |
| | zweite Reihe Suchen · Schreibhilfe · Rechtschreibung · Mehr | `MainWindow.Text.cs:325` | ja |
| | Formatvorlagen-Galerie | `MainWindow.TextPro.cs:297` | ja, als Menü „Format“ |
| Tabelle (`tabelle`) | Office-Band mit Reitern und Gruppen | `MainWindow.Tabelle.cs:521` | ja, alle Reiter (auch die nicht geöffneten) als Menüs |
| Präsentation (`praesentation`) | Office-Band | `MainWindow.Praesentation.cs:369` | ja, wie Tabelle |
| 3D-Konstruktion (`cad`) | Band Datei/Grundkörper/Skizze/Bearbeiten/Baugruppe | `MainWindow.Cad.cs:155` | ja, Menü „Modell“ mit Gruppen-Trennlinien |
| Brief (`brief`, LetterPro) | Speichern · Rückgängig · Wiederholen · Exportieren · Als PDF · Senden | `MainWindow.W1Office.cs:422` (DocActions) | ja |
| Finanzen (`finanzen`) | Rückgängig · Wiederholen | `MainWindow.GeldProgramm.cs:93` | ja |
| 3D-Modelle (`3d`) | Kopfzeile Speichern · Rückgängig · Wiederholen · Als Datei speichern (Einfach) bzw. · Exportieren · Maße · Datei öffnen · Als OBJ/STL/GLB/glTF/FBX/Blender (Profi) | `MainWindow.W4Studio3D.cs:82`, `:269` | ja |
| Code-Editor (`code`) | `ce-toolbar` Ordner öffnen · Name + Datei · Alle speichern · Ausführen · Bauen · Testen · Paket bauen · Suchen · Git · Automatisch speichern | `MainWindow.CodeEditor.cs:526` | ja, neues Menü „Ausführen“ |
| Editor (Helfer, `editor`) | Neu · Pfadfeld + Datei wählen · Öffnen · Speichern · Rückgängig · Wiederholen · Speichern unter · Zeichensatz · BOM · Zeilenende · Zeilenumbruch · Schrift kleiner/größer | `MainWindow.Helfer.cs:158` | ja |
| PDF (`pdf`) | PDF öffnen · Neu | `MainWindow.Pdf.cs:169` | ja |
| Mail (`posteingang`/`post`) | Neue E-Mail · Abrufen · Konto · Regeln (nur mit Konto) | `MainWindow.MailProgramView.cs:115` | ja, „Neue E-Mail“ bleibt (siehe Grenzentscheidungen) |
| Angeschlossene Programme (post, kreativ-medien, sendung, musik-studio, pdf, editor) | Rückgängig/Wiederholen der ProgramLinks (`<Präfix>-undo/-redo`) | `MainWindow.LinkSlots.cs:189` | ja |
| Startseite, Taskleiste | keine Knopfreihe unter einer Menüleiste | – | nein, nur genannt |

## Umbau

- **Neu `src/Trendo.App/MainWindow.PageBand.cs`:** Liste der Knopfleisten-Teile je Seite (`PageBandNames`) mit Zielmenü. `PageBandOff(key)` ist wahr, wenn die Knopfleiste aus ist, die Seite nicht über die Hülle läuft und der Stil nicht Mac/GNOME ist. `PageBandApply` blendet die Teile aus und spiegelt jeden ihrer Befehle ins Menü, ohne vorhandene Einträge zu verdoppeln (Vergleich über Id und Beschriftung):
  - Knopf → Klick; Knopf mit Klappmenü → Untermenü; Schalter (CheckBox/ToggleButton) → Eintrag mit Häkchen; Auswahlliste → Untermenü mit Häkchen.
  - Eingabefeld → „Name …“ öffnet Feld und Knopf daneben in einem Klappfeld unter der Menüleiste (Code: „Name + Datei“).
  - Pfadfeld → „Datei wählen …“ bzw. „Ordner wählen …“: dieselbe Auswahl wie ein Klick ins Feld (`PickInto`, Kinder bekommen Trendos eigene Auswahl), danach liest der Folgeknopf („Öffnen“) die Datei ein.
  - Office-Bänder: Auch die nicht geöffneten Reiter werden im Hintergrund gebaut und als eigene Menüs eingehängt; Gruppen sind durch Trennlinien getrennt.
- **„Speichern“ bleibt sichtbar** (Klasse `knopfleiste-bleibt`), wie in der Hülle. Ebenso „Neue E-Mail“ und die KI-Eingabe von 3D in „Einfach“, die in derselben Kopfzeile steckt. Bleibende Teile wandern in eine eigene Zeile `<Name>-bleibt` an derselben Stelle.
- **Text:** Ohne Knopfleiste zeigt die Seite immer die Formatleiste (Schrift, Größe, Fett …) – das ist Werkzeug an der Arbeitsfläche wie in Word.
- `MainWindow.MenuBar.cs`: `WithExternalMenu` ruft `PageBandApply`; „Ansicht ▸ Knopfleiste anzeigen“ (`view-band`) auch auf eigenen Seiten. `MainWindow.ProgramShell.cs`: Umschalten baut auch diese Seiten neu.
- Namen für die Teile: `tabelle-ribbon`, `praesentation-ribbon`, `cad-ribbon`, `letter-actions`, `ed-bar`, `pdf-head`; Band-Gruppen tragen die Klasse `ribbon-group` und ihren Titel.
- `tools/Trendo.Render`: Modus `TRENDO_T0822B_BILDER` (Seiten über `TRENDO_T0822B_SEITEN`, Band über `TRENDO_T0822B_BAND`).

## Grenzentscheidungen

- **Bleiben als Werkzeug/Navigation:** Formatleiste im Text, Formelzeile in der Tabelle, Folienleiste unten in der Präsentation, Einfügen-Leiste und Anfasser am 3D-Viewport, Suchleiste im Editor, Antworten-Reihe am Lesebereich der Mail (wie Thunderbird), Bereichs-Reiter (Finanzen, Mail, Helfer, Code-Ausgabe), Schritt-Leisten (Brief 1–5, 3D-Arbeitsschritte).
- **Seitenkopf** mit „Freie KI · Team · Mehr · ?“ bleibt; er ist Kopf der Seite, keine Befehlsreihe des Programms.
- **„Speichern“, „Neue E-Mail“** bleiben sichtbar – der Hauptschritt der Seite, wie der goldene Knopf in der Hülle.
- **Mac und GNOME** zeigen auf eigenen Seiten keine Menüleiste. Dort bleibt die Knopfleiste, sonst wären die Befehle nicht erreichbar (im Test am Brief geprüft).
- **Startseite und Taskleiste:** keine Doppelung aus Menüleiste und Knopfreihe gefunden, daher unverändert.

## Tests

### Neu: `T0822bMenueleiste_Ui` (2 Tests), vorher rot

1. `Band_off_and_commands_in_menu_for_all_pages`: 11 Seiten (Text, Tabelle, Präsentation, CAD, Brief, Finanzen, 3D, Code, Editor, PDF, Posteingang) in Einfach und Profi: Knopfleiste unsichtbar (nur Bleibendes sichtbar), jeder sichtbare Befehl steht im Menü, jeder Reiter ist ein Menü, „Ansicht ▸ Knopfleiste anzeigen“ vorhanden, kein Menüeintrag ohne Wirkung. Dazu die angeschlossenen Programme: ihr Rückgängig/Wiederholen ist unsichtbar und im Menü.
2. `Menu_entries_work_toggle_and_os_styles`: Tabelle „Einfügen ▸ Zeile“ aus dem nicht geöffneten Reiter verschiebt A1, „Rückgängig“ nimmt es zurück; Editor-Zeilenumbruch mit Häkchen; Editor „Datei ▸ Datei wählen …“ öffnet eine Datei mit Umlauten im Pfad in Einfach und Profi; Code „Name …“ im Klappfeld mit „＋ Datei“; Brief „Exportieren …“ läuft aus dem Menü; der Umschalter holt die Leiste zurück; Mac/GNOME behalten die Leiste.

Rot-Nachweis gegen `2839592c1` (eigener Arbeitsbaum, nur die Testdatei hinzugefügt): `reports/T-0822/logs/b/t0822b-basis-rot.log` – 2 von 2 rot, u. a. „text-rib-einfuegen fehlt in der Menüleiste“, „letter-export der Knopfleiste ist sichtbar“, „ce-build fehlt in der Menüleiste“.

### Angepasste Tests

Keine. Die bestehenden Tests laufen über `Ui.Open` mit eingeschalteter Knopfleiste (T-0822) und klicken weiter echte Knöpfe; Klick-Helfer mussten nicht geändert werden.

### Testläufe (Release, gezielt, kein Volltest)

| Lauf | Ergebnis | Rohlog |
|---|---|---|
| Release-Bau `dotnet build Trendo.sln -c Release` | **0 Fehler** | `logs/b/build-release.txt` |
| Gezielt, 86 Klassen: alle Letter*, Mail*, Text*, Tabelle*, Präsentation/Deck, CAD, Code, Editor/Helfer, PDF*, Geld/Haushaltsbuch, 3D (Studio3D*, Claude3D, F3d, Druck3d, Assimp, Kreatur), OsStyles, DeadButtonTests, ProgramHeadDesign, ProgramShell, T0708/T0711/T0714–T0717, T0710, T0816*, T0822, T0822b, SimpleMode, DesignPaket3/4 u. a. | **467 von 468 grün**, 1 mit Grund übersprungen (Echt-Lauf mit Ollama) | `logs/b/t0822b-gezielt-1.log`, Liste je Test `logs/b/t0822b-gezielt-1-ergebnisse.tsv` |
| Nachlauf nach den letzten Änderungen (Pfadfeld, 3D-Eingabe): T0822b, T0822, SimpleMode, Studio3DPro/Viewport/Engines, Claude3D, T0708, N5N20_HelferUi, DeadButtonTests, OsStyles, T0710 | **149 von 149 grün** | `logs/b/t0822b-gezielt-2-nachlauf.log` |
| T0822b allein, Endstand | **2 von 2 grün** | `logs/b/t0822b-sechster-lauf.log` |
| Kern: T0777StilleTests, NoFixedUser | **5 von 5 grün** | `logs/b/core-stille-nofixeduser.log` |

Die Zwischenläufe (erster bis fünfter) liegen daneben; sie zeigen die Fehler, die zum Umbau führten (z. B. Editor-Pfadfeld blieb sichtbar, „Datei wählen“ fehlte im Menü).

## Bilder

`reports/T-0822/bilder/b/`: 36 PNG, `messung.tsv`, `SHA256SUMS`. Neun Programme (Brief, Mail-Posteingang, Text, Tabelle, Präsentation, CAD, Editor, Code, 3D), je Einfach und Profi, je vorher (Knopfleiste an) und nachher (Standard, aus). Trendo-Stil, 1600×1000. Jedes Bild habe ich angesehen.

| Programm | Band-Knöpfe Einfach / Profi (vorher → nachher) | Menüeinträge vorher → nachher |
|---|---|---|
| Brief | 5 → 0 / 5 → 0 | 23 → 23 |
| Mail | 3 → 0 / 3 → 0 | 14 → 17 |
| Text | 9 → 0 / 27 → 0 | 39 → 255 (Einfach) / 158 (Profi) |
| Tabelle | 30 → 0 / 30 → 0 | 19 → 96 |
| Präsentation | 25 → 0 / 25 → 0 | 21 → 81 |
| CAD | 23 → 0 / 23 → 0 | 22 → 57 |
| Editor | 9 → 0 / 10 → 0 | 16 → 32 |
| Code | 12 → 0 / 12 → 0 | 16 → 25 |
| 3D | 5 → 0 / 10 → 0 | 21 → 26 |

Beim Ansehen gefunden und behoben: In 3D „Einfach“ verschwand die KI-Eingabe mit der Kopfzeile, weil sie in derselben Zeile steckt. Sie bleibt jetzt sichtbar und füllt wie vorher die Breite neben „Speichern“.

## Ehrliche Reste (T-0822b)

- **Mac und GNOME** behalten auf eigenen Seiten die Knopfleiste (keine Menüleiste dort).
- **Startseite und Taskleiste** unverändert, weil keine Doppelung.
- **Seiten außerhalb der Liste** (z. B. Studios ohne Menüleiste in der Titelleiste) sind nicht umgebaut; sie haben keine Menüleiste, unter der eine zweite Reihe stünde.
- **CAD:** „Speichern“ bleibt als großer Band-Knopf (grau, hoch) stehen und passt optisch nicht ganz zu den übrigen „Speichern“-Knöpfen.
- **Tabelle/Präsentation:** Das Menü heißt wie der Reiter „Start“; unter Windows-Programmen mit klassischer Menüleiste wäre das eher „Format“. Ich habe die Reiternamen beibehalten, damit nichts umbenannt wird.
- **„Vorher“-Bilder** entstanden mit dem neuen Code und eingeschalteter Knopfleiste (wie in T-0822).
- Kein Volltest (laut Auftrag), kein Gerätetest mit Screenreader; die Menüeinträge tragen die Beschriftungen der Knöpfe.
