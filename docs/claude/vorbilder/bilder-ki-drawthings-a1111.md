# Vorbild-Analyse Bilder mit KI: Fooocus, Draw Things, Stable Diffusion WebUI (AUTOMATIC1111), Krita AI Diffusion (Clean-Room)

- Programme: „Bilder mit KI“
- Vorbilder: Fooocus (frei, GPL-3 – nur Vorbild; großes Bild, eine Beschreibungszeile, „Erweitert“ eingeklappt, Verlauf mit Einstellungen), Draw Things (lokal auf Mac/iPhone; Text-zu-Bild, Bild-zu-Bild, Inpainting, Outpainting, ControlNet, LoRA), Stable Diffusion WebUI von AUTOMATIC1111 (frei, AGPL-3 – nur Vorbild), Krita AI Diffusion (frei, GPL-3 – nur Vorbild)
- Werkzeug: Funktionsumfang aus Produktseiten, App-Store-Beschreibung, Wiki und Projekt-Readme; kein fremder Code, keine fremden Modelle oder Bilder. Quellen: https://drawthings.ai/downloads/, https://apps.apple.com/us/app/draw-things-offline-ai-art/id6444050820, https://github.com/AUTOMATIC1111/stable-diffusion-webui/wiki/Features, https://github.com/Acly/krita-ai-diffusion (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-IMAGEAI-01_KATALOG.md`. Stand 13.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Text zu Bild lokal (stable-diffusion.cpp mit FLUX.2 klein; SD/SDXL Turbo nur nach ausdrücklicher Freigabe mit Lizenzhinweis)
- ✓ Stile und Bildformate als Vorwahl; Größen in 64er-Schritten aus den Modelldaten
- ✓ Varianten (1–4) mit Startwert – gleicher Startwert ergibt dieselben Bilder; „Nicht im Bild“ (Negativ-Beschreibung)
- ✓ Herkunftsnachweis je Bild (Modell, Beschreibung, Startwert, Größe, Prüfsumme), Galerie, Export PNG und ZIP mit Nachweisen
- ✓ Sperre für unzulässige Beschreibungen; ehrlicher Hinweis, wenn Programm oder Modell fehlt
- ✓ Verlauf mit allen Einstellungen je Bild; Varianten, noch einmal mit gleichem Startwert, Einstellungen übernehmen, Löschen in den Papierkorb
- ✓ Fortschritt aus den Schritten des Werkzeugs; ein Lauf gehört zu seinem Dokument
- ✓ Lauf ohne Grafikkarte wird sofort mit geschätzter Dauer gemeldet; „Abbrechen“ beendet nur den eigenen Prozess
- ◐ Hochskalieren: nur über die kie.ai-Leiste (eigenes, kostenpflichtiges Konto), nicht lokal im Programm
- ◐ Weiterarbeiten an einem Bild: nur eigene Bilder des Dokuments, nur mit FLUX.2 klein, ohne Stärke-Regler; mit echtem Modell noch nicht geprüft
- ✗ Bereiche übermalen (Inpainting) und Bild erweitern (Outpainting)
- ✗ Steuerung durch Pose, Kanten oder Tiefe (ControlNet-artig) und Zusatzstile (LoRA)

## Bedienkonzept
Links der Verlauf, in der Mitte das große Bild mit den Aktionen dazu, darunter Beschreibung und „Bilder malen“. Rechts Stil, Format und Anzahl, „Erweitert“ (Startwert, „Nicht im Bild“) eingeklappt, darunter alle Angaben zum gezeigten Bild. Schmal stehen die Spalten untereinander. Fehlt die Bild-KI, sagt die Bildfläche, was fehlt, und führt zur KI-Bibliothek.

## Nächste Schritte
1. Weiterarbeiten mit echtem Modell prüfen; Stärke-Regler und eigene Ausgangsbilder
2. Übermalen mit Maske und Erweitern des Bildrands in einer eigenen Leinwand
3. Lokales Hochskalieren
4. Pose-/Kanten-Steuerung und Zusatzstile, sobald freie Modelle dafür in der KI-Bibliothek liegen
