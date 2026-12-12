# Vorbild-Analyse Animation & Motion: After Effects, Rive, LottieFiles Creator (Clean-Room)

- Programme: „Animation & Motion“
- Vorbilder: Adobe After Effects (Schlüsselbilder, Diagrammeditor, Bewegungspfade, Elternbezug; proprietär), Rive (Zeitleiste, Interpolation, Zustandsautomat; proprietär), LottieFiles Creator und Lottie als offenes Austauschformat
- Werkzeug: Funktionsumfang aus Handbüchern und Produktseiten; kein fremder Code, keine fremden Animationen oder Grafiken. Quellen: https://helpx.adobe.com/after-effects/using/animation-basics.html, https://helpx.adobe.com/en/after-effects/using/assorted-animation-tools.html, https://rive.app/docs/editor/animate-mode/timeline, https://rive.app/docs/editor/state-machine/overview, https://help.lottiefiles.com/supported-after-effects-features (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-ANIM-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Bühne mit Formen, Pfaden, Text und SVG; Querformat und Hochformat 1080×1920
- ✓ Schlüsselbilder je Eigenschaft (Lage, Größe, Drehung, Deckkraft, Farbe); Ziehen auf der Bühne setzt mit „Schlüssel automatisch“ einen Schlüssel
- ✓ Zeitleiste: Rauten ziehen, Kurve per Rechtsklick ändern, löschen, Rückgängig
- ✓ Übergänge (gleichmäßig, langsam anfangen/enden …) und fertige Bewegungen für die gewählte Form
- ✓ Animiertes SVG (SMIL), MP4 über FFmpeg; Inkscape liest das SVG
- ◐ GIF-Export vorhanden, aber ohne eigenen Test
- ✗ Diagrammeditor für Kurven (Wert- und Geschwindigkeitskurve mit Anfassern)
- ✗ Bewegung entlang eines Pfads, Elternbezug zwischen Formen, Masken
- ✗ Lottie-Export (JSON) für Apps und Webseiten
- ✗ Zustände und Übergänge für interaktive Animationen (Zustandsautomat)

## Bedienkonzept
Werkzeuge links, Bühne in der Mitte, Zeitleiste mit Rauten je Eigenschaft unten, rechts Eigenschaften der Form und Kurve. Menüband: Formen, Bewegung, Ausgabe (Video, GIF), Claude. Exporte: animiertes SVG; MP4 und GIF über das Menüband.

## Nächste Schritte
1. Test für den GIF-Export; Lottie-JSON als Export
2. Diagrammeditor für Übergangskurven mit Anfassern
3. Bewegung entlang eines Pfads und Elternbezug
