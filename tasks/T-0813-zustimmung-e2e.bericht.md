# Bericht T-0813: Zustimmung Ende-zu-Ende in allen Bereichen mit Plattenwirkung

**Branch:** `claude/T-0813-zustimmung-e2e` (Basis main 0.9.130 = cfb4d65a1), eigene Kopie in `%TEMP%\trendo-auftrag-T-0813`.
**Auftrag:** Jede Aktion mit Plattenwirkung, die Claude über die Brücke auslösen kann, fragt über den vorhandenen Mechanismus (`ClaudeActions.PlattenKnoepfe`, Zustimmungskarte „Ja, machen“/„Nein“); je Bereich ein Ende-zu-Ende-Test über den echten Claude-Weg; ein datengetriebener Wächter.

## Was war (Beleg)
- Laut T-0808-Bericht 6 Bereiche Ende-zu-Ende: Dateibaum (Code-Editor/Code mit KI), Videoschnitt, Fotos ordnen, Dateien, Alltag (`ren-apply`), Plan-Weg. Die Wächter-Tabelle zählt dazu noch die Claude-Werkzeuge (`exportieren`) und Menüeinträge ohne Kennung (beide aus T-0808) → **8 Bereiche** in der neuen Zählung.
- Gefundene Lücken (Claude konnte ohne Zustimmung auf der Platte ändern):
  - **L1** Programme „Speichern unter“ (`prog-saveas`): Der Ort steht in einem Feld im Aufklapp-Menü (`prog-saveas-path`), das kein schreibgeschütztes Pfadfeld ist. Claude konnte einen beliebigen Ort eintippen und dort eine vorhandene Datei ersetzen – ohne Karte.
  - **L2** Programme „Exportieren“ (`prog-export-*`): Lag die Exportdatei schon da (z. B. mit eigenen Änderungen der Person), schrieb Claudes Klick sie ohne Rückfrage neu.
  - **L3** Werkzeug `speichern` bei einem neuen Dokument: eine gleichnamige Datei im Projektordner wurde überschrieben (anders als `exportieren`, das seit T-0808 einen freien Namen nimmt).
  - **L4** Notizbuch: nach „Ja, machen“ auf „Seite löschen“ legte ein ausstehendes Speichern (Zeitgeber bzw. Fokusverlust, auch aus einer früheren Darstellung der Seite) die Seite unter altem Namen neu an – die Karte versprach „löschen“, die Platte zeigte die Seite wieder.
  - Dazu: Die Karte nannte bei 8 Knöpfen nur die Wirkung („eine Notizbuchseite löschen“), nicht **was** betroffen ist (Datei, Ordner, Seite, Lied).
- Rotlauf der neuen Tests auf main (eigener Arbeitsbaum = cfb4d65a1 ohne die Quelländerungen, nur die neuen Testdateien): App **12 von 16 rot** (`reports/T-0813/app-rot-vorher.txt`: L1–L4 und 8 E2E-Tests, weil die Karte das Ziel nicht nannte; grün waren die Prüfung „Editor ohne Lücke“, Briefe, Einstellungen, Kinderprofil – dort sichern die Tests bestehendes Verhalten), Kern **1 von 3 rot** (`reports/T-0813/kern-rot-vorher.txt`: Wächter, `prog-saveas` stand nicht in der Liste).

## Was ist jetzt
### Punkt 1 – Bestand
- `reports/T-0813/bestand.md`, erzeugt aus der Tabelle des Wächters (`T0813ZustimmungAbdeckung.Tabelle`, `TRENDO_T0813_BESTAND=<datei>`): Bereich, Aktion, Plattenwirkung, Weg (Liste, Dateibaum-Muster, Zustand der Seite, Claude-Werkzeug, Hinweis), Zustimmung, E2E-Test. 87 Zeilen, alle 73 Muster der Liste plus Dateibaum-Muster, zustandsabhängige Fälle, Werkzeuge, Ausnahmen.
- Neue Wege seit T-0808 aufgenommen: Dateibaum Stufe 2–4 (Rückgängig/Wiederholen, Konflikt ersetzen/beide behalten, Abbrechen der Kopie, endgültig löschen), Speichern unter, Exporte, Papierkorb, Ziehen/Ablegen (für Claude nicht erreichbar).
### Punkt 2 – Lücken geschlossen (ein Mechanismus)
- **L1:** `prog-saveas` steht in `PlattenKnoepfe`. Die Karte nennt Ort und Namen: „das Dokument als „Mein Spiel.trendo“ im Ordner „…“ speichern – die vorhandene Datei „…“ wird ersetzt (die alte Fassung wird aufgehoben)“ bzw. „… als neue Datei … anlegen“.
- **L2:** `MainWindow.PlatteJetzt(name)` – zustandsabhängige Plattenwirkung: `prog-export-*` fragt nur, wenn die Exportdatei schon da ist („die Exportdatei „X“ im Ordner „D“ neu schreiben – die vorhandene Datei wird überschrieben“). Neue Datei ohne Rückfrage; eigener Klick der Person unverändert. Läuft in derselben Brückenprüfung (`BridgeControlGuard` → Zustimmungskarte) und im Plan-Weg (`ClaudePlanSafe`, Plan-Karte „⚠ ändert Dateien: …“) – kein zweiter Mechanismus. Ziel von Speichern unter/Export ist in `ProgramSaveTargetOf`/`ProgramExportTarget` zusammengefasst, damit Karte und Ausführung denselben Ort nennen.
- **L3:** Werkzeug `speichern` eines neuen Dokuments nimmt einen freien Namen „Titel (2)“ (wie `exportieren`).
- **L4:** Notizbuch merkt sich, dass die Seite gelöscht bzw. umbenannt wurde (`Gone()`); ausstehendes Speichern schreibt dann nicht mehr. Der Zeitgeber wird vor dem Löschen/Umbenennen beendet.
- **Ziel auf der Karte** (`PlatteBetrifft`): „ – betrifft „…““ für Speicherplatz (Pfad), Fotoalbum (Dateiname), Notizbuch (Seite und Abschnitt), Wissen (Titel), Sicherung (Datei), Musik (Titel), Quarantäne (Datei), Downloads aufräumen (Ordner).
- **Bewusste Ausnahmen** (in der Tabelle): Speichern der eigenen offenen Datei (Editor, Programme, Werkzeug `speichern` bei offenem Dokument) und Autospeichern; Pfadfelder auf Seiten (z. B. `ed-path`) sind schreibgeschützt – den Ort wählt die Person in der Dateiauswahl (geprüft: `T0813Luecken_Ui.Editor_path_field_not_typable_by_claude`); Ziehen/Ablegen und Tastenkürzel hat die Brücke nicht; `claude-…`-Knöpfe sind für Claude gesperrt.
- **Kinderprofil:** unverändert gesperrt – Claude bekommt sofort „Nein“ ohne Karte, Dateien byte-gleich (`T0813ZustimmungE2E_Ui.Kinderprofil_keine_Plattenwirkung`).
### Punkt 3 – Ende-zu-Ende und Wächter
- Gemeinsame Prüfhilfe `tests/Trendo.App.Tests/T0813PlatteE2E.cs` (`PlatteE2E`): echte Brücke mit Claude-Bereich, beantwortet die echte Karte; `Nein` prüft Fehlschlag „Nicht bestätigt“, Karte vorhanden, Kartentext „⚠ Claude möchte … Das ändert Dateien auf deinem PC.“ mit der angekündigten Wirkung und dem Namen, Dateien byte-gleich (SHA-256 je Datei), Karte weg; `Ja` prüft genau die Änderung.
- 11 E2E-Tests `T0813ZustimmungE2E_Ui` (Sicherung, Speicherplatz, Fotoalbum, Briefe, Wissen, Notizbuch, Trendo Musik, Netz prüfen/Quarantäne, Downloads aufräumen, Programmpflege/Einstellungen zurücksetzen, Kinderprofil) und 5 Tests `T0813Luecken_Ui` (L1–L4, Editor-Prüfung). Windows-Papierkorb wird im Test durch einen echten Testordner ersetzt (`TrashOverride` usw.), alles in eigenen Temp-Ordnern.
- Wächter (Kern) `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs`, Klasse `T0813ZustimmungAbdeckung`:
  - `Jede_Plattenaktion_hat_einen_Eintrag`: jedes Muster der Liste steht in der Tabelle, keine toten Einträge, jede Zeile fragt wirklich (`NeedsConsent`).
  - `E2E_Tests_existieren_und_bedienen_das_Element`: jeder genannte Test existiert, bedient das Element und nutzt den Claude-Weg; Status (OFFEN/AUSNAHME/PERSON/NICHT ERREICHBAR) nur mit Grund.
  - `Bestand_als_Tabelle`: erzeugt `bestand.md`, Bereiche jetzt > vorher und ≥ 17.
  - Neue Programme: wer einen Plattenknopf in die Liste einträgt, muss hier einen E2E-Test nennen oder ihn offen ausweisen – sonst rot.
