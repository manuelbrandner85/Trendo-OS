# T-0814: Zustimmung Ende-zu-Ende in den restlichen 14 Bereichen (Ziel 0.9.132)

**Ziel:** Die 14 nach T-0813 offenen Bereiche (Abläufe, Forensik, Lizenz, Recherche, Kreativ-Suite, Stimmen, KI fragen, Programme-Wiederherstellen, Setup-Abbild, Spiele, Handy, TV, Webdesign, Code mit KI) Ende-zu-Ende über den echten Claude-Weg prüfen, gefundene Lücken über den vorhandenen Mechanismus schließen, Reste aus T-0813 erledigen und den Wächter auf alle 35 Bereiche ausdehnen.
**Branch:** claude/T-0814-zustimmung-rest (Basis main bc466d28a, 0.9.131)
**Dateien/Bereich:** `src/Trendo.App/MainWindow.ClaudeBridge.cs` (Ziel eines Knopfs für die Karte `PlatteZiel`, Vorfrage `PlatteVorfrage`/`PlatteScharf`), die Knöpfe der 14 Bereiche (`MainWindow.Forensik.cs`, `.Lizenz.cs`, `.Research.cs`, `.ChatWindow.cs`, `.W4Suite.cs`, `.MusikStimmen.cs`, `.MusikEigeneStimme.cs`, `.ProgramShell.cs`, `.SetupAbbild.cs`, `.FreePort.cs`, `.ProgGameMixamo.cs`, `.PhoneEasy.cs`, `.Tv.cs`, `.WebDesignSite.cs`, `.KreativStudios4.cs`, `.Workflows.cs`), Vorfragen `.DiskMapPage.cs`, `.Fotoalbum.cs`, `.Sys11.cs`, Papierkorb `.Sys02.cs`, Notizbuch `.Helfer.cs`, Kern `W2/ClaudePlatte.cs` (Text `wiz-img-finish`), `W3/Research.cs` (`Folder`). Tests: App `T0814ZustimmungRest_Ui` (neu), `T0813ZustimmungE2E_Ui`, `T0813ExportZiele_Ui`; Kern `T0813ZustimmungAbdeckung`, `RechteKernFix13` (Ausnahme `CaRevertZiel`). Bildfälle `zustimmung-tv`, `notizbuch-seite` in `tools/Trendo.Render/Program.cs`. Beleg `reports/T-0814/`.
**Fertig, wenn:**
- [x] Punkt 1: je offenem Bereich mindestens ein E2E-Test (Nein → byte-gleich und Karte weg, Ja → genau die angekündigte Änderung, Karte nennt Datei/Ordner/Eintrag)
- [x] Punkt 2: Setup-Abbild über Test-Doppel (virtueller Stick als Testdatei, Entfernen vom PC als Zähler) und Papierkorb über einen umgeleiteten Test-Papierkorb (`TrashBinsOverride`); kein echtes Laufwerk, kein echter Papierkorb; Grenze im Bericht
- [x] Punkt 3a: Notizbuch-Titel überdeckt „Umbenennen“ nicht mehr (Bild vorher/nachher)
- [x] Punkt 3b: eine Rückfrage statt zwei bei Speicherplatz, Fotoalbum, Einstellungen-Zurücksetzen (und TV, Webdesign, PS2Recomp aufräumen)
- [x] Punkt 3c: Pfadvergleich ohne Groß/klein nur, wo das Dateisystem es tut (Export-Wächter)
- [x] Punkt 4: Wächter `Jeder_Bereich_hat_einen_E2E_Test` – Bereich ohne E2E-Test wird rot; Bestand `reports/T-0814/bestand.md`
- [x] Punkt 5: Fokus unverändert (T0811/T0812 grün), keine neuen Pinsel, Deutsch
- [x] Punkt 6: Rest offen in Bericht und Tabelle
- [x] Korrekturrunde 1: L1 Webdesign-CMS-Löschknöpfe in Liste/Tabelle, Karte mit Ziel, Sammlung zweistufig (`Webdesign_cms_delete`); L2 Vorfrage-Wächter App (`T0814Vorfrage_Ui`) und Kern (`Vorfrage_Knoepfe_nur_aus_der_festen_Liste`), `alltag-trash-empty` statt gleichnamigem `trash-empty`
- [x] Korrekturrunde 2: Laufzeitschutz `ClaudeActions.VorfrageKnoepfe`/`VorfrageErlaubt` in der Brücke, Kern-Wächter verschärft (Name direkt, Markierung nur in den Hilfen, Produkt- = Testliste), Mutationstest `Vorfrage_Markierung_nur_aus_der_Liste`; Baseline-Zeile `alltag-trash-empty`; `web-sprache-weg-*` zweistufig mit E2E `Webdesign_sprache_delete`
- [x] gezielte Läufe (T0777, T0801AltRest, T0806, T0808–T0813, T0780, RechteKern, NoFixedUser) grün; Renderbilder
**Nicht tun:** Volltest, Push nach main, Merge, Release, `dotnet build-server shutdown`, echte Laufwerke oder den echten Windows-Papierkorb anfassen.
**Am Ende:** Branch pushen, Bericht `tasks/T-0814-zustimmung-rest.bericht.md`.
