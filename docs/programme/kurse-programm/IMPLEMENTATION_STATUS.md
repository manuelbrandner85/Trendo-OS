# Kurse erstellen – Umsetzungsstand

Studio: Kurse erstellen (STUDIO-COURSE-01) · Bereich: Wissen & Lernen · Seite: `kurse-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| KU-01 | Kapitel und Lektionen anlegen, verschieben, löschen, Rückgängig | Implementiert | `T0779QuizKurse_Ui` |
| KU-02 | Bausteine Text, Überschrift, Liste, Hinweis | Implementiert | `T0779QuizKurse_Ui` |
| KU-03 | Bild-Baustein, eingebettet, nur echte Bilder (Inhalt geprüft, höchstens 15 MB), SVG bereinigt | Implementiert | `T0779GegenpruefungTests, T0798LernenRestTests` |
| KU-04 | Quiz einbinden (.tdoc aus „Quiz erstellen“ oder GIFT) | Implementiert | `T0779QuizKurse_Ui` |
| KU-05 | Lernsperre: Lektion mit Quiz erst nach Bestehen, Bestehensgrenze des Kurses | Implementiert | `T0779QuizKurseTests` |
| KU-06 | Kursansicht für Lernende mit Person, Lektion abschließen | Implementiert | `T0779QuizKurse_Ui` |
| KU-07 | Fortschritt je Person als CSV (Formeln entschärft) | Implementiert | `T0779QuizKurseTests, T0779GegenpruefungTests` |
| KU-08 | Kurs als eigenständige Webseite | Implementiert | `T0779QuizKurseTests, T0779_Fremd` |
| KU-09 | SCORM-1.2-Paket für Lernplattformen | Implementiert | `T0779QuizKurseTests` |
| KU-10 | Prüfen: leere Lektionen, fehlende Bilder, Quiz mit Fehlern | Implementiert | `T0779GegenpruefungTests` |
| KU-11 | KI schreibt eine Lektion (Vorschau, ein Rückgängig-Schritt, gesperrte Felder) | Implementiert | `T0779QuizKurse_Ui` |
| KU-12 | Video- und Audio-Baustein | Geplant | `–` |
| KU-13 | Interaktive Bausteine (Akkordeon, Reiter, Klappkarten, Prozess) | Geplant | `–` |
| KU-14 | Bausteine als eigene Vorlage speichern und wiederverwenden | Geplant | `–` |
| KU-15 | Ausgabe als cmi5, xAPI und SCORM 2004 | Geplant | `–` |

0 von 15 Funktionen getestet.
