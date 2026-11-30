# Bericht T-0799: Office- und Oberflächen-Restpunkte

Zweig `claude/T-0799-office-ui-rest`, Basis main `520f217fd` (0.9.120). Version, `installer/neuerungen/` und `requirements.yaml` sind unverändert.
- Es gab keinen Claude-Echtlauf.
- LibreOffice lief nur als Kopie des Werkzeugordners mit eigenem Profil; das Original wurde nie gestartet. `%LOCALAPPDATA%\TrendoWerkzeuge` wurde nur gelesen und kopiert.
- Kein Test startet einen Server.

## Befunde (Zitate)
1. **DOCX endet mit Tabelle.** Aus `tasks/T-0788-stammbaum.bericht.md` (Befunde unterwegs, ~Z. 119): „ein DOCX, das **mit einer Tabelle endet**, bringt LibreOffice zum Hängen (Varianten „nur Tabelle“ hängen, „Tabelle + Absatz“ 1 s)“. Aus ~Z. 186: „Gemeinsamer Baustein `DocxFormat` … im gemeinsamen Schreiber nicht behoben“.
2. **Mehrere goldene Knöpfe auf „Pflegen“.** Aus `tasks/T-0764-rechte-programme.bericht.md` (~Z. 1349): „Auf „Pflegen“ gab es schon vorher mehrere goldene Knöpfe; das ist nicht Teil dieses Pakets.“
3. **Werkzeugleiste bei 1600 px.** Aus `tasks/T-0765-echte-apps.bericht.md` (Offene Punkte, Z. 46): „Werkzeugleiste bricht bei 1600 px in zwei Zeilen um (schon vorher so)“. Gemeint ist der App-Baukasten („Apps zusammenklicken“, `MainWindow.W4Builder.cs`). Gemessen am alten Stand: drei Zeilen in einer 810 px breiten Mittelspalte.
4. **Wächter-Kleinfunde T-0796.** Aus der Gedächtnisliste: Fehlalarm bei `listen(PORT, HOST)`, die Listenform von `subprocess.run([... "http.server"])` wird nicht erkannt, ebenso kein mehrzeiliges `listen(`.
5. **Mathe-Zeichnung.** Aus `tasks/T-0798-lernen-rest.bericht.md` (Offene Punkte): Sprungstellen ohne Unendlichkeit werden verbunden; der Definitionsbereich wird nicht zusammengefasst (K4).

## Änderungen
1. **DOCX:** neu `DocxFormat.MitSchlussabsatz(body)`. Ist der letzte Body-Block eine Tabelle, kommt vor `w:sectPr` ein `<w:p/>`. Ansonsten ändert sich am Inhalt nichts.
   - Gesuchte DOCX-Schreiber in `src/`:
     - `Office/DocxFormat.Write` (Trendo Text, Bericht, Manuskript `KreativStudios2`)
     - `Sys/Sys10.cs` → `Ooxml.WriteDocxXml` (NewDocx u. a.)
     - `Letters.cs` (Briefe – enden nie mit einer Tabelle, abgesichert)
   - Kein DOCX-Schreiber, nur Leser bzw. Nachbearbeiter: `Ooxml`-Signatur (fügt einen Absatz vor `sectPr` ein), `ImportCheck.Text`, `ImportReport`. `OdtFormat` ist ODT.
   - `DocxFormat.Read` überspringt den leeren Schlussabsatz direkt nach einer Tabelle. Das Dokument wächst dadurch beim erneuten Speichern nicht.
