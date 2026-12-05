# Bericht T-0816b: Design-Etappe B (D5, D8, D6, D7)

Zweig `claude/T-0816-design-b`, Basis main `aee6d038c`. Reihenfolge D5 → D8 → D6 → D7. Kein Volltest, nur gezielte Läufe (siehe unten).

## Was umgesetzt wurde

### D5 Schriftstufen
- Neu `src/Trendo.App/Gestaltung.cs`, Klasse `Schrift`: Hilfe 12, Text 13, Zwischentitel 15, Abschnitt 18, Seitentitel 24, Startseite 32, dazu `Leiste` 11 (nur Wörter unter Leisten-/Dock-Symbolen, Zähler-Plaketten, Titelleisten-Zeichen). `Schrift.Stufe(x)` rundet freie Größen auf die nächste Stufe.
- Dieselben Werte stehen als Ressourcen in `App.axaml` (`Schrift.*`); `ControlContentThemeFontSize` = 13.
- Hülle umgestellt: Kopfleiste, Seitenleiste, Dock/Leiste, Fensterrahmen, Startmenü, Windows/Mac/GNOME-Stile, Einstellungen, Not-Stopp, KI-Zeile (141 Literale per Skript, Leistenwörter gezielt auf `Schrift.Leiste`).
- Gemeinsame Seitenhelfer `H(...)` und `P(...)` runden auf die Stufen – damit folgen alle Studios, die diese Helfer nutzen, automatisch (Seitentitel 22 → 24, Hilfetexte 11 → 12).
- `WholeWords` verkleinert ein zu langes Wort nur noch auf 11, und nur wenn es selbst damit nicht passt, auf 10 (einzige Ausnahme, „Präsentationen“ in der 84-px-Kachel der Seitenleiste) – früher bis 8,5.

**Messung (Quelltext, `reports/T-0816b/logs/schriftgroessen-*.json`):**

| | vorher | nachher |
|---|---|---|
| Hülle: verschiedene Schriftgrößen | 19 (8,5 … 44) | **6** (11, 12, 13, 15, 18, 32) |
| Hülle: Vorkommen < 12 | 66 | **10** (alle 11 = Leistenstufe) |
| Hülle: Vorkommen < 11 | 23 | **0** |
| gesamte App: verschiedene Literal-Größen | 38 | 39 (Studios noch mit eigenen Literalen, s. Reste) |
| gesamte App: Vorkommen < 12 | 898 | 842 |
| gesamte App: Vorkommen < 11 | 179 | 156 |

Laufzeit-Prüfung (Test D5): sichtbare Texte auf Startseite, im Startmenü und in den Einstellungen – vorher **237** Texte außerhalb der Skala, nachher **0**.

### D8 4/8-Raster
- Klasse `Raster`: Knopfhöhen 28/32/40, Ecken 6/10/14, Abstände 4/8/12/16/24 (auch als Ressourcen in `App.axaml`; Knopf-/Feld-Ecken der Stile jetzt 6).
- `Raster.ZeilenAngleichen` (eingehängt in `AfterShow`): in jeder waagrechten Zeile mit Textknöpfen bekommen alle Knöpfe – und Auswahllisten/einzeilige Felder daneben – dieselbe Skalenhöhe (Stufe des höchsten Elements, bei „Kompakt“ 28), senkrecht mittig. Wortlaut, Breite und Funktion bleiben.
- Belege: Medien (vorher Zeilen mit 18 und 22 px), Downloads („Herunterladen“ 28 neben „3 gleichzeitig“ 32 → beide 32).

