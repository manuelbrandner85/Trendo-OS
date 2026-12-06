# Bericht T-0816c: Design-Etappe C (D3, D10, D11, D12)

Zweig `claude/T-0816-design-c`, Basis main `8147809ac` (0.9.136). Reihenfolge D3 → D10 → D11 → D12. Kein Volltest, nur gezielte Läufe (siehe unten).

## Was umgesetzt wurde

### D3 Eine Symbolsprache – „Schlicht“ als Standard, „Foto“ wählbar
- Neue Einstellung `UserSettings.Symbole` (`"schlicht"` Standard, `"foto"`). Alte `settings.json` ohne den Eintrag laden als „Schlicht“.
- Umschalter **Einstellungen ▸ Aussehen ▸ Symbole: Schlicht | Foto** (`symbols-schlicht`, `symbols-foto`, Name „Symbole: …“). Die Wahl wird gespeichert, im Protokoll vermerkt (`look.symbols`) und wirkt sofort ohne Neustart: Leiste und Desktop tauschen nur den Inhalt ihrer Kacheln (`SetSymbolStyle`).
- Leiste und Desktop-Kacheln „Schlicht“: einfarbiges Linien-Symbol auf Graphit-Kachel, Gold nur für „aktiv/läuft“ (Strich unter dem Symbol, wie bisher). Die Foto-Kacheln (Glas, `Assets/dock/*.png`) sind vollständig erhalten und mit „Foto“ wieder da.
- Projektkacheln, Seitenleisten-Karte der Studios und die Chips der Startseite einfarbig (neutrale Fläche, ruhige Tinte statt Akzentfläche).
- Bedientexte mit Emoji: `GlyphIcons.Map` um rund 70 Zeichen erweitert (📄 📕 🔒 🖼 ♪ 🎵 📎 ✨ 🎨 📋 📅 💬 ⏱ 🖥 ⚡ 📊 🔁 🎮 🎬 🌐 🖨 🔧 🛡 👤 🔎 🎙 🤖 🗂 ➕ 🔗 🔌 ➡ 💧 🏷 ♿ 📍 🧪 🧩 …), neue Helfer `GlyphIcons.Symbol(...)` für Stellen, die ein Zeichen nicht als Knopfinhalt, sondern als Element bauen (Tabelle, PDF-Start, TV, Abläufe, Programmrahmen, Einrichtung, Chat, Assistent, Videoschnitt). Dateivorschau (`FilePreview`) und Einstellungsgruppen zeigen MDI-Linien-Symbole.

**Messung Emoji (Quelltext, nur Zeichenketten in Code, Kommentarzeilen nicht mitgezählt):**

| Kennzahl | vorher (8147809ac) | nachher |
|---|---|---|
| A alle Emoji in Zeichenketten | 387 | 433 (enthält die erweiterte Umwandlungstabelle) |
| B ohne ⚠ (Statuszeichen) und ohne `GlyphIcons.cs` | 207 | 191 |
| C davon als Linien-Symbol dargestellt | 61 | **156** |
| D bleibt als Emoji sichtbar | 146 in 53 Dateien | **35 in 11 Dateien** |
| D in der Hülle (Leiste, Startmenü, Einstellungen, Dateien, Stile, Programmrahmen, Chat …) | 19 | **0** |

Die Analyse `design-0816/bericht.md` nannte 565 bzw. 679 Emoji – dort waren Kommentare, ⚠ (322×) und Testdateien mitgezählt. Das Messskript dieser Etappe zählt nur, was eine Person sehen kann.

**Symbolfarben und Kontraste (Schlicht):** Tinte dunkel `#D9DADD` auf Graphit `#2A2B2F` = **10,0 : 1**, hell `#3A3B40` auf `#E6E7EA` = **9,0 : 1** (Ziel für Bedienelemente ≥ 3 : 1, Test D3 misst es zur Laufzeit). Graphit-Pinsel als `ImmutableSolidColorBrush`.

