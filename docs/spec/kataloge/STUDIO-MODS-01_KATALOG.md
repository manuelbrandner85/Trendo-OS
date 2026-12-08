# STUDIO-MODS-01 – Mods für eigene Spiele: Funktionskatalog

Funktionen nach den Vorbildern (Mod Organizer 2, Vortex, mod.io, Steam Workshop – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/mods-modorganizer.md`), Stand 08.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824aModsTests = Kern, T0824aSpiele_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| MO-01 | Eigenes Spiel wählen und sehen, was sich ändern lässt | Steam Workshop | Offene und gespeicherte Spiele, Engine-Spiele ehrlich abgelehnt | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-02 | Mod mit Name, Version, Beschreibung, Autor und Lizenz | mod.io | Falsche Angaben abgelehnt | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-03 | Werte und Figuren direkt im Mod ändern | – | Wert gilt im Testspiel, Original bleibt | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-04 | Arbeitskopie im Ursprungsprogramm umbauen und Unterschiede übernehmen | – | Bild, Level, Regel und Figur im Mod, veraltete Kopie abgelehnt | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-05 | Bild durch PNG ersetzen, Quelle und Lizenz Pflicht | – | Falsche Größe und kaputte Dateien ändern nichts | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-06 | Vergleich mit dem Original in Worten und Bildern | Vortex | Felder vorher und nachher | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-07 | Ladereihenfolge, ein- und ausschalten | Mod Organizer 2 | Der spätere Mod gewinnt, aus heißt Original | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-08 | Überschneidungen je Inhalt, Gewinner wählbar | Vortex | Wahl dreht das Ergebnis um | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-09 | Abhängigkeiten mit Version, Reihenfolge ordnen, Kreise melden | mod.io, Vortex | Fehlt, aus, zu alt, falsche Reihenfolge, Kreis | umgesetzt | T0824aModsTests |
| MO-10 | Paket mit Inhaltsverzeichnis, Prüfsummen und Lizenzliste | Steam Workshop | Hin und zurück gleich, gleiche Daten ergeben dieselbe Datei | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-11 | Fremde Pakete streng prüfen, nur Daten, ausgeschaltet einlesen | – | Pfade, Programme, ZIP-Bombe, falsche Summen, Riesenbilder, tiefe Daten, Zufallsfehler | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-12 | Mit Mods spielen | Mod Organizer 2 | Geänderter Wert im laufenden Spiel | umgesetzt | T0824aSpiele_Ui |
| MO-13 | Spiel mit eingebauten Mods als HTML oder ZIP | – | Mod im fertigen Spiel, Original bytegleich | umgesetzt | T0824aModsTests, T0824aSpiele_Ui |
| MO-14 | KI ändert einen Wert im Mod (Vorschau, Ja, Rückgängig) | – | Alles andere geschützt | umgesetzt | T0824aSpiele_Ui |
