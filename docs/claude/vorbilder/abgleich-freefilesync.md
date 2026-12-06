# Vorbild-Analyse Dateien synchronisieren: FreeFileSync, SyncToy, Syncthing, GoodSync (Clean-Room)

- Programme: „Dateien synchronisieren“
- Vorbilder: FreeFileSync (GPL-3.0, nur angesehen), SyncToy (eingestellt, Microsoft), Syncthing (MPL-2.0, nur angesehen), GoodSync (proprietär). Nur Funktionsumfang und Bedienung aus Handbüchern und Produktseiten – kein Code, keine Grafiken, keine Texte übernommen.
- Quellen (abgerufen 06.12.2026): freefilesync.org/manual.php?topic=comparison-settings · freefilesync.org/manual.php?topic=synchronization-settings · docs.syncthing.net/users/versioning.html · goodsync.com/features
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Sys/Sichern/Abgleich.cs`), Papierkorb über die vorhandene Windows-Schicht (`RecycleBin`). Haupt-Vorbild: FreeFileSync für Vergleich, Vorschau und Abgleicharten; Syncthing für den Versionsordner. Stand 06.12.2026.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| FreeFileSync | Vergleich nach Zeit+Größe oder Inhalt; Kategorien (nur links, links neuer, Konflikt …); Arten Zweiseitig, Spiegeln, Aktualisieren; Vorschau mit Richtung je Zeile; Papierkorb oder Versionierung | Handbuch |
| SyncToy | sehr einfache Bedienung mit Ordnerpaaren und drei Arten | ältere Hilfe (Programm eingestellt) |
| Syncthing | Versionierung: Papierkorb, einfach, gestaffelt; Ablage im Ordner `.stversions` | Doku |
| GoodSync | Filter nach Name/Größe/Zeit, Konflikte mit gesicherter Altfassung, Zeitpläne | Produktseite |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Ordnerpaare anlegen, benennen, wechseln, löschen (wie Paare in FreeFileSync/SyncToy)
- ✓ Vergleich nach Änderungszeit und Größe oder nach Inhalt (SHA-256); Zeitumstellung (1 Stunde, FAT) auf Wunsch gleich
- ✓ Kategorien: neu links/rechts, links/rechts neuer, gleich, Konflikt, gelöscht (zweiseitig über einen gemerkten Stand)
- ✓ Abgleicharten Spiegeln, Aktualisieren, Zweiseitig; erster zweiseitiger Lauf löscht nie
- ✓ Vorschau jeder Aktion, Richtung je Zeile per Kontextmenü änderbar, nichts geändert bis „Ja, synchronisieren“
- ✓ Gelöschtes und Überschriebenes in den Papierkorb; ohne Papierkorb (z. B. USB-Stick) in einen Versionsordner im Ziel (Zeit mit Zone im Namen)
- ✓ Filter: Ausschlussmuster und „nur diese“; Standard-Ausschlüsse (Thumbs.db, desktop.ini, ~$-Dateien)
- ✓ Seit der Vorschau geänderte Dateien werden übersprungen; Verknüpfungen (Junction) werden nicht verfolgt; Pfade über 260 Zeichen und Umlaute
- ✓ Protokoll je Lauf, Export der Vorschau und des Protokolls als CSV (entschärft)
- ✓ Profile (Ordnerpaare ohne Dateien) als JSON speichern und laden, fremde Profile geprüft
- ✓ Erinnerung „alle N Tage“ nur in Trendo (keine Windows-Aufgabe)
- ✓ KI schlägt Ausschlussmuster vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt)
- ◐ Verschoben/umbenannt wird als „löschen + neu“ erkannt (FreeFileSync erkennt Verschieben ab dem zweiten Lauf)
- ✗ Echtzeit-Abgleich, Netzwerkziele (FTP/SFTP/Cloud), gestaffelte Versionierung, Windows-Aufgabenplanung (bewusst nicht: Auftrag)

## Bedienkonzept (wie FreeFileSync)
Oben das Ordnerpaar links und rechts mit „Ordner …“-Wahl, darunter Art und Filter. Eine goldene Hauptaktion „Vergleichen“. Die Vorschau ist eine Tabelle mit Kategorie, Pfad, Größe, Zeit und Aktion; Kategorie-Schalter blenden Gruppen ein und aus, das Kontextmenü je Zeile ändert die Richtung. Darunter die Zusammenfassung („12 kopieren, 3 in den Papierkorb“) mit „Ja, synchronisieren“ und „Nein“. Rechts Eigenschaften (Ablage, Erinnerung, Zeitumstellung, Inhaltsvergleich).

## Nächste Schritte
1. Verschieben/Umbenennen über den gemerkten Stand erkennen (statt Löschen + Neu)
2. Gestaffelte Versionierung im Versionsordner (Aufbewahrung nach Alter)
3. Mehrere Ordnerpaare in einem Lauf