**Ausnahmeliste – bleibt bewusst Emoji (D = 35):** Einrichtung: Avatare 🙂🦊🐼 … (Wahl der Person, 11); Medien: Kategorien der Bildersuche 🌧🏔🌊🌳🏙🐾🌸 (7); Code-Editor: Sprachkennzeichen 🟣🐍🟨 und Dateibaum ▸📁/▾📂 (5); Musik-Player: Wiederholen 🔂, Lautstärke 🔊 und Status (4); Fernsteuerung/Geräte (W7): 🟢⚪ als Zustand (2); je 1 in Adressbuch („heute! 🎂“), Aufgaben (leerer Zustand ✅), Stammbaum (⛔ Fehler), Spiele-Design (👍), Text-Profi (🔊/🎙-Reste in der KI-Leiste), TV (🍿). Unverändert und nicht gezählt: ⚠ als Warnzeichen, Chat- und Nachrichteninhalte, Sonderzeichen-Menü, Originalzeichen von Web-Apps, Studio-Bildkarten.

### D10 Dateien wie ein Profi-Explorer
- Befehlsleiste in Gruppen mit Trennern (`fb-cmd-sep`): **Neu** | Ausschneiden, Kopieren, Einfügen, Umbenennen, Löschen | Rückgängig, Wiederholen | Sortieren, **Ansicht** | Ausgeblendete, Systemdateien.
- Bearbeiten-Befehle als Symbolknöpfe (MDI) mit Hinweis und Namen für Bildschirmleser; gesperrt mit Deckkraft 0,4. „Neu“ (Plus) und „Ansicht“ tragen ihr Wort.
- Laufwerke heißen wie in Windows „Lokaler Datenträger (C:)“ (`DriveTitle`), ohne Pfad und ohne Abschneiden (Umbruch in Kachel und Seitenleiste).

### D11 Einstellungen auf einer Seite
- Alle Abschnitte (Aussehen, Farbe, Hintergrund, Bedienung, Startbildschirm, Weiteres) stehen untereinander auf einer scrollbaren Seite; oben Sprungmarken (`settings-nav-<id>`, gleiche Namen wie früher) bringen den Abschnitt an den oberen Rand. Nach einem Klick, der die Seite neu aufbaut, bleibt man an derselben Stelle; der Symbole-Umschalter merkt sich die genaue Bildlaufstelle.
- Die linke Spalte der Einstellungen bleibt.
- Gewählte Karte (Thema, Bedienstil, Symbole, Größe, Dichte, Leistung): **goldener Rand 2 px statt Goldfläche**, Schrift in normaler Textfarbe, Bildschirmleser hört „… (gewählt)“. Im hellen Modus wird der Rand so weit abgedunkelt, dass er auf Weiß ≥ 3 : 1 erreicht (`PickedRim`: Gold `#B8901C` hatte auf `#F9F9F9` nur **2,83 : 1** → `#A58119` **3,47 : 1**, auf Weiß 3,65 : 1). Gefunden hat das der erweiterte Test S9 (siehe unten).
- Suche: Begriffe wie „Dichte“, „Symbole“, „Akzentfarbe“ finden die Einstellungsseite und springen zum Abschnitt (Wortanfang, ab 3 Zeichen).
- Die beiden langen Reihenfolge-Listen (Studio-Kacheln, Dock) liegen hinter einem ruhigen Aufklapp-Knopf „Reihenfolge von Kacheln und Dock ändern“ (`settings-order`, Bildschirmleser hört „aufgeklappt/zugeklappt“); nach einer Änderung bleibt er offen.
- Bedienstufe „Einfach“: hintere Abschnitte stehen wie bisher hinter „Mehr anzeigen“, bleiben aber im Baum; Sprungmarke und Suche öffnen „Mehr anzeigen“ selbst und springen hin.

### D12 Bedienstile näher am Original
- **Windows:** Start-Logo 24 px, Knopf **Aufgabenansicht** (Liste aller Fenster zum Wechseln, auch minimierte), **Chevron** im Infobereich (Online-Dienste und Geräte dahinter), ganz rechts die schmale Fläche **„Desktop anzeigen“** mit echter Funktion (erster Klick minimiert alle Fenster, zweiter holt genau diese zurück, aktives zuletzt; auch Win+D). Holt man zwischendurch ein Fenster einzeln zurück, vergisst der nächste Klick die übrigen nicht.
- **GNOME:** Uhr mit Datum („Sa. 6. Dez. 14:30“) und Punkt bei offenen Mitteilungen/Freigaben; Mitteilungen im Uhr-Menü, Einstellungen im Systemmenü – keine Glocke, kein Zahnrad in der Leiste.
- **Mac:** „Zurück“ als schlichtes Chevron-Symbol (gesperrt blass) – in der KI-Zeile und in Fenstern mit eigener Titelleiste (auch GNOME); in allen Stilen ohne grauen Kasten, wenn es keine vorige Seite gibt. Freigaben im Logo-Menü statt Glocke.
- **Not-Stopp** bleibt in allen Stilen das einzige Zusatzsymbol.

