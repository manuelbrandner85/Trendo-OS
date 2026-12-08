# T-0824i Etappe 3D & Spiele – Bericht

Zweig `claude/T-0824i-spiele`, Basis `3604e1e01`. Nicht nach main, kein Release, kein Volltest.

## Zusammenführung

| Paket | Stand | Konflikte |
|---|---|---|
| a Pixel-Spiele, Mods für eigene Spiele | `c06e30a1c` | keine |
| b Materialien & Texturen, Figuren & Animation, Architektur-Rundgang | `ab2f765d1` | 24 gemeinsame Dateien |
| c Spiel-Sound & Musik, Brettspiele entwerfen | `d0dad6c9f` | 23 gemeinsame Dateien |

Alle Konflikte waren Ergänzungen an derselben Stelle: Programm- und Studiolisten, Symbole, KI-Wissen, Katalog, Register, Studiobilder, Zähler in Tests. Beide Seiten sind übernommen und die Zähler an den Daten nachgezählt.

| Nachgezählt | Wert |
|---|---|
| `katalog.json` und `KATALOG.md` | 164 Programme, 121 Studios |
| `requirements.yaml`, Studiobilder | je 124 |
| Fähigkeiten-Matrix | 122 Einträge, 148 Aktionen |
| Studios in der Übersicht | 102, davon 11 in „3D & Spiele“ |

## Pixel-Spiele mit Ton

- Acht Ereignisse klingen ab Werk mit selbst gerechneten Klängen: Sprung, Sammeln, Treffer, Schuss, besiegter Gegner, nächstes Level, Sieg, Niederlage.
- Die Ansicht „Klänge“ übernimmt Klänge aus dem offenen Projekt in „Spiel-Sound & Musik“ oder aus dessen Klangpaket. Schon belegte Ereignisse bleiben, wie sie sind.
- Der Ton liegt außerhalb des Spielablaufs: Ein Spiel verläuft mit und ohne Ton gleich, in Trendo, HTML und Godot. Taste M schaltet überall aus und an.
- Grenzen: ein Klang höchstens 3 Sekunden (länger wird gekürzt), Quelle höchstens 60 Sekunden. Lizenzangaben wandern mit in den Export.
- Beim Prüfen in Godot behoben: Das Klangskript aus Paket c ließ den Gesamtpegel weg und blieb nach einem stillen Abschnitt stehen.

## Engine-Skripte

Godot 4.7.2, jeweils eigener Prozess: Pixel-Spiel mit Ton, Klangpaket, Material und Figur laden und laufen ohne Fehler. Unreal wurde nicht gestartet, die Unreal-Skripte sind ungeprüft.

## Reste aus 0.9.140

| Rest | Jetzt |
|---|---|
| Heizung: Gradtage ersetzt | Alter und neuer Wert stehen in einer Rückfrage, ersetzt wird erst nach Ja |
| Heimautomation: YAML | Doppelte Angaben werden mit Ablauf gemeldet, die übrigen Abläufe kommen an; jeder Lesefehler gibt eine verständliche Meldung |
| Mikrocontroller: Zugangsdaten | Auch in Strukturen, Listen und `push_back` erkannt |
| Mikrocontroller: Aufräumen | Folgt keinen Verknüpfungen |
| Mikrocontroller: `tone()` | Warnung bei dimmbarer LED an D3/D11 auf Uno und Nano, neue LEDs nehmen zuerst D5/D6 |
| Mikrocontroller: letzte Sekunde | Getipptes wird vor Schließen, Autospeichern und Reiterwechsel gesichert |

Tests `T0824iResteTests` (27) und `T0824iReste_Ui` (5). Vor der Änderung waren 20 von 27 und 5 von 5 rot: `reports/T-0824i/rot/`.

## Querprüfung der sieben Studios

