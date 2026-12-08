# T-0825b – Geräte & Browser: Android-Apps, TV- & Uhr-Apps, Browser-Erweiterungen (Ziel 0.9.142)

Zweig `claude/T-0825b-entwickeln`, Basis f817b6a02 (0.9.141). Stand 08.12.2026.

Alle drei Studios sind gebaut. Die zwölf Android-, Fernseher- und Uhr-Vorlagen hat GitHub mit dem echten Android-SDK gebaut, getestet und mit Lint geprüft. Die Erweiterungen liefen echt in Edge 158 und Chrome 159, unsichtbar und mit leerem Profil. Kein Android-Gerät, kein Fernseher, keine Uhr und kein Firefox wurden benutzt.

## Anforderungen je Studio

Tabellen mit Prüfung und Test: `docs/spec/kataloge/STUDIO-ANDROID-01_KATALOG.md`, `STUDIO-TVWATCH-01_KATALOG.md`, `STUDIO-BROWSEREXT-01_KATALOG.md`. Vorbild-Analysen (Clean-Room): `docs/claude/vorbilder/android-apps-kodular-androidstudio.md` und `browser-erweiterungen-wxt-plasmo.md`.

### Android-Apps (`android-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| AN-01 | Bildschirme aus elf Teilen, klicken, ziehen, Tasten | erfüllt |
| AN-02 | Vorschau in Gerätegrößen, hell und dunkel, Schrift bis 200 % | erfüllt |
| AN-03 | Mehrere Seiten mit Zurück | erfüllt |
| AN-04 | Regeln aus Wenn, Falls und Dann, als Satz lesbar | erfüllt |
| AN-05 | Werte und Listen, auf dem Gerät gemerkt | erfüllt |
| AN-06 | Ausprobieren im Studio | erfüllt, 300 zufällige Apps in C# und JavaScript gleich |
| AN-07 | Fünf Vorlagen | erfüllt |
| AN-08 | Kotlin-Projekt mit Gradle-Wrapper, Test und GitHub-Ablauf | erfüllt, echter Bau bei GitHub |
| AN-09 | Web-App, läuft ohne Internet | erfüllt, echter Browser |
| AN-10 | Angaben, Rechte, Store-Checkliste | erfüllt |
| AN-11 | Test-App (APK) auf dem PC bauen | nur mit ersetztem Gradle geprüft, hier fehlt das SDK |
| AN-12 | Eigene Bilder mit Herkunft, ohne Aufnahmeort | erfüllt |
| AN-13 | KI fügt einen Knopf hinzu, Claude baut mit | erfüllt, echter Lauf der lokalen KI |

### TV- & Uhr-Apps (`tvuhr-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| TU-01 | Fernseher nur mit Steuerkreuz, Fokus immer sichtbar | erfüllt |
| TU-02 | Fokusweg mit Nummern, Prüfung auf Sackgassen | erfüllt |
| TU-03 | Randabstand und Schrift für drei Meter | erfüllt |
| TU-04 | Uhr rund, groß rund und eckig, Tippziele ab 48 dp | erfüllt |
| TU-05 | Krone rollt die Seite | erfüllt, nur im Studio |
| TU-06 | Sieben Vorlagen, im Studio bedienbar | erfüllt |
| TU-07 | Eigene Bilder im Bilderrahmen | erfüllt |
| TU-08 | Kotlin-Projekt für Android TV und Wear OS | erfüllt, echter Bau bei GitHub |
| TU-09 | Web-App für den TV-Browser | erfüllt, Browser auf dem PC |
| TU-10 | KI fügt einen Knopf hinzu, Claude baut mit | erfüllt, echter Lauf der lokalen KI |

