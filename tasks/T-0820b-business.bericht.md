# Bericht T-0820b: Gestalten – Flyer & Visitenkarten, Verkaufsseiten, Newsletter gestalten (Etappe 0.9.138 Business & Geld)

**Auftrag:** `tasks/T-0820b-business.md` (requirements.yaml freigegeben 06.12.2026) · **Branch:** `claude/T-0820b-business` (Basis main fbd489d37 = 0.9.137) · eigene Kopie in `%TEMP%\trendo-auftrag-T-0820b` · parallel zu T-0820a und T-0820c, gemeinsame Listen nur am Ende ergänzt.

## Kurzfassung
Drei neue Studios im Bereich „Business & Geld“, alle in der gemeinsamen Programm-Hülle (Dokumente .tdoc, Autosave, Rückgängig, Bedienstufen, Exporte, KI-Fachaktion):

| Studio | Id / Programm | Kern | Seite |
|---|---|---|---|
| Flyer & Visitenkarten | `STUDIO-PRINT-01` / `flyer-programm` | `Business/Gestalten/Druck.cs` (DruckKit) | `MainWindow.Flyer.cs` |
| Verkaufsseiten | `STUDIO-SALESPAGE-01` / `verkaufsseite-programm` | `Business/Gestalten/Verkaufsseite.cs` | `MainWindow.Verkaufsseite.cs` |
| Newsletter gestalten | `STUDIO-NEWSLETTER-01` / `newsletter-programm` | `Business/Gestalten/Newsletter.cs` | `MainWindow.Newsletter.cs` |

Gemeinsam: `Business/Gestalten/Gemeinsam.cs` (sicheres HTML, erlaubte Links, Farben aus Logo-Bildpunkten oder Vektor-Logo, Dunkelmodus-Annäherung), `MainWindow.Gestalten.cs` (Logo-Farben aus Datei oder offenem Logo, Feld-Bausteine), Prompt-Adapter `PromptAction/GestaltenPromptAdapters.cs` (druck.svg, verkaufsseite.html, newsletter.html – nur Text, ohne Nebenwirkung).

## Was je Studio umgesetzt ist

### Flyer & Visitenkarten
- Formate Visitenkarte 85 × 55, DIN lang 99 × 210, A6, A5, A4, hoch/quer; Beschnitt 0–5 mm (Standard 3), Sicherheitsabstand, Schnittmarken an/aus; Vorder- und Rückseite (abschaltbar).
- Arbeitsfläche ist der gemeinsame Vektor-Editor (kein zweiter Editor) mit eigenem Namenspräfix `fly-vec` und neuen **Hilfslinien** (`VectorEditor.Guides`): rote Schnittkante, grün gestrichelter Sicherheitsabstand. Die Linien liegen nicht im Dokument und erscheinen in keiner Ausgabe (Test: SVG ohne die Linienfarben). Raster in mm, Einrasten.
- Vorlagen: leer, Beispiel Visitenkarte, Beispiel Flyer A5, DIN lang, A6 quer. „Text einsetzen“ (erster Schritt) setzt Überschrift, Text und Kontakt in den Sicherheitsbereich mit mindestens 1,5 mm Luft zur Linie.
- Logo als Vektor aus „Logos & Marken“ (offene Logos als Knöpfe) oder aus einer SVG-Datei; Bilder (PNG/JPEG/SVG) über den Editor.
- Druckprüfung: Text im Sicherheitsabstand (Fehler), Fläche bis zur Schnittkante ohne Beschnitt (Fehler, „Blitzer“), Bild unter 300 dpi (Hinweis, unter 150 Fehler), Schrift unter 6 pt, außerhalb, leere Seite; Klick auf den Befund wählt die Form.
- Ausgaben: **Druck-PDF** (PDFsharp: TrimBox = Endformat, BleedBox = + Beschnitt, MediaBox mit Rand für Schnittmarken, Schriften eingebettet), **PNG 300 dpi** im Endformat (Vorder- und Rückseite), **SVG** der Vorderseite.
- CMYK: Umschalter rechnet die Farben im PDF einfach nach CMYK um (k/K statt rg/RG) mit ehrlichem Hinweis „ohne Farbprofil – für verbindliche Farben das Profil der Druckerei nutzen“.
- KI-Fachaktion `druck.text` (Vorschau → „Ja, behalten“ = ein Rückgängig-Schritt); Format, Beschnitt, Abstand, Farbmodus, Schnittmarken und Rückseite sind für die KI gesperrt (`DruckKit.KiCheck`).

