# STUDIO-MCU-01 – Mikrocontroller: Funktionskatalog

Funktionen nach den Vorbildern (Arduino IDE, PlatformIO, Wokwi – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/mikrocontroller-arduino-ide.md`), Stand 07.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0823b_Mcu = Kern, T0823bTechnik_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| MC-01 | Uno, Nano, ESP32 und Pico mit Stiftfolge und Grenzwerten | Wokwi | Stichproben gegen Herstellerunterlagen | umgesetzt | T0823b_Mcu |
| MC-02 | Bauteil hinzufügen, freien Pin vorschlagen, Klick aufs Board | Wokwi | Pin im Dokument | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-03 | Konflikte: doppelt, nur Eingang, Boot-Pin, WLAN und ADC2, Spannung | – | Jeder Fall mit Befund | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-04 | Strom je Pin und Summe gegen Grenzwert | – | Von Hand gerechnete Werte | umgesetzt | T0823b_Mcu |
| MC-05 | Sketch aus dem Pinplan, Beispiele, Editor | Arduino IDE | Mit arduino-cli übersetzt | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-06 | Bibliotheksliste, Laden nach Ja | Arduino IDE | Name geprüft, kein Schalter möglich | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-07 | Übersetzen mit Fehlerzeilen und Speicherbedarf | Arduino IDE | Ersatz und Echtlauf Uno, Nano | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-08 | Boards suchen, Hochladen nach Vorschau und Ja | Arduino IDE | Nein ruft nichts auf (Ersatz) | umgesetzt | T0823bTechnik_Ui |
| MC-09 | Serieller Monitor nach Ja, Ausgabe nur im Arbeitsspeicher | Arduino IDE | Nicht im Dokument oder Protokoll (Ersatz) | umgesetzt | T0823bTechnik_Ui |
| MC-10 | Arduino-Ordner und ZIP schreiben, .ino einlesen | PlatformIO | Hin und zurück gleich | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-11 | Zugangsdaten nie in Dokument, Export, KI-Sicht oder Protokoll | – | Alle Dateien durchsucht | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-12 | Pinplan als PDF und CSV | – | Dateien geprüft | umgesetzt | T0823b_Mcu, T0823bTechnik_Ui |
| MC-13 | KI legt Bauteile an (Vorschau, Ja, Rückgängig) | – | Vorhandenes und eigener Code geschützt | umgesetzt | T0823bTechnik_Ui |
