# Bericht T-0821i: Etappe System und Menüleiste zusammengeführt (Ziel 0.9.139)

**Zweig:** `claude/T-0821i-system`, Basis main 957c0ea26 (0.9.138). Eigene Kopie in `%TEMP%\trendo-auftrag-T-0821i`, nach der Abgabe gelöscht.
**Zusammengeführt** (jeweils `git merge --no-ff`, in dieser Reihenfolge): `claude/T-0822-menueleiste` 16c5f6b57 → 324ddde39, `claude/T-0821a-system` c1e6c650b → 0f79a5c92, `claude/T-0821b-system` f98627358 → a40c27f10, `claude/T-0821c-system` 7d49f5c51 → 56f7d9bad.
**Eigene Commits:** 71961a947 (Zusammenführung baut wieder), dazu der Commit mit Sicherheitsbefunden, offenen Punkten, Tests, Belegen und diesem Bericht (Hash im Abschlusstext).

## 1. Konflikte und wie sie gelöst sind

| Merge | Dateien mit Konflikt | Lösung |
|---|---|---|
| T-0822 | keine | – |
| a | `.gitattributes`, `MainWindow.ProgramShell.cs`, `tools/Trendo.Render/Program.cs` | beide Seiten behalten; in der Hülle die Menüleisten-Regel aus T-0822 und die KI-Sicht aus a nebeneinander |
| b | 27 Dateien: gemeinsame Listen (`StudioCatalog`, `StudioIcons`, `CapabilityCatalog`, `IntelligencePromptModel`, `StudioKnowledge`, `StudioProfiles`, `StudioTeams`, `ClaudePlatte`, `PromptChips`, `W6`, `ProgramCatalog`, `studio_bilder.py`, `einfach-vorher-ausgeblendet.txt`), Zähl-Tests, Katalog, `requirements.yaml`, `STUDIOBILDER.json`, Render | alle Einträge beider Seiten, nichts doppelt, Reihenfolge a → b → c |
| c | dieselben 26 plus `T0815EinzelaktionenTests.cs` | wie bei b |

**Zähler addiert, nicht geraten** (Basis main → jetzt): `StudioCatalog.ById` 102 → 110 (PromptBar, Tests.cs), StudioFolds 80 → 88, `StudioOrder_Ui` „System & Sicherheit (14)“ mit den Unterbereichen „Programme & Geräte“, „Prüfen & Messen“, „Sicherheit & Daten“, PromptAction Adapter 126 → 134 und Partial 97 → 105, T0815 Tabelle 100 → 114 (a +4, b +6, c +4), neu 30 → 44, jetzt 95 → 109. `docs/programme/katalog.json` 150 Einträge, `KATALOG.md` „150 Programme in 107 Studios“. `STUDIOBILDER.json` 110 Einträge (an zwei Nahtstellen fehlte `},`). `requirements.yaml`: die 8 neuen Einträge stehen am Ende von `modules:`. `studio-capability-matrix.md` neu erzeugt (vorher standen zwei „Anzahl“-Zeilen mitten in der Tabelle; jetzt „108 Katalogeinträge, 134 registrierte Aktionen“).

**Nach dem Zusammenführen gefunden und behoben** (Commit 71961a947):
- `StudioKnowledge`: Die gemeinsame Schlusszeile `true),` fehlte bei Systemprotokolle und Fernzugriff (CS1525).
- **Namenskollision „ds“:** Drucker & Scanner (b) und Sicherung & Wiederherstellen (c) nutzten dasselbe Präfix (`DsSpec`, `DsWorkspace`, `ds-work` …, CS0111). Die Sicherung heißt jetzt `sb` (`Sb…`, `_sb…`, `sb-…`, `prog-cmd-sb-jetzt`, `sb-rueck-yes`, `sb-weg-yes`) in Seite, Test, Render, `ClaudePlatte`, T0813-Tabelle, `ProgramCatalog` und `einfach-vorher-ausgeblendet.txt`. Drucker & Scanner bleibt `ds`.
- `WindowsPapierkorb` gibt es im Kern (a) und in der App (c); Speicher nennt die Kern-Klasse jetzt voll (CS0117).

## 2. Menüleiste und neue Studios

