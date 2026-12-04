# T-0814 Bericht: Zustimmung Ende-zu-Ende in den restlichen 14 Bereichen (Ziel 0.9.132)

Basis: main bc466d28a (0.9.131), Zweig `claude/T-0814-zustimmung-rest`. Kein Volltest, nur die gezielten Läufe aus dem Brief.

## Ergebnis in Zahlen

- Bereiche mit Ende-zu-Ende-Prüfung: **vorher 21 → jetzt 35** (neu: Abläufe, Forensik, Lizenz, Recherche, Kreativ-Suite, Stimmen, KI fragen, Programme-Wiederherstellen, Setup-Abbild, Spiele, Handy, TV, Webdesign, Code mit KI). Dazu 4 Bereiche ohne Plattenwirkung, die bewusst keinen E2E-Test haben, jeweils mit Begründung: Claude-Bereich, Dateiauswahl, Maus und Tastatur, eigene offene Datei.
- Tabelle (nach Korrekturrunde 2): 100 Aktionen, 65 davon mit E2E-Test, 30 noch OFFEN. In jedem dieser Bereiche ist mindestens eine Aktion geprüft. Die Liste steht in `reports/T-0814/bestand.md`.
- Wächter `Jeder_Bereich_hat_einen_E2E_Test`: Ein Bereich ohne E2E-Test, der nicht begründet in `OhneE2E` steht, lässt den Wächter rot werden.

## Gefundene und geschlossene Lücken

Fehlende Zustimmung: **keine**. Jeder Knopf mit Plattenwirkung in den 14 Bereichen hat schon über `ClaudeActions.NeedsConsent` gefragt. Gefunden wurden aber Mängel an der Karte selbst und doppelte Rückfragen:

| Nr. | Lücke | Behebung | Test (vorher rot) |
|---|---|---|---|
| G1 | Bei rund 20 Knöpfen nannte die Karte nicht, welche Datei, welcher Ordner oder Eintrag betroffen ist („Ja“ war eine Zustimmung ohne Ziel). Betroffen: Forensik-Fall, Lizenz, Recherche-Ende, KI-Verlauf, Suite-Umbenennen, Stimme, Programme-Wiederherstellen, Setup-Abbild, Mixamo, Handy, TV, Webdesign, Code-mit-KI-Zurücknehmen, Ablauf | `PlatteZiel(knopf, ziel)`. Das ist nur Kartentext im vorhandenen Mechanismus, also keine zweite Zustimmung. | je Bereich ein Test in `T0814ZustimmungRest_Ui` |
| G2 | Suite-Umbenennen: Die Karte nannte den eingetippten Namen, angelegt wird aber der bereinigte Name (`SafeName`, z. B. „Urlaub-am-Meer“). | Die Karte nennt jetzt den echten Ordnernamen. | `KreativSuite_rename` |
| G3 | Setup-Abbild „Fertig“: Die Karte verschwieg, dass Trendo danach vom PC entfernt wird. | Text in `ClaudePlatte.cs` plus Ziel (Ordner). | `SetupAbbild_write_and_finish` |
| G4 | TV-Quelle und Webdesign-Seite haben zwei Klicks. Schon Claudes erster Klick, der nur scharf macht, zeigte eine Lösch-Karte, deren „Ja“ nichts löschte (irreführend). | `PlatteScharf`: Erst der scharfe Knopf fragt. | `Tv_source_remove`, `Webdesign_page_delete` |
| G5 | Doppelte Rückfrage (Rest b) in Speicherplatz, Fotoalbum, Einstellungen-Zurücksetzen, Freie Ports und Alltag-Papierkorb: erst die Karte, dann die Rückfrage der Seite, dann noch einmal die Karte. | `PlatteVorfrage`: Der Knopf, der nur die Rückfrage öffnet, bekommt keine eigene Karte; die Karte kommt beim wirkenden Knopf. | 3 Tests in `T0813ZustimmungE2E_Ui` plus `Papierkorb_leeren_umgeleitet` |

## Korrekturrunde 1 (nach der Gegenprüfung)

