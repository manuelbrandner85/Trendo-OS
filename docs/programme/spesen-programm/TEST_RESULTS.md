# Belege & Spesen – Testergebnisse

Studio: Belege & Spesen (STUDIO-EXPENSE-01) · Bereich: Business & Geld · Seite: `spesen-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 15 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0820a ECHT: lokale KI (Ollama) in allen drei Studios – Mahntext, Beleg zuordnen, Variante anlegen; je Vorschau, „Ja, behalten“, Prüfung, Rückgängig (nur mit TRENDO_T0820A_ECHT) | übersprungen |
| T-0820a KiCheck: Mahnungen erlauben der KI nur den Text, Spesen nur Kategorie/Satz/Händler, Preise nur neue Varianten – Fremdänderungen werden abgelehnt | ✓ bestanden |
| T-0820a Mahnungen KI: Vorschau ändert nichts, „Ja, behalten“ setzt nur den Text (ein Rückgängig-Schritt), Rückgängig nimmt ihn heraus; Drohung und erfundener Betrag werden abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0820a Mahnungen: Posten von Hand, Teilzahlung, Mahnsperre per Rechtsklick, CSV-Liste per Dialog, falsche Eingaben mit verständlicher Meldung, Einfach/Profi | ✓ bestanden |
| T-0820a Mahnungen: überfällige Rechnung aus „Geld“ → Mahnlauf (ein Rückgängig-Schritt) → PDF und Mahnliste → E-Mail-Entwurf erst nach Ja → Zahlung in „Geld“ beendet den Lauf | ✓ bestanden |
| T-0820a Preise KI: „variante.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt eine Variante an (Trendo rechnet), Rückgängig; Unsinn wird abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0820a Preise: Beispielwerte per erstem Schritt → Gewinnzuschlag tippen → Schema, Ampel, Gewinnschwelle, Diagramm → Staffel, Variante kopieren und vergleichen → XLSX mit Formeln, PDF, CSV | ✓ bestanden |
| T-0820a Sicherheit Spesen: Belegpfad aus dem Dokument – Netz-, Geräte- und fremde Pfade werden weder angezeigt noch geöffnet; ein Dateiname im Belege-Ordner geht | ✓ bestanden |
| T-0820a Spesen KI: „beleg.zuordnen“ – Vorschau ändert nichts, „Ja, behalten“ setzt Kategorie und Satz (ein Rückgängig-Schritt), Rückgängig; erfundene Kategorie wird abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0820a Spesen: Beleg-PDF per erstem Schritt (Text aus dem PDF, Original bleibt) → Reise mit Verpflegung und Kilometern, Frühstück kürzt → Abrechnung als PDF, CSV und DATEV-Stapel | ✓ bestanden |
| T-0820a Spesen: Belegfoto ohne Texterkennung → Beleg mit Datei und ehrlicher Hinweis; falscher Dateityp wird abgewiesen | ✓ bestanden |
| T-0820a Spesen: mit Tesseract dieses PCs werden Betrag und Datum vom Belegfoto gelesen (ohne Tesseract übersprungen) | übersprungen |
| T-0820i Namen: Verkaufsseiten und Belege & Spesen teilen keine Oberflächennamen; der Katalog erkennt den Baukasten nur bei den Verkaufsseiten | ✓ bestanden |
| T-0820k K5 (UI): Datei mit unpassenden Daten wird nicht still leer geöffnet und nicht überschrieben – Karte bietet eine Sicherungskopie an | ✓ bestanden |
| T-0820k W4/W5 Spesen (UI): „mit Übernachtung“ abwählen ergibt 14 €; DATEV ohne Berater/Mandant gesperrt, danach privat Ausgelegtes gegen 1755 | ✓ bestanden |
| T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche | ✓ bestanden |
| T-0822: ohne Knopfleiste – Hauptschritt in der Kopfzeile löst denselben Befehl aus wie der Menüeintrag, „Jetzt einrichten“ steht als Hinweiszeile und im Menü, Verlauf und Projektdaten öffnen aus dem Menü, Claude darf die Befehle weiter bedienen | ✓ bestanden |
