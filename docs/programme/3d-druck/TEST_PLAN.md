# Trendo 3D-Druck – Testplan

Studio: 3D-Modelle erstellen (CORE-05) · Bereich: 3D & Spiele · Seite: `3d-druck` · Stand: 0.9.142 (Stand 51ca3f0)

52 Tests sprechen dieses Programm an.

- CORE-05 B1: Drucker im Netz finden – Bambu-Meldung ergibt IP, Seriennummer, Modell (P1S), Name, LAN-Modus; fremde Geräte und kaputte Meldungen fallen weg; gleiches Netz wie der PC
- CORE-05 B1–B5: Drucker finden und übernehmen, Einrichtung mit WLAN-Schritten, verbinden, Licht/Tempo/Düse steuern, AMS und Meldungen sehen, Fertig-Meldung, mehrere Drucker, vorbereiten und mit Zeitraffer drucken
- CORE-05 B2/WLAN: Einrichtung in vier Schritten – ins WLAN (2,4 GHz), Nur LAN, Entwicklermodus (sonst nur Zusehen), Zugangscode; Bedienweg passend zum Modell
- CORE-05 B4: Fertig-Meldung – Wechsel von „Druckt“ zu „Fertig“ meldet einmal Erfolg, zu „Fehlgeschlagen“ einen Fehler; Leerlauf meldet nichts
- CORE-05 B4: Statuswerte – WLAN-Signal in Klartext, Tempo-Stufe, Kammerlicht, Lüfter, AMS-Fächer mit Typ, Farbe, Rest und aktivem Fach, Fehlermeldungen mit Bereich und Link
- CORE-05 B4: Steuerbefehle wie Bambu Studio – Licht, Tempo 1–4, Düse bis 300 °C, Bett bis 110 °C, Lüfter in Prozent; außerhalb der Grenzen abgelehnt; Zeitraffer beim Druckstart
- CORE-05 B5/B3: Mehrere Drucker in einer Liste (gleiche Seriennummer ersetzt, ohne Zugangscode in der Datei); Bambu-Studio-Befehlszeile zum Slicen mit Profilen
- CORE-05 Q1: Smithsonian (nur CC0 mit 3D-Datei, GLB bevorzugt), NASA über GitHub (Suche im Namen, LFS-Dateien über den Medien-Server), Sketchfab (Suche frei, Laden nur mit eigenem Schlüssel im Kopf der Anfrage)
- CORE-05 Q1: Thingiverse über die offizielle Schnittstelle – ohne Schlüssel klare Meldung, Suche mit Schlüssel, Laden holt Lizenz und die STL, Lizenzdatei mit Namensnennung
- CORE-05 Q1–Q4: Quellen-Leiste, Schlüssel geschützt speichern, NASA suchen und laden, in den 3D-Druck und ins 3D-Studio übernehmen, andere Seiten über den Download-Ordner, Filter „nur kommerziell“
- CORE-05 Q2: Download-Übernahme – nur neue, fertig geladene Modelldateien; ZIP wird entpackt (ohne Pfad-Ausbruch), Lizenz und Seite kommen in die Bibliothek
- CORE-05 Q3: Lizenzen – CC0, CC BY, CC BY-SA und NASA sind kommerziell nutzbar, NC nicht; Namensnennung bei allem außer CC0/gemeinfrei
- CORE-05: Anfasser – Verschieben, Drehen, Skalieren entlang einer Achse (Raster), Tasten G/R/S wechseln die Art, ein Schritt im Rückgängig
- CORE-05: Arbeitsschritte Modellieren → UV → Material → Licht → Kamera → Render – Stand aus der Szene, ausgeblendete Teile zählen nicht
- CORE-05: Arbeitsschritte – Licht und Kamera wählen, Render (nachgebildet) landet im Verlauf, zwei Renders zeigen Vorher/Nachher mit Regler; alle Schritte erledigt
- CORE-05: Claude baut ein 3D-Modell – sieht Szene, Formen und Materialien, Plan zeigt das Modell mit Gesamtmaß, erst „Ausführen“ baut Teile, Licht und Kamera; ungültiges Material fällt weg; Rückgängig stellt zurück
- CORE-05: Echtes Blender – Modell anlegen, Vorschau rendern, in glTF/OBJ/STL/FBX umwandeln, Inhalt prüfen
- CORE-05: Eigenschaften: Quader 40×30×10 mm – Volumen 12 cm³, Oberfläche 38 cm², Masse je Werkstoff, Schwerpunkt in der Mitte
- CORE-05: Füllung: 100 % deckt die Fläche (Länge ≈ Fläche / Linienbreite), läuft nicht in die Lücke zwischen zwei Körpern, Winkel wechselt
- CORE-05: Normbohrungen: M3 Durchgang 3,4 mm, M6 Kernloch 5 mm, M8 Senkschraube 9/16,4 mm; eigenes Maß zuerst
- CORE-05: PBR-Materialien (Metall binär, Rauheit 0–1, Glas mit Durchlässigkeit) und Gruppen; Blender-Szene trägt Material, Licht, Kamera – ausgeblendete Teile fehlen; JSON übersteht Speichern
- CORE-05: Querschnitt: Quader mit Bohrung – Fläche ohne das Loch; über dem Körper 0
- CORE-05: Render-Verlauf – neue Bilder bekommen eindeutige Namen, neuestes zuerst; Blender-Skript (Bauen + Cycles-Render) ist gültiges Python
- CORE-05: Schätzung aus Bahnen: massiver Würfel wiegt etwa Volumen × Dichte, 15 % Füllung deutlich weniger, PETG schwerer und teurer als PLA
- CORE-05: Skalieren, Anordnen in Reihen (mittig, mit Abstand), Kopien auf der Platte; zu viele Teile oder zu groß gibt eine klare Meldung
- CORE-05: Stützen: Tisch-Form (Platte auf dünnem Fuß) braucht Stützen unter der Platte, Würfel nicht
- CORE-05: Szenenbaum – Teile in Gruppen ordnen, Gruppe auswählen bewegt alle ihre Teile, Ausblenden nimmt Teile aus Ansicht und Render, Material für die ganze Gruppe
- CORE-05: Umrisse: Würfelschnitt ergibt einen geschlossenen Umriss (Umfang 80 mm, Fläche 400 mm²); zwei Körper zwei Umrisse
- CORE-05: Unbekannte Formate und Formen werden abgewiesen
- N24: Drucker eintragen (Zugangscode geschützt), mit nachgebautem Drucker verbinden, Status sehen; Druck nur nach Bestätigung
- T-0776 echt: CAD-DXF (CORE-05) – fremde DXF in Trendo bearbeitet und als DXF geschrieben; FreeCAD 1.1 liest Ebenen, Linien, Kreise, Bogen und Polylinie mit den Trendo-Maßen
- T-0776 echt: CAD-STEP (CORE-05) – FreeCAD 1.1 liest Trendos STEP als gültigen geschlossenen Körper: Volumen 6000 mm³ bzw. Winkel, Umriss und Name stimmen
- T-0819 B: Kalibrierung – erst Rückfrage, dann dokumentierter Befehl „calibration“ mit Bitmaske; Testdruck auf die Platte; Maßwürfel-Ergebnis als Notiz
- T-0819 H1: Stützen umschalten baut neu auf, der Tastaturfokus bleibt auf dem Schalter; Größen-Regler und Spulenpreis entprellt
- T-0819 L1: Schließen beendet Verbindung, Download-Beobachter und speichert offene Einstellungen
- T-0819 L2: Zertifikat zurücksetzen erst nach Ja/Nein-Rückfrage
- T-0819 M1/M5: Ergebnis im Hintergrund holt die 3D-Druck-Seite nicht nach vorn; großes Modell lädt im Hintergrund, die Seite bleibt bedienbar
- T-0819 M3: Abbrechen ohne Bestätigung des Druckers trägt nicht „abgebrochen“ ein
- T-0819 M4: Nach den schnellen Versuchen versucht Trendo im Hintergrund weiter und verbindet wieder, sobald der Drucker zurück ist
- T-0819 P10: Download aus dem eingebauten Browser – Übernahme nur mit Lizenz, landet mit Lizenz in der Bibliothek und auf der Platte; Thingiverse ohne Schlüssel sagt, was fehlt
- T-0819 P1: 20 Statusmeldungen und 5 Kamerabilder bauen die Seite nicht neu – Eingabe bleibt, 3D-Ansicht bleibt dieselbe, Werte laufen mit
- T-0819 P2: Freigabe von Bambu Studio erscheint im 3D-Druck-Studio (nicht auf „Projekte von GitHub“); ohne Programm klarer Hinweis
- T-0819 P3: Abbruch wird erkannt, „getrennt“ angezeigt und automatisch neu verbunden; ohne Drucker bleibt „getrennt“ mit Hinweis
- T-0819 P3: Befehl mit Rückmeldung – übernommen, wenn der Drucker den neuen Zustand meldet, sonst Hinweis auf den Entwicklermodus; ams_mapping beim Druckstart
- T-0819 P3: Drucker nicht mehr erreichbar – nach den Versuchen steht „Getrennt“ und ein klarer Hinweis, Befehle werden nicht still verschluckt
- T-0819 P3: Zertifikat zurücksetzen löscht den gemerkten Fingerabdruck, Entfernen räumt Zertifikat, Code und drucker.json auf; neue IP per Suche übernommen; Firewall-Hinweis, wenn nichts gefunden wird
- T-0819 P4: Verbindung prüfen – geschlossener Port: Netz ok, Port 8883 klappt nicht mit Hinweis, Rest übersprungen; im Testmodus kein Heimnetz
- T-0819 P5: Einfach zeigt höchstens 5 Regler und „Drucken“, Profi alles; Stufe bleibt gespeichert; Assistent mit Warnung „Bambu Handy geht dann nicht mehr“
- T-0819 P7: Fertig-Meldung schließt den Verlauf ab und schickt eine Windows-Meldung; Verlauf bleibt nach Neustart erhalten
- T-0819 Sicherheit 1: neue Adresse automatisch nur mit gemerktem Fingerabdruck und gleichem Zertifikat – sonst nur Angebot; abgelehnte Adressen bleiben draußen
- T-0819 Sicherheit 3: Adresse aus der Suche erst nach TLS-Probe mit gemerktem Fingerabdruck; FFmpeg nur an geprüfter Adresse; kein Zertifikat-Reset für Such-Adressen
- T-0821i 3D-Druck: Seite nur ansehen schreibt keine Einstellungen (auch nicht verzögert); eine echte Änderung des Spulenpreises wird entprellt gespeichert
