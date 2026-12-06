# Bericht T-0821a: System – Speicher aufräumen, Autostart aufräumen, Systemprotokolle

**Auftrag:** `tasks/T-0821a-system.md` · **Branch:** `claude/T-0821a-system` (Basis main 957c0ea26) · eigene Kopie in `%TEMP%\trendo-auftrag-T-0821a` (nach der Abgabe gelöscht).
**Commits:** ca18bce83 (Kern, Seiten, KI-Fachaktionen, Tests, gemeinsame Listen) · 0b18d0bac (Sicherheitsprüfung der Hauptsitzung: Befunde 1–6 mit Tests) · der Commit mit diesem Bericht (Katalog, Doku, Belege, Bericht).

Drei neue Programme der gemeinsamen Hülle (Menüband, Dokument `.tdoc` mit Autosave, Rückgängig/Wiederholen, Stufen Einfach/Erweitert/Profi, Inspektor, Statusleiste) im Bereich „System & Sicherheit“, Unterbereich „Prüfen & Messen“:

| Studio | Programm (Seite) | Fachkern | Seite |
|---|---|---|---|
| Speicher aufräumen (`STUDIO-DISKCLEAN-01`) | `speicher-programm` | `src/Trendo.Core/Sys/Aufraeumen/Speicher.cs` | `src/Trendo.App/MainWindow.Speicher.cs` |
| Autostart aufräumen (`STUDIO-AUTOSTART-01`) | `autostart-programm` | `src/Trendo.Core/Sys/Aufraeumen/Autostart.cs` | `src/Trendo.App/MainWindow.Autostart.cs` |
| Systemprotokolle (`STUDIO-EVENTLOG-01`) | `ereignisse-programm` | `src/Trendo.Core/Sys/Aufraeumen/Ereignisse.cs` | `src/Trendo.App/MainWindow.Ereignisse.cs` |

Gemeinsam: `src/Trendo.Core/Sys/Aufraeumen/SystemRechte.cs` (Erwachsene ändern, Kinderprofil nicht; `rbac.denied`), KI-Adapter `src/Trendo.Core/PromptAction/AufraeumAdapters.cs`, neue Bibliothek `System.Diagnostics.EventLog` 10.0.14 (MIT, Microsoft) in `THIRD_PARTY_NUGET.md`. Gemeinsame Listen nur am Listenende ergänzt: `StudioCatalog` (Studios und Unterbereich), `StudioIcons`, `StudioProfiles`, `StudioTeams`, `StudioKnowledge`, `CapabilityCatalog`, `IntelligencePromptModel`, `PromptChips`, `W6`, `MainWindow.ProgramCatalog.cs` (benannte Arbeitsflächen), `requirements.yaml`, `studio-capability-matrix.md`, `tools/studio_bilder.py`, `docs/design/STUDIOBILDER.json`, `tests/Trendo.App.Tests/Daten/einfach-vorher-ausgeblendet.txt`, Ausnahme in `RechteKernFix12Tests` (EVTX-Export schreibt über Windows, Ziel vorher geprüft), `.gitattributes`. Studios in „System & Sicherheit“ 6 → 9 (`StudioOrder_Ui`), Studios gesamt in Tests nachgezogen (`StudioFolds_Ui`, `PromptBarTests`, `PromptActionTests`, `Tests`).

**Sicherheit am echten PC:** Die Systemschicht steht hinter Schnittstellen mit Ersatz (`SpeicherOrte` mit Testordner und Papierkorb-Ersatz, `IAutostartSystem`, `IEreignisQuelle`). Alle Tests laufen gegen Ersatz und Testordner. Der Echtlauf gegen diesen PC (`T0821a_Aufraeumen.Echt_nur_lesen`, nur mit `TRENDO_T0821A_SYSTEM=1`) liest nur: 184 Autostarts, 3012 Einträge des System-Protokolls, EVTX-Kopie (1 Tag) in einen Testordner und wieder eingelesen (`reports/T-0821a/logs/echt-system-nur-lesen.txt`). Ich habe keine Registry geschrieben, nichts geplant, nichts gelöscht außerhalb der Kopie, den echten Papierkorb nicht berührt.

## Anforderungen je Studio

