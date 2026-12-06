# STUDIO-BLUETOOTH-01 – Bluetooth: Funktionskatalog

Funktionen nach den Vorbildern (Windows-Einstellungen, Windows-Fehlerbehebung, Bluetooth Command Line Tools – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/bluetooth-windows-einstellungen.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821b_Geraete = Kern, T0821bGeraete_Ui = Oberfläche mit Test-Ersatz für Windows).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| BT-01 | Gekoppelte Geräte lesen mit Art, Verbindung, Akku | Windows | Ausgabe lesen, Art aus Geräteklasse | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| BT-02 | Sichtbare Geräte in der Nähe suchen | Windows | „In der Nähe suchen“ fügt Gerät hinzu | umgesetzt | T0821bGeraete_Ui |
| BT-03 | Koppeln nach Vorschau und Ja (WinRT) | Windows | Vorschau ändert nichts, Nein ruft nichts auf, Ja koppelt | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| BT-04 | Entkoppeln nach Vorschau und Ja | Windows | Plan nennt Windows-Weg und Rückweg | umgesetzt | T0821b_Geraete |
| BT-05 | Zahl/PIN-Kopplung und Zugriff verweigert ehrlich melden, Windows-Weg anbieten | Windows | Meldung nennt PIN bzw. Verwalterrechte | umgesetzt | T0821b_Geraete |
| BT-06 | Fehlersuche in fester Reihenfolge mit Fazit | Windows-Fehlerbehebung | Funk aus ist erste Ursache | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| BT-07 | Eigener Name, Art und Notiz bleiben beim Neulesen | – | Übernehmen behält Eingaben | umgesetzt | T0821b_Geraete |
| BT-08 | Geräteliste als CSV (Formeln entschärft) und JSON | Command Line Tools | CSV wieder einlesbar | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| BT-09 | Import aus Windows (Get-PnpDevice) ohne Dienste und Funk-Baustein | – | nur Geräte mit Adresse | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| BT-10 | KI ordnet Gerät ein (Vorschau, Ja, Rückgängig); erfundene Art abgelehnt | – | KiCheck | umgesetzt | T0821bGeraete_Ui |
| BT-11 | Kinderprofile ändern nichts | – | Ablehnung mit rbac.denied | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| BT-12 | Bluetooth ein-/ausschalten, Treiber | Windows | nur Windows-Weg | fehlt (bewusst, Windows-Weg) | – |
