# STUDIO-SUMMARY-01 – Texte zusammenfassen: Funktionskatalog

Funktionen nach den Vorbildern (QuillBot Summarizer, SMMRY, Testberichte – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/zusammenfassen-quillbot-smmry.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| ZF-01 | Kernsätze sofort, in Originalreihenfolge, ohne Internet | SMMRY, QuillBot | umgesetzt | Reihenfolge der angezeigten Sätze gleich dem Original | KreativKitsTests, KreativStudios_Ui, T0828d_Zusammenfassen_Ui |
| ZF-02 | Länge kurz/mittel/lang (3/5/8 Sätze), Rückgängig | QuillBot Längenregler | umgesetzt | Zahl der Kernsätze je Stufe, Rückgängig stellt die Stufe zurück | KreativStudios_Ui, T0828d_Zusammenfassen_Ui |
| ZF-03 | Stichwörter ohne Füllwörter | QuillBot Keywords | umgesetzt | häufigstes Fachwort dabei, „der/die/das“ nicht | KreativKitsTests, T0828d_Zusammenfassen_Ui |
| ZF-04 | Wortzahl und Lesezeit in der Statuszeile, läuft beim Tippen mit | – | umgesetzt | Zahlen in der Statuszeile nach dem Tippen (vor T-0828d blieb die Zeile stehen, behoben) | T0828d_Zusammenfassen_Ui |
| ZF-05 | Datei öffnen oder ablegen: PDF, DOCX, ODT, TXT, MD | QuillBot Datei-Upload | umgesetzt | Text eingelesen, Titel aus Dateiname; LibreOffice-Dateien gelesen | T0725_Fachstudios_Ui, T0725_Echtlauf_Ui, T0828d_Zusammenfassen_Ui |
| ZF-06 | Ehrliche Meldung bei Scan-PDF und fremdem Format, Text bleibt | – | umgesetzt | Meldung erscheint, Text unverändert | T0725_Fachstudios_Ui, T0828d_Zusammenfassen_Ui |
| ZF-07 | Export Markdown (Überschrift, Kernsätze, Stichwörter) und TXT (nur Kernsätze) | QuillBot Export/Kopieren | umgesetzt | Dateiinhalt geprüft | KreativStudios_Ui, T0828d_Zusammenfassen_Ui |
| ZF-08 | Frei formulierte Zusammenfassung in eigenen Worten | QuillBot Absatzmodus | teilweise | nur über Claude-Zugang („Mit Claude ausführlicher“), lokal nicht, kein eigener Test | – |
| ZF-09 | Ausgabeform Absatz oder Stichpunkte wählbar | QuillBot Modi | offen | – | – |
| ZF-10 | Stufenloser Längenregler (Prozent des Originals) | QuillBot | offen | – | – |
| ZF-11 | Schwerpunkt-Stichwörter vorgeben | QuillBot Keywords | offen | – | – |
| ZF-12 | Herkunft je Kernsatz im Original markieren | – | offen | – | – |
| ZF-13 | Mehrere Dokumente gemeinsam zusammenfassen | – | offen | – | – |
| ZF-14 | Webseite oder Tonaufnahme direkt zusammenfassen | QuillBot (Web/Video) | offen | – | – |
| ZF-15 | Fragen an den Text mit Fundstelle | – | offen | – | – |