- `T0822Menueleiste_Ui.Every_band_command_is_in_the_menu_for_all_programs` geht über `MainWindow.Programs` und damit über alle 8 neuen Programme in drei Stufen: Band unsichtbar, Befehle ⊆ Menü. Grün.
- Tests der neuen Studios mit eigenem `new MainWindow` (Kinderprofil) schalten wie `Ui.Open` die Knopfleiste an (`ProgramBand = true`), weil ihre Klick-Helfer echte Band-Knöpfe treffen: `T0821aAufraeumen_Ui.KindOeffnen`, `T0821bGeraete_Ui` (eigenes Fenster), `T0821cSichern_Ui.Kind`. Vorher rot: „an der Stelle liegt Border prog-band statt des Knopfs“ bzw. „Sequence contains no matching element“. Keine Prüfung geändert.
- **Kürzel-Konflikte aus b** (`T0710_MenuBar_Ui` rot): „Fehlersuche“ in Bluetooth und Drucker & Scanner lag auf Strg+Umschalt+F (in Trendo die Suche im System), „Scannen …“ auf Strg+Umschalt+S („Speichern unter“). Jetzt Strg+Umschalt+H (Fehlersuche) und Strg+Umschalt+E (Scannen, erst Vorschau). Tooltips angepasst.
- **T0813-Wächter** (rot: zwei neue Exporte aus c „nicht ausführbar und nicht durchgesehen“): `abgleich-programm/vorschau` läuft jetzt wirklich (Vorbereitung: zwei Ordner im Testordner, Vergleich mit Papierkorb-Ersatz abwarten). `datensicherung-programm/inhalt` steht mit Begründung unter „von Hand“ (braucht einen geöffneten Stand; schreibt nur die Zieldatei; mit echten Dateien geprüft in `T0821cSichern_Ui.Sicherung_click_to_files`).

## 3. Sicherheitsprüfung von T-0821a (c1e6c650b): drei mittlere Befunde

### Befund 1: `NoKi` und `KiNurSicht` ließen sich über „klicken“ umgehen
- Neu `src/Trendo.App/MainWindow.ClaudeNurPerson.cs`: `ClaudeNurPerson(page, control, name)` führt jedes Element auf seinen Befehl zurück: Knopf `prog-cmd-…`, Menüeintrag `menu-prog-cmd-…`, Überlauf-Kopie ohne Namen (über `MenuTag`), Spiegel im Windows-Stil (`OsSpiegel`) und Hauptschritt `prog-next` (die Hülle merkt sich beim Bau, welchen Befehl oder Export er auslöst). Abgelehnt werden `NoKi`-Befehle und bei `KiNurSicht` `prog-export*`, `prog-save`, `prog-saveas`.
- Geprüft in `BridgeControlGuard` (vor jeder Zustimmungskarte), in `ClaudePlanSafe` (Plan läuft nie ohne Klick) und in `ClaudeRunPlan` (auch nach „Ausführen“). Protokoll `claude.nur-person`.
- Vorher rot belegt: Claude exportierte über `klicken` auf `prog-export-csv` die **ungeschwärzte** Tabelle aus „Speicher aufräumen“ in den Projektordner; `ClaudePlanSafe` war für `[[trendo:klick | prog-cmd-dc-kategorien]]` wahr.
- **Eigene Kennzeichnung `NurPerson` statt `NoKi`:** `NoKi` heißt seit T-0780 nur „nicht als Schritt der lokalen KI anbieten“ (z. B. „Person“ im Stammbaum, „Buch“ in Referate – 23 Programme). T-0821a hatte `befehl` an `NoKi` gehängt; im Endlauf lauf2 wurden dadurch `T0780Gegenpruefung_Ui.Bridge_every_step_checked`, `T0780Gegenpruefung_Ui` (3. Gegenprüfung, Plan-Weg) und `T0788ClaudeSchutz_Ui.Plan_refused_then_allowed` rot: Claude durfte in älteren Programmen „Buch“ bzw. „Person“ nicht mehr anlegen (Rohlog `logs/lauf2-rot/`). Jetzt gibt es `ProgramCmd.NurPerson` (schließt die lokale KI mit aus); die 45 Befehle der acht System-Studios tragen `NurPerson`, `befehl`, `klicken`, Plan-Weg und Hauptschritt prüfen nur `NurPerson`. Ältere Programme verhalten sich wieder wie auf main.
- Folge für bestehende Tests: `T0821cSichern_Ui.Sicherung_platte` erwartete für „Jetzt sichern“ (NoKi) eine Zustimmungskarte, `T0821bGeraete_Ui.Claude_loest_systemknoepfe_nicht_aus` die innere Meldung von „Geräteliste einlesen“. Beides war genau der Umweg. Die Tests prüfen jetzt die strengere Regel (Ablehnung ohne Karte, nichts auf der Platte, Protokoll `claude.nur-person`); die Zählung der Ablehnungen zählt beide Protokollarten.

