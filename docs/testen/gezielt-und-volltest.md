# Testen: gezielt zwischendurch, Volltest am Schluss (T-0817)

## Gezielt: `tools/gezielt.sh <basis-commit>`

Führt nur die Tests aus, die eine Änderung betrifft. Basis ist meist der Commit, von dem der Zweig abging (z. B. `origin/main`).

```bash
tools/gezielt.sh origin/main               # bauen, betroffene Tests laufen lassen
tools/gezielt.sh origin/main --nur-liste   # nur zeigen, welche Klassen warum dran wären
tools/gezielt.sh origin/main --ohne-bau -n 4 -o "$TEMP/mein-lauf"
```

So findet das Skript die Testklassen (`tools/gezielt.py`):

| geändert | betroffene Tests |
|---|---|
| Testdatei mit Tests | alle Testklassen darin |
| Hilfsdatei der Tests (z. B. `ButtonProbe.cs`, `Rundgang.cs`) | jede Testdatei, die einen ihrer Typnamen nennt |
| C#-Datei unter `src/` | jede Testdatei, die einen dort erklärten Typ nennt; bei Teildateien (`MainWindow.Cad.cs`) zusätzlich ihre öffentlichen Mitglieder (ab 6 Zeichen) und der Namensteil: `Cad` als Wort und Testdateien, die mit `Cad` beginnen |
| andere Datei unter `src/` (axaml, json …) | Testdateien, die den Dateinamen nennen |
| `*.csproj`, `*.props`, `*.targets`, `*.sln`, `global.json` | nur Hinweis „Volltest empfohlen“ |
| gelöschte Datei, Testdaten (nicht `.cs`) unter `tests/` | nur Hinweis (nicht sicher abbildbar) |
| immer | Python-Pakettests `tests/claude_handoff` (Sekunden) und die Wächter `T0777*`, `NoFixedUser*`, `RechteKern*`, `T0813SchreibWaechter`, `T0813ZustimmungAbdeckung`, `T0814Vorfrage_Ui`, `T0815Einzelaktionen` |

Exitcode: 0 grün, 1 rot, 3 grün, aber eingeschränkt (ein Hinweis empfiehlt den Volltest). Rot ist auch: ein Filter, der in Kern/API
keinen Test trifft (leere TRX), ein Wächter ohne Tests, keine Pakettests gelaufen.
`<ORDNER>/grund.txt` nennt je Klasse den Grund; `app-ohne-tests.txt` die gewählten Klassen ohne eigene Tests (Hilfsklassen). „HINWEIS: keine Testdatei nennt einen ihrer Namen“ heißt: vermutlich fehlt ein Test.
Grenze: Die Abbildung arbeitet mit Namen, nicht mit einem Aufrufgraphen. Wirkt eine Änderung nur über Umwege (Zeichenketten, Reflexion,
gemeinsame Hilfen ohne Typnamen im Test), fehlt die Klasse in der Auswahl – darum am Schluss der Volltest.

## Volltest: `tools/volltest.sh`

```bash
tools/volltest.sh                 # bauen, dann Kern, API, Paket und App-Tests (5 Gruppen) parallel
tools/volltest.sh -n 6 -t 4       # 6 App-Gruppen, je höchstens 4 parallele Testsammlungen
tools/volltest.sh --ohne-bau --nur-app --klassen "DeadButtonTests PathPickAuditTests" -n 2   # Probelauf
```

- Gebaut wird einmal (`dotnet build Trendo.sln -c Release`); alle Testläufe danach mit `--no-build --no-restore` bzw. direkt das Testprogramm.
- App-Tests: Das Skript holt alle Klassen (`Trendo.App.Tests.exe -list classes`) und verteilt sie nach gemessener Dauer
  (`tools/testzeiten-app.tsv`) gleichmäßig auf N Prozesse: längste Einheit zuerst in die leichteste Gruppe. Klassen derselben
  xUnit-`[Collection]` bleiben zusammen. Klassen aus `tools/testgruppen-seriell.txt` (feste Namen in `%TEMP%`, fester Port,
  Blick auf die Prozessliste, mpv) kommen alle in dieselbe Gruppe – sie laufen also untereinander genau wie vor der Aufteilung.
  Neue Klasse mit so einer Ressource: dort eintragen.
- Warum Prozesse und nicht mehr Threads: Alle Oberflächentests (`[AvaloniaFact]`) eines Prozesses laufen nacheinander auf dem einen
  Oberflächen-Thread. Mehr Tempo gibt es nur mit mehreren Prozessen.
- Ergebnis im Ordner (Standard `$TEMP/trendo-volltest-<Zeit>`): `zusammenfassung.txt` (eine für alles), alle `*.trx`, Protokolle,
  `cpu.txt` (Auslastung alle 5 s) und `testzeiten-app.tsv` (neu gemessen). Nach einem grünen Volltest diese Datei nach
  `tools/testzeiten-app.tsv` kopieren, dann verteilt der nächste Lauf genauer.
- Exitcode 0 nur bei GRÜN; rot, sobald irgendeine Gruppe rot ist (auch Error/Timeout/Aborted), abstürzt (keine TRX), keinen
  einzigen Test ausgeführt hat oder Kern/API/Paket rot sind. Alte Ergebnisse im Ordner werden zu Beginn entfernt.

## Rundgänge über alle Seiten

Tests, die nacheinander viele Seiten öffnen, nutzen `Rundgang.Zeige(w, seite)` bzw. `Rundgang.FensterSchliessen(w)`
(`tests/Trendo.App.Tests/Rundgang.cs`). Jede Seite öffnet ein eigenes Fenster, Trendo schließt keines still – ohne die Hilfe wird ein
Rundgang quadratisch langsam (gemessen: dieselbe Seite 0,17 s am Anfang, 6,1 s nach 180 Seiten).
