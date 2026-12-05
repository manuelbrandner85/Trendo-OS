# T-0819 3D-Druck-Studio – Umsetzungsplan

Freigabe: alle 12 Punkte am 05.12.2026. Zweig `claude/T-0819-3ddruck` von `7206949d1` (0.9.134). Nicht nach main, kein Release.

**Ziel:** Das 3D-Druck-Studio flackert nicht mehr, bereitet Dateien wirklich mit Bambu Studio vor, verbindet sich robust und ist in der Stufe „Einfach“ in fünf Reglern bedienbar.

**Architektur:** Die Seite bleibt eine aus Code gebaute Avalonia-Seite (`PrintPageView`). Statusmeldungen, Kamerabilder und Meldungstexte ändern ab jetzt nur noch gemerkte Steuerelemente (kein `Show`). Die 3D-Ansicht wird je Netz zwischengespeichert. Fachlogik liegt im Kern (`Trendo.Core.Print3D`): Profilauflösung, Slice-Auswertung, HMS-Texte, Verlauf, Kosten. Netz bleibt in der App (QA-019).

## Globale Vorgaben
- Nur Entwicklermodus-LAN (MQTT 8883, FTPS 990, Kamera 6000/322) oder Bambu Connect. Nie Bambu-Cloud, nie das Netzwerk-Plugin.
- Slicer nur als getrenntes Programm (AGPL). HMS-Texte nur zur Laufzeit aus dem Bambu-Studio-Ordner lesen, nichts ins Repo kopieren.
- Zugangscode bleibt im Geheimnisspeicher (DPAPI).
- Keine Firewall-, Registry- oder Admin-Änderungen. Tests nur auf 127.0.0.1.
- Oberflächentexte in Alltagsdeutsch: „Für den Drucker vorbereiten“ statt „Slicen“, kein „AGPL“.

## Etappe 1 – Fehler (Commit 1)
1. **Flackern:** `PrintLive()` aktualisiert Zustand, Fortschritt, Werte, Druckerliste, AMS/HMS-Bereich und Meldung direkt. `CameraSnapshot` setzt nur `Image.Source`. Die CadView wird je Netz gemerkt. Der Schicht-Regler baut nur die Schichtansicht neu. Test `Print3DFlicker_Ui`: 20× `Feed` und 5 Kamerabilder → `PrintPageBuilds` bleibt gleich, Text in `print-nozzle` bleibt, dieselbe CadView-Instanz.
2. **Vorbereiten:** `BambuProfiles` (Kern) löst `inherits`/`include` auf und wählt Maschine, Prozess und Filament nach Druckermodell und Qualität. `SliceArgs` schreibt aufgelöste JSON-Dateien und übergibt sie mit `--load-settings`/`--load-filaments`. Erfolg wird über `result.json` und `Metadata/plate_1.gcode` geprüft. Freigabekarten (`GitHubCheckCard`, `GitHubStartCard`) erscheinen im 3D-Druck. Die Torseite wird über `_ghHome` gesteuert. OrcaSlicer wird erkannt. Test `BambuSliceEcht` startet das echte Bambu Studio und scheitert laut, wenn es fehlt.
3. **Verbinden:** Zeitlimits (Connect 8 s, TLS 8 s, FTPS 30 s), `TcpClient` wird bei Fehlern freigegeben, `OperationCanceledException` wird abgefangen. `BambuClient.Disconnected` setzt nach Lesefehler oder Ping-Ausfall `Connected=false`, danach wird automatisch neu verbunden (3 Versuche mit Pause). „Zertifikat zurücksetzen“ mit Erklärung; `RemovePrinter` löscht die Pin-Datei. Die Suche aktualisiert die IP per Seriennummer. Bei leerer Suche erscheint ein Firewall-Hinweis. Das `DevCap`/Nur-LAN-Flag wird aus der Suche gemerkt, vor Befehlen wird gewarnt. Status vor und nach einem Befehl wird verglichen („wirkte“ / „keine Reaktion“). `ams_mapping` wird mitgesendet.
4. **Diagnose:** Knopf „Verbindung prüfen“ mit den Schritten Netz → 8883 → Anmeldung → Status → FTPS 990 → Kamera, je Schritt ✓/✕ und Klartext. Dazu `docs/testen/3d-druck-geraetetest.md`.

## Etappe 2 – Einfach (Commit 2)
5. Assistent mit 4 Schritten und Stufe Einfach/Profi (`PrintPro`). Einfach zeigt Qualität, Material, Stützen, Größe und Kopien sowie „Drucken“.
6. Qualität Schnell/Standard/Fein/Stabil, HMS-Klartext aus `resources/hms/hms_de_*.json`, Ampel „druckbar?“ mit Ein-Klick-Lösung, Fachwörter ersetzt.
7. Vorher-Zahlen aus `slice_info.config` (Dauer, Gramm, €; Spulenpreis einstellbar), `druckverlauf.json`, Spulen-Kacheln, Windows-Meldung über die vorhandene Benachrichtigung.

## Etappe 3 – Modelle und Profi (Commit 3, soweit sauber machbar)
8–11. Modellsuche im Studio über vorhandene `FreeModels`. 3MF mit `3D/Objects/*.model` und Transformationen. Maßprüfung je Druckermodell. Browser-Übernahme im eingebauten Browser mit Pflichtauswahl der Lizenz. Sketchfab/MyMiniFactory und Prusa MCP: ehrlicher Stand im Bericht.
12. Druckplatte je Modell, Wartungszähler nach Druckstunden aus dem Verlauf. Kalibrierung, Warteschlange und Zeitraffer-Bibliothek: soweit sauber machbar.

## Review-Fokus
- Statusmeldung während eines offenen Auswahl-Popups: Die Auswahl darf nicht zuklappen und kein Befehl darf ausgelöst werden.
- Bambu Studio fehlt oder Profilname unbekannt: verständliche Meldung, kein Hängen bei „bereitet vor …“.
- Drucker wechselt die IP: Die Suche aktualisiert sie, das Zertifikat bleibt.
- Verbindung bricht mitten im Druck ab: Anzeige „getrennt“, Neuverbindung, kein doppelter Client.
- Pfade mit Umlauten und Leerzeichen beim Vorbereiten.