### Browser-Erweiterungen (`erweiterung-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| EW-01 | Manifest V3 für Chrome, Edge und Firefox | erfüllt, Firefox nur mit Mozillas Linter geprüft |
| EW-02 | Text ersetzen, hervorheben, ausblenden, leichter lesen | erfüllt, Vorschau gleich Browser |
| EW-03 | Seite merken, Notiz zur Seite | erfüllt |
| EW-04 | Kleines Fenster, Seitenleiste, Einstellungen | erfüllt, als Seite im Browser geöffnet |
| EW-05 | Rechtsklick-Menü und Tastenkürzel | Menü im Browser angelegt, Klick darauf und Tastenkürzel nicht ausgeführt |
| EW-06 | Rechte-Ampel mit Begründung, Warnung bei allen Seiten | erfüllt |
| EW-07 | Eigener Code mit grober Prüfung | erfüllt |
| EW-08 | Testseite im Studio | erfüllt |
| EW-09 | Echter Lauf in Edge und Chrome mit leerem Profil | unsichtbar echt, der sichtbare Start nur mit Ersatz |
| EW-10 | ZIP je Browser, Ordner, Store-Checkliste | erfüllt |
| EW-11 | KI fügt einen Baustein hinzu, Claude baut mit | erfüllt, echter Lauf der lokalen KI |

## Echte Läufe

- **GitHub mit echtem Android-SDK:** 12 von 12 Vorlagen grün (Test, Lint, APK): https://github.com/manuelbrandner85/Trendo-OS/actions/runs/48073228628. Zwei rote Läufe davor. Zahlen in `reports/T-0825b/logs/github-bau.txt`.
- **Eine Lint-Regel ist unterdrückt:** `GestureBackNavigation`, nur an `onBackPressed`. Ab Android 13 läuft „Zurück“ über den neuen Weg, die Methode ist für Android 8 bis 12. Lint erkennt das ohne AndroidX nicht. Je Vorlage bleiben 5 oder 6 Warnungen.
- **Edge 158 und Chrome 159:** sechs Läufe mit Vorlagen, dazu ein Verhaltenstest (Pausieren, neue Inhalte, Eingabefelder, Merkliste, Skriptfehler).
- **Startparameter:** Chrome nimmt `--load-extension` nicht mehr an. Trendo lädt die Testkopie über `Extensions.loadUnpacked`.
- **Firefox-Ausgabe:** addons-linter 10.17.0, fünf Vorlagen, 0 Fehler, je 1 Warnung (`reports/T-0825b/logs/firefox-linter.txt`).
- **Lokale KI qwen3:14b:** alle drei Studios bestanden (`reports/T-0825b/logs/echtlauf-lokale-ki-*.md`). Bei den Erweiterungen schlug der erste Lauf fehl, weil die KI zwei sinnvolle Felder mitschickte. Trendo nimmt sie jetzt an.

Der Prüf-Workflow ist wieder aus dem Zweig entfernt. Kopie: `tasks/T-0825b-android-workflow.yml.txt`.

## Sicherheit

- **Fremde Projekte:** Alles von der Platte Geladene gilt als fremd, bis die Person zustimmt. Der Fingerabdruck geht über den ganzen Plan. Gestartet oder gebaut wird genau der bestätigte Stand.
- **Maskierung:** Kotlin, Android-XML, JSON, HTML und JavaScript mit Anführungszeichen, `${}`, `</script>`, Umlauten und Emoji geprüft. Keine Freitexte in Gradle-Dateien.
- **Erweiterungen:** Keine Bausteine für Anmeldungen, Verlauf oder Werbung. Claude darf „alle Seiten“ nicht einschalten und nur Code ohne Fund einbauen. Die Codeprüfung sucht Muster und lässt sich umgehen. Das steht auch im Programm.
- **Browser:** immer ein eigenes leeres Profil, Testseite nur auf 127.0.0.1, der Prozess endet mit Abbruch oder Schließen.

## Tests

Gezielte Läufe, kein Volltest.

| Lauf | Tests | bestanden | übersprungen | rot |
|---|---|---|---|---|
| App, eigene Klassen und Wächter | 370 | 365 | 4 | 1, danach behoben |
| App, Erweiterungen nach geschärftem Test | 13 | 12 | 1 | 0 |
| Kern, eigene Klassen und Wächter | 505 | 504 | 1 | 0 |
| App nach dem Katalog: eigene Klassen, Katalog, Befehlszeile, Einklappen | 43 | 39 | 4 | 0 |
| Kern nach dem Katalog: eigene Klassen, T0771, T0777, Vorbilder, Belege, QA-015 | 111 | 110 | 1 | 0 |

Der rote Test: Der Programmkatalog kannte die drei neuen Programme noch nicht. Übersprungen sind die Läufe mit lokaler KI und das Ablegen für Bau und Linter. Sie liefen einzeln.

