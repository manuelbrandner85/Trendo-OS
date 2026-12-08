# T-0825a Programme – Bericht

Zweig `claude/T-0825a-entwickeln`, Basis `f817b6a02` (0.9.141). Nicht nach main, kein Merge, kein Release.

## Anforderungen je Studio

| Desktop-Programme (`desktopapp-programm`) | Stand |
|---|---|
| Fenster-Designer: ziehen, ausrichten, Eigenschaften, Ränder, Menüs, Tastenkürzel, Tab-Reihenfolge | erfüllt |
| Verhalten als Wenn und Dann und als eigener C#-Code, Werte merken, mehrere Fenster | erfüllt |
| Vorlagen Notizen, Liste mit Suche, Rechner, Bildbetrachter | erfüllt, jede als EXE gebaut und sichtbar gestartet |
| Vorschau, Bauen und Starten, Sprung zum Fehler | erfüllt |
| Export als C#/Avalonia-Projekt und EXE, Prüfung von Kontrast, Beschriftung, Tastatur | erfüllt |

| Installer bauen (`installer-programm`) | Stand |
|---|---|
| Programmordner, Name, Version, Symbol, Startmenü, Entfernen, Updates, ohne Admin | erfüllt |
| Lizenztext | **teilweise**: nur im Inno-Setup-Projekt |
| Setup mit vpk, portables ZIP mit Prüfsummen | erfüllt, Setup gebaut und Inhalt geprüft, nicht installiert |
| Inno-Setup-Skript | **teilweise**: erzeugt, nicht übersetzt (Inno Setup fehlt auf dem PC) |
| Prüfung: fehlende Dateien, Geheimnisse, Benutzerpfade, Version, Größe, Signatur | erfüllt |

| Kommandozeilen-Programme (`kommandozeile-programm`) | Stand |
|---|---|
| Befehle, Unterbefehle, Angaben mit Typ, Vorgabe und Prüfung; Hilfe und Exitcodes | erfüllt |
| C#, Python und Rust mit gleichem Verhalten | erfüllt, Vergleichstest in allen drei Sprachen echt gelaufen |
| Probelauf mit Ausgabe, Fehlerkanal, Exitcode, Zeitlimit; Testfälle | erfüllt |
| Tab-Vervollständigung PowerShell und Bash, Anleitung, Projekt und Programm | erfüllt |

| Plugins & Add-ons bauen (`addon-programm`) | Stand |
|---|---|
| Ziele Blender, Godot, VS Code und Obsidian | erfüllt |
| Regeln je Ziel mit Quelle und Datum, Prüfung der Angaben, Versionsbereich | erfüllt |
| Beispiele, die etwas tun, installierbares Paket je Ziel | erfüllt |
| Echte Prüfung mit eigenem Fenster und Profil | Blender 5.2.3, Godot 4.7.2 und VS Code 1.143.1 erfüllt; Obsidian **nur gegen eine nachgebaute Schnittstelle** |

Je Studio 14 bis 16 Katalogfunktionen, KI-Aktion, Studiobild, Katalogeintrag 0.9.142, Ampel grün.

## Tests (gezielt, kein Volltest)
- Kern, eigene Klassen: 57 grün, 4 übersprungen (sichtbare Starts, getrennt gelaufen). Einzeln in `reports/T-0825a/logs/ergebnis.txt`.
- App, eigene Klassen: 36 grün, 4 übersprungen (Echtläufe der KI, getrennt gelaufen).
- Kern, gezielter Filter am Ende: 602 Tests, 594 grün, 8 übersprungen, 0 rot.
- App, 26 Nachbarklassen: 327 Tests, 2 rot (`ProgramCatalog_Ui`, `UebersichtEinfach_Ui`). Nach Katalog und Liste 6 von 6 grün.
- App, Claude-Brücke, Rechtekern, Exportziele und Nachbarn: 156 Tests, 1 rot (Export-Wächter kannte die neuen Exporte nicht). Danach 12 von 12 grün.
- Die beiden großen App-Läufe liefen vor den letzten Korrekturen (Kinderprofil, Dateidialoge). Danach liefen die eigenen Klassen, der Kernfilter und die betroffenen Wächter.

## Echte Läufe
- Desktop: vier Vorlagen als EXE (48 MB), sichtbare Fenster, Selbsttest gut. Nach der letzten Änderung wiederholt, 6 von 6.
- Add-ons: Godot 12 s, VS Code mit installiertem VSIX 6 s, Blender 12 s, jeweils eigener Prozess und eigenes Profil.
- Lokale KI qwen3:14b: Kommandozeile 118 s, Installer 28 s, Add-on 41 s, Desktop 29 s (`reports/T-0825a/echtlauf-lokale-ki-*.md`).

## Sicherheit
Alle gemeldeten Befunde sind nachvollzogen und behoben, keiner abgelehnt.