### Befund 2: Zustimmungsprüfung auf der falschen Seite
- `BridgeDone` und `BridgePage` prüfen zuerst `BridgeZurueckhalten(run)`: die offene Seite (`CurrentView`) und das Programm, dessen Meldung und Status zurückgehen (`BridgeKey(run)`), gegen `ClaudeBlockedPages`, `ClaudeSensitivePages` und `run.Allowed`. Sonst kommt nur `{"ok":true,"seite":…,"hinweis":"… private Inhalte …"}` zurück, Protokoll `claude.bruecke.zurueckgehalten`.
- Vorher rot belegt: Claude-Bereich auf „Autostart aufräumen“ ohne Zustimmung, ein Schritt auf einer freien Seite lieferte Meldung und Status von Autostart mit.

### Befund 3: Schwärzung
- `Authorization`/`Proxy-Authorization`: der ganze Wert bis zum Zeilenende, für jedes Verfahren, auch über Kommas und Anführungszeichen. Bewusst strenger als der Vorschlag `[^\r\n"']+`: Bei `Digest username="bob", response="…"` endete der Vorschlag nach `Digest username=` und ließ den Rest stehen.
- Adressen: `://` + alles bis zum letzten `@` ohne Leerzeichen – auch leerer Name (`redis://:pw@…`), Passwörter mit `@` und `/` (`https://u:p@ss/w@host/x` → `https://<geschwärzt>@host/x`).
- Folge: In `T0821a_Sicherheit.Ki_schwaerzen_ereignisse` stand „Kernel-Power 41“ in derselben Zeile hinter `Authorization: Bearer …` und wurde jetzt mitgeschwärzt. Der Satz steht im Test jetzt in der nächsten Zeile; alle Geheimnis-Prüfungen sind unverändert.

## 4. Offene Punkte aus den Berichten

### T0814-Wächter unter Last rot (aus c)
- **Ursache nachgewiesen:** Beim Aufbau der 3D-Druck-Seite meldet das Feld „Spulenpreis“ den gespeicherten Wert als Eingabe (`TextChanged`). `SetSpoolPrice` merkte ihn als Änderung, das entprellte Speichern schrieb `3d-druck\einstellungen.json` bis zu 0,7 s später – unter Last mitten in den Klick einer anderen Seite. Test `T0821iDruckEinstellungen_Ui.Ansehen_schreibt_nichts` war vorher rot („Nur Ansehen hat 3d-druck/einstellungen.json geschrieben“).
- **Behoben im Produkt**, nicht im Wächter: `SetSpoolPrice` tut nichts, wenn sich der Wert nicht ändert. Gegenprobe im selben Test: Eine echte Eingabe wird weiter entprellt gespeichert (0 Schreibvorgänge sofort, 1 nach der Wartezeit).

### Unbekannte KI-Felder (aus c: „behaltens“ statt „behalten“)
- Gemeinsame Stelle `AssistPlanner.FromKi` (auch `AssistChain.FromKi`): Jedes Feld in `args`, das die Aktion nicht kennt, steht unter „Nicht verstanden“, mit Vorschlag des ähnlichsten echten Felds (Editierabstand, höchstens ein Drittel anders), z. B. „Sicherungsauftrag anlegen: das Feld „behaltens“ gibt es nicht – gemeint ist wohl „behalten“ (…). Der Wert wurde nicht übernommen.“
- In Programmen mit KI-Aktionen führt die Oberfläche einen KI-Plan mit „Nicht verstanden“ schon heute nicht aus (`MainWindow.Assist.cs`: Phase „fehler“, „Es wurde nichts ausgeführt …“). Der Plan mit 5 statt 12 Ständen entsteht also nicht mehr still.
- Test `T0821iKiFelder` (4 Fälle), vorher 3 rot.

