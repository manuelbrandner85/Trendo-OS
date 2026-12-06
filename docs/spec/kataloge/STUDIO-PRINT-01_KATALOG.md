# STUDIO-PRINT-01 – Flyer & Visitenkarten: Funktionskatalog

Funktionen nach den Vorbildern (Affinity von Canva, Adobe InDesign, Canva-Druck, Online-Designer der Druckereien – nur Funktionen und Bedienkonzept, Clean-Room), Stand 06.12.2026 (T-0820b).
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse. Vorbild-Analyse: `docs/claude/vorbilder/druck-affinity-canva.md`, Anforderungen: `docs/nachbau/flyer-visitenkarten/anforderungen.md`.

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| DR-01 | Produktvorlagen mit Endformat: Visitenkarte 85 × 55, DIN lang 99 × 210, A6, A5, A4, hoch oder quer; Beschnitt wird automatisch addiert (Visitenkarte → Datenformat 91 × 61 mm) | Druckerei-Datenblätter, Affinity | umgesetzt | T0820b_Druck |
| DR-02 | Hilfslinien auf der Arbeitsfläche: Schnittkante (rot), Sicherheitsabstand (grün gestrichelt), Beschnitt außen – nur Anzeige, nie in der Ausgabe | InDesign, Canva „Beschnittzugabe anzeigen“ | umgesetzt | T0820bGestalten_Ui |
| DR-03 | Beschnitt 0 bis 5 mm und Sicherheitsabstand einstellbar; Beschnitt ändern verschiebt alle Formen mit | Druckerei-Vorgaben (2 bis 3 mm) | umgesetzt | T0820b_Druck |
| DR-04 | Vorder- und Rückseite, Rückseite abschaltbar | Affinity, Druckerei-Designer | umgesetzt | T0820bGestalten_Ui |
| DR-05 | Text, Formen, Bilder (PNG/JPEG/SVG) über den gemeinsamen Vektor-Editor; Raster in mm und Einrasten | Affinity, InDesign | umgesetzt | T0820bGestalten_Ui |
| DR-06 | Logo als Vektor aus „Logos & Marken“ (offenes Logo) oder aus einer SVG-Datei | Canva Brand Kit | umgesetzt | T0820bGestalten_Ui |
| DR-07 | Druckprüfung: Text im Sicherheitsabstand, Fläche ohne Beschnitt (Blitzer), Bild unter 300 dpi, Schrift unter 6 pt, Form außerhalb, leere Seite | InDesign Preflight, Canva Randwarnung | umgesetzt | T0820b_Druck |
| DR-08 | Klick auf einen Befund wählt die betroffene Form | Scribus Preflight-Prüfer, InDesign | umgesetzt | T0820bGestalten_Ui |
| DR-09 | Druck-PDF: TrimBox = Endformat, BleedBox = Endformat + Beschnitt, Schnittmarken außerhalb, Schriften eingebettet | InDesign/Affinity PDF-Export | umgesetzt | T0820b_Druck |
| DR-10 | Farben im PDF einfach nach CMYK umrechnen, mit Hinweis „ohne Farbprofil“ | Canva CMYK-Export | teilweise (keine ICC-Profile, kein PDF/X-Output-Intent) | T0820b_Druck |
| DR-11 | PNG mit 300 dpi im Endformat, Vorder- und Rückseite; Vorderseite als SVG | Canva Download | umgesetzt | T0820bGestalten_Ui |
| DR-12 | KI-Fachaktion „Text setzen“: Vorschau, „Ja, behalten“ als ein Rückgängig-Schritt; Format, Beschnitt und Farbmodus kann die KI nicht ändern | – | umgesetzt | T0820bGestalten_Ui |
| DR-13 | Druckerei-Profile (Beschnitt, Abstand, Farbprofil je Druckerei), Gesamtfarbauftrag, PDF/X-4 | Affinity, colorpress, visitenkarten123 | geplant | – |
