# STUDIO-ANIM-01 – Animation & Motion: Funktionskatalog

Funktionen nach den Vorbildern (After Effects, Rive, LottieFiles Creator – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/animation-aftereffects-rive.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| AN-01 | Bühne mit Formen, Text und SVG, Hochformat 1080×1920 | After Effects Komposition | umgesetzt | alte Dokumente öffnen weiter, Hochformat, SVG auf der Bühne | VectorStudios_Ui |
| AN-02 | Schlüsselbilder je Eigenschaft, Ziehen auf der Bühne setzt Schlüssel | After Effects, Rive | umgesetzt | Ziehen setzt Schlüssel bei 0 s und 2 s | VectorStudios_Ui, KreativStudios2_Ui |
| AN-03 | Zeitleiste: Rauten ziehen, löschen, Rückgängig | Rive Timeline | umgesetzt | Raute gezogen, Strg+Z | VectorStudios_Ui, VectorKitTests |
| AN-04 | Übergänge (Kurven) je Schlüssel | After Effects Easy Ease | umgesetzt | Werte vor, zwischen, nach Schlüsseln; Kurve per Rechtsklick | KreativKits2Tests, VectorKitTests, VectorStudios_Ui |
| AN-05 | Farbe als Schlüssel | After Effects | umgesetzt | Farbe zwischen Schlüsseln gemischt | VectorKitTests, VectorStudios_Ui |
| AN-06 | Fertige Bewegungen für die gewählte Form | After Effects Animationsvorgaben | umgesetzt | Bewegung anwenden | KreativStudios2_Ui |
| AN-07 | Animiertes SVG (SMIL) | – | umgesetzt | gültiges XML; Inkscape öffnet es | VectorKitTests, T0776_Fremdnachlauf |
| AN-08 | Video als MP4 über FFmpeg | After Effects Render | umgesetzt | ffprobe; Form bei t=0 links, am Ende rechts | VectorStudios_Ui |
| AN-09 | GIF für Chats und Webseiten | LottieFiles (GIF) | teilweise | im Code, ohne eigenen Test | – |
| AN-10 | Diagrammeditor mit Wert- und Geschwindigkeitskurve | After Effects Diagrammeditor | offen | – | – |
| AN-11 | Bewegung entlang eines Pfads | After Effects Bewegungspfad | offen | – | – |
| AN-12 | Elternbezug und Masken | After Effects | offen | – | – |
| AN-13 | Lottie-Export (JSON) | LottieFiles | offen | – | – |
| AN-14 | Zustände und Übergänge für interaktive Animationen | Rive State Machine | offen | – | – |
