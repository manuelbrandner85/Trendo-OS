# T-0821k – Korrekturrunde Etappe System (Ziel 0.9.139)

Zweig `claude/T-0821i-system`, Ausgang `db9478e4d`. Arbeitskopie im eigenen Klon. Rot-Protokolle unter `reports/T-0821k/rot/`, Grün-Läufe unter `reports/T-0821k/logs/`. Alle Protokolle sind geschwärzt (Benutzerordner → `C:\Users\<user>`, Rechnername → `<pc>`).

## 1. Befund → Behebung → Test

| Nr | Befund | Behebung | Test (vorher rot) |
|---|---|---|---|
| B1 | Ein komprimierter PDF-Strom im Beleg `reports/T-0821a/fremd/qpdf-pdf/speicher-bericht.pdf` enthielt den echten Benutzerpfad | Der Test schwärzt das Beispielbuch vor dem PDF (`Anonym` über `Log.Clean`, auch in JSON-Schreibweise) und prüft die entpackten Ströme selbst: kein `Users\<name>`, kein Rechnername, dafür `<user>`. Den Beleg hat der Test neu erzeugt (`ec08d68a6459c3fc…`). Neues Prüfskript `tools/datenschutz-binaer.sh` mit `tools/datenschutz_binaer.py`: Text, UTF-16, PDF (zlib-Ströme und `qpdf --qdf --object-streams=disable`), ZIP rekursiv, PNG tEXt/zTXt/iTXt/eXIf, JPEG APP/COM, GZIP. Die Muster liest es zur Laufzeit aus der Umgebung, nie aus dem Repo. | `T0821a_Fremd.Pdf_qpdf` (rot: „Filter matched“) |
| B2 | `T0800ClaudePlanUi.Alle_programme_menue_beschriftung_und_risiko` scheiterte bei Autostart und Ereignisse mit „Nicht bestätigt“ | Der Test stimmt wie `ClaudeBridgeUiTests` nur der Frage „mit privaten Inhalten öffnen“ zu. Alle übrigen Warn- und Zustimmungsprüfungen bleiben. | `app-t0800-rot.log`: 2 Funde, jetzt grün (66 Programme, darunter die 4 neu sensiblen) |
| W1 | Zweiseitiger Abgleich: Ein offener Konflikt oder eine fehlgeschlagene Zeile bekam trotzdem den neuen Stand. Der nächste Lauf hielt sie für erledigt. | `Ausfuehren` liefert `Offen`: übersprungen, Fehler, Ordner nicht leer, Rest nach Abbruch. `StandNachLauf` übernimmt für offene Zeilen, „Nichts“ und Unlesbares den alten Eintrag. Gab es keinen, entsteht keiner. Die App nutzt `StandNachLauf` mit dem geladenen alten Stand. Ein unlesbarer alter Stand wird protokolliert. | 2 Kerntests: Konflikt offen lassen → Rest ausführen → nur links ändern → wieder Konflikt; Kopierfehler → Zeile kommt wieder |
| W2 | Unter einem nicht lesbaren Ordner schlug Spiegeln „rechts löschen“ vor | `EinlesenMitFehlern` meldet nicht lesbare Ordner. Darunter wird jede Zeile zu „Nichts“ mit dem Grund „Ordner nicht lesbar – übersprungen (nichts gelöscht, nichts kopiert)“, nur „Nichts“ ist wählbar. Ein Hinweis steht in der Vorschau, der Stand bleibt unverändert. | 2 Kerntests (Unterordner, ganze Seite) mit simuliertem Lesefehler. Dazu der UI-Test `W2_nicht_lesbar_hinweis`, erst nach der Behebung geschrieben, also ohne Rot-Lauf. |
| W3 | Die KI-Sicht von Speicher, Fernzugriff, Abgleich und Datensicherung enthielt echte Pfade, Hosts und Benutzer | Neu: `KiSicht` in Speicher, Fernzugriff, Abgleich und Sicherung. Fernzugriff ersetzt Host, Gateway und Sprung durch `<rechner-N>`/`<gateway-N>`/`<sprung-N>`, Benutzer durch `<benutzer>`, Schlüssel durch `<schlüssel>`, Adressen und den eigenen PC durch Platzhalter, auch in Protokoll und Notiz. Alle vier Programme haben `KiView` und `KiNurSicht`. Als Exporte bleiben nur die geschwärzten (`csv` bzw. `protokoll`; beim Speicher wie bisher `csv`, `pdf`). Alle vier stehen jetzt in `ClaudeSensitivePages`. Die Speicher-KI nennt geschwärzte Pfade, `Speicher.KiPfad` ordnet sie eindeutig zu, sonst lehnt `KiPruefen` ab. | Kern `W3_ki_sicht_geschwaerzt`, `W3_speicher_ki_pfad_zuordnen`. UI `W3_ki_sicht_je_programm`, `W3_speicher_ki_geschwaerzter_pfad` (Vorschau → Ja → echte Datei im Plan, nichts verschoben). |
| W4 | Ein Tippfehler im Passwort machte eine verschlüsselte Sicherung unlesbar | Neues Feld „Passwort wiederholen“ (`sb-pw2`, Punkte, Screenreader-Name „Passwort wiederholen“), nur bei „Verschlüsseln“. Weicht es ab: „Die beiden Passwörter stimmen nicht überein … Es wurde nichts gesichert.“ Der vorhandene Test `T0821cSichern_Ui.Sicherung_verschluesselt` tippt die Wiederholung jetzt mit. | UI `W4_passwort_wiederholen`: Meldung, kein Stand. Danach gleiches Passwort → Tresor-Stand. |
| K1 | Größe und Zeit in der Inhaltsliste kamen vom Dateisystem vor dem Lesen | `Kopieren` zählt die gelesenen Bytes und frischt die Zeit nach dem Lesen auf. Der Ordner-Weg nutzt die gezählte Größe. | Theory Ordner und ZIP: Datei wächst während der Sicherung |
| K2 | ZIP: Ein Lesefehler brach die ganze Sicherung ab | Jede Datei wird zuerst zwischengespeichert (bis 32 MB im Speicher, sonst Temp-Datei mit DeleteOnClose). Bei IOException oder UnauthorizedAccessException kommt die Datei auf „nicht gesichert“, es entsteht kein halber Eintrag, und die Sicherung läuft weiter. | Kerntest mit gesperrtem Bereich (rot: IOException) |
| K3 | `EvZeit` nahm den UTC-Versatz von Mitternacht | `Ereignisse.TagesGrenze` nimmt den Versatz des Zeitpunkts selbst. Eine ungültige Zeit rückt +1 h vor. Bei einer mehrdeutigen Zeit nimmt „von“ den früheren, „bis“ den späteren Zeitpunkt. | 25.10.2026 bis 23:59:59 = +01:00 |
| K4 | „1 Stunde ignorieren“ war standardmäßig an | Standard aus. Beim Ordnerwählen gilt `Abgleich.FatSeite` (DriveInfo.DriveFormat, UNC → aus). Ist es an, sagt die Meldung „FAT/exFAT“. | Kern K4, UI `K4_stunde_automatisch` |
| K5 | Die Speicher-KI durfte alle Kopien einer Duplikatgruppe vormerken | `KiPruefen` lehnt ab, wenn danach eine ganze Gruppe geplant ist und die KI mindestens eine Datei davon neu vorgemerkt hat | Kern K5 |
| K6 | ssh-config: `User` mit Leerzeichen, IPv6 in Klammern | `User "…"` in Anführungszeichen. `HostName` und das Startziel stehen ohne Klammern (`pi@fe80::1`). | Kern K6. Bestehende Tests (`pi@192.168.178.30`) bleiben grün. |
| K7 | `Autostart.cs` hatte ein doppeltes `<summary>`. Beim Zurückspielen einer älteren Sicherung kam kein Hinweis, obwohl es eine neuere gab. | Summary an die richtige Methode gesetzt. `Wiederherstellen` gibt einen Hinweis „neuere Sicherung vom …“ zurück, die App zeigt ihn in der Meldung. | Kern K7 |
| K8 | DisplayName „105 Studios“. Für die neuen System-Studios fehlten Fach-UI-Tests im Standardzustand. | DisplayName auf „110 Studios“ gesetzt. Neue Klasse `T0821kSystemMenue_Ui` mit 8 Tests. Jeder öffnet mit Knopfleiste aus, holt den Menüeintrag `prog-cmd-…` aus der sichtbaren Menüleiste und prüft die echte Wirkung: einlesen, lesen, Vorschau → Ja → ssh-Start (Ersatz), Vergleich, Stand im Ziel. Die Ersatzklassen aus T0821a/b sind dafür `internal`. | Neue Abdeckung, ohne Rot-Stufe (vorher gab es keinen solchen Test) |

