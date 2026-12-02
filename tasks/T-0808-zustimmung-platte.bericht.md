# Bericht T-0808: Knöpfe mit Wirkung auf der Platte nur mit Zustimmung

**Branch:** `claude/T-0808-zustimmung-platte` (Basis main 0.9.125 = 4766096ab), eigene Kopie in `%TEMP%\trendo-auftrag-T-0808`.
**Auftrag:** Hinweis H-b der Gegenprüfung T-0806 – Knöpfe, die auf der Platte löschen/umbenennen/verschieben, liefen außerhalb des Dateibaums nur über die Beschriftungsregel (Wort auf dem Knopf).

## Was war (Beleg)
- Zustimmung für Claude entschied `ClaudeActions.NeedsConsent(label, name, undoableDocument)`: fester Namensteil nur für den Dateibaum (`*-tree-delete|rename|name-ok|nuke-yes`, T-0806) und Programme (T-0764), sonst Wörter in Beschriftung/Name („lösch“, „entfern“, „papierkorb“ …). „Löschen“ allein galt in einem offenen Programm-Dokument als rückgängig machbar und fragte nicht. Der Plan-Weg (`ClaudePlanSafe`, `StepRisky`) nutzt dieselben Regeln.
- Folge (Rohbeleg `reports/T-0808/app-rot-vorher.txt`, alter Code mit den neuen Tests):
  - Videoschnitt „🗑“ bei Meine Exporte: Brücke `klicken ve-exp-del-0` → `ok:true`, keine Rückfrage, Meldung „„Unbenannt.mp4“ liegt im Papierkorb.“
  - Derselbe Knopf im Plan-Weg mit „Claude ohne Klicks“: lief sofort, ohne Plan-Karte.
  - Fotos ordnen „Einsortieren“/„Ja, 3 Fotos kopieren“: lief ohne Rückfrage.
  - Dateien „Einfügen“ nach „Ausschneiden“ (Verschieben): `ok:true`, keine Rückfrage.
- Wächter auf altem Code (`reports/T-0808/kern-waechter-rot-vorher.txt`): **36 Knöpfe mit Plattenwirkung ohne Kennzeichnung**.

## Was ist jetzt
- **Eine zentrale Liste** `ClaudeActions.PlattenKnoepfe` (`src/Trendo.Core/W2/ClaudePlatte.cs`): 45 Einträge „Name des Elements (mit `*` für Nummer/Id) → Wirkung in Alltagswörtern“. `DiskEffect(name)` = Liste + Dateibaum-Muster von T-0806.
  - `NeedsConsent` fragt bei `DiskEffect` **immer** – unabhängig von Beschriftung, Bedienstil und offenem Dokument. `Risky` markiert sie im Plan.
  - Die Beschriftungsregel bleibt als zusätzliche Absicherung unverändert.
  - Kein zweiter Weg: MCP-Brücke (`BridgeControlGuard` → Zustimmungskarte) und Plan-Weg (`ClaudePlanSafe` → Plan-Karte „Ausführen – ich bin einverstanden“) wie bisher.
- **Zustimmungsfrage in Alltagswörtern:** Bei Plattenwirkung sagt die Karte „⚠ Claude möchte ein exportiertes Video in den Papierkorb legen (Knopf „🗑“) – erlauben? Das ändert Dateien auf deinem PC.“ Knöpfe „Ja, machen“/„Nein“ wie bisher. Die Plan-Karte zeigt beim Schritt „⚠ ändert Dateien: …“.
- **Eigene Klicks** des Nutzers: unverändert, keine neue Rückfrage (in den Tests geprüft: Rückfrage würde dort eine Ausnahme werfen).
- **Testzugang:** `ClaudeBridgeForTest(…, withDock: true)` zeigt Rückfragen als echte Karte im Claude-Bereich (für den Kartentext-Test).

