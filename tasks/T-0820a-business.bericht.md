# Bericht T-0820a: Geld – Mahnungen, Belege & Spesen, Preise kalkulieren

**Auftrag:** `tasks/T-0820a-business.md` · **Branch:** `claude/T-0820a-business` (Basis main fbd489d37) · eigene Kopie in `%TEMP%\trendo-auftrag-T-0820a` (nach der Abgabe gelöscht).
**Commits:** 6d74388dd (Kern, Seiten, KI-Fachaktionen, Tests) · der zweite Commit „Sicherheitsfunde, Katalog, Studiobilder, Bericht“ auf demselben Zweig (Hash in `git log`; Layout nach Sichtprüfung, XLSX-Beschriftung, PDF ohne Poppler, Fremdformat-Tests, Studiobilder, Vorbild-Analysen, Funktionskataloge, Doku, Katalog, Belege, Bericht).

Drei neue Programme der gemeinsamen Hülle (Menüband, Dokument `.tdoc` mit Autosave, Rückgängig/Wiederholen, Stufen Einfach/Erweitert/Profi, Inspektor, Statusleiste) im Bereich „Business & Geld“:

| Studio | Programm (Seite) | Fachkern | Seite |
|---|---|---|---|
| Mahnungen (`STUDIO-DUNNING-01`) | `mahnungen-programm` | `src/Trendo.Core/Business/Mahnung/Mahnwesen.cs` | `src/Trendo.App/MainWindow.Mahnungen.cs` |
| Belege & Spesen (`STUDIO-EXPENSE-01`) | `spesen-programm` | `src/Trendo.Core/Business/Spesen/Spesen.cs` | `src/Trendo.App/MainWindow.Spesen.cs` |
| Preise kalkulieren (`STUDIO-PRICING-01`) | `preise-programm` | `src/Trendo.Core/Business/Preise/Kalkulation.cs` | `src/Trendo.App/MainWindow.Preise.cs` |

Gemeinsam: `MainWindow.GeldStudios.cs` (Karten, Felder, Knöpfe im Dunkel-Gold-Stil), KI-Adapter `src/Trendo.Core/PromptAction/GeldStudioAdapters.cs`. Gemeinsame Listen nur am Listenende ergänzt: `StudioCatalog`, `StudioIcons`, `StudioProfiles`, `StudioTeams`, `StudioKnowledge`, `CapabilityCatalog`, `IntelligencePromptModel`, `PromptChips`, `W6`, `requirements.yaml`, `studio-capability-matrix.md`, `tools/studio_bilder.py`, `tests/Trendo.App.Tests/Daten/einfach-vorher-ausgeblendet.txt`, `docs/design/STUDIOBILDER.json`, `.gitattributes`. Zahl der Studios in Tests 71 → 74 (`StudioFolds_Ui`, `PromptBarTests`, `PromptActionTests`, `Tests`).

## Anforderungen je Studio