## 2. Speicher-Schwärzung
`KiSchwaerzen.Text` ersetzt den Benutzerordner durch **`<benutzer>`**, nicht durch `<user>`, wie im Brief genannt. Das ist die vorhandene, an mehreren Stellen geprüfte Form, deshalb blieb sie unverändert. `<user>` steht nur in den Belegen und Protokollen (Test-Schwärzung).

## 3. Tests (Release)

| Lauf | Ergebnis |
|---|---|
| Rot Kern (`rot/kern-rot.log`) | 15/15 rot |
| Rot App T0821k (`rot/app-korrektur-rot.log`) | 4/4 rot |
| Rot T0800 (`rot/app-t0800-rot.log`) | 1/1 rot (2 Funde) |
| Kern gezielt (`logs/kern-gezielt.log`): T0821*, T0822*, T0800*, Claude*, RechteKern*, T0777*, Missing_tool_blocked | 495: 492 bestanden, 3 übersprungen, 0 Fehler |
| Kern Doku (`logs/kern-doku.log`): ProgramCatalog, VorbildAnalysen, T0771, KiSchwaerzen | 37/37 |
| App gezielt (`logs/app-gezielt.log`): alle Claude*, DeadButton, ProgramHeadDesign, RechteKern*, StudioFolds, T0800, T0821a/b/c/i/k, T0822/b, UebersichtEinfach | 330: 322 bestanden, 8 übersprungen, 0 Fehler |
| App Abschluss (`logs/app-t0821k.log`): T0821k beide Klassen, T0821c, T0800 – nach den letzten Änderungen | 34: 33 bestanden, 1 übersprungen, 0 Fehler |
| Release-Build `Trendo.sln --no-incremental` (`logs/build-release.log`) | 0 Fehler |