2. **Goldene Knöpfe:**
   - Ursache: Der gewählte Reiter (`TabNav`, `MainWindow.W45.cs`) war golden gefüllt. Jetzt ist er ruhig hervorgehoben (`QuietGold`: Goldrand, zarter Goldton) wie in der Programm-Hülle.
   - Auf „Prüfen“ sind „Alle testen“ und „Liste speichern“ jetzt normal; die Hauptaktion ist „Prüfen“.
   - Auf „Pflegen“ ist „Nach Updates schauen“ normal, solange eine Rückfrage offen ist (Zurücksetzen, Offline-Installer, Endgültig löschen). Dann ist deren „Ja“ die eine goldene Aktion.
   - Funktionen sind unverändert.
   - Durchlauf über 10 Systemseiten aus T-0763/T-0764, Funde vorher:

     | Seite | goldene Knöpfe vorher |
     |---|---|
     | prog-pflege | 2 |
     | prog-start | 2 |
     | prog-pruefen | 4 |
     | qual-check | 2 |
     | qual-leistung | 2 |
     | qual-rueckfall | 2 |
     | prog-extern, heilung, ressourcen, geraete | je 1 |

     Jetzt hat jede dieser Seiten höchstens 1.
3. **Baukasten-Leiste:** Die Leiste steht jetzt über allen drei Spalten statt nur über der Vorschau.
   - In der Leiste: Rückgängig, Wiederholen, Ausprobieren im Browser (golden), Exportieren (ZIP) und „Mehr ▾“.
   - Im Überlauf „Mehr ▾“ (`MenuFlyout`): „Ordner mit fertiger Seite“ und „Veröffentlichen …“, als `MenuItem` mit denselben Namen.
   - Handy/Bildschirm sitzt direkt über der Vorschau.
   - Alle Knöpfe haben die gleiche Höhe und Oberkante.
   - Bei schmalem Fenster bricht die Leiste sauber um, nichts wird abgeschnitten. Keine Funktion fällt weg.
   - Zwei bestehende Tests sind angepasst, weil „Veröffentlichen …“ jetzt im Überlauf liegt: `T0718WebVeroeffentlichen_Ui`, `T0765_AppBaukasten_Ui`.
4. **Wächter** (`tests/Trendo.Core.Tests/T0796NurLokalTests.cs`):
   - Ein Bezeichner als zweites `listen`-Argument gilt nur dann als Rückruf, wenn er nicht nach Adresse aussieht (host, addr, bind, iface, interface, ip).
   - `http.server` wird auch in Listenform erkannt, ebenso `"--bind", "127.0.0.1"`.
   - Offene Aufrufe werden mit bis zu 5 Folgezeilen zusammengezogen.
   - `Muster_treffen` hat 9 neue Fälle: Treffer und Nicht-Treffer. `Nur_lokal` bleibt grün, es gibt keine neuen Fehlalarme im Repo.
5. **Mathe-Zeichnung** (`Calc.Plot`, `Utilities.cs`):
   - Neue Erkennung **Sprung**: Die Differenz der Ränder bleibt beim Halbieren gleich groß (bei einer stetigen Kurve schrumpft sie). Das trifft floor, sign, round, auch sign mit Vorzeichenwechsel.
   - Neue Erkennung **logarithmischer Pol**: |f| wächst über die letzten 10 Halbierungen spürbar, z. B. ln|x| um 0,69 je Schritt. Eine glatte Kurve kommt dagegen zur Ruhe.
   - Der Rechner kennt jetzt `floor`, `ceil` und `sign`.
   - x⁹, tan vor dem Pol, exp, x³ − x, |x|, √x und sin bei grober Abtastung bleiben verbunden.
   - Definitionsbereich (`MatheKern.Zusammenfassen`): exakt mit Brüchen.
     - Es gilt die größte untere und die kleinste obere Grenze (streng hat bei Gleichheit Vorrang); „≠“ nur innerhalb des Bereichs.
     - Beispiele: „1 < x ≤ 3“, „x > 1“ statt „x > 1 und x ≥ 1“, „x = 1“, „x ≥ 2“ (≠ 0 fällt weg), „x ≥ −2 und x ≠ 0“. Widersprüche ergeben „keine reelle Zahl (die Bedingungen widersprechen sich)“.
     - Ein „x < 0 oder x > 0“ erzeugt der Kern nicht (nur „x ≠ 0“); dafür war nichts zu ändern.

