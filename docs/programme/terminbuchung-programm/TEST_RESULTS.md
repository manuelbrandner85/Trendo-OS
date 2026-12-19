# Terminbuchung – Testergebnisse

Studio: Terminbuchung (STUDIO-BOOKING-01) · Bereich: Business & Geld · Seite: `terminbuchung-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 50 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) ECHT: lokale KI (Ollama) – Beitrag entwerfen, Bildtext schreiben, Termintyp anlegen in den offenen Dokumenten (nur mit TRENDO_T0820C_ECHT) | übersprungen |
| T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) Stufe Einfach: je Studio genau eine goldene Hauptaktion, Kernbedienung sichtbar | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Auftrag außerhalb des Studios: Termin, Dauer und Zeiten → Buchungsseite (HTML) im Projekt, ohne Veröffentlichung | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Sonntagabend ist die Woche voll vorbei – Hinweis nennt die nächste freie Zeit, Knopf springt in die Woche mit freien Zeiten | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Testserver endet mit dem Fenster | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Terminbuchung KI: „termintyp.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt den Typ an; Buchungen anlegen darf die KI nicht (KI ersetzt) | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Ausnahmen (geschlossen oder eigene Zeiten) und Tagesgrenze | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Buchungsseite ist eigenständig, Daten lesbar, Namen sicher maskiert | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Puffer nach einer Buchung sperrt die Zeit davor und danach | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Termintyp anlegen prüft Eingaben, Dokument speichern und laden | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: Testserver lauscht nur auf 127.0.0.1, liefert die Seite und nimmt nichts an | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: eigener Kalender belegt Zeiten, Bestätigen prüft erneut | ✓ bestanden |
| T-0820c STUDIO-BOOKING-01 Termine: freie Zeiten im Wochenplan, Vorlauf und Raster | ✓ bestanden |
| T-0820k K2/K9 (UI): X-Zähler sagt „gewichtet“, Terminbuchung spricht von „Probe-Ansicht“ und „Kalenderdatei“, Platzhalter widerspruchsfrei, Beschriftungen umbrechen | ✓ bestanden |
| T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche | ✓ bestanden |
| T-0823i Terminbuchung: Claude sieht die Tage mit Namen und kann einen anderen Tag wählen | ✓ bestanden |
| T-0823i Terminbuchung: an jedem Wochentag höchstens 40 Knöpfe in „Einfach“ (feste Uhr) | ✓ bestanden |
| T-0823i Terminbuchung: anderen Tag wählen, letzte Zeit des Tages nehmen, Buchung eintragen – als Knopf und aus der Liste | ✓ bestanden |
| T-0823i Terminbuchung: jede freie Zeit der Woche bleibt wählbar – Tag für Tag genau die Zeiten des Fachkerns, auch bei 5-Minuten-Raster | ✓ bestanden |
| T-0823k 20: Außer im Videoschnitt verdeckt der erste Schritt in keinem Programm Knöpfe oder Felder des leeren Dokuments (1600 × 1000, Einfach, ganzes Fenster) | ✓ bestanden |
| T-0823k 20: Der erste Schritt liegt als Streifen über der Woche und verdeckt nichts | ✓ bestanden |
| T-0823k 20: Im normalen Fenster mit Knopfleiste nimmt der Streifen höchstens 110 px und höchstens ein Viertel der Arbeitsfläche – in allen Programmen mit Streifen | ✓ bestanden |
| T-0823k 27: In der Zeitenliste wandern die Pfeiltasten, Enter übernimmt, Esc und Weggehen lassen alles beim Alten; auch aufgeklappt | ✓ bestanden |
| T-0823k 27: „1 freie Zeit“ in der Einzahl; ein voller Tag ist per Taste erreichbar, Vorleser und Anzeige nennen das Belegte | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) Autosichern mit ungültiger Eingabe: stört nicht, leert nichts, der übrige Stand ist gesichert; auch die Pause beim Tippen | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) Klick auf einen anderen Befehl mit ungültiger Eingabe: erst die Meldung, danach lässt sich weiterarbeiten; der Text bleibt stehen, und Speichern weist ihn weiter ab | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) Menü „Datei“ öffnen mit ungültiger Eingabe: das Menü bleibt offen, „Speichern“ meldet den Fehler, die Eingabe steht noch da | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) Strg+S mit ungültiger Eingabe: nicht gespeichert, die Meldung bleibt, die Eingabe steht noch im Feld und lässt sich verbessern | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) Strg+W mit ungültiger Eingabe: erst eine Rückfrage, die Eingabe bleibt; „Trotzdem schließen“ oder ein zweites Strg+W schließt und sichert den übrigen Stand | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) Trendo-Fenster schließen mit ungültiger Eingabe: beim ersten Mal die Rückfrage, beim zweiten Mal geht es zu; ohne solche Eingabe sofort; von Windows oder vom Programm aus nie aufgehalten | ✓ bestanden |
| T-0829a2 (2. Abnahme, 1) „Angabe verbessern“ nimmt die Rückfrage weg und setzt den Cursor ins Feld; ein erneutes Strg+W fragt wieder | ✓ bestanden |
| T-0829a2 (2. Abnahme, 2) Felder, die nur beim Verlassen übernehmen: auch dort nehmen Strg+S und Strg+W das Getippte mit | ✓ bestanden |
| T-0829a2 (2. Abnahme, 2) Logo und Animation, Textfeld in der Leiste: Strg+S, Strg+W, Autosichern, Notsicherung und Fenster schließen nehmen den Text mit | ✓ bestanden |
| T-0829a2 (2. Abnahme, 2) Logo und Animation: nach Auswahl- oder Dokumentwechsel steht der getippte Text im richtigen Objekt | ✓ bestanden |
| T-0829f6 Claude, zweistufig über die Brücke: Herkunft auf KI umschreiben oder Angaben leeren und dann entfernen geht nicht; auch „Rückgängig“ nimmt keine Quelle und kein Schlagwort der Person weg | ✓ bestanden |
| T-0829f6 Doppelklick bei zu langem Text: Der erste Klick stellt die Frage, der zweite beantwortet sie nicht – Text, Dokumente und Frage bleiben | ✓ bestanden |
| T-0829f6 Lernen: Das Diagramm „Nächste 7 Tage“ passt zum Design und ist in jedem Stil lesbar | ✓ bestanden |
| T-0829f6 Startseite: Name, Datum, Uhrzeit und die Marken „Einrichten“, „Optional“, „Bereit“ sind in jedem Stil lesbar | ✓ bestanden |
| T-0829f6 Strg+W gehalten oder schnell doppelt getippt bei zu langem Text: Das Dokument bleibt offen, der Text steht noch da | ✓ bestanden |
| T-0829f6 Terminbuchung, Dauer „abc?“: Design-Wechsel fragt erst, der Text bleibt; „Text verbessern“ und „Ohne diesen Text weiter“ wirken | ✓ bestanden |
| T-0829f6 Trendo schließen oder Design wechseln, zweimal kurz hintereinander: fragt nur, verwirft nichts | ✓ bestanden |
| T-0829f6 Windows hat hell/dunkel gewechselt und Trendo wartet: Wird dieselbe Seite neu gezeichnet, bleibt der Text, und der Umbau wartet weiter | ✓ bestanden |
| T-0829f6 Zwei zu lange Felder und ein Befehl: Die Frage nennt alles, was verworfen würde | ✓ bestanden |
| T-0829f6 Zwei zu lange Felder und ein Design-Wechsel: eine Frage nennt beide, beide Texte bleiben stehen, die Antwort gilt für beide | ✓ bestanden |
| T-0829f6 Zwei zu lange Felder: Der Weg in die Einstellungen fragt einmal und nennt beide; „Ohne diesen Text weiter“ geht hin, dieselbe Wahl später noch einmal auch | ✓ bestanden |
| T-0829f6 Zweiter schneller Klick oder Enter trifft „Ohne diesen Text weiter“ oder „Trotzdem schließen“: zählt nicht | ✓ bestanden |
| T-0830 (4) Eine gemeldete ungültige Angabe hält nicht fest: im nächsten Feld bleibt der Cursor, Strg+Z wirkt beim zweiten Mal, Speichern weist sie weiter ab | ✓ bestanden |
| T-0830 (4) Reiterwechsel mit einer ungültigen Angabe: die Meldung nennt das Dokument, in dem sie steht | ✓ bestanden |
| T-0830 (4) Strg+S mit einer ungültigen Angabe in einem anderen Feld: der Cursor steht danach im Feld mit dem Fehler | ✓ bestanden |
