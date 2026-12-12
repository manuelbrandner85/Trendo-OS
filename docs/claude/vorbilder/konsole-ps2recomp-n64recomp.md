# Vorbild-Analyse Konsolenspiele portieren: PS2Recomp, N64Recomp, RetroArch (Clean-Room)

- Programme: „Konsolenspiele portieren“
- Vorbilder: PS2Recomp (statische Rekompilierung von PS2-ELF-Programmen nach C++, GPL-3 – nur Vorbild und als getrennt geholtes Werkzeug, kein Code übernommen), N64Recomp (statische Rekompilierung von N64-Programmen nach C, MIT – nur Bedienkonzept), RetroArch/Libretro (Starter für Emulatoren mit Bibliothek, GPL-3 – nur Bedienkonzept)
- Werkzeug: Funktionsumfang aus README, Wiki und Fachberichten; kein fremder Code, keine fremden Texte oder Grafiken. Nur eigene Spiele, frei lizenzierte Programme und frei verteilte Homebrew-Spiele – keine Kaufspiele, keine ROMs/ISOs/BIOS (Projektregel). Quellen: https://raw.githubusercontent.com/ran-j/PS2Recomp/main/README.md, https://github.com/N64Recomp/N64Recomp, https://github.com/N64Recomp/N64Recomp/wiki, https://www.timeextension.com/news/2026/01/native-pc-ports-of-ps2-games-could-be-on-the-way-thanks-to-new-recompilation-experiment, https://docs.libretro.com (abgerufen 12.12.2026). Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Programm prüfen, bevor etwas läuft: PS2-ELF erkannt, Disc-Startprogramme, SYSTEM.CNF und Fremdformate abgewiesen
- ✓ Lizenzprüfung: nur freie Lizenz im selben Projekt (MIT, BSD …), Umgehungen werden erkannt
- ✓ Konfigurationsdatei (TOML) mit Eingabe, Ausgabe und Bindungen wie bei PS2Recomp; falsche Bindungen werden benannt
- ✓ Voraussetzungen prüfen (Rekompilierer, CMake, Compiler, Pfadlänge) – fehlt etwas, startet nichts und das Protokoll sagt BLOCKIERT
- ✓ Geführter Lauf bis zur Ergebnisdatei mit SHA-256, Dateiliste und laufend gesichertem Protokoll; Abbrechen möglich
- ✓ Probelauf des gebauten Programms mit Zeitlimit und Erkennung von Hängern
- ✓ Bibliothek wie bei RetroArch: eigene Spielideen, frei lizenzierte Projekte, Homebrew mit Prüfsumme im Emulator, Filter nach Art
- ✓ Eigener Wunsch wird geprüft und als eigenes Spiel an Claude gegeben (mit Nachbau-Verbot für Kaufspiele)
- ◐ Eigene Disc portieren: Besitz-Bestätigung und Auftrag an Claude sind da, die eigentliche Arbeit liegt bei Claude Code und ist nicht automatisch geprüft
- ◐ Pakete für andere Geräte (z. B. Steam Deck): nur als Auftrag an Claude, kein eigener Bau in Trendo
- ✗ Ansicht der rekompilierten Funktionen (Liste, Stubs, Patches bearbeiten) wie die Funktionsliste von N64Recomp
- ✗ Mod-Werkzeuge für portierte eigene Spiele (Patches als eigene Datei)
- ✗ Grafik-Ausgabe des Ports im Trendo-Fenster (heute nur Prozess mit Protokoll)

## Bedienkonzept
Schritte als Reiter oben: Bibliothek · Freies Spiel portieren · Eigene Disc · Werkzeuge · Portieren · Geräte. Links bzw. oben die Auswahl (Karte, Lizenz, Programm, Ordner), darunter der Lauf mit Protokoll im Festbreiten-Text. Gesperrte Schritte bleiben sichtbar und sagen, was fehlt.

## Nächste Schritte
1. Funktionsliste aus der TOML-Datei anzeigen und Stubs/Patches im Programm bearbeiten
2. Geräte-Pakete selbst bauen und prüfen (Linux/Steam Deck) statt nur zu beauftragen
3. Bild des laufenden Ports im Fenster zeigen
