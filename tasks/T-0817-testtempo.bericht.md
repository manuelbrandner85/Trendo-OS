# T-0817 Testtempo – Bericht

Zweig `claude/T-0817-testtempo`, Basis main `70d74e5d2`. Kein Produktcode geändert, keine Prüfung entfernt oder abgeschwächt.
Kein Volltest ausgeführt (macht die Hauptsitzung). Alle Zeiten auf dem Entwicklungs-PC, zum Teil unter Last durch andere Sitzungen.

## Ursachen (gemessen, nicht geraten)

1. **T-0807, ~29 s je Neustart:** Ein Neustart allein dauert 0–2 ms (40 Starts in Isolation gemessen). Die 1162 s im Volltest 0.9.133
   waren Wartezeit: Alle `[AvaloniaFact]` eines Prozesses laufen auf **einem** Oberflächen-Thread; T-0807 stand in der Warteschlange
   hinter den parallel laufenden fremden UI-Tests (je ~29 s). Mit Störer: 31 Übernahmen in 4 Runden.
2. **Seitenrundgänge:** Jede Seite öffnet ein eigenes Schreibtischfenster, keines wird still geschlossen. Nach 180 Seiten:
   Baum 854 → 36 207 Elemente, Speicher 23 → 659 MB; die Seite „tabelle“ braucht anfangs 166 ms, am Ende 6,1 s (quadratisch).
   184 Seiten zusammen 632 s.
3. **StudioClick:** zusätzlich feste Wartezeiten je Klick (Task.Delay) statt Warten auf den Zustand.

## Umbau

| Test | Änderung |
|---|---|
| T0807AvaloniaStart_Ui | eigene `[Collection]` mit `DisableParallelization = true` – läuft allein, nicht in der Warteschlange |
| T0201_Dateiauswahl_Ui, PathPickAuditTests, DeadButtonTests (Keine_tote_Taste), EveryButton (ButtonProbe.Require) | `Rundgang.Zeige(w, seite)`: vor jeder Seite die Fenster der vorigen Seiten schließen |
| T0814Vorfrage_Ui, ClaudeBridge_Ui (Every_program, Every_page) | `Rundgang.FensterSchliessen(w)` am Schleifenanfang |
| StudioClickTests | `Rundgang.Zeige` + bedingtes Warten `SettleBis(Bedingung)` (höchstens so lange wie vorher fest) statt fester Pausen; Klickbarkeit per `InputHitTest` |

Neue Hilfe: `tests/Trendo.App.Tests/Rundgang.cs`.

## Zeiten vorher → nachher

Summe der Einzelzeiten je Klasse (vorher und nachher je mit 8 Prozessen parallel gemessen); dazu der Wert aus dem Volltest 0.9.133.

| Klasse | Volltest 0.9.133 | vorher | nachher |
|---|---:|---:|---:|
| T0807AvaloniaStart_Ui | 1162 | 2,3 (allein) | 0,6 |
| T0201_Dateiauswahl_Ui | 494 | 686 | 36 (Einzelprobe 24) |
| PathPickAuditTests | 473 | 648 | 35 |
| DeadButtonTests | 262 | 421 | 49 |
| T0814Vorfrage_Ui | 249 | 411 | 33 |
| ClaudeBridge_Ui | 236 | 368 | 46 |
| StudioClickTests | 288 | 268 | 73 |
| EveryButton_* | 123 | 195 | 89 |

Einzeltests: Keine_tote_Taste 381 → 12 s, T0201-Rundgang 680 → 30 s, PathPick-Rundgang 648 → 35 s, Every_page 256 → 15 s,
Every_program 102 → 23 s, Alle_Studios_Karten 224 → 61 s, Startseite_Kacheln 44 → 12 s.

## Liste der Prüfungen alt → neu

Alle Prüfungen (Assert, Erwartungslisten, Mindestzahlen) sind **unverändert**. Geändert ist nur, was zwischen zwei Prüfungen passiert:

