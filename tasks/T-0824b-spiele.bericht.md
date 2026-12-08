# T-0824b – 3D: Materialien & Texturen, Figuren & Animation, Architektur-Rundgang (Ziel 0.9.141)

Zweig `claude/T-0824b-spiele`, Basis 3604e1e01 (0.9.140). Stand 08.12.2026.

## Anforderungen je Studio

Vollständige Tabellen mit Prüfung: `docs/spec/kataloge/STUDIO-MATERIAL-01_KATALOG.md`, `STUDIO-CHARACTER-01_KATALOG.md`, `STUDIO-ARCHTOUR-01_KATALOG.md`. Vorbild-Analysen (Clean-Room): `docs/claude/vorbilder/materialien-substance.md`, `figuren-cascadeur.md`, `rundgang-twinmotion.md`.

### Materialien & Texturen (`STUDIO-MATERIAL-01`, `material-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| MT-01 bis 05 | Schichten, nahtlose Kachel in Zentimetern, alle Karten, Normalen für OpenGL und DirectX, Prüfung | erfüllt |
| MT-06 | Foto entzerren, Licht angleichen, nahtlos machen | erfüllt, Höhe und Rauheit sind geschätzt |
| MT-07 | Kartensatz einlesen | erfüllt |
| MT-08/09 | Vorschau, fotoreales Bild mit Blender | erfüllt, echter Lauf |
| MT-10 | PNG-Satz, GLB, Blender, Unreal, Godot | erfüllt; Unreal und Godot nicht echt geöffnet |
| MT-11 | KI legt eine Schicht an | erfüllt, echter Lauf |

### Figuren & Animation (`STUDIO-CHARACTER-01`, `figuren-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| FG-01 | GLB direkt, FBX und DAE über assimp | erfüllt; FBX und DAE nur mit Ersatz geprüft |
| FG-02/03 | Skelett erkennen, zuordnen, prüfen | erfüllt |
| FG-04 bis 06 | Griffe, Winkel, Gelenkgrenzen, Schwerpunkt, Zeitleiste, Kurven | erfüllt |
| FG-07 bis 09 | Stehen, Gehen, Laufen, Sitzen, Springen; Ablauf; am Platz oder vorwärts | erfüllt |
| FG-10/11 | BVH und GLB übertragen, in Schlüsselbilder umwandeln | erfüllt |
| FG-12 | GLB, Blender, Unreal, Godot mit Lizenz; Mixamo-Figuren gesperrt | erfüllt; Unreal und Godot nicht echt geöffnet |
| FG-13/14 | Bild mit Blender; KI legt eine Bewegung an | erfüllt, echte Läufe |

### Architektur-Rundgang (`STUDIO-ARCHTOUR-01`, `rundgang-programm`)

| Nr | Funktion | Stand |
|---|---|---|
| RG-01 | Grundriss aus „Wohnung planen“ als Kopie | erfüllt |
| RG-02 bis 05 | Gehen, Augenhöhe, Kollision, Türen, Treppe | erfüllt |
| RG-06 bis 08 | Sonne nach Datum, Zeit, Ort und Norden; Lampen; Boden und Wandfarbe | erfüllt |
| RG-09/10 | Kamerapunkte, Kamerafahrt, Ansichten als Bild | erfüllt |
| RG-11/12 | Bild und Video mit Blender und FFmpeg, Fortschritt, Abbruch | erfüllt, echte Läufe |
| RG-13/14 | GLB und HTML ohne Internet | erfüllt, HTML im Browser angesehen |
| RG-15 | KI legt einen Kamerapunkt an | erfüllt, echter Lauf |

## Sicherheit

- **GLB-Speichergrenze (Zusatz 1):** Befund bestätigt. Jeder Verweis kopierte neu, Reihen ohne `bufferView` belegten Speicher ohne Daten. Jetzt zählt jede Reihe, jedes Bild und jedes Netz vor dem Anlegen gegen 512 MB je Datei. Mehrfache Verweise teilen sich ein Feld. Reihen ohne Daten werden immer abgelehnt, auch bei Punkten und Indizes. Grenzen: 256 Bilder, 256 Skelette, 1.000 Gelenke, 20.000 Teile, 200.000 Kurven, 3 Millionen Einträge in der Beschreibung.
- **Gleiches Muster in anderen Lesern des Pakets, behoben:**
  - GLB-Bilder: Größen werden vor dem Entpacken addiert, höchstens eine Milliarde Bildpunkte; große Bilder nacheinander; entpackt zusammen höchstens 512 MB.
  - BVH: Der Text wird Wort für Wort gelesen statt ganz zerlegt. Höchstens 3.000 Kanäle.
  - Kartensatz: Karten werden beim Einlesen auf 4.096 Bildpunkte verkleinert, mehr rechnet das Studio nicht. Vorher lagen bis zu 200 MB je Karte im Speicher.
