# T-0820c Kunden & Reichweite – Bericht

Zweig `claude/T-0820c-business`, Basis `fbd489d37`. Nicht nach main, kein Merge, kein Release. Commits: siehe Abschnitt „Commits“.

## Was gebaut wurde

### STUDIO-SOCIAL-01 „Social Media planen“
- Kern `src/Trendo.Core/Business/Social/SocialPlan.cs`: Beiträge mit Kanälen, Termin, Status (Idee → Entwurf → geplant → erledigt), Bild, Hashtag-Gruppen. 8 Kanäle mit Zeichen-, Hashtag-, Titel- und Bildgrenzen, Quelle und Abrufdatum je Kanal (unbestätigte Werte als „Sekundärquelle“ markiert). Zählung wie der Kanal: Emoji und Umlaut je ein Zeichen, Links bei X und Mastodon 23.
- Oberfläche `src/Trendo.App/MainWindow.SocialPlan.cs`: Woche und Monat, Ideen-Spalte, Zähler je Kanal, Prüfung, „geplant“ trägt eine Erinnerung in „E-Mails & Termine“ ein, Bild wählen und auf das Kanalformat zuschneiden (Original bleibt), „Text kopieren und Bild öffnen“. Veröffentlicht wird nichts.
- Fremdformate: ICS (nur geplante Beiträge, mit VALARM, über `Ics.Import` zurückgelesen), CSV (Semikolon, UTF-8 mit BOM, mehrzeilige Felder; Import nennt jede unlesbare Zeile mit Grund).
- KI-Aktion `beitrag.entwerfen`: legt einen Entwurf an (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt). Zu lange Texte werden abgelehnt, nicht gekürzt.

### STUDIO-PRODUCTPHOTO-01 „Produktfotos für Shops“
- Kern `src/Trendo.Core/Business/Produktfoto/`: Stapel, Shop-Vorgaben Amazon, eBay, Etsy, Shopify und eigene (jeweils mit Quelle und Stand), Freistellen per Randfüllung, Zusammensetzen mit Hintergrund (weiß, Farbe, transparent) und Schatten, Prüfung der gespeicherten Datei (Größe, reinweißer Rand, Füllung, Dateigröße). `Freisteller.cs`: U²-Net klein und IS-Net (Apache-2.0) als ONNX-Dateien aus dem rembg-Release, nur mit passender Größe, MD5 und SHA-256 übernommen (Download erst als .part).
- Oberfläche `MainWindow.Produktfotos.cs` + `ProduktfotoSkia.cs` (SkiaSharp): Stapel, Vorher/nachher, „Alle verarbeiten“ im Hintergrund (Fehler bleibt am Foto stehen, Stapel läuft weiter), Export PNG und JPG (JPG senkt die Qualität bis 64 für die Dateigrenze). Lokale KI über die vorhandene Laufzeit „Objekte“ (`Assets/ki/trendo_freisteller.py`, onnxruntime, nur Prozessor).
- Fremdformate: PNG/JPG, aus der gespeicherten Datei zurückgelesen und gegen die Vorgabe geprüft.
- KI-Aktion `bildtext.schreiben`: Bildbeschreibung und Dateiname (Umlaute ausgeschrieben) mit Vorschau und Rückgängig; zu lange Texte abgelehnt.

### STUDIO-BOOKING-01 „Terminbuchung“
- Kern `src/Trendo.Core/Business/Termine/`: Termintypen (Dauer, Puffer, Raster, Vorlauf, Tage im Voraus, Tagesgrenze, Ort), Wochenzeiten, Ausnahmen, freie Zeiten mit Puffer neben dem eigenen Kalender, Buchen/Bestätigen (prüft erneut)/Absagen, ICS hin und zurück, Buchungsseite als eine HTML-Datei ohne fremde Dateien (Anfrage als ICS-Datei oder E-Mail-Entwurf, Namen maskiert).
- Oberfläche `MainWindow.Terminbuchung.cs`: Wochenraster mit freien und belegten Zeiten, Buchung per Klick, Bestätigen trägt in „E-Mails & Termine“ ein, Antwort als E-Mail-Entwurf (auch .eml – nichts wird verschickt), Testserver `src/Trendo.App/BuchungsServer.cs` nur auf 127.0.0.1 (nur GET, CSP, endet mit dem Fenster). Neu in dieser Runde: Ist in der gezeigten Woche nichts mehr frei (z. B. Sonntagabend), nennt ein Hinweis die nächste freie Zeit, und „Zur Woche mit freier Zeit“ springt hin.
- Fremdformate: ICS (RFC 5545) Import/Export, HTML, EML (über `MailCenter.ParseEml` gelesen).
- KI-Aktion `termintyp.anlegen` mit Vorschau und Rückgängig; Buchungen legt die KI nie an.