**L1 – Webdesign-CMS: Sammlung und Eintrag löschen** (`web-cms-loeschen-*`, `web-cms-eintrag-weg-*`). Beide überschreiben `cms.trendo.json` und haben keinen Papierkorb. Bisher fragten sie nur zufällig, weil das Wort „Löschen“ im Wortfilter steht.
- (a) Die Karte nannte weder Sammlung noch Eintrag, sondern nur: „Claude möchte „Löschen“ im Programm drücken“.
- (b) Beim Löschen einer Sammlung zeigte schon der erste Klick, der nur scharf macht, eine Lösch-Karte ohne Wirkung.
- (c) Beide standen weder in `ClaudeActions.PlattenKnoepfe` noch in der Tabelle, der Wächter sah sie also nicht.

Behoben, alles im vorhandenen Weg:
- Beide stehen jetzt in der Liste mit eigenem Text.
- Die Karte nennt Sammlung bzw. Eintrag, die Datei und „ohne Papierkorb“ (`PlatteZiel`).
- Die Sammlung hat zwei Klicks (`PlatteScharf`): Erst der zweite Klick fragt mit Karte.
- Neue Zeilen in Tabelle und `bestand.md`.
- Test `T0814ZustimmungRest_Ui.Webdesign_cms_delete`:
  - „Nein“ lässt `cms.trendo.json` byte-gleich.
  - „Ja“ entfernt genau den Eintrag bzw. die Sammlung, die anderen bleiben.
  - Der erste Klick zeigt keine Karte.
  - Auf dem alten Quelltext rot: Die Karte nannte den Eintrag nicht. Beleg `reports/T-0814/rot-vorher-korrektur1.log`.

**L2 – Wächter für Vorfrage-Knöpfe.** `PlatteVorfrage` schaltet für einen Knopf die eigene Karte ab. Das ist nur richtig, solange sein Klick nichts auf die Platte schreibt. Neu sind zwei Wächter:
- App `T0814Vorfrage_Ui.Jeder_Vorfrage_Knopf_ohne_Plattenwirkung`: Er geht datengetrieben über alle Studio- und Modulseiten (dazu „medien“, „ressourcen“, „dev“, „tv“, „alltag-dateien“, „prog-pflege“) und sucht jeden als Vorfrage markierten Knopf, nicht nur die bekannten. Jeden klickt er über die echte Brücke und prüft danach:
  - keine Plattenkarte;
  - der ganze Testordner ist byte-gleich, außer dem Ordner der Brücke;
  - nichts wurde in den (umgeleiteten) Papierkorb gelegt;
  - im Protokoll steht nur Claudes eigener Schritt (bzw. die Lesefreigabe der privaten Seite).

  Für Speicherplatz, Fotos, Papierkorb, TV, Website und CMS wird der Zustand vorher im Testordner aufgebaut. Gefunden und geklickt wurden alle 7 Vorfragen mit „hier“: `alltag-trash-empty`, `disk-trash`, `photo-trash`, `reset-ask`, `tv-src-remove-*`, `web-cms-loeschen-*`, `web-seite-loeschen-*`.
- Kern `T0813ZustimmungAbdeckung.Vorfrage_Knoepfe_nur_aus_der_festen_Liste`: Er liest jeden `PlatteVorfrage`-/`PlatteScharf`-Aufruf im Quelltext. Ein Name, der nicht mit Grund in der festen Liste steht, macht rot.
- **Namenskollision:**
  - Problem: „Papierkorb leeren …“ in Alltag › Dateien hieß wie der Briefe-Knopf `trash-empty`. Ohne die Vorfrage-Markierung hätte er die Briefe-Karte gezeigt.
  - Behoben: Er heißt jetzt `alltag-trash-empty`. Der Brief-Weg bleibt unverändert und grün (`LetterWizard_Ui`, `T0813ZustimmungE2E_Ui.Briefe_trash_empty`).
  - Funktionsschutz: In `docs/STUDIO_REBUILD_4_0/baseline/funktionen.csv` steht jetzt eine eigene Zeile `FN-knopf-alltag-trash-empty` (Sys02.cs:149). `FN-knopf-trash-empty` zeigt auf den Briefe-Knopf (W1Letter.cs:400). Nachgezogen in Korrekturrunde 2, `test_funktions_baseline.py` ist grün.
