# Server & Container – Testergebnisse

Studio: Server & Container (STUDIO-SERVER-01) · Bereich: Entwickeln · Seite: `server-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 28 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825c ECHT: lokale KI in „Server & Container“ | übersprungen |
| T-0825c Server Gegenprobe: Notiz, Herkunft, offene Ports, Einlesen, Starten und Löschen bleiben für Claude gesperrt | ✓ bestanden |
| T-0825c Server sicher: Claude sieht aus eingelesenen Plänen nur bekannte Felder ohne Vorgabetexte und ändert keine Zusatzangaben | ✓ bestanden |
| T-0825c Server: Alle Exporte entstehen nacheinander, jede Datei bleibt, kein Passwort steht darin | ✓ bestanden |
| T-0825c Server: Claude legt über die echte Brücke einen Dienst an, ändert ihn, speichert und exportiert | ✓ bestanden |
| T-0825c Server: Die lokale KI legt Dienste erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI | ✓ bestanden |
| T-0825c Server: Einlesen ersetzt keinen Plan, legt Passwörter getrennt ab und startet nichts; kaputte Dateien ändern nichts | ✓ bestanden |
| T-0825c Server: Starten, Protokoll, Stoppen und Löschen laufen erst nach Ja; Daten bleiben ohne eigenes Ja (Ersatz für Docker) | ✓ bestanden |
| T-0825c Server: fremde Pläne warnen bis zum ersten Start, eigene auch nach dem Wiederöffnen nicht; ein Ja gilt nur für den gezeigten Plan; Werte vom PC werden genannt | ✓ bestanden |
| T-0825c Server: Über die Menüleiste anlegen, verbinden, bearbeiten, prüfen und beheben; die Tastatur bedient den Plan | ✓ bestanden |
| T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich | ✓ bestanden |
| T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht | ✓ bestanden |
| T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht | ✓ bestanden |
| T-0825k C3: Beim Öffnen ist der ganze Plan zu sehen | ✓ bestanden |
| T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld | ✓ bestanden |
| T-0825k S1: Claude stoppt über die echte Brücke nur, was dieser Plan selbst gestartet hat | ✓ bestanden |
| T-0825k S1: Kopie, „Speichern unter“ und fremde Datei bekommen eine eigene Kennung; Verschieben und Wiederöffnen behalten sie | ✓ bestanden |
| T-0825k S1: Zwei Pläne mit gleichem Projektnamen sind in Docker getrennt; Löschen im zweiten trifft den ersten nicht, auch nicht nach dem Umbenennen | ✓ bestanden |
| T-0825k S2: Die Löschfrage nennt die echten Namen aus der wirksamen Datei; eine von Hand geänderte Datei hält Start und Löschen an | ✓ bestanden |
| T-0825k S3: Die Startfrage nennt jeden eingebundenen Ordner mit Pfad und Schreibrecht; Claude trägt keinen ein und startet so einen Plan nicht | ✓ bestanden |
| T-0825k Server: Claude startet eigene Pläne über die Brücke beim ersten Mal und nach Änderungen selbst; bei jedem schweren Fund und bei fremden Plänen fragt Trendo die Person mit Karte | ✓ bestanden |
| T-0825n Gegenprobe: Kopie, „Speichern unter“ und fremde Datei bekommen weiter eine neue Kennung | ✓ bestanden |
| T-0825n: Claude ändert und speichert über die echte Brücke von einer anderen Seite aus: die Kennung bleibt | ✓ bestanden |
| T-0825n: Der Godot-Ordner von Pixel-Spiele hängt an Kennung und Datei, eine Kopie bekommt einen anderen | ✓ bestanden |
| T-0825n: Nach dem Autospeichern einer Änderung ohne Anzeige bleibt die Kennung | ✓ bestanden |
| T-0825n: Nach „Speichern unter“ zeigt Server & Container, dass die Dienste des Originals noch laufen; Daten löschen trifft nichts davon, Stoppen hält genau sie an | ✓ bestanden |
| T-0825n: Nach „Speichern unter“ zeigt der Spiele-Server, dass noch der Server des Originals läuft; Spieler löschen trifft nichts davon, Stoppen beendet ihn | ✓ bestanden |
| T-0825n: Ohne Anzeige geändert, gespeichert und wieder geöffnet: die Kennung bleibt | ✓ bestanden |
| T-0825n: Ohne Anzeige geändert, gespeichert, dann verschoben: die Kennung bleibt | ✓ bestanden |