## 5. Tests

Release-Build: `dotnet build Trendo.sln -c Release --no-incremental` → 0 Fehler (`reports/T-0821i/logs/build-release-voll.txt`).

| Lauf | Ergebnis | Rohlog |
|---|---|---|
| Rot-Nachweis Kern (Korrektur zurückgenommen) | 10 von 17 rot (3 Authorization, 4 Adressen, 3 KI-Felder) | `logs/rot-kern-vorher.txt` |
| Rot-Nachweis App (Regel aus, Druck-Fix fehlt) | 6 von 6 rot | `logs/rot-app/` |
| Kern nachher | grün | `logs/gruen-kern-nachher.txt` |
| Endlauf lauf2 Kern | 758 bestanden, 0 rot, 7 übersprungen | `logs/lauf2-rot/kern.log`, `kern.trx` |
| Endlauf lauf2 App | 823 bestanden, **3 rot** (NoKi, siehe Befund 1), 15 nicht ausgeführt | `logs/lauf2-rot/` |
| Endlauf lauf3 Kern (nach `NurPerson`) | 758 bestanden, 0 rot, 7 übersprungen | `logs/lauf3/kern.log`, `kern.trx` |
| Endlauf lauf3 App (nach `NurPerson`) | 826 bestanden, 0 rot, 15 übersprungen (103 Klassen, 4 Gruppen) | `logs/lauf3/app.log`, `*.trx` |

Gezielte Klassen im Endlauf: alle T0821a/b/c- und T0821i-Klassen, T0822*, StudioOrder, StudioFolds, PromptBar, UebersichtEinfach, UebersichtVorschlaege, DeadButton, Density, ProgramCatalog, VorbildAnalysen, StudioBilder, StudioIcon, StudiosAlle, StudioTeams, StudioClick, StudioHeading, T0816*, T0771, T0777, RechteKern*, T0801AltRest, NoFixedUser, T0808*, T0813*, T0814*, T0815, ClaudeBridge*, ClaudeOperate, ClaudeProgramDoc, ClaudePrograms, ClaudeLiveSync, ClaudeWork, ClaudeLetter, T0788ClaudeSchutz, ProgramHeadDesign, ProfiRahmen, Letter*/Mail*/W1_Letter*, Sys13, OsStyles, T0710_MenuBar, SimpleMode, ProgramShell; wegen der geänderten KI-Planprüfung zusätzlich Assist, AssistChain, T0774KiDokument, T0779, T0780, T0781, T0782*, T0787, T0788*, T0820a/b/c, WissenStudios, T0719, T0728. Im Kern: T0821*, T0822, ProgramCatalog, VorbildAnalysen, T0816, T0771, T0777, RechteKern, T0801, NoFixedUser, T0808, T0813, T0814, T0815, ClaudeBridge, ClaudeActions, PromptAction, Tests, CapabilityCatalog, StudioKnowledge, W6Catalog, Katalog, Letter, Mail, QA015, QA019, Density, StudioOrder, ClaudeChatCore, ClaudeProgramsCore, T0754, Sys13, AssistChain, Assist, KiSchwaerzen. Kein Volltest.

Übersprungen (alle mit Grund, nur mit Umgebungsvariable bzw. Werkzeug): Typst-Echtläufe (3), Rechtschreib-Beleg, Mail-Beleg, T-0821a-Echtlauf am PC, T-0821c-Messung.

## 6. Bilder (`reports/T-0821i/bilder/`, alle selbst angesehen, `SHA256SUMS`)

Gerendert mit `tools/Trendo.Render` (`TRENDO_SHOT=seite`, 1600 × 1000, eigener Render-Ordner im Temp, Knopfleiste nach Standard aus, Stufe Profi; Beispieldaten über `TRENDO_SYS_DEMO`, `TRENDO_PROGTPL=beispiel`, `TRENDO_FS_DEMO`, `TRENDO_DS_DEMO`):

