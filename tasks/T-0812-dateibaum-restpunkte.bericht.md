# Bericht T-0812: Dateibaum Restpunkte – Rahmen neben dem Namen, Strg+Umschalt-Bereich, Grenze 800, Fokus-Restfälle

**Branch:** `claude/T-0812-dateibaum-restpunkte` (Basis main 0.9.129 = cb5f43c6e), eigene Kopie in `%TEMP%\trendo-auftrag-T-0812`.
**Auftrag:** Die offenen Grenzen aus dem T-0811-Bericht schließen. Alle Schutzwege aus T-0809 bis T-0811 (RealPath/Junction-Schutz, `CtWriteGuard`, `CtBusyWith`, Zustimmung über `PlattenKnoepfe`, `KiStepGuarded`) bleiben; T-0812 ändert Auswahl, Fokus und Meldungen, nichts auf der Platte.

## Was war (Beleg)
- T-0811-Bericht, Grenzen: „Der Rahmen beginnt nur im freien Bereich unter den Einträgen – in einem langen Baum also erst am Ende.“ „Strg+Umschalt+Pfeil (Bereich dazu nehmen) gibt es nicht.“ „Bereich nach Namen markiert nur, was der Baum zeigt, sonst kommt eine Meldung“ – die Meldung nannte die Grenze nicht, und im Code-Editor war sie für Claude gar nicht lesbar (weder in `klicken` noch in `seite_lesen`). „Code mit KI“ zeigte über 800 Einträgen den falschen Hinweis „… im Code-Editor alle“ – der Code-Editor zeigt ebenfalls nur 800.
- Fokus-Restfälle aus der T-0811-Gegenprüfung: H-a (wechselt Claude in ein anderes Dokument, kam der gemerkte Fokus über den Namen im gleichnamigen Feld des neuen Dokuments an), H-b (klickte die Person während Claudes Schritt, z. B. beim Warten auf Zustimmung, in ein anderes Feld, setzte die Rückgabe den Fokus auf das alte Feld zurück), H-c (wurde der Baum durch Claudes Klick neu gezeichnet, verlor die Person den Tastaturfokus im Baum).
- Neue Tests (Endstand) auf main: App **8 von 9 rot** (`reports/T-0812/app-rot-vorher.txt`; grün war nur die Abgrenzung `Beside_name_versus_click_drag_expand_rename`, die bewusst bestehendes Verhalten sichert); Kern nicht übersetzbar, 22 Fehler (`RangeAdd`, `RangeShown`, `LimitText`, `BesideName` fehlen – `reports/T-0812/kern-rot-vorher.txt`). Eigener Arbeitsbaum auf cb5f43c6e, nur die endgültigen Testdateien dazu.

## Was ist jetzt
### Punkt 1 – Rahmen rechts neben dem Namen
- Drücken im freien Bereich rechts neben dem Namen eines Eintrags (mehr als 8 px hinter dem Namensende, innerhalb der Zeile, nicht auf Bildlaufleiste, Textfeld oder fremdem Knopf) beginnt einen Rahmen – auch mitten in einem langen Baum. Kern: `CodeTreeAuswahl.BesideName`.
- Erst ab 4 px Bewegung wird es ein Rahmen (Zeiger-Capture am Baum; der Eintrag bekommt dann keinen Klick). Ohne Bewegung bleibt es ein normaler Klick auf die Zeile (wie VS Code). Doppelklick, Aufklappen, Umbenennen unverändert. Auf dem Namen selbst bleibt Drücken+Ziehen das Verschieben (T-0809).
- Ohne Strg ersetzt der Rahmen die Auswahl, mit Strg (Mac ⌘) schaltet er um – auch wenn vorher nur ein Eintrag gewählt war (die Grundauswahl wird vor dem Fokuswechsel gelesen). Mitscrollen am Rand wie in T-0811.
### Punkt 2 – Strg+Umschalt nimmt den Bereich dazu
- Strg+Umschalt+Pfeil hoch/runter, Pos1, Ende, Bild auf/ab: Bereich vom Anker bis zum neuen Fokus kommt zur bestehenden Auswahl dazu; die übrige Auswahl bleibt (`CodeTreeAuswahl.RangeAdd`). Wiederholtes Drücken verschiebt nur das Bereichsende (Grundauswahl wird gemerkt, solange Anker und Auswahl unverändert sind). Umschalt allein ersetzt wie bisher. Mac: ⌘+Umschalt; im Windows-Stil zählt die Windows-Taste nicht.
### Punkt 3 – „Bereich markieren …“ über mehr als 800 Einträge
- **Entscheidung: Die Grenze bleibt** – markiert wird nur, was der Baum zeigt. Begründung: Löschen, Verschieben und Ziehen wirken auf die Auswahl; eine Auswahl mit unsichtbaren Einträgen würde Dinge verändern, die die Person nie gesehen hat. Ein Aufheben der 800er-Zeichengrenze (virtualisierter Baum) wäre ein eigener Umbau des Baums mit Folgen für Rahmen, Ziehen und Fokus – nicht ehrlich in diesem Paket.
- Dafür ist die Grenze jetzt überall klar und mit Zahlen genannt (`CodeTreeAuswahl.RangeShown`, `LimitText`):
  - Liegt ein Ende jenseits der 800, wird nichts markiert, und die Meldung sagt: „„main.py“ ist im Baum nicht zu sehen: Der Baum zeigt nur die ersten 800 von 824 sichtbaren Einträgen, „main.py“ liegt dahinter – deshalb wurde nichts markiert (nicht still gekürzt).“ mit „Was tun“ (Ordner zuklappen).
  - Unter beiden Bäumen steht „… und N weitere – der Baum zeigt nur die ersten 800. Was tun: Ordner zuklappen, die du gerade nicht brauchst.“ (der falsche Hinweis in „Code mit KI“ ist ersetzt).
  - „Alle markieren“ meldet bei gekürztem Baum „800 Einträge markiert – …; die übrigen sind nicht markiert.“
  - Claude liest die Meldung im Code-Editor über den neuen Schlüssel `dateibaum` in der Antwort von `klicken` und `seite_lesen` (vor „elemente“, damit sie bei 800 Knöpfen nicht abgeschnitten wird).
