# T-0834 Bericht: Studio „KI-Podcast (Wondercraft)“

**Auftrag:** Zuerst „Podcast wie TRENDO AI als eigenes Studio, mit Hörbuch“. Am 19.12.2026 hat der Nutzer das geändert: Podcasts **ausschließlich** über die kostenlose Seite https://www.wondercraft.ai/tools/ai-podcast-generator. Die Person bedient die Seite selbst. Lokale Stimmen, Hörbuch und Ollama-Skripte fallen weg.
**Branch:** `claude/T-0834-podcast` ab `claude/stand-0.9.153` (e4336e4d, enthält T-0833).

## Was vom ersten Ansatz wegfiel

Gebaut, aber nach dem Kurswechsel nicht eingecheckt. Nichts davon war in `main`:

- Studio „Hörbuch und Podcast“ (STUDIO-AUDIOBOOK-01): Text aufbereiten, Podcast-Skript über Ollama, Stimmen und Ablauf.
- Chatterbox als eigener Hilfsprozess auf 127.0.0.1 mit Rückfall auf Piper, eigene Stimme über RVC.
- MP3 mit −16 LUFS, Kapiteln und Begleittext.
- PPTX-Lesen in KiAttachments.

Die Tests dazu liefen grün. Darunter war ein echter Lauf mit Piper und FFmpeg, der eine MP3 mit Kapiteln erzeugte.

Zwei echte Fehler sind dabei aufgefallen. Beide steckten nur im verworfenen Code und betreffen den Bestand nicht:
- Zahlen aus JSON wurden nicht gelesen.
- Lange WAV-Dateien wurden nach 64 KB abgeschnitten.

Der alte Stand liegt nur lokal als Patch vor und nicht im Repository.

## Umgesetzt (Funktion für Funktion)

Die Liste mit Prüfung je Zeile steht in `docs/spec/kataloge/STUDIO-AIPODCAST-01_KATALOG.md` (WC-01 bis WC-20).

**Neue Dateien**
- `src/Trendo.Core/Kreativ/WondercraftReihe.cs` enthält die Logik:
  - welche Adressen im eingebauten Browser bleiben;
  - Reihe und Folgen, Einfügetext (höchstens 1000 Zeichen), Checkliste, ehrlicher Längenhinweis;
  - Download-Erkennung und Übernahme.
- `src/Trendo.App/MainWindow.KiPodcast.cs` enthält das Studio:
  - Reihe planen;
  - Wondercraft-Seite im eingebauten Browser (WebView2, eigenes Profil, „Abmelden“ löscht die Sitzung), „Im Browser öffnen“ als Ausweg;
  - Download-Ordner nur nach Zustimmung beobachten, jede Übernahme bestätigt die Person;
  - Übernahme ins Studio „Podcast aufnehmen“;
  - Kinderprofil nur mit Freigabe eines Erwachsenen.
- `src/Trendo.Core/PromptAction/KiPodcastPromptAdapter.cs` ist ein Auftrag außerhalb des Studios. Er schreibt die Einfügetexte als Datei.

**Eingetragen** in StudioCatalog, StudioIcons (eigenes Symbol: Mikrofon mit Funken), PromptChips, ProgramCatalog, CapabilityCatalog, IntelligencePromptModel, HardwareCompat, StudioProfiles, StudioTeams, StudioKnowledge, requirements.yaml und studio-capability-matrix.md.

**Studio-Bild:** STUDIO-AIPODCAST-01.jpg wurde lokal mit FLUX.2 [klein] 4B erzeugt, die Prüfsummen stimmen. Die Herkunft steht in STUDIOBILDER.json.

**Neuerungstext:** `installer/neuerungen/0.9.153.md`.

