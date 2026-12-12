# Desktop-Programme – Testplan

Studio: Desktop-Programme (STUDIO-DESKTOPAPP-01) · Bereich: Entwickeln · Seite: `desktopapp-programm` · Stand: 0.9.142 (Stand 51ca3f0)

28 Tests sprechen dieses Programm an.

- T-0825a (STUDIO-DESKTOPAPP-01) ECHT: lokale KI (Ollama) legt Elemente an (nur mit TRENDO_T0825A_ECHT)
- T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht
- T-0825a STUDIO-DESKTOPAPP-01 Adapter: Name und Felder ergeben den C#-Code eines Fensters, zu lange Namen werden abgelehnt
- T-0825a STUDIO-DESKTOPAPP-01 Bau: boshafte Namen und Texte bleiben Text und führen beim Bauen nichts aus; eigener Code läuft beim Bauen nicht; ein Fehler darin meldet Datei und Zeile
- T-0825a STUDIO-DESKTOPAPP-01 Bauen, Starten, Exporte: Verlassen springt nicht zurück, Absturz wird gemeldet, Codefehler springt zur Zeile, EXE, Projekt und Anleitung bleiben nacheinander, kein Benutzerpfad
- T-0825a STUDIO-DESKTOPAPP-01 Bearbeiten: Einrasten an Kanten und Raster, Ausrichten, Verteilen, Tab-Reihenfolge; Entfernen nimmt Regeln und Schritte mit; neue Elemente passen ins Fenster
- T-0825a STUDIO-DESKTOPAPP-01 Claude baut: Element und Regel anlegen, ändern, bauen und starten, speichern, exportieren ohne Karte; im eigenen Projekt auch mit eigenem Code, über Befehl und Knopf; Autor bleibt
- T-0825a STUDIO-DESKTOPAPP-01 ECHT: jede Vorlage als fertige EXE in einem Stück, öffnet sichtbar alle Fenster und beendet den Selbsttest gut (nur mit TRENDO_T0825A_ECHT)
- T-0825a STUDIO-DESKTOPAPP-01 Eigenschaften und Verhalten per Klick: Text, Anker, Einträge, Regel mit Bedingung und Schritt; Vorschau rechnet, filtert, wechselt Fenster und Größe; Befund springt zum Element
- T-0825a STUDIO-DESKTOPAPP-01 Fremdes Programm: Öffnen baut und startet nichts, der eigene Code ist lesbar, Bauen und Exporte sind gesperrt, Claude kann nicht vertrauen
- T-0825a STUDIO-DESKTOPAPP-01 Gebaute Vorlagen wirklich bedient: Rechner mit Tastatur, Liste mit Suche, Nachfrage und Merken über den Neustart, Notizen mit zweitem Fenster, Bildbetrachter blättert; kaputte Daten werden zur Seite gelegt
- T-0825a STUDIO-DESKTOPAPP-01 KI „elemente.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; nur neue Elemente im gezeigten Fenster, nie Code oder Regeln
- T-0825a STUDIO-DESKTOPAPP-01 Laufzeit: Rechnen mit Punkt vor Strich, Klammern, Prozent und klaren Fehlern; Anker; Platzhalter nur einmal; Bedingungen
- T-0825a STUDIO-DESKTOPAPP-01 Menüleiste: Knopfleiste aus → jedes Element, Fenster, Menüpunkt, Regel, Code, Ausrichten, Entfernen und alle Ansichten über das Menü, ruhig in jeder Vorlage; der goldene Hauptschritt ist der nächste Schritt
- T-0825a STUDIO-DESKTOPAPP-01 Prüfung: Vorlagen sind sauber; fehlende Beschriftung, Kontrast, zu klein, abgeschnitten, doppelte und störende Tasten, tote Verweise und fehlende Methoden werden gefunden; kaputte Dateien werden abgelehnt
- T-0825a STUDIO-DESKTOPAPP-01 Zeichnen: Element aus der Liste ins Fenster ziehen, schieben mit Einrasten, Größe an der Ecke, Strg-Klick wählt mehrere und richtet aus, Pfeile, Umschalt und Entf; jede Aktion ist ein Rückgängig-Schritt
- T-0825i 7: Läuft etwas, ist im Fenster immer genau ein „Abbrechen“ ganz zu sehen, auch klein, nicht maximiert und mit Knopfleiste; es bricht wirklich ab
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht
- T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld
- T-0825k Desktop-Programm zweimal offen: das unveränderte Fenster überschreibt nichts; ändert es etwas, bleiben beide Stände erhalten
- T-0825k Desktop-Programm: Fenster, die sich beim Aufgehen abwechselnd schließen und öffnen, hören von selbst auf
- T-0825k Desktop-Programm: Nach Dazu, Ändern und Entfernen bleibt die Suche wirksam; leert eine Regel das Suchfeld, ist wieder alles da
- T-0825k Desktop-Programm: alte Textdatei (Windows-1252) öffnen und speichern behält Umlaute, Kodierung und Zeilenenden
- T-0825k Desktop-Programm: daten.json ist beim Start gesperrt → verständliche Meldung, und beim Schließen bleiben die Daten heil
- T-0825k Desktop-Programme: Nach dem ersten Bau bleibt die Kennung beim Umbenennen; eine Änderung fragt, Claude ändert sie nicht
- T-0825k Desktop-Vorschau: zwei Fenster öffnen sich gegenseitig → Meldung statt Absturz; die Prüfung nennt den Kreis
- T-0825m Desktop-Programm: Liegt schon eine Datei „daten-zweites-fenster“ derselben Sekunde da, bekommen die Eingaben einen freien Namen und nichts wird ersetzt
