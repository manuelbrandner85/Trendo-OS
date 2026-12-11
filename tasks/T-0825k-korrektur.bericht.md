# T-0825k: Korrekturrunde „Entwickeln“ (Ziel 0.9.142)

Zweig `claude/T-0825i-entwickeln`, Basis `376b159da`. Alle Befunde trafen zu, außer wo es unten anders steht.

## A. Sicherheit

| Punkt | Ergebnis |
|---|---|
| S1 | Behoben. Die Kennung steckt im Compose-Projektnamen. Vor Start, Stopp und Löschen prüft Trendo, dass die Container aus dem eigenen Projektordner stammen, sonst passiert nichts. Kopien und fremde Dateien bekommen eine eigene Kennung. Claude stoppt nur, was dieser Plan gestartet hat |
| S2 | Behoben. Frage und Abdruck kommen aus der wirksamen Datei und nennen die echten Speicher. Speicher mit eigenem Namen oder von außerhalb werden nie mitgelöscht. Eine von Hand geänderte `compose.yaml` stoppt den Vorgang |
| S3 | Behoben. Jeder Ordner außerhalb des Projekts ist ein schwerer Fund und steht mit Pfad und Schreibrecht in der Startfrage |
| S4 | Behoben, auch für `post_start` und `pre_stop` |
| G1 bis G3 | Behoben, siehe B3 und B4; Räume je Spieler sind begrenzt |
| A1 | Behoben in Studio, erzeugtem Programm und Geräte-Apps (C#, JavaScript, Kotlin). Die Prüfung meldet Kreise |
| R1, K2, K4, K5, D1, P1, T1 | Behoben |
| P2 | Durchgesehen. Gefunden und behoben: ICO mit riesigen inneren Maßen. `MainActivity.kt` nur gelesen, nicht gebaut |

### Neue Nutzerentscheidung vom 08.12.2026: Claude darf den ersten Start

Vom Auftraggeber während der Arbeit gemeldet. Umgesetzt:

- Claude startet eigene Server-Pläne auch beim ersten Mal und nach Änderungen.
- Claude lädt beim ersten Android-Bau Gradle und die Bauteile selbst. Die Meldung nennt, was geladen wird. Darunter steht die laufende Zeile, daneben „Abbrechen“.
- Fremder Plan, eigene YAML-Angaben, Port ins Netz, Ordner oder Speicher von außerhalb, Werte dieses PCs und jeder andere schwere Fund: Trendo zeigt der Person die Startfrage mit dem Grund. Bis zur Antwort startet und stoppt Claude dort nichts. Die Karte kann Claude nicht selbst bestätigen und eine offene Frage nicht austauschen.
- Geheime Werte, Löschen, „Projekt vertrauen“, Lizenz des Android-SDK und Installieren bleiben bei der Person. Fehlt die SDK-Lizenz, sagt Trendo, wo man sie annimmt.
- Fremde Android-Projekte lehnt Trendo für Claude weiter ab, ohne Karte.
- Getestet über die echte Brücke mit Ersatz für Docker und Gradle. Nichts wurde heruntergeladen.

## B. Fachlogik

| Punkt | Ergebnis |
|---|---|
| 1, 2 | Behoben. Eine nicht gelesene Datei wird nie überschrieben, eine beschädigte kommt beiseite. Nur eine Instanz |
| 3, 4 | Behoben. Eigene `index.html` bleibt, eine geänderte `spielserver.js` kommt beiseite. Punkte unbekannter Listen bleiben |
| 5, 7, 15 | Behoben in C#, Python und Rust mit Vergleichstest |
| 6 | Behoben. Passt die Meldung nicht, steht sie in einer eigenen Zeile unter dem Kopf |
| 8 bis 11 | Behoben |
| 12 | Behoben, zurücknehmbar, mit Warnung vor dem nächsten Lauf |
| 13 | Behoben, C# und JavaScript gleich. In freien Textfragen zählt ein einzelnes Wort wie „Mensch“ als Antwort, erst ein Satz mit „sprechen“ führt weiter |
| 14 | Behoben. Der Abgleich zeichnet den Fortschritt höchstens dreimal je Sekunde, vorher je Datei |
| 16 | Behoben. Ein zweiter Anlauf nur bei einem Absturz, und das steht im Bericht. Fehler im Projekt werden nie wiederholt |
| 17 | Behoben in rund 30 Programmen |

Nicht nummeriert, weil ein Programm diese Dateien selbst pflegt: Mahnungs-Entwürfe, Beispielbilder, Schnittdateien der Näh-Abläufe, Namensnennungen neben Medien, Untertitel-Sprachfassung neben der Quelle. Der Prüfbericht in `MainWindow.Sys11.cs` ist dazu nicht geprüft.

## C. Sichtprüfung

1. Gewählte Zeilen haben eine ruhige Fläche mit goldenem Rand, in allen vier Stilen mindestens 4,5:1.
2. Acht Studios füllen die Höhe, die Statuszeile steht unten. Auch „Dokumentation schreiben“ ist umgestellt. Mit eingeschalteter Knopfleiste rollt die Leiste im kleinen Fenster, in jedem Studio, sonst läge die Arbeitsfläche unter dem Rand.
3. Pläne sind beim Öffnen ganz zu sehen. Linien laufen um Kästen herum, geprüft an Beispielen und 60 Zufallsplänen. Überlappen sich Kästen oder ist der Plan sehr groß, bleibt die gerade Linie.
4. Kein Platzhalter wiederholt die Beschriftung.
5. Der Haken ist da.
6. Traf nur zum Teil zu: Bedienknöpfe gab es auf Touch-Geräten schon, das Bild entstand ohne Touch. Neu sind passende Größen ab 320 px und „Pause“. In Edge mit Touch-Emulation gemessen.
7. Der Doppelpunkt hat eine Lücke.

Folge von Punkt 2: In diesen acht Studios fehlen die Band-Einträge „Team“ und freie KIs, wie bei den anderen Programmen in voller Höhe.

## D. Neuerungen-Entwurf

Alle fünf beanstandeten Sätze berichtigt, dazu der KI-Absatz.

## Rot-Nachweise auf der Basis

`reports/T-0825k/rot/`: Server 28 von 30 (Kern) und 5 von 5 (App), Spiele-Server 7 von 7, Desktop 7 von 11 und 6 von 6, dazu der Absturz, Geräte 6 von 6, Prüfungen 6 von 13 und 3 von 3, Kommandozeile 4 von 4, Reste 9 von 16 und 12 von 13, Sicht 20 von 22. Die übrigen sind Gegenproben, die schon vorher stimmten. Für `b-reste-kern` ist die neue Absturz-Erkennung von Godot auf der Basis durch „nie erkannt“ ersetzt, weil es sie dort nicht gibt.
Ohne eigenes Rot-Protokoll: die Touch-Messung zu C6 und die neue Regel für Claude. Deren alte Tests verlangten das Gegenteil.

## Tests

Gezielte Läufe nach der letzten Codeänderung (Programmstand `31050be0c`, danach nur noch ein Test angepasst). Protokolle in `reports/T-0825k/logs/`.

| Lauf | Gesamt | Grün | Rot | Übersprungen |
|---|---|---|---|---|
| Kern (`kern.txt`, mit echtem Godot 4.7.1 und Edge) | 1670 | 1659 | 0 | 11 |
| App 1: T-0808 bis T-0825 (`app-1.txt`, auf `c6ed886de`) | 559 | 540 | 0 | 19 |
| App 2: Rechte, Menüs, Einfach, Studios mit geänderten Exporten (`app-2.txt`) | 623 | 616 | 0 | 7 |
| App 3: Spiele, Programmhülle, Büro (`app-3.txt`) | 183 | 183 | 0 | 0 |
| Release-Bau der App (`build-release.txt`) | | | 0 Fehler | |

Übersprungen sind nur Echtläufe und Messungen, die eine Umgebungsvariable brauchen: lokale KI mit Ollama, echter Gradle-Bau, arduino-cli, PubChem, Ablagen, Systemlesen. Der Grund steht je Test im Protokoll.

Im ersten Schlusslauf waren vier Tests rot, alle behoben:
- Zwei Klicktests trafen den Knopf nicht. In „Pixel-Spiele“ blieb mit Knopfleiste nur 39 px Arbeitsfläche, jetzt rollt die Knopfleiste in jedem Studio. In der Kommandozeile rollte die äußere Fläche bei verschachtelten Listen zu kurz, jetzt rollt sie nach dem Anordnen nach.
- Godot über die Oberfläche: Die echte Engine stürzte beim Import einmal ab, der zweite Anlauf ging. Der Test zählt den zweiten Anlauf jetzt mit.
- SPEC-04 suchte den sichtbaren Seitentitel. Der ist seit T-0816b absichtlich ausgeblendet, das war schon auf der Basis rot.
- Danach erwartete der Abbrechen-Test im Fenster 820×460 den Knopf im Kopf. Weil die Knopfleiste rollt, passt dort jetzt das eigene „Abbrechen“. Der Kopf-Knopf wird bei 700×420 weiter geprüft.

## Bilder

`reports/T-0825k/bilder/`, 22 Bilder, alle angesehen, Prüfsummen in `SHA256SUMS`. Tests zeichnen mit `TRENDO_TEST_BILDER=1` echt.

## Reste

- Kopierte Spiele-Server-Dokumente teilen sich weiter eine Kennung.
- Die Sperre gegen zwei Instanzen ist nicht mit zwei echten Prozessen getestet.
- Server & Container ist weiter nur mit dem Docker-Ersatz geprüft, das Android-Projekt ohne SDK nicht gebaut.
- Mit „seite_lesen“ und „bild_ansehen“ kann Claude sichtbare Titel und Texte eingelesener Dokumentation sehen. Das Studio steht nicht in `ClaudeSensitivePages`, der Rechtekern blieb unverändert.
- Sehr große Zahlen wie 8999999999,12 druckt die Kommandozeile ungenau, wie vorher.
- Bei sehr vielen Umbenennungen liest der Abgleich den Ordner je Datei neu. Das läuft im Hintergrund und lässt sich abbrechen.
