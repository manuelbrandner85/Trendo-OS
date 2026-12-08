# Brettspiele entwerfen – Umsetzungsstand

Studio: Brettspiele entwerfen (STUDIO-BOARDGAME-01) · Bereich: 3D & Spiele · Seite: `brettspiel-programm` · Stand: 0.9.140 (Stand 921ab90)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| BG-01 | Spielplan in Millimetern mit Quadrat- oder Sechseckraster oder frei, Felder, Wege, Laufstrecke | Implementiert | `T0824c_Brett, T0824cBrett_Ui` |
| BG-02 | Feldwirkungen: vor, zurück, Punkte, aussetzen, noch einmal, Karte | Implementiert | `T0824c_Brett` |
| BG-03 | Karten, Plättchen und Marker aus Vorlage und Tabelle, Anzahl je Zeile | Implementiert | `T0824c_Brett` |
| BG-04 | CSV hinein als neue Serie und hinaus | Implementiert | `T0824c_Brett, T0824cBrett_Ui` |
| BG-05 | 15 eigene Symbole, dazu SVG-Dateien mit Flächen | Implementiert | `T0824c_Brett` |
| BG-06 | Regelheft mit Prüfung auf Ziel, Aufbau, Zug, Ende, Gleichstand und fehlendes Material | Implementiert | `T0824c_Brett, T0824cBrett_Ui` |
| BG-07 | Würfel (2W6+1, beste drei, eigene Seiten) exakt gezählt | Implementiert | `T0824c_Brett` |
| BG-08 | Beutel und Stapel mit und ohne Zurücklegen | Implementiert | `T0824c_Brett` |
| BG-09 | Testpartie für bis zu 8 Personen an einem PC, verdeckte Hand, Zugprotokoll, Zug zurück | Implementiert | `T0824c_Brett, T0824cBrett_Ui` |
| BG-10 | Simulation mit fester Saat: Siegchance je Platz mit 95-%-Bereich, Dauer mit Streuung; nicht Simulierbares wird genannt | Implementiert | `T0824c_Brett` |
| BG-11 | Druckbogen A4 oder A3 mit Beschnitt, Schnittmarken, 100-mm-Linie und Rückseiten für beide Duplexarten | Implementiert | `T0824c_Brett` |
| BG-12 | Spielplan auf Blättern zum Zusammenkleben oder in einem Stück mit Endformat | Implementiert | `T0824c_Brett` |
| BG-13 | Schachtel nach Maß: Boden mit Deckel oder Kartenschachtel, Maß aus der Serie | Implementiert | `T0824c_Brett` |
| BG-14 | 3D-Teile: Kegel, Turm, Marker, Standfuß, Sortiereinsatz als STL und 3MF, Übergabe an 3D-Druck | Implementiert | `T0824c_Brett, T0824cBrett_Ui` |
| BG-15 | KI schreibt eine neue Kartenserie, ändert nichts Vorhandenes, sieht keine Notiz und keine Namen | Implementiert | `T0824cBrett_Ui` |

0 von 15 Funktionen getestet.
