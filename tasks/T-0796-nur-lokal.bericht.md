# Bericht T-0796: Testserver nur lokal + T-0794-Hinweise

Zweig `claude/T-0796-nur-lokal`, Basis main `fb52b3f59` (0.9.118). Version, `installer/neuerungen/` und `requirements.yaml` sind unverändert. An der Firewall, an netsh und an der Registry wurde nichts geändert.

## 1. Bestandsaufnahme

Gesucht wurde in `tests/`, `tools/` und `src/` nach: HttpListener-Präfixen, TcpListener, `Socket.Bind`/UdpClient, Kestrel (`Listen`, `UseUrls`, `ListenAnyIP`), `0.0.0.0`, `[::]`, `IPAddress.Any`/`IPv6Any`, Python-/Node-Servern (`http.server`, `--host`) sowie Startargumenten fremder Server.

### Schon nur lokal – keine Änderung nötig
- **Tests mit TcpListener auf Loopback:** BambuPro, CadPrint, LocalSend-Probe, Mail, PhoneEasy, PhoneSendT0767 (FreePort), Pim, PodDocServer, SammelT0768, StudioMcp, T0718, T0746, Teil4Buero, BambuTests, BlenderLink*, BlenderTestWire, PimTests, T0782, TwinMqtt.
- **HttpListener mit `http://127.0.0.1:` bzw. `http://localhost:`:** Sys03, T0755, WebDesignStufe3Qa, LocalSend, PodDocServer, T0718.
- **Werkzeuge:** `tools/trendo_dashboard.py` (`ThreadingHTTPServer(('127.0.0.1',8765))`), `tools/studio_bilder.py` (ComfyUI nur 127.0.0.1), `tools/vollpaket/build.py` (`OLLAMA_HOST=127.0.0.1:11499`), `tools/echtlauf` (`OLLAMA_HOST=127.0.0.1:11434`).
- **Lokale Server, die Trendo selbst startet:**
  - ACE-Step `--host 127.0.0.1` (`AceStepClient.cs:38`)
  - llama.cpp/koboldcpp `--host 127.0.0.1` (`KiSourceSetup.cs:24-25`)
  - Vite/Next `--host 127.0.0.1` / `-H 127.0.0.1`, Gradio `GRADIO_SERVER_NAME=127.0.0.1` (`SourceApps.cs`)
  - Node-Vorlage `listen(port, '127.0.0.1')` (`DevTemplates.cs:619`)
  - LocalApi und ClaudeBridgeHost `Listen(IPAddress.Loopback)`, LoopbackBlenderWire, WebsitePreview
  - Begleiter standardmäßig `http://127.0.0.1:`
  - Ollama ohne `OLLAMA_HOST` (Standard 127.0.0.1)
  - Ergebnis: Hier musste kein Produktivcode auf 127.0.0.1 umgestellt werden.

### Geändert (Datei:Zeile, vorher → nachher)

| Stelle | Vorher | Nachher |
|---|---|---|
| `tests/Trendo.Core.Tests/W7Tests.cs:~307` | Begleiter im Heimnetz-Modus echt gestartet (`http://+:{port}/`, lauscht auf allen Karten) | prüft nur die Zeichenkette; der echte Start nur mit `TRENDO_LAN_TESTS=1` |
| `tests/Trendo.App.Tests/PhoneSendT0767Tests.cs:~281` | Ende-zu-Ende-Test band Kestrel zusätzlich an die echte Heimnetz-Adresse | Standard nur 127.0.0.1; die Heimnetz-Adresse nur mit `TRENDO_LAN_TESTS=1` |
| `tests/Trendo.App.Tests/PhoneSendT0767Tests.cs:260` | `!g.Address.Equals(IPAddress.Any)` (Vergleich, kein Server) | `g.Address.GetAddressBytes().Any(x => x != 0)` – gleiche Bedeutung, ohne Wächter-Muster |
| `src/Trendo.App/MainWindow.ShareLocalSend.cs:29` | Handy-Suche immer `Bind(IPAddress.Any, port)`, auch im Testfenster (LocalSend_Ui „Discover“) | neuer Parameter `bind`. Standard im Programm weiter alle Karten; im Testfenster (isoliert) nur 127.0.0.1, Multicast dort nur, wenn Windows es auf Loopback zulässt |
| `src/Trendo.App/MainWindow.PhoneEasy.cs:~86` | Handy-Zugang im Testfenster ohne vorgegebene Adressen an die echten Heimnetz-Adressen gebunden | im Testfenster ohne `PhoneAddressesOverride` nur 127.0.0.1 |
| `src/Trendo.App/MainWindow.PromptAction.cs:46` | „Ordner teilen“ über einen Prompt nahm im Testfenster die erste Heimnetz-Adresse | im Testfenster nur 127.0.0.1 |

