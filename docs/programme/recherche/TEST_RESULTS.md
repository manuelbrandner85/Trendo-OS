# Recherche im Lesemodus – Testergebnisse

Studio: Sicher recherchieren (SYS-08) · Bereich: Wissen & Lernen · Seite: `recherche` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 18 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Recherche: zeigt zuerst nur den Artikel, Knopf wechselt ohne neuen Abruf zur ganzen Seite und zurück; ohne Artikel ein Hinweis | ✓ bestanden |
| SYS-08 (UI): Suchen zeigt Treffer mit Herkunft, Klick liest im Lesemodus; Sammlung behalten übersteht den Neustart (Netz ersetzt) | ✓ bestanden |
| SYS-08 Suche: Adressen der Suchdienste, Wikipedia-Antwort wird Trefferliste mit Herkunft | ✓ bestanden |
| SYS-08 Suche: DuckDuckGo-HTML – Ziel entpackt, Werbung, .onion und Heimnetz fallen weg | ✓ bestanden |
| SYS-08 UI: Seite im Lesemodus lesen, .onion wird nicht abgerufen, Sitzung beenden | ✓ bestanden |
| SYS-08 echt: Wikipedia-Suche und Lesen des ersten Treffers über den echten Lese-Weg (übersprungen nur ohne Internet) | ✓ bestanden |
| SYS-08: .onion nur Tor Browser, andere Schemata und Heimnetz abgelehnt, Webseiten im Lesemodus | ✓ bestanden |
| SYS-08: Lesetext ohne Skripte und Formulare, Links absolut; Sitzung flüchtig | ✓ bestanden |
| SYS-08: Sammlung behalten ausschalten fragt vorher; Fehler beim Verschieben zeigt eine Meldung ohne halben Zustand | ✓ bestanden |
| SYS-08: Sammlung behalten übersteht den Neustart, ausgeschaltet beginnt jede Sitzung leer; Suchen stehen im Bericht | ✓ bestanden |
| SYS-08: Sammlung behalten – Fehler beim Verschieben meldet sich klar und lässt alles, wie es war | ✓ bestanden |
| SYS-08: ohne Sammlung behalten beginnt jede Sitzung leer (wie bisher) | ✓ bestanden |
| T-0309: Recherche – Auswahl markieren (farbig im Text), Notiz, Farbe, Zitat mit Quelle kopieren, Literaturliste einfach/APA, Bericht mit Zitaten, Sitzungsende löscht | ✓ bestanden |
| T-0711 Recherche: Notizfeld – bleibt beim Neuzeichnen, Rückgängig, Notsicherung, Karte, Zurückholen | ✓ bestanden |
| T-0814 E2E Recherche: „Sitzung beenden (alles löschen)“ – Nein: Sitzungsordner byte-gleich; Ja: Notizen und Quellen weg; Karte nennt den Ordner | ✓ bestanden |
| T-0829f3 Andere farbige Knöpfe mit heller Schrift (Not-Stopp, Kasse, Themen im Bilder-Finder, Markierfarben) bleiben unter der Maus und gedrückt lesbar | ✓ bestanden |
| T-0829f5 Graue Standardknöpfe sind auch unter der Maus und gedrückt lesbar, und gedrückt sieht anders aus als in Ruhe | ✓ bestanden |
| T-0829f5 „Sicher recherchieren“: Lesetext, Überschriften, Markierungen und Links sind in jedem Stil lesbar | ✓ bestanden |
