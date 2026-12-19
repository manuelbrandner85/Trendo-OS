# Bilder mit KI – Funktionsmatrix

Studio: Bilder mit KI (STUDIO-IMAGEAI-01) · Bereich: KI & Automatik · Seite: `bild-ki-programm` · Stand: 0.9.154 (Stand 8272234)

Quelle: `docs/spec/kataloge/STUDIO-IMAGEAI-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| BK-01 | Text zu Bild lokal mit FLUX.2 klein über stable-diffusion.cpp | Vorhanden | umgesetzt |
| BK-02 | Stile und Formate als Vorwahl, Größen in 64er-Schritten | Vorhanden | umgesetzt |
| BK-03 | Varianten mit Startwert (gleich = gleiches Bild) | Vorhanden | umgesetzt |
| BK-04 | „Nicht im Bild“ (Negativ-Beschreibung) | Vorhanden | umgesetzt |
| BK-05 | Herkunftsnachweis je Bild mit Prüfsumme | Vorhanden | umgesetzt |
| BK-06 | Verlauf bleibt nach Wiederöffnen, großes Bild mit allen Einstellungen; Export PNG und ZIP mit Nachweisen | Vorhanden | umgesetzt |
| BK-07 | Sperre für unzulässige Beschreibungen | Vorhanden | umgesetzt |
| BK-08 | Fehlende Bild-KI ehrlich benannt, Weg zur KI-Bibliothek | Vorhanden | umgesetzt |
| BK-09 | Ohne Grafikkarte Warnung mit Dauer; Fortschritt aus den Schritten von sd-cli; Abbrechen | Vorhanden | umgesetzt |
| BK-10 | Hochskalieren | Teilweise vorhanden | teilweise |
| BK-11 | An einem Bild weiterarbeiten (Ausgangsbild plus Änderung); Stärke-Regler | Teilweise vorhanden | teilweise |
| BK-12 | Übermalen (Inpainting) und Erweitern (Outpainting) | Noch zu entwickeln | offen |
| BK-13 | Steuerung durch Pose/Kanten/Tiefe und Zusatzstile (LoRA) | Noch zu entwickeln | offen |
| BK-14 | Einstellungen eines früheren Bildes übernehmen, noch einmal mit gleichem Startwert, Varianten | Vorhanden | umgesetzt |
| BK-15 | Bild mit Nachweis in den Papierkorb legen | Vorhanden | umgesetzt |

## Werkzeuge der Oberfläche
- Bilder malen (Malen)
- Bild-KI einrichten (Malen)
- Foto (Stil)
- Illustration (Stil)
- Aquarell (Stil)
- 3D-Render (Stil)
- Pixel-Art (Stil)
- Bleistiftskizze (Stil)
- Ohne Stil (Stil)
- Quadrat 1:1 (Format)
- Quer 16:9 (Format)
- Hoch 9:16 (Format)
- Foto 4:3 (Format)
- Gezeigtes Bild (.png) (Exportieren)
- Alle Bilder mit Nachweis (.zip) (Exportieren)
