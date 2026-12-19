# Spiel-Sound & Musik – Testergebnisse

Studio: Spiel-Sound & Musik (STUDIO-GAMEAUDIO-01) · Bereich: 3D & Spiele · Seite: `spielklang-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 39 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Nachabnahme 0.9.141: Ein Ja zum Löschen trifft nie einen anderen Zettel, auch wenn die Person bei offener Karte die Liste ändert | ✓ bestanden |
| T-0824c (STUDIO-GAMEAUDIO-01) ECHT: lokale KI (Ollama) legt Schritte an (nur mit TRENDO_T0824C_ECHT) | übersprungen |
| T-0824c STUDIO-GAMEAUDIO-01 Adapter: 4 Takte bei 120 Schlägen je Minute sind 8,000 Sekunden oder 352.800 Samples; unmögliches Tempo wird abgelehnt | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Dateien: alle Exporte vom Klick bis zur Datei; Aufnahme ohne Lizenz sperrt das Paket, mit Lizenz steht sie in lizenzen.csv; MIDI hin und zurück; Mikrofon-Ersatz wird ein Klang, KI darf nicht aufnehmen | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 KI „klang.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Notiz geht nicht an die KI; auch mit Befehlsnamen als Art | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 KiCheck: nur neue erzeugte Klänge und Ereignisse; Änderungen, Löschen und Aufnahmen abgelehnt; Notiz, Pfade und Urheber fehlen in der KI-Sicht | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Klang: erster Schritt, Regler per Taste ist ein Rückgängig-Schritt, Würfeln ändert die Samples, Liste mit Pfeiltasten, Anhören liefert genau die gerechneten Samples; falsche Saat ändert nichts | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Menüleiste: Knopfleiste aus → jede Klangart, Varianten, Ereignis, Musik und alle Ansichten über das Menü; goldener Hauptschritt ist der nächste Schritt | ✓ bestanden |
| T-0824c STUDIO-GAMEAUDIO-01 Musik: Klick und Ziehen im Raster, Pfeile und Enter, kürzere Takte melden verlorene Noten; Probelauf live mit Lage-Regler und Ereignis; Durchrechnen zeigt Lautheit und Protokoll | ✓ bestanden |
| T-0824c Vorschläge beider Studios haben mindestens 8 Wörter und gehen damit an die KI statt in Rückfragen | ✓ bestanden |
| T-0824i KI-Sichten der sieben Studios: keine Namen und Texte aus eingelesenen Dateien; Figur bleibt über ihre Nummer ansprechbar; Rundgang gilt als private Seite | ✓ bestanden |
| T-0824i Pixel-Spiele: Klänge aus „Spiel-Sound & Musik“ und aus der Paketdatei, ein Rückgängig-Schritt, kaputtes Paket ändert nichts, während die KI bedient geht nichts, Export trägt Ton und Lizenz | ✓ bestanden |
| T-0824k 1: eine Mixamo-Bewegung auf der Beispielfigur gibt kein Export einzeln aus, auch nicht umgewandelt oder nach Speichern und Laden | ✓ bestanden |
| T-0824k 22/23: .blend-Export zeigt Fortschritt und „Abbrechen“; ein zweiter Start legt keinen Ordner an; danach ist nichts übrig | ✓ bestanden |
| T-0824k 24: eine beschädigte FLAC-Datei wird abgelehnt, es bleibt keine Teildatei | ✓ bestanden |
| T-0824k 26: vor dem Browser-Export fragt Trendo nach Ort und Raumnamen; „Abbrechen“ schreibt nichts, „Ohne“ lässt sie weg, „Mit“ nimmt sie auf | ✓ bestanden |
| T-0824k 27: verschiedene Nordrichtungen der Geschosse: Trendo fragt, die Wahl gilt für alle und ist ein Rückgängig-Schritt | ✓ bestanden |
| T-0824k 28: lange Namen in der Pixel-Liste stehen gekürzt in einer Zeile mit Tooltip, gleich aussehende tragen eine Nummer | ✓ bestanden |
| T-0824k 29: der Stuhl steht auf vier Beinen, die Lehne sitzt zwischen zwei durchgehenden Pfosten | ✓ bestanden |
| T-0824k 2: Claude speichert und exportiert in den Spiele- und 3D-Studios; die fremde Datei wird nur mit Ja ersetzt, Exporte bekommen einen freien Namen | ✓ bestanden |
| T-0824k 2: die Mixamo-Sperre gilt auch für Claude, der Rundgang bleibt geschützt | ✓ bestanden |
| T-0824k 30: Zeichenwerkzeuge stehen nur in „Zeichnen“ und „Karte“, auch im Menü | ✓ bestanden |
| T-0824k 31: „Hinzufügen“ bei Mods zeigt einen Platzhalter; ohne weitere Mods steht dort, warum | ✓ bestanden |
| T-0824k 32: Platzhalter im KI-Feld und in Feldern hat in jedem Stil mindestens 4,5:1, auch mit Fokus | ✓ bestanden |
| T-0824k 3: Dokument oder Trendo schließen bricht den Blender-Lauf ab | ✓ bestanden |
| T-0824k 4: fertige Berechnungen holen die Person nicht auf ihre Seite zurück | ✓ bestanden |
| T-0824k 5: Seite verlassen beendet die Aufnahme und legt sie ins Dokument, in dem sie begann; die Höchstdauer beendet sie von selbst; Schließen schaltet das Mikrofon aus | ✓ bestanden |
| T-0824k 6: „Anhören“ endet beim Verlassen der Seite | ✓ bestanden |
| T-0824k 7: Einlesen läuft im Hintergrund und lässt sich abbrechen | ✓ bestanden |
| T-0824m 1 und 6: Claude startet und beendet keine Aufnahme; öffnet Claude eine andere Seite, endet sie und kommt ins Dokument | ✓ bestanden |
| T-0824m 1: Beim Verlassen der Seite ist das Mikrofon sofort aus und die Aufnahme liegt im Dokument, auch nach „Ton aus“, nach dem Schließen eines anderen Dokuments und nach einem Probelauf | ✓ bestanden |
| T-0824m 1: Dokument der Aufnahme zu oder Trendo zu schaltet das Mikrofon aus, auch nach „Ton aus“ | ✓ bestanden |
| T-0824m 2: Was die Person tut, während Claude exportiert oder auf ihr Ja wartet, bleibt samt Rückgängig-Verlauf | ✓ bestanden |
| T-0824m 2: Wechselt die Person bei offener Karte das Dokument oder die Seite, führt Claude nichts aus; angefangener Text der Person bleibt | ✓ bestanden |
| T-0824m 3: Alle Exporte eines Dokuments liegen danach nebeneinander, keiner ersetzt einen anderen | ✓ bestanden |
| T-0824m 4: Der Speichern-Knopf fragt bei Claude wie das Werkzeug; eigene Dateien ohne Frage; die Antwort nennt keinen Pfad | ✓ bestanden |
| T-0824m 5 Gegenprobe: Herkunft, Lizenz, eingelesene Dateien und Notizen bleiben für Claude gesperrt, Einlesen und Mikrofon auch | ✓ bestanden |
| T-0824m 5: Claude legt in jedem der sechs Studios etwas an, ändert es, speichert und exportiert; das Ergebnis ist gültig und rückgängig zu machen | ✓ bestanden |
| T-0824m 5: Eine Mixamo-Angabe übersteht Umwandeln, Rückgängig und Auswahl durch Claude; die Kopie trägt sie mit, der Export bleibt gesperrt | ✓ bestanden |
| T-0824m 7: Nach dem Einlesen fragt Trendo, woher die Figur stammt; ohne Antwort kein Export, „Selbst gemacht“ gibt frei, „Mixamo“ sperrt und bleibt | ✓ bestanden |
