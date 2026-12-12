# STUDIO-SCIENCE-01 – Naturwissenschaft: Funktionskatalog

Funktionen nach den Vorbildern Ptable und RSC-Periodensystem (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/naturwissenschaft-ptable.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| NW-01 | Periodensystem mit 118 Elementen, Daten nach IUPAC/CIAAW | Ptable, RSC | umgesetzt | lückenlos, Stichproben, CIAAW 2024 | NaturKernTests |
| NW-02 | Steckbrief per Klick ins Periodensystem | Ptable | umgesetzt | Klick zeigt Steckbrief | T0781Wissen_Ui |
| NW-03 | Färben nach Art, Elektronegativität, Atommasse | Ptable Eigenschaften | teilweise | im Code, Umschaltung ohne eigenen Test | – |
| NW-04 | Molmasse aus Summenformel mit Anteilen | – | umgesetzt | Summe der Anteile 100 %; Fehler verständlich | NaturKernTests |
| NW-05 | Reaktionsgleichungen ausgleichen mit Probe | – | umgesetzt | kleinste ganze Zahlen; Unmögliches abgelehnt | NaturKernTests |
| NW-06 | Physik-Formeln umstellen, Dimensionsprüfung, Messunsicherheit | – | umgesetzt | jede Umstellung mit Zufallswerten gegengerechnet | NaturKernTests, T0781GegenprobeTests |
| NW-07 | Einheiten umrechnen und mitrechnen | – | umgesetzt | Rückrechnung; Temperaturdifferenz richtig | NaturKernTests, T0781Runde2Tests |
| NW-08 | Laborheft; Export PDF, CSV, Markdown, Periodensystem-CSV | – | umgesetzt | echte Dateien; 119 Zeilen | T0781Wissen_Ui, NaturKernTests |
| NW-09 | Textaufgabe per KI in eine Formel, Rechnung vom Programm | – | umgesetzt | Vorschau, ein Rückgängig-Schritt; Faktoren der KI abgelehnt | T0781Wissen_Ui |
| NW-10 | Isotope je Element | Ptable Isotope | offen | – | – |
| NW-11 | Verbindungen zu gewählten Elementen, Molekülansicht | Ptable Compounds | offen | – | – |
| NW-12 | Stöchiometrie aus der ausgeglichenen Reaktion | – | offen | – | – |
| NW-13 | Trends (Radius, Ionisierungsenergie) als Färbung oder Diagramm | RSC Data Trends | offen | – | – |