### Verkaufsseiten
- Abschnitte Kopf mit Angebot, Vorteile, Preise, Kundenstimmen, Häufige Fragen, Handlungsaufruf, freier Text; hinzufügen, verschieben (auch Rechtsklick), kopieren, löschen; Bild je Abschnitt mit Pflicht-Bildbeschreibung.
- Vorschau Desktop (1040 px) und Handy (390 px) nativ aus dem Blockmodell; „Im Browser ansehen“ öffnet das echte HTML.
- Farben (Haupt, Akzent, Hintergrund, Schrift) und Schriftart; **Farben aus dem Logo** (offenes Logo oder SVG/PNG/JPEG) als ein Schritt; Kontrast wird gemessen (mindestens 4,5:1).
- Pflichtangaben-Hinweis mit Feldern (Anbieter, Anschrift, E-Mail, Telefon, Datenschutz – § 5 DDG, keine Rechtsberatung); ohne sie keine Übergabe.
- Ausgabe eigenständiges HTML/CSS: eine Datei oder Ordner `index.html` + `style.css`; lang="de", ein h1, main, Impressum/Datenschutz im Fuß, kein Skript, Seitentitel und Kurzbeschreibung.
- **axe-Prüfung** über `AxeCheck` auf einer Kopie im Temp-Ordner (danach gelöscht); echter Lauf mit axe-core 4.14.0: 52 Regeln bestanden, 0 Befunde.
- **Veröffentlichen** nur über „Webseite bauen“ (`WebDesignImportHtml`); dort entscheidet das vorhandene Freigabe-Tor mit „Ja“. Speicher- oder Importfehler werden verständlich gemeldet (neu, mit Test).
- KI-Fachaktion `abschnitt.anlegen`; Pflichtangaben und Farben gesperrt, unsichere Links werden `#kontakt`.

### Newsletter gestalten
- Blöcke Kopf, Text, Bild (≤ 1 MB, Alternativtext Pflicht), Knopf, zwei Spalten, Trennlinie, Abstand; verschieben, kopieren, löschen.
- E-Mail-HTML: 600 px, Tabellen mit role="presentation", Inline-Stile, Media Query für Handy und Dunkelmodus, verborgene Vorschauzeile, kein Skript.
- Vorschau hell, dunkel (Annäherung, so beschriftet) und Handy (375 px); Textfassung automatisch oder selbst geschrieben.
- Pflicht-Fußzeile mit Absender, Impressum und „Newsletter abbestellen“ (nur https), nicht löschbar; Prüfung inklusive Hinweis ab 102 KB (Gmail kürzt).
- Exporte: `.html` (Bilder im Ordner daneben), `.eml` (multipart/alternative, Bilder per Content-ID, List-Unsubscribe, X-Unsent), `.txt`.
- Farbe aus dem Logo (Akzentfarbe, ein Schritt).
- **Versand** nur als Entwurf an „E-Mails & Termine“ (`MailComposeNewsletter` mit festem HTML); an genau **eine** Adresse (To+Cc+Bcc), Senden erst nach „Ja, jetzt senden“; keine Massenversendung.
- KI-Fachaktion `newsletter.text`; Absender, Abmeldelink, Impressum und Farben gesperrt; Knopf ohne https fällt weg.