## Bestandsaufnahme (Punkt 1)
Quelle: Quelltext-Scan `T0808PlattenWaechter.Bestandsaufnahme` (Rohlog `reports/T-0808/kern-T0808-rohlog.txt`, 46 Funde, 93 interne Methoden geprüft) plus Durchsicht von Hand (mit „H“ markiert: vom Scan nicht erfasst). „Vorher“ = konnte Claude über die Brücke ohne Zustimmung drücken? Beleg: **T** = Test rot auf altem Code, **C** = Codepfad (Beschriftung gegen `ConsentRx`, Ausnahme „nur löschen im Dokument“).

| Name | Ort (Datei:Zeile) | Wirkung | Vorher ohne Zustimmung? | Jetzt |
|---|---|---|---|---|
| `fb-delete` | MainWindow.Dateien.cs:388 | Dateien in den Papierkorb | nein – Beschriftung „(in den Papierkorb)“ (C, Test grün) | Liste |
| `fb-nuke-yes` | MainWindow.Dateien.cs:555 | endgültig löschen | nein – „endgültig“ (C) | Liste |
| `fb-paste` | MainWindow.Dateien.cs:386 | verschieben/kopieren | **ja** (T) | Liste |
| `disk-trash`, `disk-trash-yes` | MainWindow.DiskMapPage.cs:101/105 | Papierkorb | nein – „Papierkorb“ (C) | Liste |
| `photo-trash-yes` | MainWindow.Fotoalbum.cs:208 | Foto in den Papierkorb | nein – „Papierkorb“ (C) | Liste |
| `photo-dups-yes` | MainWindow.Fotoalbum.cs:267 | Doppelte in den Papierkorb | **ja** – „Ja, verschieben“ (C) | Liste |
| `photos-apply` | MainWindow.KreativStudios2.cs:718 | Fotos kopieren/verschieben + umbenennen | **ja** (T) | Liste |
| `ms-delete`, `ms-menu-*-delete`, `ms-ctx-*-delete` | MainWindow.MusikStudio.cs:572/264 | Lied in den Papierkorb | nur ohne offenes Programm-Dokument gefragt (C); Menüeinträge nur bei offenem Menü erreichbar | Liste |
| `ov-delete` | MainWindow.MusikEigeneStimme.cs:173 | eigene Stimme löschen | wie oben („löschen“, C) | Liste |
| `vb-del-*` | MainWindow.MusikStimmen.cs:142 | Stimme löschen | **ja** – Beschriftung „🗑“ (C) | Liste |
| `ve-exp-del-*` | MainWindow.VideoExporte.cs:52 | Export in den Papierkorb | **ja** (T, Brücke und Plan) | Liste |
| `trash-empty` | MainWindow.W1Letter.cs:400 | Brief-Papierkorb leeren | nein – „Papierkorb leeren“ (C) | Liste |
| `wissen-del` | MainWindow.Wissen.cs:180 | Wissensseite in den Papierkorb | nein – „Papierkorb“ (C) | Liste |
| `nb-del` | MainWindow.Helfer.cs:731 | Notizbuchseite löschen | nur ohne Dokument (C) | Liste |
| `nb-rename` | MainWindow.Helfer.cs:729 | Notizbuchseite (Datei) umbenennen | **ja** – „Umbenennen“ (C) | Liste |
| `ask-history-clear` | MainWindow.ChatWindow.cs:296 | Verlauf löschen | nur ohne Dokument (C) | Liste |
| `prog-discard-*`, `prog-recover-no` | MainWindow.ProgramShell.cs:1067/366 | ungespeicherte Fassung löschen | **ja** – „Verwerfen“ (C) | Liste |
| `prog-restore-broken-drop` | MainWindow.ProgramShell.cs:1074 | beschädigte Datei löschen | **ja** im Dokument – „Entfernen“ (C) | Liste |
| `backup-one-yes` | MainWindow.BackupBrowser.cs:95 | Datei zurückholen, ersetzt heutige Fassung | Knopf **ja** („Ja, zurückholen“, C); Seite „sicherung“ fragt einmal je Lauf | Liste |
| `trendo-prog-purge-yes-*` | MainWindow.ProgrammSeite.cs:64 | Programmdaten endgültig löschen | nein – „endgültig“ (C) | Liste |
| `reset-yes` | MainWindow.Sys11.cs:77 | Einstellungen zurücksetzen | nein – „zurücksetzen“ (C) | Liste |
| `q-add` | MainWindow.Sys03.cs:65 | Datei in Quarantäne verschieben | **ja** – „In Quarantäne“ (C) | Liste |
| `btn-src-runtimes-clean` | MainWindow.SourceApps.cs:387 | Laufzeiten löschen | nein – „Grundprogramme entfernen“ (C) | Liste |
| `wiz-img-finish` | MainWindow.SetupAbbild.cs:126 | Abbild löschen | nein – „entfernen“ ohne Dokument (C) | Liste |
| `fp-clean-yes` | MainWindow.FreePort.cs:183 | alte Fassungen löschen | **ja** im Dokument – „Ja, entfernen“ (C) | Liste |
| `game-mixamo-signout` | MainWindow.ProgGameMixamo.cs:334 | Anmeldung löschen | nein – „abmelden“ (C) | Liste |
| `phone-easy-remove-*` | MainWindow.PhoneEasy.cs:432 | Gerät + Daten entfernen | nur ohne Dokument (C) | Liste |
| `tv-src-remove-*` (H) | MainWindow.Tv.cs:831 | TV-Quelle + Dateien | nur ohne Dokument (C) | Liste |
| `web-seite-loeschen-*` (H) | MainWindow.WebDesignSite.cs:89 | Seite löschen | nur ohne Dokument (C) | Liste |
| `web-sprache-weg-*`, `web-mod-weg-*` | MainWindow.WebDesignSite.cs:183, WebDesignMods.cs:90 | Sprache/Mod löschen | nur ohne Dokument (C) | Liste |
| `web-uebersetzung-weg-*` | MainWindow.WebDesignSite.cs:197 | Vorschlag löschen | **ja** – „Verwerfen“ (C) | Liste |
| `web-supabase-trennen` | MainWindow.WebDesignMods.cs:136 | Anbindung entfernen | **ja** – „Trennen“ (C) | Liste |
| `ca-claude-revert`, `ca-claude-revert-file` | MainWindow.KreativStudios4.cs:361/366 | Projektdateien überschreiben/löschen | **ja** – „Alles zurücknehmen“ (C) | Liste |
| `claude-draft-ok-*` (H), `claude-chat-del-yes` | MainWindow.ClaudeFallback.cs:140, ClaudeChat.cs:208 | Entwurf übernehmen (ersetzt) / Chat löschen | nein – Namen `claude-…` sind für Claude gesperrt (C) | Liste |
| `*-tree-delete/rename/name-ok/nuke-yes` | MainWindow.Kontextmenues.cs | Dateibaum | nein – T-0806 | Muster bleibt, zählt mit |

