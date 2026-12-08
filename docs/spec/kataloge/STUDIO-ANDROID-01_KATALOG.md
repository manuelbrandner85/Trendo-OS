# STUDIO-ANDROID-01 – Android-Apps: Funktionskatalog

Funktionen nach den Vorbildern (Android Studio, Kodular – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/android-apps-kodular-androidstudio.md`), Stand 08.12.2026.
Abgrenzung: „Apps zusammenklicken“ baut Werkzeuge für Trendo selbst, „Webseite bauen“ Internetseiten.
„Test“ nennt die Testklasse (T0825bGeraeteTests = Kern, T0825bGeraete_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| AN-01 | Bildschirme aus elf Teilen, anklicken, ziehen, Tasten | Kodular | umgesetzt | Reihenfolge nach Ziehen und Alt+Pfeil, Entf nimmt Regeln mit | T0825bGeraete_Ui |
| AN-02 | Vorschau in echten Gerätegrößen, hell und dunkel, Schrift bis 200 % | Android Studio | umgesetzt | jede Größe wählbar, Schrift doppelt so groß | T0825bGeraete_Ui |
| AN-03 | Mehrere Seiten mit Zurück | Android Studio | umgesetzt | Notiz öffnen, Esc zurück | T0825bGeraete_Ui |
| AN-04 | Regeln aus Wenn, Falls und Dann, als Satz lesbar | Kodular | umgesetzt | Regel eingestellt, App verhält sich so | T0825bGeraete_Ui |
| AN-05 | Werte und Listen, auf dem Gerät gemerkt, überall umbenennen | Kodular | umgesetzt | Umbenennen hin und zurück gleich, Gebrauchtes bleibt | T0825bGeraeteTests |
| AN-06 | Ausprobieren im Studio mit denselben Regeln wie im erzeugten Code | Kodular | umgesetzt | 300 zufällige Apps: C# und JavaScript gleich; Kotlin-Test in jedem Projekt | T0825bGeraeteTests |
| AN-07 | Fünf Vorlagen: Einkaufsliste, Ausgaben, Trinkgeld, Notizen, leer | Kodular | umgesetzt | jede ohne Hinweis | T0825bGeraeteTests |
| AN-08 | Vollständiges Kotlin-Projekt mit Gradle-Wrapper, Test und GitHub-Ablauf | Android Studio | umgesetzt | ZIP vollständig; Bau mit SDK bei GitHub siehe `reports/T-0825b/logs/github-bau.txt` | T0825bGeraete_Ui |
| AN-09 | Web-App zum Installieren, läuft ohne Internet | – | umgesetzt | echter Browser, Server aus, neu geladen | T0825bGeraete_Ui |
| AN-10 | Name, Symbol, Farbe, Kennung, Version, Rechte mit Begründung, Store-Checkliste | Android Studio | umgesetzt | Kennung geprüft | T0825bGeraeteTests |
| AN-11 | Test-App (APK) bauen, wenn das Android-SDK da ist | Android Studio | umgesetzt | mit ersetztem Gradle: Frage, Abbruch, Fehler; auf diesem PC ohne SDK | T0825bGeraete_Ui |
| AN-12 | Eigene Bilder mit Herkunft, ohne Aufnahmeort | – | umgesetzt | EXIF weg, kaputte Dateien abgelehnt | T0825bGeraete_Ui |
| AN-13 | KI fügt einen Knopf hinzu; Claude baut mit | – | umgesetzt | Brücke anlegen, ändern, speichern, exportieren, rückgängig; Grenzen | T0825bGeraete_Ui |