### Punkt 4 – Fokus-Restfälle
- **H-a:** Die Fokusmarke merkt sich Ansicht und Dokument (Programmdokument, Datei im Code-Editor, Dokument in Code mit KI). Lebt das gemerkte Element noch, bekommt es den Fokus zurück (dasselbe Element, wie im Brief). Hat Claudes Schritt die Seite neu gebaut, sucht der Rückgriff über den Namen bei einem dokumentgebundenen Feld (Editor oder Arbeitsfläche/Eigenschaften/Unterleiste/Titel eines Programms) nur dann, wenn noch dasselbe Dokument offen ist. Wechselt Claude in ein anderes Dokument, landet der Fokus nicht mehr im gleichnamigen Feld des neuen Dokuments – Tippen der Person ändert es nicht.
  - Erste Fassung prüfte das Dokument auch bei überlebendem Element; das brach den bestehenden Wächter `T0811Korrektur3_Ui.Editor_focus_survives_rename` (Code-Editor: ein einziges Editor-Element, Claude öffnet per Klick eine andere Datei, der Fokus soll im Editor bleiben). Im gezielten Lauf entdeckt (228/1 rot), auf die Regel des Briefs („Rückgabe nur, wenn das Element noch dasselbe ist“) zurückgenommen, Test unverändert grün.
- **H-b:** Während eines Claude-Schritts beobachtet `KiWatchFocus` eigene Fokuswechsel der Person (Maus, Tab, Pfeile). Der letzte gewinnt gegenüber dem gemerkten Ausgangsfokus; ausstehende Feldübernahmen überspringen das Feld, in das die Person geklickt hat. Gelingt keine Rückgabe, geht der Fokus aufs Fenster statt auf einen Knopf der Seite.
- **H-c:** Steht die Person im Baum und Claude klickt dort (Neuzeichnen), kommt der Tastaturfokus auf denselben Pfad zurück (sonst auf den Baumfokus bzw. die Auswahl); Claudes Auswahl bleibt. Pfeiltasten wirken sofort.
### Punkt 5 – Stile und Bestand
- Keine neuen Pinsel; Hinweiszeile im gedämpften Stil (Muted), Rahmen wie T-0811 (Dunkel-Gold). Alle Texte Deutsch. Windows/Mac/GNOME über die vorhandene Tastenzuordnung (Mac ⌘ geprüft).