Rot-Nachweise:

- `reports/T-0825b/rot/fremdes-projekt.txt`: Gilt jedes Projekt als eigenes, schlagen die Tests in Android-Apps und Browser-Erweiterungen an.
- `reports/T-0825b/rot/erweiterung-browser.txt`: Ein Fehler beim Ersetzen fiel zuerst nicht auf. Der Test ist geschärft und schlägt jetzt an.
- TV- und Uhr-Vorlagen: GitHub-Lauf 48070956445 war rot (Lint), siehe `github-bau.txt`.

## Quellen und Lizenzen

- Eigener Code. In jedem Kotlin-Projekt liegt der Gradle-Wrapper 9.6.0 (Apache-2.0, Eintrag in `THIRD_PARTY.md`).
- Studiobilder und drei Beispielfotos: FLUX.2 klein 4B, lokal erzeugt.
- addons-linter (MPL-2.0) war nur Testwerkzeug und ist nicht im Repo.

## Bilder

32 Bilder unter `reports/T-0825b/bilder/`, jede Ansicht in 1600×1000 und 1100×700, alle angesehen. Prüfsummen in `SHA256SUMS`.

## Ehrliche Reste

- Keine App lief auf einem echten Gerät oder Emulator. Einen signierten Store-Bau gab es nicht.
- „Test-App bauen (APK)“ lief nie mit echtem Gradle auf einem PC.
- Firefox: kein echter Lauf.
- Seitenleiste, Rechtsklick-Eintrag und Tastenkürzel wurden im Browser nicht von Hand bedient.
- In einem kleinen, nicht maximierten Fenster mit eingeschalteter Knopfleiste kann „Abbrechen“ neben der Fortschrittsanzeige aus dem Bild rutschen. Die Knopfleiste ist ab Werk aus. Im Menü geht „abbrechen“ immer.
- Die Android-Projekte haben je eine Testmethode: Sie vergleicht die Regeln mit dem Studio.

## Rust-Prüfung

Alles läuft in C# ohne spürbare Wartezeit. Die langen Schritte sind Gradle und Browser, daran ändert Rust nichts. Rust eingesetzt: nein.

## Zusammenführung: Zähler addieren

| Stelle | vorher | jetzt |
|---|---|---|
| `PromptBarTests` | 124 | 127 |
| `StudioFoldsUiTests` (zweimal) | 102 | 105 |
| `PromptActionTests` Adapter | 148 | 151 |
| `PromptActionTests` Partial | 119 | 122 |
| `Tests.cs` QA-015 (zweimal) | 124 | 127 |
| `studio-capability-matrix.md` | 122 / 148 | 125 / 151 |

Dazu je drei Einträge in `requirements.yaml`, `katalog.json`, `KATALOG.md` und `STUDIOBILDER.json` sowie 30 Zeilen in `einfach-vorher-ausgeblendet.txt`. `WebsitePreview` ist jetzt `partial`.

## Neuerungen-Vorschlag 0.9.142

- **Android-Apps:** Klick eine App zusammen, probier sie sofort aus und gib sie als Web-App oder als Projekt für Android Studio weiter.
- **TV- & Uhr-Apps:** Bau Apps für Fernseher und Uhr. Trendo prüft, ob du mit der Fernbedienung überall hinkommst.
- **Browser-Erweiterungen:** Tausch Wörter aus, blende Störendes aus oder heft Notizen an Webseiten. Eine Ampel zeigt, was die Erweiterung darf.
- **Ehrlich:** Auf echten Handys, Fernsehern und Uhren ist noch nichts getestet, ebenso wenig in Firefox. Für eine fertige Android-App brauchst du das Android-SDK oder ein GitHub-Konto. Veröffentlichen machst du selbst.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0825b
- Verwendete Sprachen: C# (Avalonia), Kotlin für die Android-Projekte, JavaScript, HTML und CSS für Web-Apps und Erweiterungen
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: gleiche Hülle wie alle Programme, Zielplattformen verlangen Kotlin und JavaScript
- Durchgeführte Tests: siehe „Tests“, kein Volltest
- Gemessene Verbesserungen: keine, es sind neue Studios
- Offene Probleme: siehe „Ehrliche Reste“