## Anforderungstabellen
Vollständig mit Prüfung je Zeile in `docs/nachbau/flyer-visitenkarten/anforderungen.md`, `docs/nachbau/verkaufsseiten/anforderungen.md`, `docs/nachbau/newsletter/anforderungen.md`; Funktionskataloge (Quelle der FEATURE_MATRIX) in `docs/spec/kataloge/STUDIO-PRINT-01_KATALOG.md`, `STUDIO-SALESPAGE-01_KATALOG.md`, `STUDIO-NEWSLETTER-01_KATALOG.md`.

| ID | Flyer & Visitenkarten | Stand | Nachweis |
|---|---|---|---|
| DR-01 | Formate + Datenformat | erfüllt | Core `Formate_und_beschnitt` |
| DR-02 | Beschnitt/Abstand einstellbar, Formen rücken mit | erfüllt | Core, UI `Flyer_klick_bis_datei` |
| DR-03 | Hilfslinien, nie in der Ausgabe | erfüllt | UI (Guides + SVG ohne Linienfarben), Render-Bild |
| DR-04 | Vorder-/Rückseite | erfüllt | Core `Pdf_boxen`, UI |
| DR-05 | Text setzen mit Luft zur Linie | erfüllt | Core `Text_einsetzen` |
| DR-06 | Logo als Vektor | erfüllt | UI |
| DR-07 | Druckprüfung | erfüllt | Core `Preflight` |
| DR-08 | Sprung zum Befund | erfüllt | UI `Flyer_pruefung_und_cmyk` |
| DR-09 | Druck-PDF Trim/Bleed/Marken | erfüllt | Core + qpdf/pypdf/pdftotext |
| DR-10 | CMYK-Hinweis | teilweise (ohne ICC-Profil, so benannt) | Core, UI |
| DR-11 | PNG 300 dpi, SVG | erfüllt | UI |
| DR-12 | KI-Fachaktion | erfüllt | UI `Flyer_ki`, Echtlauf |

| ID | Verkaufsseiten | Stand | Nachweis |
|---|---|---|---|
| VS-01–03 | Abschnitte, Ordnen, Vorschau Desktop/Handy | erfüllt | UI `Verkaufsseite_klick_bis_datei`, Render-Bilder |
| VS-04–05 | Farben aus Logo, Kontrast | erfüllt | Core `Farben_aus_logo`, `Pruefung_und_sicherheit`, UI `Verkaufsseite_farben_axe` |
| VS-06 | Pflichtangaben | erfüllt | Core |
| VS-07–08 | SEO, eigenständiges HTML/CSS | erfüllt | Core `Html_und_ordner`, UI |
| VS-09 | axe | erfüllt | Core `Axe_echt` (echt), UI (ersetzt) |
| VS-10 | Sicherheit (Links, HTML, Bildbeschreibung) | erfüllt | Core, UI |
| VS-11 | Veröffentlichen über „Webseite bauen“ | erfüllt | UI (Übergabe + Fehlerfall) |
| VS-12 | KI-Fachaktion | erfüllt | UI `Verkaufsseite_ki`, Echtlauf |

| ID | Newsletter gestalten | Stand | Nachweis |
|---|---|---|---|
| NL-01, 04, 05 | E-Mail-HTML, Vorschauzeile, Textfassung | erfüllt | Core `Html_und_text` |
| NL-02–03 | Blöcke, Vorschau hell/dunkel/Handy | erfüllt | UI `Newsletter_klick_bis_datei`, Render-Bilder |
| NL-06–07 | Pflicht-Fuß, Prüfung (inkl. 102 KB) | erfüllt | Core `Pflicht` |
| NL-08–09 | .html/.txt, .eml | erfüllt | Core `Eml_und_dateien` + Python `email` |
| NL-10 | Farbe aus dem Logo | erfüllt | UI |
| NL-11 | Testmail, eine Adresse, „Ja“ | erfüllt | UI `Newsletter_an_mail` |
| NL-12 | KI-Fachaktion | erfüllt | UI `Newsletter_ki`, Echtlauf |