## Rot-Grün
`reports/T-0799/rot-vorher.txt` – Lauf gegen `520f217fd`, nur mit den neuen Testdateien.

**Core: 15 rot.**
- P1: beide Fälle „letzter Block ein Absatz“, `Ooxml_endet_mit_absatz`.
- P1 echt: Die LibreOffice-Kopie hing am alten Stand bei „nur Tabelle“ – **Exit −2 nach 120,1 s**. Neu: Exit 0 nach 9,2 s, „Text + Tabelle“ nach 1,4 s.
- P4: 4 neue Muster-Fälle (HOST-Fehlalarm ×2 bzw. ×3, Listenform, mehrzeilig).
- P5: `Spruenge_und_log_pole`, 5 Fälle des zusammengefassten Definitionsbereichs, der leere Bereich.

Grün schon auf dem alten Stand:
- Schutzfälle: Inhalt ohne Schluss-Tabelle unverändert, stetige Kurven verbunden, `(x−1)^(−0,99)` → „x > 1“.
- Die bisherigen Muster-Fälle.

**App: 3 von 3 rot.**
- „Pflegen“: golden waren `prog-tab-prog-pflege` und `upd-check`.
- Systemseiten: Liste wie oben.
- Baukasten: Mit nachgetragenem Leistennamen zeigt der alte Stand drei Zeilen (y = 0, 33, 60) in 810 px.

**Grün:**
- Core: `T0799DocxTests` 4, `T0799_DocxLibreOffice` 1 (echt), `T0799MatheZeichnungTests` 9, `T0796NurLokalTests` 36.
- App: `T0799OfficeUi` 3/3.

## Gezielte Testläufe
**Core, 456 Tests:** 447 bestanden, 8 übersprungen (Echtläufe mit Schalter bzw. fehlendem Werkzeug), 1 rot.
- Darin T0799*, T0796, T0798, T0781*, MatheKern, Helfer, TextDoc/TextEditor, Office, Sys10, Letter*, ImportCheck, T0788*, T0776* (Fremdnachläufe mit LibreOffice-Kopie: 9 + 2 bestanden).
- Die eine rote: `T0798LernenRestTests.Ausmultiplizieren_schnell` (Grenze 1,5 s) lief, während parallel die App-Tests und LibreOffice liefen. Allein bestanden: 597 ms. Ursache ist die Last, nicht dieses Paket – das Paket berührt `Polynom` nicht.

**App, 19 Klassen, alle 0 Fehler:**
- T0799OfficeUi 3, T0765_AppBaukasten_Ui 3, AppDesigner_Ui 1, W4_X03_Ui 1
- T0716_HuelleE4_Ui 6, T0718WebVeroeffentlichen_Ui 6, ProgramHeadDesign_Ui 6
- DesignPaket3_Ui 14, DesignPaket4_Ui 8
- RechteKernUi 5, RechteKernFix14Ui 5, ProgrammSeiteUi 2
- Sys13_Qualitaet_Ui 4, T0763SystemAlltagUi 9
- KreativStudios_Ui 5, KreativStudios2_Ui 5, N5N20_HelferUi 5
- T0781Wissen_Ui 19 (2 übersprungen), T0796_NurLokal_Ui 3

Build `Trendo.sln` Release: 0 Fehler. Kein Volltest (den macht main).

**Bilder** (nicht im Repo, angesehen): `baukasten-1600.png` (eine Leiste, „Mehr ▾“, Handy/Bildschirm über der Vorschau) und `pflegen-1600.png` (Reiter „Pflegen“ ruhig hervorgehoben, nur „Nach Updates schauen“ golden). Beide gerendert mit `tools/Trendo.Render` bei 1600 × 1000.

