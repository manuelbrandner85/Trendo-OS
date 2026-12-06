# STUDIO-SALESPAGE-01 – Verkaufsseiten: Funktionskatalog

Funktionen nach den Vorbildern (Webflow, Unbounce, Framer, Carrd – nur Funktionen und Bedienkonzept, Clean-Room), Stand 06.12.2026 (T-0820b).
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse. Vorbild-Analyse: `docs/claude/vorbilder/verkaufsseite-webflow-unbounce.md`, Anforderungen: `docs/nachbau/verkaufsseiten/anforderungen.md`.

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| VS-01 | Abschnitte: Kopf mit Angebot, Vorteile, Preise, Kundenstimmen, Häufige Fragen, Handlungsaufruf, freier Text | Webflow, Unbounce | umgesetzt | T0820bGestalten_Ui |
| VS-02 | Abschnitte hinzufügen, nach oben/unten schieben, kopieren, löschen (auch per Rechtsklick), jeder Schritt rückgängig | Webflow Navigator | umgesetzt | T0820bGestalten_Ui |
| VS-03 | Vorschau Desktop (1040 px) und Handy (390 px) aus demselben Inhalt | Framer/Webflow Breakpoints | umgesetzt | T0820bGestalten_Ui |
| VS-04 | Farben aus dem Logo (offenes Logo in „Logos & Marken“ oder Bilddatei SVG/PNG/JPEG) als ein Rückgängig-Schritt | Canva Brand Kit | umgesetzt | T0820b_Verkaufsseite |
| VS-05 | Globale Stile: Haupt-, Akzent-, Hintergrund- und Schriftfarbe, Schriftart; Kontrast wird gemessen (mindestens 4,5:1) | Webflow globale Stile | umgesetzt | T0820b_Verkaufsseite |
| VS-06 | Pflichtangaben: Impressum (§ 5 DDG) und Datenschutz – ohne sie keine Übergabe | rechtliche Praxis | umgesetzt | T0820b_Verkaufsseite |
| VS-07 | Seitentitel und Kurzbeschreibung für Suchmaschinen | Webflow SEO-Einstellungen | umgesetzt | T0820b_Verkaufsseite |
| VS-08 | Eigenständiges HTML mit CSS (eine Datei oder Ordner index.html + style.css), ohne Skript | Webflow Code-Export | umgesetzt | T0820b_Verkaufsseite |
| VS-09 | Barrierefreiheit prüfen mit axe-core (lokal, nichts geht ins Netz) | Webflow Audits | umgesetzt | T0820b_Verkaufsseite |
| VS-10 | Unsichere Links (javascript:, data:) und HTML im Text werden entschärft; Bild ohne Beschreibung ist ein Fehler | – | umgesetzt | T0820b_Verkaufsseite |
| VS-11 | Veröffentlichen über „Webseite bauen“ – dort entscheidet das Freigabe-Tor mit „Ja“ | Carrd/Webflow Publish | umgesetzt | T0820bGestalten_Ui |
| VS-12 | KI-Fachaktion „Abschnitt anlegen“: Vorschau, „Ja, behalten“, ein Schritt; Pflichtangaben und Farben gesperrt | – | umgesetzt | T0820bGestalten_Ui |
| VS-13 | A/B-Varianten, Formular mit Einwilligung, Tablet-Ansicht, Elemente je Gerät ausblenden | Unbounce, Webflow | geplant | – |