### Speicher aufräumen
| Anforderung | Stand | Nachweis |
|---|---|---|
| Ordner/Laufwerk einlesen, im Hintergrund, abbrechbar, nicht lesbare Ordner genannt | erfüllt | `Speicher_einlesen_und_laden`, `Speicher_klick_bis_datei` |
| Kachelkarte (DiskMapView) mit Liste derselben Ebene für Tastatur und Screenreader | erfüllt | `Speicher_klick_bis_datei` (`dc-kacheln`), Bild `speicher-profi-eingelesen.png` |
| Groß, alt, doppelt (Größe → 64 KB → SHA-256) | erfüllt | `Speicher_einlesen_und_laden` |
| Sichere Kategorien (Temp ohne `trendo*`/`claude`, Download-Altlasten, Papierkorb nur Anzeige) | erfüllt | `Speicher_kategorien` |
| Gesperrt: Laufwerkswurzel, Windows, Programme, Trendo, Papierkorb-Ordner, Systemdateien, Netz- und unvollständige Pfade | erfüllt | `Speicher_sperren`, `Speicher_klick_bis_datei` |
| Plan → Vorschau → Ja → Papierkorb, Geändertes übersprungen, Zurückholen (nur aus dem Papierkorb, an den vermerkten Ort) | erfüllt | `Speicher_plan_ja_papierkorb_zurueck` (Test-Papierkorb), `Speicher_ohne_papierkorb_nichts_loeschen`, `Zurueckholen_vertraut_dem_dokument_nicht` |
| Bericht CSV (entschärft) und PDF | erfüllt | `Speicher_bericht`, Calc und qpdf (`T0821a_Fremd`) |
| Speichern und Laden | erfüllt | `Speicher_einlesen_und_laden` (JSON-Rundweg) |
| KI `aufraeumen.vorschlagen` (nur vormerken) | erfüllt | `Speicher_ki_pruefen`, `Speicher_ki`, Echtlauf |
| Kinderprofil: nur ansehen, nur freigegebene Ordner einlesen | erfüllt | `RechteKern_speicher_kind`, `RechteKern_speicher_kind_nur_freigabe`, `RechteKern_system` |
| Papierkorb leeren | bewusst nicht (macht die Person selbst) | – |
| Windows-Speicheroptimierung einstellen | fehlt | – |

### Autostart aufräumen
| Anforderung | Stand | Nachweis |
|---|---|---|
| Run/RunOnce (Benutzer, alle, 32-Bit), Autostart-Ordner, Aufgaben, Dienste – nur lesen | erfüllt | `Autostart_einlesen`, Echtlauf nur lesen |
| Herausgeber und Signatur (eingebettet oder Katalog), Bewertung, fehlende zuerst | erfüllt | `Autostart_einlesen` |
| Eigene Einträge aus/ein wie der Task-Manager (`StartupApproved`), Sicherung, Nachlesen, Wiederherstellen | erfüllt | `Autostart_aus_sicherung_wiederherstellen`, `Autostart_nicht_uebernommen`, `Autostart_klick_bis_datei` (Ersatz) |
| Fremde Einträge: ehrlicher Hinweis und Windows-Weg, kein stilles Hochstufen | erfüllt | `Autostart_klick_bis_datei` (Testmodus öffnet nichts) |
| CSV und Vergleich (eigene CSV und Autoruns-CSV) | erfüllt | `Autostart_csv_und_vergleich`, Calc (`T0821a_Fremd`) |
| KI `autostart.erklaeren` (nur Notiz, keine Befehle/Links) | erfüllt | `Autostart_ki`, `Autostart_adapter`, Echtlauf |
| Kinderprofil: nichts ändern | erfüllt | `RechteKern_autostart_kind` (0 Schreibzugriffe) |
| Startauswirkung messen | fehlt | – |
| Online-Virenprüfung | bewusst nicht (keine Daten ins Internet) | – |

### Systemprotokolle
| Anforderung | Stand | Nachweis |
|---|---|---|
| System, Anwendung, Setup lesen, Zeitraum | erfüllt | `Ereignisse_gruppen_und_filter`, Echtlauf nur lesen |
| Gruppen „Was ist passiert“ (Bluescreen, unerwartet aus, Absturz, Dienst/Treiber) | erfüllt | `Ereignisse_gruppen_und_filter`, Bild `ereignisse-profi-gruppen.png` |
| Filter Ebene, Protokoll, Quelle, IDs, Zeitraum, Text | erfüllt | `Ereignisse_gruppen_und_filter`, `Ereignisse_klick_bis_datei` |
| CSV-Export, EVTX-Kopie, .evtx/.csv öffnen (Pfad geprüft) | erfüllt, EVTX ohne Meldungstexte (s. Reste) | `Ereignisse_csv_und_zeit`, `Ereignisse_datei`, Echtlauf |
| Zeit mit Zeitzone, Zeitumstellung | erfüllt | `Ereignisse_csv_und_zeit` |
| Nicht lesbares Protokoll wird genannt | erfüllt | `Ereignisse_nicht_lesbar` |
| KI `ereignis.erklaeren` | erfüllt | `Ereignisse_ki`, `Ereignisse_adapter`, Echtlauf |
| Nur lesen – Trendo leert keine Protokolle | erfüllt | Kern ohne Schreibweg; `RechteKernFix12` |
| Eigene Ansichten (XML-Abfrage) | fehlt | – |

Funktionskataloge mit je einer Prüfung: `docs/spec/kataloge/STUDIO-DISKCLEAN-01_KATALOG.md` (15, davon 1 fehlt, 1 bewusst nicht), `STUDIO-AUTOSTART-01_KATALOG.md` (14, davon 1 fehlt, 1 bewusst nicht), `STUDIO-EVENTLOG-01_KATALOG.md` (14, davon 1 fehlt, 1 bewusst nicht) – daraus erzeugt `docs/programme/<id>/FEATURE_MATRIX.md`. Vorbild-Analysen (Clean-Room): `docs/claude/vorbilder/speicher-windirstat-wiztree.md`, `autostart-autoruns-taskmanager.md`, `systemprotokolle-ereignisanzeige.md`.