### Punkt 4 – nach Risiko geordnet, Rest offen
- Zuerst Überschreiben (L1, L2, L3, Sicherung zurückholen, Einstellungen zurücksetzen) und Löschen mit Zielnennung, dann Verschieben (Quarantäne, Downloads).
- Offen (ohne E2E, Zustimmung vorhanden über die gemeinsame Regel, Kern-Test `T0808PlattenListe.Jede_Stelle_fragt`), nach Risiko:
  1. Endgültig löschen: `fb-nuke-yes`, `*-tree-undo-nuke-yes`, `trendo-prog-purge-yes-*`, `for-del-*`, `trash-yes` (würde den echten Windows-Papierkorb leeren), `wiz-img-write` (beschreibt einen echten USB-Stick).
  2. Überschreiben: `trendo-prog-restore-*`, `backup-restore-yes-*`, `zip-conflict-replace`, `ca-claude-revert(-file)`, `wf-run-*`.
  3. Löschen/Papierkorb: `*-discard-*`, `prog-recover-no`, `prog-restore-broken-drop`, `photo-dups-yes`, `ms-menu/ctx-*-delete`, `ov-delete`, `vb-del-*`, `lic-remove`, `rs-end`, `ask-history-clear`, `btn-src-runtimes-clean`, `wiz-img-finish`, `fp-clean-yes`, `game-mixamo-signout`, `phone-easy-remove-*`, `tv-src-remove-*`, `web-*`.
  4. Verschieben/Umbenennen/Rückgängig: `fb-area-paste`, `fb-item-trash`, `fb-undo/redo`, `fb-mi-undo/redo/history-*`, `ren-undo`, `dlsort-undo`, `photo-apply`, `photos-undo`, `q-restore-*`, `nb-rename`, `suite-rename-ok`, `*-tree-conflict-both`.
  - Offene Bereiche ohne jeden E2E-Test: Abläufe, Forensik, Lizenz, Recherche, Kreativ-Suite, Stimmen, KI fragen, Programme (Wiederherstellen), Setup-Abbild, Spiele, Handy, TV, Webdesign, Code mit KI.
### Punkt 5 – Fokus, Stile
- `KiStepGuarded`, `KiWatchFocus`, `KiGiveBackFocus` nicht angefasst; T0811/T0812-Läufe grün. Keine neuen Pinsel, keine Layoutänderung der Karte (nur Text). Alle Texte Deutsch, Alltagswörter.

## Tests
- Build `dotnet build Trendo.sln -c Release`: 0 Fehler.
- **Kern gezielt** (Filter T0777 inkl. `T0777StilleTests`, T0780, T0801, T0806, T0808–T0813, `RechteKern`, `NoFixedUser`, `ClaudeExtras`, `TrendoMcp`): **534 bestanden, 0 Fehler, 0 übersprungen** (`reports/T-0813/kern-gezielt.txt`). `T0777StilleTests` einzeln: 4/4.
- **App gezielt** (48 Klassen: T0813Luecken_Ui, T0813ZustimmungE2E_Ui, T0808ZustimmungPlatte_Ui, T0806Kontextmenue_Ui, T0809DateibaumZiehen_Ui, T0810DateibaumStufe2_Ui, T0810Korrektur1–3_Ui, T0811DateibaumRahmen_Ui, T0811Korrektur1–3_Ui, T0812DateibaumRest_Ui, T0801AltRest_Ui, T0780Gegenpruefung_Ui, RechteKernUi + RechteKernFix1–14Ui, ClaudeBridge_Ui, ClaudeOperate_Ui, ClaudePolish_Ui, T0788ClaudeSchutz_Ui, ProgramShellUiTests, EinfachBedienen_Ui, SimpleMode_Ui, T0710_MenuBar_Ui, N5N20_HelferUi, NotebookPlus_Ui, NotizWiki_Ui, Fotoalbum_Ui, DiskMap_Ui, BackupTimeline_Ui, MusikStudio_Ui, LetterWizard_Ui, Sys11_Programme_Ui): **237 gesamt, 0 Fehler, 0 übersprungen** (`reports/T-0813/app-gezielt.txt`).
- Danach nur Kommentar (L3) und Bild-Hilfe der Prüfhilfe geändert, neu gebaut: T0813-Klassen erneut **16/16** (`reports/T-0813/app-t0813-nach-neubau.txt`).
- Kein Volltest (Auftrag).

