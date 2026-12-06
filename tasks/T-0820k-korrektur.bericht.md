# T-0820k – Korrekturrunde Business-Etappe (Ziel 0.9.138)

Zweig `claude/T-0820i-business`, Basis 9aa5b574d. Stand 06.12.2026.

Commits:
- `8e51c5eae` – Code und Tests (B1, W1–W7, T0733, K2–K10, Tesseract-Test ausgelagert, Neuerungen-Entwurf)
- `8af93442e` – Katalog: nur die 9 Business-Programme neu erzeugt, Version „0.9.138“
- Bericht, Rot-Protokolle, Logs und Bilder: der Commit, der diese Datei enthält

## Befund → Behebung → Test

Neue Testklassen: `T0820k_Korrektur` (Kern, 20 Tests) und `T0820kKorrektur_Ui` (App, 9 Tests).
Rot-Nachweise liegen in `reports/T-0820k/logs/`:
- Lauf gegen die Basis 9aa5b574d mit den neuen Testdateien: `rot-kern-lauf.log` (8 von 8 rot) und `rot-app-lauf.log` (3 von 3 rot).
- 17 Tests kompilieren auf der Basis nicht, weil die Schnittstelle fehlt. Sie stehen mit Grund in `rot-nicht-kompilierbar-liste.txt`, die Fehlerzeilen in `rot-kompilieren-*.log`.
- Zu B1 und T0733 gibt es eigene Logs.