### Produktivcode, der absichtlich im Heimnetz lauscht – nicht geändert
- **`MainWindow.ShareLocalSend.cs`** (Programm-Standard alle Karten): LocalSend-Geräte antworten per Multicast im WLAN, sonst findet Trendo keine Handys.
- **`BambuNetPro.cs:19`** `Bind(IPAddress.Any, 2021)`: Bambu-Drucker melden sich per SSDP im Heimnetz. Im Testfenster läuft das schon heute nicht (`_opt.Isolated ? []`).
- **`PhoneLinkServer.cs:70`**: Handy-Zugang per QR im Heimnetz bzw. über Tailscale. Erlaubt sind nur private Adressen (`PhoneAccess.AllowedAddress`).
- **`ShareServer.cs:22`**: „Ordner teilen“ ins Heimnetz, nur private Adressen (`IsPrivateLan`).
- **`CompanionServer.cs:53`**: Heimnetz-Modus nur mit `--lan` bzw. gespeicherter Einstellung, Standard 127.0.0.1.

### Nur Testdaten oder Vergleiche (Erlaubnisliste des Wächters)
- `W7Tests.cs` (zweimal): Zeichenkette `http://+:` als erwartetes Präfix, kein Start.
- `W7Tests.cs` und `TwinAlarmTests.cs`: `0.0.0.0` als Testdaten für die Adressprüfung (SSRF-Schutz bzw. Alarm-Ziel).

## 2. Wächter-Test
- Neue Klasse `tests/Trendo.Core.Tests/T0796NurLokalTests.cs`.
- Verbietet in `tests/` und `tools/` (cs, py, js, mjs, ts, ps1, sh, cmd, bat, json; ohne bin/obj/node_modules/.venv) die Schreibweisen `http://+:`, `http://*:`, `IPAddress.Any`, `IPv6Any`, `0.0.0.0` und `ListenAnyIP`.
- Ausnahmen nur über eine Erlaubnisliste mit Begründung, derzeit 6 Einträge. Ein zweiter Test prüft, dass jede Ausnahme noch existiert, damit die Liste nicht veraltet.
- **Grenze:** Der Wächter prüft Schreibweisen. Ein Bind an eine Variable mit Heimnetz-Adresse (wie im alten PhoneSendT0767-Test) erkennt er nicht. Diese Fälle deckt die Bestandsaufnahme ab und der Test `T0796_NurLokal_Ui`, der für LocalSend die echte Liste offener UDP-Ports von Windows prüft.

## 3. T-0794-Hinweise
- **`MainWindow.ClaudeFallback.cs` ~213, toter `_aceLibRuns`-Zweig – entfernt.**
  - Begründung: Claude-Musik hält während des Laufs `GpuSlot("musik")`. Die Grafikkarten-Warteschlange hat genau einen Platz (`GpuQueue._gate = new(1, 1)`), und eine Probe zählt seit T-0794 nur, solange sie diesen Platz hält. Die Abfrage war hier also immer 0.
  - `StopOwnAce` prüft die Probe ohnehin noch einmal.
