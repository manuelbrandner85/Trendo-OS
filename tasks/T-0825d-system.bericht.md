# T-0825d Exporte, Dateiabgleich, Sicherung, Meldungsfeld – Bericht

Zweig `claude/T-0825d-system`, Basis main `f817b6a02`. Nicht nach main, kein Release, kein Volltest.

| Nr. | Jetzt |
|---|---|
| 1 Export | Ein belegter Name wird „Name (2)“, „Name (3)“. Mehrere Dateien (OBJ und MTL) bekommen dieselbe Nummer, der Verweis in der OBJ stimmt. Geschrieben wird erst in einen Zwischenordner neben dem Ziel, dann ohne Überschreiben verschoben. Ein Abbruch hinterlässt deshalb keine Teildatei. Die Meldung nennt die wirklich geschriebene Datei |
| 1 Claude | Der Export-Knopf fragt nicht mehr wegen Ersetzens, denn es wird nichts ersetzt. Geprüft wird der tatsächliche Zielname. Alle anderen Rückfragen und der Rechtekern sind unverändert |
| 2 Abgleich | Eindeutig Verschobenes (gleiche Größe, gleiche SHA-256, genau ein Gegenstück) wird auf der anderen Seite nur verschoben. Der Plan zeigt „von … nach …“. „Verschieben zurücknehmen“ bringt es an den alten Ort. Abschaltbar, Standard an |
| 3 Sicherung | Haken „Nur Geändertes neu speichern“, Standard aus. Jeder Stand ist für sich vollständig, weil Unverändertes als feste Verknüpfung (Hardlink) im neuen Stand liegt. Alte Stände bleiben lesbar. Neues wird nach dem Schreiben zurückgelesen |
| 4 Meldung | Passt die Meldung nicht zweizeilig in die Dokumentzeile, steht sie rechts neben den Menüs. Voller Text beim Zeigen und per Tabulator, Esc schließt |

## Unverändert erkannt: warum das sicher ist

Trendo überspringt das Lesen nur, wenn Größe, Änderungszeit, der Änderungsvermerk von Windows (NTFS ChangeTime) und die Dateinummer gleich sind. Der Vermerk ändert sich auch dann, wenn ein Programm die Änderungszeit zurückstellt. Gibt es keinen Vermerk oder ist die Datei jünger als 2 Sekunden, liest Trendo sie und vergleicht die Prüfsumme. „Alles lesen und prüfen“ liest jede Datei. Mitgenutzte Daten im Ziel werden spätestens nach 30 Tagen ganz geprüft.

## Messung

2 000 Dateien, 100 MB, nicht packbar, internes Laufwerk. Roh: `reports/T-0825d/messung-sicherung.md`.

| Format | zweiter Lauf bisher | nur Geändertes | mit „alles prüfen“ | neuer Platz bisher | nur Geändertes |
|---|---|---|---|---|---|
| Ordner | 2,1 s | 1,8 s | 2,7 s | 96 MB | 1,1 MB |
| ZIP | 3,0 s | 0,34 s | 0,81 s | 98 MB | 25 MB (erster Messlauf 0,1 MB) |
| ZIP verschlüsselt | 3,1 s | 0,37 s | 0,99 s | 98 MB | 0,1 MB |

Der Platz ist am freien Speicher des ganzen Laufwerks gemessen, auf dem gleichzeitig andere Arbeiten liefen. Daher wohl die 25 MB: Der Testfall `Nur_geaendertes` weist für ZIP nach, dass ein Lauf ohne Änderung keine Daten neu schreibt. Beim Format Ordner spart der Haken vor allem Platz, kaum Zeit. Der erste Lauf dauerte bei ZIP 3 % und verschlüsselt 23 % länger, weil das Geschriebene zurückgelesen wird. Bei Ordner lagen beide Messläufe einmal darüber (19 %) und einmal darunter (6 %).

## Exporte mit festem Ordner, einzeln geprüft