| Test | alt | neu |
|---|---|---|
| T0201 | je Seite `w.Show(key)`, alle Pfadfelder brauchen „Datei/Ordner wählen …“; Liste der erwarteten Felder; ≥ 36 Felder | gleich, vorher Fenster zu; **Liste um `fusion-in-file` ergänzt** (war bisher ungeprüft) |
| PathPick | je Seite: Pfadfeld schreibgeschützt + Auswahl | gleich, vorher Fenster zu |
| DeadButton | je Seite: jede Taste hat Wirkung | gleich, vorher Fenster zu |
| EveryButton | je Knopf Seite öffnen, drücken, Wirkung | gleich, vorher Fenster zu |
| T0814 | jede scharfe Aktion hat Vorfrage | gleich, Fenster je Seite zu |
| ClaudeBridge | Befehlszahl je Programm; jede Seite öffnet | gleich, Fenster je Schleife zu |
| StudioClick | Klick auf Kachel/Karte → Ansicht wechselt; feste Pausen | gleich; Warten bis Bedingung; **neu zusätzlich**: vor dem Klick `CurrentView` = Ausgangsseite, Wartebedingung schließt die Zwischenseite `studio-deps` aus |
| T0807 | 40 Neustarts, keiner scheitert | gleich, läuft allein |

Grenze: Der Mehrfenster-Zustand (viele offene Fenster) wird in den Rundgängen nicht mehr nebenbei mitgeprüft; das decken eigene
Tests ab (WindowManagerTests, StartMenuWindowTests, WindowBackTests, WindowStayTests). T-0807 bildet die parallele Last nicht mehr nach.

## Mutationsnachweise (alle zurückgenommen, `git status src` sauber)

| Test | Mutation im Produkt | Ergebnis |
|---|---|---|
| T0807 | `DispatcherSichern()` im Testrahmen auskommentiert | rot in 3 von 3 Läufen: „40 von 40 Starts gescheitert“ |
| T0201 | Feld `settings-file` ohne „Datei wählen …“ | rot: „bedien-hilfen: settings-file … ohne „Datei wählen …“ / erwartet, aber nie gesehen: settings-file“ |
| PathPick | `settings-file` wieder zum Eintippen | rot: „settings-file ist noch zum Eintippen“ |
| StudioClick | Karte SYS-10 ohne Wirkung | rot: `Assert.NotEqual("studios")` |
| DeadButton | tote Taste `mut-tot` auf „zettel“ | rot: „zettel: mut-tot „Mutation tot““ |
| T0814 | `tv-src-remove` ohne Vorfrage | rot: „tv-src-remove-* … auf keiner Seite als Vorfrage gefunden“ |
| ClaudeBridge Every_program | ein Befehl zu wenig | rot: Expected 16, Actual 15 |
| ClaudeBridge Every_page | letzte Studio-Seite öffnet nicht | rot: Expected „modus“, Actual „start“ |
| EveryButton | Knopf `mut-leer` ohne Wirkung | rot: „ki-quellen mut-leer Mutation leer ohne Wirkung“ |

Ohne Mutation: alle umgebauten Klassen einzeln grün (StudioClick und T0201 nach den letzten Änderungen erneut: 3/3 und 4/4 grün).

## S3 – Aufteilung (`tools/volltest.sh`)

- Ein Bau, danach Kern, API, Paket-Tests und N App-Gruppen (Standard 5) als **getrennte Prozesse** gleichzeitig.
- Verteilung (`tools/testgruppen.py teilen`): Klassen aus `-list classes`, Gewichte aus `tools/testzeiten-app.tsv`,
  längste Einheit zuerst in die leichteste Gruppe. Klassen einer `[Collection]` bleiben zusammen; alle Klassen aus
  `tools/testgruppen-seriell.txt` (feste Temp-Namen, fester Port, Prozessliste, mpv) bilden **eine** Einheit in einer Gruppe.
- Zusammenfassung (`testgruppen.py zusammenfassen`): eine `zusammenfassung.txt` über alle TRX; rot bei rotem Test (auch Error/Timeout),
  fehlender TRX, TRX ohne ausgeführten Test oder Exitcode ≠ 0. CPU/RAM alle 5 s in `cpu.txt`, Wanduhr je Gruppe und gesamt.