## Rot-Protokolle (vorher rot, jetzt grün)
- **Je Studio:** `T0820b_Rot` (Print_exists, Salespage_exists, Newsletter_exists) auf Basis fbd489d37: **3 von 3 rot** („… fehlt“) – `reports/T-0820b/logs/rot-basis-fbd489d37.txt`; jetzt 3/3 grün.
- **Mail-Weg:** `MailCurrentDraft` zeitweise zurückgebaut → `Newsletter_an_mail` **rot** (gesendet wurde nur der Text als einfaches HTML, `role="presentation"` fehlte) – `reports/T-0820b/logs/rot-mail-fester-entwurf.txt`; wiederhergestellt, grün.

## Tests (gezielt, kein Volltest)
- Core `T0820b*`: **11 gesamt, 11 bestanden** (inkl. `Axe_echt` mit axe-core 4.14.0).
- Core gezielt (RechteKern*, NoFixedUser, T0816*, T0777Stille, WebDesign*, Vector*, T0820b*, PromptAction*, `Tests` mit QA-015): **660 gesamt, 659 bestanden, 1 übersprungen, 0 Fehler** – `reports/T-0820b/logs/rohlog-core-gezielt.txt`.
- App `T0820bGestalten_Ui`: **11 gesamt, 10 bestanden, 1 übersprungen** (`Real_local_ki` läuft nur mit `TRENDO_T0820B_ECHT`); `T0820b_Rot` 3/3; `PromptBarTests` 6/6; `StudioFolds_Ui` 3/3.
- **Gezielter Lauf aus dem Diff** `tools/gezielt.sh fbd489d37 --ohne-bau` (Stand 8202c301d, Rohlog `reports/T-0820b/logs/rohlog-gezielt-fbd489d37.txt`):
  - Kern 275 Klassen: 2254 gesamt, 2236 bestanden, 16 übersprungen, **2 rot**; API 4 Klassen: 15/15.
  - App 150 Klassen in 3 Gruppen: 1060 gesamt, 1031 bestanden, 28 übersprungen, **1 rot**; Abgleich 394 von 441 Soll-Klassen mit Ergebnis, 0 Pflicht-Klassen fehlen.
  - Rot 1, **von T-0820b verursacht, behoben:** T-0808-Wächter – „Barrierefreiheit prüfen“ (`sp-axe`, `sp-axe-run`) löscht seinen eigenen Prüfordner im Temp. `SpAxeAsync` steht jetzt mit Grund in der Intern-Liste (Listenende).
  - Rot 2, **von T-0820b verursacht, behoben:** V10 „Einfach verliert keine Funktion“ – die Stufenwahl und die rechte Spalte der drei Studios liegen in „Einfach“ hinter „Mehr Werkzeuge“. Neuer Klicktest `T0820bGestalten_Ui.Einfach_ersatzwege` weist jeden Ersatzweg nach (alle 36 Felder erscheinen, die Stufe wechselt, SVG über „Datei ▸ Exportieren“ schreibt die Datei). Danach ist die Einfrier-Liste `Daten/einfach-vorher-ausgeblendet.txt` am Ende um 55 Zeilen mit Begründung ergänzt, wie bei T-0780, T-0787 und T-0788.
  - Rot 3, **nicht von T-0820b, schon auf der Basis rot:** T-0771 „kein Dispatcher.UIThread.Post“ findet `MainWindow.StartMenu.cs:246/327/333`. Die Datei ist in diesem Zweig unverändert, die Stellen stehen so in fbd489d37. Bewusst nicht angefasst, weil es eine fremde Baustelle ist.
  - Nachlauf nach den Korrekturen: Kern T0808Platten*, T0777Stille*, T0820b* **24/24**; App T0820bGestalten_Ui, UebersichtEinfach_Ui, T0820b_Rot **19 gesamt, 18 bestanden, 1 übersprungen, 0 Fehler**.