### Gemeinsam
- Einbindung am Listenende: `StudioCatalog`, `StudioIcons`, `MainWindow.W6`, `MainWindow.PromptChips`, `CapabilityCatalog`, `IntelligencePromptModel`, `StudioKnowledge`, `StudioProfiles`, `StudioTeams`, `requirements.yaml`; Auftrags-Adapter `KundenPromptAdapters.cs` (Aufträge außerhalb des Studios erzeugen geprüfte Dateien im Projekt).
- Studio-Bilder `src/Trendo.App/Assets/studios/STUDIO-{SOCIAL,PRODUCTPHOTO,BOOKING}-01.jpg` lokal mit FLUX.2 [klein] 4B (Apache-2.0) über ComfyUI auf 127.0.0.1 erzeugt, Prüfsummen der Modelle geprüft, Herkunft in `docs/design/STUDIOBILDER.json`. Das erste Produktfoto-Bild zeigte einen Schriftzug auf der Softbox; Prompt geschärft („plain unbranded softbox“) und neu erzeugt.
- Render-Werkzeug: `TRENDO_PF_DEMO` (zwei echt verarbeitete Fotos) und `TRENDO_BK_WOCHE` (Terminbuchung n Wochen weiter) in `tools/Trendo.Render/Program.cs`.

## Anforderungen je Studio

| Anforderung | Social | Produktfotos | Terminbuchung |
|---|---|---|---|
| Echter Kern, Speichern/Laden | ✓ `T0820c_Social` | ✓ `T0820c_Produktfoto` | ✓ `T0820c_Termine` |
| Fremdformat geprüft | ICS (Ics.Import), CSV (Parser hin/zurück) | PNG/JPG (Datei zurückgelesen, Prüfung) | ICS, HTML (Daten aus der Seite gelesen), EML (MailCenter.ParseEml) |
| KI-Aktion schreibt ins Dokument | `beitrag.entwerfen` | `bildtext.schreiben` | `termintyp.anlegen` |
| Echtlauf mit Rohprotokoll | bestanden (qwen3:14b, Versuch 1) | bestanden (Versuch 1) | bestanden (Versuch 1) |
| Keine Attrappen | DeadButtonTests grün | DeadButtonTests grün | DeadButtonTests grün |
| Renderbilder angesehen | ✓ | ✓ | ✓ (2 Bilder) |
| Rot-Protokoll | ✓ | ✓ | ✓ |
| w6-Katalog (8–15) | 12 Funktionen | 11 Funktionen | 12 Funktionen |
| Vorbild-Analyse, Anforderungen (Clean-Room) | ✓ | ✓ | ✓ |
| docs/programme/&lt;id&gt;/ (11 Dateien) | ✓ | ✓ | ✓ |

## Tests (gezielt, kein Volltest)

- Build `dotnet build Trendo.sln -c Release`: 0 Fehler.
- Kern `T0820c` (Klassen T0820c_Social, T0820c_Produktfoto, T0820c_Termine): **27 bestanden** (vorher 28 – der Servertest ist mit dem Server in die App gewandert).
- Kern, gezielter Filter (T0820c, T0777Stille, RechteKern*, T0801AltRest, T0816*, NoFixedUser, W6Catalog, PromptAction, Density, CapabilityCatalog, StudioKnowledge, QA, VorbildAnalysen, Katalog, ProgramCatalog): **454 bestanden, 0 Fehler**. QA-019, T-0764*, QA-015 einzeln: 286 bestanden.
- App, 26 Klassen (T0820cKunden_Ui, T0820cKunden_Server, DeadButtonTests, Density_Ui, PromptBarTests, StudioFolds_Ui, T0801AltRest_Ui, alle T0816*-Klassen, UebersichtEinfach_Ui, UebersichtVorschlaege_Ui, ProgramCatalog_Ui, StudioBilder, StudioIconTests, StudiosBueroGeld_Ui, StudiosAlle_Ui, StudioOrder_Ui, StudioTeams_Ui, StudioClickTests, StudioHeadingTests): **400 Tests: 399 bestanden, 0 Fehler, 1 übersprungen** (Lauf mit TRX, auch Grundlage des Katalogs). Der erste Lauf derselben Auswahl hatte 3 Fehler – siehe Rot-Protokolle; der Servertest lief im vollen Lauf in die 10-s-Grenze des HttpClient (geteilter Thread-Pool, einzeln grün) und hat jetzt 30 s und keinen Proxy.
- Übersprungen per `Assert.Skip` (T0777-konform): nur der Echtlauf „ECHT: lokale KI“ ohne `TRENDO_T0820C_ECHT`. Der Echtlauf selbst lief mit gesetzter Variable (Belege unten).

