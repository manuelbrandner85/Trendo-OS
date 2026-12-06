# Preise kalkulieren – Umsetzungsstand

Studio: Preise kalkulieren (STUDIO-PRICING-01) · Bereich: Business & Geld · Seite: `preise-programm` · Stand: 0.9.137 (Stand 6d74388)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| PR-01 | Zuschlagskalkulation Material + MGK, Lohn + FGK, Verwaltung, Vertrieb, Wagnis, Gewinn (von Hand nachgerechnet) | Implementiert | `T0820a_Geld` |
| PR-02 | Skonto und Rabatt im Hundert, Umsatzsteuer bis Listenpreis brutto | Implementiert | `T0820a_Geld` |
| PR-03 | Zuschläge ändern rechnet Schema, Kennzahlen und Diagramm sofort durch | Implementiert | `T0820aGeld_Ui` |
| PR-04 | Rückwärtsrechnung vom Marktpreis | Implementiert | `T0820a_Geld` |
| PR-05 | Staffelpreise (ab Menge, Nachlass) | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| PR-06 | Deckungsbeitrag je Stück und Quote, Ampel gegen eigene Mindestmarge | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| PR-07 | Gewinnschwelle mit Diagramm (Erlös- und Kostenlinie) | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| PR-08 | Mehrere Varianten, kopieren, löschen, vergleichen | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| PR-09 | Export XLSX mit echten Formeln – LibreOffice Calc rechnet Selbstkosten, Listenpreis und Gewinnschwelle selbst nach | Implementiert | `T0820a_Geld, T0820a_Fremd` |
| PR-10 | Export CSV und PDF mit Diagramm (qpdf geprüft) | Implementiert | `T0820a_Geld, T0820a_Fremd` |
| PR-11 | Speichern und Laden, Beispielwerte als erster Schritt | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| PR-12 | KI legt eine Variante an – Trendo rechnet (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); Unsinn abgelehnt | Implementiert | `T0820aGeld_Ui` |
| PR-13 | Variantenname (auch von der KI) wird in CSV und XLSX nie zur Formel; Formeln schreibt nur Trendo selbst | Implementiert | `T0820a_Sicherheit` |
| PR-14 | Positionen/Leistungsverzeichnis und Nachkalkulation Soll/Ist | Geplant | `–` |

0 von 14 Funktionen getestet.
