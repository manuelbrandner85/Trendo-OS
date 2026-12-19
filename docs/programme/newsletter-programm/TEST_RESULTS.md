# Newsletter gestalten – Testergebnisse

Studio: Newsletter gestalten (STUDIO-NEWSLETTER-01) · Bereich: Business & Geld · Seite: `newsletter-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 4 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0820b ECHT: lokale KI (Ollama) – Visitenkarten-Text, Abschnitt der Verkaufsseite und Newsletter-Text je mit Vorschau, „Ja, behalten“ und Rückgängig (nur mit TRENDO_T0820B_ECHT) | übersprungen |
| T-0820b Newsletter KI: „newsletter.text“ schreibt Betreff und Text (Vorschau, „Ja, behalten“, ein Schritt), Knopf ohne https fällt weg, Abmeldelink bleibt gesperrt (KI ersetzt) | ✓ bestanden |
| T-0820b Newsletter → „E-Mails & Termine“: Entwurf mit dem gestalteten HTML, zwei Empfänger abgelehnt, ein Empfänger erst nach „Ja, jetzt senden“ – gesendet wird genau das Newsletter-HTML | ✓ bestanden |
| T-0820b Newsletter: leer → Kopf → Text → Pflichtangaben getippt → Vorschau hell/dunkel/Handy → Textfassung selbst → HTML, .eml (MIME geparst) und .txt | ✓ bestanden |
| T-0820k K2/K9 (UI): X-Zähler sagt „gewichtet“, Terminbuchung spricht von „Probe-Ansicht“ und „Kalenderdatei“, Platzhalter widerspruchsfrei, Beschriftungen umbrechen | ✓ bestanden |
