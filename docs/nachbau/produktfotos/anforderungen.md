# Produktfotos für Shops – Anforderungen (Clean-Room)

Freigabe: Paket T-0820c „Kunden & Reichweite“ (Paket-Brief 0820, 06.12.2026). Id `STUDIO-PRODUCTPHOTO-01`, Programm „Produktfotos für Shops“.

## Vorbilder (nur Verhalten und Bedienung, kein Code, keine Grafiken)

| Vorbild | Warum | Lizenz / Zugang | Quelle (Stand 06.12.2026) |
|---|---|---|---|
| Photoroom | Stapel, weißer Hintergrund, Schatten, Shop-Größen | proprietär, Konto | photoroom.com |
| remove.bg | Hintergrund entfernen mit einem Klick | proprietär, Guthaben | remove.bg |
| Pixelcut | Vorher/nachher, Export für Shops | proprietär, Konto | pixelcut.ai |
| rembg | Quelle der Modelle U²-Net (Apache-2.0) und IS-Net (Apache-2.0) | MIT | github.com/danielgatis/rembg |
| Hilfeseiten Amazon, eBay, Etsy, Shopify | Größen, Hintergrund, Dateigrenzen | öffentlich | je Vorgabe im Programm (Quelle und Stand) |

## Anforderungen

| ID | Funktion | Erwartetes Verhalten | Prüfung | Stufe |
|---|---|---|---|---|
| PF-01 | Stapel als Daten | Fotos, Vorgabe, Hintergrund, Schatten, Ergebnis je Foto als JSON speicherbar und ladbar; doppelte Pfade übersprungen | Core `T0820c_Produktfoto` | 1 |
| PF-02 | Freistellen ohne KI | Randfüllung für einfarbige Hintergründe, weiche Kante | Core `T0820c_Produktfoto` | 1 |
| PF-03 | Freistellen mit lokaler KI | U²-Net klein / IS-Net über onnxruntime; steigt die KI aus, steht der Grund am Foto | UI `T0820cKunden_Ui` (KI nachgebildet) | 1 |
| PF-04 | Modell sicher laden | .part zuerst, nur bei passender Größe, MD5 und SHA-256 übernommen; Ablage unter %LOCALAPPDATA%\TrendoWerkzeuge, nie im Release | Core `T0820c_Produktfoto` | 1 |
| PF-05 | Shop-Vorgaben | Amazon, eBay, Etsy, Shopify, eigene – mit Quelle und Stand; unbestätigte Werte als Sekundärquelle markiert | Core `T0820c_Produktfoto` | 1 |
| PF-06 | Zuschnitt und Hintergrund | Motiv mittig auf Füllung der Vorgabe; Weiß, Farbe oder transparent; JPG bekommt Weiß | Core `T0820c_Produktfoto` | 1 |
| PF-07 | Prüfung der Datei | Größe, reinweißer Rand, Füllung, Dateigröße – gelesen aus der gespeicherten Datei | Core `T0820c_Produktfoto` | 1 |
| PF-08 | Export | PNG und JPG; JPG senkt die Qualität bis 64 für die Dateigrenze; Original unverändert | UI `T0820cKunden_Ui` | 1 |
| PF-09 | KI-Bildtext | „bildtext.schreiben“: Bildbeschreibung und Dateiname (Umlaute ausgeschrieben), Vorschau und Rückgängig, zu langer Text abgelehnt | UI `T0820cKunden_Ui` (KI ersetzt) und Echtlauf lokale KI | 1 |
| PF-10 | Nichts hochladen | Trendo lädt nichts in Shops | Code-Durchsicht | 1 |

## Nicht gebaut (nächste Schritte)
- Masken-Pinsel für Haare und Glas
- KI-Hintergründe (Studio „Bild-KI“), Export mehrerer Vorgaben in einem Lauf