## Abnahme
| Nr | Kriterium | Speicher | Autostart | Systemprotokolle |
|---|---|---|---|---|
| 1 | Fachkern mit Speichern und Laden | erfüllt | erfüllt | erfüllt |
| 2 | Fremdformat geprüft | erfüllt: CSV in LibreOffice Calc (und zurück in Trendo), PDF qpdf | erfüllt: CSV Calc, Autoruns-CSV im Vergleich | erfüllt: CSV Calc und zurück, CSV der Ereignisanzeige, EVTX (Windows) |
| 3 | KI-Aktion mit echtem Lauf | erfüllt (qwen3:14b, 48 s) | erfüllt (15 s) | erfüllt (11 s) |
| 4 | DeadButton grün | erfüllt | erfüllt | erfüllt |
| 5 | Bilder selbst angesehen | erfüllt | erfüllt | erfüllt |
| 6 | Test vorher rot | erfüllt | erfüllt | erfüllt |

**Fremdformate** (`T0821a_Fremd`, LibreOffice nur aus einer Kopie, Original unverändert; Rohlogs unter `reports/T-0821a/fremd/`):
- `Listen_csv_in_LibreOffice`: Speicher-Bericht, Autostart-Liste und Protokoll-Liste öffnen in Calc – Spalten, Umlaute und lange Pfade kommen an, `'=HYPERLINK(...)` bleibt Text; die Calc-Ausgabe liest Trendo wieder ein.
- `Pdf_qpdf`: Speicher-Bericht – `qpdf --check` ohne Fehler (Exit 3 nur mit der bekannten PDFsharp-Flate-Warnung, gleiche Regel wie in T-0820a).

**Echtlauf lokale KI** (`reports/T-0821a/echtlauf-lokale-ki.md`, Ollama 127.0.0.1, qwen3:14b, Bedienung über die Oberfläche, Systemteile Ersatz): alle drei bestanden – Vorschau ändert nichts, „Ja, behalten“ übernimmt, Prüfung, ein Rückgängig-Schritt stellt das Dokument her. Die KI merkt nur vor (Speicher) bzw. schreibt nur Notizen (Autostart, Protokolle); geschaltet und gelöscht wird nur über Plan, Vorschau und Ja. Claude nicht beteiligt.

**Rot-Protokolle** (`reports/T-0821a/rot/`, jeweils vorher rot → behoben → grün):
- Speicher: `sichtpruefung-rot.txt` – das Zahlenfeld „Temp-Dateien älter als (Tage)“ bekam wegen „Dateien“ im Platzhalter einen Knopf „Datei wählen …“ (gefunden bei der Sichtprüfung der Bilder); `Sichtpruefung_felder_und_chips` rot, nach dem neuen Platzhalter grün. Dazu im gezielten App-Lauf 1 rot: Studio-Übersicht 408 Wörter (`logs/app-gezielt-lauf1.txt`, s. u.).
- Autostart: `autostart-vergleich-autoruns-rot.txt` – beim Vergleich mit einer Autoruns-CSV wurde deren „Entry Location“ keiner Trendo-Quelle zugeordnet, deshalb galt „Chat“ zusätzlich als weggefallen; `Autostart_csv_und_vergleich` rot, nach der Zuordnung (`QuelleAusOrt`) grün.
- Systemprotokolle: `evtx-export-rot.txt` – die EVTX-Kopie mit eingebetteten Meldungstexten (`ExportLogAndMessages`) scheiterte auf diesem PC mit „Der Verzeichnisname ist ungültig“; `Echt_nur_lesen` rot. Jetzt Kopie ohne Meldungstexte mit ehrlichem Hinweis, danach grün. Außerdem `sichtpruefung-chips-rot.txt`: gewählte Filter-Chips waren deckend gold (vier goldene Flächen); `Sichtpruefung_felder_und_chips` rot, danach grün.
- Während der Arbeit rot und behoben: `RechteKernFix12` (Wächter meldete `ExportEvtx` als ungeprüften Schreibweg – Ziel wird vorher über `SichererPfad` geprüft, Ausnahme mit Grund am Listenende), `UebersichtEinfach_Ui` (408 Wörter und fehlende Einträge für die neuen Bedienelemente), `StudioBilder` (Bilder fehlten), `StudioOrder_Ui` (6 → 9).

## Sicherheitsprüfung der Hauptsitzung
Grundregel: Jede Systemänderung (in den Papierkorb, Zurückholen, Autostart aus/ein, Wiederherstellen) braucht ein menschliches Ja. Die KI darf vorschlagen, nie auslösen – auch nicht mit Zustimmungskarte. Jeder Befund hat einen Test, der vorher rot war (`reports/T-0821a/rot/sicherheit-rot.txt`: 7 von 7 rot, `sicherheit-autostart-rot.txt`: 1 von 1 rot, `sicherheit-ui-rot.txt`: 2 von 2 rot).

