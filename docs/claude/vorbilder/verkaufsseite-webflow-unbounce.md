# Vorbild-Analyse Verkaufsseiten: Webflow, Unbounce, Framer, Carrd (Clean-Room)

- Programme: „Verkaufsseiten“
- Vorbilder: Webflow (Breakpoint-Vorschau, sauberer HTML/CSS-Export), Unbounce (auf Abschluss ausgelegt, eigene Handy-Ansicht, A/B-Tests), Framer (Breakpoints 1200/810/390 px), Carrd (bewusst einfach, eine Seite), Elementor (GPLv3, nur Bedienkonzept angesehen)
- Werkzeug: Funktionsumfang aus öffentlicher Doku und Hilfe-Seiten, abgerufen am 06.12.2026; kein fremder Code, keine fremden Vorlagen oder Texte. Trendo-Stand aus dem Code und den Tests T0820b_Verkaufsseite / T0820bGestalten_Ui (T-0820b).
- Quellen: help.webflow.com/hc/en-us/articles/33961386739347 · help.webflow.com/hc/en-us/articles/33961260724243 · documentation.unbounce.com/hc/en-us/articles/115005753203 · framer.com/blog/responsive-breakpoints/ · carrd.co/docs/pro/features · ihk.de (Impressumspflicht, § 5 DDG)

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Fertige Abschnitte: Kopf mit Angebot, Vorteile, Preise, Kundenstimmen, Häufige Fragen, Handlungsaufruf, freier Text
- ✓ Abschnitte hinzufügen, verschieben, kopieren, löschen – jeder Schritt rückgängig
- ✓ Vorschau Desktop und Handy aus demselben Inhalt; „Im Browser ansehen“ zeigt die echte Seite
- ✓ Globale Farben und Schrift, Farben aus dem Logo, Kontrast gemessen (mindestens 4,5:1)
- ✓ Seitentitel und Kurzbeschreibung für Suchmaschinen
- ✓ Export als eigenständiges HTML/CSS (eine Datei oder Ordner für den Webspace), ohne Skript
- ✓ Barrierefreiheit prüfen mit axe-core, lokal
- ✓ Pflichtangaben Impressum und Datenschutz, ohne sie keine Übergabe
- ✓ Veröffentlichen über „Webseite bauen“ mit dem dortigen Freigabe-Tor
- ◐ Bilder: im Kopf und je Abschnitt, aber ohne Zuschnitt oder Verkleinerung
- ✗ Tablet-Ansicht, Elemente je Gerät ausblenden
- ✗ Formular mit Datenschutz-Einwilligung, A/B-Varianten

## Bedienkonzept (Profi-Bauplan A1–A3)
Wie in Webflow: Abschnittsliste links, Eigenschaften des gewählten Abschnitts in der Mitte, Umschalter Bearbeiten / Desktop / Handy oben, Seiten- und Farbeinstellungen im Inspektor. Wie bei Carrd bleibt alles auf einer Seite und in Alltagswörtern.

## Nächste Schritte
1. Kontaktformular mit Einwilligungstext (Daten bleiben beim Seitenbetreiber, kein Trendo-Server)
2. Tablet-Ansicht und „auf dem Handy ausblenden“ je Abschnitt
3. Bilder beim Export verkleinern (WebP) und zuschneiden
