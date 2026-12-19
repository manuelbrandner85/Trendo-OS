# Konsolenspiele portieren – Funktionsmatrix

Studio: Konsolenspiele portieren (STUDIO-CONSOLE-01) · Bereich: 3D & Spiele · Seite: `konsole-programm` · Stand: 0.9.154 (Stand 8272234)

Quelle: `docs/spec/kataloge/STUDIO-CONSOLE-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| KO-01 | PS2-Programm (ELF) prüfen; Disc-Startprogramme, SYSTEM.CNF und Fremdformate abweisen | Vorhanden | umgesetzt |
| KO-02 | Lizenzprüfung: freie Lizenz im selben Projekt, höchstens 3 Ebenen darüber, Umgehungen erkannt | Vorhanden | umgesetzt |
| KO-03 | Konfigurationsdatei (TOML) mit Eingabe, Ausgabe und Bindungen; falsche Bindungen benannt | Vorhanden | umgesetzt |
| KO-04 | Voraussetzungen prüfen (Rekompilierer, CMake, Compiler, Pfadlänge); fehlt etwas → BLOCKIERT, nichts startet | Vorhanden | umgesetzt |
| KO-05 | Geführter Lauf bis zur Ergebnisdatei mit SHA-256, Dateiliste, laufend gesichertem Protokoll und Abbrechen | Vorhanden | umgesetzt |
| KO-06 | Probelauf des gebauten Programms mit Zeitlimit und Hänger-Erkennung | Vorhanden | umgesetzt |
| KO-07 | Feste Werkzeug-Fassung einrichten und Fehler verständlich melden | Vorhanden | umgesetzt |
| KO-08 | Bibliothek mit Filter: eigene Spielideen, frei lizenzierte Projekte, Homebrew; jeder Eintrag beschrieben, lizenziert, mit Cover | Vorhanden | umgesetzt |
| KO-09 | Homebrew im Emulator starten, nur mit richtiger Prüfsumme | Vorhanden | umgesetzt |
| KO-10 | Eigenen Wunsch prüfen und als eigenes Spiel an Claude geben (Nachbau-Verbot) | Vorhanden | umgesetzt |
| KO-11 | Eigene Disc portieren: Besitz bestätigen, dann Auftrag an Claude | Teilweise vorhanden | teilweise |
| KO-12 | Pakete für andere Geräte (Linux, Mac, Steam Deck, Android, PS Vita) | Teilweise vorhanden | teilweise |
| KO-13 | Funktionsliste der Rekompilierung ansehen, Stubs und Patches bearbeiten | Noch zu entwickeln | offen |
| KO-14 | Mod-Werkzeuge für portierte eigene Spiele | Noch zu entwickeln | offen |
| KO-15 | Bild des laufenden Ports im Trendo-Fenster | Noch zu entwickeln | offen |

## Werkzeuge der Oberfläche
- auftrag-einklappen
- Los
- KI ▾
- Claude
- Markierung an Claude
- kie.ai
- Erkläre mir den nächsten Schritt
- Was fehlt auf diesem PC?
- Bring es auf mein Steam Deck
- Speichern
- Einfach
- Erweitert
- Professionell
- Neu
- Speichern unter …
- Öffnen …
- Schließen
- Rückgängig
- Wiederholen
- Verlauf (0)
- Gespeicherte Daten
- Hilfe
- Einführung
- Bibliothek
- Freies Spiel portieren
- Eigene Disc
- Werkzeuge
- Portieren
- Geräte
- Spiel daraus erfinden
- Alle
- Eigene Spiele
- Freie Spiele
- Homebrew
- lib-card-morvane
- lib-card-moosgrund
- lib-card-ascheturm
- lib-card-kuestenrallye
- lib-card-eisfront
- lib-card-klingenbund
- lib-card-funkstille
- lib-card-sternenwerft
- lib-card-demo-platformer-3d
- lib-card-demo-squash
- lib-card-demo-truck
- lib-card-demo-platformer-2d
- lib-card-demo-dodge
- lib-card-hb-libbet
- lib-card-hb-ucity