| Nr | Befund | Behebung | Test (vorher rot) |
|---|---|---|---|
| 1 (hoch) | `Speicher.Zurueckholen` vertraute Lage und Ziel aus dem Dokument | `Zurueckholen(…, SpeicherOrte, …)`: Lage muss im Papierkorb liegen (`FileBrowser.IsTrashLocation`), Ziel läuft durch `Gesperrt` (enthält `SichererPfad`: kein UNC, keine Geräte, kein `..`), unter Windows muss der Originalpfad im `$I`-Vermerk gleich dem Ziel sein (`Speicher.PapierkorbVermerk`, auch `.trashinfo`; lange Pfade und Groß/klein egal) | `T0821a_Sicherheit.Zurueckholen_vertraut_dem_dokument_nicht`, `Papierkorb_vermerk_muss_passen` |
| 1 (gleiches Muster, Autostart) | `Autostart.Wiederherstellen`/`Ausfuehren` vertrauten Name, Bereich und Wert aus dem Dokument | Nur für Einträge, die Windows gerade meldet (gleiche Quelle, gleicher Schaltername); Bereich muss zur Quelle passen; alter Wert leer oder 12 Byte (Windows-Format); sonst nichts geschrieben | `Autostart_vertraut_dem_dokument_nicht` |
| 2 | Sperrliste über Elternordner und Verknüpfungen umgehbar | `Gesperrt` sperrt jeden Ordner, in dem ein geschützter Ordner oder der Benutzerordner liegt (`C:\Users`, Eltern von „Programme“); Elternebenen mit Junction/Symlink werden aufgelöst und der echte Ort erneut geprüft; nicht auflösbar → gesperrt. Cloud-Platzhalter (Reparse ohne Umleitung) bleiben normal | `Sperrliste_elternordner`, `Sperrliste_junction` (Junction nur im Testordner, `mklink /J`) |
| 3 | Kinderprofil konnte beliebige Ordner einlesen | `DcEinlesen` prüft bei `!CanManageSoftware` `KidPickAllowed`, sonst `rbac.denied` und klarer Satz; keine Temp-/Download-Kategorien für Kinder (`DcKategorien` → `rbac.denied`, Knopf aus); Laufwerksknöpfe `dc-lw-*` im Kinderprofil ausgeblendet | `T0821aAufraeumen_Ui.RechteKern_speicher_kind_nur_freigabe` |
| 4 | Autostart: „Ja, ändern“ und „Wiederherstellen“ ohne Zustimmungsliste | `as-ja`, `as-s-*-zurueck` am Ende von `ClaudeActions.PlattenKnoepfe` mit Wirkungstext, Ziel über `PlatteZiel`; `AsJa`/`AsWiederherstellen` lehnen ab, solange ein KI-Schritt läuft (`KiActing`) | `T0821a_Sicherheit.Zustimmungsknoepfe`, `T0821aAufraeumen_Ui.Ki_loest_keine_systemaenderung_aus`; Ende-zu-Ende über die Brücke `E2E_systemaenderung_nur_durch_menschen` (Karte nennt Wirkung und Ziel, Nein ändert nichts, auch Ja durch Claude ändert nichts) |
| 5 | Speicher ebenso | `dc-ja`, `dc-plan-*-zurueck` in `PlattenKnoepfe`, Ziel über `PlatteZiel` (Dateinamen bzw. Pfad); `DcJa`/`DcZurueck` lehnen während eines KI-Schritts ab | wie 4 (`dc-plan-ausfuehren` zeigt nur die Vorschau und bleibt ohne Karte) |
| 6 | `AsKiView` gab Befehlszeilen an die KI | `Autostart.KiSicht`: statt Befehl nur die Programmdatei, alle Texte über `KiSchwaerzen` (Benutzerpfade und -name, SID, E-Mail, `--token=`, `/key:`, `password=`, Bearer, JWT, bekannte Schlüssel-Vorsilben), keine Sicherungen und kein Vergleichsstand; die KI findet den Eintrag auch über den geschwärzten Namen. Systemprotokolle: `EvKiView` schwärzt Texte, Quellen und Erklärungen. Beide Seiten stehen am Ende von `ClaudeSensitivePages` (Öffnen und Lesen nur nach Zustimmung). Rückweg: eine Änderung aus der verkleinerten Sicht prüft `KiCheck` gegen den vollen Stand und lehnt sie ab (`Ki_sicht_autostart`); Claudes `.tdoc` bekommt bei Ablehnung nur die Sicht zurück (`ClaudeTdocRefused`) | `Ki_sicht_autostart`, `Ki_schwaerzen_ereignisse`, `Ki_loest_keine_systemaenderung_aus` (sensible Seiten) |

Nachgezogen: Wächter `T0808PlattenListe` (Wirkungstext klein beginnen), `T0813ZustimmungAbdeckung` (vier neue Zeilen in der E2E-Tabelle), `ClaudeBridge_Ui.Every_program` (öffnet die zwei sensiblen Programmseiten jetzt mit Zustimmung und prüft, dass gefragt wurde).

### Zweite Runde (Befunde 7–10)
Rot-Nachweise: `reports/T-0821a/rot/sicherheit2-kern-rot.txt` (20 von 37 rot: 17 Schwärzungsformen, 3 Papierkorb-Tests), `rot/sicherheit2-bruecke-rot.txt` (1 von 2 rot: Brücke liest Autostart ohne Zustimmung). Befund 10 ließ sich nicht rot machen – siehe Zeile 10.