### D6 Fensterkopf schlank
- Titel nur in der Titelleiste: `page-title` wird ausgeblendet, wenn er dem Fenstertitel entspricht (bleibt im Baum für Bildschirmleser und bestehende Tests); in den Einstellungen entfällt die doppelte Überschrift der Seitenleiste.
- Studio-Kopf ohne Karte: kein Rahmen, kein Verlauf, Symbol 32 statt 46, Satz in einer Zeile; „Freie KI“ einzeilig im Kopf.
- KI-Zeile einzeilig, 36 px (Feld und Knöpfe 32): Linien-Symbol statt Emoji, Vorschläge als Klappliste unter dem Feld (öffnet bei Fokus, Pfeil runter wählt, Esc schließt), leere Ablagen nehmen keinen Platz mehr.
- Einklappbar je Studio („Einklappen“ links in der Zeile), Zustand in `UserSettings.KiZeileEingeklappt` gespeichert. Eingeklappt zeigt die Titelleiste den Knopf „KI-Zeile“ (`win-ki-<id>`), der sie vollständig zurückholt. Mac/GNOME: die Zeile bleibt Titelleiste, eingeklappt nur Titel, Fensterknöpfe und Ausklappen.
- Seitenrand 18 → 12.

**Gewonnene Höhe je Fenster:**
- Render 1536 × 864, Medien (Fall 22): Reiter vorher 218 px unter der Titelleiste, nachher 143 px → **+75 px**; mit eingeklappter KI-Zeile (Fall 33) rund 100 px → **rund +115 px**.
- Testfenster (Stufe Erweitert, mit Erst-Hinweis): 288 → 206 px → **+82 px**.
- Einstellungen (Fall 24): Inhalt beginnt etwa 20 px höher (doppelte Überschrift weg, KI-Zeile schmaler); die Zeile mit „Mehr“/„?“ bleibt.

### D7 Startmenü ruhiger
- Breite 760 (bei kleinen Bildschirmen Hostbreite − 32), steht über der Leiste, Ecke 14.
- Oben Suchleiste, darunter „Angeheftet“ als Raster (Kacheln 96 breit, Symbole auf einer Linie, Namen ungekürzt), „Zuletzt verwendet“, „Apps“, dann „Alle“ mit Bereichsauswahl und A–Z-Liste.
- „Anheften“/„Lösen“ und „Auf den Desktop“ erscheinen nur beim Überfahren (bleiben anklickbar, kein zusätzlicher Tabstopp) und stehen im Kontextmenü jedes Eintrags; Umschalt+F10 und die Menütaste öffnen es am fokussierten Eintrag.
- Fußzeile: „Mein Profil“ (einheitlich, ohne Personennamen, auch im Windows-Stil), Einstellungen, Desktop, Hilfe, Neu starten, Beenden – Symbolknöpfe mit Hinweis und Namen für Bildschirmleser.
- Die alte Kategorien-Spalte ist in die Auswahl „Alle ▾“ gewandert; keine Funktion entfernt.

### Nebenbefunde (gefixt, weil sie in die Bilder gelangten)
- Render-Werkzeug blendet Pfade unter dem Benutzerordner im Bild aus („[Pfad ausgeblendet]“).
- Downloads-Seite listete im abgeschotteten Testmodus den echten Download-Ordner der Person (Dateinamen im Bild). Jetzt im Testmodus nur der eigene Arbeitsordner (`W1Web.cs`).
- Not-Stopp-Schrift 12,5 → 13.

## Tests

Neue Klasse `tests/Trendo.App.Tests/T0816bDesignUiTests.cs` (`T0816bDesign_Ui`, 9 Tests: D5 1, D8 1, D6 4, D7 3).

| Lauf | Ergebnis |
|---|---|
| `T0816bDesign_Ui` auf aee6d038c (nur Testdatei ergänzt) | **9 von 9 rot** – `logs/T0816bDesign_Ui-basis-aee6d038c-rot.log` |
| gezielte App-Klassen (38 Klassen, inkl. `T0816bDesign_Ui`, D9 `T0816Leiste_Ui.Texte_echte_Schrift`, StartMenu, OsStyles, DockLook, DeadButton, DesignPaket1, StudioHeading, ProgramHeadDesign, ProgramFrame, Sys12, Fenster_*, T0710_MenuBar, Assist, QA004/017/019, W0/W1) | **281 gesamt, 280 grün, 0 rot, 1 übersprungen** (Echtlauf Ollama, braucht `TRENDO_ASSIST_ECHT`) – `logs/app-gezielt-gruen.log` |
| Kern: T0777, NoFixedUser, RechteKern | **281 / 281 grün** – `logs/kern-gezielt-gruen.log` |

