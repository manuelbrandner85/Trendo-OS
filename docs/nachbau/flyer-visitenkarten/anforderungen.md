# Flyer & Visitenkarten – Anforderungen (Clean-Room)

Paket T-0820b „Gestalten“, Etappe 0.9.138 Business & Geld (Freigabe 06.12.2026). Id `STUDIO-PRINT-01`, Programm `flyer-programm`.

## Vorbilder (nur Bedienkonzept und Funktionsumfang)

| Vorbild | Warum | Lizenz / Zugang | Quelle (abgerufen 06.12.2026) |
|---|---|---|---|
| Affinity von Canva | Layout und Vektor in einer App, Preflight, PDF/X-4 | proprietär, kostenlos | canva.com/newsroom/news/all-new-affinity |
| Adobe InDesign | Beschnitt- und Infobereich, Preflight vor der Übergabe | proprietär | helpx.adobe.com/indesign/using/preflighting-files-handoff.html |
| Canva (Druck) | Beschnittzugabe anzeigen, rote Randwarnung für Laien | proprietär | canva.com/de_de/help/margins-bleed-crop-marks-variantb/ |
| Druckerei-Vorgaben | Endformat, Datenformat, Beschnitt, Sicherheitsabstand, 300 dpi | öffentliche Anleitungen | colorpress.de/c/druckdaten · visitenkarten123.de/druckdatenanleitung/ · moo.com/de/flyers/dl |

Wiederverwendet: gemeinsamer Vektor-Editor (`VectorEditor`, `VectorKit`, 1 Einheit = 0,1 mm), Logo aus „Logos & Marken“ (`LogoVec`), PDFsharp (MIT) für das PDF. Kein zweiter Editor.

## Anforderungen

| ID | Funktion | Erwartetes Verhalten | Prüfung | Quelle | Stufe |
|---|---|---|---|---|---|
| DR-01 | Formate | Visitenkarte 85 × 55, DIN lang 99 × 210, A6, A5, A4; quer dreht das Endformat; Datenformat = Endformat + 2 × Beschnitt (Visitenkarte 91 × 61 mm) | Core `T0820b_Druck.Formate_und_beschnitt` | Druckerei-Datenblätter | 1 |
| DR-02 | Beschnitt und Sicherheitsabstand | 0 bis 5 mm einstellbar; Beschnitt ändern verschiebt alle Formen, damit sie zum Endformat gleich bleiben | Core `Formate_und_beschnitt`, UI `Flyer_klick_bis_datei` (2 mm getippt) | InDesign | 1 |
| DR-03 | Hilfslinien | rote Schnittkante, grün gestrichelter Sicherheitsabstand auf der Arbeitsfläche; erscheinen in keiner Ausgabe | UI `Flyer_klick_bis_datei` (SVG/PDF ohne Hilfslinien), Render-Bild | Canva | 1 |
| DR-04 | Vorder- und Rückseite | Umschalter, Rückseite abschaltbar; PDF bekommt je aktiver Seite eine Seite | Core `Pdf_boxen` (2 Seiten), UI `Flyer_klick_bis_datei` | Druckerei-Designer | 1 |
| DR-05 | Text setzen | Überschrift, Text, Kontakt im Sicherheitsbereich mit mindestens 1,5 mm Luft zur Linie | Core `Text_einsetzen` | – | 1 |
| DR-06 | Logo als Vektor | offenes Logo aus „Logos & Marken“ oder SVG-Datei wird als Vektorformen eingesetzt | UI `Flyer_klick_bis_datei` | Canva Brand Kit | 1 |
| DR-07 | Druckprüfung | Text im Sicherheitsabstand (Fehler), Fläche bis zur Schnittkante ohne Beschnitt (Fehler), Bild unter 300 dpi, Schrift unter 6 pt, außerhalb, leere Seite | Core `Preflight` | InDesign Preflight | 1 |
| DR-08 | Sprung zum Befund | Klick auf einen Befund wählt die Form | UI `Flyer_pruefung_und_cmyk` | Scribus | 1 |
| DR-09 | Druck-PDF | TrimBox = Endformat, BleedBox = + Beschnitt, MediaBox mit Rand für Schnittmarken, Schriften eingebettet | Core `Pdf_boxen`; fremd: qpdf, pypdf, pdftotext (`reports/T-0820b/fremd/fremdpruefung.md`) | InDesign/Affinity | 1 |
| DR-10 | CMYK-Hinweis | Umschalter rechnet Farben einfach nach CMYK um (k/K statt rg/RG im PDF), Hinweis „ohne Farbprofil“ | Core `Pdf_boxen`, UI `Flyer_pruefung_und_cmyk` | Canva CMYK | 1 |
| DR-11 | PNG und SVG | PNG mit 300 dpi im Endformat (Vorder- und Rückseite), SVG der Vorderseite | UI `Flyer_klick_bis_datei` | Canva Download | 1 |
| DR-12 | KI-Fachaktion | „Text setzen“: Vorschau ändert nichts, „Ja, behalten“ = ein Rückgängig-Schritt; Format, Beschnitt, Farbmodus gesperrt | UI `Flyer_ki`, Core `Text_einsetzen` (KiCheck), Echtlauf `Real_local_ki` | – | 1 |

## Nicht gebaut (nächste Schritte)
- ICC-Profile mit Softproof, PDF/X-4 mit Output-Intent, Gesamtfarbauftrag, Druckerei-Profile, Falzflyer.