## Tests

Neue Klasse `tests/Trendo.App.Tests/T0816cDesignUiTests.cs` (`T0816cDesign_Ui`, 13 Tests: D3 4, D10 2, D11 3, D12 4).

| Lauf | Ergebnis |
|---|---|
| `T0816cDesign_Ui` auf 8147809ac (nur Testdatei ergänzt, Basis-Worktree) | **13 von 13 rot** – `reports/T-0816c/logs/rot-basis-8147809ac.log` |
| gezielte App-Klassen (60 Klassen: `T0816cDesign_Ui`, alle T-0816/T-0816b-Klassen, OsStyles, DockLook, StartMenu, Übersicht/Einfach, DeadButton, Design41, DesignPaket1/3/4, W0b, Dateien-, Tabelle-, PDF-, TV-, Abläufe-, Programmrahmen-, Fenster- und Zurück-Tests, SimpleMode, Hardware …) | **495 Tests: 492 grün, 1 rot, 2 übersprungen** – `reports/T-0816c/logs/app-gezielt-gruen.log` |
| davon rot | `UebersichtEinfach_Ui.Every_view_stays_clear` („Mode-Studio mit Dokument: 41 Knöpfe“) – **auf 8147809ac genauso rot**, nicht durch diese Etappe (`logs/V10-basis-8147809ac.log`) |
| davon übersprungen | 2 Echtläufe mit Ollama, die nur mit gesetzter Umgebungsvariable laufen (`ChatAttachT0734_Ui`, `T0779QuizKurse_Ui`) – im Test begründet, nicht still |
| Kern: T0777 (inkl. `T0777StilleTests`), NoFixedUser, RechteKern | **281 / 281 grün** – `reports/T-0816c/logs/kern-gezielt-gruen.log` |

Zwischendurch rot und behoben: `T0816bDesign_Ui.D6_Titel_nur_einmal` („Einstellungen“ stand in der Dock-Reihenfolge noch einmal im Inhalt → Reihenfolge-Listen aufklappbar), `W0b_Look` und `UebersichtEinfach_Ui.Simple_keeps_every_function` („Einfach“ entfernte hintere Abschnitte der jetzt einen Seite → werden nur noch ausgeblendet), `T0816Korrektur_Ui` S9 (Goldrand hell 2,83 : 1 → abgedunkelt) und S3 (eine breitere „Desktop anzeigen“-Fläche verdrängte bei 130 % die laufenden Fenster → wieder 12 px).

Review mit `ecc:csharp-reviewer` (nur lesend): übernommen wurden Stil/Thema bleiben bei „Aussehen“, Bildlaufstelle beim Symbole-Umschalter, Punkt der GNOME-Uhr fragt nur angezeigt, „Desktop anzeigen“ vergisst keine Fenster, Null-Schutz beim Bildlauf, Suche nur am Wortanfang, Dateiarten wieder unterscheidbar (Musik, Archiv, Präsentation, Film), schärfere Testmeldungen und Prüfungen (Chevron-Menü, Uhr um Mitternacht, eindeutiger Suchtreffer).

### Bewusst angepasste bestehende Tests (keine Schwächung)
- `Design41RolloutTests.Settings_sections`: prüfte das Ausblenden der übrigen Abschnitte – das ist durch die Nutzerentscheidung D11 (eine Seite) bewusst geändert. Der Test prüft jetzt, dass die Sprungmarken zu jedem Abschnitt führen und alle Abschnitte auf der Seite bleiben.
- `DockLookUiTests.Photo_tiles`: Standard ist jetzt „Schlicht“ (D3). Der Test prüft zusätzlich, dass der Standard kein Foto zeigt, schaltet dann auf „Symbole: Foto“ und prüft die Foto-Kacheln wie bisher.
- `T0816Korrektur_Ui.Hell_und_Kontrast` (S9) **gestärkt**: Weil D11 die Goldflächen der gewählten Karten entfernt, sank die Zahl der gemessenen Texte auf Gold unter die Mindestzahl. Statt die Mindestzahl zu senken, misst der Test jetzt zusätzlich jeden goldenen Rand (≥ 3 : 1) und jede Schrift in der gewählten Karte (≥ 4,5 : 1). Diese Messung fand den zu hellen Rand im hellen Windows-Stil (2,83 : 1), der jetzt behoben ist.