**Geprüft, ohne Plattenwirkung auf Nutzerdateien (bleiben ohne Zusatzfrage, mit Grund im Wächter):** `proj-rename-go` (nur Anzeigename, Ordner bleibt), `ms-rename-ok` (nur Titel), `anim-delete` (Ebene im Dokument, rückgängig), `photos-rename` (nur Einstellung; die Wirkung hat `photos-apply`), `builder-page-del` (Seite im Dokument), `prog-recover-yes` (übernimmt Rettung), `prog-rescue-*`, `new-odt`, Exporte „png“/„mp4“ (Speichern unter), Abbruch-/Nein-Knöpfe. Dazu 93 interne Methoden (eigene Zwischendateien, Ausgaben, Wiederherstellung, Rückgängig-Kopien; Liste `T0808PlattenWaechter.Intern`).
**Für Claude nicht erreichbar:** `fb-rename-box` (nur mit Enter), Ziehen und Ablegen in „Dateien“, Menüeinträge ohne Namen (z. B. Rechtsklick der Dateifläche).

## Tests (je Punkt vorher rot)
- **Kern** `tests/Trendo.Core.Tests/T0808PlattenWaechterTests.cs` (Klasse `T0808PlattenWaechter`, 3 Tests):
  - `Neue_Plattenknoepfe_sind_gekennzeichnet` (Punkt 3): **vorher rot** mit 36 ungekennzeichneten Knöpfen (`reports/T-0808/kern-waechter-rot-vorher.txt`), jetzt grün. Prüft die Kennzeichnung über `DiskEffect` (per Reflexion, damit der Test auf altem Code übersetzbar ist und die Liste zeigt).
  - `Bestandsaufnahme` (Punkt 1): schreibt alle Funde mit Ort, Grund und Einordnung in die Testausgabe.
  - `Ausnahmen_gibt_es_noch`: interne Methoden und Ausnahmen gibt es noch (keine stillen Lücken).
