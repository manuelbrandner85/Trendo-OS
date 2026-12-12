# STUDIO-IMAGEAI-01 – Bilder mit KI: Funktionskatalog

Funktionen nach den Vorbildern (Draw Things, Stable Diffusion WebUI, Krita AI Diffusion – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/bilder-ki-drawthings-a1111.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| BK-01 | Text zu Bild lokal mit FLUX.2 klein über stable-diffusion.cpp | Draw Things, WebUI | umgesetzt | sd-cli bekommt Modell, Schritte, Größe; Echtlauf mit TRENDO_ECHT_KI | T0790_FluxBildKi_Ui, T0790FluxBildKiTests |
| BK-02 | Stile und Formate als Vorwahl, Größen in 64er-Schritten | WebUI Styles | umgesetzt | Stil landet in der Beschreibung, Größen gerundet | KreativStudios2_Ui, KreativKits2Tests |
| BK-03 | Varianten mit Startwert (gleich = gleiches Bild) | Draw Things Seed | umgesetzt | zwei Bilder, verschiedene Startwerte | KreativStudios2_Ui, KreativKits2Tests |
| BK-04 | „Nicht im Bild“ (Negativ-Beschreibung) | WebUI Negative Prompt | umgesetzt | Argument an sd-cli | T0790FluxBildKiTests |
| BK-05 | Herkunftsnachweis je Bild mit Prüfsumme | – | umgesetzt | JSON neben jedem PNG | KreativStudios2_Ui, KreativKits2Tests |
| BK-06 | Galerie bleibt nach Wiederöffnen; Export PNG und ZIP mit Nachweisen | WebUI Gallery | umgesetzt | 2 Bilder in der Galerie, ZIP mit 4 Einträgen | KreativStudios2_Ui |
| BK-07 | Sperre für unzulässige Beschreibungen | – | umgesetzt | gesperrte Beschreibung malt nichts | KreativStudios2_Ui, KreativKits2Tests |
| BK-08 | Fehlende Bild-KI ehrlich benannt, Weg zur KI-Bibliothek | – | umgesetzt | Meldung nennt Programm und Modell | KreativStudios2_Ui, T0790_FluxBildKi_Ui |
| BK-09 | Ohne Grafikkarte Warnung mit Dauer, Abbrechen | Draw Things Abbrechen | umgesetzt | kein Bild nach Abbruch | T0790_FluxBildKi_Ui |
| BK-10 | Hochskalieren | WebUI Extras, Draw Things | teilweise | nur über kie.ai (eigenes Konto, kostenpflichtig), nicht lokal | Kie_Ui |
| BK-11 | Bild zu Bild mit Stärke | Draw Things, WebUI img2img | offen | – | – |
| BK-12 | Übermalen (Inpainting) und Erweitern (Outpainting) | Draw Things, Krita AI Diffusion | offen | – | – |
| BK-13 | Steuerung durch Pose/Kanten/Tiefe und Zusatzstile (LoRA) | Draw Things ControlNet/LoRA | offen | – | – |
| BK-14 | Einstellungen eines früheren Bildes wieder übernehmen | WebUI PNG Info | offen | – | – |
