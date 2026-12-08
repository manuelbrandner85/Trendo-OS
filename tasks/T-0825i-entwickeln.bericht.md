# T-0825i Etappe Entwickeln – Bericht

Zweig `claude/T-0825i-entwickeln`, Basis `f817b6a02` (0.9.141). Nicht nach main, kein Release, kein Volltest.

## 1 Zusammenführung

| Paket | Stand | Dateien mit Konflikt |
|---|---|---|
| d Exporte, Abgleich, Sicherung, Meldungsfeld | `f971462de` | keine |
| a Desktop, Installer, Kommandozeile, Add-ons | `bc74f48e5` | 6 |
| b Android, TV & Uhr, Browser-Erweiterungen | `39dc98335` | 24 |
| c Server, Spiele-Server, Chatbots, Dokumentation | `9bcf5a97a` | 27 |

Fast alle Konflikte waren Ergänzungen an derselben Stelle: Studiolisten, Symbole, KI-Wissen, Katalog, Zähler. Beide Seiten sind übernommen. Inhaltlich zusammengeführt wurden `ProgramShell` und `DreiD` (Meldungsfeld, Hintergrundarbeit) und `ProgramDocument` (Herkunft).

Nachgezählt: 175 Programme in 132 Studios (Katalog), 133 Einträge und 159 Aktionen (Fähigkeiten-Matrix), 113 Studios in der Übersicht, davon 13 in „Entwickeln“.

## 2 Roter Test auf main

`T0815Einzelaktionen.Keine_Aktion_offen` suchte die alte Signatur von `BridgeControlGuard`. Der Wächter ist seit T-0824m synchron und lehnt weiter als Erstes ab. Der Test prüft jetzt die neue Form und zusätzlich, dass „klicken“ den Wächter vor dem Druck aufruft. Eine wirklich offene Aktion gab es nicht.

## 3 Vertrauen, Fingerabdruck, Kinderprofil

- Alle elf Studios nutzen dieselbe Prüfung in `MainWindow.Entwickeln.cs`. Eigen ist nur, was über „Neu“ in Trendo entstand. Öffnen, Einlesen, KI-Antwort, Arbeitsdatei, Rückgängig und Inhaltswechsel machen nichts Fremdes zu etwas Eigenem.
- Der Fingerabdruck umfasst alles außer einer festen Liste von Ansichtsfeldern. Gestartet wird der geprüfte Stand.
- Die Befunde aus Paket a sind auch in b und c nachgeprüft.
- Kinder entwerfen in allen Studios, bauen und starten aber nichts. Android, TV und Uhr, Erweiterungen, Server und Spiele-Server verhalten sich jetzt wie die Studios aus Paket a.

## 4 Claude

Claude arbeitet in den elf Studios wie in „Spiele bauen“ und „Code“: Eigene Projekte baut und startet er selbst, auch mit eigenem Code. Geändert sind nur die Listen dieser Studios, nicht der Rechtekern. Lokale KIs zeigen weiter eine Vorschau.

Gesperrt für jede KI: fremden Projekten vertrauen, Roh-Angaben im Server-Plan, Ports ins Netz, Geheimnisse, Container und Daten löschen, Veröffentlichen, Installieren auf Geräten. Spielernamen (CSV) exportiert nur die Person.

**Bitte entscheiden:** Zwei erste Schritte bleiben bei der Person, weil sie Größeres aus dem Internet holen.
- Jeden neuen oder geänderten Server-Plan startet sie einmal selbst. Danach startet und stoppt Claude genau diesen Stand.
- Das erste Laden der Android-Bauteile durch Gradle.

## 5 Pixel-Spiele mit Bestenliste

- Ab Werk aus. Dann ist die HTML-Datei wie bisher ohne Netzzugriff, mit derselben Content-Security-Policy.
- Eingeschaltet spricht die Seite nur mit dem eigenen Server. Ein Befehl legt das Spiel unter eigenem Namen in `www`, ersetzt nichts und öffnet die Adresse.
- Echter Durchlauf in Edge mit leerem Profil auf 127.0.0.1: mit der Tastatur gespielt, Punkte gemeldet, Liste stimmt. Ohne Server läuft das Spiel weiter und sagt es.
- Vergleichsläufe mit Godot 4.7.1 und Edge: siehe „Tests“.
- Beim Prüfen gefunden: Der Rollbalken lag über dem unteren Rand der Karte und fing dort Klicks ab. Er hat jetzt eigenen Platz.

## 6 Exporte

`T0825iEntwickeln_Ui.Zweimal` exportiert in allen elf Studios jeden Export zweimal, als Person und als Claude, mit echtem dotnet und vpk. Jedes Mal entsteht eine neue Datei, keine vorhandene ändert sich (`reports/T-0825i/exporte/`). Das deckt auch die Einträge ab, die in `T0813ExportZieleUiTests` unter „von Hand“ stehen.

## 7 Kleine Reste

| Rest | Jetzt |
|---|---|
| „Abbrechen“ im kleinen Fenster | Ist der Knopf neben dem Fortschritt nicht ganz zu sehen, steht er links im Programmkopf |
| Emoji im PDF | Trendo liest die Schrift und nennt fehlende Zeichen vor dem Export |
| Sofort-Probe fremder Dokumente | Textmenge begrenzt, große Dateien werden gar nicht gelesen, verständliche Meldung |
| Lizenztext bei vpk | Das schnelle Setup zeigt ihn nicht. Das Studio sagt es und legt `LIZENZ.txt` bei. `--instLicense` gilt laut Beschreibung von vpk nur für MSI und Pakete, nicht ausprobiert |
| Meldungsfeld | Windows: neben den Menüs, GNOME: Mitte der Kopfleiste, Mac: Statusleiste, jeweils sobald die Dokumentzeile nicht reicht |