- **`MainWindow.Musik.cs` ~38, unerreichbare Ablehnung in `EnsureAceServer` – entfernt, mit Kommentar.**
  - Begründung: Alle drei Aufrufer (Trendo Musik, Claude-Musik, Probe) halten dabei `GpuSlot("musik")`. Unter einer laufenden Probe kann also kein anderer Aufrufer hier ankommen.
  - Das Verhalten bleibt gleich, die T-0794- und T-0792-Tests sind grün.

## Rot-Grün
- **Wächter, rot** auf dem unveränderten Stand `fb52b3f59`, nur mit der neuen Testdatei. Fundliste:
  - `tests/Trendo.App.Tests/PhoneSendT0767Tests.cs:260` (`IPAddress.Any`)
  - `tests/Trendo.Core.Tests/TwinAlarmTests.cs:160` (`"0.0.0.0"`)
  - Die W7-Zeilen standen da schon auf der Erlaubnisliste.
  - Grün nach der Umstellung bzw. Begründung.
- **`T0796_NurLokal_Ui`** (LocalSend lauscht im Testfenster nur auf 127.0.0.1, geprüft über `GetActiveUdpListeners`): auf `fb52b3f59` rot mit „lauscht auf 0.0.0.0:61910“, auf dem Zweig grün.
  - Hinweis: Dieser eine Rot-Lauf hat auf dem PC einmal auf allen Karten gelauscht und kann eine Firewall-Frage ausgelöst haben.

## Gezielte Testläufe
- **Core:** 95 bestanden, 4 übersprungen (W7Tests, nur mit Umgebung bzw. ohne Werkzeug).
  - T0796NurLokalTests 2, W7Tests 12 (+4 übersprungen), TwinAlarmTests 44, ConnectedPromptTests 24, SourceAppsTests 12, NoFixedUserTests 1.
- **App:** 26 Klassen, alle 0 Fehler, keine übersprungen.
  - Umgestellte Server und Attrappen: T0796_NurLokal_Ui 1, LocalSend_Ui 2, PhoneEasyTests 6, PhoneSendT0767Tests 6, SammelT0768KinderschutzUi 7.
  - „Ordner teilen“ und Dateiauswahl: CORE11_Ui 1, X02_Ui 1, SYS04_Ui 1, SYS07_Ui 1, SYS06_Ui 6, SYS09_Ui 1, SPEC12_Ui 1, SYS08_Ui 1, T0201_Dateiauswahl_Ui 4, Modern_Ui 13.
  - T-0794/T-0792 und Musik: T0794_MusikRest_Ui 5, T0792_Anhalten_Ui 4, T0792_BildKiRest_Ui 6, T0792_ClaudeBild_Ui 5, ClaudeFallback_Ui 3, ClaudeMusik_Ui 1, MusikCancelUiTests 4, MusikExtendUiTests 5, MusikStudio_Ui 3, MusikSuno_Ui 11, KiLibraryUiTests 4.

## Vorschlag für `installer/neuerungen/0.9.119.md` (nicht selbst geschrieben)
> **Keine Firewall-Fragen mehr beim Testen (T-0796)**
> - Alle Testserver und Attrappen lauschen nur noch auf diesem PC (127.0.0.1). Windows fragt beim Volltest nicht mehr nach der Firewall.
> - Im Testmodus suchen Handy-Suche, Handy-Zugang und „Ordner teilen“ nur noch auf diesem PC. Im normalen Betrieb funktionieren sie wie bisher im Heimnetz.
> - Ein neuer Wächter-Test verhindert, dass Tests wieder auf allen Netzwerkkarten lauschen.
> - Aufgeräumt: zwei Prüfungen aus der Musik-Probe, die nie greifen konnten.
> - Ehrlich: Den echten Heimnetz-Weg (Begleiter mit „--lan“, Handy-Zugang über die Heimnetz-Adresse) prüfen die automatischen Tests nur noch, wenn TRENDO_LAN_TESTS=1 gesetzt ist.

