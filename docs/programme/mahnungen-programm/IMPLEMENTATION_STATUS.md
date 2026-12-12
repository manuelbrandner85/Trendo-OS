# Mahnungen – Umsetzungsstand

Studio: Mahnungen (STUDIO-DUNNING-01) · Bereich: Business & Geld · Seite: `mahnungen-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| MN-01 | Überfällige Rechnungen aus „Geld“ übernehmen (nicht doppelt) | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| MN-02 | Mahnlauf: Vorschläge „Jetzt mahnen“, Stufen Erinnerung → 1. → 2. Mahnung mit Fristen (ein Rückgängig-Schritt) | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| MN-03 | Verbraucher: Verzug ohne Hinweis erst durch Mahnung, erste Erinnerung ohne Gebühr | Implementiert | `T0820a_Geld` |
| MN-04 | Verzugszinsen 5/9 Prozentpunkte über Basiszins, je Basiszins-Halbjahr ein Abschnitt | Implementiert | `T0820a_Geld` |
| MN-05 | Basiszins-Tabelle als Einstellung mit Stand und Quelle; fehlender Satz meldet sich verständlich | Implementiert | `T0820a_Geld` |
| MN-06 | Mahngebühr je Stufe, B2B-Pauschale 40 € mit Anrechnung | Implementiert | `T0820a_Geld` |
| MN-07 | Mahnsperre je Posten (auch per Rechtsklick) | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| MN-08 | Zahlungseingang und Teilzahlung; Zahlung in „Geld“ beendet den Lauf | Implementiert | `T0820a_Geld, T0820aGeld_Ui` |
| MN-09 | Posten von Hand und Liste (CSV) einlesen, falsche Eingaben mit verständlicher Meldung | Implementiert | `T0820aGeld_Ui` |
| MN-10 | Mahnschreiben als PDF (qpdf geprüft) | Implementiert | `T0820a_Geld, T0820a_Fremd` |
| MN-11 | Mahnliste als CSV (in LibreOffice Calc geöffnet) | Implementiert | `T0820a_Fremd` |
| MN-12 | E-Mail-Entwurf in „E-Mails & Termine“ erst nach „Ja“ – nichts wird gesendet | Implementiert | `T0820aGeld_Ui` |
| MN-13 | KI schreibt den Mahntext (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); Drohung und erfundene Beträge abgelehnt | Implementiert | `T0820aGeld_Ui` |
| MN-14 | Exporte ohne Formel-Einschleusung: Freitexte (Rechnung, Kunde, Text) mit = + - @ am Anfang werden in der CSV entschärft, das Dokument bleibt unverändert | Implementiert | `T0820a_Sicherheit` |

0 von 14 Funktionen getestet.