- Beide Wächter waren auf dem alten Quelltext (e98521c38) rot: „trash-empty“ war unbekannt, `web-cms-loeschen-*` war keine Vorfrage. Beleg `rot-vorher-korrektur1.log`.
- Grenze: `fp-clean` ist ohne einen ganzen Portierlauf gesperrt und wird im App-Wächter deshalb nicht geklickt. Dass dieser Klick nichts entfernt, belegt `ConsolePort_Ui` (die eigene Datei ist nach „fp-clean“ noch da).

## Korrekturrunde 2 (Nachprüfung)

**M1 – Vorfrage-Markierung ließ sich umgehen.**
- Befund: Mit `((Func<Control, Control>)(c => PlatteVorfrage(c)))(Act($"web-sprache-weg-{ln}", …))` blieben beide Wächter grün, und Claude hätte die Sprache ohne Karte gelöscht.
- Grund: Die Brücke hat jede Markierung anerkannt und dabei auch `PlattenKnoepfe` übersprungen.

Neu ist ein **Laufzeitschutz im Produkt**:
- `ClaudeActions.VorfrageKnoepfe` (`src/Trendo.Core/W2/ClaudePlatte.cs`) ist eine feste Liste mit Grund und Art:
  - *Vorfrage*: Der Knopf öffnet nur die Rückfrage der Seite.
  - *zwei Klicks*: Nur der ungeschärfte erste Klick ist Vorfrage.
- Die Brücke (`BridgeControlGuard`) erkennt eine Markierung nur an, wenn `ClaudeActions.VorfrageErlaubt(name, zweiKlick)` passt. Sonst fragt sie wie immer, auch über `PlattenKnoepfe`.
- Eine falsche Markierung kostet also höchstens eine Karte zu viel.
- `PlatteVorfrage` auf einem Zwei-Klick-Knopf (genau die Mutation) zählt nicht. Ein wirkender Knopf aus `PlattenKnoepfe` wird nie stumm, außer er steht ausdrücklich als Zwei-Klick-Knopf in der Liste.

**Kern-Wächter verschärft:**
- Er nimmt nur noch die Definitionszeilen der Hilfen in `MainWindow.ClaudeBridge.cs` aus.
- Jeder andere `PlatteVorfrage`-/`PlatteScharf`-Aufruf muss den Knopfnamen direkt im ersten Argument nennen; eine Umleitung über ein Lambda fällt auf.
- `PlattenZiele` bzw. `PlattenZielInfo(` außerhalb der Hilfen ist verboten.
- Die Testliste muss der Produkt-Liste gleichen, einschließlich der Art.
- Der App-Wächter `T0814Vorfrage_Ui` vergleicht seine Liste ebenfalls mit `ClaudeActions.VorfrageKnoepfe`.

**Test `T0814ZustimmungRest_Ui.Vorfrage_Markierung_nur_aus_der_Liste`:**
- Er legt im Test genau diese Mutation auf den echten Knopf „Sprache entfernen“, je Klick neu und zweimal. Dazu kommt `PlatteScharf(…, false, …)` auf „CMS-Eintrag löschen“. Nichts davon steht dauerhaft im Produkt.
- Jetzt erscheint jedes Mal die Karte; „Nein“ lässt alles byte-gleich.
- Auf dem alten Verhalten (Brücke ohne Laufzeitschutz, Stand acbec5a29) war er rot: Der erste Klick lief ohne Karte durch.
- Der Kern-Wächter mit genau der Mutation in `WebDesignSite.cs` ist jetzt rot („Vorfrage-Aufruf ohne direkt genannten Knopfnamen“).
- Beleg `rot-vorher-korrektur2.log`.
- Verbleibende Grenze: Wer einen Knopf *aus der Liste* in seiner richtigen Art falsch einsetzt, wird zur Laufzeit nicht erkannt. Das deckt der App-Wächter ab, weil er jeden Vorfrage-Klick über die Brücke mit Platten-Vergleich prüft.

