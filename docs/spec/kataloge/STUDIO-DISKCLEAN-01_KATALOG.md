# STUDIO-DISKCLEAN-01 – Speicher aufräumen: Funktionskatalog

Funktionen nach den Vorbildern (WinDirStat, WizTree, TreeSize, Windows-Speicheroptimierung – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/speicher-windirstat-wiztree.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821a_Aufraeumen = Kern, T0821aAufraeumen_Ui = Oberfläche, T0821a_Fremd = Prüfung im Zielprogramm).

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| DC-01 | Ordner oder Laufwerk einlesen – im Hintergrund, abbrechbar, mit Fortschritt; nicht lesbare Ordner werden gezählt und genannt | WinDirStat, WizTree | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-02 | Belegung als Kachelkarte (Fläche nach Größe), hinein und eine Ebene hoch; dieselbe Ebene als Liste für Tastatur und Screenreader | WinDirStat, TreeSize | umgesetzt | T0821aAufraeumen_Ui |
| DC-03 | Große Dateien ab einstellbarer Grenze (MB) | WizTree | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-04 | Alte Dateien (lange nicht geändert, ab Mindestgröße) | TreeSize | umgesetzt | T0821a_Aufraeumen |
| DC-05 | Doppelte Dateien: erst gleiche Größe, dann die ersten 64 KB, dann SHA-256 über die ganze Datei | TreeSize Professional | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-06 | Sichere Kategorien: Temp-Dateien älter als N Tage (ohne Trendos und fremde laufende Ordner), Download-Altlasten, Papierkorb nur als Anzeige | Windows-Speicheroptimierung | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-07 | Gesperrt: Laufwerkswurzel, Windows-, Programm- und Trendo-Ordner, Papierkorb-Ordner, Systemdateien, Netz- und unvollständige Pfade | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-08 | Plan → Vorschau → Ja: alles nur in den Papierkorb, nie endgültig; ohne Papierkorb auf dem Laufwerk wird nichts gelöscht | Windows-Speicheroptimierung | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-09 | Zurückholen aus dem Papierkorb an den alten Platz | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-10 | Bericht als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) und als PDF (qpdf geprüft) | TreeSize-Export | umgesetzt | T0821a_Aufraeumen, T0821a_Fremd, T0821aAufraeumen_Ui |
| DC-11 | Speichern und Laden des Berichts mit Plan und Status | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-12 | KI „Aufräumen vorschlagen“ merkt nur Gefundenes vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); gesperrte und fremde Pfade abgelehnt | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-13 | Kinderprofil und Nicht-Verwalter sehen nur an – „Plan ausführen“ aus, klarer Satz, Protokoll rbac.denied | – | umgesetzt | T0821a_Aufraeumen, T0821aAufraeumen_Ui |
| DC-14 | Papierkorb leeren | Windows-Speicheroptimierung | bewusst nicht (macht die Person selbst im Papierkorb) | – |
| DC-15 | Windows-Speicheroptimierung (Storage Sense) einstellen | Windows | fehlt | – |
