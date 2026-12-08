# STUDIO-TVWATCH-01 – TV- & Uhr-Apps: Funktionskatalog

Funktionen nach den Vorbildern (Compose for TV, Wear OS – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/android-apps-kodular-androidstudio.md`), Stand 08.12.2026.
Gemeinsamer Kern mit „Android-Apps“. Keine Verbindung zu anderen TV-Projekten.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| TU-01 | Fernseher nur mit Steuerkreuz, Fokus immer sichtbar | Compose for TV | umgesetzt | bis zur Mediathek und zurück nur mit Tasten | T0825bGeraete_Ui |
| TU-02 | Fokusweg mit Nummern und Prüfung auf Sackgassen | Compose for TV | umgesetzt | unerreichbare Teile werden genannt | T0825bGeraeteTests, T0825bGeraete_Ui |
| TU-03 | Randabstand und Schrift für drei Meter | Compose for TV | umgesetzt | jede Schrift mindestens 21 sp | T0825bGeraete_Ui |
| TU-04 | Uhr rund, groß rund und eckig, Tippziele ab 48 dp | Wear OS | umgesetzt | jedes Ziel gemessen | T0825bGeraete_Ui |
| TU-05 | Krone rollt die Seite | Wear OS | umgesetzt | Rollweg geprüft | T0825bGeraete_Ui |
| TU-06 | Vorlagen Medienliste, Bilderrahmen, zwei Timer, Zähler und leere Apps, im Studio bedienbar | – | umgesetzt | Timer läuft ab und vibriert | T0825bGeraete_Ui |
| TU-07 | Eigene Bilder im Bilderrahmen mit Herkunft | – | umgesetzt | EXIF weg, kaputte Dateien abgelehnt | T0825bGeraete_Ui |
| TU-08 | Kotlin-Projekt für Android TV und Wear OS | Android Studio | umgesetzt | Bau mit SDK bei GitHub siehe `reports/T-0825b/logs/github-bau.txt` | T0825bGeraete_Ui |
| TU-09 | Web-App für den TV-Browser, ohne Internet | – | umgesetzt | echter Browser auf dem PC, Server aus; kein echter Fernseher | T0825bGeraete_Ui |
| TU-10 | KI fügt einen Knopf hinzu; Claude baut mit | – | umgesetzt | Brücke und Grenzen | T0825bGeraete_Ui |
