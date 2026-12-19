# KI-Bibliothek – Testergebnisse

Studio: Kostenlose KI finden (X-05) · Bereich: KI & Automatik · Seite: `ki-bibliothek` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 18 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| KI-Bibliothek (UI): alle Arten als Auswahl, jede Art zeigt ihre Modelle mit Lizenz und Größe | ✓ bestanden |
| T-0739 ECHT: echte Modelldatei laden und per Katalog-SHA-256 prüfen; veränderte Bytes werden verworfen (nur mit TRENDO_ECHT_PRUEFSUMME) | übersprungen |
| T-0739 X-05: feste Katalog-Summe entscheidet – richtige Datei wird installiert, veränderte Bytes werden verworfen, Widerspruch Server/Katalog ebenso | ✓ bestanden |
| T-0739 X-05: jede Hugging-Face-Datei hat eine feste SHA-256 mit Herkunft; ohne Summe steht ehrlich „ohne Prüfsumme“ | ✓ bestanden |
| T-0790 KI-Bibliothek „Ausprobieren“ mit FLUX.2 klein: sd-cli bekommt --diffusion-model/--vae/--llm, 4 Schritte, cfg 1.0, 1024 × 1024, --offload-to-cpu | ✓ bestanden |
| T-0790 KI-Bibliothek: SDXL/SD Turbo zeigen den Stability-Lizenzhinweis deutlich auf der Karte, FLUX.2 klein steht zuerst mit „Apache-2.0“ | ✓ bestanden |
| T-0790 Kein Automatismus: liegt nur SDXL Turbo da, fehlt der Bild-KI ein Modell – erst „Für Bilder zulassen“ (zweimal klicken) gibt es frei, mit Lizenzhinweis im Studio | ✓ bestanden |
| T-0792 K2 N1: ■ im Claude-Weg „musik“ beendet den eigenen Musik-Server nicht, solange „Ausprobieren“ in der KI-Bibliothek ihn nutzt | ✓ bestanden |
| T-0792 N9 KI-Bibliothek „Ausprobieren“: ohne Grafikkarte Warnung mit Dauer, Knopf „Abbrechen“ im selben Kasten beendet sd-cli | ✓ bestanden |
| T-0794 (1): „Ausprobieren“ Musik läuft über die Grafikkarten-Warteschlange – ein Bildlauf wartet, der Musik-Server wird nicht beendet; Abbrechen gibt frei | ✓ bestanden |
| T-0794 (2): Claude-Musik angehalten, während der Musik-Server weiter gebraucht wird – Meldung sagt ehrlich, dass das Stück im Hintergrund zu Ende rechnet | ✓ bestanden |
| T-0794 (3): Cover-Warnung in Sicht – „Idee des Tages“ bleibt im sichtbaren Bereich | ✓ bestanden |
| T-0794 Korrektur M1: wartet die Probe nur in der Schlange, darf der Auftrag vor ihr den Musik-Server wie bisher beenden (Grafikspeicher frei) | ✓ bestanden |
| T-0794 Korrektur M2: „Abbrechen“ während die Musik-KI hochfährt – greift sofort, eigens gestarteter Server beendet, Grafikkarte frei | ✓ bestanden |
| X-05 UI: Suche findet laufende Quelle, Fragen nutzt die Rückfallkette | ✓ bestanden |
| X-05: Kostenlose Internet-KIs – nur Modelle ohne jeden Preis (auch Bild-Preis), „(free)“ aus dem Namen, Beschreibung gekürzt, größter Kontext zuerst; Liste speichern, nach 24 h veraltet | ✓ bestanden |
| X-05: Nur freie Quellen auf diesem Gerät, Modelle passend zur Hardware | ✓ bestanden |
| X-05: Rückfallkette lässt sich sortieren, abschalten und bleibt gespeichert | ✓ bestanden |
| X-05: Zähler „ins Internet“ – zählt nur den heutigen Tag, am nächsten Tag wieder bei 0, keine Inhalte gespeichert | ✓ bestanden |