| Datei | SHA-256 (16) | gesehen |
|---|---|---|
| uebersicht-system-sicherheit.png | 6d3ba3eae019e983 | „System & Sicherheit (14)“, drei Unterbereiche, alle 14 Karten |
| speicher-aufraeumen.png | abe29e8f5a456f1b | Menüleiste mit „Einlesen“, „Aufräumen“; Kachelkarte, Liste; kein Band |
| autostart-aufraeumen.png | a1d0284e00be2a26 | Menüleiste „Lesen“, „Ändern“, „Vergleich“; 7 Autostarts mit Bewertung |
| systemprotokolle.png | 8497693f5d56fc56 | Gruppen Bluescreen, unerwartet aus, Absturz; Filter |
| bluetooth.png | 73a4d913c676fe67 | Hauptschritt „Geräte lesen“ golden neben „Speichern“; Geräte mit Akku |
| drucker-scanner.png | 9ee6572a202ad69e | Drucker, Warteschlange mit hängendem Auftrag; Menüs „Drucken“, „Scannen“ |
| fernzugriff.png | 0bc633f7729352dc | Gruppen, RDP-Profil ohne Passwort; Hauptschritt „Verbinden …“ |
| dateien-synchronisieren.png | ef56d26b3e984fc6 | Vergleich mit Kategorien und Richtung je Zeile |
| sicherung-wiederherstellen.png | 1084ad58416b17de | Auftrag, Stand mit „Prüfen“/„Öffnen“, Hinweis kein Systemabbild |

Benutzerpfade zeigt die Darstellung als „[Pfad ausgeblendet]“.

## 7. Neuerungen

Entwurf: `tasks/T-0821i-neuerungen-entwurf.md` („Nur noch Menüleiste“ zuerst, dann je Studio, „Außerdem“, „Ehrlich“ aus allen vier Berichten). Die Sätze sind gegen den Code geprüft (u. a. `Knopfleiste` in `UserSettings`, `view-band`, `prog-next`, Ribbon/Exporte der acht Programme, Kürzel, `FromKi`, `ClaudeNurPerson`, `SetSpoolPrice`).

## 8. Belege (SHA-256, erste 16 Zeichen)

| Datei | SHA-256 (16) |
|---|---|
| `reports/T-0821i/logs/lauf3/ergebnis.txt` (Beleg in `requirements.yaml`) | c957ef4485477dc8 |
| `reports/T-0821i/logs/lauf3/kern.trx` | 64475cc105994579 |
| `reports/T-0821i/logs/lauf2-rot/app.log` | 41a1421bee9d6cf3 |
| `reports/T-0821i/logs/build-release-voll.txt` | 61ea4152a6883fcb |
| `reports/T-0821i/logs/build-7.txt` (Bau nach `NurPerson`, 0 Fehler) | 149c64b28cf3fec3 |
| `reports/T-0821i/bilder/SHA256SUMS` | 7f365f0330c1e26f |

`requirements.yaml`: STUDIO-BLUETOOTH-01, -PRINTSCAN-01, -REMOTE-01, -FILESYNC-01, -BACKUP-01 jetzt IMPLEMENTED/TESTED mit Beleg lauf3 (DISKCLEAN, AUTOSTART, EVENTLOG standen schon so, Beleg T-0821a). QA-017, QA-019 und Code-Signing unverändert offen. Danach Beleg-Tests Kern (Evidence, DecisionRegister, T0777, Tests) 16/16 und Api 16/16 grün (`logs/lauf3/kern-requirements-nachher.txt`, `api-nachher.txt`).

## 9. Ehrliche Reste

