# Open Source – Leistung

Studio: Projekte von GitHub holen (X-06) · Bereich: Entwickeln · Seite: `oss` · Stand: 0.9.130 (Stand 5bf0f04)

Kein eigener Leistungsmesslauf für dieses Programm. Zielhardware und Budgets sind noch nicht festgelegt – Messung offen.

Tests mit Leistungsbezug:
- GitHub (UI): Treffer mit Beschreibung, „Zustimmen & installieren“ richtet ein, Programmseite zeigt Starten/Entfernen
- T-0807 X-06: 403 mit x-ratelimit-remaining 0 → Bremse mit Wartezeit aus x-ratelimit-reset (lokaler Server)
- T-0807 X-06: 403 mit „secondary rate limit“ ohne Kopfzeilen → Bremse ohne Zeitangabe (lokaler Server)
- T-0807 X-06: 429 mit Retry-After 120 → Bremse, „in 2 Minuten“ (lokaler Server)
- T-0807 X-06: anderes 403 (ohne Bremsen-Hinweis) ist KEINE Bremse – der Live-Test bliebe rot (lokaler Server)
- T-0807 X-06: kaputte Antwort (200, kein JSON) ist KEINE Bremse – Fehler bleibt (lokaler Server)
