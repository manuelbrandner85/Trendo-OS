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

Die Liste mit Prüfung je Zeile steht in `docs/spec/kataloge/STUDIO-AIPODCAST-01_KATALOG.md` (WC-01 bis WC-33).

**Neue Dateien**
- `src/Trendo.Core/Kreativ/WondercraftReihe.cs` enthält die Logik:
  - welche Adressen im eingebauten Browser bleiben;
  - Reihe und Folgen, Einfügetext (höchstens 1500 Zeichen, mit Regie- und Aussprachezeile), Checkliste, ehrlicher Längenhinweis;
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

**Neuerungstext:** Entwurf in `tasks/T-0834-neuerungen-entwurf.md`, wie bei T-0825i. Eine eigene Datei `installer/neuerungen/0.9.153.md` hätte die Version verschoben (LicensingTests: Version muss zur neuesten Notiz passen).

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

## Teil B: Stimmqualität (Nachtrag 19.12.2026)

Trendo kann die Stimmen bei Wondercraft nicht selbst verändern. Umgesetzt ist deshalb:

- **Regie im Einfügetext:** feste Regieanweisung in jedem Text (`WondercraftKlang.Regie`): natürliches Gespräch, Gefühle passend zum Inhalt, Lachen und Schmunzeln, Pausen, Betonung, keine Vorlese-Stimme, einwandfreies Hochdeutsch.
- **Begriffsliste je Reihe (Karte „Aussprache und Begriffe“):**
  - findet Abkürzungen (buchstabiert, englisch buchstabiert oder als Wort), englische Wörter und Fremdwörter in Titel, Themen und Notizen;
  - Hinweise kann die Person ändern, Einträge entfernen (sie bleiben entfernt) und Namen selbst ergänzen;
  - die Aussprache kommt in den Text der Folge, in der der Begriff vorkommt;
  - Text höchstens 1500 Zeichen; das eigene Thema und die Regie bleiben immer vollständig.
- **Prüfung nach der Übernahme (Knopf „Aussprache und Klang prüfen“):**
  - Trendo liest die MP3 selbst (NLayer) und gibt Whisper eine 16-kHz-Mono-WAV. whisper.cpp ist das Programm aus der KI-Bibliothek, das schon Lippensync S3-09 und das Musikverstehen nutzen.
  - Whisper liefert Wörter mit Sicherheit (`-ojf`). Trendo gleicht sie mit der Begriffsliste ab und zeigt nicht gehörte oder unsicher erkannte Wörter mit Zeitmarke.
  - Dazu misst Trendo Tonhöhe (Schwankung je 3 Sekunden, damit zwei Stimmen nicht als Schwankung zählen), Lautstärke, Pausen je Minute, lange Pausen und das Tempo. Daraus entstehen Hinweise wie „monoton“.
  - Ohne Whisper sagt Trendo das klar und misst nur den Klang. Das Ergebnis bleibt an der Folge gespeichert.
  - Beschriftung: „Automatische Prüfung, keine Garantie“.
- **Feintuning:** nur, was wondercraft.ai öffentlich schreibt („Highlight a word, add emotion or a laugh“, Stimmen aus der Bibliothek), mit Quelle. Ehrlicher Zusatz: Ob das im Gratisplan enthalten ist, steht dort nicht. Die Bedingungen sind nur verlinkt (support.wondercraft.ai).
- **Offen (WC-27, WC-28):**
  - Echter Whisper-Lauf: Auf dem Prüf-PC liegt das Modell large-v3-turbo nur halb geladen vor; der Download ist nicht freigegeben. Der Test `Echte_Spracherkennung` meldet „Braucht den PC“ mit Grund.
  - Höchstlänge des Eingabefelds: wondercraft.ai nennt keine; prüfbar nur über die normale Anzeige.

