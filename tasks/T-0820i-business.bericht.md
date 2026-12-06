# T-0820i Business & Geld – Zusammenführung, Bericht

Zweig `claude/T-0820i-business`, Basis main `fbd489d37` (0.9.137), Ziel 0.9.138. Nicht nach main, kein Release, kein Volltest.

## Zusammengeführt (je `--no-ff`)

| Commit | Inhalt |
|---|---|
| `878b2a7ac` | Paket a `claude/T-0820a-business` (38f17c5fb): Mahnungen, Belege & Spesen, Preise kalkulieren |
| `0781045dd` | Paket b `claude/T-0820b-business` (2a8d17fd3): Flyer & Visitenkarten, Verkaufsseiten, Newsletter gestalten |
| `c91cb7a4d` | Paket c `claude/T-0820c-business` (dc2ef4054): Social Media planen, Produktfotos für Shops, Terminbuchung |
| `86ab3ff9f` | Nähte nach dem Zusammenführen |
| `858e29505` | T-0771-Wächter wieder grün |
| `c081a4583` | Redaktionsplan-CSV mit ExportZelle |
| `074b2b8d9` | Produktfotos: Motiv und Schatten nie bündig am Rand |
| `2da3b614b` | Kopfzeilen-Hinweis (erste Fassung) |
| `958425d96` | Rote aus dem Zusammenführen (gezielter Lauf 1) |
| `d6a369869` | Kopfzeilen-Hinweis mit Kurzform (endgültig) |
| `935b38cd7` | Bilder |
| `59a9dc9e5` | Verkaufsseiten-Namen „vs-…“ |
| `90352b291` | Register, Katalog, gezielter Lauf 2 |

## Konflikte und Lösung

Grundsatz: alle Einträge behalten, keine doppelten, an Listenenden erst a, dann b, dann c.

- **Listen** (`MainWindow.PromptChips.cs`, `MainWindow.W6.cs` mit den Init-Aufrufen aller neun, `StudioCatalog.cs`, `StudioIcons.cs`, `CapabilityCatalog.cs`, `IntelligencePromptModel.cs`, `StudioKnowledge.cs`, `StudioProfiles.cs`, `StudioTeams.cs`, `einfach-vorher-ausgeblendet.txt`, `tools/studio_bilder.py`, Render `Program.cs`, `docs/improvement-42/studio-capability-matrix.md`): beide Seiten aneinandergehängt.
- **JSON** (`STUDIOBILDER.json` 102 Einträge, `docs/programme/katalog.json` 142 Programme): als Vereinigung der Arrays.
- **requirements.yaml**: Stand a + neue Einträge von b und c; alle neun `STUDIO-*`-Einträge vorhanden.
- **Naht in `StudioKnowledge.cs`**: Git ließ die gemeinsame Zeile `true),` hinter Block a/b weg (CS1026) – ergänzt.
- **Namenskollision a ↔ b** (CS0111/CS0102): Spesen und Verkaufsseite hießen beide `SpSpec`, `SpModes`, `_spMode`, `SpWorkspace` … – die Verkaufsseite heißt im Code jetzt `Vs*` (86ab3ff9f), und in der Oberfläche `vs-…` statt `sp-…` (59a9dc9e5). Die Oberflächennamen waren teils gleich (`sp-work`, `sp-item-…`, `sp-del`); dadurch erkannte der Katalog in Belege & Spesen den „Abschnitts-Baukasten“ der Verkaufsseite. Test `T0820iNamen_Ui` vorher rot, nachher grün.
- **Feste Zahlen nachgezählt**: PromptBarTests 102 Studios, StudioFoldsUiTests 80 in der Übersicht, PromptActionTests Adapter 126/Partial 97, Kern `Missing_tool_blocked` 102, Matrix „100 Katalogeinträge, 126 registrierte Aktionen“. Business & Geld hat 12 Studios in der Übersicht (Bild `studios-business-geld.png`).
- **Übersicht „Einfach“ unter 400 Wörtern** (Grenze nicht erhöht): Kurztexte von Flyer & Visitenkarten, Verkaufsseiten, Newsletter, Belege & Spesen und Social Media gekürzt (Lauf 1: 405 Wörter, jetzt grün).
- **KATALOG-Kopfzeile nachgezählt**: 142 Programme in 99 Studios (main 133 in 90 plus neun). Die im Auftrag genannte Zahl „139 in 96“ stimmt mit dem Repo nicht überein; die drei Zeilen von Paket c fehlten bisher in `KATALOG.md`.