**L-a – Baseline:** Siehe oben (Namenskollision). `FN-knopf-alltag-trash-empty` ist ergänzt, `FN-knopf-trash-empty` zeigt auf den Briefe-Knopf.

**L-c – Sprache entfernen** (`web-sprache-weg-*`) hat zwei Klicks.
- Vorher zeigte schon der erste Klick, der nur scharf macht, eine Karte ohne Wirkung.
- Jetzt gilt `PlatteScharf`: Die Karte nennt die Sprache mit Code und sagt, dass die Dateien in den Papierkorb des Projekts kommen. Die Sprache steht in der Vorfrage-Liste (Produkt und Test) und in der Tabelle.
- E2E `T0814ZustimmungRest_Ui.Webdesign_sprache_delete`:
  - Der erste Klick zeigt keine Karte.
  - „Nein“ lässt das Projekt byte-gleich.
  - „Ja“ entfernt genau „en“; „de“ und „fr“ bleiben.
  - Auf dem alten Stand rot: Der erste Klick zeigte eine Karte.

## Reste aus T-0813

- **a) Notizbuch:** Das Titelfeld überdeckte „Umbenennen“. Neu ist die Zeile `nb-title-row`: Der Titel bekommt eine Mindestbreite, und reicht der Platz nicht, rutschen die Knöpfe unter den Titel. Bilder: `reports/T-0814/notizbuch-vorher.png` und `notizbuch-nachher.png`. Test `Notizbuch_titel_ueberdeckt_umbenennen_nicht`, vorher rot.
- **b) Doppelte Rückfrage:** siehe G5. Es bleibt eine Rückfrage, nämlich die der Seite, und dazu die Karte beim wirkenden Knopf.
- **c) Pfadvergleich (L-a):** Im Export-Wächter (`T0813ExportZiele_Ui`) wird Groß/klein nur noch unter Windows und macOS ignoriert, unter Linux genau verglichen. Das betrifft nur den Test-Wächter, nicht das Produkt, und ist deshalb risikofrei. „L-a“ ließ sich im Repo nicht wörtlich finden; das ist meine Deutung.

## Setup-Abbild und Papierkorb: Test-Doppel und Grenzen

- **Setup-Stick:** Geschrieben wird über `ImageWriteOverride` in eine virtuelle Stick-Datei im Testordner. „Trendo vom PC entfernen“ läuft über `UninstallPcOverride` als Zähler. Ein echtes Laufwerk wird nie angefasst.
- **Papierkorb (Alltag › Dateien):** `TrashBinsOverride` leitet auf einen freedesktop-Papierkorb (`info/` + `files/`) im eigenen Testordner um. Der Test prüft vor dem „Ja“, dass nur Einträge aus diesem Ordner zur Wahl stehen. Der echte Windows-Papierkorb wird weder gelesen noch geleert.
- **Grenzen, ehrlich:**
  - Das echte Schreiben auf einen USB-Stick und das echte Leeren des Windows-Papierkorbs (`$Recycle.Bin`) sind nicht Ende-zu-Ende geprüft, nur der Weg bis zum Test-Doppel.
  - Setup-Abbild im Vollbild-Ersteinrichter ist für Claude nicht erreichbar, weil es außerhalb der aktiven Seite liegt. Das ist dokumentiert in `SetupAbbild_fullscreen_not_reachable`. Geprüft ist der Weg im Fenster.
  - Linux-Pfadvergleich (Rest c) ist nur unter Windows gelaufen.

## Offene Reste (Brief Punkt 6, nach Risiko)

1. `trash-yes`: Der echte Windows-Papierkorb ist nur über das Test-Doppel geprüft (siehe oben).
2. `ov-delete` (Eigene Stimme): Zustimmung ist vorhanden, ein E2E-Test fehlt. Der Grund steht in der Tabelle (braucht eine Aufnahme mit Einwilligung).
3. `*-discard-*` außer `prog-recover-no` und `prog-restore-broken-drop`: Weg und Karte sind gleich, nicht einzeln geprüft.
4. `fp-clean-yes` (Freie Ports): beendet echte Prozesse und ist deshalb nicht gefahrlos auszulösen. Geprüft ist nur die Vorfrage.
5. Webdesign: `web-uebersetzung-weg-*`, `web-mod-weg-*` und `web-supabase-trennen`. Zustimmung ist vorhanden, ein E2E-Test fehlt.
6. Die älteren OFFEN-Zeilen aus T-0813 (z. B. `fb-item-trash`, `ren-undo`, `photo-apply`, `zip-conflict-replace`): Ihr Bereich ist geprüft, die einzelne Aktion noch nicht. Insgesamt sind es 31 Zeilen, siehe `bestand.md`.