## Beleg
- `reports/T-0813/bestand.md` – Bestandstabelle.
- `reports/T-0813/app-rot-vorher.txt`, `kern-rot-vorher.txt` – Rotlauf auf main (Benutzerpfade durch `<user>` ersetzt).
- `reports/T-0813/app-gezielt.txt`, `kern-gezielt.txt` – gezielte Läufe (bereinigt).
- `reports/T-0813/zustimmungskarte-notizbuch.png` – Renderbild (`TRENDO_SHOT=zustimmung`, neuer Fall in `tools/Trendo.Render`, echte Brücke): Claude möchte im Notizbuch eine Seite löschen, die Karte nennt „Einkauf“ im Abschnitt „Haushalt“, „Ja, machen“/„Nein“. Bewusst ein Bereich ohne Pfad im Bild (kein Benutzerordner sichtbar). Nebenbefund im Bild: bei offenem Claude-Bereich überlappt das Titelfeld des Notizbuchs den Knopf „Umbenennen“ (vorher schon so, nicht Teil des Pakets).
- `reports/T-0813/SHA256.txt`.

## Hinweise / Grenzen
- Doppelte Rückfrage: Bei Speicherplatz („In den Papierkorb …“), Fotoalbum und Einstellungen fragt schon der vorbereitende Knopf (Beschriftungsregel „papierkorb“/„zurücksetz“), danach der eigentliche Ja-Knopf. Sicher, aber eine Karte zu viel – nicht geändert.
- Felder in Aufklapp-Menüs wurden außer `prog-saveas-path` nicht systematisch auf eingetippte Orte durchsucht.
- Der Plattenwächter aus T-0808 erkennt Schreibvorgänge (Speichern, `WriteAll…`) nicht, nur Löschen/Verschieben – seit Korrekturrunde 1 ergänzt durch `T0813SchreibWaechter` (Grenzen dort).
- 49 Zeilen der Tabelle sind OFFEN (s. Punkt 4).

## Korrekturrunde 1
Gleicher Zweig, neue Kopie ab 472ac80bb. Jeder Fund mit Test, der auf dem alten Stand rot ist (`reports/T-0813/k1-app-rot-vorher.txt`: **7 von 18 rot** – alle 7 neuen Tests; grün nur die 11 unveränderten E2E-Tests aus Runde 1; `k1-kern-rot-vorher.txt`: Schreibwächter rot). Für den Rotlauf wurde `src/` auf 472ac80bb zurückgestellt; im Export-Wächter stand dabei statt `TargetsFor` die alte Vorhersage „nur Titel + Endung“.

- **S1 – Exporte schreiben nicht nur „Titel + Endung“.** `ProgramExport` hat jetzt `Targets` (`TargetsFor(d, datei)`), alle Programme durchgesehen und annotiert: Rezepte `woche`/`kochbuch`/`liste-txt`/`liste-csv` („Titel – Kochbuch.pdf“ usw.), Grundriss `obj` (+ `.mtl`) und `ifc` (+ `.plan.json`, `.info.json`), Comic `frames` (`stamm-NN.png` je Feld), Video-KI `mp4` (+ `.json`). `PlatteJetzt` prüft ALLE Ziele, die Karte nennt die vorhandene(n) Datei(en) und „wird/werden überschrieben“. Werkzeug `exportieren` nimmt einen Namen, bei dem KEINE der Zieldateien da ist (`FreierZielname`).
  Tests: `T0813Korrektur1_Ui.Kochbuch_export_overwrite_asks`, `Obj_mtl_export_overwrite_asks` (nur die .mtl liegt da → Karte nennt sie), `Mcp_export_liste_never_overwrites` (liste-txt → „Liste (2) – Einkaufsliste.txt“, alte byte-gleich); Wächter über ALLE registrierten Exporte `T0813ExportZiele_Ui.Every_export_writes_exactly_its_targets` (jedes Programm, jede Vorlage, im Testordner ausgeführt, vorhergesagt == tatsächlich geschrieben, auch beim zweiten Mal über vorhandene Dateien). Ergebnis `reports/T-0813/k1-exporte.txt`: **159 Exporte geprüft, 21 nicht ausführbar** (IFC braucht Einrichtung, typst/FFmpeg fehlen im Testmodus, leere Dokumente – dort nur Quelltext-Durchsicht).
- **S2 – Plan-Weg prüft direkt vor jedem Klick neu.** `PlatteJetzt(name, page)` nimmt die Seite als Parameter (nicht mehr `CurrentView`). `ClaudeRunPlan` prüft vor jedem `klick`-Schritt erneut; ist jetzt eine Plattenwirkung da, die die Plan-Karte nicht genau so gezeigt hat (`ClaudePlan.Gezeigt`), kommt die Zustimmungskarte; „Nein“ beendet den Plan („Nicht bestätigt“), nichts geändert. „Ausführen“ auf der Plan-Karte deckt nur die dort gezeigte Wirkung.
  Test: `T0813Korrektur1_Ui.Plan_rechecks_export_before_click` (Schritt 1 setzt den alten Titel zurück, Schritt 2 exportiert „bible“ – die bearbeitete Datei bleibt bei Nein byte-gleich, Ja überschreibt; genau eine Karte mit „überschrieben“ und Dateinamen).
- **M1 – Wächter für Überschreiben durch Schreiben.** Neu `tests/Trendo.Core.Tests/T0813SchreibWaechterTests.cs`: sucht Knopf-Handler (gleiche Muster wie T-0808), die direkt oder eine Ebene tief (eindeutige App-Methode, Parameter → Schreibziel verfolgt) an einen **eingetippten Ort** schreiben (`File.WriteAll*/AppendAll*/Create/Open/Copy`, `AtomicFile.WriteAll*`, `TextFileCodec.Save`; Ziel = erstes Argument, lokale Variablen bis 3 Ebenen aufgelöst, eingetippt = `Need(feld…)`, `Typed(…)`, `feld.Text`). Gegen Fehlalarme: nur das ZIEL zählt (eingetippter Inhalt an festem Ort nicht), Export-Einträge laufen über den Laufzeit-Wächter, erkannter Selbstschutz (freier Name, Abbruch bei vorhandener Datei) gilt als sicher. Erster Rohlauf ~58 Funde, danach 11; davon Zustand (`ed-save`/`ed-saveas`), Selbstschutz (`ce-new`, `ms-beat-save`, `ms-roll-save`), 3 begründete Ausnahmen (`inv-create`, `er-create`, `web-fontsource-holen`) und **3 echte Lücken, behoben**: `typst-run` und `din-run` (Brief mit gleichem Titel/Betreff ersetzte still den früheren in „Dokumente“) und `bc-srt` (vorhandene „…versetzt.srt“ neben der eingetippten Datei wurde ersetzt) → freier Name „…-2“ (`FreierStamm`). Test: `T0813Korrektur1_Ui.Typed_name_buttons_never_overwrite` (rot vorher).
  Mutationsprobe (`reports/T-0813/k1-m1-mutation.txt`): neuer Knopf `t0813-probe` mit `File.WriteAllText(Need(feld, …))` und entfernter Schutz in `din-run` → Wächter rot mit genau diesen beiden; danach zurückgesetzt, grün.
  **Ehrlich, was er nicht sieht:** Aufrufketten tiefer als eine App-Methode, Kern-Methoden, die intern schreiben, mehrdeutige Methodennamen (Überladungen), Menüeinträge mit Delegat (z. B. `prog-saveas` über `a.SaveAs` – deshalb aus „Zustand“ gestrichen, abgedeckt durch `PlatteJetzt` + `T0813Luecken_Ui`), Ziele aus Feldern der Klasse statt lokaler Variablen und Orte aus der Dateiauswahl. Er ist eine Heuristik und ersetzt keine Durchsicht.
