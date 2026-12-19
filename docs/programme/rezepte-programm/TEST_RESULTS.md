# Rezepte & Ernährung – Testergebnisse

Studio: Rezepte & Ernährung (STUDIO-RECIPE-01) · Bereich: Wissen & Lernen · Seite: `rezepte-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 15 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0787 ECHT: lokale KI (Ollama) macht aus einem eingefügten Rezepttext ein Rezept im offenen Buch – Vorschau, „Ja, behalten“, Nährwerte vom Kern, Rückgängig (nur mit TRENDO_T0787_ECHT) | übersprungen |
| T-0787 Fremddatei: gespeicherte Rezeptseite mit JSON-LD (@graph, HowToSection) über „Rezept öffnen …“ einlesen, Datei unverändert; Rechtsklick wählt anderes Lebensmittel; Einfach zeigt die Grundbefehle | ✓ bestanden |
| T-0787 G1 (V10): in „Einfach“ – Bedienstufe über „Mehr Werkzeuge“ und „Ansicht ▸ Bedienstufe“, jede weitere Ausgabe über „Datei ▸ Exportieren“ (schreibt die Datei) | ✓ bestanden |
| T-0787 G2: „Rezept öffnen …“ mit bösartiger 20-MB-Seite – Einlesen im Hintergrund, nach wenigen Sekunden ehrliche Meldung, nichts angelegt | ✓ bestanden |
| T-0787 G5: Zutat mit Heilversprechen aus der Fachaktion wird nicht übernommen; Hinweis bei mehrdeutiger Menge beim Tippen | ✓ bestanden |
| T-0787 KI schreibt ein Rezept ins offene Buch: Vorschau ändert nichts, „Ja, behalten“ legt es an (ein Rückgängig-Schritt, Nährwerte vom Kern), Rückgängig nimmt es heraus; Heilversprechen wird abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0787 R2-1: KI-Aktion mit „1.500 kg Mehl“ – Zutat mit „Menge prüfen“ markiert und Hinweis in der Meldung | ✓ bestanden |
| T-0787 R2-2/R2-6: Sperre – solange ein Einlesen läuft, startet kein zweites (Doppelklick, Ablegen); danach geht es wieder | ✓ bestanden |
| T-0787 R2-2: Buch geschlossen, während die Datei gelesen wird – nichts übernommen, ehrliche Meldung | ✓ bestanden |
| T-0787 R3-5: drei Dateien ablegen/einlesen, zwei davon fehlerhaft – „1 von 3 Dateien eingelesen“ mit Name und Grund je Fehler, die gute Datei ist übernommen | ✓ bestanden |
| T-0787 R3-6: Sperre schon vor dem Dateidialog – ein zweiter Klick auf „Rezept öffnen …“ öffnet keinen zweiten Dialog | ✓ bestanden |
| T-0787 Rezepte: leeres Buch → „Erstes Rezept anlegen“ → Name, Zutaten, Schritte tippen → Tabelle mit Gramm/kcal → für 8 anzeigen und übernehmen (ein Rückgängig-Schritt) → PDF, JSON-LD, HTML, DOCX | ✓ bestanden |
| T-0787 Wochenplan und Einkaufsliste über die Oberfläche: Rezept aus Text, auf Tage legen, Liste zusammengefasst, abhaken, eigener Eintrag, Rechtsklick „auf Freitag“, Export PDF und CSV | ✓ bestanden |
| T-0801 P7 (Befund T-0787): in „Einfach“ nach „Mehr Werkzeuge“ passt die Kopfzeile bei 1600 px – die Stufenwahl ragt nicht rechts hinaus und ist echt klickbar | ✓ bestanden |
| T-0813 K1 S1 Rezepte „Kochbuch“: schreibt „Titel – Kochbuch.pdf“ – liegt diese Datei schon da, bleibt sie byte-gleich und Claude legt „Titel (2) – Kochbuch.pdf“ ohne Karte an (T-0825d) | ✓ bestanden |
| T-0813 K1 S1 Werkzeug „exportieren“ mit Einkaufsliste: „Liste – Einkaufsliste.txt“ ist schon da – sie bleibt byte-gleich, Claude bekommt einen freien Namen | ✓ bestanden |
