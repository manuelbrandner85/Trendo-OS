# Dateien synchronisieren – Umsetzungsstand

Studio: Dateien synchronisieren (STUDIO-FILESYNC-01) · Bereich: System & Sicherheit · Seite: `abgleich-programm` · Stand: 0.9.139

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| FS-01 | Ordnerpaare anlegen, benennen, wechseln, löschen; links und rechts über „Ordner …“ wählen (Umlaute, Pfade über 260 Zeichen) | Implementiert | `T0821cSichern_Ui` |
| FS-02 | Vergleich nach Änderungszeit und Größe oder nach Inhalt (SHA-256) | Implementiert | `T0821c_Sichern` |
| FS-03 | Zeitumstellung: 1 Stunde Unterschied (FAT) gleich – standardmäßig aus, automatisch an, wenn eine Seite FAT/exFAT ist (T-0821k K4); Zeiten mit Abstand zu UTC | Implementiert | `T0821c_Sichern`, `T0821k_Korrektur`, `T0821kKorrektur_Ui` |
| FS-04 | Spiegeln: rechts wird gleich links, Überzähliges rechts entfernt | Implementiert | `T0821c_Sichern, T0821cSichern_Ui` |
| FS-05 | Aktualisieren: nur Neues und Neueres nach rechts, rechts nichts löschen, rechts Neueres ist Konflikt | Implementiert | `T0821c_Sichern` |
| FS-06 | Zweiseitig mit gemerktem Stand: Löschen, Änderungen je Seite, Konflikte; erster Lauf löscht nie; offene Konflikte und fehlgeschlagene Zeilen behalten den alten Stand, unter nicht lesbaren Ordnern nie Löschen (T-0821k W1/W2) | Implementiert | `T0821c_Sichern`, `T0821k_Korrektur`, `T0821kKorrektur_Ui` |
| FS-07 | Vorschau jeder Aktion mit Kategorien; Richtung je Zeile per Kontextmenü; nichts geändert vor „Ja, synchronisieren“ | Implementiert | `T0821cSichern_Ui` |
| FS-08 | Altes in den Papierkorb; ohne Papierkorb in den Versionsordner mit Zeit und Zone im Namen | Implementiert | `T0821c_Sichern` |
| FS-09 | Filter: Ausschlussmuster und „nur diese“; Laufwerks- und „..“-Muster abgelehnt | Implementiert | `T0821c_Sichern` |
| FS-10 | Sicherheit: seit der Vorschau geänderte Datei übersprungen; Verknüpfungen nicht verfolgt, auch nicht nach der Vorschau eingeschoben; Netz-, Geräte- und Windows-Ordner und Ordner, die sie enthalten, abgelehnt | Implementiert | `T0821c_Sichern, T0821c_Lehre` |
| FS-11 | Protokoll je Lauf; Vorschau und Protokoll als CSV (entschärft, Zeit mit Zone) | Implementiert | `T0821c_Sichern, T0821c_Fremd` |
| FS-12 | Profile ohne Dateien als JSON speichern und laden, fremde Profile geprüft | Implementiert | `T0821c_Sichern` |
| FS-13 | Erinnerung „alle N Tage“ nur in Trendo, keine Windows-Aufgabe | Implementiert | `T0821c_Sichern` |
| FS-14 | Nur Erwachsene gleichen ab; Kinderprofil vergleicht nur, und nur freigegebene Ordner (Rechte-Kern, Protokoll „rbac.denied“) | Implementiert | `T0821c_Sichern, T0821cSichern_Ui` |
| FS-15 | KI schlägt Ausschlussmuster vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); den Abgleich löst die KI nie aus – Zustimmungskarte, danach lehnt der Knopf während des KI-Schritts ab | Implementiert | `T0821cSichern_Ui` |

0 von 15 Funktionen getestet.
