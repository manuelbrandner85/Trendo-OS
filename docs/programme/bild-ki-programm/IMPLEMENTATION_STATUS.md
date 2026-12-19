# Bilder mit KI – Umsetzungsstand

Studio: Bilder mit KI (STUDIO-IMAGEAI-01) · Bereich: KI & Automatik · Seite: `bild-ki-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| BK-01 | Text zu Bild lokal mit FLUX.2 klein über stable-diffusion.cpp | Implementiert | `T0790_FluxBildKi_Ui, T0790FluxBildKiTests` |
| BK-02 | Stile und Formate als Vorwahl, Größen in 64er-Schritten | Implementiert | `KreativStudios2_Ui, KreativKits2Tests` |
| BK-03 | Varianten mit Startwert (gleich = gleiches Bild) | Implementiert | `KreativStudios2_Ui, KreativKits2Tests` |
| BK-04 | „Nicht im Bild“ (Negativ-Beschreibung) | Implementiert | `T0790FluxBildKiTests` |
| BK-05 | Herkunftsnachweis je Bild mit Prüfsumme | Implementiert | `KreativStudios2_Ui, KreativKits2Tests` |
| BK-06 | Verlauf bleibt nach Wiederöffnen, großes Bild mit allen Einstellungen; Export PNG und ZIP mit Nachweisen | Implementiert | `KreativStudios2_Ui, T0829fBilder_Ui, T0829f2_Ui` |
| BK-07 | Sperre für unzulässige Beschreibungen | Implementiert | `KreativStudios2_Ui, KreativKits2Tests` |
| BK-08 | Fehlende Bild-KI ehrlich benannt, Weg zur KI-Bibliothek | Implementiert | `KreativStudios2_Ui, T0790_FluxBildKi_Ui` |
| BK-09 | Ohne Grafikkarte Warnung mit Dauer; Fortschritt aus den Schritten von sd-cli; Abbrechen | Implementiert | `T0790_FluxBildKi_Ui, T0829fBilder_Ui` |
| BK-10 | Hochskalieren | In Arbeit | `Kie_Ui` |
| BK-11 | An einem Bild weiterarbeiten (Ausgangsbild plus Änderung); Stärke-Regler | In Arbeit | `T0829fBilder_Ui, T0829fQuellenBilder` |
| BK-12 | Übermalen (Inpainting) und Erweitern (Outpainting) | Geplant | `–` |
| BK-13 | Steuerung durch Pose/Kanten/Tiefe und Zusatzstile (LoRA) | Geplant | `–` |
| BK-14 | Einstellungen eines früheren Bildes übernehmen, noch einmal mit gleichem Startwert, Varianten | Implementiert | `T0829fBilder_Ui` |
| BK-15 | Bild mit Nachweis in den Papierkorb legen | Implementiert | `T0829fBilder_Ui` |

0 von 15 Funktionen getestet.