## Bilder (`reports/T-0816c/`, Prüfsummen in `SHA256SUMS.txt`)
`vorher/` (aus 8147809ac) und `nachher/`: 01 Leiste Trendo, 02 Windows, 03 Mac, 04 GNOME, 05 Startmenü, 06 Dateien (Windows), 07 Dieser PC, 08 Einstellungen oben, 09 Einstellungen nach Sprung „Bedienung“, 10 GNOME-Uhrmenü, 11 Mac-Fenster, 12 Windows-Uhr, 13 Alle Studios, 14 Dateien (Trendo); nur nachher: 15 Leiste mit „Symbole: Foto“, 16 Einstellungen hell. Alle Bilder selbst angesehen und dabei korrigiert: der dunkle Kasten des Reihenfolge-Bereichs (jetzt ruhiger Aufklapp-Knopf, Bild 09) und der graue Zurück-Kasten im Mac-Fenster mit eigener Titelleiste (jetzt Chevron, Bild 11). Keine Benutzer- oder PC-Namen, Pfade als „[Pfad ausgeblendet]“. Die Vorher-Bilder stammen aus 8147809ac mit derselben Render-Hilfe (`TRENDO_DESK`).

## Abnahme
1. D3 – **VOLLWERTIG** für Leiste, Desktop, Hülle (Emoji in der Hülle 0) und Umschalter; **TEILWEISE** für Fachprogramme: 35 Emoji bleiben laut Ausnahmeliste.
2. D10 – **VOLLWERTIG**.
3. D11 – **VOLLWERTIG**.
4. D12 – **VOLLWERTIG** mit einer Einschränkung: Die Aufgabenansicht ist eine Fensterliste im Ausklappfeld, keine Vollbild-Übersicht mit Vorschaubildern wie in Windows.
5. Tests vorher rot / nachher grün – siehe Tabelle.
6. Bilder ohne Personendaten – siehe oben.

## Offene Reste (ehrlich)
- Aufgabenansicht als Liste statt Vollbild-Übersicht mit Fenster-Vorschau.
- 35 Emoji in Fachprogrammen (Ausnahmeliste); Text-Profi und Musik-Player könnten mit eigenen Linien-Symbolen nachziehen.
- ~~`V10 Übersicht: höchstens 40 Knöpfe` schon auf 8147809ac rot~~ – **in T-0816c2 behoben (E2)**, siehe unten.
- Dateien in „Einfach“: Die Bearbeiten-Symbole bekommen dort wie überall ihr Wort angehängt (in T-0816c2 mit sauberem Abstand, K5). In „Normal“/„Profi“ stehen nur Symbole wie in Windows 11.
- ~~GNOME-Uhr: Aktualisierungsliste wächst beim Neuaufbau~~ – **in T-0816c2 behoben (K1)**.
- Die Fläche „Desktop anzeigen“ ist wie im Original 12 px breit (mit 8 px Abstand erfüllt sie die Abstandsausnahme von WCAG 2.5.8); breiter verdrängt sie bei 130 % laufende Fenster aus der Taskleiste.

## Korrekturrunde T-0816c2 (Basis ec46a05f7)

Neue Testklasse `tests/Trendo.App.Tests/T0816c2KorrekturUiTests.cs` (`T0816c2Korrektur_Ui`, 9 Tests) und zwei gestärkte bestehende Tests. Auf ec46a05f7 (nur Tests ergänzt, Quellcode des Stands) **9 von 9 rot**, dazu `T0816cDesign_Ui.D3_Huelle_ohne_Emoji` (K4) und V10 rot – Beleg `reports/T-0816c/logs/rot-basis-ec46a05f7-c2.log`.