## Tests (je Punkt vorher rot)
- **Kern** `tests/Trendo.Core.Tests/T0812DateibaumRestKernTests.cs` (Klasse `T0812DateibaumRestKern`, 3 Tests, echter Ordner im Temp): `RangeAdd_vereinigt` (beide Richtungen, Grundauswahl bleibt, unbekannter Anker), `RangeShown_grenze` (innerhalb, ein Ende jenseits 800 → leer + Name, Zahl/„über 4000“), `BesideName_abgrenzung` (Name, Abstand, Zeilenende, NaN).
- **App** `tests/Trendo.App.Tests/T0812DateibaumRestUiTests.cs` (Klasse `T0812DateibaumRest_Ui`, 9 Tests, Headless-Fenster, echte Maus-/Tastenereignisse, echte Dateien):
  - P1: `Band_beside_name_with_and_without_ctrl` (auch Code mit KI), `Band_beside_name_auto_scroll`, `Beside_name_versus_click_drag_expand_rename` (Abgrenzung, schon vorher grün).
  - P2: `Ctrl_shift_keys_add_range`, `Mac_cmd_shift_adds_range`.
  - P3: `Claude_range_beyond_800_names_limit` (MCP-Brücke, 824 Einträge, „a.txt bis main.py“).
  - P4: `Claude_opens_other_file_focus_not_in_new_document` (H-a: Code mit KI mit zwei Dokumenten, Fokus im Titelfeld, Claude klickt den Reiter des anderen Dokuments → nicht im neuen Titelfeld, kein Knopf, Tippen ändert nichts; Gegenprobe gleiches Dokument → Fokus zurück; vorher rot mit „Fokus im gleichnamigen Feld des neuen Dokuments: TextBox „prog-title““), `Person_focus_during_consent_wait_wins` (H-b), `Claude_click_in_tree_keeps_person_tree_focus` (H-c).
  - P5: über die gezielten T-0801/T-0806-Stilwächter und das Renderbild.

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Rot vorher: `reports/T-0812/app-rot-vorher.txt` (Total 9, Failed 8), `reports/T-0812/kern-rot-vorher.txt` (nicht übersetzbar).
- Kern gezielt (`dotnet test tests/Trendo.Core.Tests -c Release --no-build`, Filter T0777 inkl. `T0777StilleTests`, T0780, T0801, T0806–T0812, alle `RechteKern`-Wächter, NoFixedUser, FileBrowser, FileUndo, CodeProject): **500 gesamt, 500 bestanden, 0 übersprungen** (Exitcode 0) – `reports/T-0812/kern-gezielt-rohlog.txt`.
- App gezielt, 45 Klassen (T0812, T0811 + Korrektur 1–3, T0810 + Korrektur 1–3, T0809, T0808, T0807 Avalonia-Start/GitHub-Bremse, T0806, T0801AltRest, T0800/T0802 ClaudePlan, T0788 Schutz/Gegenprüfung 1–6/Stammbaum, T0780Gegenpruefung, ClaudeBridge, ClaudeOperate, CodeAiKi, CodeEditor, KreativStudios4, RechteKernUi, RechteKernFix1–14Ui): **Total 228, Failed 0, Skipped 2** (nur die Echtläufe T-0723/T-0788 mit Ollama-Variable; Exitcode 0). Ein erster Lauf ergab 228/1 rot (T-0811 K3 H1, siehe Punkt 4 H-a) – behoben, danach dieser Lauf – `reports/T-0812/app-gezielt-rohlog.txt`.
- Bild: `reports/T-0812/render-rahmen-neben-name.png` (`TRENDO_SHOT=seite TRENDO_CODETREE_DEMO=rahmen-name`, Seite `code`): Rahmen neben den Namen von „daten.csv“ bis „notizen.txt“, „3 markiert“, eine goldene Hauptaktion; angesehen.
- Belege mit `SHA256.txt`, Benutzername durch `<user>` ersetzt. Kein Volltest (macht die Hauptsitzung).

## Abnahmekriterien (für dieses Paket)
1. Leere Vorlage → Ergebnis: nicht Teil des Pakets – NICHT GETESTET.
2. Fremddatei importieren/exportieren: nicht Teil des Pakets – NICHT GETESTET.
3. Absturz ≤ 30 s: nicht Teil des Pakets – NICHT GETESTET (Auswahl und Fokus sind Sitzungszustand).
4. KI im offenen Dokument, rückgängig: **TEILWEISE** – wechselt Claude in ein anderes Programmdokument, landet der Fokus der Person nicht in dessen gleichnamigem Feld (H-a; Code-Editor-Rest siehe Grenzen); Fokuswechsel der Person während Claudes Schritt gewinnt (H-b); Bereichsgrenze für Claude lesbar. Claude nachgebildet (MCP-Brücke), kein Abo-Echtlauf.
5. Klick bis Datei: **VOLLWERTIG** für den Baum – vom Maus-/Tastenereignis bis zur Auswahl echter Dateien im Temp-Ordner.
6. Einfach/Profi, Kürzel, Rechtsklick, Ziehen: **VOLLWERTIG** für den Dateibaum – Rahmen neben dem Namen, Strg+Umschalt (und ⌘+Umschalt), „Alle markieren“ und „Bereich markieren …“ mit Grenze, Ziehen unverändert.

