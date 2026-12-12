# STUDIO-VIDEOAI-01 – Videos mit KI: Funktionskatalog

Funktionen nach den Vorbildern (Runway, Kling, Pika – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/video-ki-runway-kling.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| VK-01 | Szenenplan aus Text mit Dauer, Bewegung, Einblendung, Sprecher; Prüfung bis 60 s | Runway Storyboard-Ablauf | umgesetzt | Szenen je Zeile oder Absatz, Gesamtlänge mit Überblendung | KreativKits3Tests, VisionVideoT0699Tests |
| VK-02 | Schlüsselbilder mit lokaler Bild-KI, Herkunftsnachweis, eigenes Bild je Szene | Runway Bild zu Video | umgesetzt | ohne Bild-KI klarer Hinweis; echter Lauf malt zwei Bilder | KreativStudios3_Ui, VisionVideoT0699_Ui, T0790FluxBildKiTests |
| VK-03 | Kamerafahrt je Szene mit Vorschau, Überblendungen, Einblendungen | Runway Kamerasteuerung | umgesetzt | Vorschau rechnet wie zoompan; Überblendung mit richtigem Versatz | VisionVideoT0699Tests, KreativKits3Tests |
| VK-04 | Sprecher je Szene, Musik darunter, Untertitel (SRT) | Kling Ton | umgesetzt | ffprobe: Ton und Untertitel; SRT im Zeitfenster | VisionVideoT0699_Ui, VisionVideoT0699Tests |
| VK-05 | Bewegter KI-Clip je Szene (lokal), auf Szenenlänge gebracht | Kling, Pika Bild zu Video | umgesetzt | Clip statt Kamerafahrt; 4 s doppelt so langsam | VisionVideoT0699_Ui, VisionVideoT0699Tests |
| VK-06 | MP4 bauen, nie überschreiben | – | umgesetzt | drei Standbilder ergeben MP4 mit Planlänge, vorhandene Datei bleibt | KreativKits3Tests, KreativStudios3_Ui |
| VK-07 | Ohne Grafikkarte Warnung mit Dauer, Abbrechen | – | umgesetzt | Abbrechen beendet sd-cli, keine weiteren Szenen | T0790_FluxBildKi_Ui |
| VK-08 | Cloud-Clips (Kling) über das eigene kie.ai-Konto | Kling | teilweise | nur über die Leiste, nicht aus dem Szenenplan | – |
| VK-09 | Lippensynchroner Sprecher | Kling Lip Sync | offen | – | – |
| VK-10 | Gleiche Figur über mehrere Szenen (Figurenreferenz) | Runway Gen-4 References | offen | – | – |
| VK-11 | Clip verlängern | Kling, Runway Extend | offen | – | – |
| VK-12 | Kamerabewegung mit Richtung und Stärke frei steuern | Runway Camera Control | offen | – | – |
