# Flyer & Visitenkarten – Umsetzungsstand

Studio: Flyer & Visitenkarten (STUDIO-PRINT-01) · Bereich: Business & Geld · Seite: `flyer-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| DR-01 | Produktvorlagen mit Endformat: Visitenkarte 85 × 55, DIN lang 99 × 210, A6, A5, A4, hoch oder quer; Beschnitt wird automatisch addiert (Visitenkarte → Datenformat 91 × 61 mm) | Implementiert | `T0820b_Druck` |
| DR-02 | Hilfslinien auf der Arbeitsfläche: Schnittkante (rot), Sicherheitsabstand (grün gestrichelt), Beschnitt außen – nur Anzeige, nie in der Ausgabe | Implementiert | `T0820bGestalten_Ui` |
| DR-03 | Beschnitt 0 bis 5 mm und Sicherheitsabstand einstellbar; Beschnitt ändern verschiebt alle Formen mit | Implementiert | `T0820b_Druck` |
| DR-04 | Vorder- und Rückseite, Rückseite abschaltbar | Implementiert | `T0820bGestalten_Ui` |
| DR-05 | Text, Formen, Bilder (PNG/JPEG/SVG) über den gemeinsamen Vektor-Editor; Raster in mm und Einrasten | Implementiert | `T0820bGestalten_Ui` |
| DR-06 | Logo als Vektor aus „Logos & Marken“ (offenes Logo) oder aus einer SVG-Datei | Implementiert | `T0820bGestalten_Ui` |
| DR-07 | Druckprüfung: Text im Sicherheitsabstand, Fläche ohne Beschnitt (Blitzer), Bild unter 300 dpi, Schrift unter 6 pt, Form außerhalb, leere Seite | Implementiert | `T0820b_Druck` |
| DR-08 | Klick auf einen Befund wählt die betroffene Form | Implementiert | `T0820bGestalten_Ui` |
| DR-09 | Druck-PDF: TrimBox = Endformat, BleedBox = Endformat + Beschnitt, Schnittmarken außerhalb, Schriften eingebettet | Implementiert | `T0820b_Druck` |
| DR-10 | Farben im PDF einfach nach CMYK umrechnen, mit Hinweis „ohne Farbprofil“ | In Arbeit | `T0820b_Druck` |
| DR-11 | PNG mit 300 dpi im Endformat, Vorder- und Rückseite; Vorderseite als SVG | Implementiert | `T0820bGestalten_Ui` |
| DR-12 | KI-Fachaktion „Text setzen“: Vorschau, „Ja, behalten“ als ein Rückgängig-Schritt; Format, Beschnitt und Farbmodus kann die KI nicht ändern | Implementiert | `T0820bGestalten_Ui` |
| DR-13 | Druckerei-Profile (Beschnitt, Abstand, Farbprofil je Druckerei), Gesamtfarbauftrag, PDF/X-4 | Geplant | `–` |

0 von 13 Funktionen getestet.