## Rot-Protokolle

- `reports/T-0820c/rot-protokoll-kern.txt`: Rückbau der Kern-Korrekturen (FreieZeiten `ohneVorlauf` für Bestätigen/Import, BOM-freie CSV im Adapter, Freisteller-Parse, Server-Dispose) → 5 rot (Termine, Social, Produktfoto), danach 28 grün.
- `reports/T-0820c/rot-protokoll-ui.txt`: Rückbau von „Server endet mit dem Fenster“ und Eigenschaften-Öffnen → 2 rot (Testserver, Stufe Einfach), danach grün.
- `reports/T-0820c/rot-protokoll-ui-naechste-freie-zeit.txt`: Hinweis „nächste freie Zeit“ abgeschaltet → `Booking_next_free_hint` rot („Sequence contains no matching element“), danach grün.
- `reports/T-0820c/rot-protokoll-waechter.txt`: vorhandene Wächter fanden zwei echte Fehler: QA-019 (TcpListener im Kern → Server in die App verschoben) und T-0764 (BookingWritePage ohne Freigabeprüfung → `UserFile`). Bei der Durchsicht zusätzlich: Produktfotos schrieben in den frei wählbaren Ausgabeordner ohne Freigabeprüfung für Kinder → `UserDirFixedNames`/`UserFile`.
- App-Lauf: V10 „Einfach“ fiel zuerst rot aus – Startseite „Studios“ hatte 407 Wörter (Grenze 400) durch die langen Studiotexte, und die Eigenschaften der drei Studios standen nicht in der Liste der bewusst nur ab „Erweitert“ gezeigten Elemente. Studiotexte gekürzt, 53 Zeilen am Ende von `tests/Trendo.App.Tests/Daten/einfach-vorher-ausgeblendet.txt` ergänzt (wie bei allen anderen Programmen: Eigenschaften und Stufenwahl ab „Erweitert“).

## KI-Echtlauf (lokal, Ollama, Claude nicht beteiligt)

`reports/T-0820c/echtlauf/echtlauf-lokale-ki.md` (Endlauf, qwen3:14b): alle drei Studios im ersten Versuch bestanden – Vorschau, „Ja, behalten“ schreibt ins Dokument, „Rückgängig“ stellt den Stand wieder her. Die Vorläufe 1–4 mit Befund (KI plante Folgeschritte, kopierte Feldnamen, plante „Verarbeiten“ in der Vorschau, lieferte kaputtes JSON) führten zu geschärften KI-Hinweisen, umbenannten Parametern (`bildtext`, `datei`) und `NoKi` für Befehle mit Wirkung; ihre Rohprotokolle liegen daneben.

## Bilder (alle angesehen)

- `reports/T-0820c/bilder/social-media-planen.png` – Woche mit Idee, geplantem Beitrag und Entwurf, häufigste Hashtags, eine goldene Hauptaktion „Neuer Beitrag“.
- `reports/T-0820c/bilder/produktfotos.png` – zwei echt verarbeitete Fotos (Randfüllung, Amazon 2000 × 2000), Vorher/nachher, „Prüfung bestanden“, Pfade ausgeblendet.
- `reports/T-0820c/bilder/terminbuchung.png` – Sonntag: Hinweis „Nächste freie Zeit: Montag 07.12. 09:00“ mit Sprungknopf.
- `reports/T-0820c/bilder/terminbuchung-freie-zeiten.png` – Woche 50 mit 64 freien Zeiten.
- Studio-Bilder: `src/Trendo.App/Assets/studios/STUDIO-SOCIAL-01.jpg`, `STUDIO-PRODUCTPHOTO-01.jpg`, `STUDIO-BOOKING-01.jpg`.

## Lizenzen

- THIRD_PARTY.md (Listenende): U²-Net/IS-Net (Apache-2.0) als ONNX aus dem rembg-Release (MIT, vom rembg-Code nichts verwendet), onnxruntime (MIT), numpy (BSD-3-Clause), Pillow (MIT-CMU) aus der vorhandenen Laufzeit „Objekte“. Modelle nicht mitgeliefert, erst nach Zustimmung unter `%LOCALAPPDATA%\TrendoWerkzeuge`.
- Je Programm `docs/programme/<id>/LICENSE_REPORT.md` aus dem Katalog-Erzeuger.
- Vorbilder (Buffer, Later, Hootsuite, Photoroom, remove.bg, Pixelcut, Calendly, Cal.com/AGPL, SimplyBook) nur Arbeitsweise aus öffentlicher Doku – kein Code, keine Grafiken.

## Katalog

