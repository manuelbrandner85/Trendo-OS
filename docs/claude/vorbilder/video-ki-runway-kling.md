# Vorbild-Analyse Videos mit KI: Runway, Kling, Pika (Clean-Room)

- Programme: „Videos mit KI“
- Vorbilder: Runway (Bild zu Video, Kamerasteuerung, Verlängern; proprietär), Kling (Text/Bild zu Video, Lippensynchron, Verlängern; proprietär, in Trendo nur über das eigene kie.ai-Konto), Pika (Bild zu Video; proprietär)
- Werkzeug: Funktionsumfang aus Produkt- und Hilfeseiten; kein fremder Code, keine fremden Clips oder Texte. Lokal: Bild-KI (FLUX.2 klein), Video-KI (Wan 2.2), FFmpeg. Quellen: https://help.runwayml.com/hc/en-us/articles/37327109429011, https://runwayml.com/changelog, https://kling.ai/explore/extend_video_kling, https://pika.art/ (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-VIDEOAI-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Szenenplan aus Text: je Zeile oder Absatz eine Szene mit Dauer, Bewegung, Einblendung und Sprecher; Prüfung bis 60 s
- ✓ Schlüsselbilder je Szene mit der lokalen Bild-KI, Herkunftsnachweis je Bild; eigenes Bild je Szene
- ✓ Kamerafahrt je Szene (Zoom, Schwenk, ruhig) mit Vorschau, Überblendungen, Einblendungen
- ✓ Sprecher je Szene, Musik leise darunter, Untertitel (SRT) im Zeitfenster jeder Szene
- ✓ Bewegte KI-Clips je Szene (lokal Wan 2.2), auf Szenenlänge gebracht; MP4 über FFmpeg, nie überschreiben
- ◐ Echte Cloud-Clips (Kling) nur über das eigene kie.ai-Konto in der Leiste, nicht im Szenenplan selbst
- ✗ Lippensynchrone Sprecher (Mund passt zum Ton)
- ✗ Gleiche Figur über mehrere Szenen (Figurenreferenz)
- ✗ Clip verlängern und Kamerabewegung frei steuern (Richtung und Stärke)

## Bedienkonzept
Links der Szenenplan als Text, rechts die Szenen als Liste mit Bild, Bewegung und Dauer; oben Format (Quer/Hoch/Quadrat) und Stil. Menüband: Video (Szenen planen, Schlüsselbilder malen, Video bauen), Ton (Musik), Format, Stil, KI (Claude, kie.ai). Exporte: neuestes Video, Szenenplan.

## Nächste Schritte
1. Figurenreferenz: ein Bild der Figur für alle Szenen
2. Kamerabewegung mit Richtung und Stärke je Szene
3. Lippensynchroner Sprecher mit einem freien lokalen Modell