## Prüfläufe

- **App gezielt** (84 Klassen inkl. T0777, T0801AltRest, T0806, T0808–T0813, T0780, RechteKern, NoFixedUser, `T0814ZustimmungRest_Ui`): 523 Tests, 3 rot, 6 übersprungen (Echtlauf Claude, nur Linux). Beleg: `reports/T-0814/app-gezielt.log`.
  - Die 3 roten Tests gingen auf einen eigenen Fehler aus dieser Arbeit zurück: Ein Zeilenkommentar in `DiskMapPage.cs` hatte den Klick-Handler und das Einhängen des Knopfs „In den Papierkorb …“ verschluckt.
  - Dazu kam ein Testfehler: „prog-pflege“ ist eine private Seite mit eigener Lesezustimmung.
  - Beides ist behoben. Nachlauf der betroffenen Klassen (DiskMap, Briefe, Sys02, Sys11, Office, RechteKernFix14, T0813/T0814 E2E): 56 Tests, 0 rot. Beleg: `app-nachlauf.log`.
- **Kern gezielt** (T0777 inkl. `T0777StilleTests`, T0780, T0801, T0806, T0808–T0813, RechteKern, NoFixedUser, ClaudeExtras, TrendoMcp, Research, Licens): 584 Tests, 0 rot. Beleg: `kern-gezielt.log`.
  - Dabei war der Feldfluss-Wächter (RechteKernFix13) zunächst rot: Die neue `CaRevertZiel` liest `CaRoot()` nur für den Kartentext. Die Ausnahme ist begründet eingetragen.
- **Korrekturrunde 1:**
  - App gezielt mit WebDesign: 61 Klassen (T0801AltRest, T0806, T0808–T0814, T0780, RechteKern, ClaudeBridge, T0802, alle WebDesign-Klassen, DiskMap, Briefe, Sys02, Sys11, ConsolePort, HelferFeedback). Ergebnis: 311 Tests, 0 rot, 3 übersprungen (PC-Lauf bzw. axe-core nicht eingerichtet). Beleg: `app-korrektur1.log`.
  - Kern gezielt mit WebDesign: 830 Tests, 0 rot. Beleg: `kern-korrektur1.log`.
  - Vorfrage-Wächter: 1 Test, grün. Beleg: `vorfrage-waechter.log`.
- **Korrekturrunde 2:**
  - App gezielt mit WebDesign: 58 Klassen, gleiche Auswahl wie in Runde 1. Ergebnis: 313 Tests, 0 rot, 3 übersprungen (PC-Lauf bzw. axe-core). Beleg: `app-korrektur2.log`.
  - Kern gezielt mit WebDesign: 830 Tests, 0 rot. Beleg: `kern-korrektur2.log`.
  - Funktionsschutz `tests/claude_handoff/test_funktions_baseline.py`: 2 Tests, OK. Beleg: `baseline-korrektur2.log`.
  - Vorher rot: `rot-vorher-korrektur2.log`.
- **Vorher rot**, geprüft auf dem alten Code mit nur den Test-Haken:
  - `rot-vorher.log`: 15 neue E2E-Tests und 3 T0813-Tests
  - `rot-vorher-notizbuch.log`
  - `rot-vorher-papierkorb.log`
- **Fokus:** KiStepGuarded, KiWatchFocus und KiGiveBackFocus sind unverändert, T0811 und T0812 sind grün. Es gibt keine neuen Pinsel und keine neuen Stile, alles ist auf Deutsch.

## Bilder