| Befund | Stand | Umsetzung | Test (rot auf ec46a05f7) |
|---|---|---|---|
| M1 Symbole-Umschalter wirkt nur im Trendo-Stil | **behoben** | Windows, Mac und GNOME behalten ihre Farbsymbole. Hinweis: „… gilt für den Trendo-Stil – Windows, Mac und GNOME zeigen ihre gewohnten Symbole.“ In Fremdstilen sind beide Karten gesperrt (`IsEnabled=false`), blass mit Schloss statt Häkchen, Grund im Hinweis (auch gesperrt sichtbar) und im Namen für Bildschirmleser („…, gesperrt: gilt für den Trendo-Stil …“). Bild 17. | `M1_Symbole_nur_im_Trendo_Stil` |
| M2 gewählte Karte nur über Farbe (WCAG 1.4.1) | **behoben** | Häkchen (Linien-Symbol ✓) auf runder Fläche in der Randfarbe rechts in jeder gewählten Karte, Häkchenfarbe gemessen (`A11y.TextOn`). Hell und dunkel ≥ 3 : 1. Bilder 08, 09, 16, 17. | `M2_Gewaehlt_mit_Haekchen` |
| K1 GNOME-Uhrpunkt | **behoben** | Sofort bei Mitteilung (Toast), beim Öffnen und bei „Leeren“. Zustand „gelesen“: nach Öffnen des Uhrmenüs weg, bis eine neue Mitteilung oder eine neue Freigabe (nach Kennung, nicht Anzahl) kommt. Bei offenem Menü erscheint die Mitteilung sofort in der Liste (Windows: Benachrichtigungsfenster wird neu aufgebaut). `_osClockUpdates` ist jetzt ein Verzeichnis je Element – ein Neuaufbau der Leiste ersetzt statt anzuhängen. | `K1_Uhrpunkt_sofort_und_gelesen`, `K1_Uhr_Aktualisierungen_wachsen_nicht` (vorher 2 → 8 Einträge) |
| K2 Sprungmarken fest, Fokus | **behoben** | `Page(..., top:)` legt Seitenkopf und Sprungmarken fest über den Bildlaufbereich. Abschnittsüberschriften `settings-head-<id>` sind fokussierbar (nicht im normalen Tab-Weg), Name „Abschnitt …“, Überschriftsebene 2, sichtbarer Fokusrahmen. Nach einem Sprung – auch aus einer anderen Ansicht – liegt der Fokus dort. | `K2_Sprungmarken_fest_und_Fokus` |
| K3 „Weiteres“/„Mehr“ | **behoben** | Sprungmarke, Abschnitt und Sucheintrag heißen „Weiteres“ („Mehr“ ist schon „Mehr anzeigen“ der Stufe „Einfach“). | `K3_Weiteres_einheitlich` |
| K4 Emoji im Chat (🖼 📄 🔒) | **behoben** | `GlyphIcons.Symbol` für Bild, Dokument und Schloss; das Schloss steht als Symbol neben dem Hinweis statt im Text. | `T0816cDesign_Ui.D3_Huelle_ohne_Emoji` erweitert: hängt Bild und Text an und zählt danach erneut |
| K5 klebende Texte | **behoben** | Knöpfe mit angehängtem Wort bekommen seitlich ≥ 6 px Innenabstand (das Original wird gemerkt und beim Stufenwechsel zurückgegeben); „Neu“/„Ansicht“ mit Innenabstand. Fensterknöpfe in Windows, Mac und GNOME (Fensterrahmen, gemeinsame Kopfleiste, Dateien-Kopfleiste) wie im Original nur Symbol, mit Hinweis und Bildschirmleser-Name. **Kein Konflikt:** kein bestehender Test verlangt dort Wörter. Bilder 06, 07, 14. | `K5_Abstand_Wort_Symbol` (alle vier Stile, „Einfach“) |
| K6 Laufwerk einzeilig | **behoben** | Seitenleiste in Windows/Trendo so breit wie der längste Eintrag (220–320 px), Umbruch nur bei echtem Platzmangel. Bild 06/07: „Lokaler Datenträger (C:)“ in einer Zeile. | `K6_Laufwerk_einzeilig` (prüft „einzeilig oder Text breiter als der größte Platz“ – die Schrift im Testlauf ist deutlich breiter als Segoe UI) |
| K8 `Settings_sections` aussagekräftig | **behoben** | Der Test prüft für jede Sprungmarke, dass der Abschnitt im sichtbaren Bereich des Bildlaufs liegt. Auf ec46a05f7 grün, weil der Sprung dort schon richtig scrollte (er war nur nicht geprüft). | `Design41RolloutTests.Settings_sections` |
| E1 GNOME-Uhrmenü | **behoben** | Ohne Projekte keine Projektkarte im Uhr-/Mitteilungsmenü (Projekte bleiben über Aktivitäten und die Seite „Projekte“ erreichbar). Leerzustand „Keine Mitteilungen“. | `E1_Gnome_Mitteilungen_leer` |
| E2 V10 (41 Knöpfe) | **behoben, Test unverändert** | In „Einfach“ steht „Speichern“ direkt im Menüband (`prog-save`, immer direkt); der zweite Kopf-Knopf `prog-save-now` wird dort ausgeblendet (bleibt im Baum, Strg+S bleibt). Statustext dort „Nicht gespeichert“ ohne Strich. 41 → 40. | `UebersichtEinfach_Ui.Every_view_stays_clear` – auf ec46a05f7 rot, jetzt grün |

