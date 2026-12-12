# STUDIO-COURSE-01 – Kurse erstellen: Funktionskatalog

Funktionen nach dem Vorbild Articulate Rise 360 (nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/kurse-rise360.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| KU-01 | Kapitel und Lektionen anlegen, verschieben, löschen, Rückgängig | Rise 360 Gliederung | umgesetzt | leere Vorlage → Kapitel, Lektion, Rechtsklick | T0779QuizKurse_Ui |
| KU-02 | Bausteine Text, Überschrift, Liste, Hinweis | Rise 360 Blocks | umgesetzt | Bausteine erscheinen in der Lektion und im Export | T0779QuizKurse_Ui |
| KU-03 | Bild-Baustein, eingebettet, nur echte Bilder (Inhalt geprüft, höchstens 15 MB), SVG bereinigt | Rise 360 Image Block | umgesetzt | falsche Inhalte sind Fehler und fehlen im Export | T0779GegenpruefungTests, T0798LernenRestTests |
| KU-04 | Quiz einbinden (.tdoc aus „Quiz erstellen“ oder GIFT) | Rise 360 Quiz Lesson | umgesetzt | Quiz-Datei per Ziehen, Quiz in der Kursansicht spielbar | T0779QuizKurse_Ui |
| KU-05 | Lernsperre: Lektion mit Quiz erst nach Bestehen, Bestehensgrenze des Kurses | Rise 360 Continue Block | umgesetzt | Reihenfolge und Freischaltung im Kern | T0779QuizKurseTests |
| KU-06 | Kursansicht für Lernende mit Person, Lektion abschließen | Rise 360 Preview | umgesetzt | Person wählen, Quiz spielen, abschließen | T0779QuizKurse_Ui |
| KU-07 | Fortschritt je Person als CSV (Formeln entschärft) | LMS-Bericht | umgesetzt | CSV entschärft =,+,-,@, Tab, CR | T0779QuizKurseTests, T0779GegenpruefungTests |
| KU-08 | Kurs als eigenständige Webseite | Rise 360 Web-Export | umgesetzt | Chrome spielt den Kurs durch (Fremdprüfung) | T0779QuizKurseTests, T0779_Fremd |
| KU-09 | SCORM-1.2-Paket für Lernplattformen | Rise 360 LMS-Export | umgesetzt | Manifest, SCO, Bestehensgrenze, keine lokalen Pfade | T0779QuizKurseTests |
| KU-10 | Prüfen: leere Lektionen, fehlende Bilder, Quiz mit Fehlern | – | umgesetzt | Prüfung meldet, Ausgabe nur ohne Fehler | T0779GegenpruefungTests |
| KU-11 | KI schreibt eine Lektion (Vorschau, ein Rückgängig-Schritt, gesperrte Felder) | – | umgesetzt | Lektion mit Überschrift, Liste, Merksatz; Bildpfade abgelehnt | T0779QuizKurse_Ui |
| KU-12 | Video- und Audio-Baustein | Rise 360 Multimedia | offen | – | – |
| KU-13 | Interaktive Bausteine (Akkordeon, Reiter, Klappkarten, Prozess) | Rise 360 Interactive | offen | – | – |
| KU-14 | Bausteine als eigene Vorlage speichern und wiederverwenden | Rise 360 Block Templates | offen | – | – |
| KU-15 | Ausgabe als cmi5, xAPI und SCORM 2004 | Rise 360 LMS-Export | offen | – | – |