### Mahnungen
| Anforderung | Stand | Nachweis |
|---|---|---|
| baut auf „Geld“ auf (überfällige Rechnungen, nicht doppelt) | erfüllt | `T0820a_Geld.Aus_geld_und_ausgaben`, `T0820aGeld_Ui.Mahnung_klick_bis_datei` |
| Stufen Zahlungserinnerung, 1. und 2. Mahnung, Fristen | erfüllt | `Verbraucher_stufen_und_zahlung` |
| Mahngebühr; B2B 40-€-Pauschale mit Anrechnung (§ 288 Abs. 5 BGB) | erfüllt | `Pauschale_anrechnung`, `Zinsen_b2b_halbjahre` |
| Verzugszinsen § 288 BGB (5 bzw. 9 Prozentpunkte, je Basiszins-Halbjahr) | erfüllt | `Zinsen_b2b_halbjahre` (1,27 % → 1,52 %) |
| Basiszins als Einstellung mit Stand und Quelle | erfüllt | Inspektor „Basiszins (§ 247 BGB)“, `Basiszins_und_ki_text` |
| Mahn-PDF, Mahnliste | erfüllt | qpdf `reports/T-0820a/fremd/qpdf-pdf/`, Calc `fremd/libreoffice-listen-csv/` |
| Zahlungseingang beendet den Lauf (auch Teilzahlung, auch Zahlung in „Geld“) | erfüllt | `Verbraucher_stufen_und_zahlung`, `Mahnung_klick_bis_datei`, `Mahnung_hand_csv_und_fehler` |
| Versand nur als Entwurf über „E-Mails & Termine“ nach Ja | erfüllt | `Mahnung_klick_bis_datei` (ohne Ja kein Entwurf; nach Ja Schreibfenster im Postfach, nichts gesendet) |
| Mahnsperre, Posten von Hand, CSV-Liste, verständliche Fehler | erfüllt | `Mahnung_hand_csv_und_fehler` |
| KI-Fachaktion `mahntext.formulieren` | erfüllt | `Mahnung_ki`, Echtlauf (s. u.) |

### Belege & Spesen
| Anforderung | Stand | Nachweis |
|---|---|---|
| Belege aus Foto, PDF oder Scan | erfüllt | `Spesen_klick_bis_datei` (PDF), `Spesen_foto_ocr` (Foto) |
| OCR lokal, sonst ehrlich von Hand | erfüllt | Tesseract aus dem Trendo-Werkzeugordner; PDF-Text über das eingebaute PDFium, Scan-PDF als Seitenbild (300 dpi) → Tesseract; ohne Werkzeug Hinweis „von Hand eintragen“ (`Spesen_foto_ocr`) |
| Kategorien und Steuersatz, Netto/Vorsteuer | erfüllt | `Belegtext_und_pruefung` |
| Kilometer- und Verpflegungspauschale DE mit Stand und Quelle | erfüllt | `Verpflegung_und_km`; Werte im Inspektor: § 9 Abs. 4a EStG, § 9 Abs. 1 Satz 3 Nr. 4a EStG mit § 5 BRKG, Stand 06.12.2026 |
| Abrechnung als PDF | erfüllt | qpdf `fremd/qpdf-pdf/spesen.pdf` |
| Export CSV und DATEV über das Vorhandene (`GeldAuswertung`) | erfüllt | Calc (CSV), strenger EXTF-Parser `fremd/datev-zerlegt/` |
| KI-Fachaktion `beleg.zuordnen` | erfüllt | `Spesen_ki`, Echtlauf |
| Auslandspauschalen | fehlt (bewusst, Hinweis im Programm) | – |

### Preise kalkulieren
| Anforderung | Stand | Nachweis |
|---|---|---|
| Zuschlagskalkulation (Material, Lohn, Gemeinkosten, Wagnis/Gewinn, Rabatt/Skonto, USt) | erfüllt | `Vorwaerts_von_hand` (von Hand nachgerechnet) |
| Rückwärtsrechnung vom Marktpreis | erfüllt | `Rueckwaerts_staffel_breakeven` |
| Staffelpreise | erfüllt | ebenda, `Preise_klick_bis_datei` |
| Deckungsbeitrag | erfüllt | ebenda (Ampel gegen Mindestmarge) |
| Break-even mit Diagramm | erfüllt | ebenda, Diagramm `pr-diagramm` im UI-Test und auf `preise-profi-beispiel.png` |
| Vergleich mehrerer Varianten | erfüllt | `Preise_klick_bis_datei` (Blatt „Vergleich“) |
| Export XLSX/CSV/PDF | erfüllt | XLSX mit echten Formeln: LibreOffice Calc rechnet je Variante nach (`fremd/libreoffice-kalkulation-xlsx/`), PDF qpdf |
| KI-Fachaktion `variante.anlegen` | erfüllt | `Preise_ki`, Echtlauf |