- **Menüleiste:** in allen sieben an, Knopfleiste aus (`T0822Menueleiste_Ui`, `T0822bMenueleiste_Ui`).
- **Was die KI sieht:** Namen und Freitexte aus eingelesenen Dateien gehen auch bei Pixel-Spielen und Mods nicht mehr mit. Das war dort noch offen und ist behoben.
- **`seite_lesen` und `bild_ansehen`** zeigen Claude, was auf dem Bildschirm steht, also auch Namen. Das gilt für alle Programme außerhalb von `ClaudeSensitivePages`. Der Rundgang (Wohnung, Standort) steht jetzt in dieser Liste und fragt vorher.
- **Leser:** Größe, Anzahl und Verweise sind begrenzt. Eine WAV-Datei im Klangpaket wird nur noch einmal gelesen, auch wenn viele Einträge auf sie zeigen.
- **Claude** nur über das Abo, keine API, keine Tokens.
- **Ampel 90** bei Materialien, Figuren und Rundgang: Volle Punkte gibt es ab 8 zugeordneten Tests, der Katalog zählt dort 6 bis 7. Es fehlt keine Funktion. Mods steht nach dem neuen Katalog-Lauf auf 100.
- **Wächter T-0808:** war rot für Knöpfe aus b und c. Im Code geprüft: gelöscht werden nur eigene Zwischenordner im Datenordner. Sie stehen mit Grund in der dafür vorgesehenen Liste.
- **Figuren, beim Ansehen der Bilder gefunden:** Ohne Haltung lagen die Skelettlinien neben den Armen. Behoben, mit Test.

## Tests

Rohlogs: `reports/T-0824i/logs/`. Alle Läufe nach der letzten Codeänderung (`921ab9068`). Der Kern-Lauf begann kurz vor diesem Commit und nennt deshalb im Kopf noch `9fafab8b1`, gebaut war schon derselbe Code.

| Lauf | Ergebnis | Log |
|---|---|---|
| Release-Build, vollständig | 0 Fehler, 272 Warnungen | `build-release-voll.txt` |
| Kern, gezielter Filter | 1422 Tests: 1415 grün, 0 rot, 7 übersprungen | `kern.txt` |
| App, 147 Klassen | 868 Tests: 854 grün, 0 rot, 14 übersprungen | `app-hauptlauf.txt` |
| Godot 4.7.2 und Edge ohne Fenster, echt | 19 Tests: 19 grün | `echt-godot-browser.txt` |
| Katalog-Wächter nach dem Katalog-Lauf | 122 grün, 0 rot | `katalog-nachlauf.txt` |

- Übersprungen im Kern: 5 Echtläufe mit Godot und Browser (im eigenen Lauf grün), dazu Claude echt (T-0688) und arduino-cli echt (T-0823b).
- Übersprungen in der App: 9 Echtläufe mit lokaler KI und 5 mit dem Claude-Abo, jeweils nur mit eigener Umgebungsvariable.
- Der erste App-Lauf hatte 1 roten Test: „Ist es schaffbar?“ meldete seinen Lauf nicht, der Test wartete deshalb nicht auf das Ergebnis. Behoben im Programm, Protokoll `rot/schaffbar.txt`.

## Bilder

`reports/T-0824i/bilder/`, alle angesehen, keine echten Namen, Prüfsummen in `SHA256SUMS`.

## Ehrlich

- Kein Volltest. Kein echter Controller, kein echtes Arduino-Board, nichts ausgedruckt oder 3D-gedruckt.
- Den Ton hat niemand über Lautsprecher gehört, er ist nur gemessen. Musik und Dauerklänge gibt es in Pixel-Spielen nicht.
- Die Rückfrage zu den Gradtagen ist per Test geprüft, es gibt kein Bild davon.
- Das Erkennen von Zugangsdaten ist nie vollständig. Mehrere erkannte Netze bekommen dieselben Platzhalter `SECRET_SSID` und `SECRET_PASS`.
- Claude speichert und exportiert in Pixel-Spiele, Mods und den drei 3D-Studios nichts selbst.
- Weitere Grenzen der Studios stehen im Neuerungen-Entwurf unter „Ehrlich“ und in den Paketberichten.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Etappe 3D & Spiele
- Verwendete Sprachen: C#, dazu JavaScript und GDScript in den Exporten
- Rust eingesetzt: NEIN. Zusammenführung und kleine Ergänzungen in bestehendem C#, kein gemessener Engpass.
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: keine Leistungsmessung, war nicht Ziel
- Offene Probleme: siehe „Ehrlich“
