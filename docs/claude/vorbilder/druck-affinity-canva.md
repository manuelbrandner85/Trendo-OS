# Vorbild-Analyse Druck: Affinity von Canva, InDesign, Canva-Druck, Druckerei-Designer (Clean-Room)

- Programme: „Flyer & Visitenkarten“
- Vorbilder: Affinity von Canva (seit 30.10.2025 kostenlos, Layout + Vektor in einer App, Preflight, PDF/X-4), Adobe InDesign (Beschnitt- und Infobereich, Preflight), Canva-Druck (Beschnittzugabe anzeigen, rote Randwarnung), Scribus 1.6 (nur Handbuch angesehen), Online-Designer und Druckdatenskizzen deutscher Druckereien
- Werkzeug: Funktionsumfang aus öffentlicher Doku, Hilfe-Center und Druckdaten-Anleitungen, abgerufen am 06.12.2026; kein fremder Code, keine fremden Grafiken oder Texte. Trendo-Stand aus dem Code und den Tests T0820b_Druck / T0820bGestalten_Ui (T-0820b).
- Quellen: canva.com/newsroom/news/all-new-affinity · helpx.adobe.com/indesign/using/preflighting-files-handoff.html · canva.com/de_de/help/margins-bleed-crop-marks-variantb/ · canva.com/de_de/help/cmyk-for-print/ · archive.flossmanuals.net/scribus-2/quality-control.html · colorpress.de/c/druckdaten · visitenkarten123.de/druckdatenanleitung/ · moo.com/de/flyers/dl · Druckdatenskizze Visitenkarte 55 × 85 mm von WIRmachenDRUCK (nur Suchauszug)

## Druckvorgaben der Praxis (aus den Quellen)
- Beschnitt 2 bis 3 mm, Sicherheitsabstand 3 bis 4 mm (einzelne Produkte bis 6 mm), Bilder mindestens 300 dpi.
- Farbprofile: FOGRA39 (ISO Coated v2) und das neuere FOGRA51/52 (PSO v3), PDF/X-3 oder X-4, Gesamtfarbauftrag höchstens 300 %.
- DIN lang 99 × 210 mm (MOO: 103 × 214 mit Beschnitt), Visitenkarte 85 × 55 mm (Datenformat 91 × 61 mm).

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Produktvorlagen mit Endformat, Beschnitt automatisch addiert (Visitenkarte, DIN lang, A6, A5, A4, hoch/quer)
- ✓ Hilfslinien für Schnittkante, Sicherheitsabstand und Beschnitt – nur Anzeige, nie in der Ausgabe
- ✓ Warnung, wenn Text im Sicherheitsabstand liegt; Warnung, wenn eine Fläche nicht bis in den Beschnitt reicht
- ✓ Bildauflösung prüfen (unter 300 dpi Hinweis, unter 150 dpi Fehler), Schrift unter 6 pt
- ✓ Befundliste mit Sprung zur betroffenen Form
- ✓ Vorder- und Rückseite
- ✓ Druck-PDF mit TrimBox/BleedBox, Schnittmarken, eingebetteten Schriften; PNG 300 dpi; SVG
- ✓ Logo als Vektor aus „Logos & Marken“
- ◐ CMYK: einfache Umrechnung ohne Farbprofil, mit ehrlichem Hinweis – kein Softproof
- ✗ ICC-Ausgabeprofil, PDF/X-4 mit Output-Intent, Gesamtfarbauftrag prüfen
- ✗ Druckerei-Profile (Beschnitt, Abstand, Profil je Druckerei)
- ✗ Mehrseitige Formate (Falzflyer)

## Bedienkonzept (Profi-Bauplan A1–A3)
Wie in Affinity/InDesign: Arbeitsfläche mit Hilfslinien in der Mitte, Werkzeugleiste rechts, Inspektor links mit Format, Beschnitt, Sicherheitsabstand, Raster, Logo, Druckprüfung und Farbmodus. Vom Canva-Prinzip übernommen: die Warnung erscheint sofort und in Alltagssprache.

## Nächste Schritte
1. Druckerei-Profile (Beschnitt, Sicherheitsabstand, FOGRA39 oder FOGRA51) als Auswahl statt fester Werte
2. Echtes CMYK mit ICC-Profil und PDF/X-4 (Output-Intent), Gesamtfarbauftrag prüfen
3. Falzflyer (Wickel- und Zickzackfalz) mit Seitenbreiten und Falzmarken
