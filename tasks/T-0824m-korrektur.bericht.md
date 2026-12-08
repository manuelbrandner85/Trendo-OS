# T-0824m Zweite Korrekturrunde 3D & Spiele – Bericht

Zweig `claude/T-0824i-spiele`, Basis `3466498f5`. Nicht nach main, kein Release, kein Volltest.

| Nr. | Jetzt |
|---|---|
| 1 Mikrofon | Jeder Wechsel von `CurrentView` beendet die Aufnahme sofort und legt sie ins Dokument. Wechselt Claude die Seite, hört FFmpeg sofort auf, ins Dokument kommt sie nach Claudes Schritt. `_skUhr` läuft weiter, solange aufgenommen wird |
| 2 Eingaben | Die Rückfrage kommt vor dem überwachten Schritt, das Warten auf den Export danach. Gilt für `speichern`, `exportieren`, `klicken`, `feld_setzen`, `auswaehlen`, `befehl`. Im Schritt rechnet Trendo die Frage noch einmal: Hat sich das Ziel, die Seite oder das Dokument geändert, passiert nichts. Angefangener Text der Person wird vor Claudes Schritt übernommen. `KiStepGuarded`, `BridgeSnapshot` und `BridgeAfterStep` sind unverändert |
| 3 Exporte | Materialien, Figuren, Rundgang und Mods nutzen `SkEigeneNamen`. Gleichnamige Mods, Klänge und Spuren bekommen einen Teil ihrer Kennung. Die gemeinsame Hülle ist unverändert |
| 4 Speichern-Knopf | `prog-save`, `prog-save-now`, Menü, Spiegel, Hauptschritt und Plan-Weg fragen wie `speichern`. Antworten der sechs Studios nennen Datei und Ordner statt des Pfads |
| 5 Claude baut | `KiLocked` enthält nur noch die Felder der Person. `KiCheck` trennt: lokale KIs behalten ihre enge Prüfung, für Claude gilt eine eigene je Studio (`MainWindow.SpieleKi.cs`). Rundgang unverändert. Einlesen in Spiel-Sound und Brettspiele ist jetzt auch `NurPerson` |
| 6 `SkAufnehmen` | Prüft selbst mit `NurPersonSperre` |
| 7 Figur | Nach dem Einlesen steht dort „Woher stammt diese Figur?“. Ohne Angabe kein Export. Ersetzt den Knopf „Figur ist von Mixamo“ |
| 8 Renovier-Test | Je Eingabe zählt der kürzeste von fünf Läufen. 95 % unter 50 ms und alle Ergebnisprüfungen bleiben |

## Auslegung bei 4

„Eigene Datei“ heißt: von Claude in diesem Lauf angelegt oder vom automatischen Speichern für dieses Dokument in dieser Sitzung. Eine Datei, die die Person selbst gespeichert oder geöffnet hat, fragt jedes Mal. So verlangt es auch der Test aus T-0824k.

## Offen

- Das Werkzeug zum Erzeugen über kie.ai (`MainWindow.KieClaude.cs`) fragt und wartet bis zu 90 Sekunden weiter im überwachten Schritt. Eingaben der Person in geschützten Feldern können dort noch zurückgenommen werden. Nicht geändert, weil der Weg Geld kostet und nicht zum Auftrag gehört.
- Auch sonst zählt eine Eingabe in den Millisekunden, in denen Claudes Schritt selbst läuft, noch zu diesem Schritt.
- Löscht Claude etwas mit Herkunft oder Lizenz (eingelesene Bewegung, Aufnahme), holt nur die Person es mit „Rückgängig“ zurück.
- Herkunft vergleicht Trendo je Schritt. Löscht Claude eine Bewegung und schreibt ihre Haltungen später neu, fällt das nicht auf.
- Ein Bildschirmfoto für Claude (`bild_ansehen`) zeigt die Meldung, die gerade auf der Seite steht. Nach dem Speichern durch die Person oder einem Export über den Knopf steht dort der volle Pfad.
- Figuren, die vor dieser Runde eingelesen wurden, brauchen vor dem nächsten Export einmal die Herkunft.

## Rot auf der Basis

`reports/T-0824m/rot/app.txt`: 35 von 44. Grün waren Schließen (2), die Exporte der drei Studios, die schon eigene Namen hatten (3), und vier der sechs Gegenproben (4).
Punkt 8 ließ sich nicht rot zeigen: Auch der alte Test bestand unter künstlicher Last (höchstens 60 Rechenprozesse).

## Tests

Rohlogs in `reports/T-0824m/logs/`. Gelaufen nach der letzten Codeänderung.

- Release-Build: 0 Fehler
- Kern: 423 bestanden, 6 übersprungen, 0 Fehler
- App: 764 Tests, 757 bestanden, 7 übersprungen, 0 Fehler (Klassen in `app-klassen.txt`)
- Übersprungen sind Echtläufe, die eine eigene Umgebung brauchen
- Ansicht „Figur“ mit `tools/Trendo.Render` angesehen. Kein echtes Mikrofon, kein Blender, kein echter Claude-Lauf