- Plan für alle 591 Klassen (Zeiten 0.9.106 + Nachher-Werte; nach der Korrektur, siehe unten): 5 Gruppen: serielle Gruppe ~543 s,
  die übrigen je ~491 s; 6 Gruppen: ~543 s / je ~393 s (Summe der Einzelzeiten ~2490 s). Die Grenze ist jetzt die serielle Einheit.

**Geschätzte Volltest-Dauer (SCHÄTZUNG, nicht gemessen):** App-Tests mit 5 Gruppen idealerweise ~8–10 min, realistisch
**13–18 min** (Konkurrenz um CPU, Kern-Tests ~10 min laufen daneben) statt 79 min App-Wanduhr in 0.9.133. Bestätigung erst durch
den nächsten echten Volltest; danach `testzeiten-app.tsv` aus dem Ergebnisordner übernehmen.

**Probelauf (gemessen):** 15 Klassen (alle umgebauten + Seriell-Klassen TempAufraeumen_Ui/Runde2ToolsUi + RechteKern, GitHubNet,
Assist, QA017) in 3 Gruppen: 137 bestanden, 0 Fehler, 1 übersprungen; Gruppen-Wanduhr 106 / 115 / 87 s, **gesamt 116 s**
(Plan 132 / 121 / 130 s); CPU Mittel 46 %, Spitze 70 %. ERGEBNIS: GRÜN, Exit 0.
**Rot-Probe:** Mutation „tote Taste“ eingebaut, `--klassen "DeadButtonTests QA017_Keyboard" -n 2` → Gruppe 1 rot (1 Fehler),
Gruppe 2 grün → **ERGEBNIS: ROT, Exit 1**. Mutation zurück, neu gebaut.
**Leer-Probe:** ein früherer Lauf mit Gruppendateien in CRLF führte 0 Tests aus und meldete GRÜN – behoben; dieselben TRX ergeben jetzt
„Ohne einen einzigen ausgeführten Test“, Exit 1. Neu: `.gitattributes` hält `tools/*.sh` auf LF (core.autocrlf=true).

## Korrekturen nach Gegenprüfung (Urteil NACHBESSERN)

