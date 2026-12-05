# T-0819 3D-Druck-Studio – Bericht

Zweig `claude/T-0819-3ddruck`, Basis main 7206949d1 (0.9.134). Nicht nach main, kein Release.

## Stand je Punkt

| Punkt | Stand | Beleg |
|---|---|---|
| 1 Flackern | erledigt | Statusmeldungen und Kamerabilder ändern nur die betroffenen Steuerelemente, die 3D-Ansicht wird wiederverwendet. Test `Druck3dT0819_Ui.Kein_Flackern` (20 Meldungen, 5 Bilder, Neuaufbau 0, Eingabe bleibt). |
| 2 Vorbereiten | erledigt | Vererbte Bambu-Vorlagen werden aufgelöst, `--load-settings`/`--load-filaments`, Erfolg über result.json und plate_1.gcode, OrcaSlicer als Ersatz, Freigabe im Studio. Echter Slice mit Bambu Studio im Kern und in der Oberfläche (Umlaut- und Leerzeichenpfad). Änderungen nach „Druckfertig“ verwerfen die alte Druckdatei. |
| 3 Verbinden | erledigt (Gerätetest offen) | Zeitlimits für TLS und Anmeldung, Abbruch und Schweigen erkannt, Neuverbinden, Anzeige „Getrennt“, Zertifikat zurücksetzen mit Erklärung, Entfernen räumt auf, neue IP per Suche, Firewall-Hinweis, Cloud-Modus-Warnung, Rückmeldung zum Befehl, `ams_mapping`. |
| 4 Verbindung prüfen | erledigt (Gerätetest offen) | Sechs Schritte: Netz, 8883, Anmeldung, Status, FTPS 990, Kamera. Test mit geschlossenem Port auf 127.0.0.1. |
| 5 Assistent, Einfach/Profi | erledigt | Vier Schritte mit Warnung zu Bambu Handy. Stufe Einfach mit 5 Reglern und „Drucken“, Profi zeigt alles, Stufe bleibt gespeichert. |
| 6 Qualität, Klartext, Ampel | erledigt | Schnell/Standard/Fein/Stabil, HMS-Texte nur zur Laufzeit aus dem installierten Slicer, Ampel mit Ein-Klick-Lösung, „Für den Drucker vorbereiten“ statt „Slicen“, kein „AGPL“ in Texten. |
| 7 Zahlen, Verlauf, Meldung | erledigt | Dauer, Gramm und € (Spulenpreis einstellbar), Druckverlauf in druckverlauf.json, Spulen-Kacheln, Windows-Meldung über das Infobereich-Symbol. Ob die Meldung am Bildschirm erscheint, ist ungeprüft. |
| 8 Modellsuche | erledigt | Smithsonian, NASA, Thingiverse (eigener Schlüssel) im Studio, „Auf die Platte“. |
| 9 Sketchfab/MyMiniFactory | teilweise | Sketchfab über den eigenen persönlichen Schlüssel der Person (vorhandener Trendo-Weg), mit Lizenz, Urheber und „provided by Sketchfab“, glTF wird zu STL umgewandelt. Echtes OAuth fehlt: Trendo hat keine registrierte Sketchfab- oder MyMiniFactory-App. MyMiniFactory läuft deshalb über den eingebauten Browser. |
| 10 Browser-Übernahme, 3MF | erledigt | Printables, MakerWorld, Cults3D, MyMiniFactory und Thangs im eingebauten Browser mit eigenem Profil. Neue Downloads werden angeboten, Lizenz ist Pflicht („unbekannt – nur privat“ wählbar). 3MF mit 3D/Objects/*.model, Maßprüfung je Druckermodell. |
| 11 Prusa MCP | offen | Prusa bietet keinen sauberen Zugang für fremde Programme mit dem Konto der Person. Gelöst über die Browser-Übernahme (Printables). |
| 12 Kalibrierung, Warteschlange, Wartung, Zeitraffer, Platte | teilweise | Wartung nach Druckstunden, Zeitraffer-Bibliothek und Platte je Modell sind fertig. Kalibrierung und Warteschlange fehlen noch. |

## Tests

- Kern: 28 Bambu- und Slicer-Tests grün, davon 13 neue in BambuSliceTests und BambuVerbindenTests (einschließlich echtem Slice).
- Gezielte Kernklassen (`tools/gezielt.sh 7206949d1`): 962 bestanden, 0 Fehler, 4 übersprungen. Die 4 übersprungenen gehören zu bestehenden Umgebungs-Attributen, nicht zu T-0819.
- App: gezielter Lauf mit 50 Klassen grün (211 bestanden, 0 Fehler). Danach DeadButtonTests, Druck3dT0819_Ui (14 Tests), BambuPro_Ui und PrintPreview_Ui: 111 bestanden, 0 Fehler.
- Wächter T-0808/T-0813/T-0814/T-0815/NoFixedUser: 32 bestanden. Die vier neuen Knöpfe mit Plattenwirkung (print-prepare, print-go, print-cert-reset, print-fleet-del-*) stehen als begründete Ausnahmen in der Wächterliste. Sie betreffen nur Trendos eigene Dateien im Ordner 3d-druck.

## Mutationsbelege (jeweils rot, danach zurückgesetzt)

1. Flackern: Der Changed-Handler baut die Seite wieder neu. Kein_Flackern ist rot (3 erwartet, 23 Neuaufbauten).
2. Vorbereiten ohne Vorlagen (`--load-settings` entfernt): Der echte Slice ist rot mit „Bambu Studio hat keine Druckdatei erzeugt.“ Das ist der ursprüngliche Fehler.
3. Verbinden ohne Lost-Ereignis: 2 von 8 BambuVerbindenTests rot, dazu die App-Tests Abbruch_und_neu_verbinden und Getrennt_bleibt_sichtbar rot.

## Review (ecc:csharp-reviewer)

Behoben:

- Ein Zeilenkommentar hatte die STL-Übergabe der eigenen Lage verschluckt.
- Nach Änderungen wurde die alte Druckdatei gedruckt.
- Die Leseschleife endete bei kaputten Paketen ohne Lost-Ereignis.
- Der Zeitablauf bei der Anmeldung in „Verbindung prüfen“ wurde nicht abgefangen.
- Rennen beim Neuverbinden.
- Der Kamera-Timer hatte kein Auffangnetz.
- Ein „;“ im Arbeitsordner wurde nicht abgefangen.
- Fehler im Druckverlauf nach dem Druckstart.
- Icon-Handle in WinNotify.

Offen sind die Punkte mittlerer Schwere, siehe „Ehrlich“.

## Sicherheit 3MF (Nachtrag)

Read3mf zählt über die ganze Bauteil-Rekursion Dreiecke (höchstens 20 Mio.) und Bauteil-Aufrufe (höchstens 100.000), erkennt Kreisverweise über (Datei, Objekt-ID) und durchläuft nur direkte Kinder. Tests: Bauteil-Bombe (wenige KB, 1 Mio. Einsätze), Dreiecks-Budget (30 Mio.), Kreisverweis. Mutation (alle drei Grenzen aus): alle drei Tests rot.

## Neuerungen-Vorschlag

- Kalibrier-Assistent (Fluss, Pressure Advance) über die Kalibrierbefehle des LAN-Modus, mit Vorher/Nachher-Probe.
- Druck-Warteschlange über mehrere Drucker: nächster freier Drucker, Filament passend.
- Filament aus der vorbereiteten Datei lesen (slice_info) statt aus der Studio-Auswahl, mit Zuordnung je Filament für das AMS.
- Kamerabild als Zeitstrahl im Verlauf (ein Bild je Schicht).

## Ehrlich

- Nichts wurde an einem echten Drucker getestet. Alle Netztests laufen gegen einen nachgebauten Drucker auf 127.0.0.1. Prüfliste: docs/testen/3d-druck-geraetetest.md.
- Die Windows-Meldung ist gebaut, aber nicht am Bildschirm gesehen.
- Den eingebauten Browser gibt es im Testmodus nicht. Geprüft sind nur die Übernahme aus dem Download-Ordner und die Lizenzpflicht, nicht das Laden der Seiten.
- Sketchfab/MyMiniFactory ohne OAuth (siehe Punkt 9), Prusa MCP nicht umgesetzt, Kalibrierung und Warteschlange fehlen.
- Offene Review-Punkte:
  - Die Größengrenze der 3MF nutzt noch die Angabe im Zip-Kopf, nicht die tatsächlich entpackten Bytes (Bauteil-Vervielfachung ist begrenzt, siehe oben).
  - Die AMS-Zuordnung folgt dem Material im Studio, nicht der Druckdatei.
  - Der Profil-Zwischenspeicher wird bei einem Slicer-Update erst nach dem Neustart erneuert.
  - Die Einstellungen werden bei jeder Änderung gespeichert.
- Die Etappen stecken in denselben Dateien. Deshalb gibt es vier Commits statt je Etappe einen: Kern, 3MF-Sicherheit, Oberfläche (Etappen 1–3) und Doku. Jeder Commit für sich baut.