- Arduino: `Name_2\Name_2.ino`, weil Ordner und Datei gleich heißen müssen. Eine `arduino_secrets.h` mit Zugangsdaten bleibt im alten Ordner und muss in den neuen kopiert werden.
- Verkaufsseite (Webspace): `Titel (2)\index.html` mit `style.css`.
- Newsletter als HTML: Datei und Bilderordner bekommen dieselbe Nummer.
- DATEV: `EXTF_Buchungsstapel_2026 (2).csv`.
- Comic: `Storyboard (2)-01.png` und weitere Seiten.
- Die Warteschlange im Videoschnitt (`EditExportRun`) läuft nicht über diesen Weg und ist unverändert.
- Der Wächtertest hat 275 Exporte über den neuen Weg ausgeführt. 14 ließen sich im Test nicht ausführen, die sind im Code durchgesehen.

## Bewusst angepasste Tests

Alle erwarteten bisher, dass ein Export ersetzt oder vorher fragt:

- `T0813ExportZieleUiTests`: zusätzlicher dritter Lauf, verschärft
- `T0813ZustimmungLueckenUiTests`: `Program_export_never_replaces`
- `T0813Korrektur1UiTests`: `Kochbuch_export_never_replaces`, `Obj_mtl_export_never_replaces`, `Plan_export_never_replaces`
- `T0813Korrektur2UiTests`: `Film_pdf_keeps_persons_typ`, `Bildstudio_png_json_never_replaces`, `Plan_export_after_rename_never_replaces`
- `T0813Korrektur4UiTests`: `Plan_saveas_foreign_asks`
- `T0824mKorrekturUiTests`: `Eingaben_bleiben`, Fall „klicken“ nutzt jetzt `prog-save`
- `T0813SchreibWaechterTests`, `T0813ZustimmungAbdeckungTests`: neue Methoden- und Testnamen, eine neue Zeile für `fs-um-yes`
- `T0815EinzelaktionenTests`: 116 auf 117 Aktionen, 46 auf 47 neue, 111 auf 112 mit Test
- `Daten/einfach-vorher-ausgeblendet.txt`: eine Zeile für `fs-f-verschieben`, neben den übrigen Haken dieser Spalte

## Rot-Nachweise

Je Nachweis ist eine Stelle im fertigen Code absichtlich zurückgebaut. Logs in `reports/T-0825d/logs/`.

| Rückbau | Rot |
|---|---|
| Export ersetzt wie früher | 6 von 8 |
| Verschieben nicht erkannt | 10 von 12 |
| Eindeutigkeit nicht geprüft | 1 von 12 |
| Unverändert nur nach Zeit und Größe | 1 von 19 |
| Mitgenutzte Daten nicht geprüft | 2 von 19 |
| Meldung bleibt in der Dokumentzeile | 2 von 2 |

## Tests

Keine Klasse ist nach dem letzten Stand noch rot, außer dem Test unten.

- Kern, gezielte Klassen (T0825d, T0821c/i/k, T0813 bis T0816, T0777, T0801, T0808, NoFixedUser, RechteKern, Mcu und weitere): 642 bestanden, 4 übersprungen, 1 rot (siehe unten)
- App, 67 Exportklassen: 555 Tests, 536 bestanden, 19 übersprungen. Gelaufen mit Punkt 1, vor dem Einbau der Punkte 2 bis 4 in die App
- App, 63 Abschlussklassen: 498 Tests, 494 bestanden, 1 übersprungen, 3 rot. Einer war ein echter Fund (fehlende Zeile für `fs-f-verschieben`). Zwei verlangten ein neu gebautes Render-Werkzeug, weil während des Laufs neu gebaut wurde
- Danach wiederholt: diese drei Klassen, `ProgramHeadDesign_Ui`, `T0821cSichern_Ui` und `T0825dSystem_Ui`: 42 Tests, 40 bestanden, 1 übersprungen, 1 rot (eigener Test legte zwei Stände in derselben Sekunde an)
- Nach der Korrektur dieses Tests `T0825dSystem_Ui` und `T0821cSichern_Ui`: 16 Tests, 15 bestanden, 1 übersprungen
- Die übersprungenen Tests brauchen fast alle eine lokale KI (Ollama)