## T-0771 auf main: Ursache und Behebung

- Ursache: Der Wächter `T0771DispatcherWaechter` verbietet direkte `Dispatcher.UIThread.Post(` in `src/Trendo.App`. Drei solche Aufrufe kamen mit **T-0816b2** (Commit `92204ce07`, Korrekturrunde Design-Etappe B) in `MainWindow.StartMenu.cs` (Zeilen 246, 327, 333) – nicht mit Etappe C.
- Behebung (858e29505): `UiThread.Post(...)` mit gleicher Priorität; im Programm gibt es nur einen Dispatcher, das Verhalten bleibt gleich.
- Rot: `reports/T-0820i/logs/rot-T0771-vorher.txt` (1 Fehler mit den drei Fundstellen). Grün: `gruen-T0771-nachher.txt` (5/5 mit T0807DispatcherWaechter); im gezielten Lauf 2 grün.

### Weitere Basis-Rote
- **T-0733 Künstlerstudio** (`Art_select_move_scale`): rot auf main `fbd489d37` **und schon auf 0.9.136** `8147809ac` (`basis-rot-T0733-*.txt`) – also nicht aus Etappe C. Ursache (gemessen): Bei 1600 × 1000 wird die Malfläche auf ihre Mindesthöhe 300 px gedrückt (Lage im Fenster y ≈ 540); die Werkzeugleiste `art-toolbar` (ZIndex 1) liegt über dem Startpunkt des Lassos, der Mausdruck trifft den Knopf `art-sel-clear` statt der Fläche. **Nicht behoben** – braucht eine Layout-Entscheidung im Künstlerstudio außerhalb der Business-Etappe.
- Sonst keine weiteren Roten aus Etappe C im gezielten Umfang (Kern 3396, App 2075 Tests).

## ExportZelle in b und c

- **c – Social Media planen**: Der Redaktionsplan (CSV) nutzt jetzt `ExportZelle.Csv`; der Import nimmt das Schutz-Apostroph über das neue `ExportZelle.Zurueck` wieder ab (Titel, Text, Bild, Notiz). Test `T0820iExport` (3 Fälle): vorher 1 rot (`rot-T0820iExport-vorher.txt`), nachher 50/50 mit T0820a/T0820c (`gruen-T0820iExport-nachher.txt`).
- **c – Terminbuchung**: exportiert ICS und HTML (HTML kodiert), keine CSV/Tabelle – nichts zu tun.
- **b**: Flyer, Verkaufsseiten und Newsletter haben **keinen CSV- oder Tabellen-Export** (PDF, PNG, SVG, HTML, EML, TXT). Dort ist ExportZelle nicht anwendbar; ein Test dafür wäre eine Attrappe.

## Sichtprüfung der Hauptsitzung (drei Befunde)

1. **Produktfotos, Vase am oberen Rand**: Messung – bei 85 % Füllung (Amazon) war oben 7,5 % Rand; bündig wurde es bei hoher Füllung (bis 98 %) und mit Schatten. Jetzt: Füllung höchstens 94 %, und `Einpassen` verkleinert, bis Motiv **und** sichtbarer Schatten mindestens 3 % Rand haben, für alle Vorgaben und eigene Formate, auch hohe und schmale Motive. Test `T0820iProduktfotoRand` (Amazon, eBay, Etsy, Shopify × hoch/breit/Vase × Schatten; eigene 800×400 und 400×800): vorher 14 von 27 rot, nachher 36/36. Neues Bild `produktfotos-profi.png` (Vase mit Rand).
2. **Flyer und Verkaufsseiten, Kopfzeilen-Hinweis abgeschnitten**: Mit echter Schrift waren bei 1600 px in „Professionell“ alle neun Business-Programme betroffen (17–86 px Breite). Erste Lösung (immer volle Breite reservieren) machte T-0728 rot, eine zweite Zeile verletzte T-0710. Endgültig (`MenuBarFitIn`): voller Hinweis, wenn er in zwei Zeilen passt; sonst Kurzform „Vorlage geöffnet.“ (Name steht links, voller Satz im Tooltip); erst wenn auch die nicht passt, wandern hintere Menüs für die vier Sekunden des Hinweises unter „…“. Fehlerhinweise verdrängen keine Menüs. Prüfung mit echter Schrift: Render-Modus `TRENDO_KOPF_AUDIT` + `MainWindow.HeadAudit`, Test `T0820iKopfzeile_Ui` (vorher 9 Befunde, nachher 0). D9 (`T0816Leiste_Ui` 14/14), T0728, T0710, ProgramHeadDesign grün.
3. **Übrige Studios in Profi bei 1600 px**: Der Audit prüft alle neun Business-Programme, je mit der Vorlage mit dem längsten Namen – 0 Befunde. Programme außerhalb von Business & Geld sind im Audit nicht enthalten (Liste über `TRENDO_KOPF_AUDIT=<schlüssel,…>` erweiterbar).

