# Spiele bauen – Arbeitsabläufe

Studio: Spiele bauen (CORE-06) · Bereich: 3D & Spiele · Seite: `spiele-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Die Abläufe unten sind die Oberflächentests, die das Programm über den echten Eingabeweg bedienen (Klicks, Tastatur).

- T-0813 K1 S2 Plan-Weg: Schritt 1 setzt den alten Titel, Schritt 2 exportiert – die bearbeitete Exportdatei bleibt byte-gleich, jeder Lauf legt ohne Karte die nächste Nummer an (T-0825d; das erneute Prüfen vor dem Klick deckt T0813Korrektur4_Ui.Plan_saveas_foreign_asks ab)
- T-0813 K2 Plan-Weg: benennt die Person das Dokument vor „Ausführen“ um, landet der Export unter freiem Namen zum neuen Titel, beide vorhandenen Dateien bleiben byte-gleich, keine Karte (T-0825d; das erneute Fragen nach „Ja“ deckt T0813Korrektur4_Ui.Plan_saveas_foreign_asks ab)
