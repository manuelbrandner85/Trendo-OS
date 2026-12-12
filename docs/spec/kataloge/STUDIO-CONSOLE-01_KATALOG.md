# STUDIO-CONSOLE-01 – Konsolenspiele portieren: Funktionskatalog

Funktionen nach den Vorbildern (PS2Recomp, N64Recomp, RetroArch/Libretro – nur Funktionen aus README, Wiki und Fachberichten, Clean-Room; Analyse `docs/claude/vorbilder/konsole-ps2recomp-n64recomp.md`), Stand 12.12.2026.
Grenze: nur eigene Spiele, frei lizenzierte Programme und frei verteilte Homebrew-Spiele; Trendo lädt keine ROMs, ISOs oder BIOS-Dateien von Kaufspielen.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (FreePortTests, GameLibraryTests = Kern; ConsolePort_Ui, GameLibrary_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| KO-01 | PS2-Programm (ELF) prüfen; Disc-Startprogramme, SYSTEM.CNF und Fremdformate abweisen | PS2Recomp | umgesetzt | echte und gefälschte Dateien | FreePortTests |
| KO-02 | Lizenzprüfung: freie Lizenz im selben Projekt, höchstens 3 Ebenen darüber, Umgehungen erkannt | – (Projektregel) | umgesetzt | MIT/BSD mit „All rights reserved“ frei, Umgehungen nicht | FreePortTests |
| KO-03 | Konfigurationsdatei (TOML) mit Eingabe, Ausgabe und Bindungen; falsche Bindungen benannt | PS2Recomp, N64Recomp | umgesetzt | Inhalt der config.toml | FreePortTests |
| KO-04 | Voraussetzungen prüfen (Rekompilierer, CMake, Compiler, Pfadlänge); fehlt etwas → BLOCKIERT, nichts startet | PS2Recomp (Build mit CMake) | umgesetzt | Start gesperrt, kein Aufruf | FreePortTests, ConsolePort_Ui |
| KO-05 | Geführter Lauf bis zur Ergebnisdatei mit SHA-256, Dateiliste, laufend gesichertem Protokoll und Abbrechen | PS2Recomp | umgesetzt | nachgebildete Werkzeuge, zweiter Lauf räumt nur Eigenes auf | FreePortTests, ConsolePort_Ui |
| KO-06 | Probelauf des gebauten Programms mit Zeitlimit und Hänger-Erkennung | N64Recomp-Ports | umgesetzt | echter Prozess, Ende nach Zeitlimit; ohne Lebenszeichen kein Erfolg | FreePortTests, ConsolePort_Ui |
| KO-07 | Feste Werkzeug-Fassung einrichten und Fehler verständlich melden | – | umgesetzt | Skills liegen im Projekt, Git-Fehler als Satz | ConsolePort_Ui |
| KO-08 | Bibliothek mit Filter: eigene Spielideen, frei lizenzierte Projekte, Homebrew; jeder Eintrag beschrieben, lizenziert, mit Cover | RetroArch | umgesetzt | keine Kaufspiele, keine Konsolen-Marken im Katalog | GameLibraryTests, GameLibrary_Ui |
| KO-09 | Homebrew im Emulator starten, nur mit richtiger Prüfsumme | RetroArch | umgesetzt | falsche Prüfsumme startet nicht | GameLibrary_Ui |
| KO-10 | Eigenen Wunsch prüfen und als eigenes Spiel an Claude geben (Nachbau-Verbot) | – | umgesetzt | leerer Wunsch bleibt in der Bibliothek | GameLibrary_Ui |
| KO-11 | Eigene Disc portieren: Besitz bestätigen, dann Auftrag an Claude | – | teilweise | Sperre und Auftrag geprüft; das Ergebnis der Portierung prüft Trendo nicht | ConsolePort_Ui |
| KO-12 | Pakete für andere Geräte (Linux, Mac, Steam Deck, Android, PS Vita) | N64Recomp-Ports | teilweise | nur Auftrag an Claude, kein eigener Bau, kein Ergebnistest | – |
| KO-13 | Funktionsliste der Rekompilierung ansehen, Stubs und Patches bearbeiten | N64Recomp, PS2Recomp | offen | – | – |
| KO-14 | Mod-Werkzeuge für portierte eigene Spiele | N64Recomp | offen | – | – |
| KO-15 | Bild des laufenden Ports im Trendo-Fenster | RetroArch | offen | – | – |
