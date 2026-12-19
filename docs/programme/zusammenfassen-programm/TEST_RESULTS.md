# Texte zusammenfassen – Testergebnisse

Studio: Texte zusammenfassen (STUDIO-SUMMARY-01) · Bereich: KI & Automatik · Seite: `zusammenfassen-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 10 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0725 Echtlauf Texte zusammenfassen: LibreOffice schreibt eine Meldung als PDF und als Word-Datei, Trendo liest beide über „Datei öffnen …“ ein | übersprungen |
| T-0725 Texte zusammenfassen: „Datei öffnen …“ liest Word und PDF ein, Ablegen einer Textdatei; ein Scan-PDF ohne Text wird ehrlich gemeldet | ✓ bestanden |
| T-0828d Zusammenfassen: Export .md mit Überschrift (sonst „Zusammenfassung“), Kernsätzen, Stichwörtern und Wortzahl; .txt nur die Kernsätze | ✓ bestanden |
| T-0828d Zusammenfassen: Kernsätze sind wörtliche Sätze des Textes in Originalreihenfolge; der erste Satz (Thema) ist dabei | ✓ bestanden |
| T-0828d Zusammenfassen: Länge kurz/mittel/lang zeigt 3/5/8 Kernsätze; jede Umschaltung ist ein Rückgängig-Schritt | ✓ bestanden |
| T-0828d Zusammenfassen: Markdown-Datei öffnen ersetzt den Text in einem Rückgängig-Schritt, Überschrift bleibt; falsches Format und leere Datei werden gemeldet, Text bleibt | ✓ bestanden |
| T-0828d Zusammenfassen: Statuszeile und Ergebnis zeigen Wortzahl und Lesezeit (200 Wörter je Minute, aufgerundet) | ✓ bestanden |
| T-0828d Zusammenfassen: Stichwörter nennen das häufigste Fachwort, keine Füllwörter, höchstens acht | ✓ bestanden |
| T-0828d Zusammenfassen: eine Bilddatei auf das Textfeld ziehen wird abgelehnt (passende Formate genannt), der Text bleibt | ✓ bestanden |
| T-0828d Zusammenfassen: leerer Text zeigt den Hinweis statt Kernsätzen; Tippen ersetzt ihn sofort, Rückgängig holt ihn zurück | ✓ bestanden |
| Zusammenfassen: Beispiel zeigt Kernsätze, Länge umschalten ändert die Zahl, Getipptes kommt an, Export als Markdown | ✓ bestanden |
