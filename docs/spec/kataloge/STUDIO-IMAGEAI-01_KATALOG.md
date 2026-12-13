# STUDIO-IMAGEAI-01 – Bilder mit KI: Funktionskatalog

Funktionen nach den Vorbildern (Fooocus, Draw Things, Stable Diffusion WebUI, Krita AI Diffusion – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/bilder-ki-drawthings-a1111.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| BK-01 | Text zu Bild lokal mit FLUX.2 klein über stable-diffusion.cpp | Draw Things, WebUI | umgesetzt | sd-cli bekommt Modell, Schritte, Größe; Echtlauf mit TRENDO_ECHT_KI | T0790_FluxBildKi_Ui, T0790FluxBildKiTests |
| BK-02 | Stile und Formate als Vorwahl, Größen in 64er-Schritten | WebUI Styles | umgesetzt | Stil landet in der Beschreibung, Größen gerundet | KreativStudios2_Ui, KreativKits2Tests |
| BK-03 | Varianten mit Startwert (gleich = gleiches Bild) | Draw Things Seed | umgesetzt | zwei Bilder, verschiedene Startwerte | KreativStudios2_Ui, KreativKits2Tests |
| BK-04 | „Nicht im Bild“ (Negativ-Beschreibung) | WebUI Negative Prompt | umgesetzt | Argument an sd-cli | T0790FluxBildKiTests |
| BK-05 | Herkunftsnachweis je Bild mit Prüfsumme | – | umgesetzt | JSON neben jedem PNG | KreativStudios2_Ui, KreativKits2Tests |
| BK-06 | Verlauf bleibt nach Wiederöffnen, großes Bild mit allen Einstellungen; Export PNG und ZIP mit Nachweisen | Fooocus History, WebUI Gallery | umgesetzt | Bilder nach dem Laden da, Angaben zum gewählten Bild ungekürzt, ZIP mit 4 Einträgen; Vorschau-Speicher nach Größe begrenzt | KreativStudios2_Ui, T0829fBilder_Ui, T0829f2_Ui |
| BK-07 | Sperre für unzulässige Beschreibungen | – | umgesetzt | gesperrte Beschreibung malt nichts | KreativStudios2_Ui, KreativKits2Tests |
| BK-08 | Fehlende Bild-KI ehrlich benannt, Weg zur KI-Bibliothek | – | umgesetzt | Meldung nennt Programm und Modell | KreativStudios2_Ui, T0790_FluxBildKi_Ui |
| BK-09 | Ohne Grafikkarte Warnung mit Dauer; Fortschritt aus den Schritten von sd-cli; Abbrechen | Draw Things Abbrechen | umgesetzt | kein Bild nach Abbruch, Schritt 2 von 4 aus echter Ausgabe, Schließen bricht ab | T0790_FluxBildKi_Ui, T0829fBilder_Ui |
| BK-10 | Hochskalieren | WebUI Extras, Draw Things | teilweise | nur über kie.ai (eigenes Konto, kostenpflichtig), nicht lokal | Kie_Ui |
| BK-11 | An einem Bild weiterarbeiten (Ausgangsbild plus Änderung); Stärke-Regler | Draw Things, Fooocus Vary | teilweise | Ausgangsbild geht als Referenz an sd-cli (nur FLUX.2 klein), Original bleibt; nicht mit echtem Modell geprüft, kein Stärke-Regler, keine fremden Bilder | T0829fBilder_Ui, T0829fQuellenBilder |
| BK-12 | Übermalen (Inpainting) und Erweitern (Outpainting) | Draw Things, Krita AI Diffusion | offen | – | – |
| BK-13 | Steuerung durch Pose/Kanten/Tiefe und Zusatzstile (LoRA) | Draw Things ControlNet/LoRA | offen | – | – |
| BK-14 | Einstellungen eines früheren Bildes übernehmen, noch einmal mit gleichem Startwert, Varianten | WebUI PNG Info, Fooocus | umgesetzt | gleicher Startwert = gleiche Argumente, Übernehmen ist ein Schritt | T0829fBilder_Ui |
| BK-15 | Bild mit Nachweis in den Papierkorb legen | Draw Things | umgesetzt | ohne Papierkorb bleibt alles da, mit Meldung | T0829fBilder_Ui |
