# STUDIO-INSTALLER-01 – Installer bauen: Funktionskatalog

Funktionen nach den Vorbildern (Inno Setup, Advanced Installer, Velopack – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/installer-inno-velopack.md`), Stand 08.12.2026.
Abgrenzung: Das Programm selbst entsteht in „Desktop-Programme“, „Kommandozeilen-Programme“ oder außerhalb von Trendo.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0825a_Setup = Kern, T0825aInstaller_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| IB-01 | Programmordner wählen; Hauptprogramm, Name, Version und Herausgeber kommen aus der EXE | Advanced Installer | umgesetzt | gelesen, nicht gestartet; Laufwerk und Benutzerordner werden abgelehnt | T0825a_Setup, T0825aInstaller_Ui |
| IB-02 | Dateien weglassen, einzeln, als Ordner oder nach Endung | Inno Setup | umgesetzt | weggelassene Dateien fehlen im Setup | T0825a_Setup, T0825aInstaller_Ui |
| IB-03 | Symbol aus ICO oder PNG | Advanced Installer | umgesetzt | sieben Größen, kaputte Bilder werden abgelehnt | T0825aInstaller_Ui |
| IB-04 | Kennung, die über Versionen gleich bleibt | Inno Setup | umgesetzt | folgt dem Namen, bis man sie selbst setzt; gleiche AppId je Kennung | T0825a_Setup, T0825aInstaller_Ui |
| IB-05 | Prüfung: fehlende Dateien, Debug-Bau, Schlüsseldateien, Zugangsdaten, Benutzerpfade, Version, Größe, Signatur | Advanced Installer | umgesetzt | jeder Fall wird gefunden, der Fund selbst wird nicht gezeigt | T0825a_Setup |
| IB-06 | Ein Befund springt zur Stelle | – | umgesetzt | Klick wählt die Datei | T0825aInstaller_Ui |
| IB-07 | Setup ohne Administrator mit Startmenü, Desktop und Entfernen | Velopack | umgesetzt | echt gebaut; jede Datei im Paket gleicht dem Original; nicht installiert | T0825a_Setup, T0825aInstaller_Ui |
| IB-08 | Starter für Programme ohne Velopack | – | umgesetzt | Angaben und Exitcode kommen unverändert an | T0825a_Setup |
| IB-09 | Portables ZIP mit Prüfsummen | – | umgesetzt | alle Prüfsummen stimmen | T0825a_Setup |
| IB-10 | Inno-Setup-Projekt mit Lizenztext, wahlweise für alle Benutzer | Inno Setup | umgesetzt | Namen richtig maskiert; mit Inno Setup selbst nicht übersetzt, weil es hier fehlt | T0825a_Setup |
| IB-11 | Update-Dateien und Neuerungen | Velopack | umgesetzt | Dateien vorhanden, Neuerungen im Paket | T0825a_Setup, T0825aInstaller_Ui |
| IB-12 | Beispielprogramm zum Ausprobieren | – | umgesetzt | in Trendo gebaut | T0825aInstaller_Ui |
| IB-13 | Fremde Setups: Öffnen liest keinen Ordner, Bauen erst nach dem Ja der Person | – | umgesetzt | Claude kann weder vertrauen noch den Ordner setzen | T0825aInstaller_Ui |
| IB-14 | KI schreibt Neuerungen, ändert nichts anderes | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt; Echtlauf mit lokaler KI | T0825aInstaller_Ui |
