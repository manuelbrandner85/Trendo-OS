# Vorbild-Analyse Produktfotos für Shops: Photoroom, remove.bg, Pixelcut (Clean-Room)

- Programme: „Produktfotos für Shops“
- Vorbilder: Photoroom, remove.bg, Pixelcut (Online-Dienste mit Konto oder Guthaben) – nur Arbeitsweise aus öffentlicher Hilfe und Produktseiten; rembg (MIT) als Quelle der frei lizenzierten Freisteller-Modelle U²-Net und IS-Net (Apache-2.0)
- Werkzeug: Shop-Vorgaben aus den Hilfeseiten von Amazon, eBay, Etsy und Shopify (Abruf 06.12.2026, Quelle und Stand je Vorgabe im Programm sichtbar, nicht offiziell bestätigte Werte als „Sekundärquelle“ markiert). Kein fremder Code außer den Modelldateien, keine fremden Grafiken oder Texte. Trendo-Stand aus Code und Tests (T-0820c), Stand 06.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Stapel: viele Fotos auf einmal, ziehen oder wählen, Umlaute in Pfaden
- ✓ Hintergrund entfernen – ohne KI per Randfüllung, mit lokaler KI (U²-Net klein, IS-Net), alles auf diesem PC
- ✓ Modell sicher laden: erst als .part, übernommen nur bei passender Größe, MD5 und SHA-256
- ✓ Shop-Vorgaben Amazon, eBay, Etsy, Shopify und eigene Vorgabe, jeweils mit Quelle und Stand
- ✓ Hintergrund weiß, Farbe oder transparent; Schatten weich oder Boden
- ✓ Motiv mittig auf die Füllung der Vorgabe skaliert
- ✓ Prüfung der gespeicherten Datei (Größe, reinweißer Rand, Füllung, Dateigröße) mit Satz je Foto
- ✓ Vorher/nachher nebeneinander
- ✓ Export PNG und JPG; JPG senkt die Qualität bis 64, um die Dateigrenze zu halten
- ✓ KI-Bildtext und Dateiname mit Vorschau und Rückgängig
- ◐ Feine Kanten bei Haaren und Glas – IS-Net hilft, Handarbeit (Pinsel für die Maske) fehlt
- ✗ KI-Hintergründe (Szenen hinter dem Produkt) – bleibt im Studio „Bild-KI“
- ✗ Hochladen in Shops – bewusst nicht, die Person lädt selbst hoch

## Bedienkonzept
Stapel links, großes Vorher/nachher in der Mitte, Vorgabe und Prüfung rechts. Eine goldene Hauptaktion „Alle verarbeiten“.

## Nächste Schritte
1. Masken-Pinsel (hinzufügen/entfernen) für schwierige Kanten
2. Mehrere Vorgaben auf einmal exportieren (z. B. Amazon und Etsy in einem Lauf)