Übersprungen, jeweils mit Grund im Log: Echtläufe nur mit `TRENDO_T0821A/B/C_ECHT` (Ollama), `TRENDO_ECHT_CLAUDE` (Abo), `TRENDO_CLAUDE_ECHT`, `TRENDO_T0821A_SYSTEM`, Messung nur mit `TRENDO_T0821C_LEISTUNG`.

## 4. Bilder (`reports/T-0821k/bilder/`, beide angesehen, `SHA256SUMS`)

Gerendert mit `tools/Trendo.Render` (neu: `TRENDO_FS_DEMO=unlesbar`, `TRENDO_DS_DEMO=passwort`), 1600 × 1000.

| Datei | SHA-256 (Anfang) | Inhalt |
|---|---|---|
| abgleich-nicht-lesbar.png | 8bef35c27c4ea918 | Hinweis „Ordner nicht lesbar, übersprungen … Darunter schlägt Trendo nichts zum Löschen oder Kopieren vor“. Beide Dateien unter „Angebote“ stehen auf „nichts tun“, Grund „Ordner nicht lesbar – übersprungen“. |
| datensicherung-passwort-wiederholen.png | 020afa953c977c25 | Zwei Passwortfelder, Meldung „Die beiden Passwörter stimmen nicht überein … Es wurde nichts gesichert.“, „Noch kein Stand“ |

## 5. Datenschutz
- Text-Grep (`-i`; bloßer Benutzername, `users\<name>`, URL-kodierter Users-Pfad, Machine-Id, Login-Id, PC-Name) über alle 539 Dateien des Diffs gegen `origin/main`, Arbeitsstand eingeschlossen: leer.
- Binär-Skript über dieselben Dateien: 1 PDF, 100 PNG, 11 JPG, 427 Text, qpdf ja → **0 Treffer, 0 nicht prüfbar**, Exit 0 (`logs/datenschutz-binaer.log`). Gegenproben: Das alte PDF aus `db9478e4d` meldet 2 Treffer, eine Probedatei mit Machine-Id 1 Treffer.
- Die Merkmalsnamen stehen im Skript nur zusammengesetzt, damit es sich nicht selbst meldet.

## 6. Ehrlich / Reste
- Der W2-UI-Test und die 8 K8-Tests entstanden nach der Behebung bzw. als neue Abdeckung und haben keinen Rot-Lauf.
- Bei jedem Ordnerwählen setzt Trendo „1 Stunde ignorieren“ nach dem Laufwerk neu. Eine Hand-Einstellung gilt bis zum nächsten Wählen.
- „Nicht lesbar“ ist mit einem simulierten Lesefehler geprüft (`MainWindow.AbgleichLeserOverride`, Kern-Parameter `leser`), nicht mit echten fremden Rechten.
- Das zweite Passwortfeld hat keine sichtbare Beschriftung, nur Platzhalter und Screenreader-Namen. Das entspricht dem ersten Feld.
- Kein Volltest (Regel: erst am Schluss von Trendo OS).
- Merge als Squash durch die Hauptsitzung. Der alte PDF-Beleg steckt weiter in der Zweig-Historie, erst der Squash beseitigt ihn aus main.

