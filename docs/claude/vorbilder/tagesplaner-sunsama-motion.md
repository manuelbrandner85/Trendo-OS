# Vorbild-Analyse Tagesplaner: Sunsama, Motion, Akiflow (Clean-Room)

- Programme: „Tagesplaner“
- Vorbilder: Sunsama (geführte Tagesplanung, Zeitblöcke im Kalender, Übertrag unerledigter Aufgaben, Fokusmodus mit Pomodoro, Tagesabschluss, Zwei-Wege-Abgleich mit Google- und Outlook-Kalender), Motion (automatische Einplanung nach Frist und Wichtigkeit, Neuplanung bei Verschiebungen), Akiflow (Aufgaben-Eingang und Zeitblöcke)
- Werkzeug: Funktionsumfang aus Benutzerhandbuch, Produktseiten und Vergleichsartikeln; kein fremder Code, keine fremden Grafiken. Kalenderdatei nach RFC 5545. Quellen: https://help.sunsama.com/docs, https://www.sunsama.com/features/daily-planning-and-shutdown, https://clickup.com/blog/sunsama-vs-motion/ (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-DAYPLAN-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Aufgaben mit Dauer, Wichtigkeit und Frist – auch aus einer Textzeile („90 min, hoch, bis 20.11.“)
- ✓ Automatische Tagesplanung um feste Termine herum, mit Pausenregel; was nicht passt, steht unter „Morgen“
- ✓ Zeitleiste zum Anfassen: Block ziehen, Dauer an der Kante, Doppelklick legt an, Rechtsklick, Pfeiltasten, je Schritt rückgängig
- ✓ Von Hand verschobene Blöcke bleiben beim Neuplanen stehen; „neu verteilen“ auf Wunsch
- ✓ Termine aus dem Kalender und offene Aufgaben aus „E-Mails & Termine“ übernehmen
- ✓ Unerledigtes auf morgen schieben; Wochenansicht
- ✓ Kalenderdatei (.ics, RFC 5545) mit und ohne feste Termine, Tagesplan als Text
- ✗ Fokusmodus für eine Aufgabe mit Zeitnehmer (Pomodoro)
- ✗ Erinnerungen vor Blockbeginn
- ✗ Tagesabschluss mit Rückblick (geplant gegen erledigt, Zeitstatistik)
- ✗ Wiederkehrende Aufgaben
- ✗ Zwei-Wege-Abgleich mit Online-Kalendern (statt Dateiaustausch)

## Bedienkonzept
Links Aufgaben mit Schnelleingabe und feste Termine, rechts die Zeitleiste des Tages (oder die Woche). Menüband: Planen (Tag planen, Termine aus Kalender, offene Aufgaben), Tag (Heute, Unerledigtes auf morgen, Kalenderdatei mit Terminen). Rechts Arbeitsbeginn, Arbeitsende und Pausenregel. Statuszeile: Tag, offen/erledigt, eingeplante Blöcke.

## Nächste Schritte
1. Fokusmodus mit Zeitnehmer für den laufenden Block; Erinnerung vor Blockbeginn
2. Tagesabschluss: geplant gegen erledigt, Übertrag mit einem Klick
3. Wiederkehrende Aufgaben; Abgleich mit dem Kalender in „E-Mails & Termine“ in beide Richtungen