- **M2 – Editor hat keine Versionen.** `EdDoc.KiGeaendert` wird in `KiStepGuarded` gesetzt, wenn sich der Text während eines Claude-Schritts ändert, und beim Speichern gelöscht. `ed-save`/`ed-saveas` fragen dann („… den Text, den Claude geändert hat, … ersetzt (der Editor hebt keine alte Fassung auf)“). Speichern der Person ohne Claude-Änderung bleibt ohne Rückfrage. Tabelle: neue Zeilen `ed-save`/`ed-saveas` (Zustand), Ausnahmezeile eingeschränkt. Test: `T0813Korrektur1_Ui.Editor_save_after_claude_edit_asks`. `KiStepGuarded` nur um diese Merkzeilen ergänzt (Fokuslogik unverändert, T0811/T0812 grün).
- **Leicht:**
  - „bedient das Element“ geschärft (`T0813ZustimmungAbdeckung.Bedient`): es zählt nur ein echter Aufruf über den Claude-Weg mit genau dieser Kennung (`PlatteE2E.Klick/Nein/Ja(w, m, "id")`, `Call(m, "klicken", Ziel(…))`, `["ziel"] = "id"`, `[[trendo:klick | id]]`, Werkzeug über `Rufe`/`Call`), nicht mehr nur Text im Rumpf. Mutationsprobe `reports/T-0813/k1-bedient-mutation.txt` (Kochbuch-Zeile auf den OBJ-Test umgebogen → rot).
  - `Kinderprofil_keine_Plattenwirkung` löscht seinen Testordner.
  - **Warum vorher 8 statt 6:** T-0808 zählte 6 Bereiche. Die Tabelle dieses Pakets zählt jeden Bereich mit mindestens einem E2E-Test; dazu gehören auch die beiden T-0808-Tests für das Werkzeug `exportieren` („Claude-Werkzeuge“) und für Menüeinträge ohne feste Kennung („Menüs ohne feste Kennung“). T-0808 hatte sie geprüft, aber nicht als eigene Bereiche aufgeführt. Es wurde also nichts doppelt gezählt; es ist nur eine feinere Einteilung.
  - Nebenbefund (nicht geändert): Bei offenem Claude-Bereich überlappt im Notizbuch das Titelfeld den Knopf „Umbenennen“.
  - Weiterer Nebenbefund (nicht geändert): Die Seitenleiste des Sendeablaufs (`bc-srt-path`) ist für die Brücke bei offenem Claude-Bereich nicht erreichbar. Der Test drückt `bc-srt` deshalb direkt. Typst-Felder sind nach dem Setzen leer, weil die Karte neu aufbaut.
- Zusätzlich: Die Heuristik T-0764 (`RechteKernFix12`) schlug zunächst auf den Methodennamen `ExportFree` an (Muster `Export…(`), obwohl die Methode nichts schreibt. Sie heißt jetzt `FreierZielname`, die Ausnahmeliste bleibt unverändert.

### Tests Korrekturrunde 1
- Build: 0 Fehler.
- **Kern gezielt** (gleicher Filter wie oben, inkl. `T0813SchreibWaechter`): **536 bestanden, 0 Fehler** (`reports/T-0813/k1-kern-gezielt.txt`); `T0777StilleTests` 4/4.
- **App gezielt** (61 Klassen: die 48 aus Runde 1 + `T0813Korrektur1_Ui`, `T0813ExportZiele_Ui`, `T0782Gegenpruefung2_Ui`, `ClaudePrograms_Ui`, `DinBriefUi`, `Runde2ToolsUi`, `LetterProUiTests`, `BueroEchtlauf_Ui`, `T0740_Ui`, `SPEC15_Ui`, `SPEC01_Ui`, `T0787Rezepte_Ui`, `T0697ComicPodcast_Ui`): **292 gesamt, 0 Fehler, 1 übersprungen** (T-0787 ECHT, braucht lokales Ollama) – `reports/T-0813/k1-app-gezielt.txt`. Dieser Lauf war vor der Umbenennung `ExportFree` → `FreierZielname`. Danach neu gebaut und die betroffenen Klassen (T0813*, T0808ZustimmungPlatte_Ui) erneut gestartet: **33/33** (`k1-app-nach-umbenennung.txt`).

## Korrekturrunde 2
Gleicher Zweig, neue Kopie ab ae729ee27. Für den Rotlauf wurde `src/` auf ae729ee27 zurückgestellt (`git stash -- src/`). Ergebnis `reports/T-0813/k2-app-rot-vorher.txt`: **5 von 6 rot** – N1, N2 (Rückgängig/Wiederholen), M-a, Plan-Neuprüfung nach „Ja“ und der Export-Wächter. Grün blieb nur `Editor_person_undo_then_claude_save`; der Test hält eine Entscheidung fest (siehe N2) und ist kein Fehlernachweis.

- **N1 – Zwischendateien neben dem Ziel.** `FilmPdf` schreibt die `.typ` jetzt in einen eigenen Zwischenordner (`TempDir.Create("trendo-pdf-drehbuch-")`). Typst übersetzt dort, danach wird nur das PDF ins Ziel kopiert. Die „Titel.typ“ der Person bleibt unberührt. Durchgesehen wurden alle Exporte mit Werkzeug und Zwischendatei:
  - **Grundriss `ifc`:** schrieb `.plan.json` und `.info.json` neben das Ziel. Beide liegen jetzt im Zwischenordner `trendo-3d-ifc-`. Die Targets sind wieder nur die `.ifc`.
  - **Schnitt-Export (FFmpeg):** wählt jetzt einen Stamm, unter dem weder `.mp4` noch `.srt` existiert (`FreierStamm`).
  - **`path + ".tmp"`:** Gleich behandelt wurden alle Stellen, an denen ein Export oder Speichern `path + ".tmp"` neben das Ziel schrieb und danach verschob. Eine vorhandene „Datei.pdf.tmp“ der Person wäre dabei ersetzt und gelöscht worden. Gefunden hat sie der Köder-Lauf des Wächters. Neu ist `AtomicFile.TempFor(path)`, ein eindeutiger Name `…<guid8>.tmp`. Er wird jetzt verwendet in:
    - Kern: `AtomicFile`, `DocxFormat`, `OdtFormat`, `SlideOdp`, `Letters`, `LetterPdf`, `Zeitleiste`, `GameDocument`, `ComicBook` (2×), `Sys10`
    - App: `TimelineCanvas`, `ScreenGrab`, `KreativVektor`
  - **Nicht geändert:** Eigene Einstellungs- und Zustandsdateien von Trendo in seinen eigenen Ordnern.
  - **Test:** `T0813Korrektur2_Ui.Film_pdf_keeps_persons_typ` (Typst-Ersatz über `ToolExeOverride`/`ToolRunOverride`, Vorlage „kurzfilm“, vorhandene „Beispiel-Kurzfilm.typ“ bleibt beim ersten Export und beim Überschreiben nach „Ja“ byte-gleich). Für IFC zusätzlich die Köder im Export-Wächter.