- `datensicherung-programm/inhalt` läuft im T0813-Wächter nicht selbst (braucht Sicherung + Öffnen im Hintergrund); er steht mit Begründung unter „von Hand“ und ist im Studio-Test mit echten Dateien geprüft.
- Die Ähnlichkeitssuche für KI-Felder kennt nur Tippfehler-Abstand, keine Synonyme („anzahl“ statt „behalten“ bekommt keinen Vorschlag, wird aber gemeldet).
- Ein unbekanntes Feld lässt den ganzen KI-Plan in Programmen mit KI-Aktionen scheitern (so verhält sich die Oberfläche bei „Nicht verstanden“ schon vorher). Wer eine mildere Lösung will („Rest ausführen, Feld nennen“), müsste das gesondert freigeben.
- Schwärzung bis Zeilenende kann bei `Authorization` in einer langen JSON-Zeile auch harmlose Felder dahinter schwärzen. Gewollt („lieber zu viel“).
- `ClaudeSensitivePages`, `ClaudeBlockedPages` und `KiNurSicht` sind unverändert; Stammbaum, Nachhilfe und Code lernen haben eingeschränkte KI-Sichten ohne `KiNurSicht` (offen aus a).
- Kein Volltest (Vorgabe). Kein Test mit echtem Screenreader.
- Aus den vier Berichten weiter offen: EVTX ohne Meldungstexte, Autostart ohne Startauswirkung, Speicher ohne MFT, „Zuletzt benutzt“ in Einfach 4 statt 6 Karten, Befund 10 aus a ohne roten Test, Echteingriffe von b nur mit Ersatz, kein Systemabbild/inkrementell, Zeitplan nur als Erinnerung, Verschieben = Löschen + Neu, langsames Prüfen von Ordner-Ständen, Meldungsfeld schmal, LibreOffice fehlt auf dem Prüf-PC, MailFull `Read_program` wackelt gelegentlich (T-0822), CAD-Speichern-Knopf, Menü „Start“ in Tabelle/Präsentation.
- `%TEMP%\trendo-auftrag-T-0821a` gibt es nicht. Es gibt `%TEMP%\trendo-auftrag-T-0821a-2` mit nur `.git\sg-reviewed-diffs` – fremd oder aktiv, nicht angefasst.

## 10. Rust

**Rust eingesetzt: NEIN.** Zusammenführung, Brücken-Regeln, Planprüfung und Schwärzung sind Logik in der bestehenden C#-Oberfläche und im C#-Kern; es gibt keinen gemessenen Engpass, und eine Sprachgrenze würde Prüfung und Wartung nur erschweren (frühere Messung T-0821a: SHA-256-Duplikatsuche ≈ 212 MB/s, kein Rust-Bedarf).

## 11. T-0821i Nachtrag (Sicherheitsprüfung von 06428c6a5, vier Befunde)

Frische Kopie von `claude/T-0821i-system`, kein force, nicht nach main.

1. **HOCH – Pfad-Ausbruch in „Dateien synchronisieren“:** `FsStandDatei` baute den Dateinamen aus `p.Id` des Dokuments. Neu `src/Trendo.Core/Sys/DokumentIds.cs`: gültig sind nur Kennungen `^[A-Za-z0-9_-]{1,64}\z`; `Abgleich.Lesen` ersetzt andere durch eine feste Ersatzkennung („x“ + SHA-256, „Aktiv“ bleibt stimmig); der Dateiname ist jetzt der SHA-256 der Kennung (32 Hex-Zeichen), und `DokumentIds.Unter` prüft vor jedem Zugriff, dass der volle Pfad in `DataRoot\abgleich` bleibt. Alte Stand-Dateien (`<id>.json`) gab es nur in unveröffentlichten Ständen; ohne Stand-Datei löscht „Zweiseitig“ beim ersten Lauf nie.
2. **MITTEL – `Sicherung.AuftragsOrdner`:** wirft bei ungültiger Kennung oder ungültigem Ziel, das Ergebnis muss im Ziel liegen (`DokumentIds.Unter` → `SicherPfade.Innerhalb`); alle Wege zum Anlegen, Auflisten und Löschen holen den Ordner dort. `Pruefen` meldet „Die Kennung des Auftrags ist ungültig“, `Sicherung.Lesen` ersetzt ungültige Kennungen, `Staende` zeigt ohne gültiges Ziel bzw. Kennung keine Stände statt eines Fehlers. **Weitere Kennungen der acht Studios geprüft:** Pfade aus Kennungen gab es sonst nur in Fernzugriff (`Alias` → „trendo-“ + Id, wenn der Name nichts Verwertbares hat) – jetzt `DokumentIds.Sicher`, `Fernzugriff.Lesen` ersetzt ungültige Kennungen, die .rdp-Datei entsteht über `DokumentIds.Unter` im Verbindungsordner. Autostart-Sicherungen nutzen nur selbst erzeugte Kennungen (`BizJson.NewId`); Bluetooth, Drucker & Scanner, Speicher und Systemprotokolle bilden keine Pfade aus Kennungen (Scans prüfen ihren Ordner schon).
3. **MITTEL – Plan-Schritt prüft die falsche Seite:** `ClaudeRunPlan` beendet den Plan, sobald `CurrentView != plan.Page` („die Seite wurde gewechselt“), prüft `ClaudeNurPerson` mit `CurrentView` und wiederholt beides direkt vor `RaiseEvent` innerhalb von `KiStepGuarded`.
4. **MITTEL – Lücken in `ClaudeNurPerson`:** `ProgramFirstStep.Befehl` meldet den ersten Schritt per `HauptschrittMerken(knopf, "prog-cmd-…")` an (Speicher, Autostart, Systemprotokolle, Bluetooth, Drucker & Scanner, Fernzugriff); Knöpfe und Menüeinträge in der Seite, die eine NurPerson-Aktion starten, stehen in `SeitenKnoepfe` (z. B. `dc-ordner-knopf`, `bt-d-koppeln`, `sb-stand-pruefen-*`). Zusätzlich **in den Aktionen selbst**: `NurPersonSperre` am Anfang aller 40 Aktionen hinter NurPerson-Befehlen und in `GtWindowsWeg` lehnt ab, solange `_kiActing > 0` ist; `KiStepGuarded` meldet den Grund an Claude („zurückgenommen“). Reine Ansichtswechsel (`BtSetMode`, `DsSetMode`, `FzSetMode`) haben keine eigene Sperre – sie ändern nichts; als Befehl, Menüeintrag oder Knopf lehnt die Brücke sie weiter ab.

