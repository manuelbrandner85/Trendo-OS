# T-0819 3D-Druck-Studio – Bericht

Zweig `claude/T-0819-3ddruck`, Basis main 7206949d1 (0.9.134). Nicht nach main, kein Release.

## Stand je Punkt

| Punkt | Stand | Beleg |
|---|---|---|
| 1 Flackern | erledigt | Statusmeldungen und Kamerabilder ändern nur die betroffenen Steuerelemente, die 3D-Ansicht wird wiederverwendet. Test `Druck3dT0819_Ui.Kein_Flackern` (20 Meldungen, 5 Bilder, Neuaufbau 0, Eingabe bleibt). |
| 2 Vorbereiten | erledigt | Vererbte Bambu-Vorlagen werden aufgelöst, `--load-settings`/`--load-filaments`, Erfolg über result.json und plate_1.gcode, OrcaSlicer als Ersatz, Freigabe im Studio. Echter Slice mit Bambu Studio im Kern und in der Oberfläche (Umlaut- und Leerzeichenpfad). Änderungen nach „Druckfertig“ verwerfen die alte Druckdatei. |
| 3 Verbinden | erledigt (Gerätetest offen) | Zeitlimits für TLS und Anmeldung, Abbruch und Schweigen erkannt, Neuverbinden nach 2/5/15 s und danach alle 30 s im Hintergrund („versuche weiter“), Anzeige „Getrennt“, Zertifikat zurücksetzen mit Ja/Nein-Rückfrage, Entfernen räumt auf, neue IP nur mit Rückfrage oder bei gleichem Zertifikat (siehe Sicherheit), Firewall-Hinweis, Cloud-Modus-Warnung, Rückmeldung zum Befehl erst nach neuer Statusmeldung, `ams_mapping` nach dem Material der Druckdatei. |
| 4 Verbindung prüfen | erledigt (Gerätetest offen) | Sechs Schritte: Netz, 8883, Anmeldung, Status, FTPS 990, Kamera. Test mit geschlossenem Port auf 127.0.0.1. |
| 5 Assistent, Einfach/Profi | erledigt | Vier Schritte mit Warnung zu Bambu Handy. Stufe Einfach mit 5 Reglern und „Drucken“, Profi zeigt alles, Stufe bleibt gespeichert. |
| 6 Qualität, Klartext, Ampel | erledigt | Schnell/Standard/Fein/Stabil, HMS-Texte nur zur Laufzeit aus dem installierten Slicer, Ampel mit Ein-Klick-Lösung, „Für den Drucker vorbereiten“ statt „Slicen“, kein „AGPL“ in Texten. |
| 7 Zahlen, Verlauf, Meldung | erledigt | Dauer, Gramm und € (Spulenpreis einstellbar), Druckverlauf in druckverlauf.json, Spulen-Kacheln, Windows-Meldung über das Infobereich-Symbol. Ob die Meldung am Bildschirm erscheint, ist ungeprüft. |
| 8 Modellsuche | erledigt | Smithsonian, NASA, Thingiverse (eigener Schlüssel) im Studio, „Auf die Platte“. |
| 9 Sketchfab/MyMiniFactory | teilweise | Sketchfab über den eigenen persönlichen Schlüssel der Person (vorhandener Trendo-Weg), mit Lizenz, Urheber und „provided by Sketchfab“, glTF wird zu STL umgewandelt. Echtes OAuth fehlt: Trendo hat keine registrierte Sketchfab- oder MyMiniFactory-App. MyMiniFactory läuft deshalb über den eingebauten Browser. |
| 10 Browser-Übernahme, 3MF | erledigt | Printables, MakerWorld, Cults3D, MyMiniFactory und Thangs im eingebauten Browser mit eigenem Profil. Neue Downloads werden angeboten, Lizenz ist Pflicht („unbekannt – nur privat“ wählbar). 3MF mit 3D/Objects/*.model, Maßprüfung je Druckermodell. |
| 11 Prusa MCP | offen | Prusa bietet keinen sauberen Zugang für fremde Programme mit dem Konto der Person. Gelöst über die Browser-Übernahme (Printables). |
| 12 Kalibrierung, Warteschlange, Wartung, Zeitraffer, Platte | erledigt (Gerätetest offen) | Wartung nach Druckstunden (nur fertige Drucke zählen), Zeitraffer-Bibliothek, Platte je Modell. **Warteschlange** je Drucker in `3d-druck/warteschlange.json` mit eigener Kopie je Auftrag: einreihen, ▲/▼, entfernen; der nächste Auftrag startet nur nach „Platte ist frei – nächsten Druck starten“, nach „fertig“ nie automatisch. **Kalibrierung**: am Drucker nur der offen dokumentierte LAN-Befehl `print.calibration` (Bitmaske 1 Lidar, 2 Bett, 4 Vibration, 8 Motorgeräusch; OpenBambuAPI mqtt.md), je Modell gefiltert, immer erst nach Rückfrage; dazu Prüfungen vor dem Druck in der Bestätigung (`bed_levelling`, `flow_cali`, `vibration_cali`). Eigene Testdrucke (Maßwürfel, Spalt-Test, Temperaturturm) über den normalen Vorbereiten-Weg; der Temperaturturm bekommt nach dem echten Bambu-Studio-Lauf `M104` je Stufe (MD5 neu). Ergebnisse als Notiz in `3d-druck/kalibrierung.json`. |

## Sicherheit (Befunde der Gegenprüfung)

- **IP-Wechsel aus der Netzsuche (MITTEL):** nie still. Eine neue Adresse muss IPv4, `PhoneAccess.AllowedAddress`, privat (RFC 1918, Loopback nur von Loopback), im selben /24 wie bisher und im Netz des PCs sein (`BambuIpChange.Reject`). Automatisch nur, wenn dort per TLS-Probe das gemerkte Zertifikat antwortet; ohne gemerkten Fingerabdruck immer Rückfrage „… hat jetzt die Adresse … – übernehmen?“. Meldet sich nach einem automatischen Wechsel ein anderes Zertifikat, nimmt Trendo die alte Adresse zurück und bietet **keinen** Zertifikat-Reset an. Kamera über FFmpeg (prüft kein Zertifikat) nur mit gemerktem Fingerabdruck, nicht nach Anmelde-/Zertifikatsfehler und nicht an eine automatisch gewechselte Adresse.
- **Nachtrag IP-Wechsel per Rückfrage (MITTEL, zweite Gegenprüfung):** Vorher galt eine per Rückfrage übernommene Adresse sofort als vertrauenswürdig (FFmpeg-Kamera mit Zugangscode, Zertifikat-Reset). Jetzt:
  - „Ja, Adresse übernehmen“ macht zuerst eine TLS-Probe mit dem gemerkten Fingerabdruck (keine Zugangsdaten). Ohne gemerkten Fingerabdruck wird nie übernommen, bei fremdem Zertifikat auch nicht (Protokoll `3ddruck.ip.fremd`), bei Nichterreichbarkeit bleibt das Angebot stehen.
  - `BambuPrinter.CertVerifiedAtIp` merkt die Adresse, an der sich das gemerkte Zertifikat zuletzt gemeldet hat – gesetzt nur nach erfolgreicher TLS-Probe oder echter TLS-Verbindung mit gemerktem Fingerabdruck; „Speichern“ mit einer neuen Adresse löscht ihn. FFmpeg nur, wenn `CertVerifiedAtIp == Ip` (dazu weiterhin: nicht automatisch gewechselt, Fingerabdruck vorhanden, kein Zertifikatsfehler). Bestehende Drucker haben den Merker noch nicht – bei ihnen geht FFmpeg erst nach dem nächsten „Verbinden“.
  - `IpFromDiscovery` und `PreviousIp` bleiben nach der Übernahme gemerkt. Solange gibt es keine Karte „Zertifikat zurücksetzen“ und `ResetPrinterCertificate` lehnt ab. Meldet sich dort beim Verbinden ein anderes Zertifikat, nimmt Trendo wie beim automatischen Wechsel die vorherige Adresse zurück; fehlt der gemerkte Fingerabdruck, verbindet Trendo eine Such-Adresse gar nicht (kein „erstes Zertifikat merken“).
  - Bewusste Entscheidung: Speichert die Person die Adresse unter „Profi“ von Hand, gilt sie als von der Person abgelesen – dann ist Zurücksetzen (Firmware-Update) wieder möglich, FFmpeg aber erst nach einer Verbindung mit dem gemerkten Zertifikat.
- **Pfad über die Seriennummer (MITTEL):** `^[A-Z0-9]{8,20}$` in SavePrinter, Netzsuche, Druckerliste, drucker.json, Warteschlange und Entfernen; `CertFile` über `BambuSerial.FileIn` (voller Pfad muss direkt im Ordner 3d-druck liegen, sonst deutsche Meldung). Format der echten Modelle: bekannt sind 15 Zeichen aus Ziffern und Großbuchstaben (z. B. `01S00C…`, `03W00A…`); eine offizielle Formatbeschreibung gibt es nicht, deshalb der Bereich 8–20.

## Tests

- Nachbesserung (05.12.2026): neue Kernklassen `BambuT0819RestTests` (14) und `BambuKalibrierungEchtTests` (1, echter Bambu-Studio-Lauf des Temperaturturms), neue App-Klasse `Druck3dT0819Rest_Ui` (11). `tools/gezielt.sh 7206949d1`: Kern 2201 bestanden, 0 Fehler, 18 übersprungen (alle bestehende Umgebungs-Tests, keiner aus T-0819); App 150 Klassen, 589 bestanden, 0 Fehler, 29 übersprungen (keiner aus T-0819), 0 Pflicht-Klassen fehlen. Ergebnis „grün, aber eingeschränkt“ nur, weil `tools/Trendo.Render/Program.cs` (neue Bildvorlage `TRENDO_DRUCK_PROFI` für die Sichtprüfung) keiner Testklasse zugeordnet ist; das Werkzeug wurde ausgeführt.
- Sichtprüfung mit echtem Skia-Bild (Warteschlange, Kalibrierung, Rückfrage neue Adresse): Die ersten Zeilen der Warteschlange waren in der schmalen linken Spalte abgeschnitten (Knöpfe drängten Name und Zustand hinaus, „Platte ist frei …“ abgeschnitten). Umgebaut auf Name/Zustand oben, Knöpfe „Hoch“, „Runter“, „Entfernen“ darunter, Hauptknopf mit Umbruch. Kontrast der goldenen Knöpfe gemessen: #1B1B1B auf #B38B22 etwa 6:1; Hinweistext #A3B1C6 auf #0A0F18 8,8:1.
- Kern: 28 Bambu- und Slicer-Tests grün, davon 13 neue in BambuSliceTests und BambuVerbindenTests (einschließlich echtem Slice).
- Gezielte Kernklassen (`tools/gezielt.sh 7206949d1`): 962 bestanden, 0 Fehler, 4 übersprungen. Die 4 übersprungenen gehören zu bestehenden Umgebungs-Attributen, nicht zu T-0819.
- App: gezielter Lauf mit 50 Klassen grün (211 bestanden, 0 Fehler). Danach DeadButtonTests, Druck3dT0819_Ui (14 Tests), BambuPro_Ui und PrintPreview_Ui: 111 bestanden, 0 Fehler.
- Wächter T-0808/T-0813/T-0814/T-0815/NoFixedUser: 32 bestanden. Die vier neuen Knöpfe mit Plattenwirkung (print-prepare, print-go, print-cert-reset, print-fleet-del-*) stehen als begründete Ausnahmen in der Wächterliste. Sie betreffen nur Trendos eigene Dateien im Ordner 3d-druck.

## Mutationsbelege (jeweils rot, danach zurückgesetzt)

Nachbesserung (Skript, je Mutation bauen → Zieltest → zurück): 27 von 27 rot.
- Kern (je einzeln gebaut, 17): Seriennummer-Muster offen, FileIn ohne Ordnerprüfung, Netzsuche ohne Seriennummer-Prüfung, IP-Wechsel ohne /24, Warteschlange ohne „Platte frei“, Warteschlange lädt fremde Pfade, AMS ohne Farbvergleich, 3MF ohne Byte-Grenze, ZIP ohne Dateigrenze, ZIP ohne Ordnerprüfung, Profil-Cache erneuert nie, MQTT ohne Längengrenze, Rückmeldung zählt alten Zustand, Leseschleife ohne breiten Fang, Verlauf lässt offene offen, Stunden zählen alles, Turm setzt die erste Schicht.
- App (zwei Gruppen mit je fünf Mutationen auf getrennte Tests, 10): Auto-IP ohne Fingerabdruck, „abgebrochen“ ohne Bestätigung, kein Weiterversuchen, Schließen ohne Browser-Ende, Spulenpreis je Taste gespeichert; FFmpeg ohne Fingerabdruck, Kind darf den Slicer starten, Seite springt bei Hintergrund-Ergebnis nach vorn, Fokus ohne Layout, Warteschlange ohne Ausweich-Fokus. Einschränkung: die letzte teilt sich in ihrer Gruppe den Warteschlangen-Test mit „Fokus ohne Layout“, ist also nicht allein belegt.
- Fund beim Testen: Die Fokus-Wiederherstellung nach dem Neuaufbau (H1) griff vorher gar nicht – Avalonia nimmt den Fokus erst, wenn der neue Inhalt im Fenster hängt. Behoben mit einem Layout-Durchlauf vor dem Fokussieren.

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
- Sketchfab/MyMiniFactory ohne OAuth (siehe Punkt 9), Prusa MCP nicht umgesetzt.
- Kalibrierung: Fluss- und Pressure-Advance-Kalibrierung als eigener Ablauf gibt es nicht, weil dafür kein LAN-Befehl offen dokumentiert ist (nichts erfunden). Ob jedes Modell auf `print.calibration` reagiert, ist ungeprüft; die Doku nennt für manche Drucker zusätzlich eine G-Code-Datei. Reagiert der Drucker nicht, steht das in der Notiz.
- Review-Reste erledigt: 3MF-Grenze an den entpackten Bytes (`BudgetStream`), AMS nach `slice_info.config`, Profil-Cache mit Ordner-Kennung (Anzahl, Größe, jüngste Änderung), Einstellungen entprellt (Spulenpreis; Umschalter speichern sofort, offene Eingaben beim Seitenwechsel und Schließen), Browser beim Schließen gestoppt und aus dem Baum genommen. Avalonias `NativeWebView` ist nicht `IDisposable`; das native WebView2 gibt Avalonia beim Lösen aus dem Baum frei – im Testmodus gibt es kein natives Fenster, geprüft ist nur, dass Beobachter und Verweis weg sind.
- Slicer-Prozessbaum beim Schließen: `ClosePrint3D` bricht das Vorbereiten ab; den Prozessbaum beendet der vorhandene Abbruchweg (`Kill(entireProcessTree)`). Ein eigener Test mit laufendem Bambu Studio beim Schließen fehlt.
- Die Windows-Meldung ohne Doppel ist über `WinNotify.IsRepeat` getestet; ob das Symbol beim Beenden wirklich verschwindet, ist nicht am Bildschirm gesehen.
- Die Etappen stecken in denselben Dateien. Deshalb gibt es vier Commits statt je Etappe einen: Kern, 3MF-Sicherheit, Oberfläche (Etappen 1–3) und Doku. Jeder Commit für sich baut.
