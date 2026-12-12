# Spiele-Server & Bestenlisten – Testplan

Studio: Spiele-Server & Bestenlisten (STUDIO-GAMESERVER-01) · Bereich: Entwickeln · Seite: `spielserver-programm` · Stand: 0.9.142 (Stand 51ca3f0)

24 Tests sprechen dieses Programm an.

- T-0825c Spiele-Server: Zwei Spieler reden im Raum, der dritte passt nicht hinein, ohne Anmeldung geht nichts
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht
- T-0825i Pixel-Spiele ECHT im Browser (leeres Profil, 127.0.0.1): mit der Tastatur gespielt, Punkte gemeldet, Liste stimmt; ohne Server läuft das Spiel weiter
- T-0825i Pixel-Spiele: Ein Klick legt das Spiel unter eigenem Namen auf den laufenden Server, ersetzt nichts und legt dasselbe Spiel nicht doppelt ab; auch Claude darf es, bei einem fremden Server nicht
- T-0825i Pixel-Spiele: Ohne Bestenliste bleibt die HTML-Datei ohne Netz, mit ihr spricht sie nur mit dem eigenen Server; Prüfsumme und Spielcode bleiben gleich
- T-0825k B14: „Server stoppen“ hält die Oberfläche nicht an, auch wenn eine Anfrage hängt; der nächste Start wartet auf das Ende
- T-0825k B15: Eine neue Bestenliste nimmt die Punkte aller Vorlagen aus „Pixel-Spiele“ an, auch nach einem kurzen Lauf
- T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht
- T-0825k G1: Eigene index.html bleibt, wenn Claude den Server startet; geänderte spielserver.js kommt zur Seite; das unveränderte Beispiel wird erneuert
- T-0825k G2: Claude entfernt eine Liste und startet neu: Punkte bleiben. Neue Kennung nimmt sie mit. Löschen geht nur durch die Person
- T-0825k G2: Punkte einer fehlenden Liste bleiben über Neustart, Verdichten und Umbenennen eines Spielers; Löschen eines Spielers nimmt sie mit
- T-0825k G2: Wo die Punkte liegen, ändert Claude über die Brücke nicht
- T-0825k G3: Ein Spieler hält höchstens fünf Räume offen, andere Spieler können weiter öffnen
- T-0825m: Eine kopierte Datei startet einen eigenen Spiele-Server mit eigenen Spielerdaten, eigenem www-Ordner, eigener index.html und eigenem Schlüssel; das Original bleibt unberührt
- T-0825m: Kopie, „Speichern unter“ und fremde Datei eines Spiele-Servers bekommen eine eigene Kennung; Verschieben und Wiederöffnen behalten sie
- T-0825n Gegenprobe: Kopie, „Speichern unter“ und fremde Datei bekommen weiter eine neue Kennung
- T-0825n: Claude ändert und speichert über die echte Brücke von einer anderen Seite aus: die Kennung bleibt
- T-0825n: Der Godot-Ordner von Pixel-Spiele hängt an Kennung und Datei, eine Kopie bekommt einen anderen
- T-0825n: Nach dem Autospeichern einer Änderung ohne Anzeige bleibt die Kennung
- T-0825n: Nach „Speichern unter“ zeigt Server & Container, dass die Dienste des Originals noch laufen; Daten löschen trifft nichts davon, Stoppen hält genau sie an
- T-0825n: Nach „Speichern unter“ zeigt der Spiele-Server, dass noch der Server des Originals läuft; Spieler löschen trifft nichts davon, Stoppen beendet ihn
- T-0825n: Ohne Anzeige geändert, gespeichert und wieder geöffnet: die Kennung bleibt
- T-0825n: Ohne Anzeige geändert, gespeichert, dann verschoben: die Kennung bleibt
