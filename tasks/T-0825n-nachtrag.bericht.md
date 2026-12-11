# T-0825n: Nachtrag zur Korrekturrunde „Entwickeln“ (Ziel 0.9.142)

Zweig `claude/T-0825i-entwickeln`, Basis `33e2b73ee`. Die Abnahme hatte `33e2b73ee` blockiert.

## Blocker: eigene Server-Dokumente galten nach Speichern ohne Anzeige als Kopie

Behoben in `MainWindow.Kennung.cs`.

- Ob die Kennung einem Dokument gehört, hängt nicht mehr nur am angezeigten Inhalt. Beim Speichern setzt Trendo ein Merkmal in die Begleitdaten des Dokuments (`meta.trendoEigen`). Das Merkmal ist ein HMAC-SHA256 über Studio, Kennung und Inhalt. Der Schlüssel dafür liegt nur im Geheimnis-Speicher dieses PCs.
- Alle Speicherwege laufen über `DocSave`, und dort wird das Merkmal gesetzt. Das gilt für Strg+S, `ProgramSave`, Autospeichern, Speichern durch Claude über die Brücke, Konfliktauflösung und das Speichern nach „Version wiederherstellen“.
- Ein eigenes Dokument bleibt beim Wiederöffnen und beim Verschieben eigen, auch wenn der gespeicherte Stand nie angezeigt wurde.
- Weiterhin eine neue Kennung bekommen: eine Kopie der Datei, „Speichern unter“, eine fremde Datei und eine außerhalb von Trendo geänderte Datei. Bei den letzten beiden passt das Merkmal nicht mehr zum Inhalt.
- Dabei behoben: Ein eigenes Entwickeln-Projekt galt nach Speichern ohne Anzeige beim Wiederöffnen als „kommt nicht von diesem PC“. Speichern merkt jetzt auch den Stand des Projekts, aber nur, wenn das Dokument im Speicher schon als eigenes gilt.
- `KennungEigen` nutzen nur „Server & Container“ und „Spiele-Server“. Beide sind behandelt.

## Kennung wechselt, während der Server des Originals läuft

- **Spiele-Server:** `GsServer` gilt nur noch für einen Server mit der aktuellen Kennung. `GsAltLaeuft` erkennt den Server des Originals. Das Studio zeigt dann die Karte „Hier läuft noch der Server des Originals“ mit dem Knopf „Server des Originals stoppen“. „Spieler löschen“, Auskunft und „Spielen“ treffen in dieser Lage nichts vom Original. Ein neuer Start ist erst nach dem Stoppen möglich.
- **Server & Container:** Hat das Original Dienste gestartet, zeigt das Studio die Karte „Die Dienste des Originals können noch laufen“ mit dem Knopf „Dienste des Originals stoppen“. Der Knopf hält genau das Projekt des Originals an, die Daten bleiben erhalten. „Entfernen“ und „Daten löschen“ arbeiten nur mit dem eigenen Projekt.

## Pixel-Spiele

Der Godot-Ordner wird jetzt in einer eigenen Methode berechnet (`PgGodotOrdner`). Ein Test prüft nur den Pfad.

## Brücke (`ClaudeBridge.cs:229-232`)

Nach dem Fix muss dort nicht neu gezeichnet werden, weil das Speichern das Merkmal selbst setzt. Der Brückentest ist auf `33e2b73ee` allerdings grün: `dokument_setzen` holt die Programmseite nach vorn und zeichnet sie, bevor gespeichert wird. Der Test zeigt also, dass der Weg über die Brücke funktioniert. Den Fehler auf der Basis weist er nicht nach.

## Tests (`tests/Trendo.App.Tests/T0825nKennungUiTests.cs`, jeweils für beide Studios)

- `Ohne_Anzeige`: ändern ohne Anzeige, speichern, wieder öffnen. Prüft Kennung und Vertrauen, dazu eine zweite Runde ohne Neuzeichnen.
- `Verschoben`: dasselbe, danach wird die Datei verschoben.
- `Autospeichern`: Änderung ohne Anzeige, gespeichert über `ProgramAutoSave`.
- `Bruecke`: echte Brücke mit `dokument_setzen` und `speichern`, Startseite vorne.
- `Gegenprobe`: Kopie, „Speichern unter“ und fremde Datei mit dem Merkmal der eigenen Datei.
- `Alter_Spielserver`, `Alter_Server`: Hinweiskarte, Löschen trifft nichts vom Original, Stoppen hält genau den Server des Originals an. Für Docker läuft der Ersatz.
- `Godot_Ordner`: Eine Kopie bekommt einen anderen Ordner.

Rot-Nachweis auf `33e2b73ee`: `reports/T-0825n/rot/T0825nKennung_Ui-basis.txt`.
- 8 von 10 Tests sind rot: Ohne_Anzeige, Verschoben, Autospeichern und Gegenprobe, je für beide Studios. Die Gegenprobe ist dort am Teilschritt „Original behält die Kennung“ rot.
- Die Brückentests sind auf der Basis grün (siehe oben).
- Die drei Tests für neue Funktionen lassen sich auf der Basis nicht übersetzen.

Der Prüftest der Abnahme (`ZzAbnahme142`, 5 Fälle) ist auf dem neuen Stand grün. Er ist nicht im Repo.

## Läufe

- App, gezielt: 137 gesamt, 0 rot, 2 übersprungen (Ollama). Filter: T0825k, T0825m, T0825n, Spielserver, Server_Ui, ProgramShell, T0813ExportZiele, T0825iEntwickeln, Pixel, Sys11, ClaudeBridge_Ui, ProgramCrash, EinfachBedienen. Protokoll: `reports/T-0825n/logs/gezielt.txt`.
- Kern (T0825|T0808|T0813|Spielserver|Server): 338 gesamt, 331 grün, 7 übersprungen.
- Release-Bau: 0 Fehler.
- Datenschutz: 0 Treffer.

## Reste

- Ältere Dateien ohne Merkmal: Sie gelten weiter als eigen, wenn ihr Stand bekannt ist. Ab dem nächsten Speichern tragen sie das Merkmal.
- Wer eine Datei kopiert und danach das Original löscht, hat für Trendo eine verschobene Datei. Die Kopie behält dann die Kennung. Das ist gewollt.
- Kein Volltest, wie verlangt.