## Nicht geprüft / ehrlich ersetzt
- **Echte Maus auf dem Bildschirm, echter Bildschirmleser:** NICHT GETESTET; Headless-Fenster mit echten Avalonia-Ereignissen.
- **Claude:** MCP-Brücke mit nachgebildeter Zustimmung, kein Abo-Echtlauf.
- **Mac/GNOME:** nur als Bedienstil unter Windows.
- **Mitscrollen per Zeitgeber:** wie in T-0811 im Test über wiederholte Zeigerbewegungen am Rand getrieben.

## Grenzen / offene Punkte
- Der Baum zeichnet weiter höchstens 800 Einträge; „Bereich markieren …“, „Alle markieren“ und der Rahmen reichen nur so weit – jetzt mit klarer Meldung statt stiller Kürzung. Ein virtualisierter Baum ohne Grenze wäre ein eigenes Paket.
- Der Rahmen neben dem Namen beginnt erst 8 px hinter dem Namensende; bei sehr langen Namen, die die Zeile füllen, bleibt nur der Streifen unter dem letzten Eintrag.
- H-b wertet nur Fokuswechsel mit Maus, Tab oder Pfeiltasten als Personenwechsel; ein Fokuswechsel, den die Person nur per Programmcode auslöst (z. B. Bildschirmleser-Befehl ohne Navigationsart), zählt nicht.
- H-a gilt für Programmdokumente, Code-Editor und Code mit KI; andere Seiten ohne Dokumentbegriff geben den Fokus wie in T-0811 zurück.
- **H-a, offener Rest:** Im Code-Editor gibt es nur ein Editor-Element, das beim Öffnen einer Datei nur den Inhalt tauscht. Öffnet Claude dort per Klick eine andere Datei, bleibt der Fokus im Editor – jetzt mit der neuen Datei (so verlangt es der bestehende Wächter T-0811 K3 H1, der nicht abgeschwächt werden darf). Wer danach tippt, tippt in die von Claude geöffnete Datei (rückgängig mit Strg+Z). Das zu ändern braucht eine Entscheidung, welche der beiden Regeln gilt.

## Geänderte Dateien
- neu: `tests/Trendo.Core.Tests/T0812DateibaumRestKernTests.cs`, `tests/Trendo.App.Tests/T0812DateibaumRestUiTests.cs`, `reports/T-0812/*`, `tasks/T-0812-dateibaum-restpunkte.md`, `tasks/T-0812-dateibaum-restpunkte.bericht.md`
- geändert: `src/Trendo.Core/CodeTreeAuswahl.cs`, `src/Trendo.App/MainWindow.CodeTreeRahmen.cs`, `src/Trendo.App/MainWindow.ClaudeBridge.cs`, `src/Trendo.App/MainWindow.CodeTreeZiehen.cs` (1 Zeile), `src/Trendo.App/MainWindow.CodeTreeMehrfach.cs` (3 Zeilen), `src/Trendo.App/MainWindow.Kontextmenues.cs` (1 Zeile), `src/Trendo.App/MainWindow.CodeEditor.cs`, `src/Trendo.App/MainWindow.KreativStudios4.cs`, `tools/Trendo.Render/Program.cs` (Demo)

## Korrektur 1 (Gegenprüfung, Stand e6f0f4204)
**Befund (schwer):** Ein Mausklick (oder Tab+Eingabe) auf „Ja, machen“ der Zustimmungskarte löschte den Fokus der Person – Rückschritt gegenüber 0.9.129. Ablauf: Der Knopf bekam den Fokus, `KiWatchFocus` (H-b) merkte ihn als Fokus der Person, die Karte wurde entfernt, `KiGiveBackFocus(mine ?? userFocus)` versuchte nur den toten Knopf, der Start-Fokus (Editor/Baum) wurde nie versucht – danach hatte nichts den Fokus, Tippen/Pfeile/Entf wirkten nirgends.

**Fix** (`src/Trendo.App/MainWindow.ClaudeBridge.cs`):
- `KiWatchFocus` wertet nur noch Fokuswechsel auf der offenen Seite (`OnActivePage`, unter `ActivePageRoot`) als Fokus der Person – Zustimmungskarte, Chat und Claude-Dock zählen nicht.
- `KiGiveBackFocus(mine, start)` ist eine Kette: erst der Fokus, den die Person während des Schritts gesetzt hat (falls noch im Fenster sichtbar und fokussierbar), sonst der Fokus vom Beginn des Schritts, sonst (nur wenn Claudes Schritt den Fokus auf die Seite gelegt hat) das Fenster.

