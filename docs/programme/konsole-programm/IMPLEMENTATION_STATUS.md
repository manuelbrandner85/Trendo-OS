# Konsolenspiele portieren – Umsetzungsstand

Studio: Konsolenspiele portieren (STUDIO-CONSOLE-01) · Bereich: 3D & Spiele · Seite: `konsole-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| KO-01 | PS2-Programm (ELF) prüfen; Disc-Startprogramme, SYSTEM.CNF und Fremdformate abweisen | Implementiert | `FreePortTests` |
| KO-02 | Lizenzprüfung: freie Lizenz im selben Projekt, höchstens 3 Ebenen darüber, Umgehungen erkannt | Implementiert | `FreePortTests` |
| KO-03 | Konfigurationsdatei (TOML) mit Eingabe, Ausgabe und Bindungen; falsche Bindungen benannt | Implementiert | `FreePortTests` |
| KO-04 | Voraussetzungen prüfen (Rekompilierer, CMake, Compiler, Pfadlänge); fehlt etwas → BLOCKIERT, nichts startet | Implementiert | `FreePortTests, ConsolePort_Ui` |
| KO-05 | Geführter Lauf bis zur Ergebnisdatei mit SHA-256, Dateiliste, laufend gesichertem Protokoll und Abbrechen | Implementiert | `FreePortTests, ConsolePort_Ui` |
| KO-06 | Probelauf des gebauten Programms mit Zeitlimit und Hänger-Erkennung | Implementiert | `FreePortTests, ConsolePort_Ui` |
| KO-07 | Feste Werkzeug-Fassung einrichten und Fehler verständlich melden | Implementiert | `ConsolePort_Ui` |
| KO-08 | Bibliothek mit Filter: eigene Spielideen, frei lizenzierte Projekte, Homebrew; jeder Eintrag beschrieben, lizenziert, mit Cover | Implementiert | `GameLibraryTests, GameLibrary_Ui` |
| KO-09 | Homebrew im Emulator starten, nur mit richtiger Prüfsumme | Implementiert | `GameLibrary_Ui` |
| KO-10 | Eigenen Wunsch prüfen und als eigenes Spiel an Claude geben (Nachbau-Verbot) | Implementiert | `GameLibrary_Ui` |
| KO-11 | Eigene Disc portieren: Besitz bestätigen, dann Auftrag an Claude | In Arbeit | `ConsolePort_Ui` |
| KO-12 | Pakete für andere Geräte (Linux, Mac, Steam Deck, Android, PS Vita) | In Arbeit | `–` |
| KO-13 | Funktionsliste der Rekompilierung ansehen, Stubs und Patches bearbeiten | Geplant | `–` |
| KO-14 | Mod-Werkzeuge für portierte eigene Spiele | Geplant | `–` |
| KO-15 | Bild des laufenden Ports im Trendo-Fenster | Geplant | `–` |

0 von 15 Funktionen getestet.