- **Kern** `tests/Trendo.Core.Tests/T0808PlattenListeTests.cs` (Klasse `T0808PlattenListe`, 3 Tests; vorher nicht übersetzbar = rot):
  - unabhängig von der Beschriftung („“, „🗑“, „OK“, „Weiter“); keine toten Einträge; Wirkung passt hinter „Claude möchte …“.
  - `Jede_Stelle_fragt` (Punkt 4, Entscheidung): jede Stelle der Liste fragt mit jeder Beschriftung, im Dokument und außerhalb.
- **App** `tests/Trendo.App.Tests/T0808ZustimmungPlatteUiTests.cs` (Klasse `T0808ZustimmungPlatte_Ui`, 5 Tests, Headless-Fenster, echte Dateien):
  - `Video_export_delete` (Videoschnitt), `Photos_apply` (Fotos ordnen), `Dateien_paste_and_delete` (Dateien), `Plan_needs_run_click` (Plan-Weg, Modus „ohne Klicks“): ohne Ja bleibt alles auf der Platte, mit Ja wirkt der Knopf, eigener Klick wirkt ohne Rückfrage. **Alle vier vorher rot** (`reports/T-0808/app-rot-vorher.txt`).
  - `Consent_card_text` (Punkt 5): echte Zustimmungskarte im Claude-Bereich mit „Claude möchte … – erlauben?“, „Nein“ lässt die Datei stehen (vorher nicht übersetzbar, `withDock` neu).

## Kommandos und Ergebnisse
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern gezielt (`T0808`, `T0777Stille`, `T0806`, `ClaudeExtrasTests`, `TrendoMcpTests`, `RechteKernFix1/2`, `NoFixedUser`): **187 gesamt, 187 bestanden**, 0 Fehler (`reports/T-0808/kern-gezielt-rohlog.txt`).
- Kern `T0808*` allein: 6/6 (`reports/T-0808/kern-T0808-rohlog.txt`).
- App gezielt, 48 Klassen (alle Claude*-Klassen, AssistChain, T0728, T0780, T0782, T0788 ×2, T0799, T0800, T0802, T0806, T0808, KreativStudios2, VideoSchnittPlus, T0754 Dateien, Kie, OsStyles, RechteKernFix2, Studios*, StudioUebergabe, ReferenzStudioSpiele): **Total 434, Failed 0, Skipped 6** (nur Echtläufe mit Variable: 5 × T-0775 ECHT, 1 × T-0707 ECHT), 451 s (`reports/T-0808/app-gezielt-rohlog.txt`).
- Belege `reports/T-0808/` mit `SHA256.txt`, Benutzername durch `<user>` ersetzt. Kein Volltest (macht die Hauptsitzung).

