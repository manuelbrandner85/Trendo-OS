# Tests und Releases auf GitHub (T-0831)

Seit T-0831 prüft und veröffentlicht GitHub Trendo OS. Der PC baut und testet dafür nichts mehr.

## Tests – `.github/workflows/tests.yml`

- **Wann:** bei jedem Push auf `main` und `claude/**`, bei jedem Pull Request, von Hand („Run workflow“) und als erster Schritt jedes Releases. Ein neuer Push auf denselben Zweig bricht den alten Lauf ab.
- **Ablauf:**
  1. **Bau** einmal im Release-Modus (`dotnet build Trendo.sln -c Release`). Danach ist die Liste aller App-Testklassen fest.
  2. Danach laufen nebeneinander: **Kern-Tests**, **API-Tests**, **Paket-Tests** und die **App-Tests in 12 Gruppen**. Die Gruppen kommen aus `tools/volltest.sh --gruppe K -n 12 --eigener-rechner`, verteilt nach den gemessenen Klassenzeiten in `tools/testzeiten-app.tsv`. Weil jede Gruppe auf einem eigenen Rechner läuft, gibt es dort keine seriell-Einheit, und große xUnit-Sammlungen (z. B. „Claude“) dürfen auf mehrere Gruppen verteilt werden. In jeder Gruppe laufen ihre Klassen weiter nacheinander. Auf dem PC bleibt `tools/volltest.sh` ohne diese Option unverändert.
  3. Der **Abschluss** (`tools/ci_zusammenfassung.py`) prüft alles zusammen und schreibt eine deutsche Übersicht in die Zusammenfassung des Laufs.
- **Rot ist der Lauf bei:** einem roten Test, einem fehlenden Teil, einem Teil ohne ausgeführten Test, einer App-Testklasse ohne Ergebnis (Klassenverlust), weniger Kern-/API-Ergebnissen als in der Testliste und einem Test, der ohne Grund übersprungen wurde.
- **Die Übersicht zeigt:** bestanden, rot und übersprungen je Teil. Dazu die Liste **„Braucht den PC“**: Tests, die ein Programm, ein Gerät oder Prüfdaten brauchen, die es auf dem GitHub-Rechner nicht gibt (z. B. LibreOffice, FFmpeg, Blender, Ollama). Diese Tests sind auf GitHub **nicht geprüft**. Die Liste ist der Arbeitszettel für einen gezielten Lauf am PC (`tools/gezielt.sh`). Außerdem gibt es eine Liste der Echtläufe, die auch am PC nur laufen, wenn man sie einschaltet.
- **Umgebung:** Windows Server 2025 (kostenloser Standard-Runner), .NET SDK 10.0.405 und Python 3.12 in fester Version. Dazu deutsche Ländereinstellungen und die Zeitzone Mitteleuropa wie auf dem PC und dieselben 32 GB Arbeitsspeicher aus Sicht von .NET (`DOTNET_GCTotalPhysicalMemory`). Diese freien Programme sind fest eingerichtet, jeweils mit Prüfsumme: FFmpeg 9.0.2 (wie am PC), qpdf 12.4.2 (aus Trendos Katalog) und Bambu Studio 02.09.02.65. Alle Actions sind auf eine feste Commit-Nummer gepinnt (`.github/actions/testumgebung`).
- **„Braucht den PC“ markieren:** Ein Test, der auf dem GitHub-Rechner aus Umgebungsgründen keine Aussage liefern kann, ruft `BrauchtDenPc.Wenn("Grund")` (App-Tests) oder `Ueberspringen.AufGitHubBrauchtDenPc("Grund")` (Kern-Tests) auf. Gründe sind z. B. kein echter Bildschirm oder eine geteilte virtuelle CPU. Nur wenn `TRENDO_TESTRECHNER=github-runner` gesetzt ist, meldet der Test dann „übersprungen“. Am PC läuft er unverändert mit denselben Grenzen. Grenzen lockern oder Tests abschalten ist nicht erlaubt.
- **Ergebnisse:** Die TRX-Dateien liegen 7 Tage als Artefakt `testergebnisse-trx` am Lauf.
- **Rechte:** nur `contents: read`. Es gibt keine eigenen Geheimnisse.

## Release – `.github/workflows/release.yml`

- Läuft nur **von Hand** und nur **von `main`**. Eingabe ist die Version, z. B. `0.9.153`.
- Zuerst laufen **alle Tests** von oben für genau diesen Stand. Gebaut wird nur, wenn sie grün sind.
- Danach prüft der Ablauf dasselbe wie das alte lokale Skript:
  - Die Version steht in `src/Trendo.App/Trendo.App.csproj`.
  - `installer/neuerungen/<V>.md` gibt es. Diese Datei ist der Release-Text.
  - `src/Trendo.App/Assets/ki/modelle` ist leer.
  - Der Stand ist genau `origin/main`, und Tag und Release gibt es noch nicht.
  - Die Sicherheitsprüfung der Pakete läuft (`scripts/vuln_scan.sh`).
- Dann baut der Ablauf das Setup mit `installer/build-setup.sh` (vpk 1.2.161) und prüft, dass `git status` leer bleibt.
- Veröffentlicht wird über den eingebauten `GITHUB_TOKEN` (nur `contents: write`):
  - Name „Trendo OS <V> (unsigniert)“, Tag `v<V>` auf genau diesen Stand, kein Entwurf, keine Vorabversion.
  - 7 Dateien: `TrendoOS-Setup.exe`, `TrendoOS-<V>-full.nupkg`, `releases.win.json`, `RELEASES`, `assets.win.json`, `SHA256SUMS.txt`, `TrendoOS-win-Portable.zip`.
- Zum Schluss prüft der Ablauf, ob es genau 7 Dateien sind und der Tag stimmt. Er lädt Setup und Portable frisch aus dem Release und vergleicht ihre SHA-256 mit `SHA256SUMS.txt`.
- **Nicht** enthalten: Linux-Abbild (eigener Ablauf `trendo-os-abbild.yml`, bleibt unverändert), KI-Modelle, Codesignatur. QA-017 und QA-019 bleiben offen.

## Release vom PC auslösen – `tools/release-ausloesen.sh`

```bash
bash tools/release-ausloesen.sh 0.9.153
```

- Holt den Zugang aus dem in Git gespeicherten Credential (`git credential fill`). Der Zugang wird nie angezeigt und nie gespeichert.
- Löst `release.yml` aus, nennt den Link zum Lauf und fragt höchstens jede Minute nach dem Stand. Nach 150 Minuten hört es auf zu warten; mit `--max-minuten` lässt sich das ändern.
- Ist der Lauf grün, lädt das Skript `TrendoOS-Setup.exe` aus dem Release und prüft die SHA-256 gegen `SHA256SUMS.txt`. Dann legt es die Datei als „Trend OS Setup.exe“ auf den Desktop: erst als `.neu`, dann umbenannt. Mit `--ohne-desktop` lädt es nichts herunter.
- Ein Release braucht wie bisher das ausdrückliche OK pro Release.

## Kosten

Das Repo ist öffentlich. Standard-Runner sind dafür kostenlos. Es werden keine größeren Runner und keine bezahlten Dienste genutzt.