- **N2 – Editor-Kennzeichen über Rückgängig/Wiederholen.**
  - **Neue Merker:** `EdDoc` merkt sich `Gespeichert` (den Inhalt beim Öffnen oder letzten Speichern). `EdApply` übernimmt `KiGeaendert` und `Gespeichert` beim Neuaufbau pro Datei (Schlüssel = voller Pfad).
  - **Auslöser:** `KiStepGuarded` setzt das Kennzeichen jetzt für jedes Editor-Dokument, dessen Text sich im Claude-Schritt geändert hat. Das gilt auch, wenn der Schritt Rückgängig oder Wiederholen war.
  - **Bedingung für die Karte:** Sie kommt, wenn Claude den Text seit dem Speichern verändert hat **und** der Text sich vom gespeicherten Inhalt unterscheidet.
  - **Entscheidung:** Hat die Person Claudes Änderung vollständig zurückgenommen, schreibt „Speichern“ nur den alten Inhalt erneut. Es geht nichts verloren, deshalb kommt keine Karte. Bleibt etwas von Claude im Text, kommt die Karte. Das gilt bei teilweisem Rückgängig und auch, wenn die Person danach selbst weitertippt.
  - **Tests:**
    - `Editor_undo_redo_keeps_claude_mark`: Claude setzt den Text, dann ed-undo, ed-redo, ed-save → Karte, Nein → byte-gleich. Vorher rot.
    - `Editor_person_undo_then_claude_save`: Claude ändert, die Person nimmt zurück, Claude speichert → keine Karte, Datei unverändert. Claude ändert erneut und die Person tippt dazu → Karte.
- **M-a – Bildstudio „Neuestes Bild (.png)“.** Der Export hat Targets `[f, f + ".json"]`, wenn das Quellbild eine `.json` hat. Test: `Bildstudio_png_json_overwrite_asks` (nur `….png.json` liegt da → Karte nennt sie, Nein → byte-gleich, Ja → neu). Vorher rot.
  - **Ausgeführte Exporte (`reports/T-0813/k2-exporte.txt`):** jetzt **172 statt 159**.
    - Vorbereitet im Testordner: Bild-KI png/zip, Video-KI mp4, Serienkarten, Nachhilfe csv, PDF-Werkstatt pdf/vergleich, POD png, KI trainieren json/pred.
    - Mit Werkzeug-Ersatz: Typst, IFC, FFmpeg-Videoexport.
  - **Nicht ausführbar: 8.** Je ein Satz Grund steht in der Liste `VonHand` im Test und in `k2-exporte.txt`. Der Test ist rot, wenn einer davon doch ausführbar wird oder ein nicht ausführbarer ohne Satz bleibt.
    - Bilder erkennen md/csv: Zustand des Fensters
    - Code-KI patch: geöffneter Projektordner
    - KI trainieren md: Trainingslauf mit Prüfanteil
    - Podcast rss: Aufnahme
    - Ton mp3/flac/ogg: echtes FFmpeg. Die WAV-Zwischendatei liegt in Trendos eigenem Ton-Zwischenordner.
- **M-b – Wächter streng.**
  - **Was als Wirkung zählt:** neu, geändert **und gelöscht**, im Zielordner **und außerhalb** (ganze Testwurzel = Datenordner).
  - **Ausnahmen, mit Grund im Test (`Eigene`):**
    - `audit`: Protokoll, nur anhängen
    - `cache\moebel`: Trendos Möbel-Zwischenspeicher
    - `Projekte\PDF-Werkstatt\Ergebnisse`: eigener Ergebnisordner mit freiem Namen, danach Kopie ins Ziel
  - **Zweiter Lauf:** Die Ziele liegen schon da, und daneben liegen Köder (Titel.typ, Titel.json, Ziel.tmp …). Ein geänderter oder gelöschter Köder ist rot.
  - **Mutationsprobe (`reports/T-0813/k2-exporte-mutation.txt`):** Mit dem alten `FilmPdf` (schreibt `Titel.typ` neben das Ziel und löscht sie) ist der Wächter rot: „film-programm/pdf: … geändert/gelöscht [… Beispiel-Kurzfilm.typ]“. Danach wurde zurückgestellt, und er ist grün.
- **Leicht:**
  - **Erneute Prüfung nach „Ja“:** `ClaudeRunPlan` vergleicht nach dem „Ja“ auf der Karte `PlatteJetzt` erneut. Hat sich das Ziel geändert, fragt Trendo noch einmal mit dem neuen Text. Nach drei Runden bricht es ab („nichts geändert“). „Nein“ beendet den Plan.
    - **Test:** `Plan_rechecks_after_yes`, vorher rot. Die Person benennt das Dokument vor „Ausführen“ über das Titelfeld um → Karte für „SpielBeta.md“. Während die Karte offen ist, benennt sie es zurück und drückt Ja → zweite Karte für „SpielAlpha.md“ → Nein. Beide Dateien bleiben byte-gleich.
  - **`Gezeigt`:** `plan.Gezeigt` ist jetzt ein Wörterbuch Schritt → Text. Das Neuzeichnen ersetzt statt anzuhängen, der Vergleich gilt je Schritt.
- Fokuslogik (`KiStepGuarded`, `KiWatchFocus`, `KiGiveBackFocus`) bleibt unverändert, nur die Merkzeilen für den Editor wurden erweitert. T0811/T0812 sind grün.