## Abnahmekriterien (für dieses Paket)
1. Leere Vorlage → Ergebnis: nicht Teil des Pakets (NICHT GETESTET).
2. Fremddatei: nicht Teil des Pakets (NICHT GETESTET).
3. Absturz ≤ 30 s: nicht Teil des Pakets (NICHT GETESTET).
4. KI im offenen Dokument: **TEILWEISE** – Claude bedient Plattenknöpfe nur mit Zustimmung (Brücke und Plan-Weg geprüft); Claude ist nachgebildet (Brücke im Test, `ClaudeRunOverride`), kein Abo-Echtlauf.
5. Klick bis Datei: **TEILWEISE** (nach der Gegenprüfung ehrlich nachgezogen) – Ende-zu-Ende vom Klick bis zur Datei im Testordner für Videoschnitt, Fotos ordnen, Dateien (Windows, Mac, GNOME), Alltag › Dateien (Umbenennen), Plan-Weg und MCP-„exportieren“; für die übrigen ~70 Einträge der Liste nur die gemeinsame Entscheidungsregel (Kern), kein Ende-zu-Ende-Test. Die erste Fassung hatte Mac/GNOME-Menüs, SYS-02, die Kreativ-Suite und „Rückgängig“ in „Dateien“ übersehen.
6. Einfach/Profi, Kürzel, Rechtsklick, Ziehen: unverändert, nicht Teil des Pakets (NICHT GETESTET).

## Nicht geprüft / ehrlich ersetzt
- **Papierkorb:** Videoexport im Test in einen Testordner verschoben (`ExportRecycleOverride`), Dateien im Testmodus-Papierkorb von Trendo – nicht der Windows-Papierkorb.
- **Claude:** nachgebildet (Brücke direkt, Plan mit `ClaudeRunOverride`), kein Abo-Lauf.
- **Ende-zu-Ende** nur für Videoschnitt, Fotos ordnen, Dateien, Plan-Weg und Kartentext. Für Musik, Stimmen, Notizbuch, Wissen, Brief-Papierkorb, Sicherung, Programmpflege, Webdesign, Spiele, Handy, TV, Code mit KI prüft nur die gemeinsame Entscheidungsregel (`Jede_Stelle_fragt`); Brücke und Plan nutzen genau diese Regel.
- Kartentext und Plan-Karte nicht im Bild geprüft (nur Text geändert, Aufbau und Farben wie bisher; `Trendo.Render` zeigt den Claude-Bereich mit Karte nicht).
- **Grenzen des Wächters:** Aufrufketten tiefer als eine App-Methode, mehrfach definierte Methodennamen (lokale `Run`/`B`), Knöpfe ohne Namen, zur Laufzeit zusammengesetzte Handler, Kern-Methoden ohne Verb im Namen. Er ersetzt keine Durchsicht; die von Hand gefundenen Einträge (H) stehen trotzdem in der Liste und werden über „keine toten Einträge“ gehalten.

## Offene Punkte
- (erledigt in der Korrekturrunde: `fb-undo`/`fb-redo`/`fb-mi-*` stehen jetzt in der Liste.)
- Umbenennen von Anzeigenamen (Projekt, Liedtitel) bleibt ohne Zusatzfrage (keine Datei betroffen).

## Geänderte Dateien
- neu: `src/Trendo.Core/W2/ClaudePlatte.cs`, `tests/Trendo.Core.Tests/T0808PlattenWaechterTests.cs`, `tests/Trendo.Core.Tests/T0808PlattenListeTests.cs`, `tests/Trendo.App.Tests/T0808ZustimmungPlatteUiTests.cs`, `reports/T-0808/*`, `tasks/T-0808-zustimmung-platte.md`, `tasks/T-0808-zustimmung-platte.bericht.md`
- geändert: `src/Trendo.Core/W2/TrendoMcp.cs` (1 Zeile), `src/Trendo.Core/W2/ClaudeExtras.cs` (1 Zeile), `src/Trendo.App/MainWindow.ClaudeBridge.cs`, `src/Trendo.App/MainWindow.ClaudeOperate.cs` (1 Zeile); Korrekturrunde zusätzlich `src/Trendo.App/MainWindow.Dateien.cs` (Menünamen), `src/Trendo.App/MainWindow.KreativStudios2.cs` (`photos-apply-yes`), `tests/Trendo.App.Tests/KreativStudios2UiTests.cs` (Knopfname des zweiten Klicks)

