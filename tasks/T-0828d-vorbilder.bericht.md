# T-0828d (V4): Vorbild-Analysen und Funktionskataloge nachgezogen, mehr Tests für „Texte zusammenfassen“

**Auftrag:** Vom Nutzer freigegeben am 12.12.2026. Ziel: Programme ohne Vorbild-Analyse (`docs/claude/vorbilder/*.md`, Zeile „- Programme: „…““) oder ohne Funktionskatalog (`docs/spec/kataloge/<Studio>_KATALOG.md`) bekommen beides. Grundlage ist das Format, das `ProgramCatalog.Vorbild` und `ProgramCatalog.Functions` lesen. „Texte zusammenfassen“ hatte 3 Tests und soll mindestens 8 echte haben.
**Branch:** `claude/T-0828d-vorbilder` (von `main` 1e124ba0c, Release 0.9.143)
**Nicht angefasst:** `src/Trendo.App/MainWindow.ProgramCatalog.cs`, `tools/Trendo.Render`, `src/Trendo.Core/Programs/*` (Paket T-0828a). Die erzeugten Dateien unter `docs/programme` sind nicht committet.

## So liest der Katalog die Dateien (nur gelesen)

- **Vorbild-Analyse:** `ProgramCatalog.Vorbild` geht alle Dateien in `docs/claude/vorbilder/*.md` durch. Es zählt die erste Datei, deren Zeile `- Programme: „Name“` den Programmnamen exakt enthält. `VorbildAnalysenTests` verlangt außerdem:
  - das Wort „Clean-Room“,
  - mindestens 3 Zeilen `- ✓/◐/✗`,
  - die Abschnitte „## Bedienkonzept“ und „## Nächste Schritte“.
- **Funktionskatalog:** Der Katalog gilt je **Studio**. Gelesen wird `docs/w6-katalog/<Studio>.md` oder `docs/spec/kataloge/<Studio>_KATALOG.md`, und zwar die Markdown-Tabelle mit den Spalten Nr/Funktion/Stand/Test. Die Ampel (`QualityLight`) zählt eine Funktion als fertig, wenn „Stand“ auf `fertig|umgesetzt|✓|ja|done|implemented|tested` passt. Darum steht in „Stand“ nur „umgesetzt“, „teilweise“ oder „offen“, und nie „teilweise umgesetzt“.
- **Tests je Programm** (`KatalogTestsOf` in `tools/Trendo.Render/Program.cs`):
  - Ein Test zählt, wenn sein Name das Studio nennt.
  - Ein Test zählt, wenn sein Abschnitt die Seite öffnet (`Show("…")`, `X = "zusammenfassen-programm";`, `StudioPages[...]`).
  - Steht so etwas im Kopf der Klasse, zählen alle Tests der Datei.
  - Die neue Testklasse hat deshalb `const string K = "zusammenfassen-programm";` im Klassenkopf.

## Ergebnis je Programm

Spalten: Funktionen gesamt / umgesetzt / teilweise / offen. „Umgesetzt“ heißt: im Code gefunden **und** ein namentlich genannter Test prüft die Funktion. Ein Skript hat gegen `tests/` geprüft, dass jede genannte Testklasse existiert. „Neu“ = Analyse in diesem Auftrag geschrieben, „vorh.“ = Analyse gab es schon.

