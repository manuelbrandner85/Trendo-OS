# Podcast aufnehmen – Umsetzungsstand

Studio: Podcast aufnehmen (STUDIO-PODCAST-01) · Bereich: Kreativ & Medien · Seite: `podcast-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| PC-01 | Aufnahme über das Mikrofon, eine Spur je Person, ohne Mikrofon ehrlicher Hinweis | Implementiert | `T0697ComicPodcast_Ui` |
| PC-02 | Aufnahmen laden und Formate über FFmpeg umwandeln | In Arbeit | `–` |
| PC-03 | Stelle markieren und aus allen Spuren löschen, Kapitel rücken mit | Implementiert | `T0697ComicPodcast_Ui, T0697ComicPodcastTests` |
| PC-04 | Pausen kürzen | Implementiert | `T0697ComicPodcastTests, T0697ComicPodcast_Ui` |
| PC-05 | Kapitel an der Marke, Liste mit Feldern in „Einfach“ | Implementiert | `KreativKitsTests, DesignPaket4_Ui` |
| PC-06 | Intro/Outro, Mischen, Lautheit −16 LUFS, MP3 mit Kapiteln und Tags | Implementiert | `T0697ComicPodcast_Ui, T0697ComicPodcastTests` |
| PC-07 | Shownotes und Kapiteldatei | Implementiert | `KreativStudios_Ui, KreativKitsTests` |
| PC-08 | RSS-Feed nur mit Aufnahme und https | Implementiert | `KreativStudios_Ui, KreativKitsTests` |
| PC-09 | Fehlendes FFmpeg verständlich melden | Implementiert | `T0681_Ui` |
| PC-10 | Schnitt als WAV ohne Lautheit | In Arbeit | `–` |
| PC-11 | Transkript (lokal) und Schneiden im Text | Geplant | `–` |
| PC-12 | Rauschminderung und Pegelangleich je Spur, Musik unter Sprache absenken | Geplant | `–` |
| PC-13 | Gäste aus der Ferne mit getrennten Spuren | Geplant | `–` |
| PC-14 | Clips für soziale Netze, Video-Podcast | Geplant | `–` |

0 von 14 Funktionen getestet.
