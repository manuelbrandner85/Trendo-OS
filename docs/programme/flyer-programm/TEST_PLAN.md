# Flyer & Visitenkarten – Testplan

Studio: Flyer & Visitenkarten (STUDIO-PRINT-01) · Bereich: Business & Geld · Seite: `flyer-programm` · Stand: 0.9.154 (Stand 8272234)

6 Tests sprechen dieses Programm an.

- T-0820b ECHT: lokale KI (Ollama) – Visitenkarten-Text, Abschnitt der Verkaufsseite und Newsletter-Text je mit Vorschau, „Ja, behalten“ und Rückgängig (nur mit TRENDO_T0820B_ECHT)
- T-0820b Flyer KI: „druck.text“ – Vorschau ändert nichts, „Ja, behalten“ setzt Text in den Sicherheitsbereich (ein Schritt), Rückgängig nimmt ihn heraus (KI ersetzt)
- T-0820b Flyer: Beispiel A5 – Text außerhalb des Sicherheitsabstands meldet die Druckprüfung, Klick auf den Befund wählt die Form; CMYK schaltet das PDF auf k/K-Farben
- T-0820b Flyer: leere Visitenkarte → erster Schritt setzt Text → Rückseite → Beschnitt 2 mm getippt → Logo aus „Logos & Marken“ → Druck-PDF (TrimBox 85 × 55 mm, 2 Seiten) und PNG 300 dpi (1004 × 650) → Rückgängig
- T-0830 (3) Autosichern mitten im Wort nimmt den Cursor nicht weg: danach geht das Tippen im selben Feld weiter
- T-0830 (4) Flyer „Beschnitt“: Ungültiges wird beim Namen gemeldet und bleibt stehen; der alte Wert bleibt im Dokument
