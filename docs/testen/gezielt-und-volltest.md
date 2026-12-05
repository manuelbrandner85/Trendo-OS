# Testen: gezielt zwischendurch, Volltest am Schluss (T-0817)

## Gezielt: `tools/gezielt.sh <basis-commit>`

Führt nur die Tests aus, die eine Änderung betrifft. Basis ist meist der Commit, von dem der Zweig abging (z. B. `origin/main`).

```bash
tools/gezielt.sh origin/main               # bauen, betroffene Tests laufen lassen
tools/gezielt.sh origin/main --nur-liste   # nur zeigen, welche Klassen warum dran wären
tools/gezielt.sh origin/main --ohne-bau -n 4 -o "$TEMP/mein-lauf"
```

So findet das Skript die Testklassen (`tools/gezielt.py`, Dateiliste aus `git diff --name-only --no-renames` plus neue Dateien):

| geändert | betroffene Tests |
|---|---|
| Testdatei mit Tests | alle Testklassen darin |
| Hilfsdatei der Tests (z. B. `ButtonProbe.cs`, `Rundgang.cs`) | jede Testdatei, die einen ihrer Typnamen nennt |
| C#-Datei unter `src/` | jede Testdatei, die einen dort erklärten Typ nennt; bei Teildateien (`MainWindow.Cad.cs`) zusätzlich ihre öffentlichen Mitglieder (ab 6 Zeichen) und der Namensteil: `Cad` als Wort und Testdateien, die mit `Cad` beginnen |
| jede andere Datei (axaml, json, yaml, Testdaten, Skripte …) | Testdateien, die den Dateinamen oder seinen Stamm nennen |
| `*.csproj`, `*.props`, `*.targets`, `*.sln`, `global.json` | Hinweis „Volltest empfohlen“ |
| gelöschte oder umbenannte Datei (alter Pfad) | Hinweis „Volltest empfohlen“ |
| Datei, der keine Testklasse zugeordnet werden kann | Hinweis „Volltest empfohlen“ |
| `*.md` | wie jede Datei per Dateiname (z. B. `THIRD_PARTY.md` → `StudioImagesTests`); ohne Treffer unter `docs/`, `tasks/`, `reports/` nur Notiz, sonst Hinweis „Volltest empfohlen“ |
| `tests/claude_handoff/*` und immer | Python-Pakettests `tests/claude_handoff` (Sekunden) und die Wächter `T0777*`, `NoFixedUser*`, `RechteKern*`, `T0813SchreibWaechter`, `T0813ZustimmungAbdeckung`, `T0814Vorfrage_Ui`, `T0815Einzelaktionen` (in Kern, API und App) |

Exitcode: **0** grün, **1** rot, **3** grün, aber eingeschränkt (mindestens ein Hinweis empfiehlt den Volltest).
Rot ist auch: ein Filter, der in Kern/API keinen Test trifft (leere TRX), keine Pakettests gelaufen, und eine Wächterklasse aus
Kern, API oder App, die in keiner TRX mit Ergebnis steht (`abgleich.txt`).
`<ORDNER>/grund.txt` nennt je Klasse den Grund (dazu `HINWEIS:`- und `NOTIZ:`-Zeilen); `app-ohne-tests.txt` die gewählten Klassen
ohne eigene Tests (Hilfsklassen).
Grenze: Die Abbildung arbeitet mit Namen, nicht mit einem Aufrufgraphen. Wirkt eine Änderung nur über Umwege (Zeichenketten, Reflexion,
gemeinsame Hilfen ohne Typnamen im Test), fehlt die Klasse in der Auswahl – darum am Schluss der Volltest.
Grenze andersherum: Breite Namenstreffer wählen fast alles. Beim Sammel-Zweig 0.9.134 (T-0818, 193 geänderte Dateien, viele
`MainWindow.*.cs`) trafen allgemeine Wörter wie „Studio“, „Einstellungen“, „Status“ oder der Dateistamm „graphit“ so viele Testdateien,
dass 518 von 594 App-Klassen und 521 Kern-Klassen gewählt wurden – praktisch ein Volltest (rund 24 min App, 7 min Kern).
Bei großen Änderungen vorher `--nur-liste` ansehen.

## Volltest: `tools/volltest.sh`

```bash
tools/volltest.sh                 # bauen, dann Kern, API, Paket und App-Tests (5 Gruppen) parallel
tools/volltest.sh -n 6 -t 4       # 6 App-Gruppen, je höchstens 4 parallele Testsammlungen
tools/volltest.sh --zeitlimit 60  # Zeitlimit je Prozess 60 min (Standard 90)
tools/volltest.sh --ohne-bau --nur-app --klassen "DeadButtonTests PathPickAuditTests" -n 2   # Probelauf
```

