# KI-Podcast (Wondercraft) – Testplan

Studio: KI-Podcast (Wondercraft) (STUDIO-AIPODCAST-01) · Bereich: Kreativ & Medien · Seite: `ki-podcast-programm` · Stand: 0.9.154 (Stand 8272234)

28 Tests sprechen dieses Programm an.

- T-0834 E2E KI-Podcast: „Bei Wondercraft abmelden“ über Seite, Menüband und Befehl – Nein: Anmeldeordner byte-gleich; Ja: Anmeldung weg
- T-0834 KI-Podcast (Wondercraft) – Adapter: Reihe aus Themen, Einfügetexte und Checkliste als Datei, Seite bedient nur die Person
- T-0834 KI-Podcast (Wondercraft) – Aussprache: Whisper-Wörter mit Sicherheit lesen, Begriffe abgleichen (auch über zwei Wörter), Funde mit Zeitmarke
- T-0834 KI-Podcast (Wondercraft) – Begriffe erkennen: Abkürzungen, englische Wörter, Fremdwörter; deutsche Wörter auf -ing und Umlaute bleiben unberührt
- T-0834 KI-Podcast (Wondercraft) – Begriffsliste: Vorschlag, Hinweis ändern bleibt, Entfernen bleibt entfernt, Notizen zählen, Grenzen mit verständlicher Ablehnung
- T-0834 KI-Podcast (Wondercraft) – Browser: Wondercraft und Anmeldeseiten bleiben im Fenster; fremde Tondateien, data:, about: (außer blank) und fremde blob: nicht
- T-0834 KI-Podcast (Wondercraft) – Checkliste: abhaken und zurücknehmen, ungültiger Schritt abgelehnt
- T-0834 KI-Podcast (Wondercraft) – Download-Ordner: nur MP3 nach dem Start einer Folge, keine halben Downloads, Abgelehnte nicht wieder
- T-0834 KI-Podcast (Wondercraft) – Einfügetext: Deutsch, Folge n von N, Länge, Bezug auf vorige und nächste Folge, höchstens 1500 Zeichen
- T-0834 KI-Podcast (Wondercraft) – Feintuning nur mit Quelle von wondercraft.ai, ehrlicher Hinweis zum Plan; Bedingungen nur verlinkt
- T-0834 KI-Podcast (Wondercraft) – Klang: gleichförmige Stimme ohne Pausen heißt „monoton“ und „kaum Pausen“, wechselnde Stimme „lebendig“ mit Betonung; Stille wird gemeldet
- T-0834 KI-Podcast (Wondercraft) – Länge ehrlich: über 1 Minute Hinweis auf 1–1,5 Minuten der Gratisseite (Test 1:24)
- T-0834 KI-Podcast (Wondercraft) – Regie im Einfügetext: lebendig, Gefühle, Lachen, Pausen, keine Vorlese-Stimme; Aussprache nur für Begriffe dieser Folge; höchstens 1500 Zeichen
- T-0834 KI-Podcast (Wondercraft) – Reihe: Anzahl 1–30, Themen bleiben, Folge mit MP3 wird nie still entfernt, Zahlen auch als Text
- T-0834 KI-Podcast (Wondercraft) – Übernahme: Kopie mit Folgenname (Umlaute, -2 bei Gleichnamigen), Original bleibt, Herkunft, keine zweite MP3 je Folge
- T-0834 KI-Podcast B (echt): whisper.cpp hört eine echte deutsche Sprachaufnahme und liefert Wörter mit Sicherheit – braucht Whisper aus der KI-Bibliothek
- T-0834 KI-Podcast B: Aussprache- und Klangprüfung der übernommenen MP3 – 16-kHz-WAV an Whisper, Funde mit Zeitmarke, Klang gemessen, ohne Whisper klarer Hinweis, Ergebnis bleibt an der Folge
- T-0834 KI-Podcast B: Begriffsliste (Vorschlag, Hinweis ändern, Ablehnung bleibt im Feld, Name ergänzen), Regie und Aussprache im Einfügetext, Feintuning mit Quelle
- T-0834 KI-Podcast Sicherheit: Abspielen im Trendo-Player; fremde, Netz- und Programmpfade aus dem Dokument werden nie geöffnet, geprüft oder angelegt
- T-0834 KI-Podcast Sicherheit: MP3-Pfad aus dem Dokument nur als .mp3 im Podcast-Ordner, kein Netz-, Geräte- oder Umweg-Pfad
- T-0834 KI-Podcast Sicherheit: Seitenaufrufe und neue Fenster nur gefiltert in der eigenen Ansicht, nie als eigenes Popup
- T-0834 KI-Podcast Sicherheit: Verknüpfungen (Junction, Symlink) im Podcast-Ordner werden abgelehnt
- T-0834 KI-Podcast Sicherheit: eine MP3 als Datei-Symlink im Podcast-Ordner wird abgelehnt
- T-0834 KI-Podcast im Kinderprofil: Seite erst nach Freigabe eines Erwachsenen, genau einmal
- T-0834 KI-Podcast im Kinderprofil: fremde Adressen öffnen sich erst nach Freigabe eines Erwachsenen, genau einmal
- T-0834 KI-Podcast: Reihe planen, ehrliche Länge, Folge starten (Text kopiert, Seite geöffnet, nie abgerufen), MP3 nach Zustimmung übernehmen, ins Podcast-Studio
- T-0834 KI-Podcast: „Folge starten“ ist bei einer Folge mit übernommener MP3 gesperrt – Knopf, Hinweis und Befehl
- T-0834 KI-Podcast: „Im Browser öffnen“ startet den normalen Browser mit der Seite; Abmelden löscht die Sitzung