## Weitere Rote aus dem Zusammenführen (gezielter Lauf 1)

`reports/T-0820i/logs/gezielt-lauf1/` – 7 Rote, behoben in 958425d96 bzw. d6a369869:
- W0b-01 Fachwörter: „KI-Laufzeit“/„Laufzeit“ in Produktfotos → „KI-Baustein“ (c).
- Symbole eindeutig: Preise kalkulieren hatte den Fluent-Namen von SPEC-03 → „price-calculator“ (a, auf dessen Zweig schon rot).
- Claude in jedem Studio: drei c-Profile hatten drei statt vier Startideen (c).
- T-0813 Export-Wächter: Produktfotos PNG/JPG ohne Foto im Stapel → Vorbereitung mit echtem Testfoto (c).
- V10 Übersicht 405 Wörter → Kurztexte gekürzt.
- T-0728 C1: durch die erste Kopfzeilen-Lösung → Kurzform-Lösung.
- T-0733: Basis-Rot (oben).

## Tests

| Lauf | Ergebnis |
|---|---|
| Release-Build `Trendo.sln` | 0 Fehler (`logs/build-release-final.txt`) |
| Gezielt 1 (`tools/gezielt.sh fbd489d37 -n 3`) | Kern 3282/3309, 0 Fehler · API 16/16 · App 7 Fehler (oben) |
| Gezielt 2 (Stand 935b38cd7) | Kern 3369 bestanden, 0 Fehler, 27 übersprungen · API 16/16 · App 2029 bestanden, **1 Fehler (T-0733 Basis-Rot)**, 45 übersprungen; Abgleich 834 von 892 Soll-Klassen, 0 Pflicht-Klassen fehlen (`logs/gezielt-lauf2/ergebnis.txt`) |
| T0777StilleTests | 4/4 im Lauf 2 |
| Nach Umbenennung vs-… | T0820iNamen + T0820b + T0820a: 26, 0 Fehler · Register/Katalog Kern 105/105, App 182/182 |

Übersprungene Tests sind Echtläufe mit Grund (Ollama, Claude, mpv, Chrome, Tesseract usw.), keine stillen Sprünge.

Rot-Protokolle (`reports/T-0820i/logs/`): `rot-T0771-vorher`, `rot-T0820iExport-vorher`, `rot-T0820iProduktfotoRand-vorher`, `rot-T0820iKopfzeile-vorher`, `rot-T0820iNamen-vorher`, `rot-T0728-reserve`, `rot-T0728-kurzform-mit-fehler-reserve`, `rot-T0710-zweite-zeile`, `rot-T0820iKopfzeile-nur-kurzform`, `rot-T0820iKopfzeile-ohne-reserve-bei-ueberlauf`, `basis-rot-T0733-*`, dazu die Gruppenlogs in `gezielt-lauf1/`. Benutzerpfade sind durch `C:\Users\<user>` ersetzt.

## Register

`requirements.yaml`: die neun Einträge auf `implementation_status: IMPLEMENTED`, `test_status: TESTED` mit Beleg `reports/T-0820i/logs/gezielt-lauf2/ergebnis.txt` und SHA-256 (EvidenceTests grün). Notiz je Eintrag: gezielte Läufe, kein Volltest; QA-017, QA-019 und Code-Signing offen, nicht als bestanden markiert.

