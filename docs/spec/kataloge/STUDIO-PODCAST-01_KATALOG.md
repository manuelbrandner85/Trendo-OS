# STUDIO-PODCAST-01 – Podcast aufnehmen: Funktionskatalog

Funktionen nach den Vorbildern (Hindenburg PRO, Riverside, Auphonic – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/podcast-hindenburg-riverside.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| PC-01 | Aufnahme über das Mikrofon, eine Spur je Person, ohne Mikrofon ehrlicher Hinweis | Hindenburg, Riverside | umgesetzt | zwei Spuren (Mikrofon im Test durch WAV ersetzt), ohne Ersatz keine Spur | T0697ComicPodcast_Ui |
| PC-02 | Aufnahmen laden und Formate über FFmpeg umwandeln | Hindenburg Import | teilweise | Laden im Code; Umwandeln von M4A/OGG/FLAC ohne eigenen Test | – |
| PC-03 | Stelle markieren und aus allen Spuren löschen, Kapitel rücken mit | Hindenburg Schnitt | umgesetzt | Kapitel rückt nach dem Löschen | T0697ComicPodcast_Ui, T0697ComicPodcastTests |
| PC-04 | Pausen kürzen | Descript/Hindenburg | umgesetzt | Pausen gefunden und gekürzt | T0697ComicPodcastTests, T0697ComicPodcast_Ui |
| PC-05 | Kapitel an der Marke, Liste mit Feldern in „Einfach“ | Hindenburg Chapters | umgesetzt | Kapitel lesen und prüfen; Liste mit „+ Kapitel“ | KreativKitsTests, DesignPaket4_Ui |
| PC-06 | Intro/Outro, Mischen, Lautheit −16 LUFS, MP3 mit Kapiteln und Tags | Auphonic, Hindenburg | umgesetzt | ffprobe: Dauer, −16 LUFS ±1, Kapitel, Tags | T0697ComicPodcast_Ui, T0697ComicPodcastTests |
| PC-07 | Shownotes und Kapiteldatei | Auphonic | umgesetzt | Shownotes und FFMETADATA mit Enden | KreativStudios_Ui, KreativKitsTests |
| PC-08 | RSS-Feed nur mit Aufnahme und https | Podcast-Hoster | umgesetzt | Feed ohne https abgelehnt | KreativStudios_Ui, KreativKitsTests |
| PC-09 | Fehlendes FFmpeg verständlich melden | – | umgesetzt | Meldung nennt den Einrichten-Weg | T0681_Ui |
| PC-10 | Schnitt als WAV ohne Lautheit | – | teilweise | im Code, ohne eigenen Test | – |
| PC-11 | Transkript (lokal) und Schneiden im Text | Riverside, Hindenburg | offen | – | – |
| PC-12 | Rauschminderung und Pegelangleich je Spur, Musik unter Sprache absenken | Hindenburg Auto Level | offen | – | – |
| PC-13 | Gäste aus der Ferne mit getrennten Spuren | Riverside | offen | – | – |
| PC-14 | Clips für soziale Netze, Video-Podcast | Riverside Magic Clips | offen | – | – |
