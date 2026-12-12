# STUDIO-DAYPLAN-01 – Tagesplaner: Funktionskatalog

Funktionen nach den Vorbildern (Sunsama, Motion, Akiflow – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/tagesplaner-sunsama-motion.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| TP-01 | Aufgaben mit Dauer, Wichtigkeit, Frist – auch aus Text | Akiflow Eingang | umgesetzt | Aufgaben und Uhrzeiten aus Text gelesen | KreativKits4Tests |
| TP-02 | Automatische Planung um Termine, Pausenregel, Rest auf „Morgen“ | Motion Auto-Scheduling | umgesetzt | 300 Zufallstage ohne Überlappung, Grenzfälle | KreativKits4Tests, KreativStudios4_Ui |
| TP-03 | Zeitleiste: ziehen, Dauer an der Kante, Doppelklick, Rechtsklick, Pfeiltasten, Rückgängig | Sunsama Timeboxing | umgesetzt | echte Maus und Tasten, je Schritt rückgängig | T0719_KartenTagesplaner_Ui, T0730UiFixes_Ui |
| TP-04 | Von Hand verschobene Blöcke bleiben beim Neuplanen; „neu verteilen“ | Motion Neuplanung | umgesetzt | Block bleibt stehen | T0728_Bedienung_Ui |
| TP-05 | Termine aus dem Kalender, offene Aufgaben übernehmen | Sunsama Integrationen | umgesetzt | aus „E-Mails & Termine“ | KreativStudios4_Ui |
| TP-06 | Unerledigtes auf morgen schieben | Sunsama Rollover | umgesetzt | Erledigtes fällt weg | KreativStudios4_Ui |
| TP-07 | Wochenansicht, Klick auf Tag legt ihn an | Sunsama Wochenplanung | umgesetzt | Tage sichtbar | T0728_Bedienung_Ui |
| TP-08 | Kalenderdatei (.ics, RFC 5545) und Tagesplan als Text | – | umgesetzt | Ical.Net liest die Datei | KreativKits4Tests, T0719_KartenTagesplaner_Ui |
| TP-09 | Fokusmodus mit Zeitnehmer (Pomodoro) | Sunsama Focus Mode | offen | – | – |
| TP-10 | Erinnerung vor Blockbeginn | Motion | offen | – | – |
| TP-11 | Tagesabschluss mit Rückblick und Zeitstatistik | Sunsama Daily Shutdown | offen | – | – |
| TP-12 | Wiederkehrende Aufgaben | Sunsama, Motion | offen | – | – |
| TP-13 | Zwei-Wege-Abgleich mit Online-Kalendern | Sunsama Calendar Sync | offen | – | – |
