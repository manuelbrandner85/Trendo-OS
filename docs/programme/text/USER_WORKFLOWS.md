# Trendo Text – Arbeitsabläufe

Studio: Texte & Tabellen (SYS-10) · Bereich: Arbeiten & Büro · Seite: `text` · Stand: 0.9.142 (Stand 51ca3f0)

Die Abläufe unten sind die Oberflächentests, die das Programm über den echten Eingabeweg bedienen (Klicks, Tastatur).

- Pilot Text UI: Rechtsklick im Text zeigt Ausschneiden/Kopieren/Einfügen, Formate, Farbe, Absatzart, Link, Kommentar und „Claude fragen“
- Pilot Text UI: Schriftart, Größe, Farbe und Hervorhebung über das Menüband, Zeilenabstand und Erstzeileneinzug, alles rückgängig machbar
- Schreibhilfe UI: Ja korrigiert (Strg+Z-fähig), Nein bleibt gemerkt, langer Satz wird markiert
- T-0223 T1–T4 UI: tippen, Enter teilt, Rücktaste verbindet, Fett per Knopf und Strg+B, Absatzart, Liste, Ausrichtung, Rückgängig
- T-0223 T5/T6/T7/T9/T10 UI: Tabelle und Seitenumbruch einfügen, Suchen & Ersetzen, Speichern und Öffnen, Als PDF, Vorlage
- T-0223 T8 UI: Rechtschreibung ohne Wörterbuch sagt, woher es kommt; Seite gehört zu „Texte & Tabellen“
- T-0692 UI: Maus – Klick setzt den Cursor, Umschalt+Klick markiert über Absatzgrenzen, Doppelklick markiert ein Wort, Dreifachklick den Absatz, Ziehen markiert
- T-0692 UI: Tabelle im Text – in die Zelle klicken und tippen, Tab springt zur nächsten Zelle, fett in der Zelle, „Verbinden →“ verbindet, Speichern als DOCX und ODT behält Format und Verbindung
- T-0692 UI: echte Seiten – 3 Seiten am Bildschirm wie im PDF, Status „Seite x von y“ folgt dem Cursor, Strg+Ende springt auf die letzte Seite, Strg+Enter macht einen Seitenumbruch
- T-0692 UI: leere Seite zeigt „Hier schreiben …“, Tippen über die Tastatur, Enter teilt, Umschalt+Pfeil markiert über drei Absätze, Strg+B setzt alle fett, Weitertippen bleibt fett, Strg+Z
- T-0813 K1 S2 Plan-Weg: Schritt 1 setzt den alten Titel, Schritt 2 exportiert – die bearbeitete Exportdatei bleibt byte-gleich, jeder Lauf legt ohne Karte die nächste Nummer an (T-0825d; das erneute Prüfen vor dem Klick deckt T0813Korrektur4_Ui.Plan_saveas_foreign_asks ab)
- T-0813 K2 Plan-Weg: benennt die Person das Dokument vor „Ausführen“ um, landet der Export unter freiem Namen zum neuen Titel, beide vorhandenen Dateien bleiben byte-gleich, keine Karte (T-0825d; das erneute Fragen nach „Ja“ deckt T0813Korrektur4_Ui.Plan_saveas_foreign_asks ab)