**Test** `T0812DateibaumRest_Ui.Real_consent_card_gives_focus_back` – echter Zustimmungsweg ohne `ClaudeConsentOverride`: Claude-Bereich offen, Brücke mit `withDock: true`, jede Rückfrage erscheint als Karte `claude-consent-yes` und wird von der Person beantwortet. Teil 1: Person im Editor, Claude benennt `a.txt` um, „Ja, machen“ per echtem Mausklick → Fokus wieder im Editor. Teil 2: Person im Baum auf `b.txt`, Claude benennt um, „Ja, machen“ per Tab-Fokus und Eingabetaste → Fokus wieder auf einem Baum-Eintrag, Pfeil runter wirkt sofort.
- Vorher rot auf e6f0f4204 („Maus (Umbenennen): Fokus liegt auf nichts statt im Editor“) – `reports/T-0812/korrektur1-app-rot-vorher.txt`; Gegenprobe auf main cb5f43c6e: Teil 1 (Maus, Editor) besteht dort wie vom Prüfer gemeldet; Teil 2 (Baum) scheitert auf main am dort noch offenen H-c („Fokus liegt auf Button „auftrag-pruefen“ statt im Baum“), den dieses Paket behebt – `reports/T-0812/korrektur1-app-main-gegenprobe.txt`. Nachher grün.
- H-b (`Person_focus_during_consent_wait_wins`) und T-0811 K3 bleiben grün.

**Läufe (Korrektur 1):** Build 0 Fehler. Kern gezielt (gleicher Filter wie oben, inkl. T0777StilleTests und aller RechteKern-Wächter): **500 gesamt, 500 bestanden, 0 übersprungen** (Exitcode 0) – `reports/T-0812/korrektur1-kern-gezielt-rohlog.txt`. App gezielt, dieselben 45 Klassen: **Total 229, Failed 0, Skipped 2** (nur die Ollama-Echtläufe T-0723/T-0788; Exitcode 0) – `reports/T-0812/korrektur1-app-gezielt-rohlog.txt`.

## Vorschlag für `neuerungen/0.9.130.md`
- Code-Editor und Code mit KI: Den Auswahlrahmen im Dateibaum kannst du jetzt auch rechts neben einem Namen aufziehen – mitten im Baum, ohne erst ans Ende zu scrollen. Ein einfacher Klick dort wählt die Zeile wie bisher; wer auf dem Namen selbst zieht, verschiebt den Eintrag.
- Strg+Umschalt+Pfeil (Mac ⌘+Umschalt), auch mit Pos1, Ende, Bild auf/ab, nimmt den Bereich zur vorhandenen Auswahl dazu – die übrigen markierten Einträge bleiben markiert.
- Große Projekte: Der Baum zeigt höchstens 800 Einträge. Das steht jetzt unter dem Baum („… und 24 weitere – der Baum zeigt nur die ersten 800“), „Alle markieren“ sagt, dass der Rest nicht markiert ist, und „Bereich markieren …“ meldet mit Zahlen, warum nichts markiert wurde – statt still zu kürzen. Claude bekommt diese Meldung ebenfalls zu lesen.
- Wenn Claude arbeitet, bleibt dein Cursor besser dort, wo du bist: Wechselt Claude in einem Programm in ein anderes Dokument, landet dein Cursor nicht im gleichnamigen Feld des neuen Dokuments. Klickst du während Claudes Schritt (etwa beim Warten auf deine Zustimmung) in ein anderes Feld, bleibt der Cursor dort. Klickt Claude im Dateibaum, während du dort mit den Pfeiltasten unterwegs bist, wirken deine Pfeiltasten sofort weiter. Bestätigst du eine Rückfrage von Claude mit „Ja, machen“ (Maus oder Tastatur), steht der Cursor danach wieder dort, wo du gearbeitet hast.
- **Ehrlich:** Geprüft im Testfenster ohne Bildschirm mit echten Maus- und Tastenereignissen, nicht mit einem echten Bildschirmleser und nicht im echten Claude-Abo. Die 800er-Grenze des Baums bleibt bestehen – sie wird jetzt nur klar genannt; ein Baum ohne Grenze wäre ein eigener Umbau. Bei sehr langen Namen, die die ganze Zeile füllen, ist neben dem Namen kein Platz für den Rahmen. Im Code-Editor bleibt der Cursor im Editor, wenn Claude dort eine andere Datei öffnet – Tippen landet dann in dieser Datei (Strg+Z hilft). Mac und Linux sind nur als Bedienstil unter Windows geprüft.

## Status
Umgesetzt und gezielt getestet; Korrektur 1 eingearbeitet; Branch gepusht, nicht gemergt.
