# Aus Fotos – Testergebnisse

Studio: Gegenstände einscannen (SPEC-09) · Bereich: 3D & Spiele · Seite: `scan3d` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 30 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Open3D-Oberfläche: ohne Einrichtung Knopf; Glätten ersetzt das Modell mit Rückgängig; Fehler von Open3D wird gemeldet, Modell bleibt | ✓ bestanden |
| S4 Scannen: Aufnahme-Assistent vor der Rechnung; nach der Rechnung Abdeckungsscheibe mit Prozent und Lücken aus den Kamerapositionen | ✓ bestanden |
| SPEC-09 F10: Skalieren | ✓ bestanden |
| SPEC-09 F11: Zentrieren | ✓ bestanden |
| SPEC-09 F12: Zuschneiden | ✓ bestanden |
| SPEC-09 F13: Boden finden | ✓ bestanden |
| SPEC-09 F14: Boden entfernen | ✓ bestanden |
| SPEC-09 F15: Scans vergleichen | ✓ bestanden |
| SPEC-09 F16: Volumen | ✓ bestanden |
| SPEC-09 F17: XYZ speichern | ✓ bestanden |
| SPEC-09 F18: Punktdichte | ✓ bestanden |
| SPEC-09 F19: Drehen | ✓ bestanden |
| SPEC-09 F20: Zusammenführen | ✓ bestanden |
| SPEC-09 Foto: COLMAP-Plan ohne Grafikkarte, Video nutzt FFmpeg und die Reihe | ✓ bestanden |
| SPEC-09 Foto: Fläche aus PLY, Hülle aus Punkten, Binärformat, Quadrat, Linie | ✓ bestanden |
| SPEC-09 Foto: Lauf schreibt OBJ fürs 3D-Studio, Abbruch bei Fehler und ohne Kameramodell | ✓ bestanden |
| SPEC-09 Foto: Meshroom bekommt Eingabe und Ausgabe, Arbeitsordner liegt beim Programm | ✓ bestanden |
| SPEC-09 Foto: Ordner listet Bilder, zu wenige Fotos werden abgelehnt | ✓ bestanden |
| SPEC-09 Katalog: COLMAP als geprüftes Windows-ZIP, Meshroom nur über die offizielle Seite | ✓ bestanden |
| SPEC-09 Scan: Beschneiden (unten weg), kleine Reste entfernen (größtes Teil bleibt), Löcher schließen (offener Würfel wird dicht), echte Größe direkt und über einen bekannten Gegenstand | ✓ bestanden |
| SPEC-09 Scan: Kameras als Marker, beschneiden, Reste entfernen, Löcher schließen, echte Größe direkt und über Kreditkarte, Rückgängig; gute Fotos auswählen und als Kopie verwenden; Texturqualität wählbar | ✓ bestanden |
| SPEC-09 Scan: Kameras aus COLMAP (images.txt und images.bin) – Kameramitte C = −Rᵀt, in die Lage des Modells umgerechnet und gespeichert; Meshroom cameras.sfm | ✓ bestanden |
| SPEC-09 Scan: gute Fotos auswählen – wahrscheinlich unscharfe (wenig Bilddetails) und doppelte werden aussortiert; Meshroom bekommt die gewählte Texturgröße | ✓ bestanden |
| SPEC-09 UI: Beispielraum – Maus dreht und zoomt, Störpunkte/Boden entfernen als Schritte, Schritt wieder entfernen, Rückgängig | ✓ bestanden |
| SPEC-09 UI: Messen – zwei Punkte anklicken zeigt den Abstand; eigene Datei laden, Einheit umrechnen, Analyse, Export PLY/XYZ/Bericht | ✓ bestanden |
| SPEC-09 UI: Rechnung zeigt den Fortschritt und öffnet das Modell im 3D-Studio | ✓ bestanden |
| SPEC-09 UI: Video ohne FFmpeg fragt, bevor etwas installiert wird | ✓ bestanden |
| SPEC-09 UI: ohne Fotos keine Installation, mit Fotos fragt Trendo vor COLMAP | ✓ bestanden |
| SPEC-09: Punktwolke aus PLY (ASCII/binär), XYZ, OBJ; ausdünnen, Ausreißer, PLY speichern | ✓ bestanden |
| Scan-Arbeitsplatz (Runde 7): Fotos einlesen mit Prüfung und Vorschau, Schritte der Rechnung mit Fortschritt, Modell in 3D drehen, Export als OBJ, STL und GLB | ✓ bestanden |
| T-0749 Echtlauf: Fotos → COLMAP → Netz im Scan-Arbeitsplatz → OBJ/STL/GLB | übersprungen |
| T-0749 Echtlauf: „Stopp“ beendet COLMAP sofort, es bleibt kein Prozess und kein halbes Modell | übersprungen |