**Katalog:**
- Funktionsliste: `docs/spec/kataloge/STUDIO-AIPODCAST-01_KATALOG.md`.
- Programmkatalog: `docs/programme/katalog.json`, `KATALOG.md` und `docs/programme/ki-podcast-programm/`.
- Ampel grün (99).
- Erzeugt mit `tools/Trendo.Render`. Übernommen wurde nur der eigene Eintrag; die übrigen gut 1900 neu erzeugten Katalogdateien hätten fremde Teststände verändert.

**Vorbild-Notiz:** `docs/claude/vorbilder/ki-podcast-wondercraft.md`. Sie beschreibt nur die Bedienung der Gratisseite und baut nichts nach.

**Stufe „Einfach“:**
- Die volle Checkliste steht nur bei der aktuellen Folge (gestartet, sonst die erste ohne MP3). Die anderen Folgen zeigen „n von 7 Schritten erledigt“.
- Dadurch bleibt auch eine Reihe mit 30 Folgen überschaubar, und die Grenze von 40 Knöpfen in „Einfach“ gilt.
- Die Stufenwahl ist wie bei allen Programmen in `einfach-vorher-ausgeblendet.txt` eingetragen.

## Abweichungen mit Grund

- **Eingebauter Browser:** Trendo hatte schon WebView2 über Mixamo und den 3D-Druck. Deshalb ist die Seite eingebaut statt im Standardbrowser. „Im Browser öffnen“ bleibt für den Fall, dass eine Anmeldung im Fenster nicht klappt.
- **Erlaubte Seiten im Fenster:** Im Fenster bleiben:
  - wondercraft.ai;
  - die Anmeldeseiten von Google, Apple und Microsoft;
  - Tondateien.

  Andere Adressen öffnet der normale Browser. Welche Anmeldung Wondercraft genau nutzt, ist nicht geprüft, weil kein echter Aufruf erlaubt war.
- **Kinderprofil:** Das Kind fragt an. Ein Erwachsener erlaubt die Anfrage unter „Freigaben“. Der nächste Klick öffnet die Seite genau einmal.
- **Länge:** Die Wunschlänge geht in den Einfügetext. Ab 2 Minuten sagt Trendo ehrlich, dass die Gratisseite etwa 1 bis 1,5 Minuten macht (Test 1:24).
- **Bedingungen:** Trendo verweist nur auf wondercraft.ai und nennt keine Einzelheiten der Bedingungen.

## Belege

- Kern: `tests/Trendo.Core.Tests/T0834KiPodcastTests.cs`, 8 Tests:
  - Adressen, Reihe und Anzahl, Einfügetext, Länge, Download-Kandidaten, Übernahme, Checkliste, Adapter;
  - lokal grün, zusammen mit PromptActionTests und QA-15: 96 von 96.
- UI: `tests/Trendo.App.Tests/T0834KiPodcastUiTests.cs`, 3 Tests:
  - der ganze Weg bis zum Podcast-Studio, Browser und Abmelden, Kinderprofil;
  - lokal grün, zusammen mit UebersichtEinfach, PromptBar, StudioFolds, StudioImages, ProgramCatalog und FreigabenKern: 23 von 23;
  - die Ersatzseite auf 127.0.0.1 wird geöffnet, aber nie von Trendo abgerufen (0 Abrufe).
- Bilder aus dem UI-Test: `reports/T-0834/bilder/kipodcast-reihe.png`, `kipodcast-fund.png`, `kipodcast-folge.png`.
- GitHub-Volltest: siehe unten.

## Offen

- **Kein Lauf mit der echten Seite:** Ein echter Lauf auf der Wondercraft-Seite im eingebauten Browser fehlt. Dafür braucht es den PC und ein Wondercraft-Konto der Person, und Tests dürfen die Seite nicht aufrufen. WebView2 läuft im Testmodus nicht. Geprüft sind deshalb die geöffnete Adresse, die Regeln für den Browser und die Übernahme.
- **Kurze Folgen:** Längere Folgen als etwa 1,5 Minuten liefert die Gratisseite nach unserem Test nicht.
