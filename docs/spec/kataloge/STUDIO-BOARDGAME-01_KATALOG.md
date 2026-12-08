# STUDIO-BOARDGAME-01 – Brettspiele entwerfen: Funktionskatalog

Funktionen nach den Vorbildern (nanDECK, Component.Studio, Tabletop-Werkzeuge – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/brettspiel-nandeck-componentstudio.md`), Stand 08.12.2026.
Abgrenzung: „Pixel-Spiele“ und die Engine-Studios machen Computerspiele. Hier entsteht ein Spiel zum Anfassen.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824c_Brett = Kern, T0824cBrett_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| BG-01 | Spielplan in Millimetern mit Quadrat- oder Sechseckraster oder frei, Felder, Wege, Laufstrecke | nanDECK | umgesetzt | Zellen liegen im Plan, Strecke lückenlos; Klick, Ziehen, Pfeile, Enter, Entf | T0824c_Brett, T0824cBrett_Ui |
| BG-02 | Feldwirkungen: vor, zurück, Punkte, aussetzen, noch einmal, Karte | – | umgesetzt | Partie nachgespielt | T0824c_Brett |
| BG-03 | Karten, Plättchen und Marker aus Vorlage und Tabelle, Anzahl je Zeile | nanDECK, Component.Studio | umgesetzt | Platzhalter eingesetzt, zu langer Text gemeldet | T0824c_Brett |
| BG-04 | CSV hinein als neue Serie und hinaus | nanDECK, Component.Studio | umgesetzt | hin und zurück gleich, falsche Zeilen gemeldet, Formeln entschärft | T0824c_Brett, T0824cBrett_Ui |
| BG-05 | 15 eigene Symbole, dazu SVG-Dateien mit Flächen | nanDECK | umgesetzt | DTD, kaputte, tiefe und übergroße Dateien abgelehnt | T0824c_Brett |
| BG-06 | Regelheft mit Prüfung auf Ziel, Aufbau, Zug, Ende, Gleichstand und fehlendes Material | – | umgesetzt | fehlendes Kapitel wird genannt; Text bleibt beim Wechseln | T0824c_Brett, T0824cBrett_Ui |
| BG-07 | Würfel (2W6+1, beste drei, eigene Seiten) exakt gezählt | – | umgesetzt | 7/12, 21/1296, 15869/1296 getrennt nachgerechnet | T0824c_Brett |
| BG-08 | Beutel und Stapel mit und ohne Zurücklegen | – | umgesetzt | 3903/9139, 70/210 und 0,3483 getrennt nachgerechnet | T0824c_Brett |
| BG-09 | Testpartie für bis zu 8 Personen an einem PC, verdeckte Hand, Zugprotokoll, Zug zurück | Tabletop-Werkzeuge | umgesetzt | Partie bis zum Ende gespielt, Zug zurück ergibt denselben Stand | T0824c_Brett, T0824cBrett_Ui |
| BG-10 | Simulation mit fester Saat: Siegchance je Platz mit 95-%-Bereich, Dauer mit Streuung; nicht Simulierbares wird genannt | – | umgesetzt | drei Rennen gegen exakt gerechnete Werte | T0824c_Brett |
| BG-11 | Druckbogen A4 oder A3 mit Beschnitt, Schnittmarken, 100-mm-Linie und Rückseiten für beide Duplexarten | nanDECK | umgesetzt | Maße im PDF auf 0,02 mm, Rückseite deckungsgleich; pypdf misst 100,00 mm | T0824c_Brett |
| BG-12 | Spielplan auf Blättern zum Zusammenkleben oder in einem Stück mit Endformat | nanDECK | umgesetzt | Kacheln ohne Lücke, Endformat 277 × 190 mm | T0824c_Brett |
| BG-13 | Schachtel nach Maß: Boden mit Deckel oder Kartenschachtel, Maß aus der Serie | – | umgesetzt | Deckel innen 1 mm größer als Boden außen | T0824c_Brett |
| BG-14 | 3D-Teile: Kegel, Turm, Marker, Standfuß, Sortiereinsatz als STL und 3MF, Übergabe an 3D-Druck | – | umgesetzt | geschlossen, Maß und Volumen; STL und 3MF mit getrenntem Leser geprüft | T0824c_Brett, T0824cBrett_Ui |
| BG-15 | KI schreibt eine neue Kartenserie, ändert nichts Vorhandenes, sieht keine Notiz und keine Namen | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Echtlauf mit lokaler KI | T0824cBrett_Ui |