## 8 Sicherung

„Nur Geändertes neu speichern“ ist bei neuen Sicherungen aus. Test: `T0825iReste_Ui.Sparsam_aus`.

## Rot-Nachweise (`reports/T-0825i/rot/`)

- `t0815-alte-signatur.log`: Test aus Punkt 2 vor der Anpassung
- `t0825c-neustart-echte-uhr.log`: Ein Test aus Paket c hing an der echten Uhrzeit, behoben
- `reste-ohne-korrektur.log`: ohne die Korrekturen aus Punkt 7 sind 8 von 11 rot
- `hauptlauf-1-kern.log`, `hauptlauf-1-app.log`: erster Hauptlauf mit 1 und 3 roten Tests. Drei davon waren fehlende Einträge in Wächterlisten, einer der Rollbalken aus Punkt 5

## Tests

Rohlogs: `reports/T-0825i/logs/`. Alle Läufe nach der letzten Codeänderung (`dbff4c78b`).

| Lauf | Ergebnis | Log |
|---|---|---|
| Release-Build | 0 Fehler, 287 Warnungen | `build-release.txt` |
| Kern, gezielter Filter | 1914 Tests: 1895 grün, 0 rot, 19 übersprungen | `kern.txt` |
| Godot 4.7.1 und Edge echt, samt Vergleich Studio, HTML und Godot | 161 Tests: 161 grün | `echt-godot-browser.txt` |
| App, 213 Klassen | 1427 Tests: 1390 grün, **1 rot**, 36 übersprungen | `app-hauptlauf.txt` |
| Klasse des roten Tests, fünfmal wiederholt | je 5 von 5 grün | `godot-wiederholung.txt` |

- **Der rote Test** ist `GameFree_Ui.Godot_real_from_ui` (Spiele bauen). Godot 4.7.2 stürzte beim Import mit einer Zugriffsverletzung ab (Exitcode -1073741819). Im ersten Hauptlauf und in allen fünf Wiederholungen lief er durch. Der Godot-Teil von „Spiele bauen“ ist in dieser Etappe nicht geändert. Die Ursache des Absturzes ist nicht geklärt.
- Übersprungen im Kern: 6 Godot- und Browserläufe (im eigenen Lauf grün), 4 sichtbare Starts aus Paket a, 2 Ablagen für den GitHub-Bau und den Linter, 2 Messungen, dazu Claude echt, arduino-cli, LibreOffice, Belege T-0782 und das Auslesen dieses PCs. Alle brauchen eine eigene Umgebungsvariable.
- Übersprungen in der App: fast alle sind Echtläufe mit lokaler KI oder Claude-Abo, dazu je einer für LibreOffice-Dateien und „nur für den echten Bau“. Der Grund steht jeweils im Log.

## Geänderte Testerwartungen

- `T0825aAddonUiTests`, `T0825aDesktopUiTests`, `T0825bErweiterungUiTests`: Claude startet eigene Projekte, vorher nur die Person
- `T0825cServerUiTests`: Eigene Pläne warnen nach dem Wiederöffnen nicht mehr, fremde schon. Claude stoppt und aktualisiert
- `T0825cSpielserverUiTests`: Claude startet den eigenen Server. Die Testuhr gilt schon beim Laden
- `T0815EinzelaktionenTests`: siehe Punkt 2
- `T0808PlattenWaechterTests`: vier Methoden mit Grund als intern eingetragen. Sie löschen nur eigene Zwischendateien und ersetzen nichts
- `T0813ExportZieleUiTests`: Bestenliste und Lasttest brauchen einen laufenden Server und stehen unter „von Hand“ mit Verweis auf `Zweimal`
- `einfach-vorher-ausgeblendet.txt`: eine Zeile für den Haken „Bestenliste“. In „Einfach“ ist die ganze Spalte zu, der Befehl steht im Menü „Spiel“

## Bilder

`reports/T-0825i/bilder/`, 22 Bilder, alle angesehen, keine echten Namen, Prüfsummen in `SHA256SUMS`. Auf den Meldungsbildern in Windows, Mac und GNOME reicht die Dokumentzeile noch. Den Ausweichplatz dort belegt `T0825iReste_Ui.Meldung`. Ebenso ist auf `abbrechen-klein` der Knopf neben dem Fortschritt zu sehen; den Ersatzknopf im Kopf belegt der Test.

## Ehrlich

- Kein Volltest, kein echtes Docker oder Podman, keine echten Handys, Fernseher oder Uhren. Firefox nur per Linter, Obsidian nur nachgebaut, Inno-Skript nicht übersetzt, Setup nicht installiert und nicht signiert.
- Die Echtläufe der lokalen KI und von Claude sind hier nicht wiederholt. Die Brücke ist mit nachgestellten Claude-Aufrufen geprüft.
- In sehr kleinen Fenstern (unter etwa 820 × 440) mit Knopfleiste überlagern sich Programmteile. „Abbrechen“ bleibt sichtbar.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Etappe Entwickeln (T-0825i)
- Verwendete Sprachen: C#, JavaScript für die Bestenliste im Spiel
- Rust eingesetzt: NEIN in Trendo. Rust ist Ausgabesprache der Kommandozeilen-Programme
- Rust-Komponenten: keine. Die Tests führen cargo über erzeugte Projekte aus
- Grund der Sprachwahl: bestehende C#-Programmhülle, kein Leistungsengpass
- Durchgeführte Tests: siehe „Tests“
- Gemessene Verbesserungen: keine
- Offene Probleme: siehe „Ehrlich“ und die Entscheidung in Punkt 4
