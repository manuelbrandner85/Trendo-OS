# Vorbild-Analyse Speicher aufräumen: WinDirStat, WizTree, TreeSize, Windows-Speicheroptimierung (Clean-Room)

- Programme: „Speicher aufräumen“
- Vorbilder: WinDirStat (GPL – nur Bedienkonzept aus der öffentlichen Beschreibung, kein Code), WizTree (Freeware, geschlossen), TreeSize Free/Professional (kostenpflichtig für Duplikate), Windows 11 „Speicher“ und Speicheroptimierung – Arbeitsweise aus öffentlicher Hilfe und Produktseiten
- Werkzeug: Funktionsumfang aus öffentlicher Doku. Kein fremder Code, keine fremden Grafiken oder Texte. Die Kachelkarte zeichnet Trendos vorhandene DiskMapView. Trendo-Stand aus Code und Tests (T-0821a), Stand 06.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Ordner oder Laufwerk einlesen, im Hintergrund und abbrechbar; nicht lesbare Ordner werden genannt statt still übergangen
- ✓ Kachelkarte (Fläche nach Größe), hinein und hoch; dieselbe Ebene als Liste für Tastatur und Screenreader
- ✓ Große und alte Dateien mit einstellbaren Grenzen
- ✓ Doppelte Dateien: Größe, dann Anfang (64 KB), dann SHA-256 der ganzen Datei
- ✓ Sichere Kategorien wie die Speicheroptimierung: alte Temp-Dateien, Download-Altlasten, Papierkorb (nur Anzeige)
- ✓ Gesperrte Orte: Laufwerkswurzel, Windows, Programme, Trendo, Papierkorb-Ordner, Systemdateien, Netzpfade
- ✓ Plan → Vorschau → Ja; alles nur in den Papierkorb, Zurückholen in der Planliste
- ✓ Bericht als CSV und PDF
- ◐ Einlesen über die MFT wie WizTree (sehr schnell) – Trendo liest über das Dateisystem; gemessen rund 0,2 GB/s beim Hashen, der Engpass ist das Lesen, nicht die Rechnung
- ✗ Dateitypen-Statistik nach Endung (WinDirStat-Legende)
- ✗ Speicheroptimierung von Windows einstellen

## Bedienkonzept
Laufwerke und „Ordner einlesen …“ oben, darunter Kennzahlen. Links die Kachelkarte mit der Liste derselben Ebene, rechts Reiter „Groß“, „Alt“, „Doppelt“, „Sicher“ und „Plan“. Die goldene Hauptaktion ist der Bericht (CSV); „Plan ausführen …“ zeigt erst die genaue Liste, „Ja, in den Papierkorb“ führt aus. Den Papierkorb leert die Person selbst.

## Nächste Schritte
1. Dateitypen-Statistik (Größe je Endung) als zusätzlicher Reiter
2. Paralleles Lesen beim Duplikat-Hash – erst auf HDD und SSD messen
