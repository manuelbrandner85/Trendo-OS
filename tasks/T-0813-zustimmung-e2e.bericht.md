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
- Der Plattenwächter aus T-0808 erkennt Schreibvorgänge (Speichern, `WriteAll…`) nicht, nur Löschen/Verschieben – neue Schreibwege fallen ihm nicht auf.
- 49 Zeilen der Tabelle sind OFFEN (s. Punkt 4).

## Vorschlag `neuerungen/0.9.131.md`
```
# Trendo OS 0.9.131

## Claude fragt vor Änderungen an deinen Dateien – jetzt überall geprüft
- „Speichern unter“ in den Programmen: Tippt Claude einen Ort ein, fragt Trendo vorher und nennt Ordner und Dateinamen. Eine vorhandene Datei wird nur nach „Ja, machen“ ersetzt.
- „Exportieren“: Liegt die Exportdatei schon da, fragt Claude, bevor sie neu geschrieben wird. Neue Exporte wie bisher ohne Rückfrage.
- Speichert Claude ein neues Dokument, bekommt es einen freien Namen („… (2)“) – eine gleichnamige Datei bleibt unverändert.
- Notizbuch: Eine gelöschte Seite bleibt gelöscht.
- Die Rückfrage nennt jetzt, was betroffen ist: Datei, Ordner, Foto, Notizbuchseite, Wissensseite, Lied.
- Geprüft wird das jetzt in 21 Bereichen von Anfang bis Ende: „Nein“ lässt alle Dateien unverändert, „Ja“ macht genau das Angekündigte.
- Kinderprofil: Claude darf dort weiterhin nichts an Dateien ändern.

## Ehrlich
- In 14 Bereichen (u. a. Abläufe, Forensik, Webdesign, Handy, TV, Spiele, Code mit KI) fragt Claude zwar ebenfalls, der Ablauf ist dort aber noch nicht von Anfang bis Ende geprüft.
- Windows-Papierkorb leeren und Setup-Stick beschreiben lassen sich nicht automatisch prüfen, ohne echte Daten zu löschen.
- Beim Löschen im Speicherplatz, im Fotoalbum und beim Zurücksetzen der Einstellungen fragt Trendo zweimal.
- „Speichern“ der eigenen offenen Datei fragt bewusst nicht – wie das automatische Speichern.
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
- `tasks/T-0813-zustimmung-e2e.md`, `tasks/T-0813-zustimmung-e2e.bericht.md` (neu)