- Gebaut wird einmal (`dotnet build Trendo.sln -c Release`); alle Testläufe danach mit `--no-build --no-restore` bzw. direkt das Testprogramm.
- App-Tests: Das Skript holt alle Klassen (`Trendo.App.Tests.exe -list classes`, auch Klassen ohne Namensraum) und verteilt sie nach
  gemessener Dauer (`tools/testzeiten-app.tsv`) gleichmäßig auf N Prozesse: längste Einheit zuerst in die leichteste Gruppe.
  Harte Prüfung: Die Gruppen enthalten genau so viele Klassen wie gewählt, sonst ROT.
- Klassen derselben xUnit-`[Collection]` bleiben zusammen. Klassen aus `tools/testgruppen-seriell.txt` (feste Namen in `%TEMP%`,
  fester Port, Blick auf die Prozessliste, mpv) bilden **eine** Einheit in einer Gruppe – gehört so eine Klasse zu einer Collection,
  kommt die ganze Collection mit (z. B. „Claude“, „GitHubNetz“). Neue Klasse mit so einer Ressource: dort eintragen.
  Grenze: Collection-Namen aus Konstanten (`[Collection(Namen.X)]`) werden nicht erkannt; bitte Zeichenkette oder `nameof` verwenden.
- Warum Prozesse und nicht mehr Threads: Alle Oberflächentests (`[AvaloniaFact]`) eines Prozesses laufen nacheinander auf dem einen
  Oberflächen-Thread. Mehr Tempo gibt es nur mit mehreren Prozessen.
- Jeder Lauf schreibt in einen eigenen Unterordner `<ORDNER>/lauf-<Zeit>-<PID>` (die letzte Ausgabezeile nennt ihn); ein alter,
  noch laufender Prozess kann so nichts in die Ergebnisse schreiben. Darin: `zusammenfassung.txt` (eine für alles), alle `*.trx`,
  Protokolle, `*.exit`, `soll.txt`, `cpu.txt` (Auslastung alle 5 s) und `testzeiten-app.tsv` (neu gemessen). Nach einem grünen
  Volltest diese Datei nach `tools/testzeiten-app.tsv` kopieren, dann verteilt der nächste Lauf genauer.
- Zeitlimit je Prozess (Standard 90 min): danach wird der ganze Prozessbaum beendet, der Teil zählt rot (Code 124). Bei Abbruch
  (Strg+C) oder Ende beendet das Skript seine noch laufenden Teile samt Kindprozessen – nur die eigenen.
- Exitcode 0 nur bei GRÜN; rot, sobald ein Teil aus `soll.txt` (kern, api, paket, gruppe-1 …) kein Ergebnis hat (`.exit`, außer
  paket auch `.trx`), ein Test rot ist (auch Error/Timeout/Aborted), eine TRX keinen einzigen Test ausgeführt hat, das Zeitlimit
  griff oder ein Exitcode ≠ 0 ist.
- Ausnahme mit Warnung (T-0818): xUnit wartet nach dem Lauf 10 s auf Vordergrund-Threads („Waiting 10 seconds for foreground
  threads to exit...“, auch auf main 0.9.133) und beendet den Prozess sonst mit „[FATAL ERROR] Foreground threads were left running“
  und Exitcode ≠ 0 – unter Last mal mit, mal ohne FATAL. Eine App-Gruppe mit diesem Hinweis zählt nur dann grün, wenn ihre TRX jede
  Klasse der Gruppe mit Ergebnis, mindestens einen ausgeführten und keinen roten Test enthält (`testgruppen.py fatal`). Die Zeile
  `WARNUNG gruppe-N: …` steht dann in der Ausgabe und in `zusammenfassung.txt`. Welcher Thread hängen bleibt, ist noch nicht ermittelt.

## Rundgänge über alle Seiten

Tests, die nacheinander viele Seiten öffnen, nutzen `Rundgang.Zeige(w, seite)` bzw. `Rundgang.FensterSchliessen(w)`
(`tests/Trendo.App.Tests/Rundgang.cs`). Jede Seite öffnet ein eigenes Fenster, Trendo schließt keines still – ohne die Hilfe wird ein
Rundgang quadratisch langsam (gemessen: dieselbe Seite 0,17 s am Anfang, 6,1 s nach 180 Seiten).