| Befund | Stufe | Ergebnis |
|---|---|---|
| Freitext in der csproj wird von MSBuild ausgewertet | Hoch | nachgestellt, maskiert |
| Leerer Pfad: Prüfung und Lauf verschieden | Hoch | in drei Sprachen nachgestellt, behoben |
| Ordnergrenze nur vorhergesagt | Hoch | setzt jetzt das gestartete Programm durch |
| Fingerabdruck ohne `aktivAufruf` | Hoch | nachgestellt, behoben |
| Hilfetext durch Ausführen, Option `help` | Hoch | Hilfe führt nichts mehr aus |
| NUL im Argument | Hoch | nachgestellt, wird abgelehnt |
| Lücke zwischen Prüfung an der Kopie und Start | Mittel | Grenze gilt zur Laufzeit |
| „Eigenes Projekt“ im Zweifel offen | Mittel | eigen ist nur, was in Trendo entstand |
| PowerShell-Anführungszeichen ‘ ’ ‚ ‛ | Mittel | nachgestellt, maskiert |
| Namen von Testdateien außerhalb des Ordners | Mittel | beim Einlesen abgelehnt |
| Herkunft geht bei „vorher“, „nachher“, „behalten“ verloren | Mittel | nachgestellt, behoben |

Selbst gefunden:
- Dieselbe Herkunftslücke in der KI-Vorschau und in Claudes Arbeitsdatei: behoben, mit Rot-Nachweis.
- Claude konnte Add-ons mit eigenem Code starten: gesperrt, mit Rot-Nachweis.
- **Kinderprofil:** Die vier Studios prüften es nicht. Jetzt baut, startet und exportiert ein Kind keine Programme und vertraut keinem fremden Projekt. Entwerfen geht. Mit Rot-Nachweis.
- vpk-Antwortdatei `@datei`, Zeilenverbindung und `%` im Inno-Skript: behoben, mit Tests.
- Programmordner ändert sich während des Baus: behoben, ohne eigenen Test.
- Dateidialoge der erzeugten Programme lagen in Trendos Quelltext und verletzten den Rechtekern-Wächter. Sie stehen jetzt in `Dialoge.cs.txt`, das nur im erzeugten Programm mitgebaut wird. Der Wächter ist unverändert.

Bekannte Grenze: Ein fremdes Dokument kann die Sofort-Probe viel Speicher kosten lassen, aber erst nach einem Klick.

## Geänderte Wächterlisten
- `T0813ExportZieleUiTests.cs`: Sechs Exporte laufen dort nach „Projekt vertrauen“. Sieben, die echte Bauwerkzeuge brauchen, stehen mit Begründung unter „von Hand“.
- `einfach-vorher-ausgeblendet.txt`: 32 Einträge für die neuen Studios.

## Rot-Nachweise (`reports/T-0825a/logs/rot/`)
`sicherheit.txt`, `herkunft.txt`, `kinderprofil.txt`, `addon-eigener-code.txt`, `cli-drei-sprachen-erster-lauf.txt`, `desktop-vorschau-feld.txt`, `doppelter-schluessel.txt`, `installer-neuerungen.txt`.

## Quellen und Lizenzen
- Vorbild-Analysen mit Quellen in `docs/claude/vorbilder/`: `desktopapp-visualstudio-qt.md`, `installer-inno-velopack.md`, `konsole-click-typer-clap.md`, `addon-yeoman-blender.md`. Lazarus, Inno Setup, Advanced Installer, Click, Typer und Yeoman sind allgemeines Fachwissen, nicht nachgesehen.
- Erzeugte Desktop-Programme nutzen Avalonia (MIT). Studiobilder: FLUX.2 [klein] 4B (Apache-2.0), lokal erzeugt.

## Bilder
`reports/T-0825a/bilder/`, 40 Bilder, je Ansicht 1600 × 1000 und 1100 × 700, Prüfsummen in `SHA256SUMS`. Einige 1100er-Bilder der drei älteren Studios sind nicht einzeln angesehen.

## Katalog
Nur die vier eigenen Einträge und Ordner übernommen, Kopfzeile 168 Programme in 125 Studios, Version von Hand auf 0.9.142.

## Rust
Rust ist eine Ausgabesprache der Kommandozeilen-Programme, Trendo selbst bleibt C#. Der Test führt `cargo fmt --check`, `cargo clippy -D warnings` und `cargo test` über erzeugte Projekte aus, alles grün. Beim Testprojekt „alles-drin“ ist `fmt` wegen überlanger Zeilen ausgelassen.

## Ehrlich
- Das Setup wurde nicht installiert. Setups und EXE sind nicht signiert, SmartScreen warnt.
- Datei öffnen und speichern in den erzeugten Desktop-Programmen ist gebaut, die Dialoge hat niemand angeklickt. Ein kaputtes Bild beim Blättern ist ungetestet.
- Desktop-Programme haben kein eigenes Symbol, keine Tabelle und keine Reiter. Die Vorschau öffnet keine Dateien und führt keinen eigenen Code aus.
- Add-ons nutzen keine fremden Pakete. Ihre Tastenkürzel sind nicht echt gedrückt.
- Nichts wird veröffentlicht.
- Beim Zusammenführen mit b und c müssen Zähl-Tests und Kopfzeile von `KATALOG.md` angepasst werden.

## Vorschlag für die Neuerungen (0.9.142)
- **Desktop-Programme:** Fenster zeichnen, Verhalten mit Wenn und Dann festlegen, ausprobieren und als EXE mitnehmen.
- **Installer bauen:** Aus einem Programmordner wird ein Setup ohne Administrator, dazu ein portables ZIP und Update-Dateien.
- **Kommandozeilen-Programme:** Befehle zusammenstellen, testen und als C#, Python oder Rust mitnehmen.
- **Plugins & Add-ons bauen:** Erweiterungen für Blender, Godot, VS Code und Obsidian.
- **Ehrlich:** Setups sind nicht signiert, Windows warnt beim Start. Obsidian-Add-ons sind nicht in Obsidian selbst geprüft.
