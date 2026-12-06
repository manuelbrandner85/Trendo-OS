# STUDIO-PRICING-01 – Preise kalkulieren: Funktionskatalog

Funktionen nach den Vorbildern (Streit V.1, Taifun, Lexware Handelskalkulation, Kalkulationsblätter der Handwerkskammern, CalcStar – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/preise-streit-lexware.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0820a_Geld = Kern, T0820aGeld_Ui = Oberfläche, T0820a_Fremd = Prüfung im Zielprogramm).

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| PR-01 | Zuschlagskalkulation Material + MGK, Lohn + FGK, Verwaltung, Vertrieb, Wagnis, Gewinn (von Hand nachgerechnet) | Streit V.1, Lehrbuch | umgesetzt | T0820a_Geld |
| PR-02 | Skonto und Rabatt im Hundert, Umsatzsteuer bis Listenpreis brutto | Lexware Handelskalkulation | umgesetzt | T0820a_Geld |
| PR-03 | Zuschläge ändern rechnet Schema, Kennzahlen und Diagramm sofort durch | Streit V.1 | umgesetzt | T0820aGeld_Ui |
| PR-04 | Rückwärtsrechnung vom Marktpreis | Lexware Rückwärtskalkulation | umgesetzt | T0820a_Geld |
| PR-05 | Staffelpreise (ab Menge, Nachlass) | bexio Mengenrabatt | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| PR-06 | Deckungsbeitrag je Stück und Quote, Ampel gegen eigene Mindestmarge | Taifun, Streit V.1 | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| PR-07 | Gewinnschwelle mit Diagramm (Erlös- und Kostenlinie) | CalcStar | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| PR-08 | Mehrere Varianten, kopieren, löschen, vergleichen | – | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| PR-09 | Export XLSX mit echten Formeln – LibreOffice Calc rechnet Selbstkosten, Listenpreis und Gewinnschwelle selbst nach | HWK-Rechenblätter | umgesetzt | T0820a_Geld, T0820a_Fremd |
| PR-10 | Export CSV und PDF mit Diagramm (qpdf geprüft) | – | umgesetzt | T0820a_Geld, T0820a_Fremd |
| PR-11 | Speichern und Laden, Beispielwerte als erster Schritt | – | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| PR-12 | KI legt eine Variante an – Trendo rechnet (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); Unsinn abgelehnt | – | umgesetzt | T0820aGeld_Ui |
| PR-13 | Variantenname (auch von der KI) wird in CSV und XLSX nie zur Formel; Formeln schreibt nur Trendo selbst | OWASP CSV Injection | umgesetzt | T0820a_Sicherheit |
| PR-14 | Positionen/Leistungsverzeichnis und Nachkalkulation Soll/Ist | Streit V.1, Taifun | fehlt (gehört ins Angebotsprogramm) | – |
