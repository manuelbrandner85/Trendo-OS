# STUDIO-POD-01 – Print on Demand: Funktionskatalog

Funktionen nach den Vorbildern (Printful Design Maker und Mockup-Generator, Printify Product Creator, Kittl – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/pod-printful-printify.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| POD-01 | Design-Editor: Elemente hinzufügen, mit der Maus verschieben und skalieren, Text ändern, Ebenen, Rückgängig | Kittl, Printful Design Maker | umgesetzt | Maus und Tasten ändern das Element, je ein Rückgängig-Schritt | PodDesign_Ui, PodDesignTests |
| POD-02 | Ordnen, Gruppieren, Kopieren, Einrasten, Raster und Lineale | Kittl | umgesetzt | Gruppe geht gemeinsam, Einrasten nur in der Toleranz | PodDesign_Ui, PodDesignTests |
| POD-03 | Druckdatei PNG in Druckgröße mit Transparenz, SVG mit Druckmaßen | Printful | umgesetzt | PNG besteht die Druckprüfung, SVG schützt Sonderzeichen | PodDesign_Ui, PodDesignTests |
| POD-04 | Druckprüfung: Auflösung, Füllgrad, Transparenz, Seitenverhältnis je Produkt | Printful (Print-File-Richtlinien) | umgesetzt | zu klein = Problem, Poster ohne Transparenzpflicht | PodStudioTests, PodStudio_Ui |
| POD-05 | Vorschau auf dem Produkt am PC | Printful Mockup-Generator | teilweise | nur gezeichnete Form maßstäblich zum Druckbereich, kein Foto-Mockup | PodStudio_Ui |
| POD-06 | Preisrechner mit Gebühren und Steuer, Preis für Wunschgewinn | Printify Preisansicht | umgesetzt | Gewinn je Stück, 0 % Steuer, unmögliche Gebühren ohne Preis | PodStudioTests |
| POD-07 | Markenwarnung, Verkäufer-Checkliste, Verkaufstext als Datei | Printful/Printify Händlerhilfe | umgesetzt | Marke in anderer Schreibweise gefunden, Wortteile nicht | PodStudioTests, PodStudio_Ui |
| POD-08 | Printful: Katalog, Varianten, echte Mockups, Produkt anlegen ohne Bestellaufruf | Printful API | umgesetzt | ungültiger Schlüssel nicht gespeichert, kein Bestellaufruf | PodPrintful_Ui, PrintfulTests |
| POD-09 | Printify: Katalog, Druckereien, Hochladen, Produkt mit Mockups, Fertigung nur nach Freigabe | Printify Product Creator | umgesetzt | ohne bestätigte Freigabe keine Bestellung | PodPrintify_Ui, PrintifyTests |
| POD-10 | Eigener Shop: Bezahl-Links, Pflichtseiten, Bestellungen als Entwurf mit Freigabe | Printful/Printify Verkaufskanäle | umgesetzt | Testzahlung nie an Printful, fremde Zahlung ergibt keine Bestellung | PodShop_Ui, PodShopTests |
| POD-11 | Hintergrund des Motivs im Editor entfernen | Printful Design Maker | offen | – | – |
| POD-12 | Muster (Rapport) aus einem Motiv, Stickerei-Vorschau | Printful Design Maker | offen | – | – |
| POD-13 | Mehrere Produkte anlegen und Preise gesammelt ändern (Bulk) | Printify Bulk-Preisbearbeitung | offen | – | – |
| POD-14 | Weitere Anbieter und Marktplätze (Gelato, Etsy, Shopify) | Printify Verkaufskanäle | offen | – | – |
