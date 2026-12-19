# Mahnungen – Testplan

Studio: Mahnungen (STUDIO-DUNNING-01) · Bereich: Business & Geld · Seite: `mahnungen-programm` · Stand: 0.9.154 (Stand 8272234)

15 Tests sprechen dieses Programm an.

- T-0820a ECHT: lokale KI (Ollama) in allen drei Studios – Mahntext, Beleg zuordnen, Variante anlegen; je Vorschau, „Ja, behalten“, Prüfung, Rückgängig (nur mit TRENDO_T0820A_ECHT)
- T-0820a KiCheck: Mahnungen erlauben der KI nur den Text, Spesen nur Kategorie/Satz/Händler, Preise nur neue Varianten – Fremdänderungen werden abgelehnt
- T-0820a Mahnungen KI: Vorschau ändert nichts, „Ja, behalten“ setzt nur den Text (ein Rückgängig-Schritt), Rückgängig nimmt ihn heraus; Drohung und erfundener Betrag werden abgelehnt (KI ersetzt)
- T-0820a Mahnungen: Posten von Hand, Teilzahlung, Mahnsperre per Rechtsklick, CSV-Liste per Dialog, falsche Eingaben mit verständlicher Meldung, Einfach/Profi
- T-0820a Mahnungen: überfällige Rechnung aus „Geld“ → Mahnlauf (ein Rückgängig-Schritt) → PDF und Mahnliste → E-Mail-Entwurf erst nach Ja → Zahlung in „Geld“ beendet den Lauf
- T-0820a Preise KI: „variante.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt eine Variante an (Trendo rechnet), Rückgängig; Unsinn wird abgelehnt (KI ersetzt)
- T-0820a Preise: Beispielwerte per erstem Schritt → Gewinnzuschlag tippen → Schema, Ampel, Gewinnschwelle, Diagramm → Staffel, Variante kopieren und vergleichen → XLSX mit Formeln, PDF, CSV
- T-0820a Sicherheit Spesen: Belegpfad aus dem Dokument – Netz-, Geräte- und fremde Pfade werden weder angezeigt noch geöffnet; ein Dateiname im Belege-Ordner geht
- T-0820a Spesen KI: „beleg.zuordnen“ – Vorschau ändert nichts, „Ja, behalten“ setzt Kategorie und Satz (ein Rückgängig-Schritt), Rückgängig; erfundene Kategorie wird abgelehnt (KI ersetzt)
- T-0820a Spesen: Beleg-PDF per erstem Schritt (Text aus dem PDF, Original bleibt) → Reise mit Verpflegung und Kilometern, Frühstück kürzt → Abrechnung als PDF, CSV und DATEV-Stapel
- T-0820a Spesen: Belegfoto ohne Texterkennung → Beleg mit Datei und ehrlicher Hinweis; falscher Dateityp wird abgewiesen
- T-0820a Spesen: mit Tesseract dieses PCs werden Betrag und Datum vom Belegfoto gelesen (ohne Tesseract übersprungen)
- T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche
- T-0830 (1) Mahnungen: Text in „Kunde“, dann sofort minimieren, wechseln oder schließen – kein Absturz, der Text steht im Dokument, das Fenster ist wirklich weg
- T-0830 (2) Hinweis „anderer Rechner“: nennt den Ort; „Nicht öffnen“ räumt ihn weg, „Diesem Ort vertrauen“ gibt genau diesen Ort frei; selbst Getipptes ist erlaubt
