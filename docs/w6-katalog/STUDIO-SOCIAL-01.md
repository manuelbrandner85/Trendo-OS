# STUDIO-SOCIAL-01 Social Media planen – Funktionskatalog

Katalog-Status: **APPROVED** – Umfang aus dem freigegebenen Paket T-0820c „Kunden & Reichweite“ (Paket-Brief 0820, 06.12.2026). Anzahl: 12.
Grenze (ehrlich): Trendo veröffentlicht nichts und meldet sich bei keinem Netzwerk an. Es gibt nur „Text kopieren und Bild öffnen“; posten tut die Person selbst.
Vorbild-Recherche (Clean-Room, nur Arbeitsweise): [docs/claude/vorbilder/social-media-planen.md](../claude/vorbilder/social-media-planen.md) · Anforderungen: [docs/nachbau/social-media-planen/anforderungen.md](../nachbau/social-media-planen/anforderungen.md)

| Nr | Funktion | Beschreibung | Stand | Test |
|---|---|---|---|---|
| F01 | Redaktionskalender Woche | Beiträge je Tag mit Uhrzeit, Zurück/Heute/Vor, Klick legt Beitrag am Tag an | gebaut | `T-0820c STUDIO-SOCIAL-01 Social (UI): erster Beitrag → Text, Kanäle, Termin → Zähler → planen (Erinnerung im Kalender) → Bild wählen und zuschneiden → kopieren → ICS und CSV als echte Dateien → erledigt` |
| F02 | Monatsansicht und Ideen-Spalte | Monat mit Beiträgen je Tag, Ideen ohne Termin links | gebaut | `T-0820c STUDIO-SOCIAL-01 Social (UI): erster Beitrag → Text, Kanäle, Termin → Zähler → planen (Erinnerung im Kalender) → Bild wählen und zuschneiden → kopieren → ICS und CSV als echte Dateien → erledigt` |
| F03 | Zeichengrenze je Kanal | 8 Kanäle mit Quelle und Stand; Emoji als ein Zeichen, Links bei X/Mastodon 23 | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: Zeichen zählen wie der Kanal (Link 23 bei X, Emoji und Umlaut je eins)` |
| F04 | Prüfung je Beitrag | Text, Hashtags, Pinterest-Titel, Bildformat, Termin | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: Prüfung meldet zu langen Text, zu viele Hashtags und zu langen Pinterest-Titel` |
| F05 | Status-Folge | Idee → Entwurf → geplant → erledigt; „geplant“ nur ohne Fehler mit Termin | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: Idee → Entwurf → geplant → erledigt, „geplant“ nur mit Termin und Text` |
| F06 | Erinnerung im Kalender | „geplant“ trägt den Termin mit Erinnerung in „E-Mails & Termine“ ein, „erledigt“ nimmt sie heraus | gebaut | `T-0820c STUDIO-SOCIAL-01 Social (UI): erster Beitrag → Text, Kanäle, Termin → Zähler → planen (Erinnerung im Kalender) → Bild wählen und zuschneiden → kopieren → ICS und CSV als echte Dateien → erledigt` |
| F07 | Bildformat je Kanal | Zuschnitt aus der Mitte auf das Kanalformat, Original bleibt | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: Zuschnitt in der Mitte auf das Kanalformat` |
| F08 | Hashtag-Sammlung | Gruppen anlegen und einfügen (ohne Doppelte), häufigste Hashtags | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: Dokument speichern und laden behält alle Felder` |
| F09 | Text kopieren und Bild öffnen | Zwischenablage und Bildbetrachter – keine Veröffentlichung | gebaut | `T-0820c STUDIO-SOCIAL-01 Social (UI): erster Beitrag → Text, Kanäle, Termin → Zähler → planen (Erinnerung im Kalender) → Bild wählen und zuschneiden → kopieren → ICS und CSV als echte Dateien → erledigt` |
| F10 | Export ICS | Geplante Beiträge mit VALARM | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: ICS enthält nur geplante Beiträge mit Erinnerung und liest sich zurück` |
| F11 | Export und Import CSV | Semikolon, UTF-8 mit BOM, mehrzeilige Felder; unlesbare Zeilen mit Grund | gebaut | `T-0820c STUDIO-SOCIAL-01 Social: CSV hin und zurück (Semikolon, Zeilenumbruch, Anführungszeichen, Umlaute)` |
| F12 | KI-Entwurf | „beitrag.entwerfen“: Entwurf in den Plan, Grenzen geprüft statt gekürzt, Vorschau und Rückgängig | gebaut | `T-0820c STUDIO-SOCIAL-01 Social KI: „beitrag.entwerfen“ – Vorschau ändert nichts, „Ja, behalten“ legt einen Entwurf an (EIN Rückgängig-Schritt); zu langer Text wird abgelehnt, nicht gekürzt (KI ersetzt)` |