## Offene Punkte
- Der Rot-Beleg für Punkt 3 brauchte im alten Stand den nachgetragenen Namen `builder-toolbar`, damit die Leiste messbar ist. Die Messung selbst stammt vom unveränderten Layout.
- Headless-Schrift ist breiter als die echte. Die Leiste passt dort bei 1600 px mit Reserve (Breite 1314 px, belegt etwa 1040 px).
- `T0798…Ausmultiplizieren_schnell` kann unter doppelter Volllast über 1,5 s laufen. Das ist ein Kandidat für eine großzügigere Grenze in einem späteren Paket (hier nicht geändert).
- Der Graph unterbricht Sprünge erst, wenn sie größer als 10⁻⁶ des Werts sind. Winzige Sprünge bleiben verbunden.

## Geänderte Dateien
- `src/Trendo.Core/Office/DocxFormat.cs`
- `src/Trendo.Core/Sys/Sys10.cs`
- `src/Trendo.Core/Letters.cs`
- `src/Trendo.App/MainWindow.W45.cs`
- `src/Trendo.App/MainWindow.Sys11.cs`
- `src/Trendo.App/MainWindow.W4Builder.cs`
- `src/Trendo.Core/Utilities.cs`
- `src/Trendo.Core/Wissen/MatheKern.cs`
- Tests:
  - neu `tests/Trendo.Core.Tests/T0799OfficeRestTests.cs`
  - neu `tests/Trendo.App.Tests/T0799OfficeUiTests.cs`
  - geändert `T0796NurLokalTests.cs`, `T0718WebVeroeffentlichenUiTests.cs`, `T0765AppBaukastenUiTests.cs`
- `reports/T-0799/rot-vorher.txt`
- `tasks/T-0799-office-ui-rest.md`, `tasks/T-0799-office-ui-rest.bericht.md`

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS
- Verwendete Sprachen: C# (.NET 10, Avalonia)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: kleine Korrekturen in bestehendem C#-Code (DOCX-Schreiber, Oberfläche, Zeichnen, Testwächter); Rust hätte keinen Vorteil gebracht.
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: LibreOffice liest „nur Tabelle“ in 9,2 s statt nach 120 s abzubrechen (Exit −2)
- Offene Probleme: siehe oben

## Korrekturrunde 1

Basis `2ea07f401`, neuer Commit auf demselben Zweig, kein force. Rot-Lauf gegen `2ea07f401`: `reports/T-0799/rot-korrektur1.txt`. **11 Core-Fälle und der App-Test waren rot**, alle bestehenden Fälle grün.

### M1 – „≠“ auf einer nicht strengen Grenze (`MatheKern.Zusammenfassen`)
- Liegt ein „≠ w“ genau auf einer nicht strengen Grenze, wird die Grenze streng.
- Bei „x = w“ zusammen mit „≠ w“ entsteht damit der Widerspruch-Fall.
- Beispiele:
  - (x−1)^(1/2) + (x−1)^(−1/3) → „x > 1“ (vorher „x ≥ 1“)
  - (1−x)^(1/2) + (x−1)^(−1/3) → „x < 1“
  - … + (x−3)^(−1/3) → „1 ≤ x < 3“
  - x = 1 und x ≠ 1 → „keine reelle Zahl (die Bedingungen widersprechen sich)“
- Test: 4 neue Fälle in `Definitionsbereich_zusammengefasst`, alle vorher rot.

### K1 – ln|x| unabhängig von der Abtastdichte (`Calc.Plot`, `Utilities.cs`)
- **Ursache 1:** Der Maßstab für „glatt“ war der Funktionswert, bei ln|x| also −9. Die Mitte wich nur um 0,5 ab und galt deshalb als glatt.
  - Jetzt sind es zwei dichteunabhängige Prüfungen:
    - Abweichung der Mitte im Verhältnis zum Randunterschied.
    - Vergleich der zweiten Differenz grob gegen fein über die Viertelpunkte (glatt heißt fa − 2·fm + fb ≈ 4·(fq1 − 2·fm + fq3)).
  - Nur bei Unstimmigkeit wird gesucht.
