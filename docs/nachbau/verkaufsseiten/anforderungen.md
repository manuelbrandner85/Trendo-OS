# Verkaufsseiten – Anforderungen (Clean-Room)

Paket T-0820b „Gestalten“, Etappe 0.9.138 Business & Geld (Freigabe 06.12.2026). Id `STUDIO-SALESPAGE-01`, Programm `verkaufsseite-programm`.

## Vorbilder (nur Bedienkonzept und Funktionsumfang)

| Vorbild | Warum | Lizenz / Zugang | Quelle (abgerufen 06.12.2026) |
|---|---|---|---|
| Webflow | Breakpoint-Vorschau und sauberer HTML/CSS-Export | proprietär | help.webflow.com/hc/en-us/articles/33961386739347 |
| Unbounce | auf Abschluss ausgelegte Abschnitte, eigene Handy-Ansicht | proprietär | documentation.unbounce.com/hc/en-us/articles/115005753203 |
| Framer | Breakpoints 1200/810/390 px | proprietär | framer.com/blog/responsive-breakpoints/ |
| Carrd | eine Seite, bewusst einfach | proprietär | carrd.co/docs/pro/features |

Wiederverwendet: axe-core-Prüfung (`AxeCheck`, axe-core 4.14.0 + jsdom 30.1.3, lokal), Import und Freigabe-Tor von „Webseite bauen“ (`WebDesignImportHtml`), Kontrast aus `LogoKit`. Keine Rechtsberatung, nichts wird ohne „Ja“ veröffentlicht.

## Anforderungen

| ID | Funktion | Erwartetes Verhalten | Prüfung | Quelle | Stufe |
|---|---|---|---|---|---|
| VS-01 | Abschnitte | Kopf, Vorteile, Preise, Kundenstimmen, Häufige Fragen, Handlungsaufruf, freier Text | UI `Verkaufsseite_klick_bis_datei` | Unbounce | 1 |
| VS-02 | Ordnen | hinzufügen, nach oben/unten (auch Rechtsklick), kopieren, löschen; je ein Rückgängig-Schritt | UI `Verkaufsseite_klick_bis_datei` | Webflow | 1 |
| VS-03 | Vorschau | Desktop 1040 px und Handy 390 px aus demselben Modell; „Im Browser ansehen“ öffnet das echte HTML | UI `Verkaufsseite_klick_bis_datei`, Render-Bilder | Framer | 1 |
| VS-04 | Farben aus dem Logo | offenes Logo oder Datei (SVG/PNG/JPEG) → Haupt- und Akzentfarbe, ein Schritt | Core `Farben_aus_logo`, UI `Verkaufsseite_farben_axe` | Canva Brand Kit | 1 |
| VS-05 | Kontrast | Schrift/Hintergrund und Knopf mindestens 4,5:1, sonst Fehler | Core `Pruefung_und_sicherheit` | WCAG 2.2 AA | 1 |
| VS-06 | Pflichtangaben | Anbieter, Anschrift, E-Mail (Impressum, § 5 DDG), Datenschutzhinweis; ohne sie nicht bereit | Core `Pruefung_und_sicherheit` | IHK-Merkblatt | 1 |
| VS-07 | Suchmaschinen | Seitentitel und Kurzbeschreibung als title/meta description | Core `Html_und_ordner` | Webflow SEO | 1 |
| VS-08 | Eigenständiges HTML | lang="de", genau ein h1, main, Impressum/Datenschutz im Fuß, kein Skript; eine Datei oder Ordner mit index.html + style.css | Core `Html_und_ordner`, UI `Verkaufsseite_klick_bis_datei` | Webflow Export | 1 |
| VS-09 | axe-Prüfung | Kopie im Temp-Ordner, axe-core prüft, Kopie wird gelöscht; Ergebnis in Alltagssprache | Core `Axe_echt` (echt: 52 Regeln, 0 Befunde), UI `Verkaufsseite_farben_axe` | Webflow Audits | 1 |
| VS-10 | Sicherheit | javascript:/data:-Links und HTML im Text werden entschärft, Bild ohne Beschreibung ist ein Fehler | Core `Pruefung_und_sicherheit`, UI `Verkaufsseite_farben_axe` | – | 1 |
| VS-11 | Veröffentlichen | Übergabe an „Webseite bauen“ nur, wenn bereit; dort entscheidet das Freigabe-Tor mit „Ja“ | UI `Verkaufsseite_klick_bis_datei` | Carrd/Webflow | 1 |
| VS-12 | KI-Fachaktion | „Abschnitt anlegen“: Vorschau, „Ja, behalten“, ein Schritt; unsichere Links werden #kontakt; Pflichtangaben und Farben gesperrt | UI `Verkaufsseite_ki`, Echtlauf `Real_local_ki` | – | 1 |

## Nicht gebaut (nächste Schritte)
- Kontaktformular mit Einwilligung, A/B-Varianten, Tablet-Ansicht, Ausblenden je Gerät, Bildverkleinerung beim Export.
