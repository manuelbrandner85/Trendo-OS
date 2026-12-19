# KI-Podcast (Wondercraft) – Testergebnisse

Studio: KI-Podcast (Wondercraft) (STUDIO-AIPODCAST-01) · Bereich: Kreativ & Medien · Seite: `ki-podcast-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 27 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0834 E2E KI-Podcast: „Bei Wondercraft abmelden“ über Seite, Menüband und Befehl – Nein: Anmeldeordner byte-gleich; Ja: Anmeldung weg | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Adapter: Reihe aus Themen, Einfügetexte und Checkliste als Datei, Seite bedient nur die Person | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Aussprache: Whisper-Wörter mit Sicherheit lesen, Begriffe abgleichen (auch über zwei Wörter), Funde mit Zeitmarke | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Begriffe erkennen: Abkürzungen, englische Wörter, Fremdwörter; deutsche Wörter auf -ing und Umlaute bleiben unberührt | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Begriffsliste: Vorschlag, Hinweis ändern bleibt, Entfernen bleibt entfernt, Notizen zählen, Grenzen mit verständlicher Ablehnung | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Browser: Wondercraft und Anmeldeseiten bleiben im Fenster; fremde Tondateien, data:, about: (außer blank) und fremde blob: nicht | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Checkliste: abhaken und zurücknehmen, ungültiger Schritt abgelehnt | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Download-Ordner: nur MP3 nach dem Start einer Folge, keine halben Downloads, Abgelehnte nicht wieder | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Einfügetext: Deutsch, Folge n von N, Länge, Bezug auf vorige und nächste Folge, höchstens 1500 Zeichen | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Feintuning nur mit Quelle von wondercraft.ai, ehrlicher Hinweis zum Plan; Bedingungen nur verlinkt | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Klang: gleichförmige Stimme ohne Pausen heißt „monoton“ und „kaum Pausen“, wechselnde Stimme „lebendig“ mit Betonung; Stille wird gemeldet | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Länge ehrlich: über 1 Minute Hinweis auf 1–1,5 Minuten der Gratisseite (Test 1:24) | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Regie im Einfügetext: lebendig, Gefühle, Lachen, Pausen, keine Vorlese-Stimme; Aussprache nur für Begriffe dieser Folge; höchstens 1500 Zeichen | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Reihe: Anzahl 1–30, Themen bleiben, Folge mit MP3 wird nie still entfernt, Zahlen auch als Text | ✓ bestanden |
| T-0834 KI-Podcast (Wondercraft) – Übernahme: Kopie mit Folgenname (Umlaute, -2 bei Gleichnamigen), Original bleibt, Herkunft, keine zweite MP3 je Folge | ✓ bestanden |
| T-0834 KI-Podcast B (echt): whisper.cpp hört eine echte deutsche Sprachaufnahme und liefert Wörter mit Sicherheit – braucht Whisper aus der KI-Bibliothek | übersprungen |
| T-0834 KI-Podcast B: Aussprache- und Klangprüfung der übernommenen MP3 – 16-kHz-WAV an Whisper, Funde mit Zeitmarke, Klang gemessen, ohne Whisper klarer Hinweis, Ergebnis bleibt an der Folge | ✓ bestanden |
| T-0834 KI-Podcast B: Begriffsliste (Vorschlag, Hinweis ändern, Ablehnung bleibt im Feld, Name ergänzen), Regie und Aussprache im Einfügetext, Feintuning mit Quelle | ✓ bestanden |
| T-0834 KI-Podcast Sicherheit: Abspielen im Trendo-Player; fremde, Netz- und Programmpfade aus dem Dokument werden nie geöffnet, geprüft oder angelegt | ✓ bestanden |
| T-0834 KI-Podcast Sicherheit: MP3-Pfad aus dem Dokument nur als .mp3 im Podcast-Ordner, kein Netz-, Geräte- oder Umweg-Pfad | ✓ bestanden |
| T-0834 KI-Podcast Sicherheit: Seitenaufrufe und neue Fenster nur gefiltert in der eigenen Ansicht, nie als eigenes Popup | ✓ bestanden |
| T-0834 KI-Podcast Sicherheit: Verknüpfungen (Junction, Symlink) im Podcast-Ordner werden abgelehnt | ✓ bestanden |
| T-0834 KI-Podcast Sicherheit: eine MP3 als Datei-Symlink im Podcast-Ordner wird abgelehnt | ✓ bestanden |
| T-0834 KI-Podcast im Kinderprofil: Seite erst nach Freigabe eines Erwachsenen, genau einmal | ✓ bestanden |
| T-0834 KI-Podcast im Kinderprofil: fremde Adressen öffnen sich erst nach Freigabe eines Erwachsenen, genau einmal | ✓ bestanden |
| T-0834 KI-Podcast: Reihe planen, ehrliche Länge, Folge starten (Text kopiert, Seite geöffnet, nie abgerufen), MP3 nach Zustimmung übernehmen, ins Podcast-Studio | ✓ bestanden |
| T-0834 KI-Podcast: „Folge starten“ ist bei einer Folge mit übernommener MP3 gesperrt – Knopf, Hinweis und Befehl | ✓ bestanden |
| T-0834 KI-Podcast: „Im Browser öffnen“ startet den normalen Browser mit der Seite; Abmelden löscht die Sitzung | ✓ bestanden |