Funktionskataloge mit je einer Prüfung: `docs/spec/kataloge/STUDIO-DUNNING-01_KATALOG.md` (14), `STUDIO-EXPENSE-01_KATALOG.md` (15, davon 1 fehlt), `STUDIO-PRICING-01_KATALOG.md` (14, davon 1 fehlt) – daraus erzeugt `docs/programme/<id>/FEATURE_MATRIX.md`. Vorbild-Analysen (Clean-Room, frisch recherchiert 06.12.2026, Quellen darin): `docs/claude/vorbilder/mahnungen-easybill-lexware.md`, `spesen-pleo-candis.md`, `preise-streit-lexware.md`.

## Abnahme (Abschnitt H)
| Nr | Kriterium | Mahnungen | Spesen | Preise |
|---|---|---|---|---|
| 1 | Fachkern mit Speichern und Laden | erfüllt | erfüllt | erfüllt |
| 2 | Fremdformat geprüft | erfüllt: PDF qpdf, CSV in LibreOffice Calc | erfüllt: PDF qpdf, CSV Calc, DATEV strenger Parser | erfüllt: XLSX in Calc nachgerechnet, PDF qpdf, CSV |
| 3 | KI-Aktion mit echtem Lauf | erfüllt (qwen3:14b, 18 s) | erfüllt (11 s) | erfüllt (25 s) |
| 4 | DeadButton grün | erfüllt | erfüllt | erfüllt |
| 5 | Bilder selbst angesehen | erfüllt | erfüllt | erfüllt |
| 6 | Test vorher rot | erfüllt | erfüllt | erfüllt |

**Fremdformate** (`T0820a_Fremd`, LibreOffice nur aus der Kopie, Original unverändert; Rohlogs unter `reports/T-0820a/fremd/`):
- `Kalkulation_xlsx_in_LibreOffice`: Calc öffnet die XLSX, rechnet Selbstkosten, Listenpreis und Gewinnschwelle je Variante selbst – gleich Trendo; keine `#NAME?`/`Err:`.
- `Listen_csv_in_LibreOffice`: Mahnliste und Belegliste in Calc, Umlaute und Beträge richtig.
- `Pdf_qpdf`: Mahnung, Spesenabrechnung, Kalkulation – `qpdf --check` ohne Fehler (Exit 3 nur mit der bekannten PDFsharp-Flate-Warnung, gleiche Regel wie `BueroEchtlaufUiTests`).
- `Datev_streng`: EXTF-Kopf (700/21/Buchungsstapel), Spaltenzahl je Zeile, S/H, Summe, ohne BOM, Umlaute in Windows-1252.

**Echtlauf lokale KI** (`reports/T-0820a/ki/echtlauf-lokale-ki.md`, Ollama 127.0.0.1, qwen3:14b, Bedienung über die Oberfläche): alle drei bestanden – Vorschau ändert nichts, „Ja, behalten“ übernimmt, Prüfung, ein Rückgängig-Schritt stellt das Dokument her. Beträge, Zinsen und Preise rechnet immer der Kern; die Prüfung (`MnKiCheck`, `SpKiCheck`, `PrKiCheck`) lehnt Drohungen, erfundene Beträge, fremde Kategorien und Unsinn ab (`Ki_check_lehnt_fremdes_ab`). Claude nicht beteiligt.

