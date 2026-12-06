# T-0821b – Geräte & Verbindung: Bluetooth, Drucker & Scanner, Fernzugriff (Ziel 0.9.139)

Zweig `claude/T-0821b-system`, Basis main 957c0ea26. Stand 06.12.2026.

Commits:
- `069763c12`: Code, Tests, Doku, Katalog (nur die drei eigenen Einträge, Version „0.9.139“)
- Der Commit, der diese Datei enthält: Bericht

Am echten PC wurde nichts geändert. Es gab kein Koppeln, keinen Druck, keinen Scan, kein Einschalten von RDP und keine Firewall-Änderung. Alle Eingriffe laufen in den Tests gegen einen Test-Ersatz (`IBluetoothSystem`, `IDruckSystem`, `IFernSystem`). Der Echtlauf liest nur. Er steht hinter `Assert.Skip` und läuft nur, wenn die Umgebungsvariable `TRENDO_T0821B_ECHT` gesetzt ist.

## Anforderungen je Studio

Die vollständigen Tabellen mit Prüfung und Testklasse stehen unter `docs/spec/kataloge/STUDIO-{BLUETOOTH,PRINTSCAN,REMOTE}-01_KATALOG.md`. Die Vorbild-Analysen (Clean-Room über den Skill programm-nachbau, je 3 bis 4 Kandidaten, eines davon gewählt) liegen unter `docs/claude/vorbilder/`.

### Bluetooth (`STUDIO-BLUETOOTH-01`, `bluetooth-programm`)

Vorbild: Windows-Einstellungen „Bluetooth & Geräte“ zusammen mit der Windows-Fehlerbehebung. Verglichen wurden außerdem die Bluetooth Command Line Tools.

| Nr | Funktion | Stand |
|---|---|---|
| BT-01 | gekoppelte Geräte mit Art, Verbindung und Akku lesen | erfüllt |
| BT-02 | sichtbare Geräte in der Nähe suchen | erfüllt |
| BT-03/04 | koppeln und entkoppeln nach Plan, Vorschau und Ja | erfüllt (nur im Test-Ersatz ausgeführt) |
| BT-05 | Kopplung mit PIN oder fehlenden Verwalterrechten ehrlich melden und den Windows-Weg anbieten | erfüllt |
| BT-06 | Fehlersuche in fester Reihenfolge mit Fazit | erfüllt |
| BT-07 | eigener Name, Art und Notiz bleiben beim Neulesen erhalten | erfüllt |
| BT-08/09 | CSV (Formeln entschärft) und JSON, Import aus `Get-PnpDevice` | erfüllt |
| BT-10 | KI ordnet ein Gerät ein, mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |
| BT-11 | Kinderprofile ändern nichts (`rbac.denied`) | erfüllt |
| BT-12 | Funk ein- und ausschalten, Treiber | fehlt bewusst, dafür gibt es den Windows-Weg |

### Drucker & Scanner (`STUDIO-PRINTSCAN-01`, `druckscan-programm`)

Vorbild: Windows „Drucker & Scanner“ mit der Windows-Druckerhilfe und NAPS2. Verglichen wurde außerdem VueScan.

| Nr | Funktion | Stand |
|---|---|---|
| DS-01 | Drucker und Warteschlangen lesen, Zeiten mit Zeitzone | erfüllt |
| DS-02 | Standarddrucker setzen nach Ja, mit Rückweg | erfüllt (nur im Test-Ersatz) |
| DS-03/04 | Testseite drucken, hängenden Auftrag abbrechen | erfüllt (nur im Test-Ersatz) |
| DS-05 | Fehlersuche: hängt, blockiert, offline, Papier, Toner, kein Standard | erfüllt |
| DS-06 | Warteschlange neu starten: Verwalterrechte ehrlich nennen, Windows-Weg anbieten | erfüllt |
| DS-07 | Scannen über WIA nach Ja | erfüllt (nur im Test-Ersatz) |
| DS-08/09 | Bilder als Seiten übernehmen, aufbereiten, als PDF speichern | erfüllt |
| DS-10 | CSV, Seiten nur aus dem Scan-Ordner (`SichererPfad`) | erfüllt |
| DS-11 | KI-Diagnose mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |
| DS-12 | Kinderprofile drucken und scannen nicht | erfüllt |
| DS-13 | Texterkennung, Duplex, TWAIN | fehlt |

