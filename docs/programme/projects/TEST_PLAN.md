# Projekte – Testplan

Studio: Desktop einrichten (CORE-01) · Bereich: System & Sicherheit · Seite: `projects` · Stand: 0.9.142 (Stand 51ca3f0)

28 Tests sprechen dieses Programm an.

- 3D: OBJ, STL und GLB speichern, Datei öffnen, Projekt wieder öffnen
- CORE-01: Dateisuche begrenzt Tiefe und Anzahl
- CORE-01: Desktop im Windows-, Mac- und GNOME-Stil ohne verschwommene Glasfläche über dem Hintergrund
- CORE-01: Desktop-Symbole – Seite schaltet jedes Symbol hin und zurück (Knopftext folgt), doppeltes Hinzufügen legt kein zweites Symbol an
- CORE-01: Desktop-Symbole – Studio und Kernfunktion gleichzeitig, Reihenfolge wie hinzugefügt, Klick öffnet das Studio
- CORE-01: Desktop-Symbole – unbekannte oder nicht installierte Einträge erscheinen nicht als Symbol, der Desktop bleibt aufgeräumt
- CORE-01: Projekte – lesbarer Name wird Ordnername (Umlaute, belegte Namen mit Nummer), Dateien und Ordner anlegen, Notiz, Umbenennen behält den Ordner, nichts außerhalb des Projekts
- CORE-01: Stil Trendo behält sein Milchglas hinter den Flächen
- CORE-01: Suche findet mit Umlauten, Wortanfang und mehreren Wörtern; sortiert nach Treffergüte
- CORE-01: Suchfeld + Enter zeigt Treffer, Klick öffnet die Seite; Strg+Umschalt+F fokussiert die Suche, Strg+K öffnet die Befehlsleiste
- Projektmappe UI: Projekt mit lesbarem Namen anlegen, Dateien hinzufügen (Auswahl ersetzt), Ordner anlegen, Notiz bleibt, Umbenennen, zweites Projekt wählen
- QA-004 UI: Browser-Aktion abgelehnt → nichts geöffnet
- QA-004 UI: Browser-Aktion freigegeben → genau einmal geöffnet
- QA-004 UI: Explorer-Aktion → Freigabe-Ansicht; Ausführung erst nach Klick auf Freigeben
- QA-019 (simuliert): Offline-Modus – Browser-Aktion deaktiviert, lokale Funktionen laufen
- SYS-12: Anzeigegröße „Sehr groß“ wird gespeichert; F1 zeigt die Hilfe
- Studio-Seiten: Überschrift ist der Name aus dem Studio-Katalog
- T-0726 A7: Projekt-Notiz – Getipptes ist nach der Tipp-Pause gespeichert, ohne das Feld zu verlassen (Fenster zu → Notiz da)
- T-0766 (UI): Werkstatt → bauen → ZIP → installieren (leerer Datenordner) → Rechte im eigenen Schritt → Knopf im Studio „Projekte“ → Tabelle im Projekt → Rückgängig → Rechte entziehen
- T-0816 (KANN): Mac-Titelleiste – Titel passt zum Inhalt („Projekte“), „Zurück“ ohne vorige Seite ohne grauen Kasten und lesbar
- T-0816c D12 Mac: „Zurück“ in der Titelzeile als schlichtes Symbol ohne Fläche – auch in „Einfach“ ohne angehängtes Wort, Name „Zurück“
- T-0816c D12 Windows: Start-Logo 24 px, Aufgabenansicht, Chevron im Infobereich, „Desktop anzeigen“ ganz rechts mit echter Funktion
- T-0816c2 E1: GNOME-Uhrmenü ohne Mitteilungen zeigt „Keine Mitteilungen“ – kein „Erstes Projekt anlegen“ im Mitteilungsbereich
- T-0824k 4: fertige Berechnungen holen die Person nicht auf ihre Seite zurück
- T-0824k 5: Seite verlassen beendet die Aufnahme und legt sie ins Dokument, in dem sie begann; die Höchstdauer beendet sie von selbst; Schließen schaltet das Mikrofon aus
- T-0824k 6: „Anhören“ endet beim Verlassen der Seite
- T-0824m 1: Beim Verlassen der Seite ist das Mikrofon sofort aus und die Aufnahme liegt im Dokument, auch nach „Ton aus“, nach dem Schließen eines anderen Dokuments und nach einem Probelauf
- T-0824m 2: Wechselt die Person bei offener Karte das Dokument oder die Seite, führt Claude nichts aus; angefangener Text der Person bleibt