- **Ursache 2:** Der frühe Abbruch „|f| > 10⁶ · Start“ meldete auch einen hohen, aber endlichen Gipfel als Pol, z. B. 1/(x² + 10⁻⁹) bei grober Abtastung.
  - Jetzt entscheidet, ob |f| über die letzten 10 Halbierungen bis zum Schluss weiter wächst. Das gilt für Pole und logarithmische Pole.
- **Sprungprüfung:** Sie vergleicht jetzt die Schwankung je Hälfte über deren Mittelpunkt. Vorher wählte sie bei fast symmetrischen Rändern um einen ln-Pol die falsche Hälfte.
- **Tests:**
  - `Log_pol_jede_dichte` mit n = 8, 400, 5000, 20000: vorher alle 4 rot.
  - `Gegenproben_verbunden`: x·sin(1/x), exp(−1/x²), 1/(x² + 10⁻⁹), atan(10⁶x), je bei n = 8, 400, 5000. Keine Lücke außer genau an x = 0, wo x·sin(1/x) und exp(−1/x²) nicht definiert sind. Das sind Schutzfälle, sie waren schon vorher grün.
- **Laufzeit** (Bereich −10 … 10):

  | Funktion | n | Zeit | Lücken |
  |---|---|---|---|
  | sin | 500 | 13 ms | – |
  | sin | 5000 | 51 ms | – |
  | x⁹ | 5000 | 57 ms | – |
  | ln\|x\| | 20000 | 272 ms | 1 |
  | tan | 600 | 17 ms | 6 |
  | floor | 600 | 3 ms | 20 |

  Die App zeichnet mit n = 500/600.

### K2 – Zeittests T-0798 unter Volllast
- `Zu_gross_sofort` und `Ausmultiplizieren_schnell` messen jetzt den **besten von drei Läufen**. Fremdlast verlängert einzelne Läufe, nicht den schnellsten.
- Ein vom Kern nach 3 s abgebrochener Lauf zählt als 3 s.
- Die Klasse läuft in der Sammlung „T0798 Zeitmessung“ ohne Parallelität zu anderen Klassen.
- Die Grenzen bleiben unverändert: 300 ms und 1,5 s. Die Messung ist also nicht aufgeweicht.
- Grün auch während paralleler App-Tests (Core-Lauf mit 311 Tests während `ClaudeBridge_Ui`).
- Einen Rot-Beleg gibt es naturgemäß nicht; der Ausfall hing von der Last ab.

### K3 – Claude-Steuerung und Überlauf „Mehr“
- `PageControls` (`MainWindow.ClaudeOperate.cs`) liefert jetzt auch die Einträge eines `MenuFlyout` an einem Knopf, auch verschachtelt.
- „Ordner mit fertiger Seite“ und „Veröffentlichen …“ sind damit für `seite_lesen` sichtbar und über `klicken` per Name oder Beschriftung auslösbar, ohne dass das Menü offen sein muss.
- Die Rückfrage-Regeln bleiben: Veröffentlichen fragt zuerst.
- Test `T0799OfficeUi.Claude_findet_ueberlauf`: vorher rot („gibt es auf der Seite nicht“).