| Befund | Behebung | Test |
|---|---|---|
| **B1** | `einfach-vorher-ausgeblendet.txt`: Verkaufsseite auf `vs-…` umgestellt. Zusätzlich die neuen Spesen-Felder `sp-auslage-art/-konto` und `sp-datev-berater/-mandant` eingetragen. | `UebersichtEinfach_Ui`: rot (`rot-B1-UebersichtEinfach.log`), jetzt grün |
| **W1** | `MailMime.OneLine` entfernt CR/LF aus allen Kopfwerten (Betreff, To, Cc, From, Name) in `Newsletter.Kopf` und `Mail.ToEml`. Block-Ids nur `^[A-Za-z0-9_-]{1,40}$` (`Newsletter.GueltigeId`), fremde Ids gemeldet und nicht ausgegeben. Absender über `ValidEmail` geprüft. | 4 Kern-Tests W1 |
| **W2** | HTML- und .eml-Export erst, wenn `Newsletter.Pruefen` keinen Fehler mehr meldet. Ohne Abmeldelink entsteht kein `X-Unsent`. | Kern W2 |
| **K10** | `List-Unsubscribe-Post: List-Unsubscribe=One-Click` bei https. Kodierte Wörter nach RFC 2047 höchstens 75 Zeichen. | Kern K10 |
| **W3** | Neue Prüfung `SichererPfad` (Kern). Abgewiesen werden UNC, `//`, `\\?\`, `\\.\`, Netzlaufwerke, `..`, Datenströme, Gerätenamen und fremde Endungen; lange Pfade und Umlaute bleiben erlaubt. Gilt für Social (Bild aus Dokument/CSV, kein Start von .exe/.lnk/.bat) und Produktfotos (Quelle, Ergebnis, Ausgabe, Ausgabeordner nur lokal). | Kern W3 (2 Tests), UI `W3_ui_pfade` |
| **W4** | Feld „Mit Übernachtung“. Eine Reise über Mitternacht ohne Übernachtung zählt einmal 14 €, wenn sie mehr als 8 h dauert. | Kern W4 (10.03. 20:00 bis 11.03. 06:00 = 14 €), UI `W4_W5_spesen_ui` |
| **W5** | DATEV-Stapel mit Geldkonto je Buchung. „Firmenkonto“ geht gegen die Bank. Privat Ausgelegtes und Pauschalen gehen gegen ein wählbares Verrechnungskonto (Vorschlag SKR 03: 1755/1890, SKR 04: 3790/2180). Ungültige Reisen werden gemeldet. `Datev.KopfFehler` lehnt Berater außerhalb 1001–9999999 und Mandant außerhalb 1–99999 ab. | Kern W5 (2 Tests), UI `W4_W5_spesen_ui` |
| **W6 / K1** | `Ics.Export`: TZID=Europe/Berlin mit VTIMEZONE (PC in deutscher Zeit), sonst UTC mit `Z`. METHOD:PUBLISH, Falten bei 75 Oktetten (UTF-8-sicher), einzelnes CR entfernt, UID maskiert. Import beachtet TZID und Z. `Terminbuchung.GibtEs`: keine Zeiten in der Sommerzeit-Lücke, keine doppelten Oktober-Zeiten, keine Termine über die Umstellung. Die Zeitzone steht auf der Buchungsseite. Andere Nutzer von `Ics.Export` (Kalender in „E-Mails & Termine“) laufen mit. Dabei gefunden und behoben: Trendos eigene Dateien mit TZID gingen an ical.net. | Kern W6 (4 Tests, darunter `W6_eigene_datei_routing`), `Sys02_Alltag`, `PimTests`, `IcsForeignTests`, `IcsForeignUi` grün |
| **W7** | Benannte Arbeitsflächen `mn-work`, `soc-work`, `pf-work`, `bk-work` (dazu die vorhandenen `sp-work` und `pr-work`) in `MainWindow.ProgramCatalog.cs`. Katalog der 9 Programme neu erzeugt, mit den TRX des gezielten Laufs 2. Version „0.9.138“, Rest unverändert. Ampel: Spesen 69→99, Mahnungen 70→100, Preise 69→99, Social, Produktfotos und Terminbuchung je 55→85, alle grün. | UI `W7_arbeitsflaechen` |
| **T0733** | Ursache vermessen: Avalonia setzt ein Element mittig, wenn es größer als sein Platz ist. Die Malfläche mit `MinHeight=300` ragte deshalb bei wenig Platz unter die Optionsleiste. Ein erster Versuch mit der Mindesthöhe an der Zeile verschob das Problem eine Ebene höher (Mitte der Fläche nicht mehr klickbar, `Kuenstlerstudio_Ui` rot). Jetzt gibt es keine feste Mindesthöhe; die Fläche füllt genau den Platz unter der Leiste. Gemessen: Fläche 126 px in einem 202 px hohen Raster, Treffer in der Mitte = `art-canvas`. Der Test blieb unverändert. | `T0733_BildMalen_Ui`: rot (`rot-T0733.log`), jetzt grün; `Kuenstlerstudio_Ui` grün |
| **K2** | X zählt gewichtet nach twitter-text v3: Bereiche mit Gewicht 1, sonst 2; jedes Emoji, auch Folgen mit ZWJ, zählt 2; Links zählen 23; Text vorher in NFC. Der Zähler zeigt „(gewichtet: Emoji und CJK zählen 2)“, Quelle und Stand im Tooltip. | Kern K2, UI `K2_K9_woerter` |
| **K3** | Instagram höchstens 5 Hashtags. Quelle: Ankündigung von Adam Mosseri, Dezember 2025; belegt über einen Pressebericht vom 19.12.2025, die Hilfeseite von Instagram war nicht lesbar. | Kern K3; `T0820cKundenTests` mit 6 und 31 Hashtags angepasst |
| **K5** | `BizJson.From` wirft bei unpassenden Daten `BizDatenException` mit Feldname, statt still leer zu werden. `RechnungsBuchStore` legt eine Sicherungskopie daneben, holt eine passende `.bak` zurück oder meldet klar. Die Programm-Hülle öffnet die Datei nicht leer und überschreibt sie nicht. Die Karte „Sicherungskopie anlegen“ gilt für sechs Programme. | Kern K5 (2 Tests), UI `K5_unpassende_datei` |
| **K6** | `ProgramRun` fängt `OverflowException` und `JsonException`. `_photoBusy` endet immer (`finally`). Der Foto-Export rechnet im Hintergrund (`WriteAsync`/`ExportInBackground`). Die Zwischenablage wird abgewartet, die Meldung nennt die Zeichenzahl. | UI `K6_programrun`, `K6_photo_export`, `K6_clipboard` |
| **K7** | Buchungs-Probeserver: Lesefrist 5 s, unvollständiger Kopf ergibt 400. `HostErlaubt` lässt nur genau einen Host-Kopf mit 127.0.0.1 oder localhost zu, sonst 421. | UI `K7_server` |
| **K8** | `Freisteller.ModellGeprueft`: Größe und SHA-256, Cache je Pfad mit Länge und Änderungszeit. Vor jedem KI-Lauf wird geprüft. | Kern K8 |
| **K9** | Beschriftungen umbrechen (`BueroLabeled`, `GsLabeled`: „Toleranz …“, „Impressum …“). Terminbuchung: „leer = an diesem Tag keine Termine (geschlossen)“. „Testserver“ heißt jetzt „Probe-Ansicht auf diesem PC“, „ICS einlesen“ heißt „Kalenderdatei einlesen“. Benachrichtigungen erscheinen bei Produktfotos unten links, auch beim Programmwechsel (`PlaceToasts`). „Inspektor“ bleibt. | UI `K2_K9_woerter` (Wörter, Platzhalter, Umbruch; Toast rechts bei Terminbuchung, links nach Wechsel zu Produktfotos) |
| **Tesseract** | Neuer Test `Spesen_foto_ocr_tesseract`, `Assert.Skip` ganz am Anfang. `Spesen_foto_ocr` prüft den Weg ohne Texterkennung. | Auf diesem PC ist Tesseract vorhanden: Test bestanden |
| **Neuerungen-Entwurf** | `tasks/T-0820i-neuerungen-entwurf.md` gegen den Code geprüft und nachgezogen. Unter „Ehrlich“ stehen Kontovorschläge, die Hashtag-Quelle und „ICS einlesen“ in E-Mails & Termine. | – |

Durch die Korrekturen angepasste Wächter (kein Test geschwächt):
- `T0813ExportZiele_Ui` bekommt die Vorbereitung `spesen-programm/datev`. Sie trägt Berater 1001 und Mandant 1 über `SpEinstellung` ein, so wie die Person es tut.
- `RechteKernFix12`: `UserFile(file)` steht jetzt im Rumpf von `PhotoExport` und `PhotoExportAsync`.

## Prüfung

- **Release-Build** `Trendo.sln`: 0 Fehler (`dotnet build -c Release`). Die 256 Analyzer-Warnungen des Vollbaus stammen nicht aus den geänderten Dateien (geprüft per grep).
- **Gezielter Lauf 1** (`logs/gezielt-lauf1/ergebnis.txt`):
  - Kern: 5 Fehler, App: 3 Fehler. Ursachen und Behebung stehen dort.
  - T0782 Sandbox lief im Einzellauf direkt danach grün.
- **Gezielter Lauf 2** (`logs/gezielt-lauf2/`). Kern- und API-Liste aus `tools/gezielt.sh fbd489d37`. Deren App-Liste umfasst 460 Klassen, also fast einen Volltest; deshalb lief ein gleichwertiger Filter mit 72 App-Klassen (`app-klassen.txt`).
  - Kern: 3813 gesamt, **0 Fehler**, 3784 bestanden, 29 übersprungen.
  - API: 16 gesamt, 16 bestanden.
  - App: 72 Klassen, 3 Gruppen, 492 Tests: **0 Fehler**, 489 bestanden, 3 übersprungen.
    - Darin: `T0733_BildMalen_Ui`, `UebersichtEinfach_Ui`, `T0820kKorrektur_Ui` und alle T0820-Klassen.
    - Ebenfalls darin: Mail-, Letter- und Pim-Klassen, `IcsForeignUi`, `Kuenstlerstudio_Ui`.
    - Ebenfalls darin: die Wächter `RechteKernFix*Ui`, `T0813*`, `T0814Vorfrage_Ui`, `T0815*`.
  - Kern-Wächter: `T0777StilleTests`, `T0777KatalogBeleg`, `NoFixedUserTests`, `RechteKern*`, `T0813*`, `T0815*` sind grün.
  - Jeder Skip hat einen Grund (`logs/gezielt-lauf2/uebersprungen.txt`):
    - 29 Echtläufe im Kern ohne Werkzeug oder Umgebungsvariable.
    - 3 Echtläufe in der App mit lokaler KI, nur mit `TRENDO_T0820*_ECHT`.
- Kein Volltest (Vorgabe).

## Bilder (`reports/T-0820k/bilder/`, 1600 × 1000, Professionell, alle selbst angesehen, `SHA256SUMS.txt`)

- `produktfotos-profi.png`: „Toleranz (0–255, größer = mehr Hintergrund weg)“ bricht jetzt um, statt abgeschnitten zu werden. Vorher/nachher sind frei. Im Bild ist keine Benachrichtigung zu sehen; die Lage links prüft der UI-Test.
- `newsletter-profi.png`: „Impressum (Anbieter und Anschrift, je eine Zeile)“ bricht um.
- `terminbuchung-profi.png`: zeigt „Probe-Ansicht auf diesem PC starten“, „Kalenderdatei einlesen …“ und den Hinweis „leer = an diesem Tag keine Termine (geschlossen)“.
- `spesen-belege-profi.png`: Belege mit „Bezahlt: Firmenkonto“; der DATEV-Abschnitt steht im Inspektor unten.
- `spesen-reisen-profi.png`: Reise mit dem Feld „Mit Übernachtung“.
- `kuenstler-profi.png`: Die Malfläche beginnt unter der Optionsleiste.
- `social-profi.png`, `mahnungen-profi.png`, `preise-profi.png`: Arbeitsflächen (W7).

## Reste (ehrlich)

- **E-Mails & Termine:** Im Kalender (`MainWindow.Pim.cs`) heißt der Knopf in „Erweitert“ und „Profi“ weiter „ICS einlesen“. Er gehört nicht zur Business-Etappe und steht im Entwurf unter „Ehrlich“.
- **Claude-Brücke:** Sie nutzt für den Foto-Export weiter den synchronen `Export.Write` (ohne Oberfläche, eigener Thread). Nur der Knopf rechnet im Hintergrund.
- **Netzlaufwerke (W3):** nur über den Prüf-Ersatz getestet, ohne echtes Netzlaufwerk.
- **Kontovorschläge:** Die SKR-Verrechnungskonten sind Vorschläge; die Person soll sie mit der Steuerberatung abstimmen. DATEV ist weiter nur mit dem eigenen Prüfer geprüft.
- **Instagram (K3):** Die Grenze von 5 Hashtags ist nur sekundär belegt (Pressebericht über Mosseris Ankündigung, Dezember 2025).
- **Programm-Hülle:** `prog-workspace` hat `MinHeight 220` und wird bei sehr wenig Platz wie oben beschrieben mittig gesetzt. Das betrifft die Hülle allgemein, nicht nur das Künstlerstudio, und wurde hier nicht umgebaut.
- **Spesen-DATEV:** Nach erfolgreichem Export überschreibt „Exportiert: …“ die vorherige DATEV-Meldung. Ablehnungen bleiben sichtbar.
- **Produktfotos:** Das Kopfzeilen-Feld zeigt nach „Alle verarbeiten“ die Kurzform „Fertig: 2 von 2 Fot…“ (Verhalten aus T-0820i, ganzer Satz im Tooltip).

## Rust-Prüfung

Rust eingesetzt: **NEIN**. Alle Befunde betreffen Logik und Oberfläche in der bestehenden C#/.NET-10/Avalonia-Anwendung:
- Kopfzeilen, Pfadprüfung, DATEV, ICS, Zählung, Layout.
- SHA-256 läuft über `System.Security.Cryptography` und wird je Dateistempel zwischengespeichert.

Kein messbarer Vorteil durch Rust, dafür eine zusätzliche Sprachgrenze. Es wurde kein Rust-Code geschrieben oder ausgeführt.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Korrekturrunde T-0820k
- Verwendete Sprachen: C# (.NET 10, Avalonia 12); Python und Bash nur als Hilfsskripte außerhalb des Repos
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende C#-Architektur; die Befunde sind fachliche und UI-Korrekturen ohne Rechenengpass
- Durchgeführte Tests:
  - Rot-Nachweise auf der Basis
  - gezielter Lauf 2 mit Kern 3813 / API 16 / App 492 Tests, 0 Fehler, 32 begründete Skips
  - Release-Build 0 Fehler
  - 9 Bilder angesehen
- Gemessene Verbesserungen: Katalog-Ampel der sechs Programme von 🔴 55–70 auf 🟢 85–100. Malfläche: Treffer in der Mitte jetzt auf der Fläche (vorher auf dem Rahmen).
- Offene Probleme: siehe „Reste“
