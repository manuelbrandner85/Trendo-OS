# Flyer & Visitenkarten – Funktionsmatrix

Studio: Flyer & Visitenkarten (STUDIO-PRINT-01) · Bereich: Business & Geld · Seite: `flyer-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Quelle: `docs/spec/kataloge/STUDIO-PRINT-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| DR-01 | Produktvorlagen mit Endformat: Visitenkarte 85 × 55, DIN lang 99 × 210, A6, A5, A4, hoch oder quer; Beschnitt wird automatisch addiert (Visitenkarte → Datenformat 91 × 61 mm) | Vorhanden | umgesetzt |
| DR-02 | Hilfslinien auf der Arbeitsfläche: Schnittkante (rot), Sicherheitsabstand (grün gestrichelt), Beschnitt außen – nur Anzeige, nie in der Ausgabe | Vorhanden | umgesetzt |
| DR-03 | Beschnitt 0 bis 5 mm und Sicherheitsabstand einstellbar; Beschnitt ändern verschiebt alle Formen mit | Vorhanden | umgesetzt |
| DR-04 | Vorder- und Rückseite, Rückseite abschaltbar | Vorhanden | umgesetzt |
| DR-05 | Text, Formen, Bilder (PNG/JPEG/SVG) über den gemeinsamen Vektor-Editor; Raster in mm und Einrasten | Vorhanden | umgesetzt |
| DR-06 | Logo als Vektor aus „Logos & Marken“ (offenes Logo) oder aus einer SVG-Datei | Vorhanden | umgesetzt |
| DR-07 | Druckprüfung: Text im Sicherheitsabstand, Fläche ohne Beschnitt (Blitzer), Bild unter 300 dpi, Schrift unter 6 pt, Form außerhalb, leere Seite | Vorhanden | umgesetzt |
| DR-08 | Klick auf einen Befund wählt die betroffene Form | Vorhanden | umgesetzt |
| DR-09 | Druck-PDF: TrimBox = Endformat, BleedBox = Endformat + Beschnitt, Schnittmarken außerhalb, Schriften eingebettet | Vorhanden | umgesetzt |
| DR-10 | Farben im PDF einfach nach CMYK umrechnen, mit Hinweis „ohne Farbprofil“ | Teilweise vorhanden | teilweise (keine ICC-Profile, kein PDF/X-Output-Intent) |
| DR-11 | PNG mit 300 dpi im Endformat, Vorder- und Rückseite; Vorderseite als SVG | Vorhanden | umgesetzt |
| DR-12 | KI-Fachaktion „Text setzen“: Vorschau, „Ja, behalten“ als ein Rückgängig-Schritt; Format, Beschnitt und Farbmodus kann die KI nicht ändern | Vorhanden | umgesetzt |
| DR-13 | Druckerei-Profile (Beschnitt, Abstand, Farbprofil je Druckerei), Gesamtfarbauftrag, PDF/X-4 | Noch zu entwickeln | geplant |

## Werkzeuge der Oberfläche
- Vorderseite (Seite)
- Rückseite (Seite)
- Hoch/Quer drehen (Seite)
- Text einsetzen (Einsetzen)
- Logo einsetzen … (Einsetzen)
- Bild einsetzen … (Einsetzen)
- Druckprüfung (Prüfen)
- Druck-PDF mit Beschnitt (.pdf) (Exportieren)
- Bild 300 dpi im Endformat (.png) (Exportieren)
- Vorderseite als SVG (.svg) (Exportieren)
