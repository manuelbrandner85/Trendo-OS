# T-0825m: Nachtrag zur Korrekturrunde „Entwickeln“ (Ziel 0.9.142)

Zweig `claude/T-0825i-entwickeln`, Basis `ecac08fb4`. Die Abnahme hatte `ecac08fb4` blockiert.

## Blocker: Kopien des Spiele-Servers

Behoben. Die Prüfung aus „Server & Container“ ist jetzt eine gemeinsame Methode (`MainWindow.Kennung.cs`). Beide Studios nutzen sie.

- Bekommen eine neue Kennung: eine Kopie der Datei, „Speichern unter“, „Als Kopie weiterarbeiten“ bei einer gesperrten Datei, eine Kopie aus einem Speicherkonflikt und eine fremde Datei mit bekannter Kennung, aber unbekanntem Inhalt.
- Behalten ihre Kennung: Verschieben und Wiederöffnen.
- An der Kennung hängen beim Spiele-Server der Ordner mit Spielerdaten, `www` mit `index.html` und `spielserver.js` und der Schlüssel `spielserver-<Kennung>`. Eine Kopie bekommt alles neu. Das Original bleibt, wie es ist.
- Die Liste, welche Datei zu welcher Kennung gehört, liegt in `entwickeln/spielserver-projekte.json`. Ältere Spiele-Server-Dateien stehen noch nicht darin. Sie behalten beim ersten Öffnen ihre Kennung.
- „Pixel-Spiele“ legt ein Spiel jetzt auf dem Server ab, der wirklich läuft. Vorher konnte die Kennung im Dokument inzwischen eine andere sein.

Die anderen neuen Studios habe ich durchgesehen.

- Pixel-Spiele: Der Godot-Spielordner hing nur an der Kennung des Spiels. Das ist behoben: Er hängt jetzt an Kennung und Datei, sodass eine Kopie ihren eigenen Ordner bekommt.
- Desktop-Programme: Die Kennung ist der Name des erzeugten Programms, und davon hängt `%LOCALAPPDATA%\<Kennung>-daten` ab. Das ist gewollt, Trendo selbst legt daran nichts ab. Wer die Kennung ändert, bekommt schon heute eine Warnung.
- Installer und Add-ons: Die Kennung ist die Programm- bzw. Paketkennung des Ergebnisses. Trendo legt daran keine Daten ab.
- Chatbot, Doku, Geräte-Apps, Browser-Erweiterungen: Sie legen nichts an einer Kennung ab. Gebaut wird in Zwischenordnern, gespeichert unter freien Namen.

Tests:
- `T0825mKennung_Ui.Kopie`: Kopie, „Speichern unter“, Verschieben, Wiederöffnen und fremde Datei.
- `T0825mKennung_Ui.Getrennt`: Spielerdaten, `www`, `index.html` und Schlüssel sind getrennt, auch wenn beide Server zugleich laufen.
- Auf `ecac08fb4` sind beide rot: `reports/T-0825m/rot/kennung.txt`.

## Kleine Punkte

1. Im Neuerungen-Entwurf steht jetzt „… erst, wenn du selbst zustimmst“. Den Satz im Programmkopf „das andere Dokument bleibt unverändert“ habe ich geprüft. Er stimmt jetzt auch beim Server und beim Spiele-Server, weil die Kopie eine eigene Kennung bekommt.
2. `MainWindow.Sys11.cs`: Integrationstest- und Selbsttest-Bericht nutzen `ExportFrei`.
3. `Fensterlauf.cs`: Die Datei `daten-zweites-fenster-…` wird mit `CreateNew` angelegt. Gibt es den Namen schon, auch aus derselben Sekunde, kommt „-2“, „-3“ … dazu. Es wird nichts ersetzt. Test: `T0825kDesktop_Ui.Zweimal_gleiche_Sekunde`, auf `ecac08fb4` rot: `reports/T-0825m/rot/zweites-fenster.txt`.

## Tests

Gezielte Läufe auf `a5ab88c2b`, dem Stand nach der letzten Codeänderung. Protokolle in `reports/T-0825m/logs/`.

| Lauf | Gesamt | Grün | Rot | Übersprungen |
|---|---|---|---|---|
| App (`app.txt`): alle T0825k-Klassen, T0825m, Server, Spiele-Server, ProgramShell, T0813ExportZiele, T0825iEntwickeln, Pixel, Sys11 | 100 | 98 | 0 | 2 |
| Kern (`kern.txt`): T0825, T0808, T0813, Server, Spiele-Server | 338 | 331 | 0 | 7 |
| Release-Bau der App (`build-release.txt`) | | | 0 Fehler | |

Übersprungen sind nur Echtläufe, die eine Umgebungsvariable brauchen: lokale KI mit Ollama, im Kern dazu Godot, Edge und Messungen.

## Reste

- Läuft ein Spiele-Server und speichert man sein Dokument unter neuem Namen, bedient der laufende Server bis zum Stoppen weiter die Daten des Originals. Danach startet die neue Datei mit eigener Kennung.
- Für den Godot-Ordner von „Pixel-Spiele“ gibt es keinen eigenen Test, weil dafür Godot gestartet werden müsste.