- **Nicht geändert:** Das Vorschaumodell in „Materialien“ liest der vorhandene `Mesh3D`-Leser. Er hat schon eine eigene Grenze (2 GB).
- **KI-Sicht (Zusatz 2):** Befund bestätigt. Alle drei Studios bauen die KI-Sicht jetzt aus festen Feldern statt aus einer gekürzten Kopie. Namen von Bewegungen, Schichten, Figuren, Dateien, Kamerapunkten und Projekten sowie Kennungen fehlen. Gelenk-, Netz- und Materialnamen standen nicht im Dokument, außer in der Gelenkzuordnung; die fehlt ebenfalls. Räume mit üblichem Namen behalten ihn, andere heißen „Raum“ mit Nummer.
- **Folge davon:** Alle drei Studios haben jetzt `KiNurSicht`. Claude bekommt keine Arbeitsdatei mit Rohdaten, und Speichern und Exporte macht dort nur die Person.
- **Rest:** Liest Claude über die Brücke die sichtbare Seite (`seite_lesen`, `bild_ansehen`), stehen dort weiter die Namen, die auf dem Bildschirm zu sehen sind. Das gilt für alle Programme außerhalb der Liste privater Seiten.
- Importe löst nur die Person aus, geprüft über die echte Brücke. Das Hintergrundbild eines übernommenen Grundrisses fällt weg, weil es einen Dateipfad enthält.

## Quellen und Lizenzen (Abruf 08.12.2026)

- **Metallfarben:** physicallybased.info, CC0.
- **Beispielfigur:** MakeHuman-Daten, CC0, Einzelheiten in `THIRD_PARTY.md`.
- **Sonnenstand:** Formeln nach Meeus, geprüft mit Meeus Beispiel 25.a und dem NREL-Beispiel SPA (17.10.2003).
- **Möbel, Oberflächen, Blender-Skripte:** eigener Code.

## Tests

Pflichtrunde ohne Volltest, Beleg `reports/T-0824b/logs/endlauf.txt`:

- **App:** 45 Klassen, 387 Tests: 385 grün, 1 übersprungen, 1 rot (`ProgramCatalog_Ui`, weil der neue Katalog noch nicht eingebaut war).
- **Kern:** 727 Tests: 725 grün, 1 übersprungen, 1 rot (Prüfsumme, weil der Beleg noch nicht geschrieben war).
- **Nach dem Katalog-Lauf:** App 7 von 7 (`ProgramCatalog_Ui`, `StudioOrder_Ui`, `StudioFolds_Ui`, `StudioImagesTests`), Kern 168 von 168, darin der Beleg-Test. Ampel grün (90) für alle drei Programme.
- In einem früheren Sammellauf mit umgebogenem Temp-Ordner fielen zusätzlich die Python-Vorlage und die LibreOffice-Umwandlung durch. Mit normalem Temp-Ordner sind beide grün.
- **Eigene Klassen:** `T0824b_Material`, `T0824b_Figur`, `T0824b_Rundgang` (Kern) und `T0824bDreiD_Ui` (App). Der Echtlauf mit lokaler KI ist im Sammellauf übersprungen und einzeln bestanden.

Rot-Nachweise in `reports/T-0824b/rot/` (Fehler jeweils absichtlich eingebaut, danach zurückgesetzt):
- `material-naht.txt`: Kachel nicht mehr nahtlos.
- `figur-fuesse.txt`: Beim Hinsetzen fehlt die Rückwärtskinematik der Beine.
- `rundgang-tuer.txt`: Geschlossene Türen halten nicht mehr auf.
- `glb-speicher.txt`: GLB ohne Speichergrenze (Zusatz 1).
- `ki-sicht.txt`: fremder Bewegungsname in der KI-Sicht (Zusatz 2).

Echtläufe:
- **Lokale KI:** `reports/T-0824b/logs/echtlauf-lokale-ki.md`, qwen3:14b über Ollama, alle drei Studios bestanden. Drei frühere Läufe waren rot:
  - Im ersten hängte das Modell `dokument.setzen` an. Das behebt ein klarer Hinweis an die KI.
  - In den beiden nächsten kam beim Rundgang die Rückfrage nach dem Raum, ohne dass die KI gefragt wurde. Aufträge unter acht Wörtern beantwortet der Regel-Planer von Trendo. Das ist das vorhandene Verhalten aller Programme; der Test nutzt jetzt einen längeren Auftrag.
- **Blender mit Fenster, Cycles, OptiX:** Material 29 s, Figur 51 s, Rundgang 104 s (1920 × 1200, 768 Samples), Kamerafahrt 75 Bilder in 1280 × 720. Dasselbe Skript, das Trendo im Hintergrund startet.
- **HTML-Rundgang:** im Browser geöffnet, keine Konsolenfehler.