`TRENDO_KATALOG=.` mit TRX der eigenen Läufe erzeugt; übernommen nur die drei eigenen Einträge (`social-programm`, `produktfoto-programm`, `terminbuchung-programm`, am Ende von `docs/programme/katalog.json`) und die neuen Ordner `docs/programme/<id>/` (je 11 Dateien). Fremde Einträge, `KATALOG.md` und alle anderen Ordner unverändert.

## Commits

- `17a25086c` – Code, Tests, Render-Werkzeug, Studio-Bilder (baut für sich: `dotnet build Trendo.sln -c Release` 0 Fehler).
- Folgecommit – Doku (w6-Katalog, Vorbilder, Anforderungen, Katalog, docs/programme/<id>/), THIRD_PARTY, .gitattributes, Belege unter reports/T-0820c/, Auftrag und dieser Bericht. Hash steht in der Übergabe.

## Ehrlich

- Die Buchungsseite erreicht Kundinnen und Kunden erst, wenn die Person sie selbst veröffentlicht. Es gibt keinen öffentlichen Server und keinen Live-Abgleich.
- Social: Kein automatisches Posten und keine Auswertung – bewusst, ohne Netzwerk-Konten.
- Produktfotos: Der KI-Freisteller ist in Tests nachgebildet; ein echter Lauf mit heruntergeladenem U²-Net/IS-Net-Modell fand in dieser Runde nicht statt (die Laufzeit „Objekte“ und die Modell-Prüfsummen sind getestet, die Maskenqualität echter Fotos nicht). Feine Kanten (Haare, Glas) haben keinen Masken-Pinsel.
- In der Stufe „Einfach“ sind – wie bei allen Programmen – die Eigenschaften ausgeblendet; die Shop-Vorgabe bei Produktfotos wählt man dort erst nach Wechsel auf „Erweitert“. Die gezeigte Vorgabe steht in der Statuszeile.
- Shop- und Kanalgrenzen haben den Stand 06.12.2026; einige Werte sind nicht offiziell bestätigt und im Programm als „Sekundärquelle“ markiert. Amazon-Hilfe war ohne Anmeldung nicht lesbar.
- Die KI (qwen3:14b) schrieb einmal „rode-keramiktasse“ statt „rote“ – der Dateiname wird nicht inhaltlich geprüft, nur in der Vorschau gezeigt.
- Kein Volltest (Auftragsvorgabe); gezielte Läufe wie oben.

## Vorschlag (Ja/Nein)

1. Terminbuchung: mehrere Ressourcen (Personen, Räume) je Termintyp.
2. Produktfotos: Masken-Pinsel (hinzufügen/entfernen) und Export mehrerer Vorgaben in einem Lauf.
3. Social: wiederkehrende Beiträge und lokale Team-Freigabe (zweite Person bestätigt).
4. Produktfotos „Einfach“: Shop-Auswahl direkt in der Arbeitsfläche statt nur in den Eigenschaften.

Ehrlich zum Vorschlag: Punkt 4 ist klein und würde die Einfach-Bedienung sofort verbessern; 1–3 sind je ein eigenes Paket.

## Rust-Prüfung

Rust eingesetzt: NEIN. Grund: Die Rechenlast (Randfüllung, Zusammensetzen eines 2000 × 2000-Bildes) liegt bei rund 0,3 s je Foto in C# mit SkiaSharp (gemessen im Render-Lauf: 263 ms), die KI-Maske läuft in onnxruntime. Ein Rust-Teil brächte keinen messbaren Vorteil, aber eine weitere Sprache, Build-Kette und FFI-Grenze. Die übrigen Teile sind Daten, Kalenderlogik und Oberfläche – C# im bestehenden Kern ist hier die passende Wahl.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, Paket T-0820c „Kunden & Reichweite“ (3 Studios)
- Verwendete Sprachen: C# (.NET 10, Avalonia 12, SkiaSharp), Python (Freisteller-Skript für onnxruntime), JavaScript im erzeugten HTML der Buchungsseite
- Rust eingesetzt: NEIN
- Rust-Komponenten: keine
- Grund der Sprachwahl: bestehende C#-Architektur; Bildrechnung schnell genug (263 ms je Foto), KI-Maske über vorhandene Python-Laufzeit
- Durchgeführte Tests: Build; Kern 27 (T0820c) und 454 (gezielter Filter); App 399 von 400 (1 Skip); Echtlauf lokale KI (3/3 bestanden); 4 Rot-Protokolle
- Gemessene Verbesserungen: Verarbeitung eines Produktfotos 263 ms (Randfüllung, 2000 × 2000, Prüfung bestanden)
- Offene Probleme: siehe „Ehrlich“
