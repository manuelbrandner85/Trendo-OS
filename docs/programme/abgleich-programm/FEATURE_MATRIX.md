# Dateien synchronisieren – Funktionsmatrix

Studio: Dateien synchronisieren (STUDIO-FILESYNC-01) · Bereich: System & Sicherheit · Seite: `abgleich-programm` · Stand: 0.9.139

Quelle: `docs/spec/kataloge/STUDIO-FILESYNC-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| FS-01 | Ordnerpaare anlegen, benennen, wechseln, löschen; links und rechts über „Ordner …“ wählen (Umlaute, Pfade über 260 Zeichen) | Vorhanden | umgesetzt |
| FS-02 | Vergleich nach Änderungszeit und Größe oder nach Inhalt (SHA-256) | Vorhanden | umgesetzt |
| FS-03 | Zeitumstellung: 1 Stunde Unterschied (FAT) gleich – standardmäßig aus, automatisch an, wenn eine Seite FAT/exFAT ist (T-0821k K4); Zeiten mit Abstand zu UTC | Vorhanden | umgesetzt |
| FS-04 | Spiegeln: rechts wird gleich links, Überzähliges rechts entfernt | Vorhanden | umgesetzt |
| FS-05 | Aktualisieren: nur Neues und Neueres nach rechts, rechts nichts löschen, rechts Neueres ist Konflikt | Vorhanden | umgesetzt |
| FS-06 | Zweiseitig mit gemerktem Stand: Löschen, Änderungen je Seite, Konflikte; erster Lauf löscht nie; offene Konflikte und fehlgeschlagene Zeilen behalten den alten Stand, unter nicht lesbaren Ordnern nie Löschen (T-0821k W1/W2) | Vorhanden | umgesetzt |
| FS-07 | Vorschau jeder Aktion mit Kategorien; Richtung je Zeile per Kontextmenü; nichts geändert vor „Ja, synchronisieren“ | Vorhanden | umgesetzt |
| FS-08 | Altes in den Papierkorb; ohne Papierkorb in den Versionsordner mit Zeit und Zone im Namen | Vorhanden | umgesetzt |
| FS-09 | Filter: Ausschlussmuster und „nur diese“; Laufwerks- und „..“-Muster abgelehnt | Vorhanden | umgesetzt |
| FS-10 | Sicherheit: seit der Vorschau geänderte Datei übersprungen; Verknüpfungen nicht verfolgt, auch nicht nach der Vorschau eingeschoben; Netz-, Geräte- und Windows-Ordner und Ordner, die sie enthalten, abgelehnt | Vorhanden | umgesetzt |
| FS-11 | Protokoll je Lauf; Vorschau und Protokoll als CSV (entschärft, Zeit mit Zone) | Vorhanden | umgesetzt |
| FS-12 | Profile ohne Dateien als JSON speichern und laden, fremde Profile geprüft | Vorhanden | umgesetzt |
| FS-13 | Erinnerung „alle N Tage“ nur in Trendo, keine Windows-Aufgabe | Vorhanden | umgesetzt |
| FS-14 | Nur Erwachsene gleichen ab; Kinderprofil vergleicht nur, und nur freigegebene Ordner (Rechte-Kern, Protokoll „rbac.denied“) | Vorhanden | umgesetzt |
| FS-15 | KI schlägt Ausschlussmuster vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); den Abgleich löst die KI nie aus – Zustimmungskarte, danach lehnt der Knopf während des KI-Schritts ab | Vorhanden | umgesetzt |

## Werkzeuge der Oberfläche
- Vergleichen (Abgleich)
- Synchronisieren … (Abgleich)
- Neues Ordnerpaar (Ordnerpaare)
- Ordnerpaar aus der Liste (Ordnerpaare)
- Profile einlesen … (Profile)
- Vorschau als Tabelle (CSV) (Exportieren)
- Protokoll (CSV) (Exportieren)
- Ordnerpaare als Profildatei (JSON) (Exportieren)
