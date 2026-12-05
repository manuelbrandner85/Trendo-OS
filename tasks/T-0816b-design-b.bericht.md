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
- Ausnahme 10 px für ein einzelnes überlanges Wort in Seitenleisten-Kachel und Leiste (seit der Korrekturrunde einheitlich, siehe N6/N7).
- ~~Gewählter Unterreiter … schwacher Kontrast~~ – in der Korrekturrunde behoben (H1).
- ~~Startmenü: Abstand zwischen „Angeheftet“ und den Kacheln~~ – behoben (N4, 25 → 17 px).
- ~~Seiten ohne Studio-Karte behalten eine eigene Zeile für „Mehr“/„?“~~ – behoben (N3).

## Korrekturrunde T-0816b2 (nach Gegenprüfung, 05.12.2026)

Grundlage: Stand 8b36b4720. Für jeden Befund, wo sinnvoll, ein Test, der auf 8b36b4720 rot war (`logs/T0816b2-basis-8b36b4720-rot.log`: **13 von 24 rot**; grün waren dort 8 der 9 bestehenden D5–D8-Tests sowie die reinen Absicherungstests N10 „Zustand je Studio“, N10 „Mac/GNOME einklappen“ und N2 „3D-Leisten“, siehe unten).

| Befund | Stand | Umsetzung | Test |
|---|---|---|---|
| H1 gewählter Reiter unlesbar | **behoben** | `CalmLook.QuietGoldInk`: halbtransparentes Gold wird über die deckende Fläche dahinter gemischt, die Schrift wird hell (#F2F2F2) oder dunkel (#1B1B1B) – je nachdem, was ≥ 4,5 : 1 erreicht. Ursache: Pinsel mit A = 255, aber `Opacity` 0,16 – das Gold-Netz rechnete die Deckkraft nicht mit; jetzt überall (IsGoldSurface, GoldButton, SurfaceBehind, AccentStates). Volle Goldflächen gemessen 5,4 : 1. | `H1_ruhiges_Gold_lesbar` (vorher 1,66 : 1) |
| H2 eingeklappte KI-Zeile versteckt Aufträge | **behoben** | Klappt von selbst auf (und merkt es), sobald Assistent/Live-Vorschau Inhalt bekommen, Detail/Hinweis erscheint oder der Auftrag Rückfrage, Plan oder Ja/Nein braucht; läuft nur etwas, zeigt „KI-Zeile“ einen Punkt und „Stand: …“ im Hinweis. Trendo-, Windows-, Mac- und GNOME-Stil. | `H2_eingeklappt_klappt_bei_Auftrag_auf`, `H2_Punkt_am_Knopf` |
| M1 Startmenü durchscheinend | **behoben** | Startmenü-Fläche #FF1F1F21 / #FFF7F7F8, GlassStrong hell/dunkel und Windows/Mac-Paletten mit Alpha FF. | `M1_Startmenue_deckend` (dunkel und hell) |
| M2 KI-Feld | **behoben** | Ruhezustand eine Zeile; beim Fokus wächst das Feld bis drei Zeilen, danach zurück; Platzhalter mit `WordEllipsis` (nie mitten im Wort – wirkte erst ab T-0816b3, siehe unten). | `M2_KI_Feld_waechst` |
| M3 Hover-Knöpfe | **behoben** | `IsHitTestVisible` an Deckkraft gekoppelt (Touch trifft keine unsichtbaren Knöpfe), sichtbar auch bei Tastaturfokus; nach Neuaufbau Fokus zurück auf `sm-az-<id>`/`sm-pin-<id>`. | `M3_Hover_Knoepfe`, `M3_Fokus_bleibt_nach_Anheften` |
| M4 Titel nur einmal | **behoben, `prog-name` bewusst belassen** | Briefe: Titel im Inhalt entfällt, wenn er in der Titelleiste steht; 3D war schon korrekt; Downloads-Seitenleiste ohne doppelte Überschrift. Test liest den Titel jetzt aus dem aktiven Fenster und prüft Medien, Einstellungen, Briefe, 3D. `prog-name` in der gemeinsamen Programmkopfzeile (Programmhülle) bleibt **bewusst** stehen (Entscheidung des Koordinators in T-0816b3): V-01 (`ProgramHeadDesign_Ui`) verlangt dort Programmname, Dokumenttitel und Speicherstand in einer Zeile – in Fachprogrammen gehört der Programmname zum Dokumentkontext („Programm · Datei · gespeichert“), V-01 bleibt unverändert. | `D6_Titel_nur_einmal` (erweitert, vorher rot: „Briefe schreiben“ doppelt) |
| M5 Vorschläge-Popup | **behoben** | Schließt bei Fensterwechsel und beim Ziehen; Esc und Pfeil hoch führen ins Feld; nach Verlassen/Betreten wieder da. | `M5_Vorschlaege_Tastatur_und_Fensterwechsel` |
| N1 uneinheitliche Knöpfe | **behoben** | „KI ▾“ so breit/hoch wie „Los“ im ruhigen Stil; Zeilenangleich auch für einzeilige Grid-Zeilen, Symbolknöpfe („?“) gleich hoch, randlose Nachbarn bekommen den Rahmen der Zeile; „Links sammeln“ so hoch wie das Feld. | `N1_N2_Knopfzeilen_einheitlich` |
| N2 abgeschnitten/überdeckt | **behoben** | Clipliste als umbrechende Zeile statt Sternspalte; 3D: Moduswahl und Anfasser-Leiste in eigenen Spalten, Anfasser brechen um. Der 3D-Test war auf 8b36b4720 nicht rot (die Überdeckung entsteht erst bei der Fenstergröße des Mac-Renders) – Beleg ist Bild 31/36. | `N1_N2_…`, `N2_3D_Leisten_ueberlappen_nicht` |
| N3 fast leere Kopfzeile | **behoben** | Zeigt der Seitenkopf außer „Mehr“/„?“ nichts, wandern beide rechts in die KI-Zeile (gleiche Höhe), die Zeile entfällt. | `N3_fast_leere_Kopfzeile_entfaellt` |
| N4 Startmenü | **behoben** | Lücke „Angeheftet“ → Kacheln 25 → 17 px; Überschrift „Studios A–Z“ statt zweimal „Alle“; Hover-Knöpfe liegen über der Zeile statt in eigenen Spalten (kosten keine Breite). | `N4_Startmenue_Ueberschriften`, `M3_Hover_Knoepfe` |
| N5 Avatar „T“ | **behoben** | Ohne Namen überall das Konto-Symbol (Kopfleiste, Windows-Startmenü). | `N5_Avatar_ohne_Namen` |
| N6 Leiste 10 px | **behoben** | Ein einzelnes überlanges Wort unter einem Leistensymbol darf 10 px (wie WholeWords); mehrteilige Namen bleiben 11. D5-Test kennt genau diese Ausnahme. | `D5_Schriftstufen_in_der_Huelle` |
| N7 WholeWords | **behoben** | Ein `summary`; passt ein Wort auch mit 10 px nicht, bricht es um statt überzustehen, voller Name im Hinweis. | – (über D5/D9) |
| N8 Höhen nur im Trendo-Stil | **behoben** | Windows/Mac/GNOME behalten ihre Original-Höhen (nur der Rahmen einer Zeile wird vereinheitlicht); Angleich auch nach seiteneigenem Neuaufbau (höchstens alle 250 ms, nur wenn neue Knöpfe/Zeilen dazukamen); „Kompakt“: Feld, Knöpfe und KI-Zeile 28. Innenabstand wird nur gekürzt, wenn die Höhe es verlangt. | `N10_Mac_und_GNOME_einklappen` (prüft Original-Höhe), `Density_Ui` |
| N9 Kommentar PageHead | **behoben** | Kommentar sagt jetzt richtig: ausgeblendet = nicht im Automationsbaum, Bildschirmleser lesen den Namen aus der Titelleiste. | – |
| N10 Tests | **behoben** | Mac/GNOME einklappen, Zustand je Studio, Hover verlassen, Popup Pfeil/Esc ergänzt. | siehe oben |
| N11 Pfadmaske | **behoben** | Logs maskieren den Temp-Pfad als `%TEMP%`. | – |

**Nebenbefund (von mir in Runde 1 verursacht, jetzt behoben):** `Density_Ui.Kompakt_und_zurueck` war auf 8b36b4720 rot (Zeilenangleich setzte den senkrechten Innenabstand auf 0). Die Klasse war nicht in meiner ersten Auswahl. Jetzt grün.

`RealClick` (StartMenu_Ui) zeigt vor dem Klick mit der Maus auf die Stelle – wie eine echte Maus; nötig, weil unsichtbare Hover-Knöpfe jetzt nicht mehr antippbar sind.

### Tests Korrekturrunde
| Lauf | Ergebnis |
|---|---|
| neue Klasse `T0816b2Korrektur_Ui` (15 Tests) + `T0816bDesign_Ui` gegen 8b36b4720 | **13 von 24 rot** – `logs/T0816b2-basis-8b36b4720-rot.log` |
| gezielte App-Klassen (47 Klassen: die 38 aus Runde 1 + `T0816b2Korrektur_Ui`, `Density_Ui`, `PromptBarTests`, `StyleAndBrand_Ui`, `DesktopIconsUiTests`, `ClaudePolish_Ui`, `StudioFolds_Ui`, `T0801AltRest_Ui`, `DesignPaket3/4_Ui` …) | **343 gesamt, 342 grün, 0 rot, 1 übersprungen** (Ollama-Echtlauf) – `logs/app-gezielt-gruen.log` |
| Kern: T0777, NoFixedUser, RechteKern | **281 / 281 grün** – `logs/kern-gezielt-gruen.log` |

Bilder `nachher/` neu (20–35) plus `36-fenster-briefe-3d-trendo.png`; alle selbst angesehen, keine Personen- oder PC-Namen, Pfade als „[Pfad ausgeblendet]“.

## Mini-Korrekturrunde T-0816b3 (05.12.2026)

Grundlage: Stand 92204ce07.

| Befund | Ursache | Umsetzung | Test |
|---|---|---|---|
| 1 graue Linie durch den Platzhalter der KI-Felder (Bild 36: Briefe, Spiele, 3D) | Das Feld `auftrag-prompt` rollte waagerecht (`ScrollViewer` im TextBox-Template, Standard „Auto“). Dort misst die innere Rollfläche den Platzhalter **ungekürzt** (1365–1651 px statt 450–940 px). Darum griff `WordEllipsis` nie (der Text wurde mitten im Wort abgeschnitten), und die eingeklappte waagerechte Rollleiste (Fluent: 2-px-Strich, `PART_HorizontalScrollBar`) lag auf Höhe der Schriftgrundlinie über dem Text. Nachgewiesen im Render-Werkzeug: Wird nur der Thumb dieser Rollleiste ausgeblendet, verschwindet die Linie. In Bild 22/33 war sie nicht zu sehen, weil sie dort nach dem Seitenaufbau schon ausgeblendet war bzw. das Feld eingeklappt ist. | `ScrollViewer.HorizontalScrollBarVisibility = Disabled` am KI-Feld. Beim Schreiben bricht das Feld ohnehin um (Grow, bis drei Zeilen), es geht also kein Rollen verloren. Der Platzhalter endet jetzt an einer Wortgrenze mit „…“. | `T0816b3Korrektur_Ui.L1_keine_Linie_im_KI_Feld`: Briefe, Spiele und 3D als Seite und als verkleinertes Fenster wie Bild 36 |
| 2 3D: fast leere Zeile nur mit „KI ▾“ | In „Einfach“ baute `ClaudeSlimRow` für 3D eine eigene Zeile nur für das Menü, weil die seiteneigene KI-Zeile (ohne Seitenschlüssel) kein Menü bekam. | Die seiteneigene 3D-KI-Zeile trägt jetzt das ganze Menü „KI ▾“ neben „Los“: Claude, Claude-Zusätze und gegebenenfalls „Programme hinzufügen“. Für 3D entfällt die Zusatzzeile. Es bleibt genau ein „KI ▾“, Claude steht weiter im Menü (V4, `UebersichtVorschlaege_Ui.One_ki_way` grün). Die Stufen Normal und Profi sind unverändert. | `L2_3D_KI_Menue_in_der_KI_Zeile` (maximiert und als Fenster) |
| 3 M4 `prog-name` | – | Bewusst belassen (Entscheidung des Koordinators), V-01 bleibt. | – |

| Lauf | Ergebnis |
|---|---|
| `T0816b3Korrektur_Ui` gegen 92204ce07 (Worktree) | **2 von 2 rot**, siehe `logs/T0816b3-basis-92204ce07-rot.log` (Rollleiste sichtbar, Platzhalter 1651 px in einem 939-px-Feld; „KI ▾ steht nicht in der KI-Zeile“) |
| gezielte App-Klassen: die 47 aus T-0816b2 sowie `T0816b3Korrektur_Ui` und `UebersichtVorschlaege_Ui` | **358 Tests: 357 grün, 0 rot, 1 übersprungen** (Ollama-Echtlauf), siehe `logs/app-gezielt-gruen-b3.log` |
| Kern | nicht erneut gelaufen, weil kein Kern-Code geändert wurde |

Die Bilder in `nachher/` sind alle neu gerendert. Bild 36 und Bild 31 (Mac-Fenster) zeigen keine Linie mehr und gekürzte Platzhalter; „KI ▾“ steht im 3D-Fenster neben „Los“. Bild 33 ist unverändert, weil die KI-Zeile dort eingeklappt ist. Die übrigen Bilder unterscheiden sich nur durch Uhrzeit, Cursor und Ähnliches. Alle Bilder habe ich selbst angesehen. Die Messung in Bild 36 ergibt in keiner Zeile des Feldbereichs mehr als 300 graue Pixel; vorher waren es 649.

Grenze des Tests: Im Testlauf wird die Schrift breiter gemessen als im Render. Deshalb prüft L2 die Mindestbreite des 3D-Felds (300 px) nur maximiert. Im verkleinerten Fenster belegt Bild 36 die Breite: rund 370 px.

## Vorschlag für die Neuerungen
**Ruhigere Fenster, mehr Platz** – Schrift in sechs festen Größen, Knöpfe einer Zeile gleich hoch, der Name eines Programms steht nur noch in der Titelleiste. Die KI-Zeile ist einzeilig und lässt sich je Studio einklappen; Trendo merkt sich das, der Knopf „KI-Zeile“ oben holt sie zurück. Das Startmenü ist schmaler und aufgeräumt wie bei Windows 11: Angeheftet oben, „Anheften“ und „Auf den Desktop“ beim Überfahren oder mit Umschalt+F10.
**Ehrlich:** In vielen Fachprogrammen stehen noch eigene, teils kleinere Schriftgrößen – die stellen wir in den nächsten Paketen um.