- Zähltests mitgezogen: PromptBar 96 Studios, StudioFolds 74 in der Übersicht (auch die Anzeige „74 Studios“), PromptAction 120 Adapter / 91 partial, QA-015 96 Module; Matrix `docs/improvement-42/studio-capability-matrix.md` mit `TRENDO_UPDATE_MATRIX=1` neu geschrieben.

## Fremdprüfung (SHA-256 in `reports/T-0820b/fremd/SHA256SUMS.txt`, Bericht `fremdpruefung.md`, Skript `reports/T-0820b/fremdpruefung.py`)
- **qpdf 12.4.2** `--check`: lesbar, Exit 3 = „operation succeeded with warnings“ – die Warnungen betreffen die Flate-Ströme von PDFsharp (wie schon in T-0779 belegt), keine Fehler. `--json`: 2 Seiten mit MediaBox/BleedBox/TrimBox.
- **pypdf**: TrimBox 85,0 × 55,0 mm, BleedBox 91,0 × 61,0 mm, MediaBox 101 × 71 mm (Rand für Schnittmarken) auf beiden Seiten.
- **pdftotext** liest „Erika Muster“, „Grafikdesign und Druck“, Anschrift, Telefon, E-Mail, Motto der Rückseite.
- **Python `email` (policy.default)**: multipart/alternative mit text/plain, multipart/related, text/html, image/png; Content-ID im HTML referenziert; List-Unsubscribe gesetzt.
- **axe-core 4.14.0 + jsdom 30.1.3** (per npm aus der offiziellen Quelle, feste Fassungen, `--ignore-scripts`, nach `%LOCALAPPDATA%\TrendoWerkzeuge\axe`): 2 Seiten, 52 Regeln bestanden, 0 Befunde.
- Zusätzlich `flyer-a5-druck.pdf` für die Sichtprüfung (qpdf: Erfolg mit denselben Warnungen).

## Echtlauf lokale KI (`reports/T-0820b/echtlauf/`)
- Ollama 127.0.0.1:11434, **qwen3:14b**, Bedienung über die Oberfläche (Auftragszeile „Los“ → Vorschau → „Ja, behalten“ → Rückgängig), Claude nicht beteiligt. **Zweiter Lauf: alle drei Studios bestanden** (`echtlauf-lokale-ki.md`).
- **Erster Lauf gescheitert** (`erstlauf-fehler.md`): Das Modell hängte nach `druck.text` drei `dokument.setzen`-Schritte mit erfundenen Pfaden an (Beispielpfade der gemeinsamen Anweisung); die Hülle lehnte richtig ab. Behebung: KI-Hinweise aller drei Studios sagen jetzt ausdrücklich „kein dokument.setzen davor oder danach“. Die gemeinsame Anweisung blieb unverändert.
- **Ehrlicher Inhaltsbefund:** Im bestandenen Lauf erfand das Modell trotz Hinweis eine „30-tägige Garantie“ (FAQ) und einen Knopf-Link `https://example.org` (Newsletter). Beides steht zuerst in der Vorschau und kommt nur mit „Ja, behalten“ ins Dokument – die Person muss es prüfen.

## Bilder (alle selbst angesehen)
- Studiobilder (FLUX.2 [klein] 4B lokal über ComfyUI, Prüfsummen der Modelle bestätigt, Modell nicht im Repo): `src/Trendo.App/Assets/studios/STUDIO-PRINT-01.jpg`, `STUDIO-SALESPAGE-01.jpg`, `STUDIO-NEWSLETTER-01.jpg`; Herkunft in `docs/design/STUDIOBILDER.json`. Kein lesbarer Text, keine Personen.
- Render (`tools/Trendo.Render`, 1600 × 1000) unter `reports/T-0820b/bilder/`: `flyer-einfach-leer.png`, `flyer-profi-visitenkarte.png`, `flyer-profi-visitenkarte-rueckseite.png`, `flyer-profi-a5.png`, `verkaufsseite-einfach-leer.png`, `verkaufsseite-profi-beispiel.png`, `verkaufsseite-vorschau-desktop.png`, `verkaufsseite-vorschau-handy.png`, `newsletter-einfach-leer.png`, `newsletter-profi-beispiel.png`, `newsletter-vorschau-hell.png`, `newsletter-vorschau-dunkel.png`, `newsletter-vorschau-handy.png`, `newsletter-textfassung.png`.
- **Befund aus der Sichtprüfung, behoben:** Im A5-Beispiel klebte der Text auf der Sicherheitslinie, die zweite Fußzeile ragte im Editor darüber (Bildschirm-Schrift setzt Zeilen höher als das PDF; im PDF lag sie 0,6 pt innerhalb). „Text einsetzen“ hält jetzt mindestens 1,5 mm Innenabstand (Core-Test ergänzt).

