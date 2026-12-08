# Klangpaket `spielklang.json`, Version 1

Das Klangpaket ist eine ZIP-Datei aus „Spiel-Sound & Musik“. Andere Programme (zum Beispiel „Pixel-Spiele“) lesen es mit `SpielklangPaket.Lesen(zip)`; der Leser prüft Pfade, Anzahl, Größe und alle Verweise.

## Dateien
| Pfad | Inhalt |
|---|---|
| `spielklang.json` | Plan, UTF-8 ohne BOM |
| `klang/<id>.wav` | Klang, PCM 16 Bit, 44.100 Hz; Schleifen mit `smpl`-Block |
| `klang/<id>.ogg` | nur im Paket mit OGG; Schleifen mit `LOOPSTART` und `LOOPLENGTH` |
| `musik/<abschnitt>__<spur>.wav` | eine Spur eines Abschnitts, nahtlose Schleife |
| `lizenzen.csv` | Lizenz, Urheber und Quelle je Klang. Muss im Spiel mitgeliefert oder im Abspann genannt werden, wenn die Lizenz das verlangt |
| `spielklang.gd`, `spielklang_import.py`, `LIESMICH.txt` | nur in den Paketen für Godot und Unreal. `spielklang.gd` ist in Godot 4.7.2 gelaufen (T-0824i), das Unreal-Skript in keiner Engine |

## Plan
| Feld | Bedeutung |
|---|---|
| `format`, `version` | `trendo-spielklang`, 1. Höhere Versionen ablehnen |
| `name`, `abtastrate` | Titel, immer 44100 |
| `klaenge[]` | `id`, `name`, `dateien` (`wav`, wahlweise `ogg`), `samples`, `kanaele`, `schleife` (`null` oder `start` und `laenge` in Samples), `lizenz`, `urheber`, `quelle` |
| `ereignisse[]` | `id`, `name`, `gruppe`, `varianten[]` (`klang` = Klang-`id`, `gewicht`), `ton_von` und `ton_bis` in Halbtönen, `laut_von` und `laut_bis` in dB, `wichtigkeit` 1 bis 5, `hoechstens`, `wenn_voll` (`aeltester`, `leisester`, `keiner`), `abstand` in Sekunden, `nicht_zweimal` |
| `musik` | `tempo`, `schlaege`, `samples_je_takt`, `wechsel` (`schlag`, `takt`, `ende`), `spuren[]` (`id`, `name`, `ab_lage`, `pegel_db`), `abschnitte[]` (`id`, `name`, `ab_lage`, `takte`, `samples`, `spuren` = Spur-`id` zu Dateien; leere Spuren fehlen) |
| `gruppen[]` | `id` (`effekte`, `musik`, `sprache`, `umgebung`, `oberflaeche`, `summe`), `pegel_db`, `stumm` |
| `absenken` | `db`, `an_ms`, `ab_ms`: so stark und so schnell sinkt die Musik, solange ein Ereignis der Gruppe `sprache` läuft. Ist diese Gruppe `stumm`, sinkt nichts |
| `stimmen` | Höchstzahl gleichzeitiger Ereignis-Stimmen |

## Abspielen
1. Ereignis auslösen: Abstand und Höchstzahl prüfen, Variante nach Gewicht wählen, bei `nicht_zweimal` die letzte auslassen, Tonhöhe als Faktor `2^(Halbtöne/12)`, Lautstärke als `10^(dB/20)`.
2. Lage ist eine Zahl von 0 bis 100. Es spielt der Abschnitt mit dem höchsten `ab_lage`, das nicht über der Lage liegt. Liegt die Lage unter allen Schwellen, spielt der Abschnitt mit dem kleinsten `ab_lage`. Darin klingen alle Spuren, deren `ab_lage` erreicht ist.
3. Beides wechselt erst an der Grenze aus `wechsel`. Ein Takt hat genau `samples_je_takt` Samples.