### Fernzugriff (`STUDIO-REMOTE-01`, `fernzugriff-programm`)

Vorbild: Royal TS. Verglichen wurden außerdem Remote Desktop Manager, mRemoteNG und die Microsoft-Referenz für RDP-Dateien.

| Nr | Funktion | Stand |
|---|---|---|
| FZ-01 | Verbindungen in Gruppen anlegen, speichern und laden | erfüllt |
| FZ-02/03 | .rdp schreiben (UTF-16, ohne Passwort, auch IPv6); fremde .rdp prüfen: Passwort, Startbefehl und RemoteApp werden verworfen | erfüllt |
| FZ-04/05 | SSH-config lesen und schreiben, `ProxyCommand`, `Include` und `Match` werden verworfen; Schlüssel nur als geprüfter Pfad | erfüllt |
| FZ-06 | Verbinden nach Ja mit mstsc bzw. ssh, Argumente als Liste mit „--“ | erfüllt (nur im Test-Ersatz) |
| FZ-07 | „Erreichbar?“ per TCP-Probe (liegt in der App, nicht im Kern, wegen Regel QA-019) | erfüllt |
| FZ-08 | „Dieser PC“ nur anzeigen, nichts einschalten | erfüllt |
| FZ-09 | Export als JSON (ohne Passwort), CSV, .rdp und SSH-config | erfüllt |
| FZ-10 | KI legt eine Verbindung an, mit Vorschau, Ja und Rückgängig | erfüllt, echter Lauf |
| FZ-11 | Kinderprofile verbinden nicht | erfüllt |
| FZ-12 | Passwort-Tresor, eingebettete Sitzungen | fehlt bewusst |

## Sicherheit (Punkte des Koordinators)

- **Systemknöpfe löst nur die Person aus.** Die Knöpfe `bt-plan-ja`, `ds-plan-ja`, `fz-plan-ja`, `prog-cmd-bt-import`, `prog-cmd-ds-bild` und `prog-cmd-fz-import` stehen in `ClaudeActions.PlattenKnoepfe`, jeweils mit Wirkungstext und `PlatteZiel`.
  - Solange `KiActing` läuft, lehnt `GtKiSperre` ab, schreibt den Eintrag `geraete.ki-abgelehnt` ins Protokoll und lässt den Plan stehen.
  - Die Tabelle in `T0813ZustimmungAbdeckungTests` hat dafür 6 neue Zeilen.
  - Tests: `Ki_sperre_systemknoepfe` und `Claude_loest_systemknoepfe_nicht_aus` (über die echte Brücke).
- **Werte werden nie als Skripttext eingesetzt (Befund HOCH).** `GeraetePs.Literal` übergibt jetzt Base64 (UTF-16LE) und wandelt erst zur Laufzeit mit `FromBase64String` zurück. Steuerzeichen werden abgelehnt.
  - Das gilt für Geräte-Kennungen, Drucker- und Scannernamen und den Scan-Zielpfad.
  - Gegenprobe mit echter Windows PowerShell 5.1, nur Ausgabe: `reports/T-0821b/rot/ps-anfuehrungszeichen-nachher-echt.txt`. Ein Name mit `’‘‚‛'`, `$(…)` und Backtick kommt Zeichen für Zeichen an; `$(…)` wird nicht ausgeführt.
- **mstsc und ssh:** Die Argumente gehen als `ArgumentList`, die Programme kommen nur aus System32. Adresse, Benutzer und Sprung-Rechner werden mit `\z` geprüft (kein Zeilenumbruch am Ende) und dürfen keine Steuerzeichen enthalten.
- **Kinderprofile** (`!CanManageSoftware`): Sie ändern nichts, es wird `rbac.denied` protokolliert.

## Tests

Pflichtrunde ohne Volltest, mit TRX unter `.render/trx/` (nicht im Repo):

