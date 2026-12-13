# STUDIO-SCIENCE-01 – Naturwissenschaft: Funktionskatalog

Funktionen nach den Vorbildern Ptable und RSC-Periodensystem (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/naturwissenschaft-ptable.md`), Stand 13.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| NW-01 | Periodensystem mit 118 Elementen, Daten nach IUPAC/CIAAW | Ptable, RSC | umgesetzt | lückenlos, Stichproben, CIAAW 2024 | NaturKernTests |
| NW-02 | Steckbrief per Klick, Suche oder Pfeiltasten ins Periodensystem, mit Schmelz- und Siedepunkt, Dichte, Radius, Ionisierungsenergie | Ptable | umgesetzt | Klick zeigt Steckbrief; Fehlendes heißt „unbekannt“ | T0781Wissen_Ui, T0829cNatur_Ui |
| NW-03 | Färben nach Art, Gruppe, Block, Elektronegativität, Atommasse und weiteren Messwerten | Ptable Eigenschaften | umgesetzt | alle elf Färbungen hell und dunkel, Schrift in den Feldern ≥ 4,5:1; vorhergesagte und geschätzte Werte mit Stern und Erklärung | T0829cNatur_Ui, T0829c2_Ui |
| NW-04 | Molmasse aus Summenformel mit Anteilen | – | umgesetzt | Summe der Anteile 100 %; Fehler verständlich | NaturKernTests |
| NW-05 | Reaktionsgleichungen ausgleichen mit Probe | – | umgesetzt | kleinste ganze Zahlen; Unmögliches abgelehnt | NaturKernTests |
| NW-06 | Physik-Formeln umstellen, Dimensionsprüfung, Messunsicherheit | – | umgesetzt | jede Umstellung mit Zufallswerten gegengerechnet | NaturKernTests, T0781GegenprobeTests |
| NW-07 | Einheiten umrechnen und mitrechnen | – | umgesetzt | Rückrechnung; Temperaturdifferenz richtig | NaturKernTests, T0781Runde2Tests |
| NW-08 | Laborheft; Export PDF, CSV, Markdown, Periodensystem-CSV | – | umgesetzt | echte Dateien; 119 Zeilen | T0781Wissen_Ui, NaturKernTests |
| NW-09 | Textaufgabe per KI in eine Formel, Rechnung vom Programm | – | umgesetzt | Vorschau, ein Rückgängig-Schritt; Faktoren der KI abgelehnt | T0781Wissen_Ui |
| NW-10 | Isotope je Element: natürliche mit Häufigkeit, langlebigste radioaktive mit Halbwertszeit | Ptable Isotope | umgesetzt | Anteile ergeben 100 %, Mittel passt zur Atommasse; keine vollständige Nuklidkarte | T0829cMatheNaturTests, T0829cNatur_Ui |
| NW-11 | Verbindungen zu gewählten Elementen, Molekülansicht | Ptable Compounds | teilweise | eigene kleine Sammlung häufiger Verbindungen; Molekülansicht fehlt | T0829cMatheNaturTests, T0829cNatur_Ui |
| NW-12 | Stoffmengen aus der ausgeglichenen Reaktion: begrenzender Stoff, theoretische Ausbeute, Rest | – | umgesetzt | Massenerhaltung als Probe; falsche Mengen gemeldet | T0829cMatheNaturTests, T0829cNatur_Ui |
| NW-13 | Trends (Radius, Ionisierungsenergie, Schmelz- und Siedepunkt, Dichte) als Färbung mit Werten im Feld | RSC Data Trends | umgesetzt | Skala vom kleinsten bis zum größten Wert; kein zusätzliches Liniendiagramm | T0829cNatur_Ui |
| NW-14 | Aggregatzustand bei einstellbarer Temperatur | Ptable | umgesetzt | Eisen bei 2000 K flüssig, Helium bei 0 K flüssig; Druck ist immer Normaldruck | T0829cNatur_Ui, T0829cMatheNaturTests |
| NW-15 | Laborheft mit freien Notizen, Reihenfolge änderbar | – | umgesetzt | laufend ins Dokument übernommen, acht Wege ohne Textverlust | T0829cNatur_Ui |