## Vorschlag für `neuerungen/0.9.126.md`
- Claude fragt jetzt immer, bevor es auf deinem PC etwas löscht, in den Papierkorb legt, umbenennt, verschiebt oder überschreibt – in allen Programmen, nicht nur im Dateibaum. Beispiele: ein Video bei „Meine Exporte“ wegwerfen, Fotos einsortieren, Dateien einfügen (auch über das „⋯“- bzw. „☰“-Menü im Mac- und GNOME-Stil), viele Dateien umbenennen, eine Dateiaktion rückgängig machen, eine ungespeicherte Fassung verwerfen, eine Sicherung zurückspielen, Projektdateien auf den Stand vor Claude zurücksetzen.
- Auch „Ablauf ausführen“ und „Papierkorb von Windows leeren“ fragen, wenn Claude sie drücken möchte.
- Exportiert Claude ein Dokument unter einem Namen, den es schon gibt, legt Trendo eine neue Datei „name (2)“ an – nichts wird überschrieben.
- Die Frage sagt in einfachen Worten, was passiert: „Claude möchte ein exportiertes Video in den Papierkorb legen – erlauben?“ Ohne dein Ja bleibt alles, wie es ist. Im Plan steht bei so einem Schritt „⚠ ändert Dateien: …“.
- Deine eigenen Klicks funktionieren wie bisher, ohne zusätzliche Rückfrage.