**Rot-Protokolle** (`reports/T-0820a/rot/`, jeweils Rückbau → rot → wiederhergestellt → grün):
- `rot-mahnungen.txt`: „Ja, Entwurf öffnen“ sprang nicht ins Postfach (ProgramRun zeigt danach wieder die Mahnungen) – `Mahnung_klick_bis_datei` rot.
- `rot-spesen.txt`: Beleg-PDF nur mit Poppler – `Spesen_klick_bis_datei` rot; jetzt eingebautes PDFium mit Texterkennungs-Rückfall.
- `rot-preise.txt`: Beschriftungen „= Materialkosten“ als Formel geschrieben, Calc zeigte `#NAME?` – `T0820a_Fremd.Kalkulation_xlsx_in_LibreOffice` rot; jetzt Text mit Apostroph.
- `rot-sicherheit.txt`: die drei Funde der Sicherheitsprüfung (siehe unten) – Kern `T0820a_Sicherheit` 5 von 5 rot, `T0820aGeld_Ui.Spesen_fremder_pfad_abgelehnt` rot; XLSX allein (Rückbau B) rot.
- `rot-uebersicht.txt`: im gezielten App-Lauf `UebersichtEinfach_Ui` (V10) 2 rot – neue Bedienelemente ohne Eintrag in `tests/Trendo.App.Tests/Daten/einfach-vorher-ausgeblendet.txt` (Einträge am Listenende ergänzt, wie Nachhilfe/Stammbaum: Stufenumschalter, Inspektor-Einstellungen, Zusatzexporte über „Mehr Werkzeuge“ bzw. „Datei ▸ Exportieren“) und Studio-Übersicht 406 statt höchstens 400 Wörter (Kartentexte der drei Studios auf die Kürze der übrigen gekürzt). Danach grün.
- Zusätzlich während der Arbeit rot und behoben (ohne eigenes Protokoll): `RechteKernFix12.Schreibziele_geprueft` (Belegkopie ohne `UserFile`) und `StudioFolds_Ui.Overview_and_search` (71 → 74 Studios).

## Sicherheitsprüfung der Hauptsitzung (behoben vor der Abgabe)
Rot-Protokoll: `reports/T-0820a/rot/rot-sicherheit.txt`. Rückbau A (Stand vor der Prüfung): Kern 5 von 5 rot, UI-Test rot. Rückbau B (nur XLSX wie in 6d74388): Kalkulationstest rot mit `<f>` aus dem Variantennamen. Danach alles grün.

