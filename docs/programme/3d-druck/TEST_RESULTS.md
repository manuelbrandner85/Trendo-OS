# Trendo 3D-Druck – Testergebnisse

Studio: 3D-Modelle erstellen (CORE-05) · Bereich: 3D & Spiele · Seite: `3d-druck` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 49 · Fehlgeschlagen 0 · Übersprungen 3 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| CORE-05 B1: Drucker im Netz finden – Bambu-Meldung ergibt IP, Seriennummer, Modell (P1S), Name, LAN-Modus; fremde Geräte und kaputte Meldungen fallen weg; gleiches Netz wie der PC | ✓ bestanden |
| CORE-05 B1–B5: Drucker finden und übernehmen, Einrichtung mit WLAN-Schritten, verbinden, Licht/Tempo/Düse steuern, AMS und Meldungen sehen, Fertig-Meldung, mehrere Drucker, vorbereiten und mit Zeitraffer drucken | ✓ bestanden |
| CORE-05 B2/WLAN: Einrichtung in vier Schritten – ins WLAN (2,4 GHz), Nur LAN, Entwicklermodus (sonst nur Zusehen), Zugangscode; Bedienweg passend zum Modell | ✓ bestanden |
| CORE-05 B4: Fertig-Meldung – Wechsel von „Druckt“ zu „Fertig“ meldet einmal Erfolg, zu „Fehlgeschlagen“ einen Fehler; Leerlauf meldet nichts | ✓ bestanden |
| CORE-05 B4: Statuswerte – WLAN-Signal in Klartext, Tempo-Stufe, Kammerlicht, Lüfter, AMS-Fächer mit Typ, Farbe, Rest und aktivem Fach, Fehlermeldungen mit Bereich und Link | ✓ bestanden |
| CORE-05 B4: Steuerbefehle wie Bambu Studio – Licht, Tempo 1–4, Düse bis 300 °C, Bett bis 110 °C, Lüfter in Prozent; außerhalb der Grenzen abgelehnt; Zeitraffer beim Druckstart | ✓ bestanden |
| CORE-05 B5/B3: Mehrere Drucker in einer Liste (gleiche Seriennummer ersetzt, ohne Zugangscode in der Datei); Bambu-Studio-Befehlszeile zum Slicen mit Profilen | ✓ bestanden |
| CORE-05 Q1: Smithsonian (nur CC0 mit 3D-Datei, GLB bevorzugt), NASA über GitHub (Suche im Namen, LFS-Dateien über den Medien-Server), Sketchfab (Suche frei, Laden nur mit eigenem Schlüssel im Kopf der Anfrage) | ✓ bestanden |
| CORE-05 Q1: Thingiverse über die offizielle Schnittstelle – ohne Schlüssel klare Meldung, Suche mit Schlüssel, Laden holt Lizenz und die STL, Lizenzdatei mit Namensnennung | ✓ bestanden |
| CORE-05 Q1–Q4: Quellen-Leiste, Schlüssel geschützt speichern, NASA suchen und laden, in den 3D-Druck und ins 3D-Studio übernehmen, andere Seiten über den Download-Ordner, Filter „nur kommerziell“ | ✓ bestanden |
| CORE-05 Q2: Download-Übernahme – nur neue, fertig geladene Modelldateien; ZIP wird entpackt (ohne Pfad-Ausbruch), Lizenz und Seite kommen in die Bibliothek | ✓ bestanden |
| CORE-05 Q3: Lizenzen – CC0, CC BY, CC BY-SA und NASA sind kommerziell nutzbar, NC nicht; Namensnennung bei allem außer CC0/gemeinfrei | ✓ bestanden |
| CORE-05: Anfasser – Verschieben, Drehen, Skalieren entlang einer Achse (Raster), Tasten G/R/S wechseln die Art, ein Schritt im Rückgängig | ✓ bestanden |
| CORE-05: Arbeitsschritte Modellieren → UV → Material → Licht → Kamera → Render – Stand aus der Szene, ausgeblendete Teile zählen nicht | ✓ bestanden |
| CORE-05: Arbeitsschritte – Licht und Kamera wählen, Render (nachgebildet) landet im Verlauf, zwei Renders zeigen Vorher/Nachher mit Regler; alle Schritte erledigt | ✓ bestanden |
| CORE-05: Claude baut ein 3D-Modell – sieht Szene, Formen und Materialien, Plan zeigt das Modell mit Gesamtmaß, erst „Ausführen“ baut Teile, Licht und Kamera; ungültiges Material fällt weg; Rückgängig stellt zurück | ✓ bestanden |
| CORE-05: Echtes Blender – Modell anlegen, Vorschau rendern, in glTF/OBJ/STL/FBX umwandeln, Inhalt prüfen | übersprungen |
| CORE-05: Eigenschaften: Quader 40×30×10 mm – Volumen 12 cm³, Oberfläche 38 cm², Masse je Werkstoff, Schwerpunkt in der Mitte | ✓ bestanden |
| CORE-05: Füllung: 100 % deckt die Fläche (Länge ≈ Fläche / Linienbreite), läuft nicht in die Lücke zwischen zwei Körpern, Winkel wechselt | ✓ bestanden |
| CORE-05: Normbohrungen: M3 Durchgang 3,4 mm, M6 Kernloch 5 mm, M8 Senkschraube 9/16,4 mm; eigenes Maß zuerst | ✓ bestanden |
| CORE-05: PBR-Materialien (Metall binär, Rauheit 0–1, Glas mit Durchlässigkeit) und Gruppen; Blender-Szene trägt Material, Licht, Kamera – ausgeblendete Teile fehlen; JSON übersteht Speichern | ✓ bestanden |
| CORE-05: Querschnitt: Quader mit Bohrung – Fläche ohne das Loch; über dem Körper 0 | ✓ bestanden |
| CORE-05: Render-Verlauf – neue Bilder bekommen eindeutige Namen, neuestes zuerst; Blender-Skript (Bauen + Cycles-Render) ist gültiges Python | ✓ bestanden |
| CORE-05: Schätzung aus Bahnen: massiver Würfel wiegt etwa Volumen × Dichte, 15 % Füllung deutlich weniger, PETG schwerer und teurer als PLA | ✓ bestanden |
| CORE-05: Skalieren, Anordnen in Reihen (mittig, mit Abstand), Kopien auf der Platte; zu viele Teile oder zu groß gibt eine klare Meldung | ✓ bestanden |
| CORE-05: Stützen: Tisch-Form (Platte auf dünnem Fuß) braucht Stützen unter der Platte, Würfel nicht | ✓ bestanden |
| CORE-05: Szenenbaum – Teile in Gruppen ordnen, Gruppe auswählen bewegt alle ihre Teile, Ausblenden nimmt Teile aus Ansicht und Render, Material für die ganze Gruppe | ✓ bestanden |
| CORE-05: Umrisse: Würfelschnitt ergibt einen geschlossenen Umriss (Umfang 80 mm, Fläche 400 mm²); zwei Körper zwei Umrisse | ✓ bestanden |
| CORE-05: Unbekannte Formate und Formen werden abgewiesen | ✓ bestanden |
| N24: Drucker eintragen (Zugangscode geschützt), mit nachgebautem Drucker verbinden, Status sehen; Druck nur nach Bestätigung | ✓ bestanden |
| T-0776 echt: CAD-DXF (CORE-05) – fremde DXF in Trendo bearbeitet und als DXF geschrieben; FreeCAD 1.1 liest Ebenen, Linien, Kreise, Bogen und Polylinie mit den Trendo-Maßen | übersprungen |
| T-0776 echt: CAD-STEP (CORE-05) – FreeCAD 1.1 liest Trendos STEP als gültigen geschlossenen Körper: Volumen 6000 mm³ bzw. Winkel, Umriss und Name stimmen | übersprungen |
| T-0819 B: Kalibrierung – erst Rückfrage, dann dokumentierter Befehl „calibration“ mit Bitmaske; Testdruck auf die Platte; Maßwürfel-Ergebnis als Notiz | ✓ bestanden |
| T-0819 H1: Stützen umschalten baut neu auf, der Tastaturfokus bleibt auf dem Schalter; Größen-Regler und Spulenpreis entprellt | ✓ bestanden |
| T-0819 L1: Schließen beendet Verbindung, Download-Beobachter und speichert offene Einstellungen | ✓ bestanden |
| T-0819 L2: Zertifikat zurücksetzen erst nach Ja/Nein-Rückfrage | ✓ bestanden |
| T-0819 M1/M5: Ergebnis im Hintergrund holt die 3D-Druck-Seite nicht nach vorn; großes Modell lädt im Hintergrund, die Seite bleibt bedienbar | ✓ bestanden |
| T-0819 M3: Abbrechen ohne Bestätigung des Druckers trägt nicht „abgebrochen“ ein | ✓ bestanden |
| T-0819 M4: Nach den schnellen Versuchen versucht Trendo im Hintergrund weiter und verbindet wieder, sobald der Drucker zurück ist | ✓ bestanden |
| T-0819 P10: Download aus dem eingebauten Browser – Übernahme nur mit Lizenz, landet mit Lizenz in der Bibliothek und auf der Platte; Thingiverse ohne Schlüssel sagt, was fehlt | ✓ bestanden |
| T-0819 P1: 20 Statusmeldungen und 5 Kamerabilder bauen die Seite nicht neu – Eingabe bleibt, 3D-Ansicht bleibt dieselbe, Werte laufen mit | ✓ bestanden |
| T-0819 P2: Freigabe von Bambu Studio erscheint im 3D-Druck-Studio (nicht auf „Projekte von GitHub“); ohne Programm klarer Hinweis | ✓ bestanden |
| T-0819 P3: Abbruch wird erkannt, „getrennt“ angezeigt und automatisch neu verbunden; ohne Drucker bleibt „getrennt“ mit Hinweis | ✓ bestanden |
| T-0819 P3: Befehl mit Rückmeldung – übernommen, wenn der Drucker den neuen Zustand meldet, sonst Hinweis auf den Entwicklermodus; ams_mapping beim Druckstart | ✓ bestanden |
| T-0819 P3: Drucker nicht mehr erreichbar – nach den Versuchen steht „Getrennt“ und ein klarer Hinweis, Befehle werden nicht still verschluckt | ✓ bestanden |
| T-0819 P3: Zertifikat zurücksetzen löscht den gemerkten Fingerabdruck, Entfernen räumt Zertifikat, Code und drucker.json auf; neue IP per Suche übernommen; Firewall-Hinweis, wenn nichts gefunden wird | ✓ bestanden |
| T-0819 P4: Verbindung prüfen – geschlossener Port: Netz ok, Port 8883 klappt nicht mit Hinweis, Rest übersprungen; im Testmodus kein Heimnetz | ✓ bestanden |
| T-0819 P5: Einfach zeigt höchstens 5 Regler und „Drucken“, Profi alles; Stufe bleibt gespeichert; Assistent mit Warnung „Bambu Handy geht dann nicht mehr“ | ✓ bestanden |
| T-0819 P7: Fertig-Meldung schließt den Verlauf ab und schickt eine Windows-Meldung; Verlauf bleibt nach Neustart erhalten | ✓ bestanden |
| T-0819 Sicherheit 1: neue Adresse automatisch nur mit gemerktem Fingerabdruck und gleichem Zertifikat – sonst nur Angebot; abgelehnte Adressen bleiben draußen | ✓ bestanden |
| T-0819 Sicherheit 3: Adresse aus der Suche erst nach TLS-Probe mit gemerktem Fingerabdruck; FFmpeg nur an geprüfter Adresse; kein Zertifikat-Reset für Such-Adressen | ✓ bestanden |
| T-0821i 3D-Druck: Seite nur ansehen schreibt keine Einstellungen (auch nicht verzögert); eine echte Änderung des Spulenpreises wird entprellt gespeichert | ✓ bestanden |
