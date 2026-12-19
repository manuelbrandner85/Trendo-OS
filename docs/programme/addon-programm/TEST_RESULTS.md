# Plugins & Add-ons bauen – Testergebnisse

Studio: Plugins & Add-ons bauen (STUDIO-ADDON-01) · Bereich: Entwickeln · Seite: `addon-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 14 · Fehlgeschlagen 0 · Übersprungen 4 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825a (STUDIO-ADDON-01) ECHT: lokale KI (Ollama) legt Befehle an (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Auftrag: aus Name und Rasterweite wird ein Godot-Skript; falsche Angaben werden abgelehnt | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Bearbeiten per Klick: Kennung folgt dem Namen, Programmwechsel nennt Verlorenes und Rückgängig holt es zurück, Baustein, Werte, Einstellung als {wert}, getippter Code bleibt, Befund springt zur Stelle | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Claude baut: Befehl anlegen, Angaben ändern, ausprobieren, speichern, exportieren ohne Karte; im eigenen Projekt auch mit eigenem Code, über Befehl und Knopf; Lizenz und Autor bleiben | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 ECHT Blender: Paket im eigenen Fenster mit eigenem Profil installiert, Boden, Treppe, Reihe und Nummern stimmen, boshafte Namen schaden nicht, eigener Code meldet die Zeile (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a STUDIO-ADDON-01 ECHT Godot: Add-on im eigenen Editorfenster eingeschaltet, Raster, Reihe, Nummern und Zählen stimmen, eigener Code läuft (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a STUDIO-ADDON-01 ECHT VS Code: VSIX in ein eigenes Profil installiert, Einfügen, Sortieren, Schreibweise und Zählen stimmen, eigener Code meldet die Zeile (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a STUDIO-ADDON-01 Fremdes Add-on: Öffnen startet nichts, der eigene Code ist lesbar, Probe und Exporte sind gesperrt, Claude kann nicht vertrauen | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 KI „befehle.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; nur Bausteine des gewählten Programms, nie eigener Code, alles andere ist gesperrt | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Menüleiste: Knopfleiste aus → Befehl, eigener Code, Einstellung, Entfernen, Probe und alle Ansichten über das Menü, für jedes Programm ruhig; der goldene Hauptschritt ist der nächste Schritt | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Obsidian: jeder Befehl läuft in Node gegen die nachgebaute Schnittstelle, auch mit boshaften Namen und Texten; eigener Code meldet Befehl und Zeile | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Pakete: Aufbau je Programm, gültiges JSON und XML, boshafte Namen bleiben Text (Python, JavaScript und TOML echt gelesen) | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Probe und Exporte: Obsidian-Add-on läuft in Node, Fehler im eigenen Code springt zur Zeile, nach einer Änderung gilt die Probe nicht mehr, alle Exporte nacheinander bleiben, kein Benutzerpfad; unpassendes Paket wird abgelehnt | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Regeln: jede Vorlage ist sauber; falsche Version, Kennung, Beschreibung, Taste, Zahl, Auswahl, Webseite und doppelte Taste werden gefunden; Passwort-Einstellung warnt; Wechsel des Programms behält Passendes | ✓ bestanden |
| T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich | ✓ bestanden |
| T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht | ✓ bestanden |
| T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld | ✓ bestanden |