### Tests Korrekturrunde 2
- Build: 0 Fehler.
- **Kern gezielt** (Filter aus Runde 1 plus `T0788`, `OfficeConvert`, `BueroTests`, `LetterDesignPdf`, `T0697`, `GameDocument`, `Sys10`, `T0799Docx`, `ProgramSafety`, `ProgramCrash`, `T0223`, `Pilot_TextLook`, `BackupTimeline` für die geänderten Kern-Dateien): **738 bestanden, 0 Fehler, 4 übersprungen** (`reports/T-0813/k2-kern-gezielt.txt`); `T0777StilleTests` **4/4** (`k2-kern-stille.txt`).
- **App gezielt** (73 Klassen: die 61 aus Korrekturrunde 1 + `T0813Korrektur2_Ui`, `IfcUi`, `IfcViewUi`, `FilmStudio_Ui`, `FilmSchnitt_Ui`, `FilmDelivery_Ui`, `KreativStudios2_Ui`, `T0790_FluxBildKi_Ui`, `T0792_BildKiRest_Ui`, `VideoSchnitt_Ui`, `SchnittEditor_Ui`, `GameProgramUiTests`): **335 gesamt, 0 Fehler, 1 übersprungen** (T-0787 ECHT, braucht lokales Ollama) – `reports/T-0813/k2-app-gezielt.txt`.
- Offen: Die Abdeckungstabelle (`T0813ZustimmungAbdeckung`) hat für die neuen K2-Tests keine eigenen Zeilen bekommen. Die betroffenen Aktionen (`prog-export-pdf`, `prog-export-png`, `ed-save`) waren dort schon geführt.

## Korrekturrunde 3
Gleicher Zweig, neue Kopie ab b9dda659. Für den Rotlauf wurde `src/` auf b9dda659 zurückgestellt; die neue Probe für `AtomicFile.Zwischen` gibt es dort noch nicht und war dabei ausgelassen.
- Rot vorher, App (`reports/T-0813/k3-app-rot-vorher.txt`): **4 von 5 rot**. Grün blieb nur der Gegenfall, in dem die Person das Format selbst ändert.
- Rot vorher, Kern (`k3-kern-rot-vorher.txt`): **7 von 7 rot**. Nach drei Versuchen lagen jeweils drei `….tmp`-Reste neben der Datei.

- **M1 – Format zählt als Änderung durch Claude.**
  - **Neue Merker:** `EdDoc` merkt sich `GespeichertInfo` (Kodierung, BOM und Zeilenende beim Öffnen bzw. letzten Speichern).
  - **Prüfung:** `Ungespeichert` vergleicht Text **und** Format mit dem gespeicherten Stand.
  - **Auslöser:** `KiStepGuarded` setzt `KiGeaendert` auch, wenn ein Claude-Schritt nur das Format ändert. Das gilt für `auswaehlen` bei `ed-eol`/`ed-enc` und für `klicken` bei `ed-bom`.
  - **Rückgängig/Wiederholen:** `EdApply` übernimmt die Merker auch hier.
  - **Kartentext:** „den Text (Inhalt oder Format), den Claude geändert hat, … ersetzt“.
  - **Tests in `T0813Korrektur3_Ui`:**
    - `Claude_format_change_asks` für `ed-eol` → CR und `ed-enc` → UTF-16 LE: Karte, „Nein“ byte-gleich, „Ja“ schreibt das neue Format.
    - `Claude_bom_change_asks`: Karte, „Nein“ byte-gleich.
    - `Person_format_change_no_card`: Die Person stellt LF ein, Claudes Speichern kommt ohne Karte und schreibt LF.
  - **ANSI, nebenbei geklärt:** Es gab keinen Datenverlust, weil `TextFileCodec.Save` vor dem Schreiben prüft, ob jedes Zeichen in Windows-1252 existiert (`CanAnsi`). Ist das nicht so, bricht Speichern mit „Der Text enthält Zeichen, die es in ANSI nicht gibt. Bitte als UTF-8 speichern.“ ab, und die Datei bleibt unberührt. Es gibt **keinen stillen Rückfall** auf die alte Kodierung: Auswahl und Dokument stehen danach weiter auf ANSI, nur das Speichern wird abgelehnt.
    - Test `Claude_ansi_with_unsupported_chars`: Kyrillisch und Emoji, Claude wählt ANSI → Karte; „Nein“ byte-gleich; nach „Ja“ Meldung, Datei byte-gleich.
- **M2 – Zwischendateien räumen sich auf.**
  - **Neue gemeinsame Hilfe:** `AtomicFile.Zwischen(ziel)` liefert eine `Zwischendatei` (eindeutiger Name, `IDisposable`).
  - **Aufräumen:** Ist sie am Ende des `using`-Blocks noch da (Schreiben oder Verschieben gescheitert), wird sie gelöscht. Nach erfolgreichem Verschieben gibt es nichts mehr zu löschen.
  - **Pflichtweg:** `TempFor` ist jetzt privat; die Hilfe ist der einzige öffentliche Weg zu einer Zwischendatei, so kann kein Aufrufer das Aufräumen vergessen.
  - **Umgestellt, alle 14 Stellen aus Runde 2:**
    - Kern: DocxFormat, OdtFormat, SlideOdp, Letters, LetterPdf, Zeitleiste, GameDocument, ComicBook (2×), Sys10 (docx, xlsx)
    - App: TimelineCanvas, ScreenGrab, KreativVektor
  - **Tests in `T0813Zwischendatei` (Kern):**
    - `Failed_write_leaves_no_temp` für docx, odt, odp, Brief-docx, Brief-PDF, Ooxml-docx und Ooxml-xlsx. Zuerst eine Gegenprobe ohne Schreibschutz (der Weg schreibt wirklich). Dann ist das Ziel schreibgeschützt, es gibt drei Versuche. Danach liegt nur das Ziel im Ordner, byte-gleich und weiter schreibgeschützt.
    - `Zwischen_cleans_up`: Die Hilfe selbst räumt nach einem Fehler auf; nach erfolgreichem Verschieben bleibt nichts übrig.

### Tests Korrekturrunde 3
- Build: 0 Fehler.
- **Kern gezielt** (Filter aus Runde 2 plus `AtomicFile`, `ChildWrite`, `T0714`, `T0715`, `Helfer`, `TextFile` für die Speicherwege; enthält `T0813Zwischendatei`): **785 bestanden, 0 Fehler, 4 übersprungen** (`reports/T-0813/k3-kern-gezielt.txt`); `T0777StilleTests` **4/4** (`k3-kern-stille.txt`).
- **App gezielt** (74 Klassen: die 73 aus Runde 2 + `T0813Korrektur3_Ui`): **340 gesamt, 0 Fehler, 1 übersprungen** (T-0787 ECHT, braucht lokales Ollama) – `reports/T-0813/k3-app-gezielt.txt`.

