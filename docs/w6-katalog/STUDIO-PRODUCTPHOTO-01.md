# STUDIO-PRODUCTPHOTO-01 Produktfotos für Shops – Funktionskatalog

Katalog-Status: **APPROVED** – Umfang aus dem freigegebenen Paket T-0820c „Kunden & Reichweite“ (Paket-Brief 0820, 06.12.2026). Anzahl: 11.
Grenze (ehrlich): Freistellen läuft lokal (Randfüllung ohne KI oder U²-Net/IS-Net, Apache-2.0, über onnxruntime). kie.ai bleibt Zusatz im Studio „Bild-KI“. Trendo lädt nichts in einen Shop hoch.
Vorbild-Recherche (Clean-Room, nur Arbeitsweise): [docs/claude/vorbilder/produktfotos.md](../claude/vorbilder/produktfotos.md) · Anforderungen: [docs/nachbau/produktfotos/anforderungen.md](../nachbau/produktfotos/anforderungen.md)

| Nr | Funktion | Beschreibung | Stand | Test |
|---|---|---|---|---|
| F01 | Stapel | Mehrere Fotos hinzufügen (Knopf, Ziehen), doppelte Pfade übersprungen, Umlaute im Pfad | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert` |
| F02 | Freistellen ohne KI | Randfüllung für Fotos vor einfarbigem Hintergrund, weiche Kante | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Freistellen vom Rand findet das Motiv` |
| F03 | Freistellen mit lokaler KI | U²-Net klein / IS-Net über die KI-Laufzeit „Objekte“, Modell mit Größe, MD5 und SHA-256 geprüft | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): KI-Freisteller (nachgebildet) – Maske der KI wird genutzt; steigt die KI aus, steht der Grund am Foto` |
| F04 | Modell sicher laden | Download erst als .part, nur bei passender Prüfsumme übernommen | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Modelldatei mit falscher Prüfsumme wird nicht übernommen` |
| F05 | Shop-Vorgaben mit Stand | Amazon, eBay, Etsy, Shopify, eigene Vorgabe – Quelle und Abrufdatum an jeder Vorgabe | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Auftrag außerhalb des Studios: Shop-Vorgaben mit Stand und Quelle als Datei im Projekt` |
| F06 | Hintergrund und Schatten | Weiß, eigene Farbe oder transparent (PNG); Schatten kein/weich/Boden | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: eigene Vorgabe mit transparentem Hintergrund, JPG bekommt Weiß` |
| F07 | Zuschnitt auf Vorgabe | Motiv auf Füllung der Vorgabe skaliert und mittig gesetzt | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Amazon-Hauptbild 2000 × 2000, Rand reinweiß, Motiv füllt 85 %, Prüfung ohne Fehler` |
| F08 | Prüfung der gespeicherten Datei | Größe, Kanten, reinweißer Rand, Füllung, Dateigröße – je Foto mit Satz | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Prüfung meldet grauen Rand, falsche Größe und zu große Datei` |
| F09 | Vorher/nachher | Original und Ergebnis nebeneinander für das gewählte Foto | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert` |
| F10 | Export PNG und JPG | Gewähltes Foto in der Vorgabe; JPG senkt die Qualität bis 64, um die Dateigrenze zu halten | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert` |
| F11 | KI-Bildtext | „bildtext.schreiben“: Bildbeschreibung und Dateiname (Umlaute ausgeschrieben), Vorschau und Rückgängig | gebaut | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos KI: „bildtext.schreiben“ – Bildbeschreibung und Dateiname nach „Ja, behalten“, zu langer Text abgelehnt (KI ersetzt)` |