## Doku und Katalog
- `docs/programme/flyer-programm/`, `verkaufsseite-programm/`, `newsletter-programm/` je 11 Dateien (README, ARCHITECTURE, REA_REFERENCE_ANALYSIS, FEATURE_MATRIX, IMPLEMENTATION_STATUS, USER_WORKFLOWS, TEST_PLAN, TEST_RESULTS, PERFORMANCE_REPORT, LICENSE_REPORT, INTEGRATION_REPORT), erzeugt mit `TRENDO_KATALOG` und den TRX der T-0820b-Tests.
- `docs/programme/katalog.json` und `KATALOG.md`: **nur die drei neuen Programme eingefügt** (136 Programme in 93 Studios). Grund: Ein Katalog-Lauf ohne den TRX eines Volltests setzt bei allen anderen 133 Programmen den Teststand auf „NOT_RUN“ zurück (1465 Dateien) – das wäre eine Verschlechterung. Der nächste Volltest mit `TRENDO_KATALOG_TRX` erneuert den ganzen Katalog.
- Erkennung der Arbeitsfläche im Katalog ergänzt (Listenende in `MainWindow.ProgramCatalog.cs`): `VectorEditor` → „Vektor-Zeichenfläche“ (betrifft beim nächsten vollen Lauf auch „Logos & Marken“ und Animationen, die bisher „keine eigene Arbeitsfläche erkannt“ hatten), Abschnitts-Baukasten und E-Mail-Block-Editor.
- Vorbild-Analysen: `docs/claude/vorbilder/druck-affinity-canva.md`, `verkaufsseite-webflow-unbounce.md`, `newsletter-beefree-mjml.md` (Quellen abgerufen 06.12.2026, Clean-Room).

## Commits
4dbf89932 (Kern + Rot-Test) · cda2ecafa (Studios und Listen) · f7b04504f (Anforderungen, Matrix, Zähltests) · 39164742d (Fremdprüfung, Mail-Rot) · effc48533 (Studiobilder) · 96455a3f8 (Innenabstand, KI-Hinweise, Echtlauf, Render-Bilder, Kataloge, Vorbilder, Anforderungen) · 8202c301d (Programmdoku und Katalog, Arbeitsflächen-Erkennung, Fehlermeldung bei Übergabe) · letzter Commit: Befunde des gezielten Laufs (T-0808-Wächter, V10-Ersatzwege), Rohlogs, dieser Bericht

## Ehrliche Reste
1. **CMYK ohne Farbprofil:** einfache Umrechnung, kein ICC/Softproof, kein PDF/X-4 mit Output-Intent, kein Gesamtfarbauftrag – im Programm so beschriftet.
2. **qpdf-Warnungen** zu den Flate-Strömen von PDFsharp (Exit 3, keine Fehler) – gleiches Verhalten wie bei allen PDFsharp-PDFs in Trendo.
3. **PNG ohne dpi-Angabe in den Metadaten** (Pixelmaße stimmen für 300 dpi).
4. **Newsletter über „E-Mails & Termine“ ohne Bilder:** Bilder werden weggelassen und gemeldet; mit Bildern den `.eml`-Export nehmen. Ein aus den Entwürfen wieder geöffneter Newsletter verliert das feste HTML (wird dann als Text-HTML gesendet).
5. **Dunkelmodus-Vorschau** ist eine Annäherung (jedes Postfach macht es anders) – so beschriftet.
6. **Lokale KI erfindet Angaben** trotz Hinweis (Garantie, Beispiel-Link); Schutz ist nur die Vorschau vor „Ja“.
7. Nicht gebaut: Druckerei-Profile, Falzflyer; Kontaktformular, A/B-Varianten, Tablet-Ansicht; Personalisierung, Social-Block, Ausblenden je Gerät.
8. Der Katalog der übrigen Programme wurde bewusst nicht neu erzeugt (siehe oben).

