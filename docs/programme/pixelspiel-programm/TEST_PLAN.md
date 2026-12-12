# Pixel-Spiele – Testplan

Studio: Pixel-Spiele (STUDIO-PIXELGAME-01) · Bereich: 3D & Spiele · Seite: `pixelspiel-programm` · Stand: 0.9.142 (Stand 51ca3f0)

46 Tests sprechen dieses Programm an.

- Nachabnahme 0.9.141: Ein Ja zum Löschen trifft nie einen anderen Zettel, auch wenn die Person bei offener Karte die Liste ändert
- T-0824a ECHT: lokale KI (Ollama) – nur mit TRENDO_T0824A_ECHT
- T-0824a Einlesen: PNG und Tiled kommen dazu statt zu ersetzen, Herkunft ist Pflicht, Kaputtes ändert nichts; während die KI bedient, geht es nicht
- T-0824a Exporte: HTML, Godot-ZIP, Bilderbogen mit JSON
- T-0824a KI: Regel erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; KI sieht keine Bildpunkte und darf sonst nichts ändern; Claude kann nichts einlesen
- T-0824a Karte, Figuren, Regeln: Kacheln malen, Figur und Start setzen, Größe ändern, Figur und Regel einstellen – und das Spiel verhält sich danach so
- T-0824a Pixel-Spiele: Im Kinderprofil startet kein Godot, spielen im Studio geht
- T-0824a Pixel-Spiele: Knopfleiste aus → Regel, Bild, Level, Kachel, Figur, Ansichten und Spielen über das Menü
- T-0824a Pixel-Spiele: „In Godot spielen“ schreibt das Projekt und startet das gefundene Godot; fehlendes Godot, Startfehler, KI und Kinderprofil mit klarer Antwort
- T-0824a Spielen: Pfeiltaste und Controller-Ersatz bewegen die Figur, P hält an, Meldungen setzen das Spiel nicht zurück, Band bis zum Ziel, Esc zurück zur Karte
- T-0824a Zeichnen: Maus und Tastatur malen, Spiegel, Ebene, Einzelbild, Füllen, Aufnehmen, Farbe; jeder Strich ist ein Rückgängig-Schritt
- T-0824a „Ist es schaffbar?“: findet den Weg und spielt ihn vor; ohne Ziel sagt Trendo ehrlich, was das heißt; abbrechen geht
- T-0824k 1: eine Mixamo-Bewegung auf der Beispielfigur gibt kein Export einzeln aus, auch nicht umgewandelt oder nach Speichern und Laden
- T-0824k 22/23: .blend-Export zeigt Fortschritt und „Abbrechen“; ein zweiter Start legt keinen Ordner an; danach ist nichts übrig
- T-0824k 24: eine beschädigte FLAC-Datei wird abgelehnt, es bleibt keine Teildatei
- T-0824k 26: vor dem Browser-Export fragt Trendo nach Ort und Raumnamen; „Abbrechen“ schreibt nichts, „Ohne“ lässt sie weg, „Mit“ nimmt sie auf
- T-0824k 27: verschiedene Nordrichtungen der Geschosse: Trendo fragt, die Wahl gilt für alle und ist ein Rückgängig-Schritt
- T-0824k 28: lange Namen in der Pixel-Liste stehen gekürzt in einer Zeile mit Tooltip, gleich aussehende tragen eine Nummer
- T-0824k 29: der Stuhl steht auf vier Beinen, die Lehne sitzt zwischen zwei durchgehenden Pfosten
- T-0824k 2: Claude speichert und exportiert in den Spiele- und 3D-Studios; die fremde Datei wird nur mit Ja ersetzt, Exporte bekommen einen freien Namen
- T-0824k 2: die Mixamo-Sperre gilt auch für Claude, der Rundgang bleibt geschützt
- T-0824k 30: Zeichenwerkzeuge stehen nur in „Zeichnen“ und „Karte“, auch im Menü
- T-0824k 31: „Hinzufügen“ bei Mods zeigt einen Platzhalter; ohne weitere Mods steht dort, warum
- T-0824k 32: Platzhalter im KI-Feld und in Feldern hat in jedem Stil mindestens 4,5:1, auch mit Fokus
- T-0824k 3: Dokument oder Trendo schließen bricht den Blender-Lauf ab
- T-0824k 4: fertige Berechnungen holen die Person nicht auf ihre Seite zurück
- T-0824k 5: Seite verlassen beendet die Aufnahme und legt sie ins Dokument, in dem sie begann; die Höchstdauer beendet sie von selbst; Schließen schaltet das Mikrofon aus
- T-0824k 6: „Anhören“ endet beim Verlassen der Seite
- T-0824k 7: Einlesen läuft im Hintergrund und lässt sich abbrechen
- T-0824m 1 und 6: Claude startet und beendet keine Aufnahme; öffnet Claude eine andere Seite, endet sie und kommt ins Dokument
- T-0824m 1: Beim Verlassen der Seite ist das Mikrofon sofort aus und die Aufnahme liegt im Dokument, auch nach „Ton aus“, nach dem Schließen eines anderen Dokuments und nach einem Probelauf
- T-0824m 1: Dokument der Aufnahme zu oder Trendo zu schaltet das Mikrofon aus, auch nach „Ton aus“
- T-0824m 2: Was die Person tut, während Claude exportiert oder auf ihr Ja wartet, bleibt samt Rückgängig-Verlauf
- T-0824m 2: Wechselt die Person bei offener Karte das Dokument oder die Seite, führt Claude nichts aus; angefangener Text der Person bleibt
- T-0824m 3: Alle Exporte eines Dokuments liegen danach nebeneinander, keiner ersetzt einen anderen
- T-0824m 4: Der Speichern-Knopf fragt bei Claude wie das Werkzeug; eigene Dateien ohne Frage; die Antwort nennt keinen Pfad
- T-0824m 5 Gegenprobe: Herkunft, Lizenz, eingelesene Dateien und Notizen bleiben für Claude gesperrt, Einlesen und Mikrofon auch
- T-0824m 5: Claude legt in jedem der sechs Studios etwas an, ändert es, speichert und exportiert; das Ergebnis ist gültig und rückgängig zu machen
- T-0824m 5: Eine Mixamo-Angabe übersteht Umwandeln, Rückgängig und Auswahl durch Claude; die Kopie trägt sie mit, der Export bleibt gesperrt
- T-0824m 7: Nach dem Einlesen fragt Trendo, woher die Figur stammt; ohne Antwort kein Export, „Selbst gemacht“ gibt frei, „Mixamo“ sperrt und bleibt
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht
- T-0825i Pixel-Spiele ECHT im Browser (leeres Profil, 127.0.0.1): mit der Tastatur gespielt, Punkte gemeldet, Liste stimmt; ohne Server läuft das Spiel weiter
- T-0825i Pixel-Spiele: Ein Klick legt das Spiel unter eigenem Namen auf den laufenden Server, ersetzt nichts und legt dasselbe Spiel nicht doppelt ab; auch Claude darf es, bei einem fremden Server nicht
- T-0825i Pixel-Spiele: Ohne Bestenliste bleibt die HTML-Datei ohne Netz, mit ihr spricht sie nur mit dem eigenen Server; Prüfsumme und Spielcode bleiben gleich
- T-0825n: Der Godot-Ordner von Pixel-Spiele hängt an Kennung und Datei, eine Kopie bekommt einen anderen
