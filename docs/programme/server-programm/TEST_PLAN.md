# Server & Container – Testplan

Studio: Server & Container (STUDIO-SERVER-01) · Bereich: Entwickeln · Seite: `server-programm` · Stand: 0.9.142 (Stand f817b6a)

9 Tests sprechen dieses Programm an.

- T-0825c ECHT: lokale KI in „Server & Container“
- T-0825c Server Gegenprobe: Notiz, Herkunft, offene Ports, Einlesen, Starten und Löschen bleiben für Claude gesperrt
- T-0825c Server: Alle Exporte entstehen nacheinander, jede Datei bleibt, kein Passwort steht darin
- T-0825c Server: Claude legt über die echte Brücke einen Dienst an, ändert ihn, speichert und exportiert
- T-0825c Server: Die lokale KI legt Dienste erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI
- T-0825c Server: Einlesen ersetzt keinen Plan, legt Passwörter getrennt ab und startet nichts; kaputte Dateien ändern nichts
- T-0825c Server: Pläne von der Platte warnen bis zum ersten Start, auch nach Wiederherstellen; ein Ja gilt nur für den gezeigten Plan; Werte vom PC werden genannt
- T-0825c Server: Starten, Protokoll, Stoppen und Löschen laufen erst nach Ja; Daten bleiben ohne eigenes Ja (Ersatz für Docker)
- T-0825c Server: Über die Menüleiste anlegen, verbinden, bearbeiten, prüfen und beheben; die Tastatur bedient den Plan
