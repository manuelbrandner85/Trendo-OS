# T-0820b: Gestalten – Flyer & Visitenkarten, Verkaufsseiten, Newsletter gestalten

**Ziel:** Drei neue Studios im Bereich „Business & Geld“ (Etappe 0.9.138, requirements.yaml freigegeben 06.12.2026): Druckfertige Flyer und Visitenkarten, Verkaufsseiten aus Abschnitten als eigenständiges HTML/CSS und Newsletter als E-Mail-HTML – jeweils mit KI-Fachaktion, echten Ausgaben, Fremdprüfung und ohne Senden oder Veröffentlichen ohne „Ja“.
**Branch:** claude/T-0820b-business (Basis main fbd489d37 = 0.9.137)
**Dateien/Bereich:**
- Kern: `src/Trendo.Core/Business/Gestalten/` (Druck.cs, Verkaufsseite.cs, Newsletter.cs, Gemeinsam.cs), `src/Trendo.Core/PromptAction/GestaltenPromptAdapters.cs`, `VectorKit.Draw` (ausgelagert, Verhalten gleich)
- App: `MainWindow.Flyer.cs`, `MainWindow.Verkaufsseite.cs`, `MainWindow.Newsletter.cs`, `MainWindow.Gestalten.cs`; Hilfslinien im `VectorEditor`; `VecEditor` mit eigenem Präfix; Newsletter-Einstieg in `MainWindow.MailProgram.cs`
- Listen nur am Ende: StudioCatalog, StudioIcons, CapabilityCatalog, IntelligencePromptModel, StudioKnowledge, StudioProfiles, StudioTeams, PromptChips, W6-Init, `tools/studio_bilder.py`, `tools/Trendo.Render`, requirements.yaml (nach STUDIO-LETTER-01), STUDIOBILDER.json, `.gitattributes`
- Doku: `docs/programme/<key>/`, `docs/spec/kataloge/STUDIO-*_KATALOG.md`, `docs/claude/vorbilder/`, `docs/nachbau/<…>/anforderungen.md`; Belege `reports/T-0820b/`
**Fertig, wenn:**
- [x] Flyer & Visitenkarten: Formate 85 × 55, DIN lang, A6, A5, A4; Beschnitt, Sicherheitsabstand, Schnittmarken; Vorder-/Rückseite; Vorlagen, Text, Bilder, Logo als Vektor; Raster und Hilfslinien; Druck-PDF (TrimBox/BleedBox, mit PDF-Parser geprüft) und PNG; CMYK-Hinweis
- [x] Verkaufsseiten: Abschnitte Kopf, Vorteile, Preis, Stimmen, FAQ, Handlungsaufruf; Vorschau Handy/Desktop; Farben aus dem Logo; eigenständiges HTML/CSS; axe-Prüfung; Pflichtangaben; Veröffentlichen nur über „Webseite bauen“ nach „Ja“
- [x] Newsletter: Block-Editor, E-Mail-HTML mit Tabellen, Inline-Stilen, 600 px; Vorschau hell/dunkel/Handy; Abmeldelink und Absender Pflicht; Textfassung; .html und .eml (mit MIME-Parser geprüft); Versand nur über „E-Mails & Termine“ nach „Ja“, an genau eine Adresse
- [x] je Studio KI-Fachaktion (Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt), Echtlauf mit lokaler KI, Rot-Protokoll, Studiobild (FLUX.2 klein lokal), Render-Bilder selbst angesehen, Doku-Dateien, Katalog erneuert
- [x] gezielte Testläufe grün (Zahlen im Bericht); kein Volltest
**Nicht tun:** nichts senden, veröffentlichen oder kaufen; keine Massenversendung; Claude nur über das Abo; gemeinsame Listen nur am Ende ergänzen; kein Merge, kein Release, kein force-push.
**Am Ende:** Branch pushen, Bericht `tasks/T-0820b-business.bericht.md`.
