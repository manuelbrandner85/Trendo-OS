# STUDIO-FILM-01 – Filme machen: Funktionskatalog

Funktionen nach den Vorbildern (StudioBinder, Celtx, Fountain-Spezifikation – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/film-studiobinder-celtx.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| FI-01 | Drehbuch im Fountain-Format mit deutschen Szenenköpfen, Seitenansicht | Fountain, Celtx | umgesetzt | Titelseite, Köpfe, Figuren, Rede, Übergänge erkannt | FountainTests, FilmStudio_Ui |
| FI-02 | Fountain-Datei öffnen und speichern | StudioBinder (Import Fountain) | umgesetzt | fremde Fountain-Datei geöffnet, altes Dokument lesbar | FilmSchnitt_Ui |
| FI-03 | Drehbuch als PDF im Filmsatz | Celtx, StudioBinder | umgesetzt | ohne typst ehrliche Meldung; vorhandene Datei bleibt unberührt | FilmStudio_Ui, T0813Korrektur2_Ui |
| FI-04 | Figuren und Orte aus dem Drehbuch in die Mappe | StudioBinder Auszug | umgesetzt | Beschreibung bleibt beim erneuten Übernehmen | FilmStudio_Ui |
| FI-05 | Shotliste: Einstellungen vorschlagen, Codes, Dauer, CSV | StudioBinder Shot List | umgesetzt | nur Szenen ohne Einstellungen, wiederholbar ohne Doppelung | FountainTests, ShotPlanTests |
| FI-06 | Drehbuchauszug mit Figuren, Orten, Länge | StudioBinder Breakdown | umgesetzt | Zählung und Längenschätzung | FountainTests |
| FI-07 | Material je Einstellung, Film rendern als MP4 mit Untertiteln, Abbrechen | – | umgesetzt | echter FFmpeg-Lauf, Abbrechen lässt keine Datei | FilmSchnitt_Ui |
| FI-08 | KI schreibt Drehbuch und Shotliste, Storyboard-Bild mit lokaler Bild-KI | – | umgesetzt | ein Rückgängig-Schritt; ohne Grafikkarte Warnung | FilmSchnitt_Ui, T0790_FluxBildKi_Ui |
| FI-09 | Übergabe in den Videoschnitt als Zeitleiste | – | umgesetzt | Klick öffnet dieselben Clips, Musik und Einstellungsmarken im Videoschnitt | FilmSchnitt_Ui |
| FI-10 | Drehplan (Stripboard) mit Drehtagen und Sortierung nach Ort, Tag/Nacht, Innen/Außen | StudioBinder Scheduling | offen | – | – |
| FI-11 | Tagesdispo (Call Sheet) mit Zeiten je Person und Ort | StudioBinder Call Sheets | offen | – | – |
| FI-12 | Elemente je Szene (Requisite, Kostüm, Effekt) und Budget | StudioBinder Breakdown | offen | – | – |
| FI-13 | Fassungen mit Revisionsfarben, Import aus Final Draft (.fdx) | Celtx, StudioBinder | offen | – | – |
