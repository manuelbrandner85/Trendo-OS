# Vorbild-Analyse Bilder erkennen: Immich, Google Fotos, Google Lens (Clean-Room)

- Programme: „Bilder erkennen“
- Vorbilder: Immich (freie Fotoverwaltung, AGPL – nur Vorbild: Suche in Alltagssprache, Gesichter, Text im Bild, Hintergrundaufträge), Google Fotos und Google Lens (Suche nach Inhalten, Text aus Bildern)
- Werkzeug: Funktionsumfang aus öffentlicher Doku und Fachartikeln; kein fremder Code, keine fremden Modelle oder Texte. Erkennung in Trendo mit eigenen Wegen (YOLOX, Bildverstehens-Modell aus der KI-Bibliothek, Tesseract). Quellen: https://immich.app/docs/features/searching, https://docs.immich.app/features/facial-recognition, https://needtoknowit.com.au/blog/immich-ai-features-guide/ (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-VISION-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Bildfakten: Format aus den ersten Bytes, Größe, EXIF (Kamera, Belichtung, Datum); kaputte Dateien ohne Absturz
- ✓ Hauptfarben, Helligkeit und Schärfe mit Urteil; Ordner prüfen findet unscharfe, zu dunkle, zu helle und unlesbare Bilder
- ✓ Objekte und Personen mit Rahmen (lokal, ohne Internet)
- ✓ Beschreibung und Schlagworte mit dem lokalen Bildverstehens-Modell
- ✓ Text im Bild mit Tesseract (Deutsch, sonst Englisch); ohne Tesseract ein klarer Einrichten-Hinweis statt erfundener Ergebnisse
- ✓ Suche in Alltagssprache („zeig alle Fotos mit Hund“) – in Trendo über Schlagworte, Objekte und Text
- ✓ Ergebnisse bleiben nach Neustart; Bildbericht (.md) und Liste (.csv mit BOM)
- ◐ Ordnerlauf anhalten (Knopf vorhanden, ohne eigenen Test); Beschreibung mit Claude (Bild wird angehängt, nur der Fall ohne Anmeldung ist getestet)
- ✗ Suche über Bild-Einbettungen (Ähnlichkeit statt Schlagworte) und „ähnliche Bilder“/Duplikate finden
- ✗ Gesichter zu Personen gruppieren – in Trendo bewusst nicht ohne ausdrückliche Einwilligung; die KI nennt keine Namen
- ✗ Aufnahmeort aus GPS-Daten auf einer Karte

## Bedienkonzept
Eine goldene Hauptaktion: ohne offenes Bild „Ordner erkennen …“, mit offenem, unerkanntem Bild „Dieses Bild erkennen“. Darunter Suche, Ergebnisliste mit Vorschaubildern und Rahmen, rechts Fakten, Farben und Text. Menüband: Bild, Erkennen, Text, Claude. Fotos bleiben immer unverändert.

## Nächste Schritte
1. Test für „Anhalten“ mitten im Ordnerlauf (Erkanntes bleibt) und für die Claude-Beschreibung mit angemeldetem, ersetztem Claude
2. Ähnlichkeitssuche und Duplikate über lokale Bild-Einbettungen
3. Aufnahmeort aus EXIF-GPS mit Karte; Personen-Gruppen nur mit Einwilligung und lokal
