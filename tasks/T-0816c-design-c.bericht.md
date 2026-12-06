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
- `V10 Übersicht: höchstens 40 Knöpfe` ist **schon auf 8147809ac rot** (Mode-Studio mit Dokument: 41 Knöpfe) – nicht durch diese Etappe verursacht, nicht verändert (Beleg `logs/V10-basis-8147809ac.log`).
- Dateien in „Einfach“: Die Bearbeiten-Symbole bekommen dort wie überall ihr Wort angehängt; die Zeile wird dadurch dicht (Bild 06/07/14). In „Normal“/„Profi“ stehen nur Symbole wie in Windows 11.
- GNOME-Uhr: Die Aktualisierungsliste der Uhr wächst bei jedem Neuaufbau der Leiste (älteres Muster, auch `OsClock`/`OsBadge`). Der neue Punkt fragt nur noch, solange er angezeigt wird; ein Aufräumen der Liste wäre ein eigener kleiner Umbau.
- Die Fläche „Desktop anzeigen“ ist wie im Original 12 px breit (mit 8 px Abstand erfüllt sie die Abstandsausnahme von WCAG 2.5.8); breiter verdrängt sie bei 130 % laufende Fenster aus der Taskleiste.

## Vorschlag für die Neuerungen
**Ruhige Symbole, Einstellungen auf einer Seite** – Leiste und Startbildschirm zeigen jetzt einfarbige Linien-Symbole auf ruhigen Kacheln; wer die farbigen Foto-Symbole lieber mag, stellt unter Einstellungen ▸ Aussehen „Symbole: Foto“ ein. Die Einstellungen stehen auf einer Seite mit Sprungmarken, die Suche springt direkt zur passenden Stelle, die gewählte Karte trägt einen goldenen Rand. Dateien hat eine Befehlsleiste wie Windows 11. Im Windows-Stil gibt es Aufgabenansicht und „Desktop anzeigen“ ganz rechts, GNOME zeigt das Datum in der Uhr.
**Ehrlich:** In einigen Fachprogrammen (Text-Profi, Musik-Player, Code-Editor) stehen noch farbige Zeichen; die Aufgabenansicht ist vorerst eine Fensterliste ohne Vorschaubilder.
