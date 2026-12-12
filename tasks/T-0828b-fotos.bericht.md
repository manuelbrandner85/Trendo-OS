# T-0828b (V3, Teil 1): „Fotos verwalten“ als echte Fotoverwaltung

**Branch:** `claude/T-0828b-fotos` (von `claude/T-0828-etappe1`, Stand c78953d453, Version 0.9.144)
**Vorbild:** digiKam und Lightroom Classic (Bibliothek), nur das Bedienkonzept (Clean-Room). Analyse `docs/claude/vorbilder/fotos-digikam-lightroom.md`, Katalog `docs/spec/kataloge/STUDIO-PHOTOS-01_KATALOG.md`.
**Nicht angefasst:** `MainWindow.DesktopIcons.cs`, Versionsnummer, `installer/neuerungen`.

## Was neu ist

- **Vier Bereiche:** Bibliothek, Ähnliche, Karte, Einsortieren. Das bisherige Programm (Probelauf, Doppelte, Umbenennen, Kopieren/Verschieben, Rückgängig, Liste exportieren) liegt vollständig unter „Einsortieren“.
- **Bibliothek:** links Ordnerbaum, Alben, Favoriten und Zeitachse; in der Mitte das Vorschau-Raster mit Größenregler; rechts Bewertung, Schlagwörter, Alben, Aufnahmedaten und Aktionen. Es entstehen nur die sichtbaren Kacheln, Vorschaubilder laden im Hintergrund.
- **Auswahl und Tastatur:** Klick, Strg, Umschalt, Pfeile, Strg+A; 0–5 Sterne, 6–9 Farbe, X ablehnen, Enter Lupe, Entf Papierkorb (mit Rückfrage), Strg+Z.
- **Lupe:** Zoom, Verschieben, Einpassen, 100 %, vor und zurück.
- **Filter:** Text, Sterne, Farbe, Kamera, Zeitraum, „Mit Ort“; einzeln und zusammen.
- **Bewertung als XMP-Seitendatei** (`foto.jpg.xmp`): Das Foto bleibt byte-gleich. Fremde Angaben in der Seitendatei bleiben erhalten, eine beschädigte Seitendatei wird gemeldet und nicht überschrieben.
- **Ähnliche Fotos:** Fingerabdruck aus Helligkeitsverlauf, Farbe und Seitenverhältnis, Regler streng/locker, Vorschlag zum Behalten. Gelöscht wird nichts von selbst.
- **Karte:** Fotos mit GPS nach Stellen, Klick zeigt die Fotos dort, dazu „Fotos im Umkreis von 2 km“.
- **Einsortieren:** Seitendatei, Schlagwörter und Alben folgen dem Foto, auch beim Rückgängig.
- Die Fläche meldet sich über `WorkSurface`; die Ausnahme in `T0828aErkenner_Ui` ist entfernt.
- **Papierkorb über Claude:** Der neue Knopf `fv-trash-yes` steht in der Zustimmungsliste, die Karte nennt das Foto. Ein Test prüft Nein und Ja über die Brücke.

## Tests

- **Kern, gezielt:** 446 bestanden, 0 Fehler (neu: 15 Tests in `T0828bFotosTests` für EXIF, XMP, Fingerabdruck, Filter, Einsortieren; dazu Wächter für Plattenaktionen, Rechte, Fotoalbum, Katalog).
- **Oberfläche, gezielt (26 Testklassen, Kopflos):** 157 bestanden, 0 Fehler, 2 übersprungen (23 Minuten). Neu sind 22 Tests in `T0828bFotosUiTests`. Die zwei übersprungenen sind vorhandene Echtläufe, die eine Bild-KI beziehungsweise YOLOX voraussetzen.
- **Kein Volltest** (laut Auftrag).
- **Release-Build:** 0 Fehler, 216 Warnungen. Der Ausgangsstand hat ebenfalls 216, Datei für Datei dieselben; keine neue Warnung.
- Alle Tests arbeiten mit selbst erzeugten Bildern in eigenen Temp-Ordnern.

## Messung mit 2.000 erzeugten Bildern (1600 × 1200, JPEG)

Kopflos mit echter Zeichenfläche (Skia), Release-Build, ein Lauf. Auf dem Rechner liefen gleichzeitig andere Builds und Tests. Die Dateien waren frisch erzeugt und lagen damit wahrscheinlich im Zwischenspeicher von Windows; von einer kalten Platte dauert das erste Öffnen vermutlich länger.

| Schritt | Zeit |
|---|---|
| Erstes Öffnen bis zum Raster (alle 2.000 einlesen) | 4.096 ms |
| … bis alle sichtbaren Vorschaubilder da sind (22 Kacheln) | 4.102 ms |
| Neu einlesen mit Verzeichnis und 2.000 Seitendateien | 1.013 ms |
| Rollen, 200 Sprünge durch alle Fotos | Mitte 1,2 ms, 95 % unter 4,8 ms, längster 9,4 ms |
| Filtern nach Kamera | 4,9 ms |
| Alle 2.000 auswählen | 123 ms |
| 2.000 Seitendateien schreiben | 5.478 ms |
| Ähnliche in 2.000 Fotos suchen | 1.205 ms |
| Vorschauspeicher am Ende | 125 MB |

Die Rollzeiten sind Rechenzeiten für das Anordnen der Kacheln, keine gemessene Bildrate auf einem Monitor.

## Ansicht geprüft

Breite 1280 und 900 mit Beispielfotos gezeichnet und angesehen: Startseite, Bibliothek, Auswahl, Bewertung, Lupe, Ähnliche, Karte, Einsortieren. Behoben wurden dabei: abgeschnittene Sterne in der Stufe „Einfach“, nicht überall klickbare Baumzeilen, schwacher Kontrast der Anzahl auf Gold, ein doppelter Knopf „Ordner hinzufügen …“ und falsche Gruppen bei ähnlichen Fotos. Die Bilder sind nicht committet. Das Fenster mit Breite 900 wird von der Programmhülle auf ihre Mindestbreite gebracht (Bild 960 breit).

## Offen

- **Gesichter (FO-12):** Im Projekt gibt es kein Gesichtsmodell, ein neues war nicht erlaubt. Nicht gebaut.
- **HEIC und RAW:** HEIC wird gelistet, zeigt aber nur einen Platzhalter. RAW-Dateien werden nicht gelistet.
- **Karte:** Ohne eingerichtetes Kartenbild stehen die Stellen auf einem Gradnetz. Das Kartenbild richtet man in „Karten & Touren“ ein.
- **Datum:** „Einsortieren“ nimmt wie bisher das erste Datum im EXIF-Block, die Bibliothek den Aufnahmezeitpunkt. Bei bearbeiteten Fotos kann das abweichen.
- **Fotoalbum („Medien“):** Wird dort ein Foto gelöscht, bleibt die Seitendatei liegen.
- **Nicht geprüft:** am echten Monitor, mit einem Screenreader und mit echten Kameradateien (alle Testbilder sind erzeugt). Kein Volltest.

## Sprachwahl

C#. Rust wurde nicht eingesetzt: Rollen und Filtern liegen im einstelligen Millisekundenbereich, das Dekodieren macht Skia schon nativ.
