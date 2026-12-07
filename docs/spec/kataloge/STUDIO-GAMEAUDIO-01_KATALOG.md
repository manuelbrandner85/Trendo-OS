# STUDIO-GAMEAUDIO-01 – Spiel-Sound & Musik: Funktionskatalog

Funktionen nach den Vorbildern (FMOD Studio, Wwise, sfxr, BeepBox – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/spielklang-fmod-beepbox.md`), Stand 08.12.2026.
Abgrenzung: „Trendo Musik“ macht ganze Lieder, „Audio bearbeiten“ schneidet einzelne Aufnahmen. Hier entsteht der Klang eines Spiels mit seinen Regeln.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824c_Klang = Kern, T0824cKlang_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| SK-01 | 14 Klangarten mit Sorten und Reglern für Tonhöhe, Länge, Helligkeit, Härte und Hall | sfxr | umgesetzt | jede Art als Samples gemessen: Länge, Spitze, Gleichanteil, Ende | T0824c_Klang |
| SK-02 | Feste Saat: gleiche Saat, gleiche Samples; neu würfeln und vier Varianten | sfxr | umgesetzt | Samples verglichen | T0824c_Klang, T0824cKlang_Ui |
| SK-03 | Ereignisse mit Varianten nach Gewicht, Tonhöhe und Lautstärke zufällig in Grenzen | FMOD | umgesetzt | Grenzen und Anteile gezählt | T0824c_Klang |
| SK-04 | Wichtigkeit, Höchstzahl gleichzeitig, Verhalten bei voller Zahl, Mindestabstand | FMOD | umgesetzt | Protokoll des Motors | T0824c_Klang |
| SK-05 | Musik in Abschnitten und Spuren nach Spiellage, Wechsel am Schlag, Takt oder Abschnittsende | FMOD, Wwise | umgesetzt | Wechsel liegt auf dem gerechneten Sample | T0824c_Klang |
| SK-06 | Noten- und Schlagzeugraster mit Maus und Tasten | BeepBox | umgesetzt | Klick, Ziehen, Pfeile und Enter | T0824cKlang_Ui |
| SK-07 | Nahtlose Schleifen, Überblendung für Aufnahmen | BeepBox | umgesetzt | kein Sprung an der Naht, Länge auf das Sample | T0824c_Klang |
| SK-08 | Mischpult mit Gruppen, Stummschalten und Absenken der Musik bei Sprache | FMOD, Wwise | umgesetzt | Absenkung in dB gemessen | T0824c_Klang |
| SK-09 | Lautheit nach EBU R128 messen und angleichen, Spitze höchstens −1 dBTP | Wwise | umgesetzt | Prüfton −23 dBFS misst −23,0 LUFS | T0824c_Klang |
| SK-10 | Probelauf live mit Lage-Regler oder als durchgerechneter Ablauf mit Protokoll | FMOD | umgesetzt | Motor als Tonquelle gelesen, nichts abgespielt | T0824cKlang_Ui |
| SK-11 | Aufnahmen (WAV, MP3, OGG, FLAC, Mikrofon) mit Lizenzliste; ohne Lizenz kein Export | – | umgesetzt | Export gesperrt, danach Urheber in lizenzen.csv | T0824cKlang_Ui |
| SK-12 | MIDI hinein und hinaus | BeepBox | umgesetzt | Noten hin und zurück gleich | T0824c_Klang, T0824cKlang_Ui |
| SK-13 | Klangpaket mit WAV, OGG und `spielklang.json`; Beigaben für Godot und Unreal | FMOD | umgesetzt | Paket gelesen, ffprobe liest OGG; Skripte in keiner Engine ausgeführt | T0824c_Klang, T0824cKlang_Ui |
| SK-14 | Speichern und Laden; kaputte Dateien werden abgelehnt statt leer geöffnet | – | umgesetzt | hin und zurück gleich, falsche Werte abgelehnt | T0824c_Klang |
| SK-15 | KI legt ein neues Ereignis mit Klängen an, ändert nichts Vorhandenes, sieht keine Notizen und Pfade | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig | T0824cKlang_Ui |