Gezielte Läufe nach der Korrektur (65 Klassen: die 60 bisherigen, `T0816c2Korrektur_Ui`, `Marker_Ui`, `SchnittEditor_Ui`, `Fenster_Behalten_Ui`, `Fenster_Erscheint_Ui`): **509 Tests, 507 grün, 0 rot, 2 übersprungen** (dieselben zwei Ollama-Echtläufe mit Begründung) – `reports/T-0816c/logs/app-gezielt-gruen-c2.log`. Im Protokoll stehen fünf Zeilen mit „Total: 0“: dort war der Klassenname falsch geschrieben (`MarkerUiTests` u. a. sind Dateinamen); die richtigen Klassen liefen danach und stehen am Ende. Kern T0777, NoFixedUser, RechteKern: **281 / 281 grün** – `logs/kern-gezielt-gruen-c2.log`.

Review mit `ecc:csharp-reviewer` (nur lesend): übernommen wurden Windows-Benachrichtigungsfenster bei neuer Mitteilung, Freigaben nach Kennung statt Anzahl, Fokus-Merker in allen Zweigen zurücksetzen bzw. für „Aussehen“ aus anderer Ansicht, Häkchen nur einmal, kein `!` auf dem Inhalt, Sucheintrag „Weiteres“, keine Leerlücke im Kopf, Padding aus dem Thema nicht festschreiben, klammernde Bedingung, Testprüfungen auf Hinweis, Schloss, Methode vorhanden, offene Liste und Sprung aus anderer Ansicht. Nicht übernommen: `_osClockUpdates.Clear()` beim Stilwechsel (der Stilwechsel baut das Fenster neu, die Liste gehört zum alten Fenster), Prüfung aller Programme auf `prog-save` (das Menüband baut `prog-save` immer in der Gruppe „Datei“, „Einfach“ nimmt es immer direkt auf – `SimpleMode.cs`).

Bilder: `nachher/01–16` neu gerendert, neu **17 Einstellungen im Windows-Stil mit gesperrtem Umschalter**. Selbst angesehen: 06, 07, 08, 09, 10, 14, 16, 17 – Fensterknöpfe nur Symbol, Abstände sauber, Laufwerk einzeilig, Häkchen in gewählten Karten, Sprungmarken fest, GNOME-Uhrmenü ohne „Erstes Projekt anlegen“. Keine Benutzer- oder PC-Namen.

## Vorschlag für die Neuerungen
**Ruhige Symbole, Einstellungen auf einer Seite** – Leiste und Startbildschirm zeigen jetzt einfarbige Linien-Symbole auf ruhigen Kacheln; wer die farbigen Foto-Symbole lieber mag, stellt unter Einstellungen ▸ Aussehen „Symbole: Foto“ ein. Die Einstellungen stehen auf einer Seite mit Sprungmarken, die Sprungmarken bleiben beim Blättern oben stehen, die Suche springt direkt zur passenden Stelle, die gewählte Karte trägt einen goldenen Rand und ein Häkchen. Die Wahl der Symbole gilt für den Trendo-Stil – Windows, Mac und GNOME behalten ihre gewohnten Symbole. Dateien hat eine Befehlsleiste wie Windows 11, Laufwerke stehen in einer Zeile, Fensterknöpfe zeigen wie im Original nur ihr Symbol. Im Windows-Stil gibt es Aufgabenansicht und „Desktop anzeigen“ ganz rechts, GNOME zeigt das Datum in der Uhr und einen Punkt für ungelesene Mitteilungen, der nach dem Öffnen verschwindet.
**Ehrlich:** In einigen Fachprogrammen (Text-Profi, Musik-Player, Code-Editor) stehen noch farbige Zeichen; die Aufgabenansicht ist vorerst eine Fensterliste ohne Vorschaubilder.
