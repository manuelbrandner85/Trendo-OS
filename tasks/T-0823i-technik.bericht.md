# T-0823i Etappe Technik – Bericht

Zweig `claude/T-0823i-technik`, Basis `e789c1610` (0.9.139). Nicht nach main, kein Release, kein Volltest.

## Zusammenführung

| Paket | Stand | Konflikte |
|---|---|---|
| a Heimautomation, Heizung & Energie, Netzwerk planen | `d78069b88` | keine |
| b Mikrocontroller, Werkstatt & Holzbau | `c938b16ac` | 28 Dateien |
| c Garten planen, Renovieren & Material | `0aca82e8a` | 22 Dateien |

- Die meisten Konflikte waren Ergänzungen an derselben Stelle. Beide Seiten sind übernommen, Zähler addiert und danach an den Daten nachgezählt.
- Der Satz `NurErwachseneSystem` ist von Hand zusammengeführt.
- Nach dem Zusammenführen baute das Programm nicht (95 Fehler): Paket a hat eine Klasse `HausZahl`, Paket c eine Methode gleichen Namens. Die Methode heißt jetzt `MassZahl`.

| Nachgezählt | Wert |
|---|---|
| `katalog.json` und `KATALOG.md` | 157 Programme, 114 Studios |
| `requirements.yaml` | 117 Module, die 7 neuen am Ende |
| Studiobilder | 117 |
| Fähigkeiten-Matrix | 115 Einträge, 141 Aktionen |
| Studios in der Übersicht | 95, davon 12 in „Technik & Fachgebiete“ |

## Terminbuchung

- **Ursache, auf `e789c1610` nachgewiesen:** Die Seite zeigte je freier Zeit der ganzen Woche einen Knopf. Wie viele das sind, hängt vom Wochentag ab.
- **Messung mit fester Uhr (Grenze 40):** Montag 00:30 leer 78 Knöpfe, Montag 08:00 Beispiel 69, Mittwoch 08:00 leer 42, Sonntag 20:00 grün. `UebersichtEinfach_Ui` war auf der Basis am Montag rot mit 75, das war der einzige Befund.
- **Lösung:** Die Woche ist eine Liste der sieben Tage mit „14 frei“ und Belegtem. Darunter stehen die freien Zeiten des gewählten Tages, bei mehr als 16 als Auswahlliste. Jede freie Zeit bleibt buchbar, mit Maus und Pfeiltasten.
- Grenze, Seitenliste und bestehende Terminbuchung-Tests sind unverändert.
- Rot-Protokolle: `reports/T-0823i/rot/`. Neue Tests: `T0823iTerminbuchung_Ui` (8).

## Querprüfung der sieben Studios

- **Menüleiste:** in allen sieben an, Knopfleiste aus (`T0822Menueleiste_Ui`, `T0822bMenueleiste_Ui`, `T0823iQuerpruefung_Ui`).
- **Private Seiten:** Heimautomation, Heizung, Netzwerk planen und Mikrocontroller stehen in `ClaudeSensitivePages`. Ohne Zustimmung liest Claude dort nichts. Im Code nachgesehen, kein Schutz fehlte.
- **Was die KI sieht:** Heimautomation nur anonyme Geräte; Netzplan ohne Namen, Orte und Adressen; Mikrocontroller ohne Code und Notiz.
- **Geheimnisse:** Token, MQTT- und WLAN-Passwort liegen nur im Arbeitsspeicher. Die Passwortfelder `hs-v-geheim` und `mc-g-secret-pass` bleiben für Claude auch nach einer Zustimmung zu (Test). Der Katalog sagte bei der Heimautomation „nur im Tresor“. Das stimmte nicht und ist berichtigt.
- **Claude und die Terminbuchung:** Claude sah die Tage zuerst ohne Namen. `ItemText` nimmt jetzt den Namen für Screenreader (Test).
- **Wächter T-0808:** war rot für `mc-hochladen` aus Paket b. Gemeldet wurde das Löschen des eigenen Zwischenordners `trendo-mcu-…`, keine Datei der Person. Er steht jetzt mit Grund in der dafür vorgesehenen Liste `KernIntern`. Der wirkende Knopf `mc-plan-ja` bleibt gekennzeichnet.