- `reports/T-0814/zustimmungskarte-tv.png`: Zustimmungskarte aus einem neuen Bereich (TV-Quelle entfernen, nennt die Quelle).
- `reports/T-0814/notizbuch-vorher.png` und `notizbuch-nachher.png`: Notizbuch-Titel und „Umbenennen“.

## Vorschlag `neuerungen/0.9.132.md`

```markdown
# Trendo 0.9.132

## Claude fragt überall verständlich nach
- Wenn Claude etwas auf der Platte ändern möchte, nennt die Karte jetzt in allen Bereichen genau, was betroffen ist: welche Datei, welcher Ordner, welche Stimme, welches Gerät oder welche Quelle.
- Beim Fertigstellen des Setup-Sticks sagt die Karte jetzt deutlich, dass Trendo danach von diesem PC entfernt wird.
- Beim Umbenennen einer Mappe nennt die Karte den Namen, den der Ordner wirklich bekommt.
- Keine doppelten Rückfragen mehr bei Speicherplatz, Fotoalbum, Papierkorb, Freien Ports und „Einstellungen zurücksetzen“: Es fragt nur noch der Knopf, der wirklich etwas tut.
- TV-Quellen, Webdesign-Seiten, Sprachen der Website und CMS-Sammlungen: Der erste Klick („Entfernen“ bzw. „Löschen“) fragt nicht mehr. Erst die echte Bestätigung zeigt die Karte.
- Inhalte (CMS) der Website: Löscht Claude einen Eintrag oder eine ganze Sammlung, nennt die Karte genau diesen Eintrag bzw. diese Sammlung und sagt, dass es dafür keinen Papierkorb gibt.

## Notizbuch
- Ein langer Seitentitel verdeckt die Knöpfe „Umbenennen“ und Co. nicht mehr. Ist es eng, rutschen sie unter den Titel.

## Ehrlich
- Das echte Beschreiben eines USB-Sticks und das echte Leeren des Windows-Papierkorbs prüfen wir nicht automatisch. Geprüft wird mit Testordnern, dass ohne „Ja“ nichts passiert.
- Den Setup-Stick im Vollbild-Ersteinrichter kann Claude nicht bedienen. Das ist Absicht und bleibt so.
- Knöpfe, die nur eine Rückfrage öffnen, zeigen keine eigene Karte. Das gilt nur für eine feste, geprüfte Liste; jeder andere Knopf fragt wie immer.
- 30 einzelne Aktionen sind noch nicht einzeln durchgespielt, ihre Bereiche aber schon. Sie fragen trotzdem alle nach.
```

## Abnahmekriterien (paket-brief-2.md), ehrlich bewertet

1. **Funktioniert im echten Ablauf:** erfüllt für die 14 Bereiche über den echten Claude-Weg (Brücke, Karte, Ja/Nein). Ausnahmen sind die Test-Doppel für Stick und Papierkorb.
2. **Keine Attrappe, kein zweiter Mechanismus:** erfüllt. Es gibt nur Kartentext und die Vorfrage-Markierung im vorhandenen Weg.
3. **Tests, die vorher rot waren:** erfüllt, Belege `rot-vorher*.log`.
4. **Keine Funktion verloren:** erfüllt für die gezielten Läufe. Ein eigener Fehler (DiskMap-Knopf) wurde im Nachlauf gefunden und behoben. Kein Volltest, wie vorgegeben.
5. **Verständlich und auf Deutsch:** erfüllt. Die Karten nennen das Ziel in Alltagssprache.
6. **Offen dokumentiert:** erfüllt, siehe „Offene Reste“ und `bestand.md`.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Paket T-0814 (Ziel 0.9.132)
- Verwendete Sprachen: C# (.NET 10, Avalonia 12); Python nur als Hilfsskript für Textersetzungen außerhalb des Repos
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: Die Änderungen betreffen die vorhandene C#-Oberfläche und Brücke; Rust brächte hier keinen Vorteil.
- Durchgeführte Tests: App gezielt (523 Tests, plus Nachlauf 56) und Kern gezielt (584), Vorher-rot-Läufe, Renderbilder
- Gemessene Verbesserungen: keine Leistungsmessung nötig, da reine Verhaltens- und Textänderungen
- Offene Probleme: siehe „Offene Reste“
