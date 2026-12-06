# Produktfotos für Shops – Umsetzungsstand

Studio: Produktfotos für Shops (STUDIO-PRODUCTPHOTO-01) · Bereich: Business & Geld · Seite: `produktfoto-programm` · Stand: 0.9.137 (Stand fbd489d)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| F01 | Stapel | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert` |
| F02 | Freistellen ohne KI | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Freistellen vom Rand findet das Motiv` |
| F03 | Freistellen mit lokaler KI | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): KI-Freisteller (nachgebildet) – Maske der KI wird genutzt; steigt die KI aus, steht der Grund am Foto` |
| F04 | Modell sicher laden | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Modelldatei mit falscher Prüfsumme wird nicht übernommen` |
| F05 | Shop-Vorgaben mit Stand | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Auftrag außerhalb des Studios: Shop-Vorgaben mit Stand und Quelle als Datei im Projekt` |
| F06 | Hintergrund und Schatten | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: eigene Vorgabe mit transparentem Hintergrund, JPG bekommt Weiß` |
| F07 | Zuschnitt auf Vorgabe | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Amazon-Hauptbild 2000 × 2000, Rand reinweiß, Motiv füllt 85 %, Prüfung ohne Fehler` |
| F08 | Prüfung der gespeicherten Datei | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Prüfung meldet grauen Rand, falsche Größe und zu große Datei` |
| F09 | Vorher/nachher | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert` |
| F10 | Export PNG und JPG | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert` |
| F11 | KI-Bildtext | Getestet | `T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos KI: „bildtext.schreiben“ – Bildbeschreibung und Dateiname nach „Ja, behalten“, zu langer Text abgelehnt (KI ersetzt)` |

11 von 11 Funktionen getestet.
