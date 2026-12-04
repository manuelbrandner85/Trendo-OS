# T-0814 Bericht: Zustimmung Ende-zu-Ende in den restlichen 14 Bereichen (Ziel 0.9.132)

Basis: main bc466d28a (0.9.131), Zweig `claude/T-0814-zustimmung-rest`. Kein Volltest, nur die gezielten Läufe aus dem Brief.

## Ergebnis in Zahlen

- Bereiche mit Ende-zu-Ende-Prüfung: **vorher 21 → jetzt 35** (neu: Abläufe, Forensik, Lizenz, Recherche, Kreativ-Suite, Stimmen, KI fragen, Programme-Wiederherstellen, Setup-Abbild, Spiele, Handy, TV, Webdesign, Code mit KI). Dazu 4 Bereiche ohne Plattenwirkung, die bewusst keinen E2E-Test haben, jeweils mit Begründung: Claude-Bereich, Dateiauswahl, Maus und Tastatur, eigene offene Datei.
- Tabelle: 97 Aktionen, 61 davon mit E2E-Test, 31 noch OFFEN. In jedem dieser Bereiche ist mindestens eine Aktion geprüft. Die Liste steht in `reports/T-0814/bestand.md`.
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
5. Webdesign: `web-sprache-weg-*`, `web-uebersetzung-weg-*`, `web-mod-weg-*` und `web-supabase-trennen`. Zustimmung ist vorhanden, ein E2E-Test fehlt.
6. Die älteren OFFEN-Zeilen aus T-0813 (z. B. `fb-item-trash`, `ren-undo`, `photo-apply`, `zip-conflict-replace`): Ihr Bereich ist geprüft, die einzelne Aktion noch nicht. Insgesamt sind es 31 Zeilen, siehe `bestand.md`.

## Prüfläufe

- **App gezielt** (84 Klassen inkl. T0777, T0801AltRest, T0806, T0808–T0813, T0780, RechteKern, NoFixedUser, `T0814ZustimmungRest_Ui`): 523 Tests, 3 rot, 6 übersprungen (Echtlauf Claude, nur Linux). Beleg: `reports/T-0814/app-gezielt.log`.
  - Die 3 roten Tests gingen auf einen eigenen Fehler aus dieser Arbeit zurück: Ein Zeilenkommentar in `DiskMapPage.cs` hatte den Klick-Handler und das Einhängen des Knopfs „In den Papierkorb …“ verschluckt.
  - Dazu kam ein Testfehler: „prog-pflege“ ist eine private Seite mit eigener Lesezustimmung.
  - Beides ist behoben. Nachlauf der betroffenen Klassen (DiskMap, Briefe, Sys02, Sys11, Office, RechteKernFix14, T0813/T0814 E2E): 56 Tests, 0 rot. Beleg: `app-nachlauf.log`.
- **Kern gezielt** (T0777 inkl. `T0777StilleTests`, T0780, T0801, T0806, T0808–T0813, RechteKern, NoFixedUser, ClaudeExtras, TrendoMcp, Research, Licens): 584 Tests, 0 rot. Beleg: `kern-gezielt.log`.
  - Dabei war der Feldfluss-Wächter (RechteKernFix13) zunächst rot: Die neue `CaRevertZiel` liest `CaRoot()` nur für den Kartentext. Die Ausnahme ist begründet eingetragen.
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
- TV-Quellen und Webdesign-Seiten: Der erste Klick („Entfernen“) fragt nicht mehr. Erst die echte Bestätigung zeigt die Karte.

## Notizbuch
- Ein langer Seitentitel verdeckt die Knöpfe „Umbenennen“ und Co. nicht mehr. Ist es eng, rutschen sie unter den Titel.

## Ehrlich
- Das echte Beschreiben eines USB-Sticks und das echte Leeren des Windows-Papierkorbs prüfen wir nicht automatisch. Geprüft wird mit Testordnern, dass ohne „Ja“ nichts passiert.
- Den Setup-Stick im Vollbild-Ersteinrichter kann Claude nicht bedienen. Das ist Absicht und bleibt so.
- 31 einzelne Aktionen sind noch nicht einzeln durchgespielt, ihre Bereiche aber schon. Sie fragen trotzdem alle nach.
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
