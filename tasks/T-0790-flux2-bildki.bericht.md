# Bericht T-0790: Bild-KI auf FLUX.2 [klein] 4B

Zweig `claude/T-0790-flux2-bildki`, Basis main `ede581291` (0.9.115). Version und Neuerungen unverändert (macht der Sammel-Helfer).

## 1. Laufzeit (Belege, abgerufen am 28.11.2026)
- stable-diffusion.cpp kann FLUX.2 klein seit Commit „add support for flux2 klein (#1193)“ vom 17.01.2026 (GitHub-API `commits?path=docs/flux2.md`).
- Die in Trendo hinterlegte Fassung `master-1015-e41fbcf` stammt vom 25.10.2026 (GitHub-API `commits/e41fbcf`) – **keine Anhebung nötig**, Wan 2.1/2.2 bleiben unberührt.
- Argumente laut `docs/flux2.md` genau dieser Fassung (https://raw.githubusercontent.com/leejet/stable-diffusion.cpp/e41fbcf/docs/flux2.md):
  `--diffusion-model flux-2-klein-4b.safetensors --vae flux2_ae.safetensors --llm qwen_3_4b.safetensors -p … --cfg-scale 1.0 --steps 4 -v --offload-to-cpu`.
  Trendo nimmt genau diese Argumente plus `-o`, `-W`, `-H`, `--seed`; `-v` (nur ausführliche Ausgabe) entfällt.
- Release-Paket selbst geladen und geprüft: 29 744 345 Bytes, SHA-256 `259ceeb6…a38b` = Katalog.

## 2. Modell `flux2-klein-4b`
- Dateien aus `Comfy-Org/Flux-2-Klein-4B` (Stand `5b3abca5`, Lizenz apache-2.0, nicht zugangsbeschränkt), Größe und SHA-256 aus der HF-API `tree` (LFS-Kennung):
  `flux-2-klein-4b.safetensors` 7 751 105 712 B `ec3d4e73…a343` · `qwen_3_4b.safetensors` 8 044 982 048 B `6c671498…fc5a` · `flux2-vae.safetensors` 336 211 292 B `868fe7b3…8f3`.
- Lizenz an der Modellkarte https://huggingface.co/black-forest-labs/FLUX.2-klein-4B nachgelesen (28.11.2026): `license: apache-2.0`. 9B (Non-Commercial) ist nicht im Katalog (Test).
- Ehrliche Angaben: 15,0 GB, Mindest-RAM 24 GB (Gewichte liegen mit `--offload-to-cpu` im Arbeitsspeicher), 1024 × 1024, Modellkarte „~13 GB VRAM“ – mit Auslagern auf der RTX 5070 (12 GB) gemessen.

## 3. Umstellung
- Neue Modelldaten `KiImageGen` (Aufbau, Schritte, Grundgröße, cfg, Auto, Auslagern, Lizenzhinweis) am Modell; `KiLibrary.ImageArgs` baut die sd-cli-Argumente, `KiLibrary.ImageModels` die Reihenfolge, `KiLibraryStore.ImageModel()` die tatsächliche Wahl.
- Alle `m.Id == "sdxl-turbo"`/`!= "sd-turbo"`-Abfragen ersetzt: Bilder mit KI, Musik-Cover (`CoverModel`), Videos mit KI (Szenenbilder), Film-Storyboard, Künstlerstudio-Ideenskizze, Musikvideo-Figuren-/Startbilder, Claude-Ausweichweg (`KiToolRun`), Spiele-Dienste (Lizenz in der Asset-Liste), KI-Bibliothek „Ausprobieren“, Echtlauf-Station.
- Musikvideo-Startbild mit FLUX.2 klein: 1024 × 576 (16:9) nach Doku-Argumenten; mit zugelassenem SDXL wie bisher gemessen (768 × 448, 6 Schritte, cfg 1.5).
- Texte: Einrichtungshinweis, Tip, Suchwörter („flux“), Cover-Hinweise, CapabilityCatalog auf FLUX.2 klein.

## 4. SD/SDXL Turbo nur mit Lizenzhinweis
- Bleiben in der KI-Bibliothek; Karte zeigt den Hinweis (Stability AI Community License, 1 Mio. US-Dollar, Registrierung, „Powered by Stability AI“, eigene Prüfung) – auch in „Einfach“ nie gekürzt (`NeverShorten`); Rückfrage beim Laden enthält ihn.
- Automatisch nie gewählt. Erst „Für Bilder zulassen“ → „Lizenz geprüft – zulassen“ (zwei Klicks, Audit `ki.image.allow`) lässt sie zu; Reihenfolge bleibt FLUX.2 klein → zugelassenes SDXL/SD.
- Beim Erzeugen mit zugelassenem SDXL/SD steht der Hinweis im Studio (`img-license`), im Cover-Bereich und in den Fertig-Meldungen.
- Vorhandene SDXL-Dateien bleiben unangetastet; die Zulassung steht in `ki/bild-zugelassen.txt`.

## 5. Herkunft
`ImageAiKit.Provenance` hat jetzt `License`; Bilder mit KI, Videos mit KI, Storyboard und Ideenskizze schreiben Modell-Id und Lizenz des genutzten Modells.

## 6. Tests (Rot-Grün)
- Rot auf main `ede581291` (eigener Arbeitsbaum): `T0790FluxBildKiTests` übersetzt nicht (CS0117 `ImageArgs`, CS1061 `Image`, CS0246 `KiImageGen`, CS1739 `License`/`flux2`); UI-Test „Lizenzhinweis sichtbar“ scheitert (kein Element `kilib-license-*`); `MusikCoverUiTests` scheitert („FLUX.2 klein einrichten“ fehlt).
- Grün: Core gezielt 45/45 (T0790, KiLibrary, KreativKits2, GameStage3, MusicVideo, Capability, NoFixedUser, …). App-Klassen: T0790_FluxBildKi_Ui 3/3, T0738_KiEchtlaeufe_Ui 5 (2 übersprungen ohne Umgebung, ECHT einzeln grün), KiLibraryUiTests 4, MusikCoverUiTests 2, KreativStudios2_Ui 5, KreativStudios3_Ui 5, Kuenstlerstudio_Ui 6, ClaudeFallback_Ui 3, GameStage3_Ui 4, GameDesignDoc_Ui 13, GameUgs_Ui 3, MusikVideoKiUiTests 2, VideoGen_Ui 1, VisionVideoT0699_Ui 5 (2 übersprungen), KiPy_Ui 3, Kie_Ui 3, DesignPaket1_Ui 31, DesignPaket3_Ui 14, MusikSuno_Ui 11, UebersichtVorschlaege_Ui 13 – alle ohne Fehler. Kein Volltest (macht die Hauptsitzung).
- Angepasst, nicht gelöscht: T0738 (Meldung nennt FLUX.2 klein, Echtlauf mit eigenem Werkzeugordner und Herkunftsprüfung), MusikCoverUiTests (Text), KreativStudios3UiTests (Kommentar).
- Ersetzt blieb: in den UI-Tests sind sd-cli (`KiRunOverride`) und die Modelldateien (Sparse-Dateien) ersetzt – der echte Lauf steht unten.

## 7. Echtlauf (echt, nichts ersetzt)
- Weg: `T0738_KiEchtlaeufe_Ui.ImageAi_echt` – Klick auf „Bilder malen“ im Studio „Bilder mit KI“, Trendos eigener Startweg (`ImgGenerate` → `RunWithInput`), mit `TRENDO_ECHT_KI_TOOLS` auf einen eigenen Werkzeugordner (sd-cli aus dem offiziellen Release; FLUX-Dateien der vorhandenen ComfyUI als harte Links, nur gelesen, SHA-256 = Katalog).
- Ergebnis: 1024 × 1024 PNG, sinnvolles Motiv (Leuchtturm auf Klippe bei Sonnenuntergang, Möwen, Brandung – angesehen), ffprobe `codec_name=png`.
- Dauer: 28,5 s vom Klick bis zur Meldung (sd-cli `generate_image completed in 24.13s`, Sampling 11,1 s). Grafikspeicher: höchstens 11 683 MiB belegt am ganzen PC (vorher ca. 1,6 GB) – also ca. 10 GB durch sd-cli.
- Herkunft im Bild-Nachweis: `"Model": "flux2-klein-4b"`, `"License": "Apache-2.0"`.
- Belege: `reports/T-0790/bild-ki-leuchtturm.png`, `.png.json`, `bild-ki-lauf.log` (Rohlog mit Befehlszeile), `vram-echtlauf.csv`, `echtlauf-umgebung.txt`, `SHA256SUMS`.
- Hinweis: In dieser Sitzung fand Vulkan ohne `VK_DRIVER_FILES` keine Grafikkarte (Registry-Eintrag `VulkanDriverName` in der Abfrage nicht sichtbar); gesetzt nur für den eigenen Testprozess. Siehe offene Punkte.

## Abnahmekriterien
1. Ergebnis aus leerer Vorlage über die Oberfläche: **VOLLWERTIG** (Echtlauf „Neues Bild“ → PNG mit Herkunft).
2. Fremddatei importieren/Export im Fremdprogramm: **TEILWEISE** – Export-PNG von ffprobe gelesen; kein Import-Fall in diesem Paket.
3. Prozessabbruch ≤ 30 s: **NICHT GETESTET** (unverändert, nicht Teil des Pakets).
4. Claude/KI-Fachaufgabe im offenen Dokument, rückgängig: **NICHT GETESTET** (Claude-Ausweichweg umgestellt, kein Claude-Echtlauf laut Auftrag).
5. Test vom Klick bis zur echten Datei: **VOLLWERTIG** (ImageAi_echt mit echtem sd-cli und echten Modellen).
6. Einfach/Profi, Tastenkürzel, Rechtsklick, Ziehen: **TEILWEISE** – Lizenzhinweis in „Einfach“ geprüft, sonst unverändert.

## Nicht geprüft
- Cover, Musikvideo-Startbild, Storyboard, Ideenskizze und Claude-Ausweichweg mit echtem FLUX-Lauf (gleiche Argumente aus `KiLibrary.ImageArgs`, nur Bilder mit KI echt gelaufen).
- Ob FLUX.2 klein bei 1024 × 576 Personen verdoppelt (Musikvideo-Messung gab es nur für SDXL; die Bildprüfung G bleibt aktiv).
- Laden der FLUX-Dateien über die KI-Bibliothek (15 GB Download) – Dateien lagen lokal, SHA-256 geprüft.
- Wan 2.1/2.2: keine Änderung an Laufzeit oder Argumenten.

## Offene Punkte
- Vulkan auf diesem PC: Trendo selbst setzt kein `VK_DRIVER_FILES`. Findet Vulkan die Grafikkarte nicht, rechnet sd-cli auf dem Prozessor (Probe: 193 s je Schritt statt 3 s). Klären, ob der Treiber oder die Sitzungsumgebung die Ursache ist.
- Mindest-RAM 24 GB für FLUX.2 klein ist eine Schätzung aus 15,2 GB Gewichten im Arbeitsspeicher; auf einem 16-GB-PC nicht gemessen. Eine GGUF-Fassung (leejet/FLUX.2-klein-4B-GGUF, unsloth/Qwen3-4B-GGUF, in der Doku genannt) wäre kleiner – Vorschlag für später.
- `requirements.yaml` unverändert. Vorschlag: Eintrag für „Bild-KI FLUX.2 klein 4B (Apache-2.0), SD/SDXL nur zugelassen“ mit Beleg `reports/T-0790/`.

## Berührte Dateien
`.gitattributes`; `src/Trendo.Core/W2/KiLibrary.cs`, `KiLibraryStore.cs`, `MusicVideoRender.cs`, `src/Trendo.Core/Kreativ/KreativKits2.cs`, `src/Trendo.Core/PromptAction/CapabilityCatalog.cs`; `src/Trendo.App/MainWindow.ClaudeFallback.cs`, `.FilmSchnitt.cs`, `.Freigabe.cs`, `.KiLibrary.cs`, `.KreativStudios2.cs`, `.KreativStudios3.cs`, `.Kuenstlerstudio.cs`, `.MusikCover.cs`, `.MusikVideoKi.cs`, `.ProgGameStage3.cs`, `.Uebersicht.cs`; `tools/echtlauf/Trendo.Echtlauf/Program.cs`, `tools/Trendo.Render/Program.cs` (`TRENDO_KILIB_KIND`); Tests `tests/Trendo.Core.Tests/T0790FluxBildKiTests.cs`, `tests/Trendo.App.Tests/T0790FluxBildKiUiTests.cs`, `T0738KiEchtlaeufeUiTests.cs`, `MusikCoverUiTests.cs`, `KreativStudios3UiTests.cs`; `reports/T-0790/*`; `tasks/T-0790-flux2-bildki*.md`.