**Nebenbei gefunden (erster Endlauf rot, behoben):** Bluetooth, Drucker & Scanner und Fernzugriff hatten nur drei Claude-Startideen (`ClaudeEverywhere_Ui` verlangt vier, aus T-0821b, lag nicht in lauf3) – je eine ergänzt.

**Rot vor der Korrektur** (gleiche Tests gegen den Quellstand 06428c6a5; `logs/nachtrag/rot-kern.txt`, `rot-app.txt`): Kern 3 von 3 rot (`T0821iNachtrag`: Kennung „..\..\…“ blieb beim Laden, Auftragsordner außerhalb des Ziels, .rdp-Name mit Pfadzeichen). App 3 von 3 rot (`T0821iNachtrag_Ui`): Claude startete „Geräte lesen“ über den ersten Schritt (der Wächter nahm nur das Dokument zurück, gelesen war schon), öffnete die Ordnerwahl über „Ordner einlesen …“ in der Seite und klickte nach einem Seitenwechsel im Plan den Hauptschritt von Bluetooth (2 statt 1 Lesevorgänge). Nachher grün (`gruen-kern.txt`, `gruen-app.txt`).

**Endlauf Nachtrag** (Claude*, T0813*, T0814*, T0821*, T0822* und die Pflichtgruppe aus lauf3; 122 App-Klassen): **grün** – Kern 804 bestanden, 0 Fehler, 8 übersprungen (812); App 880 bestanden, 0 Fehler, 20 übersprungen (nur Echtläufe). Beleg `logs/nachtrag/endlauf/ergebnis.txt` (SHA-256 f0b5a2a55d636cda…), jetzt auch Beleg der fünf Module in `requirements.yaml`. Der erste Durchgang war rot (10 Tests: die Sicherungsseite ohne Ziel warf in `AuftragsOrdner`, dazu die Startideen) – Rohlogs `logs/nachtrag/lauf1-rot/`.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, Zweig `claude/T-0821i-system`
- Verwendete Sprachen: C# (.NET 10, Avalonia 12), Python nur für Hilfsskripte außerhalb des Repos
- Rust eingesetzt: NEIN (Grund siehe oben)
- Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende Architektur in C#; Änderungen sind UI-, Regel- und Regex-Logik
- Durchgeführte Tests: Rot-Nachweise Kern und App, gezielte Endläufe Kern und App, Release-Build ohne Fehler
- Gemessene Verbesserungen: keine Leistungsmessung nötig; Sicherheitslücken und Rotfälle geschlossen
- Offene Probleme: siehe „Ehrliche Reste“