| Programm | Studio | Vorbild(er) | Quelle + Datum | Analyse | Funktionen ges./umg./teilw./offen |
|---|---|---|---|---|---|
| Print on Demand | STUDIO-POD-01 | Printful, Printify, Kittl | printful.com (Mockup-Generator, Hilfe, Design Maker), help.printify.com – 12.12.2026 | neu | 14 / 9 / 1 / 4 |
| Comics & Storyboards | STUDIO-COMIC-01 | Clip Studio Paint, Storyboarder, Storyboard Pro | help.clip-studio.com, wonderunit.com, docs.toonboom.com – 12.12.2026 | neu | 14 / 9 / 1 / 4 |
| Filme machen | STUDIO-FILM-01 | StudioBinder, Celtx, Fountain | studiobinder.com, fountain.io/syntax – 12.12.2026 | neu | 13 / 9 / 0 / 4 |
| Fotos verwalten | STUDIO-PHOTOS-01 | digiKam, Lightroom Classic, Google Fotos | digikam.org, docs.digikam.org, helpx.adobe.com – 12.12.2026 | neu | 13 / 7 / 2 / 4 |
| Podcast aufnehmen | STUDIO-PODCAST-01 | Hindenburg PRO, Riverside, Auphonic | hindenburg.com, riverside.com, auphonic.com – 12.12.2026 | neu | 14 / 8 / 2 / 4 |
| Künstlerstudio | STUDIO-ART-01 | Krita, Procreate, Clip Studio Paint, Rebelle | vorhandene Analyse (15.11.2026), Stand nachgetragen 12.12.2026 | vorh. | 15 / 11 / 1 / 3 |
| Karten & Einladungen | STUDIO-CARDS-01 | Canva, Greetings Island, Paperless Post | vorhandene Analyse (15.11.2026) | vorh. | 13 / 9 / 1 / 3 |
| Bewerbung & Lebenslauf | STUDIO-CV-01 | Reactive Resume, Europass, Canva | rxresu.me, europass.europa.eu – gegengeprüft 12.12.2026 | vorh. | 15 / 10 / 2 / 3 |
| PDF-Werkstatt | STUDIO-PDFTOOLS-01 | PDF24, PDFsam, Stirling-PDF, Acrobat | tools.pdf24.org, pdfsam.org, helpx.adobe.com – gegengeprüft 12.12.2026 | vorh. | 15 / 10 / 2 / 3 |
| Verträge-Ordner | STUDIO-CONTRACTS-01 | Volders, Aboalarm, Finanzguru | volders.de, aboalarm.de, finanzguru.de – gegengeprüft 12.12.2026 | vorh. | 13 / 9 / 1 / 3 |
| Kurse erstellen | STUDIO-COURSE-01 | Articulate Rise 360 | access.articulate.com, articulate.com – 12.12.2026 | neu | 15 / 11 / 0 / 4 |
| Mathe-Helfer | STUDIO-MATH-01 | Photomath | support.google.com/photomath, apps.apple.com – 12.12.2026 | neu | 15 / 12 / 0 / 3 |
| Nachhilfe mit KI | STUDIO-TUTOR-01 | Khan Academy mit Khanmigo | blog.khanacademy.org, chalkbeat.org – 12.12.2026 | neu | 14 / 10 / 1 / 3 |
| Naturwissenschaft | STUDIO-SCIENCE-01 | Ptable, RSC-Periodensystem | ptable.com, periodic-table.rsc.org – 12.12.2026 | neu | 13 / 8 / 1 / 4 |
| Quiz erstellen | STUDIO-QUIZ-01 | Kahoot!, Moodle-Test (GIFT) | support.kahoot.com, docs.moodle.org/en/GIFT_format – 12.12.2026 | neu | 15 / 11 / 0 / 4 |
| Stammbaum | STUDIO-FAMILY-01 | Gramps (GPL, nur Vorbild) | gramps-project.org – 12.12.2026 | neu | 15 / 11 / 1 / 3 |
| Zeitleisten | STUDIO-TIMELINE-01 | TimelineJS, Aeon Timeline | timeline.knightlab.com/docs, aeontimeline.com/guides – 12.12.2026 | neu | 13 / 10 / 0 / 3 |
| Bilder mit KI | STUDIO-IMAGEAI-01 | Draw Things, Stable Diffusion WebUI, Krita AI Diffusion | drawthings.ai, A1111-Wiki „Features“, github.com/Acly/krita-ai-diffusion – 12.12.2026 | neu | 14 / 9 / 1 / 4 |
| Eigene KI trainieren | STUDIO-TRAIN-01 | Teachable Machine, MediaPipe Model Maker, HF AutoTrain | teachablemachine.withgoogle.com, ai.google.dev, huggingface.co/docs/autotrain – 12.12.2026 | neu | 13 / 8 / 0 / 5 |
| KI-Modelle vergleichen | STUDIO-MODELS-01 | LMArena | news.lmarena.ai/about – 12.12.2026 | neu | 13 / 8 / 1 / 4 |
| Recherche mit Quellen | STUDIO-CITE-01 | Zotero, Citavi | zotero.org (Blog, 7.0-Changelog) – 12.12.2026 | neu | 15 / 9 / 1 / 5 |
| Tagesplaner | STUDIO-DAYPLAN-01 | Sunsama, Motion, Akiflow | help.sunsama.com, sunsama.com/features – 12.12.2026 | neu | 13 / 8 / 0 / 5 |
| Texte zusammenfassen | STUDIO-SUMMARY-01 | QuillBot Summarizer, SMMRY | help.quillbot.com (Modi, Länge), quillbot.com/summarize, scribbr.com – 12.12.2026 | neu | 15 / 7 / 1 / 7 |
| *zusätzlich (gelb):* Logos & Marken | STUDIO-LOGO-01 | Illustrator, Looka, Inkscape | helpx.adobe.com, help.looka.com – 12.12.2026 | neu | 13 / 9 / 0 / 4 |
| Animation & Motion | STUDIO-ANIM-01 | After Effects, Rive, LottieFiles | helpx.adobe.com, rive.app/docs, help.lottiefiles.com – 12.12.2026 | neu | 14 / 8 / 1 / 5 |
| Videos mit KI | STUDIO-VIDEOAI-01 | Runway, Kling, Pika | help.runwayml.com, kling.ai, pika.art – 12.12.2026 | neu | 12 / 7 / 1 / 4 |
| Konsolenspiele portieren | STUDIO-CONSOLE-01 | PS2Recomp, N64Recomp, RetroArch/Libretro | READMEs der Projekte, docs.libretro.com – 12.12.2026 | neu | 15 / 10 / 2 / 3 |
| Programmieren lernen | STUDIO-CODELEARN-01 | Exercism, Codecademy, freeCodeCamp, Scratch | exercism.org, scratchfoundation.org – 12.12.2026 | neu | 15 / 11 / 0 / 4 |
| Referate & Hausarbeiten | STUDIO-REFERAT-01 | Scrivener, Citavi, Zotero | literatureandlatte.com, citavi.com (Handbuch) – 12.12.2026 | neu | 15 / 11 / 1 / 3 |
| Rezepte & Ernährung | STUDIO-RECIPE-01 | Paprika 3, Mealie, Tandoor | paprikaapp.com/help, docs.mealie.io, schema.org/Recipe – 12.12.2026 | neu | 15 / 11 / 1 / 3 |
| Bücher schreiben | STUDIO-BOOK-01 | Scrivener 3, Vellum | literatureandlatte.com, help.vellum.pub – 12.12.2026 | neu | 13 / 6 / 2 / 5 |
| Bilder erkennen | STUDIO-VISION-01 | Immich, Google Fotos, Google Lens | docs.immich.app – 12.12.2026 | neu | 14 / 9 / 2 / 3 |
| Code mit KI | STUDIO-CODEAI-01 | Claude Code, GitHub Copilot, Cursor | code.claude.com/docs (Checkpointing) – 12.12.2026 | neu | 14 / 9 / 1 / 4 |
| KI-Agenten bauen | STUDIO-AGENTS-01 | Microsoft Copilot Studio, Claude-Code-Subagenten | learn.microsoft.com (Copilot Studio) – 12.12.2026 | neu | 14 / 10 / 1 / 3 |
| *zusätzlich (grün, nur Katalog):* Dokumente scannen | STUDIO-DOCSCAN-01 | Microsoft Lens, Adobe Scan, NAPS2 | vorhandene Analyse (15.11.2026), nicht neu recherchiert | vorh. | 15 / 10 / 1 / 4 |
| Formulare ausfüllen | STUDIO-FORMS-01 | Adobe Fill & Sign, Xodo, PDF-XChange | vorhandene Analyse (15.11.2026), nicht neu recherchiert | vorh. | 12 / 8 / 1 / 3 |
| Präsentationen gestalten | STUDIO-DECKDESIGN-01 | Gamma, Pitch, Beautiful.ai, PowerPoint Designer | vorhandene Analyse (15.11.2026), nicht neu recherchiert | vorh. | 14 / 10 / 1 / 3 |

