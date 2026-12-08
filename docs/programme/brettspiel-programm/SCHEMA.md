# Daten von „Brettspiele entwerfen“

Gelesen wird mit `Brettspiel.Lesen`. Der Leser prüft Grenzen, Farben, Verweise und Anzahl. Eine kaputte Datei wird abgelehnt und nie leer geöffnet. Alle Maße in Millimetern, Nullpunkt oben links.

## Dokument (`.tdoc`)
| Teil | Inhalt |
|---|---|
| Plan | Breite, Höhe, Raster (`quadrat`, `hex`, `ohne`), Feldmaß, Felder (Lage, Nummer auf der Strecke, Text, Farbe, Wirkung, Wert), Wege |
| Serien | Form (`rechteck`, `hex`, `rund`), Maß, Farben, Spalten, Karten (Anzahl und Werte), Vorlage aus Text, Symbol und Fläche; `{Spalte}` holt den Wert der Karte |
| Symbole | Name und Umriss aus SVG, auf 100 × 100 eingepasst |
| Regelheft | Kapitel mit Art, Titel und Text |
| Regeln | Würfel, Ende, genaues Ziel, Schlagen, noch einmal, Ereigniskarten, freie Regeln (nicht simuliert) |
| Partie | Namen, Saat und Züge. Der Stand entsteht immer durch Nachspielen |
| Druck, Schachtel, Teil, Frage | Einstellungen der übrigen Ansichten |
| Notiz | privat, geht nicht an die KI und in keinen Export |

## Kartentabelle (CSV)
Semikolon, UTF-8 mit BOM, erste Zeile Spaltennamen. `Anzahl` sagt, wie oft die Karte gedruckt wird. `Wirkung` (`vor`, `zurueck`, `punkte`, `aussetzen`, `nochmal`, `karte`) und `Wert` gelten in Testpartie und Simulation. Eine eingelesene Tabelle wird immer eine neue Serie.
