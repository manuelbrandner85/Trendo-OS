# Verträge-Ordner – Umsetzungsstand

Studio: Verträge-Ordner (STUDIO-CONTRACTS-01) · Bereich: Arbeiten & Büro · Seite: `vertraege-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| CON-01 | Vertrag erfassen: Anbieter, Kategorie, Kundennummer, Beginn, Mindestlaufzeit, Verlängerung, Frist, Kosten mit Zahlweise, Notiz | Implementiert | `BueroStudios_Ui, BueroAusbau_Ui` |
| CON-02 | „Spätestens kündigen bis“ mit Monatsende, Schaltjahr, Wochen und Tagen | Implementiert | `BueroTests, T0829eVertraegeTests, T0829e2_Ui` |
| CON-03 | Nächstes Vertragsende: zum Laufzeitende, Monatsende, Quartalsende oder jederzeit; automatische Verlängerung; verstrichene Frist wird gesagt | Implementiert | `BueroTests, T0829eVertraegeTests, T0829eVertraege_Ui` |
| CON-04 | Fristen-Ampel und Sortierung nach Dringlichkeit | Implementiert | `BueroTests, BueroStudios_Ui` |
| CON-05 | Kosten pro Monat, Jahr und Kategorie, Kosten je Monat eines Jahres als Säulen; Ersparnis durch Kündigungen | Implementiert | `BueroTests, T0829eVertraegeTests, T0829eVertraege_Ui` |
| CON-06 | Erinnerung als Kalenderdatei mit Alarm vorher | Implementiert | `BueroTests, BueroStudios_Ui` |
| CON-07 | Kündigungsschreiben als Brief-Entwurf (an „Briefe schreiben“ oder PDF), nichts wird versendet | Implementiert | `BueroTests, BueroStudios_Ui, BueroAusbau_Ui` |
| CON-08 | Als gekündigt markieren, rückgängig möglich | Implementiert | `BueroStudios_Ui` |
| CON-09 | KI-Auftrag ohne Nebenwirkung (Trendo kündigt nicht selbst) | Implementiert | `BueroTests` |
| CON-10 | Vertragsdokumente im Ordner ablegen und wiederfinden | In Arbeit | `T0829eVertraegeTests, T0829eVertraege_Ui` |
| CON-11 | Hinweise auf Sonderkündigungsrecht als Prüfpunkte je Kategorie | In Arbeit | `T0829eVertraegeTests` |
| CON-12 | Verträge aus Kontoumsätzen oder dem Haushaltsbuch vorschlagen | Geplant | `–` |
| CON-13 | Tarifvergleich / Wechselvorschlag bei teuren Verträgen | Geplant | `–` |
| CON-14 | Zeitstrahl mit letztem Kündigungstag und Ende je Vertrag | Implementiert | `T0829eVertraege_Ui` |
| CON-15 | Fristenkalender je Monat: Kündigungstage, Enden, Zahltage | Implementiert | `T0829eVertraegeTests, T0829eVertraege_Ui` |
| CON-16 | Suchen und nach Kategorie filtern | Implementiert | `T0829eVertraege_Ui` |

0 von 16 Funktionen getestet.
