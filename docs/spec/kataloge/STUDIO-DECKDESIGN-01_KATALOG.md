# STUDIO-DECKDESIGN-01 – Präsentationen gestalten: Funktionskatalog

Funktionen nach den Vorbildern (Gamma, Pitch, Beautiful.ai, PowerPoint Designer – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/praesentation-gestalten-gamma-beautiful.md`, Anforderungen `docs/nachbau/praesentation-gestalten/anforderungen.md`), Stand 12.12.2026.
Abgrenzung: „Trendo Präsentation“ (SYS-10) bearbeitet Folien von Hand; hier entsteht aus einer Gliederung ein gestaltetes Deck.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (DeckDesignTests = Kern, DeckDesign_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| DD-01 | Gliederung lesen (Folien, Punkte, Notizen, Bilder, feste Folienart) | Gamma | umgesetzt | Zeilen- und Einrückungsregeln | DeckDesignTests |
| DD-02 | Folienart je Inhalt automatisch (Titel, Abschnitt, Stichpunkte, Zwei Spalten, Bild + Text, Zitat, Kennzahlen, Zeitleiste) | PowerPoint Designer, Beautiful.ai | umgesetzt | Art je Beispielinhalt | DeckDesignTests |
| DD-03 | Gestaltungsregeln: höchstens 6 Punkte, lange Punkte teilen, Rest auf Fortsetzungsfolien | Beautiful.ai | umgesetzt | voller Text landet in den Notizen | DeckDesignTests |
| DD-04 | Design-Themen mit WCAG-Kontrastprüfung und „Kontrast reparieren“ | Beautiful.ai, WCAG | umgesetzt | Text ≥ 4,5 : 1, Titel ≥ 3 : 1 | DeckDesignTests, DeckDesign_Ui |
| DD-05 | Schrift passt sich an, nie unter 14 pt | Beautiful.ai | umgesetzt | Hinweis, wenn 14 pt nicht reicht | DeckDesignTests |
| DD-06 | Sprechernotizen, Redezeit je Folie, Startzeiten | Pitch | umgesetzt | Zeiten auf Gesamtzeit verteilt | DeckDesignTests |
| DD-07 | Export PPTX, PDF, Handzettel mit Notizen, Folienplan | PowerPoint | umgesetzt | Dateien lesbar, Seitenzahl | DeckDesignTests, DeckDesign_Ui |
| DD-08 | Folienart von Hand wählen; Gliederung aus offener Präsentation holen | PowerPoint Designer | umgesetzt | hin und zurück gleich | DeckDesignTests, DeckDesign_Ui |
| DD-09 | Weiterbearbeiten in „Trendo Präsentation“ | – | umgesetzt | Folien kommen dort an | DeckDesign_Ui |
| DD-10 | KI-Entwurf zu einem Thema über den lokalen KI-Kern | Gamma | umgesetzt | Vorschlag prüfbar (KI im Test ersetzt) | DeckDesign_Ui |
| DD-11 | Bilder zu den Folien suchen oder erzeugen | Gamma, Beautiful.ai | teilweise | nur eigene Dateien über „Bild:“ | – |
| DD-12 | Markenvorlage mit Logo auf jeder Folie | Beautiful.ai | offen | – | – |
| DD-13 | Freigabe-Link mit Zuschauer-Statistik | Pitch, Gamma | offen | – | – |
| DD-14 | Zusammenarbeit in Echtzeit | Pitch | offen | – | – |
