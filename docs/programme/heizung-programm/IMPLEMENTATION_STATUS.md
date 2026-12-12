# Heizung & Energie – Umsetzungsstand

Studio: Heizung & Energie (STUDIO-HEATING-01) · Bereich: Technik & Fachgebiete · Seite: `heizung-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| HZ-01 | Räume mit Wänden, Fenstern, Dach, Boden; U-Werte nach Baujahr aus amtlicher Tabelle | Implementiert | `T0823a_Haus` |
| HZ-02 | Heizlast je Raum und Haus als Überschlag (Bauteile und Lüften) | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HZ-03 | Heizkörper bei anderer Vorlauftemperatur, Warnung „zu klein“ | Implementiert | `T0823a_Haus` |
| HZ-04 | Gegenprobe der Heizlast aus dem Verbrauch | Implementiert | `T0823aHaus_Ui` |
| HZ-05 | Zähler mit Ständen, Zählerwechsel, mehrere Energiearten | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HZ-06 | Monatsvergleich mit dem Vorjahr als Diagramm | Implementiert | `T0823aHaus_Ui` |
| HZ-07 | Witterungsbereinigung mit Gradtagen, Warmwasser getrennt | Implementiert | `T0823a_Haus` |
| HZ-08 | Heizarten vergleichen: Energie, Kosten, Anschaffung, CO2; Preise trägt die Person ein | Implementiert | `T0823a_Haus` |
| HZ-09 | Maßnahmen vergleichen (Dämmung): neuer U-Wert, Ersparnis | Implementiert | `T0823a_Haus` |
| HZ-10 | Einlesen: Zählerstände, Gradtage (auch DWD-Spalten) mit Fehler je Zeile | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HZ-11 | Bericht als PDF, Tabellen als CSV | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HZ-12 | Ansicht „Rechenwege“ mit Formel, Quelle und Stand | Implementiert | `T0823aHaus_Ui` |
| HZ-13 | KI legt einen Raum an (Vorschau, Ja, Rückgängig) | Implementiert | `T0823a_Haus, T0823aHaus_Ui` |
| HZ-14 | Normberechnung nach DIN EN 12831, hydraulischer Abgleich, Förderantrag | Geplant | `–` |

0 von 14 Funktionen getestet.