- **App:** 41 Klassen, darunter DeadButton, Density, RechteKern*, T0801AltRest, T0816*, StudioOrder, ProgramCatalog und `T0821bGeraete_Ui`. 436 Tests: 434 grün, 1 übersprungen (Echtlauf), 1 rot (`ProgramCatalog_Ui`, weil der Katalog noch fehlte). Nach dem Katalog-Lauf und dem Neubau ist `ProgramCatalog_Ui` grün, ebenso `StudioOrder_Ui` (4 von 4).
- **Kern:** Filter T0821b, T0808, T0813, T0815, T0816, AssistChain, NoFixedUser, RechteKern, VorbildAnalysen, Katalog, QA015/019, Density und weitere. 462 Tests: 461 grün, 1 rot (`VorbildAnalysen`, weil der Katalog noch fehlte). Nach dem Katalog-Lauf sind VorbildAnalysen, T0815 und Katalog 20 von 20 grün.
- **Eigene Klassen:** `T0821b_Geraete` (Kern, 28 Tests) und `T0821bGeraete_Ui` (App, 13 Tests, davon 1 Echtlauf übersprungen).
- **Echtlauf** (nur lesend, lokale KI qwen3:14b über Ollama): `reports/T-0821b/echtlauf-lokale-ki.md`, bestanden.
  - Bluetooth lesen 3,2 s, Drucker 1,9 s, „Dieser PC“ 0,3 s.
  - Alle drei KI-Aktionen haben im ersten Versuch mit Vorschau, Ja und Rückgängig funktioniert.
  - Die drei Vorläufe mit Fehlern liegen unter `echtlauf-vorlaeufe/`.

Angepasste Wächter (keiner wurde geschwächt):
- `StudioOrder_Ui`: System & Sicherheit 6 → 9.
- `T0815Einzelaktionen`: Zeilen 100 → 106, neu 30 → 36, jetzt 95 → 101. Das sind die 6 Systemknöpfe, alle mit E2E-Test, keiner OFFEN.

## Rot-Nachweise

Siehe `reports/T-0821b/rot/README.md`; je Studio gibt es mindestens einen Test, der vorher rot war:
- Koppel-Skript ohne Kennung
- PnP-Import
- IPv6 in .rdp
- Drucker blockiert/Papier
- Umlaute aus PowerShell
- Bluetooth lesen dauerte 65 s
- doppeltes Feld in der KI-Antwort
- Zeilenumbruch am Ende von Adressen und Kennungen
- KI-Sperre der Systemknöpfe
- Anführungszeichen-Ausbruch in `Literal`
- Sockets im Kern (QA-019)

## Bilder (selbst angesehen)

`reports/T-0821b/bilder/`, SHA-256 (erste 16 Zeichen):

| Datei | Hash |
|---|---|
| STUDIO-BLUETOOTH-01-beispiel.png | db8fe58f8ced99f7 |
| STUDIO-BLUETOOTH-01-einfach.png | 4624e6ecf0701cf1 |
| STUDIO-BLUETOOTH-01-fehlersuche.png | bea5af57ce457297 |
| STUDIO-BLUETOOTH-01-plan-koppeln.png | 49d69f82b0f5b3b9 |
| STUDIO-PRINTSCAN-01-beispiel.png | c30f220eabe12eab |
| STUDIO-PRINTSCAN-01-einfach.png | 75bf38d47791c258 |
| STUDIO-PRINTSCAN-01-plan-abbrechen.png | 210ea8c690427ffb |
| STUDIO-PRINTSCAN-01-scannen.png | 509fd780f43ef48c |
| STUDIO-REMOTE-01-beispiel.png | be483edb5f01ce88 |
| STUDIO-REMOTE-01-dieser-pc.png | 92c61fa595a91162 |
| STUDIO-REMOTE-01-plan-verbinden.png | b10590e1586dacb6 |
| STUDIO-REMOTE-01-profi.png | 49074389e2333e46 |

## Katalog

