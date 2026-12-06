# T-0820b ECHT: lokale KI in den drei Gestalten-Studios

Datum: 2026-12-06 06:17 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt.

## Flyer & Visitenkarten
- Auftrag: Schreib den Text für meine Visitenkarte: Erika Muster, Fahrradmechanikerin, Telefon 0123 456789
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Text auf die Seite – ein Rückgängig-Schritt nimmt ihn wieder heraus. Format, Beschnitt und Farben bleiben, wie du sie eingestellt hast.
- Plan (8 s): Text auf Flyer oder Visitenkarte setzen (titel = Überschrift oder Name, text = Haupttext, kontakt = eine Kontaktzeile) – Überschrift oder Name: Erika Muster, Haupttext (kurz): Fahrradmechanikerin, Kontaktzeile (Telefon, E-Mail, Adresse): Telefon 0123 456789, vorne oder hinten: vorne
- KI-Antwort (roh): `{"steps":[{"action":"druck.text","args":{"titel":"Erika Muster","text":"Fahrradmechanikerin","kontakt":"Telefon 0123 456789","seite":"vorne"}}],"frage":"Ist der Text für die Vorderseite der Visitenkarte korrekt?"}`
- Nach „Ja, behalten“: fertig – KI: Text auf der Vorderseite im Sicherheitsbereich.
- Ergebnis: Erika Muster / Fahrradmechanikerin / Telefon 0123 456789
- Rückgängig-Liste: 0 → 1, oben „KI: Schreib den Text für meine Visitenkarte: Erika M…“
- Rückgängig: wie vorher = True

## Verkaufsseiten
- Auftrag: Schreib drei häufige Fragen mit Antworten für meine Fahrradwerkstatt als neuen Abschnitt
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Abschnitt auf die Seite – ein Rückgängig-Schritt nimmt ihn wieder heraus. Impressum, Datenschutz und Farben ändert die KI nicht.
- Plan (13 s): Abschnitt der Verkaufsseite anlegen (typ = kopf, vorteile, preis, stimmen, faq, aufruf oder text; eintraege = ein Eintrag je Zeile) – Art des Abschnitts: faq, Überschrift: Häufige Fragen, Einträge, einer je Zeile: Wie lange dauert eine Reparatur? | Innerhalb von 24 Stunden, wie im Angebot beschrieben.
Was ist bei einer Inspektion enthalten? | Prüfung von Bremsen, Schaltung, Licht und allgemeiner Funktionsfähigkeit.
Gibt es eine Garantie auf die Reparaturen? | Ja, wir gewähren eine 30-tägige Garantie auf unsere Arbeit.
- KI-Antwort (roh): `{"steps":[{"action":"abschnitt.anlegen","args":{"typ":"faq","titel":"Häufige Fragen","text":"","eintraege":"Wie lange dauert eine Reparatur? | Innerhalb von 24 Stunden, wie im Angebot beschrieben.\nWas ist bei einer Inspektion enthalten? | Prüfung von Bremsen, Schaltung, Licht und allgemeiner Funktionsfähigkeit.\nGibt es eine Garantie auf die Reparaturen? | Ja, wir gewähren eine 30-tägige Garantie auf unsere Arbeit.","knopf":"","link":""}}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: Abschnitt „Häufige Fragen“ – „Häufige Fragen“. Pflichtangaben und Farben bleiben, wie du sie eingetragen hast.
- Ergebnis: Häufige Fragen „Häufige Fragen“: Wie lange dauert eine Reparatur? | Innerhalb von 24 Stunden, wie im Angebot beschrieben. / Was ist bei einer Inspektion enthalten? | Prüfung von Bremsen, Schaltung, Licht und allgemeiner Funktionsfähigkeit. / Gibt es eine Garantie auf die Reparaturen? | Ja, wir gewähren eine 30-tägige Garantie auf unsere Arbeit.
- Rückgängig-Liste: 0 → 1, oben „KI: Schreib drei häufige Fragen mit Antworten für me…“
- Rückgängig: wie vorher = True

## Newsletter gestalten
- Auftrag: Schreib einen kurzen Newsletter, dass ab Samstag frische Kürbisse im Hofladen sind
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Text in den Newsletter – ein Rückgängig-Schritt nimmt ihn wieder heraus. Absender, Impressum, Abmeldelink und Farben ändert die KI nicht.
- Plan (10 s): Newsletter-Text schreiben (betreff, vorschau = Vorschauzeile, titel = Überschrift, text = Absätze durch Leerzeile getrennt) – Betreff (kurz): Neue Kürbisse im Hofladen, Vorschauzeile: Frische Kürbisse ab Samstag – direkt vom Feld., Überschrift: Neue Kürbisse sind da!, Text: Hallo,

ab Samstag gibt es frische Kürbisse aus eigenem Anbau im Hofladen.

Ernten Sie jetzt die ersten Herbstfrüchte – knackig und voller Geschmack.

Viele Grüße
Ihr Hofladen-Team, Text auf dem Knopf: Zum Hofladen, Ziel des Knopfs (https://…): https://example.org
- KI-Antwort (roh): `{"steps":[{"action":"newsletter.text","args":{"betreff":"Neue Kürbisse im Hofladen","vorschau":"Frische Kürbisse ab Samstag – direkt vom Feld.","titel":"Neue Kürbisse sind da!","text":"Hallo,\n\nab Samstag gibt es frische Kürbisse aus eigenem Anbau im Hofladen.\n\nErnten Sie jetzt die ersten Herbstfrüchte – knackig und voller Geschmack.\n\nViele Grüße\nIhr Hofladen-Team","knopf":"Zum Hofladen","link":"https://example.org"}],"frage":""}`
- Nach „Ja, behalten“: fertig – KI: Text „Neue Kürbisse sind da!“ mit Knopf, Betreff „Neue Kürbisse im Hofladen“. Absender, Impressum und Abmeldelink bleiben, wie du sie eingetragen hast.
- Ergebnis: Betreff „Neue Kürbisse im Hofladen“, Text: Hallo, /  / ab Samstag gibt es frische Kürbisse aus eigenem Anbau im Hofladen. /  / Ernten Sie jetzt die ersten Herbstfrüchte – knackig und voller Geschmack. /  / Viele Grüße / Ihr Hofladen-Team
- Rückgängig-Liste: 0 → 1, oben „KI: Schreib einen kurzen Newsletter, dass ab Samstag…“
- Rückgängig: wie vorher = True

Ergebnis: bestanden.