**Nebenbefund Verträge:**
- Durch das neue Programm verschob sich die Aufteilung von T-0830 (3). Dabei fiel auf, dass die Suche im Studio „Verträge“ (`con-suche`) ohne Änderungsmarke in den Dokumentdaten stand: Strg+S speicherte sie, Autosichern nicht.
- Die Suche ist jetzt Ansichtszustand je offenem Dokument. Ältere Dateien liefern den Anfangswert.

## Sicherheitsprüfung (19.12.2026): drei Befunde, behoben

1. **HOCH – MP3-Pfad aus dem Dokument ungeprüft (Abspielen, Anlegen, Prüfen, Anzeige, Übernahme):**
   - `Launch(f.Datei)`, `PodcAddFiles`, `AudioFile.Read` und `File.Exists` liefen ungeprüft auf den Pfad aus dem Dokument.
   - Jetzt prüft `WondercraftReihe.DateiGrund` vor jedem Zugriff, auch vor dem bloßen Nachsehen. Grundlage ist die vorhandene Prüfung `SichererPfad.Grund` (kein Netz- oder Gerätepfad, kein „..“, kein Datenstrom, kein Netzlaufwerk). Dazu kommen:
     - nur .mp3;
     - nur innerhalb des Podcast-Ordners von Trendo;
     - keine Verknüpfung (Junction oder Symlink) auf dem Weg ab diesem Ordner.
   - Bei Ablehnung sind Knopf und Befehl gesperrt, mit verständlicher Meldung.
   - Auch `Uebernehmen` sieht beim alten Pfad erst nach der Prüfung nach.
   - „Abspielen“ spielt im Trendo-Player (`MusicPlay`), nie mehr über die Windows-Dateizuordnung.
   - Abweichung: Erlaubt ist der Podcast-Ordner aller Reihen (`…\Podcast\Wondercraft`), nicht nur der Unterordner der Reihe. Grund: Nach einer Umbenennung des Reihentitels liegt eine schon übernommene Folge im alten Unterordner und bliebe sonst unbrauchbar. Ein Pfad aus diesem Bereich stammt immer von Trendos eigener Kopie.
   - Den Grundsatz „Ordner, Endung, Link“ prüft `DateiGrund` selbst. `PfadErlauben` (Freigabe durch die Person) wird hier bewusst nicht genutzt, denn eine Freigabe würde den Ordnerzwang aufheben.
2. **MITTEL – Navigationserlaubnis zu weit:**
   - `blob:`, `data:` und `about:` sowie jede Adresse mit .mp3/.wav/.m4a gingen als Seitenaufruf durch.
   - Jetzt gilt:
     - Innen-Seiten nur per https;
     - `about:` nur als `about:blank`;
     - `data:` nie;
     - `blob:` nur, wenn der Ursprung selbst eine Wondercraft-Seite ist;
     - Tondateien fremder Rechner öffnet der normale Browser, dort lädt die Person herunter und Trendo findet die MP3 im Download-Ordner.
   - Abweichung (WC-33, offen): Das Download-Ereignis kann ich nicht nutzen. Avalonia 12.1.1 bietet keins; das habe ich per Reflection über die eingebundene Bibliothek geprüft.
   - Ein Zugriff auf `CoreWebView2.DownloadStarting` bräuchte das Paket Microsoft.Web.WebView2. Das wäre ein Download und eine neue Abhängigkeit und braucht Zustimmung.
   - Selbst geschriebene COM-Aufrufe wären auf GitHub nicht prüfbar und könnten das Programm zum Absturz bringen.
   - Downloads, die die Wondercraft-Seite selbst auslöst (gleicher Ursprung), speichert WebView2 wie bisher in den Download-Ordner.
