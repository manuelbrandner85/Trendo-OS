# T-0824a – Spiele zum Bauen: Pixel-Spiele, Mods für eigene Spiele (Ziel 0.9.141)

Zweig `claude/T-0824a-spiele`, Basis 3604e1e01 (0.9.140). Stand 08.12.2026.

Beide Studios sind gebaut. Jede Spielvorlage wurde im Test bis zum Ziel und bis zur Niederlage gespielt. HTML-Datei und Godot-Projekt liefen gegen das Studio, Schritt für Schritt gleich. Ein echter Controller wurde nicht getestet.

## Anforderungen je Studio

Tabellen mit Prüfung: `docs/spec/kataloge/STUDIO-PIXELGAME-01_KATALOG.md` und `STUDIO-MODS-01_KATALOG.md`. Vorbild-Analysen (Clean-Room): `docs/claude/vorbilder/pixelspiele-pico8.md` und `mods-modorganizer.md`.

### Pixel-Spiele (`STUDIO-PIXELGAME-01`, `pixelspiel-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| PG-01 | Zeichnen mit sieben Werkzeugen, Spiegel, Drehen, Maus und Tastatur | erfüllt |
| PG-02 | Palette, Ebenen, Einzelbilder, Zwiebelhaut, Vorschau | erfüllt |
| PG-03 | Kachelkarte mit zwei Schichten, Kollision und Größe | erfüllt |
| PG-04 | Figuren mit Verhalten, Leben, Tempo, Schuss und Plätzen auf der Karte | erfüllt |
| PG-05 | Regeln aus Wenn und Dann, als Satz lesbar | erfüllt |
| PG-06 | Vorlagen Jump ’n’ Run, Abenteuer von oben, Weltraum, leeres Spiel | erfüllt |
| PG-07 | Sofort spielen mit Tastatur und Controller | erfüllt, Controller nur mit Ersatz |
| PG-08 | Feste Zeitschritte: gleiche Eingaben, gleicher Verlauf | erfüllt |
| PG-09 | „Ist es schaffbar?“ mit Vorspielen des Wegs | erfüllt |
| PG-10 | Eine HTML-Datei ohne Internet | erfüllt, echter Lauf in Edge |
| PG-11 | Godot-Projekt, „In Godot spielen“ | erfüllt, Projekt echt in Godot 4.7.1 gelaufen; der Knopf nur mit Ersatz |
| PG-12 | Bilderbogen als PNG mit JSON | erfüllt |
| PG-13 | PNG und Tiled-Karten einlesen, immer als neuer Teil | erfüllt |
| PG-14 | KI fügt eine Regel hinzu, mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |

### Mods für eigene Spiele (`STUDIO-MODS-01`, `mods-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| MO-01 | Eigenes Spiel wählen, sehen was sich ändern lässt | erfüllt, bei „Spiele bauen“ nur Browserspiele |
| MO-02 | Name, Version, Beschreibung, Autor, Lizenz | erfüllt |
| MO-03 | Werte und Figuren direkt ändern | erfüllt |
| MO-04 | Arbeitskopie im Ursprungsprogramm, Unterschiede übernehmen | erfüllt |
| MO-05 | Bild durch PNG ersetzen, Quelle und Lizenz Pflicht | erfüllt |
| MO-06 | Vergleich mit dem Original in Worten und Bildern | erfüllt |
| MO-07 | Ladereihenfolge, ein- und ausschalten | erfüllt |
| MO-08 | Überschneidungen je Inhalt, Gewinner wählbar | erfüllt |
| MO-09 | Abhängigkeiten mit Version, ordnen, Kreise melden | erfüllt |
| MO-10 | Paket mit Inhaltsverzeichnis, Prüfsummen und Lizenzliste | erfüllt |
| MO-11 | Feindliche Pakete abweisen, fremde Mods kommen ausgeschaltet an | erfüllt |
| MO-12 | Mit Mods spielen | erfüllt, bei „Spiele bauen“ ohne eigene Bilder in der Vorschau |
| MO-13 | Spiel mit eingebauten Mods als HTML oder ZIP, Original bytegleich | erfüllt |
| MO-14 | KI ändert einen Wert im Mod, mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |

## Durchgespielt

| Vorlage | Ziel nach | verloren nach |
|---|---|---|
| Jump ’n’ Run (2 Level) | 34 s | 6 s |
| Abenteuer von oben (2 Level) | 32 s | 59 s |
| Weltraum (2 Level) | 127 s | 34 s |
| Leeres Spiel (1 Level) | 4 s | kann nicht verloren werden, es gibt keine Gefahr |

Vergleich mit dem Studio (`reports/T-0824a/logs/pixel-vergleichslauf.txt`):

- **Code der HTML-Datei in Node:** sechs Spiele mit Sieg, Niederlage und Zufallstasten, jeder Schritt und das letzte Bild gleich.
- **HTML-Datei in echtem Edge (ohne Fenster):** die drei Vorlagen mit 2067, 1953 und 7637 Schritten gleich.
- **Godot 4.7.1 (sichtbar, eigener Prozess):** sechs Spiele Schritt für Schritt gleich, 0 abweichende Bildpunkte im letzten Bild.

## Sicherheit

- **Mod-Pakete:** Erlaubt sind nur das Inhaltsverzeichnis, die Lizenzliste, JSON-Daten und PNG-Bilder. Gelesen wird nur im Arbeitsspeicher, auf die Platte kommt nichts. Bilder werden neu gepackt.
- **Grenzen:** 20 MB gepackt, 40 MB entpackt, 4 MB je Datei, 2 MB je Bild, 302 Dateien, JSON-Tiefe 16, SHA-256 je Datei.
- **Getestet:** Pfade nach außen, Programme, ZIP-Bombe, falsche Summen, Riesenbilder, doppelte und unbekannte Angaben, 400 zufällig beschädigte Pakete.
- **Mixamo:** Ein Mod-Paket kann keine Modell- oder Animationsdateien enthalten.
- **Nur die Person:** PNG, Tiled-Karten und Mod-Pakete einlesen und Godot starten lösen weder die KI noch Claude aus, geprüft über die echte Brücke. Godot startet nicht im Kinderprofil.

## Tests

Gezielte Läufe, kein Volltest.

| Lauf | Tests | bestanden | übersprungen | rot |
|---|---|---|---|---|
| Kern `T0824aPixelTests` (mit echtem Edge und Godot 4.7.1) | 36 | 36 | 0 | 0 |
| Kern `T0824aModsTests` | 28 | 28 | 0 | 0 |
| App, eigene Klasse und alle Wächter | 512 | 504 | 6 | 2, danach behoben |
| App nach der Korrektur: eigene Klasse, tote Knöpfe, Dichte, Programmkopf, Übersicht | 149 | 148 | 1 | 0 |
| App nach dem Katalog: Katalog, Befehlszeile, Studiobilder, Einklappen, Reihenfolge | 18 | 18 | 0 | 0 |
| Kern, Wächterlauf | 434 | 430 | 3 | 1, danach behoben |
| Kern nach dem Katalog: T0824a, T0771, Katalog, NoFixedUser, QA-015, Belege | 208 | 202 | 6 | 0 |
| Kern, Prüfsummen der Belege: Evidence, T0777 | 16 | 16 | 0 | 0 |

Die drei roten Tests: Im leeren Mods-Dokument war der goldene Hauptknopf falsch gesetzt (`ProgramHeadDesign_Ui`). Zweimal fehlten die neuen Programme noch im Katalog (`ProgramCatalog_Ui`, T-0771 N-b). Die beiden Wächterläufe wurden danach nicht noch einmal ganz wiederholt, nur die betroffenen Klassen. Der übersprungene Test der eigenen App-Klasse ist der echte KI-Lauf, er lief getrennt und bestand.

Rot-Nachweise:

- `reports/T-0824a/rot/pixel-html-gegenprobe.txt`: Mit einer absichtlich um 1 veränderten Zufallskonstante in `spiel.js` schlägt der Vergleich ab Schritt 120 an (danach zurückgesetzt). Die drei Vorlagen bleiben dabei grün, weil sie keinen Zufall nutzen. Deshalb gibt es die Vergleichsspiele „alles“.
- `reports/T-0824a/rot/mods-kern-erstlauf.txt`: Ein doppelter Schlüssel in einem feindlichen Paket kam als Systemfehler an. Jetzt wird das Paket mit einem klaren Satz abgelehnt.

Echter Lauf der lokalen KI (`reports/T-0824a/logs/echtlauf-lokale-ki.md`): qwen3:14b über Ollama, beide Studios bestanden (23 s und 17 s).

## Quellen und Lizenzen

- Alle Spielgrafiken, Level und Texte der Vorlagen sind für Trendo neu entstanden. Es gibt keine fremden Dateien und keine neuen Bibliotheken, deshalb keinen neuen Eintrag in `THIRD_PARTY.md`.
- Die Studiobilder `STUDIO-PIXELGAME-01.jpg` und `STUDIO-MODS-01.jpg` stammen aus FLUX.2 klein 4B, lokal erzeugt.
- Herkunft und Lizenz eingelesener Bilder wandern in HTML, Godot-Projekt, Bilderbogen und Mod-Paket mit.
- Quellen der Vorbild-Recherche mit Abrufdatum stehen in den beiden Vorbild-Analysen.

## Rust-Prüfung

Gemessen in C#: Die Suche nach dem Weg durch die längste Vorlage (Weltraum, 7637 Schritte) dauert rund 3 s, alle anderen unter 1 s. Das Spiel selbst läuft mit 60 Schritten je Sekunde. Rust brächte hier keinen spürbaren Vorteil. Rust eingesetzt: nein.

## Bilder

Alle unter `reports/T-0824a/bilder/`, alle angesehen. SHA-256 vollständig in `reports/T-0824a/bilder/SHA256SUMS`:

| Bild | SHA-256 (Anfang) |
|---|---|
| `mods-0-mods-1100.png` | `f753db80b5b61b0d` |
| `mods-0-mods-1600.png` | `2f6676320df545d5` |
| `mods-1-inhalt-1100.png` | `5b534179e9a3fbc6` |
| `mods-1-inhalt-1600.png` | `18de854eb21cf3a9` |
| `mods-2-pruefen-1100.png` | `76a577ef2e41b47e` |
| `mods-2-pruefen-1600.png` | `3853acc878d21acc` |
| `mods-3-spielen-1100.png` | `a86a2fa24d4901e7` |
| `mods-3-spielen-1600.png` | `f95e7a9b5b319170` |
| `mods-einfach-1100.png` | `c6c02f6b0f92b8f4` |
| `mods-spielwahl-1100.png` | `b3717a1dc4896bd2` |
| `pixel-0-zeichnen-1100.png` | `de662960731e09ed` |
| `pixel-0-zeichnen-1600.png` | `bc295494586fa727` |
| `pixel-1-karte-1100.png` | `df71c666d3e632fc` |
| `pixel-1-karte-1600.png` | `6b58431ac03c7a7a` |
| `pixel-2-figuren-1100.png` | `ba1a69b86f156545` |
| `pixel-2-figuren-1600.png` | `0a70f2d49e494710` |
| `pixel-3-regeln-1100.png` | `50de679e8b750f46` |
| `pixel-3-regeln-1600.png` | `cbe482da3a8b9757` |
| `pixel-4-spielen-1100.png` | `01dff6783f357e8d` |
| `pixel-4-spielen-1600.png` | `db107cb76ec76387` |
| `pixel-einfach-1100.png` | `3cac890943bec3dc` |
| `spiel-abenteuer-verloren.png` | `bff679a083507ca4` |
| `spiel-abenteuer-ziel.png` | `1a1e837faed14157` |
| `spiel-godot-huepfen.png` | `a85200e9a92c26af` |
| `spiel-huepfen-verloren.png` | `da9d7fe25fefe2e0` |
| `spiel-huepfen-ziel.png` | `dc6f6ceadc07b289` |
| `spiel-weltraum-verloren.png` | `fa1954b6cbe83e32` |
| `spiel-weltraum-ziel.png` | `5d7017d0970030b8` |