Zwei weitere Funde der Wächter im Kern sind behoben: „Verschieben zurücknehmen …“ hatte eine Ausnahme von Claudes Rückfrage, die nicht in der festen Liste stand. Die Ausnahme ist entfernt. Die Zähler in `T0815EinzelaktionenTests` stehen jetzt auf 47 und 112.

Rot und nicht von hier: `T0815Einzelaktionen.Keine_Aktion_offen` erwartet die alte Signatur `async Task<McpResult?> BridgeControlGuard(`. Seit `f817b6a02` heißt sie auf main anders. Nicht angefasst.

## Bilder

`reports/T-0825d/bilder/`: `meldung-<stil>-<breite>` in vier Stilen mit 1600 und 1100 Punkten, `profi-…`, `meldung-voll-…` (zwei Dokumente, Meldung neben den Menüs), `abgleich-verschoben`, `sicherung-geaendert`.

## Entscheidung

Soll „Nur Geändertes neu speichern“ für neue Aufträge an sein? Vorschlag: erst aus lassen, weil ein ZIP-Stand damit ein Ordner mit Teilen statt einer einzelnen Datei ist.

## Grenzen

- Die Sparsicherung braucht ein NTFS- oder ReFS-Ziel. Auf FAT und exFAT, also auf vielen USB-Sticks, entsteht ein vollständiger Stand mit Hinweis.
- Stände teilen sich Dateien. Geht eine mitgenutzte Datei kaputt, betrifft das alle Stände, die sie nutzen. Wer Schutz davor will, sichert zusätzlich auf ein zweites Laufwerk.
- Das Zurücklesen nach dem Schreiben kann aus dem Zwischenspeicher von Windows kommen.
- Eine Umbenennung nur in Groß- und Kleinschreibung überträgt der Abgleich weiterhin nicht.
- Mit eingeschalteter Knopfleiste und in den Stilen Windows, Mac und GNOME bleibt die Meldung in der Dokumentzeile. In sehr schmalen Fenstern ist sie dort kurz, der volle Text kommt beim Zeigen oder per Tabulator.
- Nicht geprüft: echte USB-Platten, Netzlaufwerke, ein wirklich volles oder abgezogenes Laufwerk (beides nachgestellt), Bildschirmleser.
- `docs/programme/` erzeugt der Programmkatalog beim Release. Von Hand nicht geändert.

## Neuerungen-Vorschlag

- Exportieren ersetzt keine Datei mehr. Gibt es den Namen schon, entsteht „Name (2)“.
- Dateien synchronisieren erkennt verschobene und umbenannte Dateien und verschiebt sie auf der anderen Seite, statt sie neu zu kopieren. Das lässt sich zurücknehmen.
- Sicherung & Wiederherstellen kann nur Geändertes neu speichern. Jede Sicherung bleibt trotzdem vollständig.
- Lange Meldungen oben im Programm sind besser zu lesen.

Ehrlich: Die sparsame Sicherung musst du selbst einschalten, und sie braucht eine Platte mit NTFS. Bei Arduino-Projekten kopierst du deine Zugangsdaten nach einem neuen Export selbst in den neuen Ordner.

## Entwicklungsbericht

- Projekt: Trendo OS
- Sprachen: C# (.NET 10, Avalonia 12)
- Rust eingesetzt: NEIN. Die Zeit geht in Lesen, Schreiben und SHA-256, das .NET mit den Befehlen des Prozessors rechnet. Der Gewinn kommt daraus, weniger zu lesen und zu schreiben.
- Rust-Komponenten: keine