## Tests

Rohlogs: `reports/T-0823i/logs/`. Alle Läufe nach der letzten Codeänderung (`fd4eb2003`).

| Lauf | Ergebnis | Log |
|---|---|---|
| Release-Build, vollständig | 0 Fehler, 267 Warnungen | `build-release-voll.txt` |
| App, 101 Klassen | 654 Tests: 644 grün, 0 rot, 10 übersprungen | `app-hauptlauf.txt` |
| App, Nachlauf (Studiobilder, QA, Übersicht, Katalog, Menüleiste, T0823i) | 55 grün, 0 rot | `app-nachlauf.txt` |
| Kern, gezielter Filter | 1054 Tests: 1050 grün, 0 rot, 4 übersprungen | `kern.txt` |

Übersprungen in der App: 5 Echtläufe mit lokaler KI und 5 mit dem Claude-Abo, jeweils nur mit eigener Umgebungsvariable. Im Kern: Echtlauf Claude und Vorlagen-Beleg (T-0688), Belegerzeugung T-0782, echtes arduino-cli (T-0823b).

Ein erster Kern-Lauf hatte 1 roten Test, den Wächter T-0808 (siehe Querprüfung). Sein Log ist nicht aufgehoben.

## Bilder

`reports/T-0823i/bilder/`, alle neun angesehen, keine echten Namen. SHA-256 (Anfang), vollständig in `SHA256SUMS`:

| Bild | SHA-256 |
|---|---|
| `garten.png` | d11ef3cd445c4f17 |
| `heimautomation.png` | be1b2231c1243986 |
| `heizung.png` | fc9f8127a29a9877 |
| `holzbau.png` | 13002fac03a80de2 |
| `mikrocontroller.png` | e06983ec2ee8ae84 |
| `netzplan.png` | 98b612df05b61038 |
| `renovieren.png` | 8913b302407615e7 |
| `terminbuchung-montag.png` | d6ee61b3772245a8 |
| `uebersicht-technik.png` | 909c4dbf4110f2a4 |

## Ehrlich

- Es gab keinen Volltest. Echtläufe mit lokaler KI, Claude und arduino-cli liefen hier nicht; sie stehen in den Paketberichten.
- Ist die Terminbuchung leer und noch kein Anbietername eingetragen, verdeckt die Karte „erster Schritt“ einen Teil der Tage (Mittwoch bis Freitag). Mit Pfeiltasten geht es, nach dem Eintragen ist sie weg.
- Über den Plan des Claude-Chats („wahl“) lässt sich der Tag nicht wechseln, weil dieser Weg nur Auswahlfelder kennt. Über die Brücke geht es.
- Ein Commit (`fd4eb2003`) entstand, bevor die Binärprüfung für seine zwei Textprotokolle gelaufen war, weil der Aufruf falsch war. Sie wurde vor dem ersten Push nachgeholt: 0 Treffer.
- Alle offenen Punkte der Pakete stehen im Abschnitt „Ehrlich“ von `tasks/T-0823i-neuerungen-entwurf.md` und in den drei Paketberichten. Nur dort: RFC 4632, 1918, 4193 und 6598 sind nicht nachgelesen, einige Vorbilder nur als Suchauszug.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, T-0823i
- Verwendete Sprachen: C# (.NET 10, Avalonia 12)
- Rust eingesetzt: NEIN; Rust-Komponenten: keine
- Grund der Sprachwahl: Zusammenführung und Oberfläche im bestehenden C#-Programm, kein Leistungsengpass
- Durchgeführte Tests: siehe „Tests“
- Gemessene Verbesserungen: Terminbuchung montags von 69 bis 78 Knöpfen auf höchstens 40
- Offene Probleme: siehe „Ehrlich“