3. **HOCH – Popups am Filter vorbei:**
   - `NewWindowRequested` setzte für erlaubte Adressen `Handled = false`, und WebView2 öffnete eigene Fenster ohne den Filter.
   - Jetzt ist `Handled` immer true. Erlaubte Adressen lädt die vorhandene, gefilterte Ansicht, alles andere geht geprüft an den normalen Browser.
   - Im Kinderprofil öffnet `WcExtern` (auch der Bedingungen-Link) erst nach Freigabe eines Erwachsenen unter „Freigaben“, genau einmal über „Freigegebene Adresse öffnen“.
   - Einschränkung: Eine Anmeldung per Popup (z. B. Google), die auf `window.opener` angewiesen ist, kann in der Hauptansicht scheitern. Dann hilft „Im Browser öffnen“. Prüfbar ist das nur am PC mit Konto (WC-19).

**Zweiter GitHub-Lauf 50435330617 (Stand 54624bf4f):** Rot war nur T-0813 „jede Aktion der zentralen Liste steht in der E2E-Tabelle“, ausgelöst durch die drei neuen Abmelde-Einträge. Behoben mit dem echten Ende-zu-Ende-Test `T0834KiPodcast_Ui.Abmelden_mit_Zustimmung`. Er prüft Seite, Menüband und das Werkzeug „befehl“, jeweils Nein (byte-gleich) und Ja (Anmeldung weg). Der Wächter `T0813ZustimmungAbdeckung.Bedient` erkennt dafür jetzt auch `Rufe(w, m, "befehl", new() { ["name"] = "…" })`. Das ist eine Erweiterung, keine Lockerung. Alle übrigen 7883 Kern-Tests waren grün, die früher wackelnden T-0825a und T-0755 ebenfalls.

Im selben Lauf war in App-Gruppe 10 T-0830d (Teil 2) rot. Ursache war `wc-begriff-neu`: Das Feld übernahm beim Verlassen und beim Autosichern, deshalb wurde halb Getipptes („7“) zum Begriff. Jetzt ist es ein einfaches Feld mit „Hinzufügen“ und Eingabetaste, wie in Garten und Mahnungen. Der getippte Text bleibt als Ansichtszustand je Dokument stehen, auch nach einer Ablehnung (T-0829a2). Lokal ist T-0830d Teil 2 danach grün.

**Dritter GitHub-Lauf 50440484698 (Stand 58192b7cd):**
- Alle zwölf App-Gruppen, Paket-, api- und Bau-Tests waren grün.
- Im Kern waren nur die festen Zählungen von T-0815 rot (Tabelle 120 → 123, mit E2E-Test 115 → 118, ab T-0815 50 → 53), wegen der drei neuen Abmelde-Zeilen.
- Ich habe die Zahlen mit Kommentar fortgeschrieben, wie es T-0821 bis T-0833 auch getan haben.

**Vierter GitHub-Lauf 50443665651 (Stand 50c3dd3bd):**
- Rot waren nur zwei Tests außerhalb des Studios.
- T-0772 „Budget erschöpft … Abbruch wirkt sofort“ ist eine Zeitmessung (5004 ms). Sie war schon im Ausgangsstand e4336e4d4 (Lauf 50416145535) rot.
- T-0820i „Kopfzeile: neun Business-Programme“ war in den Läufen 2 und 3 grün und besteht lokal. Seit Lauf 3 habe ich nur Zählwerte in T-0815 geändert.
- T-0815 und alle Wächter (T-0808, T-0813) waren grün.
- Die Bilder in `reports/T-0834/bilder/` stammen aus dem letzten lokalen UI-Testlauf (Begriffsliste mit „Hinzufügen“).

Tests:
- Kern: `T0834KiPodcastTests.Adressen` (jeder abgelehnte Fall), `Dateipfad_geprueft`, `Dateipfad_ohne_Verknuepfung` (echte Junction).
- UI: `T0834KiPodcast_Ui.Sicherheit_Dateipfade`, `Sicherheit_Fenster`, `Kinderprofil_extern`.

## Nachzüge nach der Abnahme (FREIGABE, 19.12.2026)