| Nr. | Befund | Erledigt | Beleg / Rot-Probe |
|---|---|---|---|
| 1 (Blocker) | `volltest.sh`/`testgruppen.py` verloren Klassen ohne Namensraum (`-list classes` 591, Gruppen 590; es fehlte `WebsitePreviewTests` mit Pfad-Traversal-Prüfung); gezielt ebenso | ja: alle Klassenzeilen außer Kopf/Leerzeilen, Kurzname über letzten Punkt, `--klassen` auch für Klassen ohne Namensraum; harter Abgleich (Summe in Gruppen == gewählte Klassen, sonst ROT) in `teilen` und in `volltest.sh`; gezielt vergleicht voll qualifiziert | alter Stand: 590 Klassen, `WebsitePreviewTests` in keiner Gruppe; neu: 591, in Gruppe 2; Probelauf mit `WebsitePreviewTests`: TRX enthält `className="WebsitePreviewTests"`, grün |
| 2 | Dateien ohne zugeordnete Klasse endeten mit Exit 0 | ja: JEDE Datei ohne Zuordnung (yaml, Testdaten, Skripte, .cs ohne verwertbare Namen, „keine Testdatei nennt …“), gelöschte/umbenannte Dateien (`--no-renames`, alter Pfad) und Bau-Dateien → „Volltest empfohlen“ → Exit 3. Nur `*.md` ergibt eine Notiz (Doku; Pakettests prüfen `.claude/`/`CLAUDE.md` immer) | unversionierte `tools/probe-konfig.yaml`: alter Stand 0 Hinweise, neu Hinweis; Lauf auf diesem Zweig: `tools/testgruppen.py`, `tools/volltest.sh` ohne Testklasse → „GEZIELT: GRÜN, aber eingeschränkt“, **Exit 3** |
| 3 | Wächterprüfung nur für App; 20 Wächter liegen in Kern | ja: `gezielt.py` schreibt `waechter.txt` (Kern, API, App); `testgruppen.py abgleich` gleicht alle Soll-Klassen gegen `className` aller TRX ab; fehlender Wächter = ROT, andere fehlende = Hinweis | Rot: ohne `kern.trx` → 16+ Wächter „ohne Ergebnis“, Exit 1; außerdem fing der Abgleich einen echten Fehler (CRLF in `app.txt` → App-Teil leer): **GEZIELT: ROT** statt still grün. Nach Fix: „44 von 44 Soll-Klassen mit Ergebnis“ |
| 4 | kern/api nicht auf der Soll-Liste | ja: `volltest.sh` schreibt `soll.txt` (kern, api, paket, gruppe-1…N); je Teil `.exit` Pflicht, außer paket auch `.trx` | Kopie eines Laufs mit `kern` in `soll.txt`, ohne kern-Dateien: alter Stand Exit 0 (nicht erkannt), neu „Fehlende Ergebnisse: kern.exit, kern.trx“, Exit 1; `gruppe-2.trx` gelöscht → Exit 1 |
| 5 | kein Zeitlimit, kein Aufräumen von Kindprozessen, alte Läufe konnten hineinschreiben | ja: `--zeitlimit` (Standard 90 min) je Prozess, danach `taskkill /T /F` auf den eigenen Prozessbaum, Code 124 = rot; Trap bei Ende/Strg+C beendet nur noch laufende eigene Teile samt Kindern; jeder Lauf in eigenem Unterordner `lauf-<Zeit>-<PID>` | `--zeitlimit 0`: beide Gruppen „Zeitlimit überschritten“, ERGEBNIS: ROT, Exit 1, danach 0 eigene Testprozesse |
| 6 | StudioClick: `studio-deps` als Endzustand | geändert, aber nicht als pauschales `Assert.NotEqual("studio-deps")`: bleibt ein Studio, das Programme braucht, auf diesem PC auf `studio-deps`, ist das richtig (fehlendes Programm, je nach Rechner). Neu: `studio-deps` ist nur erlaubt, wenn `StudioTools.Required` das Studio enthält | Mutation „CORE-11 (braucht keine Programme) bleibt auf studio-deps“: neuer Test rot mit „CORE-11: bleibt auf „studio-deps“, braucht aber keine Programme“; der alte Test (nur `NotEqual("studios")`) wäre grün geblieben. Ohne Mutation grün (gezielter Lauf); Mutation zurück, `src` sauber |
| 7 | seriell-Liste löst `Claude_Ui`/`ClaudeEchtlauf_Ui` aus Collection „Claude“ und `GitHubPlus_Ui` aus „GitHubNetz“ | bewertet und geändert: Gehört eine serielle Klasse zu einer Collection, kommt die ganze Collection in die serielle Einheit (sonst liefen Klassen derselben Collection gleichzeitig in zwei Prozessen) | serielle Gruppe jetzt ~543 s statt ~497 s (siehe Plan) – etwas längere Wanduhr, dafür wie vorher nacheinander |
| 8 | bin/obj per Teilzeichenkette; Umbenennungen; Collection-Erkennung | ja: Pfadsegmente; `--no-renames` (alter Pfad → Hinweis); Collection-Erkennung in allen Unterordnern, mit `internal`/`abstract` und Leerraum; Grenze dokumentiert: Collection-Namen aus Konstanten werden nicht erkannt | Doku `docs/testen/gezielt-und-volltest.md` |

Nachprüfung (2. Runde): Der *.md-Zweig übersprang die Namenssuche – `THIRD_PARTY.md` (gelesen von StudioImagesTests) und `THIRD_PARTY_NUGET.md` (Sys13Tests) ergaben nur eine Notiz. Behoben: auch .md wird per Dateiname gesucht; nur ohne Treffer und nur unter docs/, tasks/, reports/ bleibt es bei der Notiz, sonst Hinweis „Volltest empfohlen“ (Exit 3). Rot-Probe: beide Dateien geändert – alter Stand nur NOTIZ, neuer Stand wählt `StudioBilder` (StudioImagesTests.cs) und `Sys13_Qualitaet`. Nicht umgesetzt (KANN): fehlende gewählte Klassen im Abgleich generell ROT – für Kern/API lässt sich „Hilfsklasse ohne Tests“ ohne Testliste je Klasse nicht sicher abziehen; sie bleiben Hinweis, Wächter bleiben ROT.

