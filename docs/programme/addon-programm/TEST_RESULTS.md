# Plugins & Add-ons bauen – Testergebnisse

Studio: Plugins & Add-ons bauen (STUDIO-ADDON-01) · Bereich: Entwickeln · Seite: `addon-programm` · Stand: 0.9.142 (Stand e5a2e2d)

Lauf: `a1.trx, a2.trx, a3.trx, eigene.trx, kern.trx`

Bestanden 11 · Fehlgeschlagen 0 · Übersprungen 4 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825a (STUDIO-ADDON-01) ECHT: lokale KI (Ollama) legt Befehle an (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Auftrag: aus Name und Rasterweite wird ein Godot-Skript; falsche Angaben werden abgelehnt | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Bearbeiten per Klick: Kennung folgt dem Namen, Programmwechsel nennt Verlorenes und Rückgängig holt es zurück, Baustein, Werte, Einstellung als {wert}, getippter Code bleibt, Befund springt zur Stelle | ✓ bestanden |
| T-0825a STUDIO-ADDON-01 Claude baut: Befehl anlegen, Angaben ändern, ausprobieren, speichern, exportieren ohne Karte; mit eigenem Code startet die Probe über Befehl und Knopf nur die Person; Lizenz und Autor bleiben | ✓ bestanden |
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