1. Bericht an den Code angeglichen (Adressregeln, 1500 Zeichen, WC-01 bis WC-33, Testzahlen, Läufe). Der Anzeigename von `T0834KiPodcastTests.Adressen` nennt jetzt die Ablehnungen statt „Downloads auch“.
2. „Folge starten“: `WcKnopf` bekam den Sperrwert bisher als `primaer` statt als `an`. Jetzt mit benannten Argumenten: Bei einer Folge mit übernommener MP3 ist der Knopf gesperrt, mit Hinweis darunter und als Tooltip. Auch der Befehl selbst lehnt ab. Test: `T0834KiPodcast_Ui.Starten_gesperrt_mit_mp3`.
3. Das stille `return` beim Datei-Symlink ist durch `Ueberspringen.Weil(...)` ersetzt. Junction und Datei-Symlink sind jetzt zwei Tests, damit die Junction immer läuft und zählt.
4. Kinderprofil: Trendo verfolgt alle Anfragen nach fremden Adressen, nicht nur die letzte. Jede freigegebene Anfrage bekommt einen eigenen Knopf `wc-extern-oeffnen-{i}` und öffnet genau einmal. Abgelehnte, abgelaufene und ausgeführte Anfragen fallen weg. Test: `T0834KiPodcast_Ui.Kinderprofil_extern` (zwei Anfragen, beide freigegeben, beide einzeln geöffnet).
5. Die englischen Quellenzitate von Wondercraft bleiben als Zitat stehen (mit Einverständnis der Abnahme).
6. Lauf 50452098039 (Stand 4e44a5b16): Nach dem Neustart der roten Jobs blieb nur T-0787 G2 (Rezepte) rot, zweimal in Gruppe 10. Ursache war ein Wettlauf im Test: `RealClick` lässt die UI-Warteschlange laufen, und auf einem schnellen Runner war das Einlesen schon fertig, bevor der Test `RzImportBusy` sah. Auf Wunsch des Koordinators an der Ursache behoben: Eine interne Test-Schranke (`RzImportSchranke`) hält das Einlesen im Hintergrund fest. Der Test prüft Busy direkt nach dem Klick, vor `Settle()`, und dann die freie Oberfläche („Lese …“, neu zeichnen, noch nichts angelegt). Erst danach öffnet er die Schranke. Neu wird auch geprüft, dass nicht auf dem UI-Faden gelesen wurde. Die 30-Sekunden-Grenze und alle bisherigen Prüfungen bleiben. Gegenprobe: Mit Einlesen im UI-Faden wird der Test rot.

## Abweichungen mit Grund

- **Eingebauter Browser:** Trendo hatte schon WebView2 über Mixamo und den 3D-Druck. Deshalb ist die Seite eingebaut statt im Standardbrowser. „Im Browser öffnen“ bleibt für den Fall, dass eine Anmeldung im Fenster nicht klappt.
- **Erlaubte Seiten im Fenster:** Im Fenster bleiben nur:
  - wondercraft.ai (https);
  - die Anmeldeseiten von Google, Apple und Microsoft;
  - `about:blank` und `blob:`-Adressen mit Wondercraft-Ursprung.

  Tondateien fremder Rechner, `data:`, jedes andere `about:` und `blob:` fremder Herkunft werden als Seitenaufruf abgelehnt (Sicherheitsprüfung). https-Adressen davon öffnet der normale Browser, im Kinderprofil erst nach Freigabe; andere Schemata öffnet Trendo gar nicht. Neue Fenster öffnet die Seite nie als eigenes Popup. Welche Anmeldung Wondercraft genau nutzt, ist nicht geprüft, weil kein echter Aufruf erlaubt war.
