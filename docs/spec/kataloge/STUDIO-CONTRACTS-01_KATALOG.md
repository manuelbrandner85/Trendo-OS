# STUDIO-CONTRACTS-01 – Verträge-Ordner: Funktionskatalog

Funktionen nach den Vorbildern (Volders, Aboalarm, Finanzguru – nur Funktionen aus Produktseiten, App-Store-Texten und Testberichten, Clean-Room; Analyse `docs/claude/vorbilder/vertraege-volders-aboalarm.md`, Anforderungen `docs/nachbau/vertraege/anforderungen.md`; Quellen volders.de, aboalarm.de, finanzguru.de, gegengeprüft 12.12.2026), Stand 13.12.2026 (T-0829e).
Abgrenzung: „Geld“ (SPEC-11) führt das Haushaltsbuch; hier stehen Laufzeiten, Fristen und Kündigungen.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (BueroTests, T0829eVertraegeTests = Kern, T0829eVertraege_Ui, BueroStudios_Ui / BueroAusbau_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| CON-01 | Vertrag erfassen: Anbieter, Kategorie, Kundennummer, Beginn, Mindestlaufzeit, Verlängerung, Frist, Kosten mit Zahlweise, Notiz | Volders | umgesetzt | Felder über die Oberfläche getippt und gespeichert | BueroStudios_Ui, BueroAusbau_Ui |
| CON-02 | „Spätestens kündigen bis“ mit Monatsende, Schaltjahr, Wochen und Tagen | Volders, Aboalarm | umgesetzt | 30.06./3 Monate → 31.03.; 28.02./1 Monat → 31.01.; Gegenprobe über vier Jahre Tag für Tag; der Termin ist der letzte Tag, an dem die Kündigung beim Anbieter ankommen darf, so steht es auch in Liste und Vertrag | BueroTests, T0829eVertraegeTests, T0829e2_Ui |
| CON-03 | Nächstes Vertragsende: zum Laufzeitende, Monatsende, Quartalsende oder jederzeit; automatische Verlängerung; verstrichene Frist wird gesagt | Volders, Finanzguru | umgesetzt | verpasste Frist nennt altes und neues Ende; ungültiger Beginn meldet sich | BueroTests, T0829eVertraegeTests, T0829eVertraege_Ui |
| CON-04 | Fristen-Ampel und Sortierung nach Dringlichkeit | Aboalarm | umgesetzt | rot ≤ 14 Tage, gelb ≤ 60, grau gekündigt | BueroTests, BueroStudios_Ui |
| CON-05 | Kosten pro Monat, Jahr und Kategorie, Kosten je Monat eines Jahres als Säulen; Ersparnis durch Kündigungen | Finanzguru | umgesetzt | Quartal/Jahr umgerechnet, einmalig zählt nicht; Summe der Säulen = Jahreskosten | BueroTests, T0829eVertraegeTests, T0829eVertraege_Ui |
| CON-06 | Erinnerung als Kalenderdatei mit Alarm vorher | Volders | umgesetzt | ical.net liest Termin und Alarm | BueroTests, BueroStudios_Ui |
| CON-07 | Kündigungsschreiben als Brief-Entwurf (an „Briefe schreiben“ oder PDF), nichts wird versendet | Aboalarm | umgesetzt | Kundennummer und Kündigungsdatum im Brief | BueroTests, BueroStudios_Ui, BueroAusbau_Ui |
| CON-08 | Als gekündigt markieren, rückgängig möglich | Volders | umgesetzt | Ampel grau, Kosten fallen ab Ende weg | BueroStudios_Ui |
| CON-09 | KI-Auftrag ohne Nebenwirkung (Trendo kündigt nicht selbst) | – | umgesetzt | Adapter verändert nichts | BueroTests |
| CON-10 | Vertragsdokumente im Ordner ablegen und wiederfinden | Volders | teilweise | anhängen, in den Verträge-Ordner kopieren (Original bleibt), Suche nach Dateinamen; der Inhalt der Dokumente wird nicht durchsucht | T0829eVertraegeTests, T0829eVertraege_Ui |
| CON-11 | Hinweise auf Sonderkündigungsrecht als Prüfpunkte je Kategorie | Aboalarm, Volders | teilweise | feste Prüfpunkte nach Kategorie, keine Prüfung des Einzelfalls und keine Rechtsberatung | T0829eVertraegeTests |
| CON-12 | Verträge aus Kontoumsätzen oder dem Haushaltsbuch vorschlagen | Finanzguru | offen | – | – |
| CON-13 | Tarifvergleich / Wechselvorschlag bei teuren Verträgen | Volders, Finanzguru | offen | – | – |
| CON-14 | Zeitstrahl mit letztem Kündigungstag und Ende je Vertrag | Finanzguru | umgesetzt | Klick und Pfeiltasten wählen den Vertrag | T0829eVertraege_Ui |
| CON-15 | Fristenkalender je Monat: Kündigungstage, Enden, Zahltage | Finanzguru, Volders | umgesetzt | Einträge am richtigen Tag, Anklicken öffnet den Vertrag | T0829eVertraegeTests, T0829eVertraege_Ui |
| CON-16 | Suchen und nach Kategorie filtern | Finanzguru | umgesetzt | Liste und Zeitstrahl ziehen nach; 400 Verträge, 150 Zeilen auf einmal | T0829eVertraege_Ui |