## Vorschlag für die Neuerungen (zur Ja/Nein-Entscheidung)
1. **Druckerei-Profile** – Beschnitt, Sicherheitsabstand und Farbprofil (FOGRA39 oder FOGRA51) je Druckerei als Auswahl statt fester 3 mm.
2. **Echtes CMYK mit ICC-Profil und PDF/X-4** – Output-Intent, Softproof, Gesamtfarbauftrag prüfen (braucht eine frei lizenzierte Farbbibliothek, Lizenz vorher prüfen).
3. **Falzflyer** – Wickel- und Zickzackfalz mit Seitenbreiten und Falzmarken.
4. **Kontaktformular für Verkaufsseiten** mit Einwilligungstext; Daten gehen an den Seitenbetreiber, nie an Trendo.
5. **Bilder im Newsletter-Entwurf** für „E-Mails & Termine“ (Inline-Anhänge) und festes HTML auch nach Wiederöffnen aus den Entwürfen.
6. **Platzhalter für Anrede/Vorname** im Newsletter mit Ersatztext.
7. **Faktenwächter für KI-Texte** wie in „Briefe schreiben“: Zahlen, Fristen, Garantien und Links, die nicht im Auftrag stehen, in der Vorschau markieren.

**Ehrlich:** 1, 3, 4 und 6 sind überschaubar. 2 ist der größte Brocken und hängt an einer passenden, frei lizenzierten Farbbibliothek. 7 senkt das Risiko erfundener Angaben, verhindert es aber nicht ganz. Ohne 5 bleibt der Newsletter-Versand aus Trendo eine reine Probe ohne Bilder.

## Abnahmekriterien
1. **Funktion echt, keine Attrappen** – erfüllt: jede Ausgabe wird geschrieben und gelesen (PDF-Parser, MIME-Parser, axe), jeder Knopf ist durch DeadButton/Klicktests abgedeckt.
2. **Tests mit Rot-Protokoll** – erfüllt: je Studio rot auf Basis, dazu der Mail-Rückbau.
3. **Fremdformat geprüft** – erfüllt: qpdf, pypdf, pdftotext, Python `email`, axe-core.
4. **Design (Dunkel-Gold, eine goldene Hauptaktion, erster Schritt im Leerzustand)** – erfüllt laut Render-Bildern und DeadButton/Density; Befund A5-Text behoben.
5. **Sicherheit (nichts senden/veröffentlichen ohne „Ja“, Daten bleiben lokal)** – erfüllt: Übergabe an das Freigabe-Tor, Newsletter nur an eine Adresse nach „Ja“, axe lokal, KI-Sperren.
6. **Doku vollständig** – erfüllt: 11 Doku-Dateien je Programm, Anforderungen, Kataloge, Vorbild-Analysen; Katalog bewusst nur um die drei Programme ergänzt.

## Rust-Prüfung
Rust eingesetzt: **NEIN**. Trendo OS ist C#/.NET mit Avalonia; Druck-PDF (PDFsharp), Vektor-Editor, Mail- und Webseiten-Wege sind vorhanden und wurden wiederverwendet. Gemessene Engpässe gab es nicht (Seitenaufbau warm im zweistelligen ms-Bereich laut Katalog, PDF/HTML-Erzeugung im ms-Bereich in den Tests). Eine zweite Sprache brächte nur Aufwand und Schnittstellen ohne messbaren Vorteil.
