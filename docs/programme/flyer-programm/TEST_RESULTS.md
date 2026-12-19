# Flyer & Visitenkarten – Testergebnisse

Studio: Flyer & Visitenkarten (STUDIO-PRINT-01) · Bereich: Business & Geld · Seite: `flyer-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 5 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0820b ECHT: lokale KI (Ollama) – Visitenkarten-Text, Abschnitt der Verkaufsseite und Newsletter-Text je mit Vorschau, „Ja, behalten“ und Rückgängig (nur mit TRENDO_T0820B_ECHT) | übersprungen |
| T-0820b Flyer KI: „druck.text“ – Vorschau ändert nichts, „Ja, behalten“ setzt Text in den Sicherheitsbereich (ein Schritt), Rückgängig nimmt ihn heraus (KI ersetzt) | ✓ bestanden |
| T-0820b Flyer: Beispiel A5 – Text außerhalb des Sicherheitsabstands meldet die Druckprüfung, Klick auf den Befund wählt die Form; CMYK schaltet das PDF auf k/K-Farben | ✓ bestanden |
| T-0820b Flyer: leere Visitenkarte → erster Schritt setzt Text → Rückseite → Beschnitt 2 mm getippt → Logo aus „Logos & Marken“ → Druck-PDF (TrimBox 85 × 55 mm, 2 Seiten) und PNG 300 dpi (1004 × 650) → Rückgängig | ✓ bestanden |
| T-0830 (3) Autosichern mitten im Wort nimmt den Cursor nicht weg: danach geht das Tippen im selben Feld weiter | ✓ bestanden |
| T-0830 (4) Flyer „Beschnitt“: Ungültiges wird beim Namen gemeldet und bleibt stehen; der alte Wert bleibt im Dokument | ✓ bestanden |
