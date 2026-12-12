# STUDIO-CONTRACTS-01 – Verträge-Ordner: Funktionskatalog

Funktionen nach den Vorbildern (Volders, Aboalarm, Finanzguru – nur Funktionen aus Produktseiten, App-Store-Texten und Testberichten, Clean-Room; Analyse `docs/claude/vorbilder/vertraege-volders-aboalarm.md`, Anforderungen `docs/nachbau/vertraege/anforderungen.md`; Quellen volders.de, aboalarm.de, finanzguru.de, gegengeprüft 12.12.2026), Stand 12.12.2026.
Abgrenzung: „Geld“ (SPEC-11) führt das Haushaltsbuch; hier stehen Laufzeiten, Fristen und Kündigungen.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (BueroTests = Kern, BueroStudios_Ui / BueroAusbau_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| CON-01 | Vertrag erfassen: Anbieter, Kategorie, Kundennummer, Beginn, Mindestlaufzeit, Verlängerung, Frist, Kosten mit Zahlweise, Notiz | Volders | umgesetzt | Felder über die Oberfläche getippt und gespeichert | BueroStudios_Ui, BueroAusbau_Ui |
| CON-02 | „Spätestens kündigen bis“ mit Monatsende, Schaltjahr, Wochen und Tagen | Volders, Aboalarm | umgesetzt | 30.06./3 Monate → 31.03.; 28.02./1 Monat → 31.01. | BueroTests |
| CON-03 | Nächstes Vertragsende aus Mindestlaufzeit und Verlängerung; unbefristet zum Monatsende | Volders | umgesetzt | verpasste Frist → nächste Verlängerung; ungültiger Beginn meldet sich | BueroTests |
| CON-04 | Fristen-Ampel und Sortierung nach Dringlichkeit | Aboalarm | umgesetzt | rot ≤ 14 Tage, gelb ≤ 60, grau gekündigt | BueroTests, BueroStudios_Ui |
| CON-05 | Kosten pro Monat, Jahr und Kategorie; Ersparnis durch Kündigungen | Finanzguru | umgesetzt | Quartal/Jahr umgerechnet, einmalig zählt nicht | BueroTests, BueroStudios_Ui |
| CON-06 | Erinnerung als Kalenderdatei mit Alarm vorher | Volders | umgesetzt | ical.net liest Termin und Alarm | BueroTests, BueroStudios_Ui |
| CON-07 | Kündigungsschreiben als Brief-Entwurf (an „Briefe schreiben“ oder PDF), nichts wird versendet | Aboalarm | umgesetzt | Kundennummer und Kündigungsdatum im Brief | BueroTests, BueroStudios_Ui, BueroAusbau_Ui |
| CON-08 | Als gekündigt markieren, rückgängig möglich | Volders | umgesetzt | Ampel grau, Kosten fallen ab Ende weg | BueroStudios_Ui |
| CON-09 | KI-Auftrag ohne Nebenwirkung (Trendo kündigt nicht selbst) | – | umgesetzt | Adapter verändert nichts | BueroTests |
| CON-10 | Vertragsdokumente im Ordner ablegen und durchsuchen | Volders | teilweise | Dokumente werden nur verknüpft, nicht kopiert und nicht durchsucht | – |
| CON-11 | Hinweise auf Sonderkündigungsrecht (Preiserhöhung, Umzug) als Prüfpunkte | Aboalarm, Volders | offen | heute nur ein fester Hinweistext | – |
| CON-12 | Verträge aus Kontoumsätzen oder dem Haushaltsbuch vorschlagen | Finanzguru | offen | – | – |
| CON-13 | Tarifvergleich / Wechselvorschlag bei teuren Verträgen | Volders, Finanzguru | offen | – | – |
