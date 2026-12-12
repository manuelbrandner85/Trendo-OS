# Vorbild-Analyse Texte zusammenfassen: QuillBot Summarizer, SMMRY, Scribbr-Vergleich (Clean-Room)

- Programme: „Texte zusammenfassen“
- Vorbilder: QuillBot Summarizer (Modi Absatz/Stichpunkte, Längenregler, Schwerpunkt-Stichwörter, Datei-Upload in der Bezahlstufe), SMMRY (rein auswählende Zusammenfassung), Testberichte zu Zusammenfassungs-Werkzeugen (Scribbr)
- Werkzeug: Funktionsumfang aus öffentlicher Hilfe, Produktseiten und Testberichten; kein fremder Code, keine fremden Texte. Quellen: https://help.quillbot.com/hc/en-us/articles/35699927701527-What-summarization-modes-are-available-in-QuillBot-Summarizer, https://help.quillbot.com/hc/en-us/articles/35700192454551-How-can-I-adjust-the-length-of-my-summary-in-QuillBot, https://quillbot.com/summarize, https://www.scribbr.com/ai-tools/best-summarizer/ (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-SUMMARY-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Text einfügen, die wichtigsten Sätze erscheinen sofort – in der Reihenfolge des Originals, ohne Internet (auswählendes Verfahren)
- ✓ Länge in drei Stufen (kurz 3, mittel 5, lang 8 Sätze), jede Umstellung ist ein Rückgängig-Schritt
- ✓ Stichwörter ohne Füllwörter, Wortzahl und Lesezeit des Originals
- ✓ Dateien öffnen oder ablegen: PDF, Word, OpenDocument, Text, Markdown; Scan-PDF ohne Textebene und fremde Formate werden ehrlich gemeldet, der Text bleibt
- ✓ Export als Markdown (Überschrift, Kernsätze, Stichwörter) und als reine Kernsätze (.txt)
- ◐ Frei formulierte Zusammenfassung in eigenen Worten: nur über „Mit Claude ausführlicher“ (eigener Claude-Zugang), lokal nicht; ohne eigenen Test
- ✗ Wahl zwischen Absatz und Stichpunkten, stufenloser Längenregler
- ✗ Schwerpunkt-Stichwörter vorgeben, die die Auswahl lenken
- ✗ Herkunft je Kernsatz: Stelle im Original markieren
- ✗ Mehrere Dokumente gemeinsam zusammenfassen; Webseite oder Tonaufnahme direkt zusammenfassen
- ✗ Fragen an den Text stellen (mit Antwort und Fundstelle)

## Bedienkonzept
Links das große Textfeld (Überschrift darüber), rechts die Karte „Das Wichtigste“ mit Kernsätzen, Stichwörtern und Lesezeit – sie folgt beim Tippen sofort. Menüband: Datei (öffnen), Länge (kurz/mittel/lang), Claude. Statuszeile: Wörter, Lesezeit, Zahl der Kernsätze. Damit entspricht der Aufbau dem Zweispalter der Vorbilder (Eingabe links, Ergebnis rechts).

## Nächste Schritte
1. Ausgabeform Absatz oder Stichpunkte und Längenregler in Prozent
2. Herkunft je Kernsatz: Klick markiert die Stelle im Original; Schwerpunkt-Stichwörter
3. Lokale, frei formulierende Zusammenfassung mit der lokalen KI (Ollama) inkl. Prüfung, dass nichts Neues behauptet wird
4. Mehrere Dateien und Webseiten (über „Sicher recherchieren“) zusammen zusammenfassen; Fragen an den Text