## Ehrliche Reste

**Pixel-Spiele**
- Kein echter Controller getestet, nur ein Ersatz.
- Im Studio und in Godot läuft das Spiel ohne Ton, die HTML-Datei hat einfache Töne. `spielklang.json` aus Paket c ist noch nicht angebunden, das macht die Zusammenführung.
- „In Godot spielen“ lief über die Oberfläche nur mit Ersatz. Das erzeugte Projekt selbst lief echt.
- „Kein Weg gefunden“ bei „Ist es schaffbar?“ heißt nicht sicher unlösbar. So steht es auch im Programm.
- Mit eingeschalteter Knopfleiste in einem kleinen Fenster wird die Zeichenfläche sehr klein. Die Knopfleiste ist ab Werk aus.

**Mods**
- Aus „Spiele bauen“ gehen nur Browserspiele, mit Leveln, Bildern und Werten. Regeln, Texte, Töne und Animationen bleiben wie im Original. Schlange, Mauerbrecher und Hüpfspiel haben nur Werte.
- Ein Mod löscht nichts aus dem Spiel. Welches Bild die Spielfigur benutzt, kann er nicht umstellen, nur das Bild selbst ändern.
- Die Kennung eines Spiels aus „Spiele bauen“ hängt an Titel und Spielart. Nach dem Umbenennen passen alte Pakete nicht mehr.
- Es gilt immer eine ganze Fassung je Inhalt. Zwei Änderungen am selben Level werden nicht gemischt.

**Beide**
- Kurze KI-Aufträge unter acht Wörtern beantwortet Trendo wie in allen Programmen mit einer Rückfrage statt mit der KI.

## Zusammenführung: Zähler addieren

| Stelle | vorher | jetzt |
|---|---|---|
| `PromptBarTests` | 117 | 119 |
| `StudioFoldsUiTests` (zweimal) | 95 | 97 |
| `PromptActionTests` Adapter | 141 | 143 |
| `PromptActionTests` Partial | 112 | 114 |
| `Tests.cs` QA-015 (zweimal) | 117 | 119 |

Dazu kommen je zwei Einträge in `studio-capability-matrix.md`, `requirements.yaml`, `katalog.json`, `KATALOG.md` und `STUDIOBILDER.json` sowie 19 Zeilen in `einfach-vorher-ausgeblendet.txt`. `MainWindow.ProgramRun` ist jetzt `internal` statt `private`, weil die Tests es brauchen.

## Neuerungen-Vorschlag 0.9.141

- **Pixel-Spiele:** Zeichne Figuren, male Level und klick Regeln zusammen. Du spielst sofort im Studio und gibst das Spiel als eine Datei weiter, die ohne Internet läuft.
- **Mods für eigene Spiele:** Verändere deine eigenen Spiele mit Mods, ordne sie, spiel sie zur Probe und gib sie als Paket weiter. Das Original bleibt, wie es ist.
- **Ehrlich:** Im Studio laufen Pixel-Spiele noch ohne Ton. Controller sind eingebaut, aber noch nicht mit einem echten Gerät geprüft. Mods gehen für Pixel-Spiele und Browserspiele aus „Spiele bauen“, nicht für Unreal, Unity oder fremde Spiele.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0824a
- Verwendete Sprachen: C# (Avalonia), JavaScript für die HTML-Datei, GDScript für das Godot-Projekt
- Rust eingesetzt: NEIN
- Grund der Sprachwahl: gleiche Hülle wie alle Programme, Geschwindigkeit gemessen und ausreichend
- Durchgeführte Tests: siehe „Tests“, kein Volltest
- Gemessene Verbesserungen: keine, es sind neue Studios
- Offene Probleme: siehe „Ehrliche Reste“
