# Fotos verwalten – Umsetzungsstand

Studio: Fotos verwalten (STUDIO-PHOTOS-01) · Bereich: Kreativ & Medien · Seite: `fotos-verwalten-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| FO-01 | Aufnahmedatum aus EXIF, sonst Dateidatum | Implementiert | `PhotoAlbumTests, Sys02_Alltag` |
| FO-02 | Einsortieren in Jahr/Monat, Jahr oder Jahr/Tag | Implementiert | `KreativKits2Tests, KreativStudios2_Ui` |
| FO-03 | Umbenennen nach Datum, Konflikte mit „(2)“, nie überschreiben | Implementiert | `KreativKits2Tests` |
| FO-04 | Doppelte mit gleichem Inhalt erkennen und überspringen | Implementiert | `KreativKits2Tests, T0725_Fachstudios_Ui` |
| FO-05 | Probelauf ohne Änderung, Einsortieren erst nach zweitem Klick | Implementiert | `KreativStudios2_Ui, T0808ZustimmungPlatte_Ui` |
| FO-06 | Rückgängig des letzten Laufs aus dem Protokoll | Implementiert | `KreativStudios2_Ui, T0815Einzelaktionen_Ui` |
| FO-07 | Raster mit Vorschaubildern, Foto groß, Übergabe an die Bildbearbeitung | Implementiert | `T0725_Fachstudios_Ui` |
| FO-08 | Favoriten, Alben, Zeitachse (Jahr, Monat) | Implementiert | `T0828bFotos_Ui, T0828bFotosTests` |
| FO-09 | Probelauf als Liste exportieren | In Arbeit | `–` |
| FO-10 | Sterne, Ablehnen, Farbmarken, Schlagwörter in XMP-Seitendatei | Implementiert | `T0828bFotosTests, T0828bFotos_Ui` |
| FO-11 | Ähnliche Fotos finden (Bild-Fingerabdruck) | Implementiert | `T0828bFotosTests, T0828bFotos_Ui` |
| FO-12 | Gesichter erkennen und Personen zuordnen (lokal) | Geplant | `–` |
| FO-13 | Ort aus EXIF, Karte, Umkreis, Filter nach Kamera und Zeitraum | Implementiert | `T0828bFotosTests, T0828bFotos_Ui` |
| FO-14 | Bibliothek: Ordnerbaum, Vorschau-Raster, Vorschaugröße, Mehrfachauswahl, Tastatur | Implementiert | `T0828bFotos_Ui` |
| FO-15 | Lupe mit Zoom, Verschieben, Blättern | Implementiert | `T0828bFotos_Ui` |
| FO-16 | Aufnahmedaten: Kamera, Objektiv, Belichtung, Größe, Ort | Implementiert | `T0828bFotosTests, T0828bFotos_Ui` |
| FO-17 | Papierkorb mit Rückfrage, Seitendatei geht mit | Implementiert | `T0828bFotos_Ui` |
| FO-18 | Seitendatei und Alben folgen beim Einsortieren und Rückgängig | Implementiert | `T0828bFotosTests, T0828bFotos_Ui` |
| FO-19 | HEIC- und RAW-Vorschau | Geplant | `–` |
| FO-20 | Angaben in die Bilddatei selbst schreiben, Stapel, virtuelle Kopien | Geplant | `–` |

0 von 20 Funktionen getestet.
