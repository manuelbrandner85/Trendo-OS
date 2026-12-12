# Dokumentation schreiben – Umsetzungsstand

Studio: Dokumentation schreiben (STUDIO-DOCS-01) · Bereich: Entwickeln · Seite: `doku-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| DK-01 | Seitenbaum: anlegen, verschieben, einrücken, entfernen | Implementiert | `T0825cDoku_Ui` |
| DK-02 | Markdown-Editor mit Vorschau, Getipptes bleibt beim Wechsel und Schließen | Implementiert | `T0825cDoku_Ui` |
| DK-03 | Code mit Farben, Hinweise, Tabellen, Listen, Bilder, Querverweise | Implementiert | `T0825cDokuTests` |
| DK-04 | Versionen einfrieren, alte Versionen bleiben lesbar | Implementiert | `T0825cDokuTests` |
| DK-05 | Gerüst aus C#, Python und JavaScript, ohne zu bauen | Implementiert | `T0825cDokuTests` |
| DK-06 | Prüfung: tote Verweise, fehlende Bilder, leere Seiten, übersprungene Überschriften, lange Sätze | Implementiert | `T0825cDokuTests` |
| DK-07 | Webseite mit Suche ohne Internet, hell und dunkel, Handy | Implementiert | `reports/T-0825c/logs/doku-browser.txt` |
| DK-08 | Handbuch als PDF mit Inhalt und Seitenzahlen | Implementiert | `T0825cDokuTests` |
| DK-09 | Markdown für GitHub mit Startseite und Hinweisen | Implementiert | `T0825cDokuTests` |
| DK-10 | MkDocs-Ordner einlesen und ausgeben | Implementiert | `T0825cDokuTests` |
| DK-11 | Fremdes Markdown, HTML und `mkdocs.yml` bleiben wirkungslos | Implementiert | `T0825cDokuTests` |
| DK-12 | Lokale KI legt Seiten nach Ja an, Claude baut mit; Einlesen, Bilder, Freigabe und alte Versionen nur die Person | Implementiert | `T0825cDoku_Ui` |
| DK-13 | Gemeinsam schreiben, Kommentare, Übersetzungen, Veröffentlichen | Geplant | `–` |

0 von 13 Funktionen getestet.