---

# Nachrunde T-0821k2 (Sicherheitsprüfung und Sichtprüfung)

Ausgang `6c687f31d`, frischer Klon. Rot-Protokolle unter `reports/T-0821k/rot2/`, Grün-Läufe unter `reports/T-0821k/logs2/`.

## Befund → Behebung → Test

| Nr | Befund | Behebung | Test (vorher rot) |
|---|---|---|---|
| 1 | ZIP-Weg: große Dateien landeten als Klartext in `%TEMP%\trendo-sicherung-*.tmp`, auch bei verschlüsselten Aufträgen; nach einem Absturz blieben sie liegen. Ebenso die entschlüsselte ZIP beim Öffnen eines Tresor-Stands (`trendo-entschl-*.zip`). | Neue Klasse `GeschuetzterPuffer`: AES-256 im Zählermodus mit zufälligem Schlüssel und Startwert nur im Arbeitsspeicher, wahlfreier Zugriff (auch für `ZipArchive`), Schlüssel wird beim Schließen verworfen. Alle Zwischendateien liegen im eigenen Ordner `%TEMP%\trendo-sicherung\`, auch unverschlüsselte, mit DeleteOnClose. `Sicherung.ZwischendateienAufraeumen` entfernt beim Start (nicht im Testmodus) nur `trendo-sicherung-xxxxxxxx.tmp` älter als 1 Tag. Testzugänge (Grenze, Ordner, Beobachter) gelten nur im eigenen Ablauf (AsyncLocal). | `Verschluesselt_kein_klartext_in_zwischendatei` (rot: Klartext gefunden), `Verwaiste_zwischendateien_aufraeumen` (rot: 0 statt 1). `T0821c_Sichern.Verschluesselt` prüft jetzt den eigenen Ordner statt eines Musters, das nicht mehr vorkommt. |
| 2 | Fernzugriff-KI-Sicht: Das Protokoll wurde nur mit den Werten der aktuellen Profile geschwärzt, gelöschte Hosts und IPs blieben stehen; `Erreichbar` war Freitext | `Protokoll = []`. `Erreichbar` nur „ja“, „nein“ oder „unbekannt“. Neues `Fernzugriff.Muster`: IPv6 (aber keine Uhrzeiten wie 10:30:00), IPv4 mit Port, Rechnernamen mit Punkt (auch mit Umlauten), host:port mit mindestens einem Buchstaben. Gilt für alle Freitexte der Sicht. | `Fernzugriff_sicht_ohne_protokoll_und_muster` (rot: Protokoll nicht leer) |
| 3 | K5 ließ sich umgehen: Merkte die KI den Elternordner aller Kopien vor, griff der Schutz nicht | `weg` und `neuVonKi` zählen auch Dateien unter vorgemerkten Ordnern (`Unter`, bei unauflösbaren Pfaden nur der genaue Vergleich) | `Duplikat_schutz_auch_fuer_ordner` (rot: `KiPruefen` gab null) |
| 4a | Aktions-Knopf „= nichts tun ·“ | `SimpleWords.Short` trennt auch an „ · “ (betrifft jeden Knopf, dessen Hinweis so aufgebaut ist) | UI `Wort_endet_vor_mittelpunkt`, `Abgleich_knopf_und_warum` (rot) |
| 4b | Spalte „Warum“ abgeschnitten | Umbruch statt „…“, der Hinweis bleibt | UI `Abgleich_knopf_und_warum` (rot) |
| 4c | „davon 1 ersetzen eine vorhandene Datei“ | Einzahl „ersetzt“, Mehrzahl „ersetzen vorhandene Dateien“ | `Zusammenfassung_einzahl` (rot) |
| 5 | Passwortfelder ohne sichtbare Beschriftung | `Label` „Passwort“ und „Passwort wiederholen“ mit `Target` auf das Feld. Die Namen der Felder beginnen mit der Beschriftung (Label in Name). Der Platzhalter des zweiten Feldes lautet „Dasselbe Passwort noch einmal“. | UI `Passwort_beschriftungen` (rot) |

## Tests (Release)
- Rot: Kern 5/5 (`rot2/kern-rot.log`), App 3/3 (`rot2/app-rot.log`).
- Kern gezielt (`logs2/kern-gezielt.log`): T0821*, T0822*, T0800*, Claude*, RechteKern*, T0777*, Missing_tool_blocked, ProgramCatalog, VorbildAnalysen, KiSchwaerzen, Tresor: 502 Tests, 499 bestanden, 3 übersprungen (Echtlauf und Messung nur mit Umgebungsvariable), 0 Fehler.
- App gezielt (`logs2/app-gezielt.log`): dieselben Klassen wie zuvor, dazu alle 39 Testdateien, die die Stufe „Einfach“ oder `SimpleWords` nutzen (wegen der Änderung an `Short`). Insgesamt 619 Tests, 604 bestanden, 15 übersprungen (nur Echtläufe mit Ollama oder Claude-Abo), 0 Fehler.
- Release-Build `Trendo.sln --no-incremental`: 0 Fehler (`logs2/build-release.log`).

## Bilder (neu gerendert und angesehen)
| Datei | SHA-256 (Anfang) | Inhalt |
|---|---|---|
| abgleich-nicht-lesbar.png | 7d6dae13d7149ab4 | Knopf „= nichts tun“ ohne Restzeichen; „Warum“ bricht um („Ordner nicht lesbar – übersprungen (nichts gelöscht, nichts kopiert)“); „davon 1 ersetzt eine vorhandene Datei“ |
| datensicherung-passwort-wiederholen.png | 158b6d6debea0418 | Sichtbare Beschriftungen „Passwort“ und „Passwort wiederholen“ über den Feldern, Meldung „stimmen nicht überein“ |

## Ehrlich / Reste (Nachrunde)
- Der Schutz der Zwischendatei verhindert Klartext auf der Platte. Gegen einen Angreifer, der den Arbeitsspeicher des laufenden Trendo liest, schützt er nicht.
- Das Muster-Schwärzen kann auch Dateinamen mit Punkt (z. B. „Brief.txt“) in Fernzugriff-Notizen als „<rechner>“ zeigen. Das ist zu viel geschwärzt, nicht zu wenig.
- Eine Zwischendatei, die beim Aufräumen gerade gesperrt ist, bleibt liegen. Das steht im Trace, beim nächsten Start versucht Trendo es wieder.

## Datenschutz (Nachrunde)
- Text-Grep (`-i`, dieselben Muster wie oben) über alle Dateien des Diffs gegen `origin/main` samt Arbeitsstand: leer. Die Zeile oben, die die Muster beschreibt, nennt den URL-kodierten Pfad jetzt in Worten, damit der Grep sie nicht selbst findet.
- Binär-Skript über dieselben Dateien: 1 PDF, 100 PNG, 11 JPG, 438 Text, qpdf ja → 0 Treffer, 0 nicht prüfbar (`logs2/datenschutz-binaer.log`).

# Nachrunde T-0821k3 (Muster-Schwärzen im Fernzugriff)

| Befund | Behebung | Test (vorher rot) |
|---|---|---|
| `MusterIpv4` mit `(?![\w.])` und `MusterHost` mit `(?![\w.-])` trafen nicht, wenn ein Satzpunkt folgte („10.0.0.5.“, „server.firma.de…“, „...“). Ebenso am Satzanfang nach „...“. IPv6 hatte dieselbe Lücke im Lookbehind, und bei `::ffff:1.2.3.4` blieb der IPv4-Rest stehen. | IPv4: `(?<!\w\|\d\.)` … `(?!\w\|\.\d)`. Host: `(?<![\w-]\|[\p{L}\d]\.)` … `(?![\w-]\|\.[\p{L}\d])`. IPv6: gleiche Regel und eingebettete IPv4 als letzte Gruppe. | `T0821k3_Nachrunde.Satzende` (14 Fälle) |
| `@` im Lookbehind von `MusterHost`: `benutzer@rechner.firma.de` ging im Klartext durch, `admin@nas` ebenso | Neues `MusterBenutzer` läuft zuerst: `benutzer@rechner` wird als Ganzes zu `<benutzer>@<rechner>` bzw. `<benutzer>@<adresse>`. Das gilt für Rechnernamen auch ohne Punkt, IPv4, IPv6, `[IPv6]` und Port. Satzzeichen am Ende bleiben stehen. | `T0821k3_Nachrunde.Benutzer_at_rechner` (9 Fälle) |
| Uhrzeiten und Versionsnummern müssen bleiben | unverändert | `T0821k3_Nachrunde.Bleibt` (7 Fälle: „10:30:00“, „10:30.“, „1.2.3.“, „1.2.3...“, normale Sätze) |

- Rot: 18 von 30 Fällen fehlgeschlagen (`reports/T-0821k/rot3/kern-rot.log`), danach 30/30 grün.
- Kern gezielt (`T0821*`, `Claude*`, `KiSchwaerzen`): 245 Tests, 242 bestanden, 3 übersprungen, 0 Fehler (`logs3/kern-gezielt.log`).
- App gezielt (34 Klassen `T0821*` und `Claude*`): 146 Tests, 138 bestanden, 8 übersprungen (Echtläufe mit Ollama bzw. Claude-Abo), 0 Fehler (`logs3/app-gezielt.log`).
- Grenze: Eine E-Mail-Adresse in einer Fernzugriff-Notiz wird jetzt ebenfalls als `<benutzer>@<rechner>` geschwärzt. Das ist zu viel geschwärzt, nicht zu wenig.

# Nachrunde T-0821k4 (Fernzugriff ohne Freitexte, Hauptschritt, Übersicht)

| Befund | Behebung | Test (vorher rot) |
|---|---|---|
| Freitexte der Fernzugriff-Sicht ließen sich nur mit immer neuen Mustern schwärzen | `KiSicht` gibt keine Freitexte mehr weiter: Name → `Profil 1` …, Gruppe → `Gruppe 1` …, Notiz → `<notiz: n Zeichen>`. `profil.anlegen` braucht die alten Namen nicht. Art, Ton und Zeiten nur mit gültigen Werten. Einziger übriger Text ist die Windows-Ausgabe, sie läuft durch bekannte Werte und `Muster`. | `T0821k4_Nachrunde.Sicht_ohne_freitext` (4), `Sicht_felder`; geprüft sind JSON und der CSV-Export aus der Sicht |
| (a) `fremd@<rechner-1>`, (b) `fe80::1.22`, (c) `_` im Host | `MusterBenutzer` erkennt `<…>` als Teil von Benutzer und Rechner, dazu `DOMÄNE\name` und `name@firma@rechner`. IPv6 und IPv4 mit `.port`, volle IPv6 mit `:port`. `_` in Rechnernamen. | `T0821k4_Nachrunde.Muster` (14) |
| Goldener Hauptschritt war in drei Studios der CSV-Export | Neues `ProgramSpec.MainStep`. Speicher: Ordner einlesen → Sichere Kategorien prüfen → Plan ausführen. Autostart: Einlesen → Plan ausführen. Systemprotokolle: Protokolle lesen. Der Plan-Schritt öffnet nur die Rückfrage. `NurPerson` gilt unverändert. | `T0821k4Nachrunde_Ui.Leer_ist_einlesen` (3), `Speicher_mit_daten` |
| Übersicht 1600 px: Titel abgeschnitten, „Öffnen“ über dem Text der KI-Karte | Titel in höchstens zwei Zeilen. Die zweite Zeile nimmt den Platz des Satzes (er steht im Tooltip), die Kachel bleibt gleich hoch. Kurztexte der KI- und der GitHub-Karte gekürzt und gegen Überlappung gesichert. | `T0821k4Nachrunde_Ui.Uebersicht_1600`, Bild `bilder/uebersicht-1600.png` (angesehen) |
| Neuerungen-Entwurf: Satz zum Benutzernamen falsch | Berichtigt: Der Benutzername wird überall als eigenes Wort ab 3 Zeichen ersetzt. Dazu „Notizen im Fernzugriff gehen nicht an Claude“. | – |

- Rot: Kern 19/19, App 5/5 (`rot4/`).
- Kern gezielt (`T0821*`, `Claude*`, `KiSchwaerzen`): 264 Tests, 261 bestanden, 3 übersprungen, 0 Fehler.
- App gezielt (62 Klassen: `T0821*`, `T0822*`, `Claude*`, ProgramHeadDesign, StudioFolds, UebersichtEinfach, DesignPaket4 und alle Tests der Übersichtskacheln): 235 Tests, 227 bestanden, 8 übersprungen (Echtläufe), 0 Fehler.
- Geändert: Zwei ältere Tests (`T0821k2`, `T0821k` W3) erwarteten Name und Notiz in der Sicht, jetzt erwarten sie die Platzhalter.
- Grenze: Die Sicht schützt Dokumentdaten und Exporte. Erlaubt die Person Claude den Einblick in die Seite „Fernzugriff“, zeigen `seite_lesen` und `bild_ansehen` den echten Seiteninhalt samt Notizen.