## Offen
- Den echten Heimnetz-Weg (Begleiter mit `--lan`, Handy-Zugang über die Heimnetz-Adresse) prüfen die Tests jetzt nur noch mit `TRENDO_LAN_TESTS=1`. Ohne diese Variable ist er nicht getestet.
- Ob beim nächsten Volltest wirklich kein Firewall-Fenster mehr erscheint, zeigt erst dieser Volltest (main).

## Korrekturrunde 1 (Gegenprüfung, 30.11.2026)
- **M1:** `T0796_NurLokal_Ui` prüft jetzt auch den Handy-Zugang im Testfenster ohne `PhoneAddressesOverride` (`Handy_nur_lokal`) und „Ordner teilen“ über die Eingabeleiste (`Teilen_nur_lokal`, ruft `StartApprovedShare` auf).
  - Geprüft wird mit echten Verbindungsversuchen: über 127.0.0.1 erreichbar, über die eigene Heimnetz-Adresse des PCs nicht.
  - Warum nicht `GetActiveTcpListeners`: In dieser Arbeitsumgebung zeigt diese Liste die eigenen TCP-Ports nicht an. Gegenprobe: ein `TcpListener` auf 127.0.0.1 erschien nicht (0 von 7 Einträgen). Die UDP-Liste der LocalSend-Suche funktioniert dagegen.
  - Ohne Heimnetz am PC wird der Test übersprungen, mit Begründung.
  - Rot auf main `fb52b3f59`: Handy-Zugang „über 127.0.0.1 nicht erreichbar“ (er lauschte nur im Heimnetz), Teilen „teilt auf <Heimnetz-Adresse>“, LocalSend „lauscht auf 0.0.0.0“. Auf dem Zweig 3/3 grün.
  - Hinweis: Dieser Rot-Lauf hat auf dem PC einmal im Heimnetz gelauscht und kann eine Firewall-Frage ausgelöst haben.
- **K1:** Der Wächter kennt zusätzlich diese Schreibweisen:
  - `"[::]"`, `--host ::`, `new IPEndPoint(0,`
  - in .cs: `new TcpListener(<nur Port>)` und `IPAddress.Parse("::")`
  - in .py: ein Server bzw. `bind` mit leerem Host `("", …)` / `(("", …))`
  - in .js/.mjs/.ts: `.listen(port)` ohne Adresse
  - Die Muster sind eng gefasst. Ein eigener Test (`Muster_treffen`, 11 Fälle) belegt Treffer und Nicht-Treffer, darunter `ANSI.sub("", text)` und `server.listen(port, '127.0.0.1', …)`.
  - Neue Funde in tests/ und tools/: keine. Darum gibt es für K1 keinen roten Lauf gegen echte Dateien, nur den Mustertest.
- **K3:** Der Parameter `probe` in `EnsureAceServer` ist entfernt, samt Aufruf in „Ausprobieren“. Der Doku-Kommentar beschreibt jetzt die Methode und warum der Schalter entfiel. T0794 und T0792 bleiben grün.
- **K2:** Der Neuerungen-Vorschlag hat jetzt den ehrlichen Hinweis zu `TRENDO_LAN_TESTS=1`.
- **Gezielte Läufe:**
  - **Core:** 70/70 bestanden, 4 übersprungen – T0796NurLokalTests 13, W7Tests 12 (+4 übersprungen), TwinAlarmTests 44, NoFixedUserTests 1.
  - **App:** 17 Klassen, alle 0 Fehler – T0796_NurLokal_Ui 3, LocalSend_Ui 2, PhoneEasyTests 6, PhoneSendT0767Tests 6, SYS06_Ui 6, T0794_MusikRest_Ui 5, T0792_Anhalten_Ui 4, T0792_BildKiRest_Ui 6, T0792_ClaudeBild_Ui 5, ClaudeFallback_Ui 3, ClaudeMusik_Ui 1, MusikCancelUiTests 4, MusikExtendUiTests 5, MusikStudio_Ui 3, MusikSuno_Ui 11, KiLibraryUiTests 4, Modern_Ui 13.

