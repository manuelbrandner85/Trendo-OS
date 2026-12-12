# STUDIO-COMIC-01 – Comics & Storyboards: Funktionskatalog

Funktionen nach den Vorbildern (Clip Studio Paint, Storyboarder, Storyboard Pro – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/comic-clipstudio-storyboarder.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| CO-01 | Bildfeld aufziehen, verschieben, an den Ecken verformen, Entf, Rückgängig | Clip Studio Rahmenwerkzeug | umgesetzt | Treffer im schrägen Feld, je ein Rückgängig-Schritt | T0697ComicPodcast_Ui, T0697ComicPodcastTests |
| CO-02 | Raster-Vorschlag ordnet Felder neu, Inhalte bleiben | Clip Studio Rahmenvorlagen | umgesetzt | Bilder und Texte bleiben nach dem Raster | KreativStudios_Ui, T0697ComicPodcastTests |
| CO-03 | Zeichnen und Radieren im Bildfeld mit Farbe, Stärke und Ebenen | Clip Studio | umgesetzt | Strich bleibt im Feld und hat die gewählte Farbe | T0697ComicPodcast_Ui |
| CO-04 | Sprech-, Gedanken-, Ausrufblase und Textkasten, Dorn richten | Clip Studio Sprechblasen | umgesetzt | Blase gesetzt, Dorn gezogen, Text geändert | T0697ComicPodcast_Ui, KreativStudios_Ui |
| CO-05 | Bild in ein Bildfeld einsetzen | Storyboarder | umgesetzt | SVG-Export mit eingebettetem Bild | KreativStudios_Ui |
| CO-06 | Mehrere Seiten anlegen, blättern, löschen; Heft speichern und laden | Clip Studio Mehrseiten | umgesetzt | drei Seiten, Rundreise mit Blasen und Ebenen | T0697ComicPodcast_Ui, T0697ComicPodcastTests |
| CO-07 | Vektor-PDF, PNG je Seite, CBZ mit ComicInfo.xml | Clip Studio Export | umgesetzt | PDF DIN A4 mit Text als Text, CBZ-Inhalt geprüft | T0697ComicPodcastTests, T0697ComicPodcast_Ui |
| CO-08 | Storyboard-Ansicht: Einstellung mit Beschreibung, Kamera, Dauer; Übergabe an „Filme machen“ | Storyboarder | umgesetzt | Bildfelder werden Einstellungen im Film | T0697ComicPodcast_Ui |
| CO-09 | KI schreibt Texte in die Bildfelder, ein Rückgängig-Schritt | – | umgesetzt | Rückgängig holt den alten Stand | T0697ComicPodcast_Ui |
| CO-10 | Bildfelder als PNG-Folge, Storyboard-Liste als Markdown | Storyboarder (Export) | teilweise | im Code, ohne eigenen Test | – |
| CO-11 | Rastertöne, Speed- und Fokuslinien | Clip Studio | offen | – | – |
| CO-12 | Perspektivlineale im Panel | Clip Studio | offen | – | – |
| CO-13 | Druck-PDF mit Beschnitt, Satzspiegel und Doppelseiten | Clip Studio EX (Druckausgabe) | offen | – | – |
| CO-14 | Animatic im Programm abspielen (Dauer, Ton) | Storyboard Pro, Storyboarder | offen | – | – |