## Korrekturrunde 4
Gleicher Zweig, neue Kopie ab 8cb99d141. Rotlauf mit `src/` auf 8cb99d141 (`reports/T-0813/k4-app-rot-vorher.txt`): **6 von 9 rot**. Das sind alle Fälle, in denen eine fremde, vorhandene Datei ersetzt wird, dazu das beschreibbar gebliebene Pfadfeld. Grün blieben nur die drei Gegenfälle (eigene Datei anders geschrieben ×2, neuer Pfad).

- **S1 – Editor schreibt an einen anderen, vorhandenen Ort.** In `PlatteJetzt` gilt für `ed-save`/`ed-saveas`:
  - **Fremde Datei:** Ist das Ziel nicht die offene Datei und existiert es, kommt **immer** die Karte. Das gilt unabhängig von `KiGeaendert`/`Ungespeichert`. Die Karte nennt die Datei: „den Text aus dem Editor als „andere.txt“ … – die vorhandene Datei „andere.txt“ wird ersetzt“.
  - **Eigene Datei:** gilt nur, wenn der echte Endpfad gleich ist. `EdGleicheDatei` vergleicht über `FinalPath` (Junctions, Kurznamen, `..\`, ohne Groß/klein unter Windows).
  - **Unveränderte Regeln:** Die bisherige Regel aus Runde 2 und 3 bleibt (Claude hat Inhalt oder Format geändert → Karte), ebenso der Gegenfall „neuer Pfad“: neue Datei, keine Karte.
  - **Weitere Wege:** Gilt auch für `ed-save` einer unbenannten Datei mit Pfad im Feld, für Strg+S (derselbe Weg) und über `PlatteJetzt` für den Plan-Weg.
- **Härtung Pfadfelder:**
  - Claude trägt in kein Pfadfeld etwas ein (`ClaudePfadfeld`), über die Brücke (`feld_setzen`) wie im Plan (`feld`). Das gilt auch, wenn `Wrap` scheitert und das Feld darum beschreibbar bleibt.
  - Die Seite bietet Claude Pfadfelder nicht mehr als Feld an.
  - Der Plan-Schritt `feld` beachtet jetzt auch `IsReadOnly`; vorher prüfte er nur `IsEffectivelyEnabled`.
  - Die Person kann solche Felder weiter selbst ausfüllen.
- **Tests (`T0813Korrektur4_Ui`, Bedienstufe Profi, echte Brücke bzw. Plan):**
  - `Saveas_foreign_existing_asks` (genau der Ablauf aus der Prüfung): Karte, „Nein“ byte-gleich, „Ja“ überschrieben.
  - `Saveas_foreign_after_full_undo_asks`
  - `Saveas_from_recent_asks` (Zuletzt-Liste)
  - `Save_unnamed_to_foreign_asks`
  - `Plan_saveas_foreign_asks`: Die Plan-Karte nennt „andere.txt … ersetzt“. Wählt die Person danach eine dritte vorhandene Datei, kommt vor dem Klick die Karte; „Nein“ lässt beide byte-gleich.
  - `Claude_never_types_path`, auch mit beschreibbar gebliebenem Feld.
  - Gegenfälle: `Saveas_own_file_other_spelling_no_card` (Groß/klein und `..\`) und `Saveas_new_path_no_card`.
  - Ziehen auf das Feld setzt nur den Text (wie hier im Test); es gibt keinen eigenen Test dafür.

### Tests Korrekturrunde 4
- Build: 0 Fehler.
- **Kern gezielt** (Filter aus Runde 3 plus `PathField`): **824 bestanden, 0 Fehler, 4 übersprungen** (`reports/T-0813/k4-kern-gezielt.txt`); `T0777StilleTests` **4/4** (`k4-kern-stille.txt`).
- **App gezielt** (83 Klassen: die 74 aus Runde 3 + `T0813Korrektur4_Ui`, `T0800ClaudePlanUi`, `T0692_TextEditorUi` sowie alle Klassen, in denen Claude Felder setzt: `Claude3D_Ui`, `ClaudeGame_Ui`, `ClaudeLiveRegie_Ui`, `ClaudeMusik_Ui`, `MediaPro_Ui`, `StudiosAlle_Ui`): **482 gesamt, 0 Fehler, 1 übersprungen** (T-0787 ECHT, braucht lokales Ollama) – `reports/T-0813/k4-app-gezielt.txt`.

## Vorschlag `neuerungen/0.9.131.md`
```
# Trendo OS 0.9.131

## Claude fragt vor Änderungen an deinen Dateien – jetzt überall geprüft
- „Speichern unter“ in den Programmen: Tippt Claude einen Ort ein, fragt Trendo vorher und nennt Ordner und Dateinamen. Eine vorhandene Datei wird nur nach „Ja, machen“ ersetzt.
- „Exportieren“: Liegt eine der Exportdateien schon da, fragt Claude, bevor sie neu geschrieben wird – auch wenn der Export mehrere Dateien oder einen anderen Namen schreibt (z. B. „Titel – Kochbuch.pdf“, 3D-Modell mit Materialdatei). Neue Exporte wie bisher ohne Rückfrage.
- Arbeitet Claude einen Plan ab, prüft Trendo direkt vor jedem Schritt erneut, ob dabei eine vorhandene Datei ersetzt würde – und nach deinem „Ja“ noch einmal. Hat sich das Ziel inzwischen geändert, fragt Trendo neu.
- Editor: Hat Claude den Text geändert, fragt Trendo vor dem Speichern – der Editor hebt keine alte Fassung auf. Das gilt auch nach „Rückgängig“ und „Wiederholen“. Hast du Claudes Änderung ganz zurückgenommen, wird ohne Rückfrage gespeichert. Auch wenn Claude nur Zeilenende, Kodierung oder BOM umstellt, fragt Trendo vor dem Speichern.
- Editor „Speichern unter“: Liegt am gewählten Ort schon eine andere Datei, fragt Trendo immer, bevor Claude sie ersetzt – auch wenn Claude am Text nichts geändert hat. Claude trägt selbst keine Pfade ein, den Ort wählst du.
- Speichert Claude ein neues Dokument oder exportiert es, bekommt es einen freien Namen („… (2)“) – gleichnamige Dateien bleiben unverändert. Briefe mit gleichem Titel und verschobene Untertitel-Kopien überschreiben frühere Dateien nicht mehr („…-2“).
- Exporte legen Zwischendateien nicht mehr neben deine Dateien: Drehbuch-PDF, IFC-Modell und andere Exporte arbeiten in einem eigenen Zwischenordner bzw. mit eindeutigen Zwischennamen. Eine Datei wie „Titel.typ“ oder „Brief.pdf.tmp“ neben dem Ziel bleibt unverändert. Scheitert das Speichern (z. B. schreibgeschützte Datei), bleiben keine Zwischendateien liegen.
- Notizbuch: Eine gelöschte Seite bleibt gelöscht.
- Die Rückfrage nennt jetzt, was betroffen ist: Datei, Ordner, Foto, Notizbuchseite, Wissensseite, Lied.
- Geprüft wird das jetzt in 21 Bereichen von Anfang bis Ende: „Nein“ lässt alle Dateien unverändert, „Ja“ macht genau das Angekündigte.
- Kinderprofil: Claude darf dort weiterhin nichts an Dateien ändern.

## Ehrlich
- In 14 Bereichen (u. a. Abläufe, Forensik, Webdesign, Handy, TV, Spiele, Code mit KI) fragt Claude zwar ebenfalls, der Ablauf ist dort aber noch nicht von Anfang bis Ende geprüft.
- Windows-Papierkorb leeren und Setup-Stick beschreiben lassen sich nicht automatisch prüfen, ohne echte Daten zu löschen.
- Beim Löschen im Speicherplatz, im Fotoalbum und beim Zurücksetzen der Einstellungen fragt Trendo zweimal.
- „Speichern“ der eigenen offenen Datei fragt bewusst nicht – wie das automatische Speichern. Ausnahme: im Editor, wenn Claude den Text geändert hat.
- 8 von 180 Exporten konnten im Test nicht wirklich laufen (Bilder erkennen, Code-KI, Trainingsbericht, Podcast-Feed, Ton mit echtem FFmpeg). Sie sind von Hand durchgesehen, der Grund steht je Export in der Liste.
- Speichern im Editor als ANSI bricht ab, wenn der Text Zeichen enthält, die es dort nicht gibt (z. B. Kyrillisch, Emoji). Die Datei bleibt dann unverändert – Trendo wählt nicht still eine andere Kodierung.
- Der Prüflauf für Exporte sieht nur Trendos Datenordner und den Zielordner, nicht den Rest der Festplatte und nicht den Windows-Zwischenordner.
- Die Suche nach Knöpfen, die an einen eingetippten Ort schreiben, ist eine Heuristik: tiefe Aufrufketten und Menüeinträge sieht sie nicht.
```

## Abnahmekriterien
1. **Bestandsaufnahme** (`reports/T-0813/bestand.md`, Bereich/Aktion/Plattenwirkung/Zustimmung/E2E, neue Wege seit T-0808): **erfüllt**.
2. **Lücken geschlossen über den vorhandenen Mechanismus**, Ausnahmen begründet, Kinderprofil gesperrt: **erfüllt** für die gefundenen L1–L4; Grenze: Felder in Aufklapp-Menüs nur für `prog-saveas-path` geprüft.
3. **E2E je Bereich + Wächter**: **teilweise** – 21 Bereiche Ende-zu-Ende, 14 offen, 4 nur Ausnahme bzw. für Claude nicht erreichbar (vorher 8 in dieser Zählung, 6 laut T-0808); Wächter `T0813ZustimmungAbdeckung` rot bei neuer Aktion ohne Eintrag; 14 Bereiche offen.
4. **Nach Risiko geordnet, Rest offen benannt**: **erfüllt** (Bericht Punkt 4 und Tabelle, nie als erledigt ausgegeben).
5. **Fokus unverändert und grün, Stile, keine neuen Pinsel**: **erfüllt** (T0811/T0812-Klassen grün, keine Pinsel, nur Kartentext).
6. **Abgabe** (je Lücke Test vorher rot, gezielte Läufe grün, Renderbild, Vorschlag 0.9.131 mit „Ehrlich“, Zweig gepusht, Bericht): **erfüllt**.

## Berührte Dateien
- `src/Trendo.Core/W2/ClaudePlatte.cs`
- `src/Trendo.App/MainWindow.ClaudeBridge.cs`
- `src/Trendo.App/MainWindow.ClaudeOperate.cs`
- `src/Trendo.App/MainWindow.ProgramShell.cs`
- `src/Trendo.App/MainWindow.Helfer.cs`
- `tests/Trendo.App.Tests/T0813PlatteE2E.cs` (neu)
- `tests/Trendo.App.Tests/T0813ZustimmungE2EUiTests.cs` (neu)
- `tests/Trendo.App.Tests/T0813ZustimmungLueckenUiTests.cs` (neu)
- `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (neu)
- `tools/Trendo.Render/Program.cs` (Bildfall `zustimmung`)
- `reports/T-0813/**` (neu), `.gitattributes`
- Korrekturrunde 4: `src/Trendo.App/MainWindow.{ClaudeBridge,ClaudeOperate,Files}.cs`; `tests/Trendo.App.Tests/T0813Korrektur4UiTests.cs` (neu); `reports/T-0813/k4-*`, `SHA256.txt`
- Korrekturrunde 3: `src/Trendo.Core/AtomicFile.cs` und dieselben 13 Aufruferdateien wie in Runde 2 (Zwischendatei), `src/Trendo.App/MainWindow.{ClaudeBridge,Helfer}.cs` (Format); `tests/Trendo.App.Tests/T0813Korrektur3UiTests.cs` (neu), `tests/Trendo.Core.Tests/T0813ZwischendateiTests.cs` (neu); `reports/T-0813/k3-*`, `SHA256.txt`
- Korrekturrunde 2: `src/Trendo.App/MainWindow.{ClaudeBridge,ClaudeOperate,FilmStudio,FilmSchnitt,Helfer,KreativStudios2,KreativVektor,Spec01,Spec01Ifc}.cs`, `ScreenGrab.cs`, `TimelineCanvas.cs`; `src/Trendo.Core/{AtomicFile,Letters,LetterPdf}.cs`, `Office/{DocxFormat,OdtFormat,SlideOdp}.cs`, `Kreativ/ComicBook.cs`, `Programs/GameDocument.cs`, `Sys/Sys10.cs`, `Wissen/Zeitleiste.cs`; `tests/Trendo.App.Tests/T0813Korrektur2UiTests.cs` (neu), `T0813ExportZieleUiTests.cs`; `reports/T-0813/k2-*`, `SHA256.txt`
- Korrekturrunde 1: `src/Trendo.App/MainWindow.{ClaudeBridge,ClaudeOperate,ProgramShell,Helfer,Rezepte,Spec01,ComicStudio,KreativStudios3,DinBrief,Runde2Tools,Spec15}.cs`; `tests/Trendo.App.Tests/T0813Korrektur1UiTests.cs`, `T0813ExportZieleUiTests.cs` (neu), `T0813ZustimmungE2EUiTests.cs`; `tests/Trendo.Core.Tests/T0813SchreibWaechterTests.cs` (neu), `T0813ZustimmungAbdeckungTests.cs`, `T0808PlattenWaechterTests.cs` (Hilfen `internal`, Parameterliste je Methode); `reports/T-0813/k1-*`, `bestand.md`, `SHA256.txt`
- `tasks/T-0813-zustimmung-e2e.md`, `tasks/T-0813-zustimmung-e2e.bericht.md` (neu)
