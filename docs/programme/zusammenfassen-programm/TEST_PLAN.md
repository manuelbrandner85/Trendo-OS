# Texte zusammenfassen – Testplan

Studio: Texte zusammenfassen (STUDIO-SUMMARY-01) · Bereich: KI & Automatik · Seite: `zusammenfassen-programm` · Stand: 0.9.154 (Stand 8272234)

11 Tests sprechen dieses Programm an.

- T-0725 Echtlauf Texte zusammenfassen: LibreOffice schreibt eine Meldung als PDF und als Word-Datei, Trendo liest beide über „Datei öffnen …“ ein
- T-0725 Texte zusammenfassen: „Datei öffnen …“ liest Word und PDF ein, Ablegen einer Textdatei; ein Scan-PDF ohne Text wird ehrlich gemeldet
- T-0828d Zusammenfassen: Export .md mit Überschrift (sonst „Zusammenfassung“), Kernsätzen, Stichwörtern und Wortzahl; .txt nur die Kernsätze
- T-0828d Zusammenfassen: Kernsätze sind wörtliche Sätze des Textes in Originalreihenfolge; der erste Satz (Thema) ist dabei
- T-0828d Zusammenfassen: Länge kurz/mittel/lang zeigt 3/5/8 Kernsätze; jede Umschaltung ist ein Rückgängig-Schritt
- T-0828d Zusammenfassen: Markdown-Datei öffnen ersetzt den Text in einem Rückgängig-Schritt, Überschrift bleibt; falsches Format und leere Datei werden gemeldet, Text bleibt
- T-0828d Zusammenfassen: Statuszeile und Ergebnis zeigen Wortzahl und Lesezeit (200 Wörter je Minute, aufgerundet)
- T-0828d Zusammenfassen: Stichwörter nennen das häufigste Fachwort, keine Füllwörter, höchstens acht
- T-0828d Zusammenfassen: eine Bilddatei auf das Textfeld ziehen wird abgelehnt (passende Formate genannt), der Text bleibt
- T-0828d Zusammenfassen: leerer Text zeigt den Hinweis statt Kernsätzen; Tippen ersetzt ihn sofort, Rückgängig holt ihn zurück
- Zusammenfassen: Beispiel zeigt Kernsätze, Länge umschalten ändert die Zahl, Getipptes kommt an, Export als Markdown