Gezielter Lauf nach allen Korrekturen (`tools/gezielt.sh dc6e172c4 --ohne-bau`): Kern 21 Klassen / 295 Tests grün, App 23 Klassen in
3 Gruppen / 86 grün (inkl. StudioClick mit neuer Prüfung), Pakettests grün, Abgleich 44 von 44, Exit 3 wegen der Skriptdateien ohne Test.

## S4 – gezielt (`tools/gezielt.sh <basis>`)

Siehe `docs/testen/gezielt-und-volltest.md`. Beispiel: `tools/gezielt.sh origin/main` (bauen + laufen), `--nur-liste` (nur Auswahl).
Abbildung über Namen; Wächter, Pakettests immer. Exit 0 grün, 1 rot, 3 grün-eingeschränkt.
Vergleich: Änderung nur an `MainWindow.Sys03.cs` → Sys03-Tests + RechteKernFix13 + Wächter (vorher über „MainWindow“ 416 Klassen).

**Gezielter Lauf auf diesem Zweig** (`tools/gezielt.sh 70d74e5d2 --ohne-bau`): 19 geänderte Dateien → Kern 21 Klassen
(295 Tests grün, 10 s), App 24 Klassen in 3 Gruppen (160 grün, 1 übersprungen, Wanduhr 123 s; 1 Hilfsklasse ohne Tests
gemeldet), Pakettests grün → **GEZIELT: GRÜN**, gesamt ~3 min.

## Selbstprüfung

- ecc:csharp-reviewer: kein Blocker; Hinweise (T0807 ohne Parallel-Last, kurzer Nachlauf in StudioClick) hier unter Grenzen.
- pr-review-toolkit:pr-test-analyzer: StudioClick konnte über die Zwischenseite `studio-deps` fälschlich grün werden → behoben;
  `fusion-in-file` fehlte in der T0201-Liste → aufgenommen.
- pr-review-toolkit:silent-failure-hunter (Skripte): 10 Befunde, behoben: leere Kern/API-TRX, still verlorene Klassen/Wächter,
  eigene Fact-Attribute (`[PyFact]` …), Pakettests in gezielt, alte Ergebnisse im Ordner, leere Gruppen (liefen ohne `-class` mit allem),
  Error/Timeout als rot, git-Fehler/Umlaute, gelöschte Dateien als Hinweis, Exit 3 bei „Volltest empfohlen“, `-list classes`-Exitcode.

## Nebenbefund (nicht behoben, Produktcode)

`MainWindow.CloseWindow(id)` entfernt den Eintrag in `_closeButtons[id]` nicht – kleines Leck je geschlossenem Fenster.

## Grenzen

- Klassenzeiten aus Volltest 0.9.106 (TRX von 0.9.133 war gelöscht), ergänzt um bekannte 0.9.133-Werte und eigene Nachher-Messungen.
- Messungen teils unter Last durch andere Sitzungen; die Verhältnisse sind deutlich, die absoluten Werte schwanken.
- gezielt bildet über Namen ab, nicht über einen Aufrufgraphen; Umwege (Zeichenketten, Reflexion) fehlen – darum Volltest am Schluss.
- TRX-Auswertung mit Python-Standardbibliothek; `testgruppen-seriell.txt` muss bei neuen Klassen mit festen Ressourcen gepflegt werden.

## Vorschlagstext für die Neuerungen

**Schnellere Tests:** Die langsamen Seitenrundgänge schließen jetzt die Fenster der vorigen Seite; sie laufen 7- bis 30-mal schneller
und prüfen genau dasselbe. Der Volltest verteilt die App-Tests nach gemessener Dauer auf mehrere Prozesse
(`tools/volltest.sh`), und zwischendurch reicht `tools/gezielt.sh origin/main`: nur die betroffenen Tests plus die Wächter.

*Ehrlich:* Die neue Volltest-Dauer (13–18 min) ist geschätzt, nicht gemessen. gezielt findet Tests nur über Namen und ersetzt
den Volltest nicht. Die Rundgänge prüfen den Zustand „viele offene Fenster“ nicht mehr nebenbei.