Reality Check der Blender-Bilder: Material und Rundgang wirken glaubwürdig echt. Die Figur ist ruhig ausgeleuchtet und steht richtig, Haut und Kleidung sind aber als 3D zu erkennen.

## Rust-Prüfung

Gemessen in C#: Material 2048 in 240 bis 700 ms, 4096 in 0,8 bis 1,9 s, Spitze 717 MB. Rundgang-Aufbau 30 bis 185 ms, Vorschaubild 85 bis 190 ms, GLB etwa 100 ms, HTML etwa 0,5 s. Das lange Rechnen macht Blender auf der Grafikkarte. Rust brächte hier keinen spürbaren Vorteil. Rust eingesetzt: nein.

## Bilder

Alle unter `reports/T-0824b/bilder/`, alle angesehen. SHA-256 (Anfang):

| Bild | SHA-256 |
|---|---|
| `figur-bewegung-1100.png` | 07574c25abe68725 |
| `figur-haltung-1600.png` | 9cc6e296c2dce145 |
| `figur-sitzen-cycles.png` | 177a8fae3b6e37af |
| `material-schichten-1100.png` | c9b1c76f71b17227 |
| `material-schichten-1600.png` | 8f0d194fbf8de641 |
| `material-ziegelwand-cycles.png` | 9176f0643e011114 |
| `rundgang-fahrt-cycles.mp4` | 5576e56260078848 |
| `rundgang-gehen-1600.png` | 67ebbdb3082dd33a |
| `rundgang-licht-1100.png` | d7a07f7d8bd90860 |
| `rundgang-wohnzimmer-cycles.png` | dbaba53000f893ef |

## Ehrliche Reste

- FBX und DAE sind nur mit Ersatz geprüft, nicht mit echtem assimp-Lauf. Unreal- und Godot-Pakete wurden nicht in den Programmen geöffnet.
- Figuren: kein automatisches Rigging, keine Mimik, keine Stoffsimulation. Das Figurenbild ist nicht ganz fotoreal.
- Rundgang: Vorschau und HTML mit vereinfachtem Licht, Dachschrägen gerade, draußen nur Garten mit Hecke, keine VR.
- Die Kamerafahrt im Beleg nutzt einen von Hand gesetzten Kameraweg, nicht den aus dem Programm.
- Durch `KiNurSicht` speichert und exportiert Claude in diesen drei Studios nichts.
- `seite_lesen` und `bild_ansehen` zeigen Claude weiter, was auf dem Bildschirm steht, auch fremde Namen.
- Der `Mesh3D`-Leser ist unverändert und hat seine eigene Grenze von 2 GB.

## Zusammenführung: Zähler addieren

| Stelle | vorher | jetzt |
|---|---|---|
| `PromptBarTests` (`ById.Count`) | 117 | 120 |
| `StudioFoldsUiTests`, zwei Stellen | 95 | 98 |
| `PromptActionTests` (`adapters.Count`) | 141 | 144 |
| `PromptActionTests` (`Partial`) | 112 | 115 |
| `Tests.cs` QA-015, Name und Zahl | 117 | 120 |
| `KATALOG.md` Programme / Studios | 157 / 114 | 160 / 117 |

Dazu je drei Einträge in `studio-capability-matrix.md`, `requirements.yaml`, `katalog.json` und `KATALOG.md`, 41 Zeilen in `einfach-vorher-ausgeblendet.txt` und vier Zeilen in `T0813ExportZieleUiTests`.

## Neuerungen-Vorschlag 0.9.141

- **Materialien & Texturen:** Baue Ziegel, Holz, Stoff oder Metall aus Schichten oder aus einem eigenen Foto. Trendo macht die Fläche nahtlos und gibt alle Karten für Blender, Unreal und Godot aus.
- **Figuren & Animation:** Lade eine Figur mit Skelett, stelle ihre Haltung ein und lass sie gehen, laufen, sitzen oder springen. Fremde Bewegungen lassen sich übertragen.
- **Architektur-Rundgang:** Geh durch deine geplante Wohnung, mit Türen, Treppen und echtem Sonnenstand. Bilder und Kamerafahrten rechnet Blender, der Rundgang läuft auch als einzelne Datei im Browser.
- **Ehrlich:** Für fotoreale Bilder braucht Trendo Blender. Die Vorschau zeigt vereinfachtes Licht. Figuren brauchen schon ein Skelett, und FBX ist noch nicht mit echten Dateien geprüft.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0824b
- Verwendete Sprachen: C# (Avalonia), Python für Blender, JavaScript mit WebGL im HTML-Rundgang
- Rust eingesetzt: NEIN
- Grund der Sprachwahl: gleiche Hülle wie alle Programme; Rechenzeiten gemessen und kurz genug
- Durchgeführte Tests: siehe „Tests“, kein Volltest
- Gemessene Verbesserungen: GLB-Dateien können nicht mehr als 512 MB belegen; sonst neue Studios
- Offene Probleme: siehe „Ehrliche Reste“