## Bilder (`reports/T-0820i/bilder/`, 1600 × 1000, alle selbst angesehen)

- `studios-business-geld.png` – Übersicht „Studios“, Bereich „Business & Geld (12)“, alle 12 Karten (Render-Schalter `TRENDO_STUDIO_FILTER=business`).
- Je Studio in „Professionell“ mit Beispielvorlage: `mahnungen-profi.png`, `belege-spesen-profi.png`, `preise-profi.png`, `flyer-visitenkarten-profi.png`, `verkaufsseiten-profi.png`, `newsletter-profi.png`, `social-media-profi.png`, `produktfotos-profi.png`, `terminbuchung-profi.png`.
- `SHA256SUMS.txt` aus den Repo-Dateien.

## Neuerungen-Entwurf

`tasks/T-0820i-neuerungen-entwurf.md` (0.9.138): Abschnitte je Studio, „Außerdem“, „Ehrlich“ mit den Resten aus den drei Paketberichten. Jede Aussage per Suche im Code gegengeprüft.

## Ehrliche Reste

- T-0733 Künstlerstudio bleibt rot (Basis-Rot seit spätestens 0.9.136, Ursache oben).
- Kein Volltest (Vorgabe). Der gezielte Lauf deckt 834 von 892 Soll-Klassen ab; die übrigen haben keine eigenen Tests.
- Der Kopfzeilen-Audit mit echter Schrift umfasst die neun Business-Programme, nicht alle 142.
- Fehlerhinweise in der Kopfzeile können in sehr vollen Kopfzeilen weiter gekürzt erscheinen (Tooltip und Meldungen zeigen den vollen Satz); nur flüchtige Hinweise haben eine Kurzform.
- In der Übersicht „Studios“ ist rechts in der KI-Karte der Untertitel „Kostenlose KI für jede Aufg…“ vom Knopf „Öffnen“ verdeckt (sichtbar in `studios-business-geld.png`) – nicht aus diesem Paket, nicht behoben.
- Katalog-Ampel: Mahnungen, Belege & Spesen, Preise (69–70) und Social, Produktfotos, Terminbuchung (55) stehen rot; in allen sechs Zeilen steht „keine eigene erkannt“ bei der Arbeitsfläche, weil die Erkennungsliste in `MainWindow.ProgramCatalog.cs` deren Flächen noch nicht kennt. Die Bewertung wurde nicht angepasst.
- Die Reste der Pakete gelten weiter (siehe Entwurf „Ehrlich“): Auslandspauschalen fehlen, Tesseract nötig, DATEV nur mit eigenem Prüfer, CMYK ohne Profil, Newsletter über E-Mails ohne Bilder, KI-Freisteller nicht mit echtem Modell geprüft, Buchungsseite muss selbst veröffentlicht werden.
- Rest-Ordner `%TEMP%\trendo-auftrag-T-0820a`: enthält nur `.git\sg-reviewed-diffs` (666 Bytes, Hook-Prüfsummen), die gesperrte `sg-inflight-*` gibt es nicht mehr. Das entspricht nicht der Löschbedingung des Auftrags („sonst leer“ und `sg-inflight` entsperrt) – stehen gelassen.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Paket T-0820i (Business & Geld zusammenführen)
- Verwendete Sprachen: C# (.NET 10, Avalonia 12); Python nur für Hilfsskripte außerhalb des Repos
- Rust eingesetzt: **NEIN**
- Rust-Komponenten: keine
- Grund der Sprachwahl: Trendo ist C#/.NET; die Änderungen sind Oberflächen-Layout, Bildeinpassung und Exportlogik im bestehenden Code. Kein gemessener Engpass, der Rust rechtfertigen würde (Seiten öffnen in 9–14 ms).
- Durchgeführte Tests: zwei gezielte Läufe seit `fbd489d37`, Einzelklassen nach jeder Änderung, Release-Build, Render-Audit mit echter Schrift
- Gemessene Verbesserungen: Kopfzeilen-Befunde 9 → 0; Produktfoto-Randfälle 14 rot → 0; Übersicht „Einfach“ 405 → unter 400 Wörter
- Offene Probleme: siehe „Ehrliche Reste“