| Nr | Fund | Behebung | Test (vorher rot) |
|---|---|---|---|
| 1 | XLSX: Freitext wie der Variantenname wurde zur Formel | `T()` schreibt jetzt immer Text über `ExportZelle.Blatt`. Formeln schreibt nur Trendo selbst (`F()`). In der XLSX steht die Zelle als Textzelle ohne sichtbares Apostroph. | `T0820a_Sicherheit.Kalkulation_csv_und_xlsx` (kein `<f>` aus dem Namen, eigene Formeln bleiben) |
| 2 | CSV: Zellen mit = + - @ Tab CR LF am Anfang | gemeinsamer Helfer `src/Trendo.Core/Business/ExportZelle.cs` (`Text`, `Csv`, `Blatt`), auch für Vollbreiten-Zeichen und führende Leerzeichen; reine Zahlen und Beträge („-12,00 €“) bleiben. Eingesetzt in `Mahnwesen.ListeCsv` (Rechnung, Kunde, Stufe, Text), `Spesen.Csv` (Händler, Kategorie, Zahlart, Notiz, Reise) und `Kalkulation.Csv` (Variantenname, auch von der KI, Posten, Vergleich). `BizJson.Csv` bleibt für andere Programme unverändert. Der Text im Dokument bleibt unverändert. | `Helfer`, `Mahnliste_csv`, `Belegliste_csv`, `Kalkulation_csv_und_xlsx` |
| 3 | Belegpfad aus dem Dokument (UNC, Gerät, Ausbruch) | Neue Belege speichern nur den Dateinamen. Geöffnet wird ausschließlich über `Spesen.BelegPfad(datei, WorkFolder("Spesen/Belege"))`. Ohne Dateizugriff abgelehnt werden: `\\server\…`, `\\?\…`, `\\.\…` (auch mit `/`), Doppelpunkt außer `C:\`, also auch Datenströme und `C:datei`, Gerätenamen (CON, NUL, COM1 …), alles außerhalb des Ordners nach `Path.GetFullPath` (auch über `..`) und ein Belege-Ordner im Netz. `Spesen.Pruefen(b, ordner)` meldet „liegt nicht im Ordner … aus Sicherheitsgründen nicht geöffnet“. Seite (`SpBelegDatei`), Bildvorschau, „Belegdatei öffnen“ und Prüfung gehen alle über diesen Weg. | `T0820a_Sicherheit.Belegpfad` (21 abgelehnte Formen; Umlaute und Pfad über 260 Zeichen gehen), `T0820aGeld_Ui.Spesen_fremder_pfad_abgelehnt` (echtes Bild außerhalb wird nicht geladen, Hinweis sichtbar) |

Nebenbei gefunden: Der Testhelfer `TryFind` sucht nach dem Namensanfang, deshalb fand die Prüfung auf `sp-bild` auch `sp-bild-leer`. `Spesen_foto_ocr` prüft jetzt den Namen genau (`BelegBild`).
DATEV: Die Buchungstexte beginnen immer mit „Beleg …“, „Verpflegungspauschale …“ oder „Kilometerpauschale …“. Eine Formel ist dort deshalb schon durch den Aufbau ausgeschlossen.

## Bilder
Gerendert mit `tools/Trendo.Render` (1600 × 1000, eigener Render-Ordner), jedes angesehen; unter `reports/T-0820a/bilder/`:
`mahnungen-einfach-leer.png`, `mahnungen-profi-beispiel.png`, `spesen-einfach-leer.png`, `spesen-profi-belege.png`, `spesen-profi-reisen.png`, `spesen-profi-abrechnung.png`, `preise-einfach-leer.png`, `preise-profi-beispiel.png`.
Befunde der Sichtprüfung und behoben: Inspektor links abgeschnitten (feste Breiten 320/300/280 entfernt), Betrag klebte in der Liste am Namen (Abstand), Felder „Offener Betrag“/„Fällig am“ schnitten den Platzhalter ab (volle Breite), Beschriftungen im Kalkulationsschema abgeschnitten (Spalten 44/96), Break-even-Diagramm stand über die Karte hinaus (Viewbox, verkleinert sich). Danach: nichts überlappt, nichts abgeschnitten, kein Name, je Ansicht genau eine goldene Hauptaktion, erster Schritt im Leerzustand sichtbar. Für die drei Spesen-Ansichten gibt es die Render-Variable `TRENDO_SP_MODE` (0 Belege, 1 Reisen, 2 Abrechnung).

**Studiobilder:** `src/Trendo.App/Assets/studios/STUDIO-DUNNING-01.jpg`, `STUDIO-EXPENSE-01.jpg`, `STUDIO-PRICING-01.jpg` – `tools/studio_bilder.py` mit FLUX.2 [klein] 4B (Apache-2.0) über eine eigene ComfyUI auf 127.0.0.1:8189 mit eigener Datenbank (danach per PID beendet); Prüfsummen-Abgleich aller drei Modelldateien „sha256 ok“; Herkunft in `docs/design/STUDIOBILDER.json`. Angesehen: Mahnbriefe mit rotem Reiter, Kassenbons mit Hotelkarte, Rechner mit Zollstock und Diagrammskizze – fotorealistisch, kein lesbarer Text, keine Personen. `StudioBilder` 5/5 grün.

## Tests
- Build Release: 0 Fehler.
- Kern gezielt (RechteKern*, NoFixedUser, T0777Stille, T0816LeisteKern, T0820a_Geld, T0820a_Fremd, T0820a_Sicherheit, PromptAction, StudioKnowledge, CapabilityCatalog, StudioTeam, StudioProfile): **399/399 bestanden** – `reports/T-0820a/core-gezielt.txt`.
- Oberfläche gezielt (34 Klassen: DeadButtonTests, Density_Ui, ProgramHeadDesign_Ui, PromptBarTests, RechteKernUi und Fix1–14Ui, StartMenu_StudioFenster, StudioBilder, StudioFolds_Ui, T0801AltRest_Ui, alle T0816*-Ui, T0820aGeld_Ui, UebersichtEinfach_Ui, UebersichtVorschlaege_Ui): **290 gesamt, 0 fehlgeschlagen, 1 übersprungen** (Echtlauf lokale KI, per `Assert.Skip` mit Grund; separat echt gelaufen, siehe `ki/echtlauf-lokale-ki.md`) – `reports/T-0820a/app-gezielt.txt`.
- Sicherheit: `T0820a_Sicherheit` 5/5 (Helfer, Mahnliste_csv, Belegliste_csv, Kalkulation_csv_und_xlsx, Belegpfad) und `T0820aGeld_Ui.Spesen_fremder_pfad_abgelehnt`, alle vorher rot (`rot/rot-sicherheit.txt`).
- Katalog nach dem Erneuern: VorbildAnalysen, MP131, Katalog, NoFixedUser 20/20.
- `StudioBilder` 5/5. Kein Volltest (laut Auftrag).

## Belege (SHA-256, erste 16 Zeichen)
- `app-gezielt.txt` 3e0b755669777ffd
- `bilder/mahnungen-einfach-leer.png` c5ae532e22c52fa7
- `bilder/mahnungen-profi-beispiel.png` 60b03ac47d3a2f46
- `bilder/preise-einfach-leer.png` 25eab18a20b794c7
- `bilder/preise-profi-beispiel.png` 6e0120491139c2a2
- `bilder/spesen-einfach-leer.png` d55312a06da2d830
- `bilder/spesen-profi-abrechnung.png` ff62cdb89feffd2d
- `bilder/spesen-profi-belege.png` 89c026181bb9b947
- `bilder/spesen-profi-reisen.png` c01f4057fac99c28
- `core-gezielt.txt` a3269250df4132cc
- `fremd/datev-zerlegt/EXTF_Buchungsstapel_2026.csv` 866802c3b34d1856
- `fremd/datev-zerlegt/datev-zerlegt.log` 15b671eed2a813ab
- `fremd/libreoffice-kalkulation-xlsx/libreoffice-Kalkulation Holztisch-Holztisch Eiche.csv` dfad6e6e05119fc3
- `fremd/libreoffice-kalkulation-xlsx/libreoffice-Kalkulation Holztisch-Holztisch Standard.csv` 8d7e8fa04bf92644
- `fremd/libreoffice-kalkulation-xlsx/libreoffice-Kalkulation Holztisch-Vergleich.csv` e61532f9622bed5b
- `fremd/libreoffice-kalkulation-xlsx/libreoffice-kalkulation-xlsx.log` dff4aa6149f41cb7
- `fremd/libreoffice-kalkulation-xlsx/trendo-kalkulation.xlsx` 3b710d0188d3161b
- `fremd/libreoffice-listen-csv/libreoffice-listen-csv.log` 7fd61dd21cec453c
- `fremd/libreoffice-listen-csv/trendo-belegliste.csv` e47c37d0e25ebd40
- `fremd/libreoffice-listen-csv/trendo-mahnliste.csv` 08d3b2fdf13b922a
- `fremd/qpdf-pdf/kalkulation.pdf` e26c38b25fa78363
- `fremd/qpdf-pdf/mahnung.pdf` bb3ef2123caa263e
- `fremd/qpdf-pdf/qpdf-pdf.log` e037a9a3392fcd32
- `fremd/qpdf-pdf/spesen.pdf` 46a1c2927859edbe
- `ki/echtlauf-lokale-ki.md` a0e0034e572fc2d3
- `rot/rot-mahnungen.txt` 321e8d72a6230258
- `rot/rot-preise.txt` e2c828eefee2429a
- `rot/rot-sicherheit.txt` 030a6b3d4916d385
- `rot/rot-spesen.txt` b6f9f02aad09c0ff
- `rot/rot-uebersicht.txt` 7c5eb63111a6d79d

## Ehrliche Reste
- Texterkennung braucht Tesseract im Trendo-Werkzeugordner; ohne Tesseract werden Fotos und Scans ehrlich von Hand eingetragen (PDFs mit Text gehen immer). Die Erkennung liest Datum, Summe und Satz zuverlässig bei klaren Kassenbons; bei schlechten Fotos bleibt „bitte prüfen“.
- Auslandspauschalen (BMF-Schreiben je Land) und Übernachtungspauschale sind nicht eingetragen; das Programm sagt das im Inspektor.
- Mahnungen versenden nichts selbst (bewusst): nur E-Mail-Entwurf nach Ja; kein Brief-/Faxversand, kein gerichtliches Mahnverfahren, keine Kundenvorlagen-Verwaltung.
- Basiszins: Tabelle bis 01.07.2026 eingetragen (Quelle Bundesbank, geprüft 06.12.2026); neue Halbjahressätze muss die Person nachtragen – Trendo holt sie nicht aus dem Internet.
- Preise: kein Leistungsverzeichnis (Angebot → Titel → Position) und keine Nachkalkulation Soll/Ist.
- DATEV: geprüft mit einem strengen eigenen Parser nach der öffentlichen Formatbeschreibung, nicht mit DATEV-Software (nicht vorhanden).
- Keine Steuer- oder Rechtsberatung; die Programme sagen das.
- Belegpfad: Verknüpfungen (Symlinks/Junctions), die jemand selbst in den Belege-Ordner legt, prüft Trendo nicht gesondert. Ältere Dokumente mit Pfaden außerhalb des Ordners öffnen ihre Datei nicht mehr; die Prüfung bittet, den Beleg neu hinzuzufügen.
- CSV-Entschärfung: Trendos eigene Beschriftungen in der Kalkulations-CSV („+ Materialgemeinkosten“, „= Selbstkosten“) zeigen in Calc jetzt ein Apostroph davor. In der XLSX steht kein Apostroph.
- Kein Volltest (Vorgabe); `docs/programme/katalog.json`/`KATALOG.md` nur für die eigenen drei Einträge erneuert, die übrigen neu erzeugten Programmdokumente zurückgesetzt.

## Vorschlag für die Neuerungen
1. **Mahnungen:** Kundenvorlagen (Ton und Fristen je Kunde), Mahnlauf-Protokoll als Bericht, Hinweis bei neuem Basiszins-Halbjahr.
2. **Belege & Spesen:** Auslandspauschalen als Tabelle mit Stand, Übernachtungspauschale, Belege aus einem überwachten Scanner-Ordner übernehmen.
3. **Preise kalkulieren:** Stundensatz-Rechner aus Jahreskosten, Variante als Angebot an „Geld“ übergeben, Nachkalkulation mit Ist-Werten.
4. **Übergreifend:** Spesen-Erstattung und bezahlte Mahnungen als Buchung in „Geld“ übernehmen (nach Ja).

### Ehrlich
- Alle Vorschläge sind ungebaut und ungetestet.
- Auslandspauschalen ändern sich jährlich. Ohne Pflege der Tabelle wären sie schnell falsch, deshalb nur mit Stand-Anzeige und Hinweis.
- Ein überwachter Ordner läuft im Hintergrund und braucht eine Freigabe für den Ordnerzugriff.
- Die Übergabe an „Geld“ berührt ein fremdes Programm und bräuchte dort eigene Tests.

## Rust
**Rust eingesetzt: NEIN.** Trendo ist C#/.NET (Avalonia). Die Rechnungen (Zinsen, Pauschalen, Zuschläge) sind klein und laufen in Millisekunden; das Öffnen der Seiten liegt bei 12–13 ms (Katalog, warm). Einen messbaren Engpass gibt es nicht, und eine zweite Sprache brächte nur Aufwand und Schnittstellen.
