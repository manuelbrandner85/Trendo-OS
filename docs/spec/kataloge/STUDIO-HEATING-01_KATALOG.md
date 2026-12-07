# STUDIO-HEATING-01 – Heizung & Energie: Funktionskatalog

Funktionen nach den Vorbildern (Heizlast- und Heizkörperrechner, Energiesparkonto – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/heizung-energie-rechner.md`), Stand 07.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823a_Haus = Kern, T0823aHaus_Ui = Oberfläche mit Test-Ersatz oder Testserver auf 127.0.0.1).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| HZ-01 | Räume mit Wänden, Fenstern, Dach, Boden; U-Werte nach Baujahr aus amtlicher Tabelle | Heizlastrechner | Stichproben aus BAnz AT 04.12.2020 B1 | umgesetzt | T0823a_Haus |
| HZ-02 | Heizlast je Raum und Haus als Überschlag (Bauteile und Lüften) | Heizlastrechner | Handrechnung 840 W + 255 W | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HZ-03 | Heizkörper bei anderer Vorlauftemperatur, Warnung „zu klein“ | Heizkörperrechner | 1000 W geben bei 55/45 rund 511 W | umgesetzt | T0823a_Haus |
| HZ-04 | Gegenprobe der Heizlast aus dem Verbrauch | – | Ansicht | umgesetzt | T0823aHaus_Ui |
| HZ-05 | Zähler mit Ständen, Zählerwechsel, mehrere Energiearten | Energiesparkonto | 100 + 50 m³ über den Wechsel | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HZ-06 | Monatsvergleich mit dem Vorjahr als Diagramm | Energiesparkonto | Ansicht | umgesetzt | T0823aHaus_Ui |
| HZ-07 | Witterungsbereinigung mit Gradtagen, Warmwasser getrennt | Energiesparkonto | 20.000 kWh werden 21.700 | umgesetzt | T0823a_Haus |
| HZ-08 | Heizarten vergleichen: Energie, Kosten, Anschaffung, CO2; Preise trägt die Person ein | Heizkostenvergleich | Wärmepumpe und Gas von Hand | umgesetzt | T0823a_Haus |
| HZ-09 | Maßnahmen vergleichen (Dämmung): neuer U-Wert, Ersparnis | Heizlastrechner | U 1,0 mit 14 cm ergibt 0,20 | umgesetzt | T0823a_Haus |
| HZ-10 | Einlesen: Zählerstände, Gradtage (auch DWD-Spalten) mit Fehler je Zeile | Energiesparkonto | eigene CSV hin und zurück | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HZ-11 | Bericht als PDF, Tabellen als CSV | Energiesparkonto | Dateien entstehen | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HZ-12 | Ansicht „Rechenwege“ mit Formel, Quelle und Stand | – | jede Ansicht zeigt Ergebnis und Quelle | umgesetzt | T0823aHaus_Ui |
| HZ-13 | KI legt einen Raum an (Vorschau, Ja, Rückgängig) | – | KiCheck, Echtlauf | umgesetzt | T0823a_Haus, T0823aHaus_Ui |
| HZ-14 | Normberechnung nach DIN EN 12831, hydraulischer Abgleich, Förderantrag | Fachprogramme | – | fehlt (bewusst) | – |