## Korrekturrunde nach der unabhängigen Gegenprüfung (Stand 339016e9c, „nicht freigabefähig“)
| Befund | Was war (Beleg) | Was ist jetzt | Test (vorher rot → jetzt grün) |
|---|---|---|---|
| **M1** Mac/GNOME-Menü ohne Namen | „⋯“/„☰“-Einträge ohne `Name`; Brücke fand „Einfügen“ über die Beschriftung und verschob ohne Rückfrage (`reports/T-0808/korrektur-app-rot-vorher-dateien.txt`: „mac: Einfügen (Verschieben) lief ohne Zustimmung“) | `Mi(…, name)`: `fb-mi-newfolder/-rename/-copy/-cut/-paste/-trash/-system/-hidden`, `fb-area-*`, `fb-item-*`; `fb-mi-paste`, `fb-area-paste`, `fb-mi-trash`, `fb-item-trash` in der Liste. `BridgeControlGuard`: **jeder Menüeintrag ohne Namen fragt immer** („… hat keine feste Kennung und könnte Dateien ändern“) | App `Dateien_paste_and_delete` jetzt in Windows, Mac, GNOME (Mac über die Beschriftungen „Ausschneiden“/„Einfügen“); `Unnamed_and_mirror_menu_items_ask` |
| **M2** SYS-02 fehlte | `ren-apply` (Renamer.Apply → File.Move) ohne Rückfrage (`korrektur-app-rot-vorher.txt`: „Umbenennen lief ohne Zustimmung“) | `ren-apply`, `ren-undo`, `photo-apply`, `zip-conflict-replace` in der Liste; dazu `dlsort-apply`/`dlsort-undo` (Downloads sortieren, gleicher Weg). Wächter: `Renamer.(Apply|Undo)`, `Archives.(Unpack*|Pack)` | App `Alltag_ren_apply`; Kern `Korrektur_nachgetragen`; Wächter vorher rot (14 Funde, `korrektur-kern-rot-vorher.txt`) |
| **M3** `suite-rename-ok` | fehlte; Wächter suchte `CreationMappe.Rename` | in der Liste; Wächter `CreationSuite.Rename` und Auflösung lokaler Funktionen je Datei („Commit“) | Wächter vorher rot (`suite-rename-ok (W4Suite.cs:180: Commit)`) |
| **M4** Rückgängig in „Dateien“ | `fb-undo/redo`, `fb-mi-undo/redo/history-*` nicht gekennzeichnet | in der Liste: „die letzte Dateiaktion zurücknehmen/wiederholen (verschiebt oder löscht Dateien)“ | Kern `Korrektur_nachgetragen` |
| **S1** | `letter-discard-*`, `<präfix>-discard-*`, `backup-restore-yes-*`, `q-restore-*` fehlten | allgemeines Muster `*-discard-*` (trifft nur Verwerfen-Knöpfe der Wiederherstellen-Karten: prog-, letter-, office-, wd-, LinkSlots), `backup-restore-yes-*`, `q-restore-*` | Kern `Korrektur_nachgetragen` (auch: `discard` allein trifft nicht); Wächter vorher rot (`backup-restore-yes-*`, `q-restore-*`) |
| **S2** doppelte Rückfrage | `photos-apply` fragte beim Nachfrage-Klick schon; `disk-trash` schaltet nur die Frage scharf | ausführender Knopf heißt `photos-apply-yes` (nur er in der Liste), `disk-trash` aus der Liste (`disk-trash-yes` bleibt). Bestehender Test `KreativStudios2_Ui.Photos` nutzt den neuen Namen für den zweiten Klick (nicht geschwächt) | App `Photos_apply`: erster Klick ohne Rückfrage, `photos-apply-yes` genau eine Rückfrage je Vorgang (vorher rot: Name fehlte) |
| **S3** Wächter Stufe 2 | Kern-Methoden nur über Verben im Namen | Kern-Methoden mit Plattenwirkung über ihren **Körper**; App-Aufrufe über `Klasse.Methode(` oder den deklarierten Typ des Empfängers; Kern-Methoden nur auf Trendo-eigenen Dateien mit Grund in `KernIntern`. Typ-Erkennung über Klammerblöcke (verschachtelte Records). Neu gefunden und aufgenommen: `trash-yes`, `for-del-*`, `lic-remove`, `rs-end`, `trendo-prog-restore-*`, `wiz-img-write`, `dlsort-*` | Wächter vorher rot (14), jetzt grün; `Bestandsaufnahme` 64 Funde |
| **S4** Spiegel `menu-<knopf>` | Spiegel-Einträge prüften nur ihren eigenen Namen | `DiskEffect`/`DiskEffectText` behandeln `menu-…` wie den Knopf; `BridgeControlGuard` prüft zusätzlich `OsSpiegel.Knopf.Name`, `ClaudePlanSafe` ebenso | Kern `Korrektur_nachgetragen` (`menu-ve-exp-del-0`), App `Unnamed_and_mirror_menu_items_ask` (Spiegel mit fremdem Namen auf `fb-delete`) |
| **H1** `exportieren` überschrieb | vorhandene Zieldatei ohne Rückfrage überschrieben (`korrektur-app-rot-vorher.txt`: Inhalt ersetzt) | freier Name über `PdfTools.Free` („bibel (2).md“), Meldung nennt ihn | App `Export_tool_never_overwrites` |
| **H-klein** | Regex je Aufruf gebaut | einmal statisch (`PlatteEinzeln`) | – |

