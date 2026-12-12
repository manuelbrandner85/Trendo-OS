# Mods für eigene Spiele – Testplan

Studio: Mods für eigene Spiele (STUDIO-MODS-01) · Bereich: 3D & Spiele · Seite: `mods-programm` · Stand: 0.9.142 (Stand 51ca3f0)

37 Tests sprechen dieses Programm an.

- Nachabnahme 0.9.141: Ein Ja zum Löschen trifft nie einen anderen Zettel, auch wenn die Person bei offener Karte die Liste ändert
- T-0824a Mods-KI: ändert genau einen Wert im Mod nach „Ja, behalten“, ein Rückgängig-Schritt; Löschen, neue Mods und das Original sind geschützt
- T-0824a Mods: Browserspiel aus „Spiele bauen“ wählen, Level in der Arbeitskopie umbauen, mit Mod spielen, ZIP bauen; Original bleibt, Engine-Spiel ehrlich abgelehnt
- T-0824a Mods: Knopfleiste aus → anlegen, schalten, ordnen, löschen, Arbeitskopie, übernehmen, Ansichten und Spielen über das Menü
- T-0824a Mods: Paket einlesen nur durch die Person, kommt ausgeschaltet, vorhandener Mod erst nach Ja ersetzt, feindliches Paket ändert nichts, PNG braucht Lizenz
- T-0824a Mods: eigenes Pixel-Spiel wählen, Wert und Figur ändern, Arbeitskopie umbauen, übernehmen, vergleichen, spielen, exportieren; das Original bleibt bytegleich
- T-0824a Mods: Überschneidung zeigen, Gewinner wählen, ausschalten, Abhängigkeit; Name und Beschreibung bleiben beim Ansichtswechsel
- T-0824i KI-Sichten der sieben Studios: keine Namen und Texte aus eingelesenen Dateien; Figur bleibt über ihre Nummer ansprechbar; Rundgang gilt als private Seite
- T-0824i Pixel-Spiele: neues Spiel klingt sofort; Ereignis stumm oder mit anderem Klang; „Ton aus“ per Knopf und M, ohne dass das Spiel neu anfängt; Mods klingen mit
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