Zwischendurch rot und behoben: D9 („Präsentationen“ mitten im Wort getrennt, weil die Mindestgröße jetzt 11 ist) und B1 („Videos & Fotos bearbeiten“ in der Startmenü-Kachel auf zwei Zeilen gekappt) – siehe Ausnahme 10 px und ungekappte Kachelnamen.

Bestehende Tests wurden nicht geändert.

## Bilder (`reports/T-0816b/`, Prüfsummen in `SHA256SUMS.txt`)
`vorher/` und `nachher/`: 20 Desktop 1920, 21 Startmenü, 22 Medien, 24 Einstellungen, 27 Downloads, 30 Windows-Startmenü, 31 Mac-Fenster, 32 GNOME; nur nachher: 33 Medien mit eingeklappter KI-Zeile, 34 Startmenü 1366 × 768, 35 Medien im Mac-Stil. Die Vorher-Bilder stammen aus aee6d038c mit denselben zwei Render-Schutzmaßnahmen (Pfad ausblenden, kein echter Download-Ordner). Alle Bilder selbst angesehen: keine Benutzer- oder PC-Namen.

## Abnahme
1. D5 Schriftstufen – **TEILWEISE**: Hülle, Einstellungen, Startmenü und Helfer vollständig (gemessen 0 Abweichungen); Studios mit eigenen Literalen (z. B. 11 px in Fachseiten) noch nicht umgestellt.
2. D8 Raster – **VOLLWERTIG** für Knopfzeilen (Laufzeit-Angleicher, getestet auf Medien/Downloads/Einstellungen); Abstände in Studios nutzen noch eigene Werte.
3. D6 Fensterkopf – **VOLLWERTIG** (Titel einmal, 36 px, einklappbar gemerkt, +75 … rund +115 px).
4. D7 Startmenü – **VOLLWERTIG**.
5. Tests vorher rot / nachher grün, D9 grün – **VOLLWERTIG**.
6. Bilder vorher/nachher ohne Personendaten – **VOLLWERTIG**.

## Offene Reste (ehrlich)
- Studios: 842 Schrift-Literale < 12 in Fachseiten (meist 11, 10,5) sind nicht umgestellt; ein Laufzeit-Runden für alle Seiten habe ich bewusst nicht eingebaut, weil Dokument-Vorschauen (Brief, Office) Größen absichtlich setzen. Vorschlag: Studios paketweise mit dem Skript umstellen.
- Ausnahme 10 px für ein einzelnes überlanges Wort in der Seitenleisten-Kachel.
- Gewählter Unterreiter (z. B. „Medien bearbeiten“) und gewählte Einstellungs-Einträge zeigen im Render dunkle Schrift auf halbtransparentem Gold mit schwachem Kontrast – schon vor dieser Etappe so (D2-Netz), nicht Teil von D5–D8.
- Startmenü: Abstand zwischen „Angeheftet“ und den Kacheln ist noch etwas groß.
- Seiten ohne Studio-Karte (Einstellungen, Downloads) behalten eine eigene Zeile für „Mehr“/„?“.

## Vorschlag für die Neuerungen
**Ruhigere Fenster, mehr Platz** – Schrift in sechs festen Größen, Knöpfe einer Zeile gleich hoch, der Name eines Programms steht nur noch in der Titelleiste. Die KI-Zeile ist einzeilig und lässt sich je Studio einklappen; Trendo merkt sich das, der Knopf „KI-Zeile“ oben holt sie zurück. Das Startmenü ist schmaler und aufgeräumt wie bei Windows 11: Angeheftet oben, „Anheften“ und „Auf den Desktop“ beim Überfahren oder mit Umschalt+F10.
**Ehrlich:** In vielen Fachprogrammen stehen noch eigene, teils kleinere Schriftgrößen – die stellen wir in den nächsten Paketen um.