**Läufe Korrekturrunde:**
- `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Rot (alter Stand 339016e9c, neue Tests): Kern 3 Tests rot (Wächter 14 Funde, `Korrektur_nachgetragen`, Kennzeichnung) – `reports/T-0808/korrektur-kern-rot-vorher.txt`; App 5 von 8 rot (Fotos, Dateien/Mac, Umbenennen, exportieren, Menü ohne Namen/Spiegel) – `korrektur-app-rot-vorher.txt`, `korrektur-app-rot-vorher-dateien.txt`.
- Kern gezielt (T0808, T0777Stille, T0806, ClaudeExtras, TrendoMcp, RechteKernFix1*/2, NoFixedUser): **188/188** (`korrektur-kern-gezielt-rohlog.txt`); T0808 allein 7/7, Bestandsaufnahme 64 Funde (`korrektur-kern-T0808-rohlog.txt`).
- App gezielt: 58 Klassen (alle Claude*-Klassen, T0806, T0808, T0728, T0780/82/88, T0799, T0800/02, KreativStudios2, VideoSchnittPlus, T0754 Dateien, OsStyles, Sys02_Alltag, ZipConflict, RechteKernFix2/4/13, HelferFeedback, StudioHeading, EveryButton_Alltag, T0763SystemAlltag, W0_SetupWizard, ReferenzStudioSpiele, StudioUebergabe, Studios*, Kie): **Total 470, Failed 0, Skipped 6** (nur Echtläufe mit Variable), 588 s (`korrektur-app-gezielt-rohlog.txt`).

## Korrekturrunde 2 (Nachprüfung auf c613cb561: freigabefähig, kleine Punkte)
| Punkt | Was ist jetzt | Test (vorher rot) |
|---|---|---|
| **S2** Text `trash-yes` | „den Papierkorb von Windows endgültig leeren (alles darin ist danach weg)“ – der Knopf leert den System-Papierkorb (`Trash.List(WindowsBin(), LinuxTrash())` → `Trash.Empty`) | Kern `T0808PlattenListe.Papierkorb_Text` |
| **S1** `KernIntern` | Dictionary mit Grund je Eintrag (146 Einträge); Platzhalter „Klasse.*“ nur noch für reine Speicher-/Sperrklassen (AtomicFile, CrashLog, TempDir, ProfileLock, MpvSafe). WorkflowEngine, DataLocation, PdfTools, Ooxml, MediaFields einzeln mit Grund: `WorkflowEngine.RunLeasedAsync` „verschiebt/benennt Nutzerdateien – abgesichert durch die Ablauf-Freigabe (ApprovalGate) und den Knopf ‚Ausführen‘“, `wf-run-*` neu in der Liste; `DataLocation.MigrateLegacy` ist kein Knopf (einmaliger Umzug beim Start, verschiebt nur, wenn am Ziel nichts liegt) – einen Knopf, der den Datenordner verschiebt, gibt es nicht (geprüft: keine Aufrufe in `src/Trendo.App`). PDF-Werkzeuge schreiben in Ausgabedateien mit freiem Namen (`PdfTools.Free`/`PwOut`, `Beside`, `DocScan.Unique`), Office-Metadaten in „…-ohne-metadaten“, Medien in „medien/v<n>/…“ | Kern `T0808PlattenWaechter.KernIntern_mit_Grund` |
| **H1** Kartentext | Menüeintrag ohne Namen: allgemeine Karte („… hat keine feste Kennung, Trendo kann seine Wirkung nicht prüfen“) ohne „Das ändert Dateien auf deinem PC.“; Untereinträge von Playlist/Album/Arbeitsbereich im „⋯“-Menü von Trendo Musik heißen `ms-menu-<n>-<menü>-<id>` bzw. `-standard`/`-neu` | App `Unnamed_item_general_card`, `Music_collection_items_named` |
| **H2** | Kommentar beim Muster `*-discard-*`: bewusst breit, neue Verwerfen-Knöpfe fragen automatisch mit | – |

Läufe Runde 2: Rot auf c613cb561 (`reports/T-0808/runde2-*-rot-vorher.txt`: 2 Kern-, 2 App-Tests); Kern gezielt **190/190**; App gezielt 37 Klassen (alle Claude*-Klassen, T0806, T0808, T0800/02, Sys02_Alltag, KreativStudios2, OsStyles, MusikExtend, W2 (Abläufe), T0742, AssistChain): **Total 158, Failed 0, Skipped 6** (nur Echtläufe mit Variable), 422 s (`runde2-app-gezielt-rohlog.txt`).

## Status
Umgesetzt, beide Gegenprüfungen eingearbeitet und gezielt getestet; Branch gepusht, nicht gemergt.