### K4 – Wächter
- Die Adress-Ausnahme gilt nur noch für ganze, typische Namen: host, hostname, HOST, addr, address, bind, bindAddress, ip, ipAddress, iface, interface, listenHost/-Address, serverHost/-Address, localhost.
- `onSkip` und `handleShip` sind wieder Rückrufe und damit Treffer.
- Beim Zusammenziehen über mehrere Zeilen zählt `OffeneKlammern` keine Klammern in Zeichenketten ('…', "…", `…`) und keine in Kommentaren (// bzw. # in .py/.sh/.ps1).
- `Muster_treffen`: 5 neue Fälle, davon 3 vorher rot. Dazu neu `Klammern_zaehlen` mit 5 Fällen.
- `Nur_lokal` bleibt grün.

### Gezielte Läufe nach der Korrektur
- **Core:** 311 von 311 grün. Darin T0799*, T0796 (mit `Nur_lokal`), T0798, T0781*, MatheKern, Helfer, ClaudeAction, TrendoMcp.
- **App:** alle ohne Fehler.
  - T0799OfficeUi 4, T0765_AppBaukasten_Ui 3, T0718WebVeroeffentlichen_Ui 6
  - ClaudeBridge_Ui 7, N5N20_HelferUi 5
  - T0781Wissen_Ui 19 (2 übersprungen), T0796_NurLokal_Ui 3
  - ClaudeOperate_Ui 3, T0728_Bedienung_Ui 7
- Build `Trendo.sln` Release: 0 Fehler.
- Datenschutz-Grep ohne Treffer.

### Geänderte Dateien
- `src/Trendo.Core/Wissen/MatheKern.cs`
- `src/Trendo.Core/Utilities.cs`
- `src/Trendo.App/MainWindow.ClaudeOperate.cs`
- `tests/Trendo.Core.Tests/T0799OfficeRestTests.cs`
- `tests/Trendo.Core.Tests/T0796NurLokalTests.cs`
- `tests/Trendo.Core.Tests/T0798LernenRestTests.cs`
- `tests/Trendo.App.Tests/T0799OfficeUiTests.cs`
- neu: `reports/T-0799/rot-korrektur1.txt`

## Korrekturrunde 2

Basis `a5c1e3e25`, neuer Commit, kein force. Rot-Lauf: `reports/T-0799/rot-korrektur2.txt`.

### M1 – Claude umgeht keine Sperre über Aufklapp-Menüs (`PageControls`, `MainWindow.ClaudeOperate.cs`)
- Einträge eines Aufklapp-Menüs gibt `PageControls` nur noch aus, wenn der Öffner-Knopf selbst bedienbar ist (`IsEffectivelyVisible && IsEffectivelyEnabled`).
- Das gilt für `MenuFlyout` und ebenso für `Flyout`-Inhalte.
- In verschachtelten Menüs erscheinen Untereinträge nur unter einem sichtbaren, nicht gesperrten Eltern-Eintrag; unsichtbare Einträge erscheinen nie.
- Damit finden `seite_lesen`, `BridgeFind` und `klicken` nichts mehr, was in der Oberfläche gesperrt oder ausgeblendet ist (z. B. in „Einfach“).
- Test `T0799OfficeUi.Claude_respektiert_gesperrten_oeffner`, Fälle „gesperrt“ und „unsichtbar“:
  - „Mehr“ gesperrt bzw. unsichtbar.
  - Dazu ein eigener Öffner mit gesperrtem Eltern-Eintrag und Kind.
  - Erwartet: weder in `seite_lesen` noch per `klicken` erreichbar (Name und Beschriftung), keine Rückfrage, Kind nicht ausgelöst.
- Vorher beide rot („builder-folder“ in `seite_lesen` gefunden), jetzt grün.

### K2-Hinweis – ehrliche Benennung der Zeittests
- `Zu_gross_sofort` und `Ausmultiplizieren_schnell` heißen jetzt ausdrücklich „gemessen warm: bester von 3 Läufen nach einem Aufwärmlauf“.
- Der Kommentar sagt: Der erste, kalte Aufruf (JIT) zählt nicht, ein kalter erster Aufruf in der App kann länger dauern.
- Die Grenzen sind unverändert.

### Läufe
- App: `T0799OfficeUi` 6/6, `ClaudeBridge_Ui` 7/7, `ClaudeOperate_Ui` 3/3.
- Core: `T0798*` 45/45.
- Build: 0 Fehler.

Geänderte Dateien:
- `src/Trendo.App/MainWindow.ClaudeOperate.cs`
- `tests/Trendo.App.Tests/T0799OfficeUiTests.cs`
- `tests/Trendo.Core.Tests/T0798LernenRestTests.cs`
- neu: `reports/T-0799/rot-korrektur2.txt`