- **Kinderprofil:** Das Kind fragt an. Ein Erwachsener erlaubt die Anfrage unter „Freigaben“. Der nächste Klick öffnet die Seite genau einmal.
- **Länge:** Die Wunschlänge geht in den Einfügetext. Ab 2 Minuten sagt Trendo ehrlich, dass die Gratisseite etwa 1 bis 1,5 Minuten macht (Test 1:24).
- **Bedingungen:** Trendo verweist nur auf wondercraft.ai und nennt keine Einzelheiten der Bedingungen.

## Belege

- Kern: `tests/Trendo.Core.Tests/T0834KiPodcastTests.cs`, 17 Tests: 8 aus Teil A; 6 aus Teil B (Regie und Aussprache, Begriffe erkennen, Begriffsliste, Abgleich mit Whisper, Klang messen, Feintuning mit Quelle); 3 aus der Sicherheitsprüfung (Dateipfad, Junction, Datei-Symlink). Lokal 16 bestanden, 1 übersprungen: Der Datei-Symlink braucht Entwicklermodus oder Adminrechte (`Ueberspringen.Weil`), auf GitHub läuft er.
  - Adressen, Reihe und Anzahl, Einfügetext, Länge, Download-Kandidaten, Übernahme, Checkliste, Adapter;
  - lokal grün, zusammen mit PromptActionTests und QA-15: 96 von 96.
- UI: `tests/Trendo.App.Tests/T0834KiPodcastUiTests.cs`, 11 Tests: 3 aus Teil A; 3 aus Teil B (Begriffe und Regie, Prüfung nach der Übernahme mit echter MP3 und Whisper-Ersatz, echter Whisper-Lauf „Braucht den PC“); dazu Sicherheit_Dateipfade, Sicherheit_Fenster, Kinderprofil_extern, Abmelden_mit_Zustimmung und Starten_gesperrt_mit_mp3. Lokal 10 bestanden, 1 übersprungen (echter Whisper-Lauf).
  - der ganze Weg bis zum Podcast-Studio, Browser und Abmelden, Kinderprofil;
  - lokal grün, zusammen mit UebersichtEinfach, PromptBar, StudioFolds, StudioImages, ProgramCatalog und FreigabenKern: 23 von 23;
  - die Ersatzseite auf 127.0.0.1 wird geöffnet, aber nie von Trendo abgerufen (0 Abrufe).
- Bilder aus dem UI-Test: `reports/T-0834/bilder/kipodcast-reihe.png`, `kipodcast-fund.png`, `kipodcast-folge.png`, `kipodcast-begriffe.png`, `kipodcast-pruefung.png`.
- Stufe „Einfach“: Dokumentansicht 30 Knöpfe und 389 Wörter (Grenzen 40 und 400); Feintuning zugeklappt.
- Erster GitHub-Lauf 50426668845 (Stand 983af37f6): rot durch T-0808 (Abmelden-Knöpfe nicht in der Platten-Liste), den Versionstest (eigene Datei 0.9.153.md) und T-0830 (3) Verträge-Suche. Alle drei sind behoben. Die PowerShell-Tests T-0825a und T-0755 waren im Ausgangsstand nicht rot; sie berühren dieses Studio nicht und werden im zweiten Lauf beobachtet.
- **Fünfter GitHub-Lauf 50446813455 (Stand b8450d80f): komplett grün** (Kern, alle 12 App-Gruppen, Paket, api, Bau, Abschluss).
- Nachzüge nach der Abnahme (siehe unten), GitHub-Lauf dazu: siehe Rückmeldung an den Koordinator.

## Offen

- **Kein Lauf mit der echten Seite:** Ein echter Lauf auf der Wondercraft-Seite im eingebauten Browser fehlt. Dafür braucht es den PC und ein Wondercraft-Konto der Person, und Tests dürfen die Seite nicht aufrufen. WebView2 läuft im Testmodus nicht. Geprüft sind deshalb die geöffnete Adresse, die Regeln für den Browser und die Übernahme.
- **Kurze Folgen:** Längere Folgen als etwa 1,5 Minuten liefert die Gratisseite nach unserem Test nicht.
