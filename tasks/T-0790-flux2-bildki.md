# T-0790: Bild-KI auf FLUX.2 [klein] 4B umstellen

**Ziel:** „Bilder mit KI“, Musik-Cover, „Videos mit KI“/Musikvideo-Startbilder, Claude-Ausweichweg und KI-Bibliothek malen mit FLUX.2 [klein] 4B (Apache-2.0); SDXL Turbo und SD Turbo bleiben wählbar, aber nur ausdrücklich zugelassen und mit deutlichem Lizenzhinweis.
**Branch:** claude/T-0790-flux2-bildki (Basis main ede581291, 0.9.115)
**Freigabe:** Nutzer am 26.11.2026, gestartet 28.11.2026
**Dateien/Bereich:** `src/Trendo.Core/W2/KiLibrary.cs`, `KiLibraryStore.cs`, `MusicVideoRender.cs`, `Kreativ/KreativKits2.cs`, `PromptAction/CapabilityCatalog.cs`; App: `MainWindow.KiLibrary.cs`, `.MusikCover.cs`, `.KreativStudios2.cs`, `.KreativStudios3.cs`, `.Kuenstlerstudio.cs`, `.FilmSchnitt.cs`, `.MusikVideoKi.cs`, `.ClaudeFallback.cs`, `.ProgGameStage3.cs`, `.Freigabe.cs`; `tools/echtlauf/Trendo.Echtlauf/Program.cs`; Tests.
**Fertig, wenn:**
- [x] Laufzeit geklärt mit Beleg (stable-diffusion.cpp master-1015-e41fbcf kann FLUX.2 klein, docs/flux2.md)
- [x] Modell `flux2-klein-4b` mit Größe und SHA-256 aus der HF-API, Lizenz an der Modellkarte nachgelesen
- [x] Auswahl FLUX.2 klein → (nur zugelassen) SDXL/SD Turbo; Schritte/Größe aus den Modelldaten
- [x] Lizenzhinweis beim Einrichten und Erzeugen; nie automatisch; vorhandene Dateien unangetastet
- [x] Herkunft nennt Modell-Id und Lizenz
- [x] Tests Rot-Grün, Echtlauf auf diesem PC mit Bild und Rohlog unter `reports/T-0790/`
**Nicht tun:** `requirements.yaml`, Version/Neuerungen, Modelle/Binärdateien ins Repo, `%LOCALAPPDATA%\TrendoOS`/`TrendoWerkzeuge`, Blender-Transport (T-0785), Claude-Echtlauf, Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0790-flux2-bildki.bericht.md`.