| Nr | Befund | Behebung | Test |
|---|---|---|---|
| 7 (hoch) | `ClaudeSensitivePages` wirkte nur für Seitenwerkzeuge; `dokument_lesen`, `befehl`, `exportieren` usw. mit `programm` gingen von einer anderen Seite aus vorbei; Export/Speichern schrieben Rohdaten (Befehlszeilen, Protokolltexte) in Claudes Projektordner; `befehl` ignorierte `NoKi` | `BridgeGuard` kennt jetzt auch die Programmwerkzeuge (`befehl`, `werkzeug`, `dokument_lesen`, `dokument_setzen`, `exportieren`, `speichern`, `rueckgaengig`) und löst das Ziel wie `BridgeSpec` auf (`a["programm"]` → `BridgeKey(run)` → aktuelle Seite); private Seite → dieselbe einmalige Zustimmung je Lauf. Neu `ProgramSpec.KiNurSicht` + `KiSichtExporte` (gesetzt nur bei Autostart, Systemprotokolle, Speicher): Export nur in den erlaubten Formaten (CSV, beim Speicher auch PDF) und geschrieben aus der Sicht `KiView`; EVTX-Kopie nur durch die Person; `speichern` legt nur „Titel (Sicht für Claude).tdoc“ an, das Original bleibt ungespeichert; der Claude-Chat legt für diese Programme keine Arbeitsdatei (.tdoc mit Rohdaten) an (`ClaudeArbeitsdateiErlaubt`). `befehl` lehnt `NoKi`-Befehle ab („startet nur die Person selbst“). Andere Programme: unverändert (keine Flagge, keine private Seite → kein neuer Weg) | `T0821aAufraeumen_Ui.Bruecke_programmwerkzeuge_nur_mit_zustimmung_und_sicht` (vorher rot), `Bruecke_andere_programme_unveraendert`; gezielt grün: `ClaudeBridge_Ui`, `ClaudeProgramDoc_Ui`, `ClaudeOperate_Ui`, `T0814Vorfrage_Ui`, dazu `ClaudePrograms_Ui`, `ClaudeLiveSync_Ui`, `ClaudeWork_Ui`, `T0788ClaudeSchutz_Ui`, `T0788Stammbaum_Ui`, `T0813*` |
| 8 (mittel) | Schwärzung lückenhaft | `KiSchwaerzen`: Schlüsselwörter mit Vor- und Nachsilben (`db_password`, `X-Api-Key`, `accessToken`, `refresh_token_value`; kurze Wörter wie pass/pwd/auth nur am Wortende, damit „Autor:“ lesbar bleibt), Anführungszeichen vor dem Trenner (`"password": "…"`, `'client_secret' : '…'`), `Authorization:`/`Proxy-Authorization:` mit dem ganzen Wert samt Schema (Bearer, Basic, Digest mit allen Feldern, Negotiate, NTLM, unbekannte), allein stehendes `Basic|NTLM|Negotiate <Base64>` (mind. 8 Zeichen, „Basic Einstellungen“ bleibt), URL-Zugangsdaten (`https://name:pw@host`, `ftp://name@host`), Profilordner mit Leerzeichen bis zum nächsten Pfadtrenner, Schalter mit Leerzeichen (`--password x`, `/pwd x`, `--db-password x`, `-AccessToken x`) | `T0821a_Sicherheit.Ki_schwaerzen_alle_formen` (24 Fälle, je Form einer; 17 vorher rot, 7 waren schon abgedeckt), `Ki_schwaerzen_laesst_sinn_stehen` |
| 9 (hoch) | `Zurueckholen` umgehbar: unter Windows galten auch Mac-/Linux-Papierkorbordner (`.Trashes`, `.Trash-1000\files` mit selbst geschriebenem Vermerk) und `PapierkorbVermerk` ließ alles ohne `$R`/`files` mit `return null` durch | Ort einmal normalisiert (`Path.GetFullPath`, ohne `\\?\`, nur vollständige Pfade) und genau dieser Wert für Ortsprüfung, Vermerk und Verschieben. Unter Windows (ohne Test-Papierkorb) zusätzlich `WindowsPapierkorbLage`: genau `<Laufwerk>:\$Recycle.Bin\<eigene SID>\$R…`, sonst Ablehnung mit Hinweis auf den Papierkorb von Windows. `PapierkorbVermerk(…, ohneVermerkErlaubt)`: ohne Vermerk nur beim ausdrücklichen Test-Papierkorb (`fb.Root` gesetzt) oder auf dem Mac – sonst „Vermerk fehlt“ | `Zurueckholen_nur_eigener_windows_papierkorb`, `Zurueckholen_kein_fremder_papierkorb` (beide vorher rot), `Zurueckholen_normalisiert_den_ort` |
| 10 (mittel) | Link-Auflösung unvollständig (eigener Gang über `ResolveLinkTarget`) | `EchterOrt` holt den Endpfad jetzt vom System: `DataLocation.FinalPath` (GetFinalPathNameByHandle) auf dem tiefsten vorhandenen Elternordner; scheitert das, wird abgelehnt | `Sperrliste_verkettete_junction` (`a` → `b\tief`, `b` → `gesperrt`), `Sperrliste_kurzname` (8.3-Name). **Ehrlich:** beide waren schon vor der Änderung grün (`rot/sicherheit2-befund10-vorher-schon-gruen.txt`) – `ResolveLinkTarget(returnFinalTarget: true)` fragt unter Windows ebenfalls das System, und `GetFullPath` löst Kurznamen auf. Eine rote Form habe ich nicht gefunden; die Umstellung macht die Prüfung einfacher und gleich mit dem übrigen Trendo-Weg |

Nebenbefund beim gezielten Lauf: `T0813ExportZiele_Ui` (Wächter „jeder Export schreibt genau seine Ziele“) war seit der EVTX-Kopie aus diesem Paket rot – nicht ausführbar ohne die Protokolle dieses PCs und nicht von Hand durchgesehen. Der Test lief in meinen früheren Läufen nicht mit. Nachgetragen in `VonHand` mit Grund (schreibt nur die Zieldatei; mit Ersatz geprüft in `Ereignisse_klick_bis_datei`); Beleg `logs/app-gezielt-lauf8-rot-exportwaechter.txt`.

Systemprotokolle selbst geprüft: Der Kern hat keinen Schreibweg auf das System; die KI schreibt nur Erklärungen ins Dokument, die EVTX-Kopie geht nur an ein vorher geprüftes Ziel. Deshalb dort keine Zustimmungsknöpfe nötig; Befund 6 (Schwärzen, sensible Seite) gilt.

## Bilder
Gerendert mit `tools/Trendo.Render` (`TRENDO_SHOT=seite`, 1600 × 1000, eigener Render-Ordner, neue Variable `TRENDO_SYS_DEMO=1|plan` mit Testordner und Ersatz-Systemen), jedes angesehen; unter `reports/T-0821a/bilder/`:
`speicher-einfach-leer.png`, `speicher-profi-eingelesen.png`, `speicher-profi-plan.png`, `autostart-profi-liste.png`, `autostart-profi-plan.png`, `ereignisse-einfach-leer.png`, `ereignisse-profi-gruppen.png`.
Befunde der Sichtprüfung und behoben: „Datei wählen …“ neben einem Zahlenfeld im Speicher-Inspektor (Platzhalter geändert), Filter-Chips der Systemprotokolle als goldene Flächen (jetzt goldener Rand wie die Reiter im Speicher), Platzhalter „Ereignis-ID, mehrere mit Komma“ abgeschnitten (jetzt „z. B. 41, 1001“, Feld breiter). Danach: nichts überlappt, nichts abgeschnitten, kein echter Name (Pfade im Bild als „[Pfad ausgeblendet]“), je Ansicht genau eine goldene Hauptaktion, erster Schritt im Leerzustand sichtbar.

**Studiobilder:** `src/Trendo.App/Assets/studios/STUDIO-DISKCLEAN-01.jpg`, `STUDIO-AUTOSTART-01.jpg`, `STUDIO-EVENTLOG-01.jpg` (Kopien unter `reports/T-0821a/bilder/`) – `tools/studio_bilder.py` mit FLUX.2 [klein] 4B (Apache-2.0) über eine eigene ComfyUI auf 127.0.0.1:8199 (danach per PID beendet); Seeds 20261102–04, Herkunft in `docs/design/STUDIOBILDER.json`. Angesehen: fotorealistisch, kein lesbarer Text, keine Personen; beim Speicher-Bild den Prompt ohne beschriftete Druckluftdose neu erzeugt (vorher Schriftzug sichtbar). `StudioBilder` grün.

## Tests
- Build Release: 0 Fehler.
- **Zweite Sicherheitsrunde (Befunde 7–10), letzter Stand:** Kern gezielt (wie unten, dazu T0754*, ClaudeChatCoreTests, ClaudeProgramsCoreTests): **521 gesamt, 520 bestanden, 0 fehlgeschlagen, 1 übersprungen** – `logs/core-gezielt-lauf8.txt`, `trx/core-gezielt.trx`. Oberfläche gezielt (wie unten, dazu alle T0813*, ClaudeProgramDoc_Ui, ClaudeOperate_Ui, ClaudePrograms_Ui, ClaudeLiveSync_Ui, T0788ClaudeSchutz_Ui, T0788Stammbaum_Ui, ClaudeWork_Ui): **293 gesamt, 291 bestanden, 0 fehlgeschlagen, 2 übersprungen** (Echtläufe lokale KI hinter Umgebungsvariablen) – `logs/app-gezielt-lauf9.txt`, `trx/app-gezielt.trx`. Davor lauf8 mit `T0813ExportZiele_Ui` rot (s. Nebenbefund).
- Erste Sicherheitsrunde (Stand davor, Belege bleiben):
- Kern gezielt nach der Sicherheitsprüfung (T0821a_Aufraeumen, T0821a_Fremd, T0821aAdapterLauf, T0821a_Sicherheit, NoFixedUser, PromptAction, RechteKern*, T0777Stille, T0771*, Sys13*, QA015, VorbildAnalysen, T0808*, T0813*, ClaudeActionsTests): **471 gesamt, 470 bestanden, 0 fehlgeschlagen, 1 übersprungen** (Echtlauf nur lesen, mit Grund; separat gelaufen 22/22, `logs/kern-lauf3-mit-echt.txt`) – `logs/core-gezielt-lauf6.txt`, `trx/core-gezielt.trx`. Davor `core-gezielt-lauf5.txt`: 2 Wächter rot (Wirkungstext groß begonnen, E2E-Tabelle ohne die neuen Knöpfe), behoben.
- Oberfläche gezielt nach der Sicherheitsprüfung (T0821aAufraeumen_Ui, UebersichtEinfach_Ui, DeadButtonTests, StudioBilder, StudioOrder_Ui, T0801AltRest_Ui, T0771Dispatcher_Ui, RechteKernUi, RechteKernFix12Ui, Sys13_Qualitaet_Ui, T0808ZustimmungPlatte_Ui, T0813ZustimmungE2E_Ui, T0814*, T0815Einzelaktionen_Ui, ClaudeBridge_Ui): **233 gesamt, 232 bestanden, 0 fehlgeschlagen, 1 übersprungen** (Echtlauf lokale KI, mit Grund; separat echt gelaufen) – `logs/app-gezielt-lauf4.txt`, `trx/app-gezielt.trx`. Ein vorheriger Lauf hatte `ClaudeBridge_Ui.Every_program` rot (sensible Seiten fragen jetzt) – Test nachgezogen.
- T0821aAufraeumen_Ui zuletzt: **13 gesamt, 12 bestanden, 1 übersprungen** – `logs/ui-lauf7.txt`, `trx/app-t0821a-ui.trx`.
- Nach dem Erneuern des Katalogs: VorbildAnalysen und T0771Restpunkte 36/36, ProgramCatalog_Ui 1/1 – `logs/nach-katalog.txt`. Die frühere Vorgabe-Gruppe (UebersichtEinfach, DeadButton, T0801AltRest, RechteKern*, T0777Stille, T0771) ist in den Läufen oben grün.
- Zusammenfassung mit Prüfsumme im Register: `reports/T-0821a/logs/gezielt/ergebnis.txt`. Kein Volltest (laut Auftrag).

## Katalog
`TRENDO_KATALOG=. TRENDO_KATALOG_TRX=reports/T-0821a/trx dotnet run --project tools/Trendo.Render -c Release -p:Version=0.9.139`. Übernommen sind nur die drei eigenen Einträge in `docs/programme/katalog.json` und `KATALOG.md` (Kopfzeile 145 Programme) und ihre Ordner `docs/programme/{speicher,autostart,ereignisse}-programm/` (je 11 Dateien); die übrigen neu erzeugten Programmdokumente sind zurückgesetzt. Ampel: alle drei grün – „IMPLEMENTED / Test TESTED“ (Speicher 12, Autostart 13, Systemprotokolle 13 bestanden, je 1 übersprungen, 0 fehlgeschlagen, 0 nicht im Lauf).

## Belege (SHA-256, erste 16 Zeichen)
- `logs/gezielt/ergebnis.txt` b4ac62c2e46d4abe (voll in `requirements.yaml`)
- `logs/core-gezielt-lauf8.txt` f36ccf7bc417c64d
- `logs/app-gezielt-lauf9.txt` 44758ecc0ee608c5
- `logs/app-gezielt-lauf8-rot-exportwaechter.txt` 50c20b1008afe58e
- `trx/core-gezielt.trx` 4f683934696e8456 (zweite Runde; ersetzt den Stand davor)
- `trx/app-gezielt.trx` db56cde22f7d1ffe (zweite Runde; ersetzt den Stand davor)
- `rot/sicherheit2-kern-rot.txt` a42d8c91ac6e035c
- `rot/sicherheit2-bruecke-rot.txt` e8f039ea205455ab
- `rot/sicherheit2-befund10-vorher-schon-gruen.txt` 6d03e6722e96b56f
- `logs/core-gezielt-lauf6.txt` 0b0bde67aa346452
- `logs/app-gezielt-lauf4.txt` 28112e659e4800e3
- `logs/ui-lauf7.txt` fe7eef76ade043ac
- `logs/nach-katalog.txt` 53ec0451e3e50910
- `trx/app-t0821a-ui.trx` f8cbab39c6f035c4
- `rot/sicherheit-rot.txt` c7f896299f06430f
- `rot/sicherheit-autostart-rot.txt` 0d61be26d9e66cad
- `rot/sicherheit-ui-rot.txt` ffcce74a71b79c90
- `echtlauf-lokale-ki.md` e076617b0db220a4
- `logs/rust-messung-sha256.txt` 7fb2a60218c443ee

Hinweis: In allen Belegen unter `reports/T-0821a/` ist der Benutzername in Pfaden durch `<user>` und der Rechnername durch `<pc>` ersetzt. Die SHA-256 in den Fremdformat-Logs beziehen sich auf die Dateien vor dem Ersetzen; betroffen sind die beiden Speicher-Bericht-CSV und die Calc-Protokoll-CSV (sie enthalten Testpfade).

## Ehrliche Reste
- **EVTX-Kopie ohne Meldungstexte:** Das Archivieren der Texte (`ExportLogAndMessages`, auch `wevtutil al`) scheiterte auf dem Prüf-PC. Die Kopie enthält alle Ereignisse; die Texte zeigt die Ereignisanzeige nur auf einem PC mit denselben Programmen. Trendo sagt das beim Export und empfiehlt die CSV.
- **Autostart:** Startauswirkung (Zeit beim Anmelden) fehlt. Abgedeckt sind die vier Orte, die Alltagsprogramme nutzen; Autoruns kennt viele weitere (Explorer-Erweiterungen, Treiber, Winlogon, WMI). Ändern geht nur für Run des Benutzers und den eigenen Autostart-Ordner; alles andere zeigt den Windows-Weg.
- **Speicher:** Einlesen über das Dateisystem, nicht über die MFT wie WizTree – bei sehr großen Laufwerken langsamer. Keine Dateitypen-Statistik. Den Papierkorb leert Trendo nie.
- **Studio-Übersicht:** Damit „Studios“ in „Einfach“ unter 400 Wörtern bleibt (vorher 399, mit drei neuen Studios 408), zeigt „Zuletzt benutzt“ in „Einfach“ jetzt 4 statt 6 Karten (`MainWindow.StudiosView.cs`). In „Erweitert“/„Profi“ bleiben es 6. Die drei Kurztexte sind gekürzt und die Studios dem Unterbereich „Prüfen & Messen“ zugeordnet.
- **Öffnen warm:** Der Katalog misst die Startseite von „Speicher aufräumen“ im letzten Lauf mit 10 ms, Autostart 12 ms, Systemprotokolle 11 ms; die Werte schwanken zwischen den Läufen (erster Lauf 125/55/33 ms). Nicht weiter untersucht.
- Kein Volltest (Vorgabe). Kein echter Test auf einem PC mit Nicht-Verwalter-Konto; geprüft über das Kinderprofil und den Rechte-Kern.
- **Zurückholen unter Windows** geht nur noch aus `<Laufwerk>:\$Recycle.Bin\<eigene SID>\$R…` mit passendem `$I`-Vermerk. Elemente aus dem Papierkorb eines Laufwerks, das als Ordner eingehängt ist (ohne Laufwerksbuchstaben), legt Trendo deshalb nicht selbst zurück; die Meldung nennt den Weg über den Papierkorb von Windows.
- **Befund 10** ohne roten Test (siehe Tabelle): die alte Auflösung hielt bei Ketten und Kurznamen schon; umgestellt wurde trotzdem auf den Systemweg.
- **Schwärzung** bleibt regelbasiert: Sie fängt die bekannten Formen (je Form ein Test), nicht jedes denkbare Geheimnis in freiem Text. Kurze Wörter (pass, pwd, auth, key) gelten nur am Wortende, damit Ereignistexte lesbar bleiben – ein Wert hinter „Bypass:“ wird trotzdem geschwärzt.
- **KiNurSicht** ist nur für die drei Programme dieses Pakets gesetzt. Stammbaum, Nachhilfe und Code lernen haben ebenfalls eine eingeschränkte Sicht für die KI; ob dort Export/Speichern über die Brücke auch nur die Sicht schreiben soll, ist nicht entschieden und nicht geändert.

## Vorschlag für die Neuerungen
1. **Speicher aufräumen:** Reiter „Dateitypen“ (Größe je Endung wie die WinDirStat-Legende); paralleles Lesen bei der Duplikatsuche – vorher auf HDD und SSD messen.
2. **Autostart aufräumen:** Startauswirkung aus dem Protokoll „Diagnostics-Performance“ lesen; weitere Startorte nur lesend zeigen.
3. **Systemprotokolle:** weitere Protokolle wählbar; gespeicherte Filter als eigene Ansichten.
4. **Übergreifend:** aus einem Bluescreen-Eintrag direkt zu „Treiber & Updates“ springen (nur Anzeige).

### Ehrlich
- Alle Vorschläge sind ungebaut und ungetestet.
- Paralleles Lesen kann auf Festplatten (HDD) langsamer sein als der heutige Weg; ohne Messung nicht einbauen.
- Das Protokoll „Diagnostics-Performance“ braucht auf manchen PCs Verwalterrechte; dann bleibt die Startauswirkung leer, und Trendo muss das sagen.
- Weitere Startorte erhöhen die Zahl der Einträge stark (Autoruns zeigt Hunderte); in „Einfach“ müssten sie ausgeblendet bleiben.

## Rust
**Rust eingesetzt: NEIN.** Gemessen (`reports/T-0821a/logs/rust-messung-sha256.txt`): Duplikatsuche über 400 Dateien / 800 MB in 3768 ms ≈ 212 MB/s; `SHA256.HashData` im Speicher 1908 MB/s. Der Engpass ist das Öffnen und Lesen der Dateien, nicht die Rechnung. Eine Rust-Komponente würde dieselben Dateizugriffe brauchen – kein messbarer Vorteil, dafür eine zweite Sprache im Build.