## Korrekturrunde 2 (Gegenprüfung, 30.11.2026)
- **M1:** `Handy_nur_lokal` hat jetzt zwei Prüfungen, die beide immer laufen.
  - Die Adressliste des laufenden `PhoneLinkServer` (`w.PhoneServer.Addresses`) darf nur Loopback enthalten. Das läuft auch ohne Heimnetz.
  - Gegentest mit echten Verbindungsversuchen über **alle** eigenen Nicht-Loopback-IPv4-Adressen (WLAN, Kabel, Tailscale, virtuelle Karten). Keine davon darf erreichbar sein.
  - Vorher nahm der Test nur die erste erlaubte Adresse; auf diesem PC war das die Tailscale-Adresse.
- **K-b:** `Teilen_nur_lokal` prüft `IsLoopback(share.Address)` immer und den Gegentest über alle eigenen Adressen. Ohne Netz ist die Liste leer, der Test wird nicht mehr übersprungen.
- **Rot-Proben** für den Handy-Zugang: lokal, nicht committet. Der Handy-Zugang war im Testfenster absichtlich auf [Loopback, WLAN-Adresse] gebunden.
  - Variante A (Test unverändert): rot mit „Handy-Zugang gebunden an eine Netzadresse“.
  - Variante B (Adress-Prüfung aus, nur Gegentest): rot mit „über eine eigene Netzadresse erreichbar (Heimnetz/andere Karte) – lauscht im Netz“.
  - Danach Probe zurückgenommen, auf dem Zweig grün.
  - Hinweis: Die Probe hat einmal im Heimnetz gelauscht und kann eine Firewall-Frage ausgelöst haben.
- **M2:** Der Wächter kennt zusätzlich:
  - in JS/MJS/TS `.listen(port, callback)` ohne Host-String und `.listen()` ohne Argumente;
  - in .NET `TcpListener.Create(`;
  - in allen Dateiarten `-m http.server` ohne `--bind`/`-b 127.0.0.1|localhost|::1`.
  - `Muster_treffen` hat jetzt 25 Fälle mit Treffern und Nicht-Treffern, darunter `server.listen(0, "127.0.0.1", r)` aus `tools/webdesign-editor/*.mjs`, `--bind 127.0.0.1`, `-b localhost` und `import http.server`.
  - Fehlalarme im Repo: keine. `Nur_lokal` bleibt grün.
- **Gezielte Läufe:**
  - **Core:** 84/84 bestanden, 4 übersprungen (W7) – T0796NurLokalTests 27, W7Tests 12, TwinAlarmTests 44, NoFixedUserTests 1.
  - **App:** alle 0 Fehler – T0796_NurLokal_Ui 3, LocalSend_Ui 2, PhoneEasyTests 6, PhoneSendT0767Tests 6, SYS06_Ui 6, SammelT0768KinderschutzUi 7.

## Berührte Dateien
- App (`src/Trendo.App/`): `MainWindow.ShareLocalSend.cs`, `.PhoneEasy.cs`, `.PromptAction.cs`, `.ClaudeFallback.cs`, `.Musik.cs`
- Tests: `tests/Trendo.Core.Tests/T0796NurLokalTests.cs` (neu), `tests/Trendo.App.Tests/T0796NurLokalUiTests.cs` (neu), `tests/Trendo.Core.Tests/W7Tests.cs`, `tests/Trendo.App.Tests/PhoneSendT0767Tests.cs`
- Aufträge: `tasks/T-0796-nur-lokal.md`, `tasks/T-0796-nur-lokal.bericht.md`
