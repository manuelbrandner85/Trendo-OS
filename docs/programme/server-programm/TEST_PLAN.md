# Server & Container – Testplan

Studio: Server & Container (STUDIO-SERVER-01) · Bereich: Entwickeln · Seite: `server-programm` · Stand: 0.9.142 (Stand 51ca3f0)

29 Tests sprechen dieses Programm an.

- T-0825c ECHT: lokale KI in „Server & Container“
- T-0825c Server Gegenprobe: Notiz, Herkunft, offene Ports, Einlesen, Starten und Löschen bleiben für Claude gesperrt
- T-0825c Server sicher: Claude sieht aus eingelesenen Plänen nur bekannte Felder ohne Vorgabetexte und ändert keine Zusatzangaben
- T-0825c Server: Alle Exporte entstehen nacheinander, jede Datei bleibt, kein Passwort steht darin
- T-0825c Server: Claude legt über die echte Brücke einen Dienst an, ändert ihn, speichert und exportiert
- T-0825c Server: Die lokale KI legt Dienste erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI
- T-0825c Server: Einlesen ersetzt keinen Plan, legt Passwörter getrennt ab und startet nichts; kaputte Dateien ändern nichts
- T-0825c Server: Starten, Protokoll, Stoppen und Löschen laufen erst nach Ja; Daten bleiben ohne eigenes Ja (Ersatz für Docker)
- T-0825c Server: fremde Pläne warnen bis zum ersten Start, eigene auch nach dem Wiederöffnen nicht; ein Ja gilt nur für den gezeigten Plan; Werte vom PC werden genannt
- T-0825c Server: Über die Menüleiste anlegen, verbinden, bearbeiten, prüfen und beheben; die Tastatur bedient den Plan
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht
- T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht
- T-0825k C3: Beim Öffnen ist der ganze Plan zu sehen
- T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld
- T-0825k S1: Claude stoppt über die echte Brücke nur, was dieser Plan selbst gestartet hat
- T-0825k S1: Kopie, „Speichern unter“ und fremde Datei bekommen eine eigene Kennung; Verschieben und Wiederöffnen behalten sie
- T-0825k S1: Zwei Pläne mit gleichem Projektnamen sind in Docker getrennt; Löschen im zweiten trifft den ersten nicht, auch nicht nach dem Umbenennen
- T-0825k S2: Die Löschfrage nennt die echten Namen aus der wirksamen Datei; eine von Hand geänderte Datei hält Start und Löschen an
- T-0825k S3: Die Startfrage nennt jeden eingebundenen Ordner mit Pfad und Schreibrecht; Claude trägt keinen ein und startet so einen Plan nicht
- T-0825k Server: Claude startet eigene Pläne über die Brücke beim ersten Mal und nach Änderungen selbst; bei jedem schweren Fund und bei fremden Plänen fragt Trendo die Person mit Karte
- T-0825n Gegenprobe: Kopie, „Speichern unter“ und fremde Datei bekommen weiter eine neue Kennung
- T-0825n: Claude ändert und speichert über die echte Brücke von einer anderen Seite aus: die Kennung bleibt
- T-0825n: Der Godot-Ordner von Pixel-Spiele hängt an Kennung und Datei, eine Kopie bekommt einen anderen
- T-0825n: Nach dem Autospeichern einer Änderung ohne Anzeige bleibt die Kennung
- T-0825n: Nach „Speichern unter“ zeigt Server & Container, dass die Dienste des Originals noch laufen; Daten löschen trifft nichts davon, Stoppen hält genau sie an
- T-0825n: Nach „Speichern unter“ zeigt der Spiele-Server, dass noch der Server des Originals läuft; Spieler löschen trifft nichts davon, Stoppen beendet ihn
- T-0825n: Ohne Anzeige geändert, gespeichert und wieder geöffnet: die Kennung bleibt
- T-0825n: Ohne Anzeige geändert, gespeichert, dann verschoben: die Kennung bleibt