Insgesamt 29 neue Vorbild-Analysen und 37 neue Funktionskataloge mit 517 Funktionen: 342 umgesetzt, 35 teilweise, 140 offen. Die offenen und teilweisen Funktionen sind der Bauplan für V2/V3. Sie stehen je Studio im Katalog.

**Korrekturen an vorhandenen Analysen:**
- Künstlerstudio: „Auswahl und Transformieren“ steht jetzt auf ✓. Das ist mit T-0733 umgesetzt und durch `T0733_BildMalen_Ui` getestet. Das Füllwerkzeug bleibt ✗.
- PDF-Werkstatt: „Ziehen und Ablegen“ steht jetzt auf ◐ statt ✗. Der Code ist da, ein eigener Test fehlt.
- Karten & Einladungen: nur ein Verweis auf den Katalog ergänzt.

## Texte zusammenfassen: Tests und ein gefundener Fehler

Neue Klasse `T0828d_Zusammenfassen_Ui` (`tests/Trendo.App.Tests/T0828dZusammenfassenUiTests.cs`), Headless-Avalonia mit echten Klicks über das Menüband:
1. Länge kurz/mittel/lang ergibt 3/5/8 Kernsätze, jede Umschaltung ist ein Rückgängig-Schritt.
2. Kernsätze sind wörtliche Sätze des Originals, in Originalreihenfolge, keiner doppelt, der Themensatz ist dabei.
3. Stichwörter: das häufigste Fachwort steht vorn, keine Füllwörter, höchstens acht.
4. Statuszeile und Ergebnis: 450 Wörter ergeben 3 min Lesezeit (aufgerundet), nie 0 Minuten.
5. Leerzustand mit Hinweis. Die Kernsätze erscheinen schon beim Tippen (vor dem Übernehmen). Rückgängig holt den Leerzustand zurück.
6. Export .md mit Überschrift (ohne Überschrift „# Zusammenfassung“), denselben Kernsätzen und Stichwörtern wie auf dem Bildschirm und der Wortzahl. Export .txt enthält genau die Kernsätze.
7. Markdown-Datei öffnen:
   - Der Text wird in einem Rückgängig-Schritt ersetzt, die vorhandene Überschrift bleibt, die Datei bleibt unverändert.
   - `.rtf` und eine leere Datei werden verständlich gemeldet, der Text bleibt.
8. Eine Bilddatei auf das Textfeld ziehen wird abgelehnt, die passenden Formate werden genannt.

**Fehler gefunden und behoben:** Die Statuszeile („N Wörter · etwa M min Lesezeit · K Kernsätze“) entstand nur beim Aufbau der Seite. Nach dem Tippen zeigte sie weiter die alte Zahl, z. B. „0 Wörter“ nach dem Einfügen eines Textes. Jetzt läuft sie beim Tippen mit (`MainWindow.KreativStudios.cs`, `SumStatus`). Gegenprobe: Mit dem alten Code schlägt Test 4 fehl.

**Testzahl laut Katalog-Zuordnung:** 3 → 11.

## Nachweis

- `dotnet build Trendo.sln -c Release`: 0 Fehler. Keine Warnung in den geänderten Dateien (`MainWindow.KreativStudios.cs`, `T0828dZusammenfassenUiTests.cs`, `VorbildAnalysenTests.cs`). Die übrigen Warnungen (xUnit1051, CS0618 in Trendo.Render) gab es schon vorher.
- `T0828d_Zusammenfassen_Ui`:
  - jeder der 8 Tests einzeln grün,
  - die Klasse 3× hintereinander je 8/8 grün.
- Daneben grün:
  - `KreativStudios_Ui`, `T0725_Fachstudios_Ui.Summary_open_files`, `ProgramCatalog*` (App): 7/7.
  - `VorbildAnalysenTests` (jetzt mit den 29 neuen Programmen in `WorkPrograms`), `KreativKitsTests`, `W6CatalogTests`, `T0771RestpunkteTests`, `ProgramCatalog*`/`QualityLight*` (Core): 11/11.
- Katalog lokal ohne TRX erzeugt (`TRENDO_KATALOG=. dotnet run --project tools/Trendo.Render -c Release`): 175 Programme, keine veralteten Programmnamen gemeldet. Bei allen 37 bearbeiteten Programmen erkennt der Katalog die Vorbild-Analyse (Rea gesetzt) und den Funktionskatalog (Funktionen > 0). „Texte zusammenfassen“: Vorbild ja, 15 Funktionen, 11 Tests, Ampel 🔴 50 → 🟢 92. Die erzeugten Dateien unter `docs/programme` wurden danach verworfen (nicht committet).
- Kein Volltest (Vorgabe).

## Offen

- Weiterhin ohne Funktionskatalog sind Programme, deren Studio Systemseiten oder Sammelseiten hat. Sie haben eine Vorbild-Analyse, aber keinen Katalog:
  - Vorhaben (X-11), Geld (SPEC-11), TV & Live (STUDIO-TV-01), Recherche im Lesemodus (SYS-08), Wissen für die KI (CORE-10), Produktion (X-01),
  - die fünf Programme von „KI fragen“ (CORE-02),
  - CORE-03, CORE-04, CORE-07, CORE-11, CORE-12,
  - X-02 bis X-06, X-08 bis X-10,
  - SYS-01, SYS-04, SYS-06, SYS-07, SPEC-12.
- Ohne Vorbild-Analyse bleiben „Hardware & Leistung“ und „Konto, Lizenz & Vollversion“ (SYS-12/SYS-13 haben schon einen Katalog).
- Für Scannen, Formulare und Präsentationen wurden die Quellen nicht neu per Websuche gegengeprüft. Die Kataloge stützen sich auf die vorhandenen Analysen vom 15.11.2026.
- Einige Vorbild-Angaben sind nur allgemein gehalten, weil die Quellen unklar sind:
  - Runway, Kling und Pika: Lippensynchronisation und Verlängern.
  - Copilot und Cursor: keine eigene Quellen-URL.
- Bewerbung: Das Foto steht in der Analyse als ✓. Im Katalog steht es auf „teilweise“, weil kein eigener Test da ist.
- Zuordnung im Katalog: Der Funktionskatalog gilt je Studio. Bei Studios mit mehreren Programmen zählt er für alle.
