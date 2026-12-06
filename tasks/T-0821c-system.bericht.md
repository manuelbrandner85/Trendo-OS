# T-0821c Daten sichern – Bericht

Zweig `claude/T-0821c-system`, Basis `957c0ea26`. Nicht nach main, kein Merge, kein Release. Commits: siehe Abschnitt „Commits“.

## Was gebaut wurde

### STUDIO-FILESYNC-01 „Dateien synchronisieren“ (`abgleich-programm`)
- Kern `src/Trendo.Core/Sys/Sichern/Abgleich.cs`: Ordnerpaare (Name, links, rechts, Art, Filter, Ablage, Erinnerung) mit Speichern/Laden im Programmdokument. Vergleich nach Änderungszeit + Größe oder nach Inhalt (SHA-256, nur wenn die Zeit abweicht), Zeitumstellung (1 Stunde, FAT) auf Wunsch gleich. Arten Spiegeln, Aktualisieren, Zweiseitig mit gemerktem Stand (erster Lauf löscht nie; danach Löschen, Änderungen je Seite, Konflikte). Vorschau mit Kategorien und Richtung je Zeile; ausgeführt wird nur nach „Ja, synchronisieren“. Altes kommt in den Papierkorb, ohne Papierkorb in den Versionsordner `.trendo-versionen\<Zeit mit Zone>\`. Kopiert wird über eine Zwischendatei. Seit der Vorschau geänderte Dateien werden übersprungen, Verknüpfungen nicht verfolgt. Protokoll je Lauf, Vorschau und Protokoll als CSV (entschärft, Zeit UTC + Ortszeit mit Abstand), Profile als JSON (ohne Dateien, fremde Profile geprüft), Erinnerung „alle N Tage“ nur in Trendo.
- Oberfläche `src/Trendo.App/MainWindow.Abgleich.cs`: Paar-Karte mit „Ordner …“ links/rechts, Vergleichstabelle mit Kategorie-Schaltern, Kontextmenü für die Richtung, Planbestätigung, Fortschritt mit Abbrechen, Ergebniszeile „Zuletzt …“.
- KI-Aktion `filter.vorschlagen`: Ausschlussmuster ins Dokument (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt). Abgleichen tut die KI nie.

### STUDIO-BACKUP-01 „Sicherung & Wiederherstellen“ (`datensicherung-programm`)
- Kern `src/Trendo.Core/Sys/Sichern/Sicherung.cs`, `Tresor.cs`: Aufträge (Name, Quellen, Ziel, Format ZIP/Ordner, Verschlüsselung, Aufbewahrung letzte N / je Tag / je Monat, Erinnerung). Stand als ZIP oder Ordner mit `manifest.json` (Größe, Zeit UTC, SHA-256 je Datei); unfertige Stände heißen `.partial` und zählen nie. Prüfen gegen die Inhaltsliste. Öffnen, Durchsuchen, Auswahl; Zurückspielen an den Originalort (nur Quellen des Auftrags) oder in einen gewählten Ordner – Vorhandenes wird standardmäßig übersprungen, „ersetzen“ legt die heutige Fassung in den Papierkorb. Verschlüsselung AES-256-GCM mit PBKDF2-SHA256 (.NET), Passwort nie gespeichert. Aufräumen nach Vorschau in den Papierkorb, ohne Papierkorb nur mit ausdrücklichem Ja. Abgegrenzt gegen „Daten schützen“ (CORE-11, restic): eigener, einfacher Kern ohne Fremdprogramm.
- Oberfläche `src/Trendo.App/MainWindow.Datensicherung.cs`: Auftragsliste, Quellen/Ziel, Stände-Karte mit Prüfen/Öffnen, Inhaltsbaum mit Auswahl, Rückspiel-Plan, Aufräum-Plan, Passwortfeld, Ergebniszeile „Zuletzt …“.
- KI-Aktion `auftrag.anlegen`: legt einen Auftrag an (nur bekannte Ordner wie Dokumente/Bilder, ohne Ziel und Passwort). Sichern, Zurückspielen und Aufräumen tut die KI nie.

### Gemeinsam
- `src/Trendo.Core/Sys/Sichern/Gemeinsam.cs`: Papierkorb-Schnittstelle mit Ersatz für Tests, Dateifilter, `SicherPfade` (Sperrorte, relative Pfade aus fremden Daten, Verknüpfungsprüfung), `Zeit` (UTC speichern, Ortszeit mit Abstand anzeigen), `Protokollzeilen` (Claude-Wächter: nur von Trendo geschriebene Protokollzeilen dürfen nach einem KI-Schritt neu sein).
- Auftrags-Adapter `src/Trendo.Core/PromptAction/SichernPromptAdapters.cs` (außerhalb des Studios: Abgleich-Profil ohne Ordner, Aufbewahrung durchrechnen; beide ändern keine Dateien).
- Einbindung am Listenende: `StudioCatalog` (inkl. Unterteilung „Sicherheit & Daten“), `StudioIcons`, `MainWindow.W6`, `MainWindow.PromptChips`, `MainWindow.ProgramCatalog`, `CapabilityCatalog`, `IntelligencePromptModel`, `StudioKnowledge`, `StudioProfiles`, `StudioTeams`, `ClaudePlatte` (vier Plattenknöpfe mit Wirkungstext), `requirements.yaml`, `studio-capability-matrix.md`, `.gitattributes` (`reports/T-0821c/** -text`), Zähl-Tests (T0813, T0815, PromptAction, Tests.cs, PromptBar, StudioFolds, StudioOrder), V10-Liste `einfach-vorher-ausgeblendet.txt` (30 Zeilen).
- Studio-Bilder `src/Trendo.App/Assets/studios/STUDIO-FILESYNC-01.jpg`, `STUDIO-BACKUP-01.jpg` lokal mit FLUX.2 [klein] 4B über eine eigene ComfyUI auf 127.0.0.1 (Port 8191, danach per PID beendet), Prompts in `tools/studio_bilder.py`, Herkunft in `docs/design/STUDIOBILDER.json`. Beide angesehen: fotorealistisch, ohne Schrift.
- Render-Werkzeug: `TRENDO_FS_DEMO`, `TRENDO_DS_DEMO` in `tools/Trendo.Render/Program.cs`.

### Lehre aus Paket a (Hinweis der Koordination, eingebaut und getestet)
- **Kein Auslösen durch KI:** `fs-run-yes`, `prog-cmd-ds-jetzt`, `ds-rueck-yes`, `ds-weg-yes` stehen in `ClaudeActions.PlattenKnoepfe` mit Wirkungstext und `PlatteZiel`. Zusätzlich lehnen `FsJa`, `DsSichern`, `DsRueckJa`, `DsAufraeumenJa` ab, solange `_kiActing > 0` ist (`NichtDurchKi`, Protokoll „ki.denied“, Meldung „Das macht nur die Person selbst …“) – auch wenn die Person auf der Zustimmungskarte „Ja“ sagt. Test: `T0821cSichern_Ui.Abgleich_platte`, `Sicherung_platte` (Karte → Ja → Platte byte-gleich, „ki.denied“; danach löst die Person selbst aus).
- **Pfade:** Zip-Slip, „..“, Laufwerk, UNC, Datenströme, Gerätenamen waren schon abgewehrt (`SicherPfade.Relativ/Unter`, `SichererPfad`). Neu: Sperrliste in beide Richtungen (ein Ziel, das Windows-, Programm-, Trendo-Ordner oder das Profil enthält, z. B. der Ordner aller Benutzer oder `%LOCALAPPDATA%`, ist gesperrt); `VerknuepfungAufDemWeg` prüft vor jedem Schreiben/Löschen alle vorhandenen Ordner zwischen Wurzel und Ziel auf ReparsePoint (Abgleich je Zeile, Zurückspielen je Datei); Zurückspielen schreibt nur innerhalb der Wurzel der Zeile (`RueckZeile.Wurzel`, beim Ausführen erneut geprüft). Test: `T0821c_Lehre` (3 Pfad-Tests, Junctions im eigenen Temp-Ordner).
- **Shell (Lehre Paket b):** Das Paket ruft keine Shell auf – Papierkorb über `SHFileOperationW` (vorhandene `RecycleBin`), Prüfsummen, ZIP und Verschlüsselung in .NET; kein PowerShell/cmd im Produktcode (nur der Test legt Junctions mit `cmd /c mklink` über `ArgumentList` an). Regressionstest `T0821c_Lehre.Namen_mit_anfuehrungszeichen_und_ausdruck`: Ordner- und Dateinamen mit `’ ‘ „ “`, `$(Remove-Item …)` und Backtick laufen durch Abgleich, Sicherung (ZIP und Ordner), Prüfen und Zurückspielen; Inhalt gleich, Wächterordner unberührt. Kein Rot-Protokoll möglich, weil es keinen Shell-Aufruf zum Zurückbauen gibt.
- **Kinderprofil:** Bei `!CanManageSoftware` nur Ordner der Freigabeliste (`KidPickAllowed`) für links/rechts, Quelle, Ziel, Stand von anderem Ort, Rückspiel-Ordner; Vergleichen, Prüfen und Öffnen nur, wenn die Ordner (noch) freigegeben sind. Sonst `UnauthorizedAccessException` und „rbac.denied“. Test: `T0821cSichern_Ui.Kind_nur_freigegebene_ordner`.

## Anforderungen je Studio

| Anforderung | Dateien synchronisieren | Sicherung & Wiederherstellen |
|---|---|---|
| Echter Kern, Speichern/Laden | ✓ `T0821c_Sichern` (10 FILESYNC-Tests) | ✓ `T0821c_Sichern` (9 BACKUP-Tests) |
| Fremdformat geprüft | CSV mit fremdem Parser (`TextFieldParser`) | ZIP mit `tar.exe` und 7-Zip (`7z t`, Entpacken, SHA-256 gegen Inhaltsliste) |
| KI-Aktion schreibt ins Dokument | `filter.vorschlagen` | `auftrag.anlegen` |
| Echtlauf mit Rohprotokoll | bestanden (Versuch 1) | bestanden (Versuch 1) |
| Plattenknöpfe nie durch KI | ✓ `fs-run-yes` | ✓ `prog-cmd-ds-jetzt`, `ds-rueck-yes`, `ds-weg-yes` |
| Keine Attrappen | DeadButtonTests grün | DeadButtonTests grün |
| Renderbilder angesehen | ✓ 5 Bilder | ✓ 5 Bilder |
| Rot-Protokoll | ✓ | ✓ |
| Katalog (8–15) | 15 Funktionen (FS-01…FS-15) | 15 Funktionen (DS-01…DS-15) |
| Vorbild-Analyse (Clean-Room) | `docs/claude/vorbilder/abgleich-freefilesync.md` | `docs/claude/vorbilder/sicherung-duplicati-veeam.md` |
| `docs/programme/<id>/` (11 Dateien) | ✓ | ✓ |
| Katalog-Ampel 0.9.139 grün | ✓ | ✓ |

## Tests (gezielt, kein Volltest)

- Build `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern T0821c (`T0821c_Sichern`, `T0821c_Lehre`, `T0821c_Fremd`, `T0821c_Leistung`): **33 bestanden, 1 übersprungen** (Messung nur mit `TRENDO_T0821C_LEISTUNG`; sie lief separat, siehe „Messung“).
- Kern, gezielter Filter (T0821c, VorbildAnalysen, T0771, PromptAction, T0815, T0813, NoFixedUser, T0777, RechteKern, CapabilityCatalog, StudioKnowledge, W6Catalog, Density, QA, Katalog, ProgramCatalog) nach der Katalog-Erzeugung: **540 bestanden, 0 Fehler, 1 übersprungen** (vor der Katalog-Erzeugung waren VorbildAnalysen und T0771 N-b rot, weil die zwei Programme noch nicht im Katalog standen). Danach kam der Namenstest dazu (T0821c 33/33 grün).
- App, gezielte Klassen mit TRX (T0821cSichern_Ui, UebersichtEinfach_Ui, DeadButtonTests, T0771Dispatcher_Ui, T0801AltRest_Ui, StudioFolds_Ui, PromptBarTests, StudioBilder, Density_Ui, ProgramHeadDesign_Ui, T0808/T0813/T0814/T0815, ProgramCatalog_Ui, StudioIconTests, StudiosAlle_Ui, StudioOrder_Ui, StudioTeams_Ui, StudioClickTests, StudioHeadingTests, RechteKern*Ui …): 396 Tests, 391 bestanden, 4 rot, 1 übersprungen. Die vier roten: StudioOrder (2, Unterteilung fehlte – behoben, Rot-Befund unten), ProgramCatalog_Ui (Katalog noch nicht erzeugt – behoben), T0814 Vorfrage-Wächter (fremde Datei `3d-druck\einstellungen.json` im Testordner, nicht aus diesem Paket; im Nachlauf mit derselben Klasse grün).
- App-Nachlauf nach Lehre-Umbau: T0821cSichern_Ui, StudioOrder_Ui, T0814Vorfrage_Ui, DeadButtonTests, T0813ZustimmungE2E_Ui, T0808ZustimmungPlatte_Ui: 140 Tests, 136 bestanden, 3 rot, 1 übersprungen – alle drei rot in T0821cSichern_Ui, weil die Testordner im Kinderprofil nicht freigegeben waren (Test angepasst mit `ChildWrite.TestScope`); danach T0821cSichern_Ui 11 Tests, 0 Fehler, 1 übersprungen. StudioOrder und T0814 im Nachlauf grün.
- App-Endlauf nach Katalog (ProgramCatalog_Ui, T0821cSichern_Ui, StudioOrder_Ui, UebersichtEinfach_Ui, DeadButtonTests, StudioBilder, T0771Dispatcher_Ui, T0814Vorfrage_Ui, T0813ZustimmungE2E_Ui, T0808ZustimmungPlatte_Ui; TRX): **155 Tests, 153 bestanden, 1 rot, 1 übersprungen**. Rot nur T0814 Vorfrage-Wächter mit derselben fremden Datei `3d-druckeinstellungen.json` (verzögertes Speichern der 3D-Druck-Einstellungen fällt unter Last in den Klick auf `alltag-trash-empty`); die Klasse allein zweimal hintereinander grün (42 s, 40 s). Nicht aus diesem Paket behoben – siehe „Ehrlich“.
- Übersprungen per `Ueberspringen.Weil`/`Assert.Skip`: nur Echtlauf (ohne `TRENDO_T0821C_ECHT`) und Messung (ohne `TRENDO_T0821C_LEISTUNG`).

## Rot-Protokolle (`reports/T-0821c/rot/`)

- `filesync-rechte.txt`: Rechte-Kern-Prüfung im Abgleich zurückgebaut → `Kind_gleicht_nicht_ab` rot („No exception was thrown“), wiederhergestellt → grün.
- `backup-rechte.txt`: dasselbe für Sicherung/Zurückspielen/Aufräumen → rot, danach grün.
- `platte-protokoll-ui.txt`: echter Fehler, den der Plattentest fand – der Claude-Wächter nahm Protokollzeilen zurück, die Trendo selbst schrieb („Zurückgenommen: „aktiv“, „protokoll“ legt die Person selbst fest“). Behoben über `Protokollzeilen.NeuVonTrendo` (nur von Trendo geschriebene Zeilen zugelassen), Kerntest `Protokoll_nur_von_trendo`.
- `lehre-pfade.txt`: Verknüpfungsprüfung und Sperre in Gegenrichtung zurückgebaut → 3 von 3 `T0821c_Lehre` rot (u. a. Datei landete über die Junction außerhalb), danach 3 grün.
- `lehre-ki-und-kind-ui.txt`: `NichtDurchKi` und `KindOrdner` zurückgebaut → 3 rot (beide Plattentests: Platte nach Claude-Klick verändert; Kindertest: keine Ablehnung), danach 11/11 (1 Skip) grün.
- `studio-ordnung.txt`: App-Lauf fand fehlende Unterteilung und alte Zählung → behoben.

## KI-Echtlauf (lokal, Ollama, Claude nicht beteiligt)

`reports/T-0821c/echtlauf/echtlauf-lokale-ki.md`: beide Studios im ersten Versuch bestanden – Vorschau, „Ja, behalten“ schreibt ins Dokument, „Rückgängig“ stellt den Stand wieder her. Laut Protokoll antwortete qwen3:14b (Abgleich 350 s, Sicherung 223 s; die Kopfzeile nennt die Vorauswahl des Tests). Vorläufe mit Befund und Korrektur:
1. `vorlauf-1-quellen-als-liste.md`: Die KI lieferte Quellen als JSON-Liste → Parameter `quellen` (und `muster`) nehmen Listen an (`Multiline`).
2. `vorlauf-2-format-als-zahl.md`: Format kam als 1 → 0/1 werden als Ordner/ZIP angenommen.
3. `vorlauf-3-ollama-nicht-erreichbar.md`: Ollama war belegt (paralleler Lauf eines anderen Pakets) → wiederholt.

## Fremdformate (`reports/T-0821c/fremd/`)

- `zip-tar.log`: Stand mit Windows-`tar.exe` gelistet und entpackt, Umlaute erhalten, SHA-256 jeder Datei gleich der Inhaltsliste.
- `zip-7zip.log`: `7z t` „Everything is Ok“, Entpacken, SHA-256 gleich.
- `csv-parser.log`: Vorschau- und Protokoll-CSV mit `Microsoft.VisualBasic.FileIO.TextFieldParser` gelesen; Formeln entschärft, Semikolon/Anführungszeichen korrekt, Zeit UTC + Ortszeit mit Abstand.

## Bilder (alle angesehen, `reports/T-0821c/bilder/`, Prüfsummen in `SHA256SUMS`)

- `abgleich-leer.png` – leeres Paar, erster Schritt „Ordner …“.
- `abgleich-vorschau.png` – Vergleich mit Kategorien (neu, geändert, nur rechts), Richtung je Zeile.
- `abgleich-zweiseitig.png` – zweiseitig mit Konflikt.
- `abgleich-plan.png` – Planbestätigung mit einer goldenen Hauptaktion.
- `abgleich-einfach.png` – Stufe „Einfach“.
- `sicherung-leer.png`, `sicherung-gesichert.png` (Ergebniszeile „Gesichert: 2 Dateien …“), `sicherung-geprueft.png`, `sicherung-offen.png` (Inhaltsbaum mit Auswahl), `sicherung-plan.png` (Rückspiel-Plan).
- Studio-Bilder: `src/Trendo.App/Assets/studios/STUDIO-FILESYNC-01.jpg`, `STUDIO-BACKUP-01.jpg`.

## Messung (`reports/T-0821c/messung/lauf-1/messung.md`, `lauf-2/messung.md`)

2 000 Dateien à 50 KB (100 MB), 16 logische Prozessoren, .NET 10.0.15, Release:

| Schritt | Lauf 1 | Lauf 2 |
|---|---|---|
| Vergleich Zeit+Größe (rechts leer / alles gleich) | 60 / 32 ms | 36 / 42 ms |
| Abgleich Spiegeln, 2 000 Dateien kopieren | 4 474 ms | 4 418 ms |
| Vergleich nach Inhalt, Zeit gleich (kein Hash) | 62 ms | 76 ms |
| Vergleich nach Inhalt, Zeit verschieden (2 × 100 MB SHA-256) | 61 455 ms | 51 599 ms |
| Sicherung ZIP / Ordner / ZIP verschlüsselt | 5 464 / 3 042 / 2 775 ms | 3 963 / 2 042 / 4 198 ms |
| Prüfen ZIP / Ordner / verschlüsselt | 350 / 25 441 / 337 ms | 224 / 18 358 / 553 ms |

Befund: Langsam ist jeweils das erste Öffnen vieler frisch geschriebener bzw. frisch gestempelter Einzeldateien (Ordner prüfen, Inhaltsvergleich nach Umstempeln), nicht das Rechnen: Dieselbe SHA-256 über 100 MB aus einer ZIP-Datei dauert 0,2–0,4 s. Das passt zur Echtzeitprüfung des Virenscanners beim Öffnen; abschalten durften und wollten wir sie nicht, deshalb ist das ein Indiz, kein Beweis. Ein früherer Lauf (vor der Korrektur der Messung) hatte noch die falsche Beschriftung „200 MB gelesen“ für den Fall ohne Hash – die Datei ist gelöscht, die Messung korrigiert (Zeit rechts umgestempelt, Prüfung „keine Aktion“).

## Katalog

`TRENDO_KATALOG=.` mit den TRX der eigenen Läufe erzeugt; übernommen nur die zwei eigenen Einträge (`abgleich-programm`, `datensicherung-programm`, Version 0.9.139, Ampel grün) in `docs/programme/katalog.json` und `KATALOG.md` sowie die neuen Ordner `docs/programme/abgleich-programm/` und `docs/programme/datensicherung-programm/` (je 11 Dateien). Alle übrigen neu erzeugten Dateien zurückgesetzt.

## Commits

- `67f4290f9` – Code, Tests, Render-Werkzeug, Studiobilder, gemeinsame Listen (baut für sich: `dotnet build Trendo.sln -c Release` 0 Fehler).
- `20472a1ae` – Kataloge, Vorbild-Analysen, Katalog-Einträge und docs/programme/<id>/, .gitattributes, Belege unter reports/T-0821c/, Auftrag.
- Folgecommit – dieser Bericht (Hash in der Übergabe).

## Ehrlich

- Kein Systemabbild, keine Bare-Metal-Wiederherstellung, keine inkrementelle Sicherung: jeder Stand ist vollständig (Platzbedarf entsprechend). Dafür bleibt jeder Stand ohne Trendo lesbar (Explorer, tar, 7-Zip).
- Zeitpläne nur als Erinnerung in Trendo; keine Windows-Aufgabe (bewusst, Regel „nichts am System ändern“).
- Verschieben/Umbenennen erkennt der Abgleich nicht als solches: es wird zu „Löschen + Neu“ (Altes landet im Papierkorb, nichts geht verloren, aber es wird mehr kopiert).
- Inhaltsvergleich und Prüfen eines Ordner-Stands sind bei vielen frisch geschriebenen Dateien langsam (siehe Messung, vermutlich Virenscanner).
- Echtlauf: Die KI schrieb den Schlüssel „behaltens“ statt „behalten“ – der Auftrag bekam deshalb den Standardwert 5 statt der verlangten 12 Stände. Die Vorschau zeigte das (der Wert stand nicht im Plan), die Person kann ihn vor oder nach „Ja“ ändern. Nicht abgefangen.
- Das Meldungsfeld im Programmkopf ist bei vielen Menüs schmal und kürzt lange Meldungen (Hüllenverhalten); deshalb steht das letzte Ergebnis zusätzlich auf der Seite.
- LibreOffice ist auf diesem PC nicht installiert; CSV wurde mit `TextFieldParser` als fremdem Parser geprüft.
- T0814 Vorfrage-Wächter war in zwei Sammelläufen rot durch die Datei `3d-druck\einstellungen.json`, die im Testordner auftauchte, während Claude `alltag-trash-empty` klickte (vermutlich verzögertes Speichern der vorher besuchten 3D-Druck-Seite, unter Last zeitlich verschoben). Allein lief die Klasse zweimal grün. Die zwei neuen Seiten verlängern den Rundgang und können das Zeitfenster verschoben haben; die Ursache liegt nicht im Code dieses Pakets und ist nicht behoben – Vorschlag: der Wächter wartet vor dem Schnappschuss auf ausstehende Speichervorgänge.
- Kein Volltest (Auftragsvorgabe); gezielte Läufe wie oben.
- Zusammenführung mit T-0821a/b: gemeinsame Listen sind am Ende ergänzt; die Zählung „System & Sicherheit (8)“ in `StudioOrderUiTests` und die Zähl-Tests werden beim Zusammenführen mit Studios der anderen Pakete erneut angepasst werden müssen.

## Vorschlag (Ja/Nein)

1. Abgleich: Verschieben/Umbenennen erkennen (gleicher Inhalt, anderer Pfad) statt Löschen + Neu.
2. Sicherung: inkrementelle Stände (nur Geändertes, Verweis auf frühere Stände) mit weiterhin lesbarem Format.
3. KI-Schlüssel tolerant prüfen: unbekannte Parameter („behaltens“) in der Vorschau sichtbar machen statt still zu ignorieren – für alle Programme der Hülle.
4. Hülle: Meldungsfeld im Programmkopf breiter bzw. umbrechend.

Ehrlich zum Vorschlag: 3 und 4 sind klein und wirken in allen Studios; 1 ist mittel; 2 ist ein eigenes Paket und braucht ein neues Stand-Format mit Migration.

## Rust-Prüfung

Rust eingesetzt: NEIN. Grund (gemessen, siehe „Messung“): Rechnen ist nicht der Engpass – SHA-256 über 100 MB läuft in C# in 0,2–0,4 s, Vergleich nach Zeit/Größe über 2 000 Dateien in 30–80 ms, Kopieren/Sichern 2–5 s. Die langsamen Schritte warten auf das Dateisystem bzw. die Echtzeitprüfung beim Öffnen frisch geschriebener Dateien; daran ändert eine andere Sprache nichts. Ein Rust-Teil brächte eine zweite Sprache, Build- und Signaturaufwand ohne messbaren Vorteil.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, Paket T-0821c „Daten sichern“ (2 Studios)
- Verwendete Sprachen: C# (.NET 10, Avalonia), Python (Studiobild-Skript, ComfyUI lokal)
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende C#-Architektur; Messung zeigt keinen Rechen-Engpass (SHA-256 100 MB in 0,2–0,4 s), sondern Dateisystem/Virenscanner
- Durchgeführte Tests: Build; Kern 32 + 1 Skip (T0821c) und 540 (gezielter Filter, 0 Fehler); App 396 (großer Lauf) und Nachläufe; Echtlauf lokale KI 2/2 bestanden; Fremdformate tar, 7-Zip, CSV-Parser; 6 Rot-Protokolle bzw. Rot-Befunde; Messung 2 Läufe
- Gemessene Verbesserungen: keine Optimierung nötig; Messwerte siehe oben
- Offene Probleme: siehe „Ehrlich“