Der Katalog wurde mit `-p:Version=0.9.139` neu erzeugt. Übernommen sind nur die drei eigenen Einträge, angehängt an `docs/programme/katalog.json`, dazu die drei Zeilen in `KATALOG.md` und die Ordner `docs/programme/{bluetooth,druckscan,fernzugriff}-programm/` mit je 11 Dateien. Alles andere aus dem Lauf wurde verworfen.
- Ampel: 🟢 99 für alle drei Programme.
- Die Übersicht (README) hat 91 bis 98 Wörter.

## Ehrliche Reste

- Eine Kopplung mit Zahl oder PIN läuft nur über den Windows-Weg; einen eigenen Bestätigungsdialog gibt es nicht.
- Die Warteschlange neu zu starten braucht Verwalterrechte. Trendo sagt das und bietet den Windows-Weg an.
- Keine Texterkennung, kein Duplex, kein TWAIN, kein Passwort-Tresor, keine eingebetteten Sitzungen.
- Echte Eingriffe (koppeln, drucken, scannen, verbinden) sind am PC nicht ausprobiert, nur im Test-Ersatz. Die Base64-Übergabe ist mit echter PowerShell gegengeprüft.
- Parallele Pakete (T-0821a/c) ändern dieselben Zähler: StudioOrder, T0815, Studiozahl im Katalog. Beim Zusammenführen müssen sie addiert werden.
- Bluetooth-Akkustand zeigt Trendo nur, wenn das Gerät ihn an Windows meldet (im Echtlauf: 0 von 2).

## Neuerungen-Vorschlag (0.9.139)

**Neu: Bluetooth, Drucker & Scanner, Fernzugriff.**
- Bluetooth zeigt deine Geräte mit Verbindung und Akku, sucht neue in der Nähe, koppelt nach deinem Ja und führt Schritt für Schritt durch die Fehlersuche.
- Drucker & Scanner zeigt Drucker und Aufträge, setzt den Standarddrucker, druckt eine Testseite, findet hängende Aufträge und scannt Seiten zu einem PDF.
- Fernzugriff verwaltet Remotedesktop- und SSH-Verbindungen, liest .rdp- und SSH-Dateien mit Prüfung und verbindet nach deinem Ja.
- In allen drei Programmen ordnet die KI auf Wunsch ein, stellt eine Diagnose oder legt eine Verbindung an. Du siehst vorher eine Vorschau und kannst es rückgängig machen.

**Ehrlich:**
- Eingriffe am System drückst nur du selbst; Claude und die KI dürfen das nicht.
- Funk ein- und ausschalten, Treiber, PIN-Kopplung und den Neustart der Warteschlange erledigt Windows. Trendo öffnet die passende Seite.
- Keine Texterkennung, kein Duplex, kein Passwort-Tresor.
- Remotedesktop auf diesem PC wird nur angezeigt, nie eingeschaltet.

## Rust-Prüfung

Rust eingesetzt: NEIN. Gemessen wurde nur ein Engpass: Bluetooth lesen dauerte 65 s. Die Ursache war die Auswahl der WinRT-Abfrage, die Windows bis zum Zeitlimit per Funk suchen ließ; Rechenarbeit war es nicht. Mit der richtigen Auswahl dauert es 3,2 s. Alles andere sind Windows-Aufrufe und kleine Dateien. Rust brächte hier keinen messbaren Vorteil, nur eine weitere Sprache.

## ENTWICKLUNGSBERICHT

- **Projekt:** Trendo OS, Paket T-0821b
- **Sprachen:** C# (.NET 10, Avalonia 12), PowerShell-Skripte als Text für Windows-Abfragen
- **Rust eingesetzt:** NEIN
- **Rust-Komponenten:** keine
- **Grund der Sprachwahl:** Projektarchitektur in C#; der Engpass war die Abfrage, nicht die Rechenleistung
- **Tests:** App 436 und Kern 462 in der Pflichtrunde; Nachläufe nach dem Katalog grün; Echtlauf mit lokaler KI bestanden
- **Gemessene Verbesserungen:** Bluetooth lesen von 65,0 s auf 3,2 s
- **Offene Probleme:** siehe „Ehrliche Reste“
