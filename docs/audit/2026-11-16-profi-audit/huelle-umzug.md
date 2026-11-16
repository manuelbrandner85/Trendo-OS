# B6 „Programm-Hülle für alle“ – Umzugsliste (T-0708, fortgeschrieben T-0711, T-0714, T-0715, T-0716, T-0720)

> **Nachtrag T-0720 (Nutzerentscheidung 16.11.2026):** Die Studios „Auto & Fahrten“ (SPEC-16, Programm `fahrzeug`) und „Kameras & Roboter“ (CORE-09, Programm `roboter`) sind gelöscht – Code, Seiten, Tests und ihre Hüllen-Anschlüsse (`LINK-FAHRZEUG`, `LINK-ROBOTER`) gibt es nicht mehr. Die Zeilen unten bleiben als Verlauf stehen und sind mit „entfernt“ markiert. „VR & AR“ (SPEC-04) bleibt als Studio entfernt; seine Seiten Modell-Prüfer (`xr`) und 3D-Bibliothek (`bib3d`) bleiben, weil 3D-Druck (CORE-05) und Architektur (SPEC-01) sie nutzen.

Stand 16.11.2026, Zweig `claude/T-0708-huelle-etappe-1` (vom Integrationszweig `claude/T-0685-b1-integration`).
Grundlage: Audit `BERICHT.md` Befund 1 und Maßnahme 8, `audit-6-architektur.md` Punkt 1 und 6.

## 1. Was „in der Hülle“ heißt

Die Hülle (`src/Trendo.App/MainWindow.ProgramShell.cs`, `src/Trendo.Core/Programs/ProgramDocument.cs`) bietet: Dokument als `.tdoc` (JSON),
100 Rückgängig-Schritte, Notsicherung im Takt von 20 s (atomar über `AtomicFile`), Wiederherstellen-Karte, Versionen, Sperre gegen ein zweites Fenster,
Bedienstufen, erster Schritt, Gold-Regel. 39 Programme melden sich mit `RegisterProgram` an.

Für Programme mit eigenem Dateiformat (DOCX, .tcad, Quelltext …) gibt es seit T-0708 einen **Anschluss ohne zweites System**:
`src/Trendo.Core/Programs/ProgramLink.cs`. Er legt den Stand des Programms als JSON in ein `ProgramDocument`
(`data.format` = Art, `data.inhalt` = Stand). Damit gelten Rückgängig (100 Schritte), Notsicherung (`programme/sicherung/<Studio>-<Kennung>.tdoc`)
und Wiederherstellen der Hülle. Gespeichert wird weiter im eigenen Format; dieses bleibt unverändert lesbar.
Die App ruft die Anschlüsse im Takt der Hülle mit (`ProgramAutosaveAll` → `LinksAutosave`, eine Zeile in `MainWindow.ProgramShell.cs`).

**T-0714 (Etappe E2): nur noch EINE Notsicherung.** Der frühere zweite Weg `OfficeAutosave` (feste Dateien in `wiederherstellen/`) ist entfernt. Text, Tabelle, Präsentation, CAD und 3D
hängen über `ProgramLink` an der Notsicherung der Hülle (`programme/sicherung/LINK-TEXT|LINK-TABELLE|LINK-PRAESENTATION|LINK-CAD|LINK-3D-<Kennung>.tdoc`, atomar, 20-s-Takt, für das
Fenster gesperrt, Wiederherstellen-Karte `office-recovery-<Programm>`). Der Stand ist die Datei genau so, wie das Programm sie selbst schreibt (`data.inhalt` = `{datei, base64}`:
DOCX, XLSX, PPTX, .tcad, Szene-JSON) – nichts geht verloren, was die Datei kann. Weil diese Programme ihr eigenes Rückgängig behalten, übernimmt `ProgramLink.Track` den Stand ohne
Rückgängig-Schritt. Alte Dateien in `wiederherstellen/` werden beim ersten Anzeigen in Sicherungen der Hülle umgewandelt (Zeitpunkt bleibt) und angeboten, danach ist der Ordner weg.
Nebenbei behoben: `ProgramLink.Restore` löschte die Sicherung des offenen, ungespeicherten Stands (entgegen den Kommentaren der Aufrufer) – jetzt bleibt sie liegen und wird angeboten.

**T-0711 (Etappe 1b):** Der Anschluss ist in der App einmal allgemein geschrieben (`src/Trendo.App/MainWindow.LinkSlots.cs`: `LinkSlot` mit Stand-Lesen/-Übernehmen, Formular-Entwurf je bearbeitetem Element, Karte, Knöpfe) und an die übrigen elf Dokumente ohne Autosave angeschlossen. `ProgramLink.Locks` nutzt die Sperren der Hülle (`ProgramLocks`): Die eigene Notsicherung ist für das Fenster gesperrt, ein zweites Fenster bietet sie nicht an und kann sie nicht übernehmen; nach einem Absturz gilt die Sperre als verwaist. Die Sicherungen der ab T-0711 angeschlossenen Programme heißen `LINK-<PROGRAMM>-<Kennung>.tdoc` (nicht mit einem Studio der Hülle verwechselbar; Briefe bleiben bei `STUDIO-LETTER-01-…`).

**T-0715 (Etappe E3 Kreativ/Medien):** Die drei Kreativ-Programme außerhalb der Hülle, die ein Dokument im Speicher bearbeiten, hängen jetzt an der Hülle – derselbe Weg (`LinkSlot` → `ProgramLink`, kein zweites System):
„Medien bearbeiten“ (Arbeitsstand der Werkbank: Datei, Ausschnitt, Clipliste, Bildeinstellungen → `LINK-MEDIEN-*.tdoc`), der Spuren-Mischer von Trendo Musik (Pegel/Stumm/Solo je Spur → `LINK-MUSIK-SPUREN-*.tdoc`)
und „Live streamen“ (Sendeablauf + Studio-Szenen; nur Rückgängig/Wiederholen, weil sofort und atomar gespeichert wird – keine Notsicherung nötig). Ergebnisse und Exporte schreiben atomar
(FFmpeg über Zwischendatei `MediaStudio.RunInto`, Bilder, WAV, MIDI, LRC, CSV/Kapitel/Moderationskarten/OBS-JSON, Asset-Downloads, `szenen.json`); `ablauf.json` und `szenen.json` haben ein Versionsfeld.
Die DAW-Ansicht von Trendo Musik, „TV & Live“ und „Freie Bilder & Klänge“ haben kein bearbeitbares Dokument (Begründung in der Tabelle).

**T-0716 (Etappe E4): sofort speichernde Programme.** Baukasten, Fahrzeugbuch und Anlagen-Monitor speichern jede Änderung sofort. Sie hängen über einen allgemeinen Anschluss
(`src/Trendo.App/MainWindow.LinkLive.cs`: `LiveSlot`, `LiveSync`, `LiveBind` – derselbe `LinkSlot`/`ProgramLink`, kein zweites System) an der Hülle: Stand = `daten` (genau das,
was das Programm speichert) + `eingaben` (in Feldern Getipptes, noch nicht mit Enter/Verlassen übernommen) + `ort` (zu welcher Ansicht die Felder gehören).
Rückgängig/Wiederholen der Hülle (100 Schritte) über jede gespeicherte Änderung und jede Tipp-Pause – Rückgängig schreibt den früheren Stand wieder in die Datei des Programms.
Notsicherung (`LINK-BAUKASTEN|LINK-FAHRZEUG|LINK-ZWILLING-<Kennung>.tdoc`, 20-s-Takt, atomar, gesperrt) nur, solange etwas getippt und nicht übernommen ist; die Karte holt die
Eingaben in ihre Felder zurück, die gespeicherten Daten bleiben die auf der Platte (nichts Neueres wird überschrieben). Verträgt eine Änderung kein Zurücknehmen, beginnt der
Verlauf dort neu (`keep`): Fahrtenbuch festgeschrieben/storniert, Anlage/Sensor angelegt, gelöscht, umbenannt. Das Web Design Studio sichert seinen ungespeicherten Editor-Entwurf
(vorher nur im Speicher) über `ProgramLink` (`LINK-WEBDESIGN`, Stand ohne Rückgängig-Schritt – Rückgängig bleibt das des Editors). 3D und CAD: Rückgängig als Deltas (gemessen, Abschnitt 4).

## 2. Dateiformat, Version und Migration (festgelegt)

- **Hüllen-Datei `.tdoc`:** `{"format":"tdoc","version":1,"studio",…,"data",…,"meta"?}`. `ProgramDocument.FormatVersion = 1` (seit T-0680).
  - Datei **ohne** `version` → gilt als Fassung 1 (so geschrieben vor der Angabe). Mit BOM und ohne `meta` lesbar.
  - Datei mit **höherer** `version` → wird nicht geöffnet (`LoadProblem.Newer`, verständliche Meldung), damit beim Speichern nichts verloren geht.
  - **Migration bei einer künftigen Fassung 2:** In `ProgramDocument.Load` wird je Stufe `v → v+1` eine Umwandlung des `data`-Objekts eingetragen,
    `FormatVersion` hochgezählt; alte Dateien werden beim Laden angehoben und erst beim nächsten Speichern neu geschrieben (die alte Fassung bleibt als Version unter `.versionen/`).
- **Angeschlossene Programme:** Ihr eigenes Format bleibt maßgeblich und unverändert (Brief: `.docx` + `.trendo-brief.json`; CAD: `.tcad`; 3D: Szene-JSON; Code: Quelltext).
  Die Notsicherung ist eine `.tdoc` der Fassung 1 mit `data.format` (z. B. `brief`); eine Sicherung eines anderen Formats wird nicht eingespielt.
- **Nachweis:** `T0708_ProgramLinkTests.Old_files_stay_readable` (alte `.tdoc` ohne `version`/`meta`, mit BOM; neuere Fassung abgelehnt),
  `T0708_ProgramLinkTests.Old_letter_file_readable` (Brief-JSON im Format der ersten Fassung des Briefstudios, Commit 48054cd71).
- **Seit T-0714:** `.tcad` (`"Version"`) und Szene-JSON (`"version"`) haben ein Versionsfeld (`CadDoc.FormatVersion` / `Scene3D.FormatVersion` = 1, steht vorn in der Datei).
  Fehlende Angabe = Fassung 1 (alle Dateien vor T-0714), neuere Fassung wird verständlich abgelehnt (Datei bleibt unverändert), Migration Stufe für Stufe in `CadDoc.Upgrade` bzw.
  `Scene3D.FromJson`. Nachweis: Core `T0714_HuelleE2Tests.Cad_version`, `.Scene_version` (alte Datei ohne Angabe, Bauplan rechnet wie früher), UI `T0714_HuelleE2_Ui.Old_recovery_files_offered`.
- **Seit T-0716:** Baukasten `seite.json` hat `"Version"` (`SitePage.FormatVersion` = 1, vorn); fehlend = Fassung 1 (alle Seiten vor T-0716), neuere Fassung wird verständlich
  abgelehnt und nicht überschrieben (Baukasten zeigt die Meldung, Änderungen gesperrt), Migration Stufe für Stufe in `SitePage.FromJson`; Speichern und `index.html` atomar.
  Ältere Trendo-Fassungen lesen die neue Datei weiter (unbekanntes Feld wird übergangen). Nachweis: Core `T0716_HuelleE4Tests.Builder_page_version`, UI `T0716_HuelleE4_Ui.Builder_cycle`.
  Fahrzeugbuch und Anlagen-Monitor speichern über `Fach.Save` (Zwischendatei + Austausch) – Format unverändert, ohne eigenes Versionsfeld (gemeinsame Fach-Ablage vieler Programme, nicht E4).

## 3. Etappe 1 (T-0708) – Ergebnis

| Programm | Vorher | Jetzt |
|---|---|---|
| Briefe schreiben | kein Autosave, kein Rückgängig (nur „Alles leeren“ per Hinweis zurück) | Anschluss über `ProgramLink`: Rückgängig/Wiederholen (100 Schritte, links oben), Notsicherung im Takt der Hülle, Wiederherstellen-Karte nach Absturz/Schließen ohne Speichern, Sicherung verschwindet nach dem Speichern; `.trendo-brief.json` atomar |
| Trendo CAD | Autosave seit T-0691 (Office-Weg, atomar, echter Abbruchtest); Rückgängig 80; Speichern/Rückgängig im Menü bzw. am Ende der Leiste | V-14-Gruppe Speichern · Rückgängig · Wiederholen · Exportieren (Menü STL/3MF/STEP/PDF/DXF) links oben; Rückgängig 100 wie die Hülle |
| 3D-Modelle erstellen | Autosave seit T-0691 (Office-Weg); Speichern/Rückgängig in der linken Karte | V-14-Gruppe links oben, in jeder Bedienstufe sichtbar (Einfach: neben der Eingabe, ab Erweitert am Anfang der Dateizeile – ohne zusätzliche Zeile, damit die 3D-Fläche nicht schrumpft; `Studio3DViewport_Ui` prüft das Anklicken), Exportieren-Menü (OBJ, STL, GLB, glTF, FBX, Blender) |
| Code-Editor | Entwürfe seit T-0688 (`CodeDrafts`, 2 s, atomar, Karte „Ungespeicherte Änderungen“); kein Rückgängig-Knopf | V-14-Gruppe Speichern · Rückgängig · Wiederholen links oben (Rückgängig des Editors je Datei) |

**Bewusst nicht umgestellt in Etappe 1** (ehrlich): Die Notsicherung von CAD und 3D läuft weiter über den zweiten Weg `OfficeAutosave` (`wiederherstellen/`),
der auch Text, Tabelle und Präsentation trägt und mit echtem Prozessabbruch geprüft ist. Ihn für zwei Programme aufzubrechen, hätte die Tests von T-0691 umgebaut und
einen halben Weg hinterlassen – er zieht in **E2** als Ganzes auf `ProgramLink` um (eine Notsicherung). Das eigene Rückgängig von CAD (Klone von `CadDoc`), 3D (100 Schritte,
150-MB-Grenze, Netze binär) und Code-Editor (AvaloniaEdit, zeichengenau) bleibt; bei 3D und Code wäre das JSON-Schnappschuss-Rückgängig der Hülle ein Rückschritt
(Audit Punkt 6.5: große Binärdaten). Der Audit-Befund „kein Autosave“ für 3D, CAD und Code-Editor war beim Stand des Integrationszweigs bereits behoben (T-0691, T-0688).

## 4. Vorgeschlagene Reihenfolge der nächsten Etappen

1. ~~**E1b – restliche Dokumente ohne Autosave**~~ **erledigt mit T-0711** (alle elf über `ProgramLink`, Sperre gegen zweites Fenster, siehe Tabelle). Offen daraus: PDF-Formularwerte (gehören zum Formular-Ausfüllen, E2).
   Ursprünglicher Plan: (über `ProgramLink`, wie Briefe): E-Mail „Schreiben“, Editor-Reiter der Übersicht, PDF „Seiten ordnen“/Formularwerte,
   Trendo Musik (Liedtext, Notenrolle), Spiele-Werkstatt, Roboter-Werkstatt, Recherche-Notizen, Wiki-/Vorlagen-/Skill-Editor, Nachbau-Beschreibung. Klein je Programm, Risiko gering.
2. ~~**E2 – Büro mit eigenem Autosave**~~ **erledigt mit T-0714:** `OfficeAutosave` entfernt, Text/Tabelle/Präsentation/CAD/3D über `ProgramLink` (eine Notsicherung), alte
   `wiederherstellen/`-Dateien werden angeboten; PDF-Formularwerte angeschlossen; Briefköpfe, Verkaufen (Ideen, Listen je Idee, Gründungsschritte, Rechnungslogo, Shop-Seite, Bauplan),
   Vorhaben (Schrittliste, Rückgängig), Adressbuch (Kontakte, Fotos, vCard/CSV), Kalender-Export, Posteingang-Regeln, Brief-Fristen (.ics) atomar; Versionsfeld in `.tcad` und Szene-JSON
   (aus E4 vorgezogen). Rückgängig der fünf Programme bleibt ihr eigenes (siehe Bericht T-0714: verlustfrei nur so; Text und Präsentation jetzt 100 Schritte wie die Hülle).
   **Offen aus E2:** Aufgaben (`_todoUndoUid`, ohne Grenze), Kalender (`_calUndo` 50), Vorhaben (`_planUndo`, Datei-Text ohne Grenze) haben weiter eigene, kleine Rückgängig-Stapel –
   sie speichern sofort und atomar (kein Datenverlust), ein Umzug auf die Hülle wäre reine Vereinheitlichung (Vorschlag: mit E4/E5 zusammen).
3. ~~**E3 – Kreativ/Medien**~~ **erledigt mit T-0715:** Medien bearbeiten (Werkbank) und Spuren-Mischer über `ProgramLink` (Rückgängig 100, Notsicherung, Sperre, Karte), Live streamen mit Rückgängig 100
   (Ablauf + Szenen, sofort gespeichert), Exporte/Ergebnisse atomar, Versionsfeld in `ablauf.json`/`szenen.json`. DAW-Ansicht, TV & Live, Freie Bilder & Klänge: kein Dokument (begründet).
   **Offen aus E3:** Text in einer Zelle des Sendeablaufs, die noch den Fokus hat (übernommen wird beim Verlassen/Enter), ist bei einem Absturz verloren – höchstens diese eine Zelle;
   Vorschaubilder der Zeitleiste (`MediaStudio.Frames`, Zwischenspeicher) nicht atomar – werden bei Bedarf neu erzeugt.
4. ~~**E4 – 3D/Spiele/Technik/Entwickeln**~~ **erledigt mit T-0716:**
   - Baukasten, Fahrzeugbuch, Anlagen-Monitor über `LiveSlot` angeschlossen (Abschnitt 1): Rückgängig/Wiederholen der Hülle (100; Baukasten vorher eigener Stapel **ohne Grenze**,
     Fahrzeug und Monitor vorher **ohne** Rückgängig), Notsicherung getippter Eingaben, Karte, Sperre, Menüleiste (T-0710) mit „Bearbeiten“; Baukasten `seite.json` atomar + Version.
   - Web Design Studio: ungespeicherter Editor-Entwurf (vorher nur im Speicher) an der Notsicherung der Hülle (`LINK-WEBDESIGN`), Karte über dem visuellen Editor.
   - **3D – Delta gemessen und umgesetzt** (`Scene3D.History`): Szene mit eingelesenem Netz (40 000 Dreiecke, 8,4 Mio. Zeichen), 100 Schritte an einem kleinen Teil:
     bisher nur **17 von 100** Schritten behalten (150-Mio.-Grenze erreicht, 143 Mio. Zeichen ≈ 286 MB), Delta **100 von 100** mit **6,5 Mio. Zeichen** (≈ 13 MB, −95 %),
     Zeit für 100 Schritte gleich oder kürzer (zwei Läufe: 4,3 → 3,2 s, 4,0 → 3,9 s); Rückgängig zeichengenau (Core `T0716_HuelleE4Tests.Scene_undo_delta`).
   - **CAD – Delta gemessen und umgesetzt** (`CadDoc.Snapshot`, Netze der Referenzkörper geteilt – Trendo CAD ändert sie nie, nur hinzufügen/entfernen, im Code geprüft):
     Referenzkörper 20 000 Dreiecke, 100 Schritte: bisher 93 868 KB in 18 ms, Delta 109 KB in 0 ms (−99,9 %) (Core `Cad_snapshot_delta`). Parametrische Körper bleiben ganze Kopien (klein).
   - Atomar: 3D-Druck `drucker.json` und Zertifikat-Datei, Fahrtenbuch-/Tankbuch-CSV, Monitor-CSV/SVG, Baukasten `index.html`.
   - **Abgegrenzt (ehrlich):** Anlagen-Monitor – Rückgängig umfasst Einstellungen (Einheit, Grenzen), **nicht die Messwerte** (bis 200 000, kommen laufend herein; Schnappschüsse
     unverhältnismäßig); Anlegen/Löschen/Umbenennen beginnt den Verlauf neu. 3D-Druck – Ausrichtung/Skalierung/Kopien/Slicer-Werte der Druckplatte bleiben im Speicher (Werkzeug,
     Quelldatei unverändert, wenige Klicks) – kein Anschluss. Code-Editor – behält `CodeDrafts` (eigener geprüfter Entwurfsweg seit T-0688, mit Karte); Umzug auf `ProgramLink` wäre
     reine Vereinheitlichung (Sperre gegen zweites Fenster dort ungeprüft) → Vorschlag E5/Nachlauf. Spiele-Werkstatt, Roboter, Nachbau: seit T-0711 angeschlossen, nichts weiter nötig.
5. **E5 – KI & Wissen:** Lernen, Abläufe (`_wfDraft` nur im Speicher), Produktion (Protokolle/Baupläne nicht atomar), KI-Fragen, KI-Rollen; Recherche-Markierungen, Forensik-Fälle, Projekt-JSON atomar.

## 5. Vollständige Liste der Programme außerhalb der Hülle

Erhoben aus `docs/programme/katalog.json` (`Shell: false`, 86 Einträge), Speicherart und Autosave per Quelltextsuche; „ungeprüft“ heißt: nicht sicher festgestellt.

| Id | Name | Fach/Bereich | Quelldatei(en) | Speicherart heute | Autosave | Eigenes Rückgängig | Etappe | Anmerkung |
|---|---|---|---|---|---|---|---|---|
| brief | Briefe schreiben | Büro | App: W1Office.cs (LetterView), W1Letter.cs, LetterPro.cs, ProgramLinks.cs; Core: Letters.cs, Programs/ProgramLink.cs | Brief: .docx + `.trendo-brief.json` beim Speichern (json jetzt atomar); Akten sofort, atomar | **seit T-0708 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/STUDIO-LETTER-01-*.tdoc`, Takt 20 s, atomar), Wiederherstellen-Karte | **seit T-0708 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Tipp-Pause 1 s = ein Schritt) | **E1 erledigt** | Briefköpfe-Datei seit T-0714 atomar (auch Akten-Versionen, Frist-Kalenderdatei) |
| kontakte | Adressbuch | Büro | App: AddressBook.cs; Core: W3/AddressBook.cs, W3/Mail.cs (Save) | sofort bei jeder Änderung in JSON im Datenordner, **seit T-0714 atomar** (Kontakte, Fotos, vCard-/CSV-Export) | sofort | nein | **E2 erledigt** (atomar) | vorher `File.WriteAllText` (Mail.cs) bzw. `File.WriteAllBytes` – bestätigt |
| aufgaben | Aufgaben | Büro | App: Pim.cs (TodoView); Core: Sys/Sys02.cs | sofort, JSON atomar (Sys02 `J.Save` .tmp + Move) | sofort | ja: `_todoUndoUid`/`_todoUndoBefore` (ohne Grenze) | E2 | |
| post | E-Mail & Kontakte („Schreiben“) | Büro | App: Mail.cs (MailView) | Formular An/Betreff/Text nur im Speicher; erst „Entwurf“ legt .eml-Entwurf an und öffnet Mailprogramm | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-MAIL-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Tipp-Pause = ein Schritt) | **E1b erledigt** (nur Entwurf „Schreiben“; Fach E2) | .eml-Entwurf jetzt atomar; nach „Im Mailprogramm öffnen“ bzw. Übergabe ans Schreibfenster ist die Sicherung weg |
| kalender | Kalender | Büro | App: Pim.cs (CalendarView); Core: Sys/Sys02.cs (Calendar) | sofort, JSON atomar | sofort | ja: `_calUndo` (50) | E2 | ICS-Export seit T-0714 atomar |
| posteingang | Posteingang | Büro | App: MailProgram.cs, MailProgramView.cs (InboxView); Core: W3/MailStore.cs, W3/MailPlus.cs | Postfach-Cache + Entwürfe im Datenordner (AtomicFile) | ja: eigener Timer 2 s `_draftTimer` → `MailDraftFlush` → `MailBoxes.SaveDraft` (atomar) | nur KI-Text zurücknehmen (`_mailKiUndo`, 1 Schritt) | E2 | Vorbild für Entwurfs-Autosave; Regeln (regeln.json) seit T-0714 atomar |
| medien | Medien | Büro | App: W1Apps.cs (MediaView), Fotoalbum.cs | Mediathek (Fotos/Musik), Alben sofort | entfällt | nein | — | Anzeige/Bibliothek, kein Dokument |
| alltag-start | Übersicht | Büro | App: Sys02.cs (Übersicht + Reiter), Helfer.cs (Notizbuch, Editor, Rechner, Uhr, Zettel) | Übersicht: nur Anzeige. Notizbuch: .md je Seite atomar. Zettel: JSON atomar. Editor: Textdatei erst bei „Speichern“ (TextFileCodec, atomar) | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-EDITOR-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, alle Reiter, Tipp-Pause = ein Schritt; Strg+Z im Feld bleibt zeichenweise) | **E1b erledigt** (Reiter „Editor“; Fach E2) | Textdatei bleibt im eigenen Format (Kodierung, BOM, Zeilenende); Sicherung erst weg, wenn alle Reiter gespeichert sind |
| werkzeuge | Werkzeuge: Notizen, Rechner, Wecker | Büro | App: W1Apps.cs (ToolsView); Core: Utilities.cs (NoteStore) | Haftnotizen sofort, JSON atomar | sofort | nein | E2 | Rechner/Wecker ohne Dokument |
| vorhaben | Vorhaben | Büro | App: W4Suite.cs; Core: CreationSuite.cs, CreationMappe.cs | Projektordner mit Markdown-Listen, sofort bei jeder Aktion, **seit T-0714 atomar** (Anlegen, Ändern, Schritt anhängen, Umbenennen, Rückgängig) | sofort | ja: `_planUndo` (Stack, ohne Grenze, Datei-Text) | **E2 erledigt** (atomar) | Rückgängig schreibt jetzt atomar zurück; eigener Stapel bleibt (sofort gespeichert, siehe Abschnitt 4) |
| doku-start | Start (Dokumente) | Büro | App: Sys10.cs, DokuStart.cs; Core: Sys/Sys10.cs | Werkzeuge: Eingabe → Ausgabedatei (PDF-Texterkennung, Protokoll .docx, Aufgaben .ics) | entfällt | nein | — | Protokoll-Formular (Notizen/Aufgaben) nur im Speicher bis Export – grenzwertig, ungeprüft ob als Dokument gedacht |
| pdf | Trendo PDF | Büro | App: Pdf.cs, PdfOrganize.cs, PdfF3.cs, PdfStart.cs | Betrachter; jede Operation schreibt neue PDF. „Seiten ordnen“-Sitzung und Formularwerte im Speicher bis „Speichern“ | **seit T-0711/T-0714 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-PDF-*.tdoc` „Seiten ordnen“, `LINK-PDFFORM-*.tdoc` Formularwerte; Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711/T-0714 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte; „Seiten ordnen“ und Formularwerte getrennt) | **E1b + E2 erledigt** | „Als Kopie speichern“ atomar; Karte öffnet die PDF wieder (Ordnen-Modus bzw. mit den Formularwerten); nach „Ausgefüllt speichern“ ist die Formular-Sicherung weg. Passwortgeschützte PDF: Zurückholen öffnet ohne Passwort (ungeprüft) |
| praesentation | Trendo Präsentation | Büro | App: Praesentation.cs, OfficeRecovery.cs | .pptx (eigenes SlideDoc) beim Speichern | **seit T-0714:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-PRAESENTATION-*.tdoc`, Stand = Datei im eigenen Format, Takt 20 s, atomar, für das Fenster gesperrt), Karte; alte `wiederherstellen/`-Datei wird übernommen | ja: `_dkUndo` – **seit T-0714 100** (vorher 80) + Redo; bleibt eigenes (Begründung Bericht T-0714) | **E2 erledigt** | | |
| tabelle | Trendo Tabelle | Büro | App: Tabelle.cs, OfficeRecovery.cs; Core: Office/SheetFiles.cs | .xlsx/.ods/.csv beim Speichern | **seit T-0714:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-TABELLE-*.tdoc`, Stand = Datei im eigenen Format, Takt 20 s, atomar, für das Fenster gesperrt), Karte; alte `wiederherstellen/`-Datei wird übernommen | ja: `_shUndo` (100) + Redo; bleibt eigenes (Begründung Bericht T-0714) | **E2 erledigt** | | |
| text | Trendo Text | Büro | App: Text.cs, TextPro.cs, OfficeRecovery.cs | .docx/.odt beim Speichern | **seit T-0714:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-TEXT-*.tdoc`, Stand = Datei im eigenen Format, Takt 20 s, atomar, für das Fenster gesperrt), Karte; alte `wiederherstellen/`-Datei wird übernommen | ja: `_txUndo` – **seit T-0714 100** (vorher 80) + Redo, Tipp-Zusammenfassung; bleibt eigenes (Begründung Bericht T-0714) | **E2 erledigt** | | |
| finanzen | Geld | Business | App: W5Finance.cs, W5Money.cs; Core: Finance.cs, FinanceExtra.cs | Buchungen sofort (Ledger → SichereDatei), Regeln AtomicFile; Rechnungen als .html | sofort | nein | E2 | Rechnungslogo (Verkaufen → Rechnung) seit T-0714 atomar |
| verkaufen | Verkaufen | Business | App: W5Business.cs, W5Sell.cs, Kasse.cs, KasseStats.cs; Core: FinanceExtra.cs (Shop/IdeaList), BusinessStudio.cs | Bestellungen/Lager sofort; **seit T-0714 atomar:** IdeaList (Listen je Idee), Geschäftsideen, Gründungsschritte, Rechnungslogo, Shop-Seite, Bauplan | sofort | nein | **E2 erledigt** (atomar) | vorher `File.WriteAllText` |
| assets | Freie Bilder & Klänge | Kreativ | App: W4Assets.cs, MediaBrowser.cs | Suche/Download freier Dateien | entfällt | nein | **E3 geprüft (T-0715): kein Dokument** | Download jetzt über Zwischendatei `.teil` + MD5-Prüfung + Verschieben, LIZENZ.txt atomar – ein Abbruch hinterlässt keine halbe Datei unter dem richtigen Namen |
| sendung | Live streamen | Kreativ | App: Spec15.cs, Live.cs, LiveStudio.cs; Core: W6/Broadcast.cs, W6/LiveShow.cs, W6/FachBase.cs | Ablaufplan sofort bei jeder Feldänderung (`Fach.Save`); Szenen/Tonmischer/Sendeplan szenen.json **seit T-0715 über AtomicFile**; beide mit `Version` (fehlend = 1, neuere Fassung wird gezeigt, aber nicht überschrieben) | sofort (keine Notsicherung nötig) | **seit T-0715 ja:** Rückgängig/Wiederholen der Hülle (ProgramLink `LINK-SENDUNG`, 100 Schritte: Ablauf + Szenen, Szenenwahl ist kein Schritt), Knöpfe in der vorhandenen Kopfzeile, Menü „Bearbeiten“ | **E3 erledigt** | Exporte (CSV, Kapitel, Moderationskarten, Wochenplan, versetzte SRT, OBS-JSON) seit T-0715 atomar. Offen: Text einer Zelle, die noch den Fokus hat |
| musik-studio | Trendo Musik | Kreativ | App: MusikStudio.cs + MusikNoten.cs, MusikDaw.cs, MusikStemsPlus.cs u. ~30 Musik*.cs; Core: W2/SongLibrary.cs | Fertige Songs sofort in Bibliothek (atomar). Beschreibung/Stil/Liedtext, Notenrolle (`MsRoll`) und Spuren-Mischer (`_msStemMix`) im Speicher | **seit T-0711/T-0715 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-MUSIK / LINK-MUSIK-NOTEN / LINK-MUSIK-SPUREN-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karten (Spuren-Mischung oben im Lied-Bereich) | **seit T-0711/T-0715 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, getrennt: Eingaben zum Lied, Notenrolle, Spuren-Mischer) | **E1b + E3 erledigt** | DAW-Ansicht (`MusikDaw.cs`: Transportleiste, Arrangement) zeigt nur das gewählte Lied an – kein Dokument; „Im Mischpult öffnen“ legt ein Mehrspur-Dokument der Hülle an (Audio bearbeiten, schon in der Hülle). Mischung als Lied, Einzelspuren, Spur-MIDI, Unsicherheitsbericht, Karaoke-LRC seit T-0715 atomar |
| tv | TV & Live | Kreativ | App: Tv.cs, Runde2Tools.cs; Core: Tv/IpTv.cs | Senderlisten/Wiedergabe | entfällt | nein | **E3 geprüft (T-0715): kein Dokument** | Abspieler; Senderlisten werden geladen, nicht bearbeitet |
| kreativ-medien | Medien bearbeiten | Kreativ | App: W4Media.cs, ImageTools.cs; Core: MediaStudio.cs | Umwandeln: Quelle → Ergebnisdatei; Arbeitsstand (Datei, Ausschnitt, Clipliste, Bildeinstellungen) im Speicher | **seit T-0715 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-MEDIEN-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0715 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte: Dateiwahl, Ausschnitt, Clipliste, jede Bildeinstellung) | **E3 erledigt** | Bildeinstellungen gingen vorher beim Neuzeichnen verloren. Ergebnisse atomar (FFmpeg schreibt in `.~xxxx.teil.<Endung>`, erst nach Erfolg umbenannt; Bilder über AtomicFile); Original bleibt unverändert. Gilt als gespeichert, sobald eine Ergebnisdatei entstanden ist |
| 3d | 3D | 3D/Spiele | App: W4Studio3D.cs, Studio3DMeshEdit.cs, OfficeRecovery.cs; Core: Scene3D.cs, Scene3DHistory.cs | Szene als JSON (AtomicFile) | **seit T-0714:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-3D-*.tdoc`, Stand = Szene-JSON, atomar, gesperrt), Karte; vorher OfficeAutosave „3d“ (T-0691) | ja: eigenes (100, 150 Mio. Zeichen) – **seit T-0716 als Delta** (`Scene3D.History`, unveränderte Teile geteilt; gemessen 17 → 100 behaltene Schritte, −95 % Speicher) | **E1: V-14, E2: Notsicherung + Versionsfeld, E4: Delta erledigt** | Szene-JSON hat seit T-0714 `version`; Rückgängig bleibt eigenes (Strg+Z/Y, Rechtsklick), jetzt verlustfrei auch bei großen Netzen |
| 3d-druck | Trendo 3D-Druck | 3D/Spiele | App: Print3D.cs, Print3DPro.cs, PrintPreview.cs | Druckerdaten drucker.json **seit T-0716 atomar**; Modell aus Datei, Druck über Bambu Studio | entfällt | nein | **E4 geprüft, abgegrenzt** | Druckplatte (Ausrichtung, Skalierung, Kopien, Slicer-Werte) liegt im Speicher – Werkzeug, Quelldatei bleibt unverändert; kein Anschluss (Begründung Abschnitt 4) |
| cad | Trendo CAD | 3D/Spiele | App: Cad.cs, CadImport.cs, OfficeRecovery.cs; Core: Cad/CadDoc.cs | .tcad (JSON, AtomicFile) | **seit T-0714:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-CAD-*.tdoc`, Stand = .tcad, atomar, gesperrt), Karte; vorher OfficeAutosave (T-0691) | ja: `_cadUndo` 100 Schritte – **seit T-0716 als Delta** (`CadDoc.Snapshot`: Netze der Referenzkörper geteilt; gemessen 93 868 KB → 109 KB je 100 Schritte) | **E1, E2, E4: Delta erledigt** | .tcad hat seit T-0714 `Version` |
| scan3d | Aus Fotos | 3D/Spiele | App: Spec09.cs, Spec09Open3d.cs; Core: W6/PointCloud.cs, W6/ScanPro.cs | Werkzeug: Fotos → Modell (.ply/.obj) | entfällt | nein | — | Punktwolke (SPEC-09) liegt schon in der Hülle |
| spiele | Werkstatt | 3D/Spiele | App: W4Game.cs; Core: GameStudio.cs | Spielordner; Level-Gitter + Werte erst bei „Speichern & Vorschau“ (`GameStudio.Save`, nicht atomar) | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-SPIELE-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, jede Einstellung/jeder Rasterklick ein Schritt) | **E1b erledigt** (Fach E4) | spiel.json und config.js jetzt atomar; Entwurf je Spielordner |
| xr | VR & AR gestalten (Modell-Prüfer) | 3D/Spiele | App: Spec04.cs, Library3D.cs | prüft/zeigt Modell, Bericht | entfällt | nein | — | reine Prüfung |
| fahrzeug (**entfernt, T-0720**) | Auto & Fahrten | Technik | App: Spec16.cs, LinkLive.cs; Core: W6/Vehicles.cs, W6/Logbook.cs | sofort, Fach-JSON (Zwischendatei + Austausch); CSV-Exporte **seit T-0716 atomar** | **seit T-0716 ja:** Notsicherung getippter, noch nicht übernommener Eingaben (ProgramLink → `LINK-FAHRZEUG-*.tdoc`, 20 s, atomar, gesperrt), Karte | **seit T-0716 ja:** Rückgängig/Wiederholen der Hülle (100; vorher keins) – schreibt zurück in garage.json; festgeschriebene/stornierte Fahrten nie zurücknehmbar (Verlauf beginnt neu) | **E4 erledigt** | Menüleiste mit „Bearbeiten“ |
| zwilling | Geräte überwachen | Technik | App: Spec10.cs, LinkLive.cs; Core: W6/DigitalTwin.cs | Anlagen/Sensoren/Messwerte sofort, Fach-JSON; CSV/SVG-Export **seit T-0716 atomar** | **seit T-0716 ja:** Notsicherung getippter Eingaben (ProgramLink → `LINK-ZWILLING-*.tdoc`), Karte | **seit T-0716 ja:** Rückgängig/Wiederholen der Hülle (100) für Einstellungen (Einheit, Grenzen); **Messwerte abgegrenzt** (bis 200 000, laufend); Anlegen/Löschen/Umbenennen beginnt den Verlauf neu | **E4 erledigt** | Menüleiste mit „Bearbeiten“ |
| roboter (**entfernt, T-0720**) | Kameras & Roboter steuern | Technik | App: Core09.cs, Core09Cam.cs | Bahnpunkte `RobotBench` nur im Speicher (new()), Export CSV per Knopf; Kameras gespeichert | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-ROBOTER-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Ziel und Wegpunkte) | **E1b erledigt** (Fach E4) | Programm (CSV) jetzt atomar |
| lernen | Lernen mit Karteikarten | Wissen | App: Spec06.cs; Core: W6/Learning.cs, W6/LearnPlan.cs | sofort, Fach-JSON atomar | sofort | nein | E5 | |
| recherche | Recherche im Lesemodus | Wissen | App: Research.cs, ResearchMarks.cs; Core: W3/Research.cs, W3/ResearchMarks.cs | Markierungen sofort (nicht atomar); Notizfeld erst bei „Bericht speichern“ (notizen.txt, nicht atomar) | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-RECHERCHE-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Notizfeld; bleibt jetzt auch beim Neuzeichnen stehen) | **E1b erledigt** (Fach E5) | notizen.txt jetzt atomar; Markierungen weiter sofort (nicht atomar) |
| ki-wissen | Wissen für die KI | Wissen | App: Wissen.cs, WissenNetz.cs; Core: W2/Knowledge.cs, W2/KnowledgeWiki.cs | Einträge sofort (nicht atomar); Wiki-Seiten-Editor erst bei „Speichern“ | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-WISSEN-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Seiten-Editor) | **E1b erledigt** (Fach E5) | wissen.json und Papierkorb jetzt atomar |
| ablaeufe | Abläufe | KI & Automatik | App: Workflows.cs; Core: W2/Workflows.cs | sofort bei jeder Änderung (atomar, eindeutige .tmp + Move) | sofort; neuer Ablauf (`_wfDraft`) nur im Speicher | ja: `_wfUndo` (50) | E5 | |
| produktion | Produktion | KI & Automatik | App: W5Fusion.cs; Core: Fusion.cs, W7/Fusion.cs | Felder beim Verlassen übernommen; Protokolle/Baupläne nicht atomar | sofort (LostFocus) | nein | E5 | |
| ki | KI (Modell) | KI & Automatik | App: axaml.cs (KiView) | Modellstatus/Eingabe | entfällt | nein | — | |
| ki-fragen | KI fragen | KI & Automatik | App: ChatWindow.cs (AskView), W2.cs; Core: W2/ChatStore.cs | Verlauf nach jeder Antwort gespeichert | sofort (Verlauf) | nein | E5 | Eingabefeld selbst nicht gesichert, unkritisch |
| claude-verbinden | Mit Claude verbinden | KI & Automatik | App: Skills.cs | Anmeldung/Status | entfällt | nein | — | |
| keys | Online-Dienste | KI & Automatik | App: axaml.cs (KeysView) | Schlüssel im Windows-Speicher | entfällt | nein | — | |
| verbindungen | Verbindungen | KI & Automatik | App: Connections.cs | Verbindungseinstellungen | entfällt | nein | — | |
| ki-vorlagen | KI-Vorlagen | KI & Automatik | App: Prompts.cs; Core: W2/Prompts.cs | Vorlagen-Editor, erst bei „Speichern“ (nicht atomar) | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-VORLAGEN-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Vorlagen-Editor) | **E1b erledigt** (Fach E5) | vorlagen.json jetzt atomar (gilt auch für Skills); neu „Abbrechen“ im Editor (verwirft den Entwurf) |
| ki-skills | Skills | KI & Automatik | App: Skills.cs; Core: W2/Skills.cs | Skill-Editor (SKILL.md), erst bei „Speichern“ (atomar .tmp + Move) | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-SKILLS-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Skill-Editor) | **E1b erledigt** (Fach E5) | Speichern über vorlagen.json (jetzt atomar) |
| ki-rollen | KI-Rollen und Teams | KI & Automatik | App: Agents.cs; Core: W2/Agents.cs, W2/AgentRuns.cs | Rollen/Aufträge AtomicFile; Ergebnis speichern nur mit Freigabe | sofort | nein | E5 | |
| ki-bibliothek | KI-Bibliothek | KI & Automatik | App: KiLibrary.cs | Modelle laden/verwalten | entfällt | nein | — | |
| ki-quellen | KI-Quellen | KI & Automatik | App: X05.cs; Core: W2/KiSources.cs | Einstellungen | entfällt | nein | — | |
| ki-internet | Kostenlose Internet-KIs | KI & Automatik | App: OpenRouter.cs; Core: W2/OpenRouterFree.cs | Modellliste + einzelne Abfrage | entfällt | nein | — | |
| baukasten | Baukasten | Entwickeln | App: W4Builder.cs, LinkLive.cs; Core: PageBuilder.cs | Seite als JSON, sofort bei jeder Änderung – **seit T-0716 atomar** (Projekt + Baukasten-Ordner, `index.html`) und mit `Version` | **seit T-0716 ja:** Notsicherung getippter, noch nicht übernommener Eingaben (ProgramLink → `LINK-BAUKASTEN-*.tdoc`), Karte | **seit T-0716:** Rückgängig/Wiederholen der Hülle (100; vorher `_builderUndo` ohne Grenze, ohne Wiederholen), Strg+Z/Strg+Y | **E4 erledigt** | Menüleiste mit „Bearbeiten“ |
| nachbau | Sauberer Nachbau | Entwickeln | App: W5CleanRoom.cs; Core: CleanRoom.cs | Ordner mit .md; Beschreibung erst bei „Beschreibung speichern“ (nicht atomar) | **seit T-0711 ja:** Notsicherung der Hülle (ProgramLink → `programme/sicherung/LINK-NACHBAU-*.tdoc`, Takt 20 s, atomar, für das Fenster gesperrt), Wiederherstellen-Karte | **seit T-0711 ja:** Rückgängig/Wiederholen der Hülle (100 Schritte, Beschreibung je Projekt) | **E1b erledigt** (Fach E4) | BESCHREIBUNG.md jetzt atomar |
| oss | Open Source | Entwickeln | App: W4Oss.cs, GitHubPlus.cs | Suche/Installation | entfällt | nein | — | |
| erweiterungen | Erweiterungen | Entwickeln | App: W5Ext.cs; Core: Extensions.cs | Erweiterungen installieren | entfällt | nein | — | |
| dev | Webseite bauen / Code-Editor | Entwickeln | App: W4Dev.cs, W4Web.cs, CodeEditor.cs, WebDesign*.cs, WebDesignLink.cs; Core: CodeDrafts.cs, Website/* | Projektordner; Code-Editor speichert Dateien beim Speichern; Web Design Studio `seite.trendo.json` (WebDesignStates) | Code-Editor: CodeDrafts (Timer, AtomicFile, Karte); **Web Design Studio seit T-0716:** Editor-Entwurf an der Notsicherung der Hülle (ProgramLink → `LINK-WEBDESIGN-*.tdoc`, 20 s, atomar, gesperrt), Karte „wd-recovery“ (vorher nur im Speicher) | Code-Editor: AvaloniaEdit; Web Design Studio: Rückgängig des Editors (Puck) | **E4 erledigt** (Code-Editor V-14 in E1) | `CodeDrafts` bleibt eigener Weg (Abschnitt 4, Vorschlag Vereinheitlichung) |
| teilen | Ordner im Heimnetz teilen | System | App: Share.cs | Einstellung | entfällt | nein | — | |
| approvals | Freigaben | System | App: axaml.cs (ApprovalsView) | Anzeige/Entscheidung | entfällt | nein | — | |
| schutz | Schutz & Datenschutz | System | App: W3.cs | Einstellungen | entfällt | nein | — | |
| sicherung | Sicherung | System | App: Setup.cs | Sicherung anstoßen | entfällt | nein | — | |
| studios | Alle Studios | System | App: StudiosView.cs | Übersicht | entfällt | nein | — | |
| dateien | Dateien | System | App: Dateien.cs; Core: Shell/FileBrowser.cs | Dateimanager | entfällt | nein | — | |
| desktop-symbole | Desktop-Symbole | System | App: DesktopIcons.cs | Anordnung | entfällt | nein | — | |
| einrichtung | Ersteinrichtung | System | App: Setup.cs | Assistent, Schritt in Einstellungen | entfällt | nein | — | |
| projects | Projekte | System | App: Projektmappe.cs; Core: ProjectStore.cs | Projekt-Notiz beim Verlassen gespeichert; project.json nicht atomar | sofort | nein | — | Übersicht, Notiz klein |
| start | Startbildschirm | System | App: Shell.cs (DesktopView) | Anzeige | entfällt | nein | — | |
| heilung | Selbstheilung | System | App: Heal.cs | Anzeige/Aktion | entfällt | nein | — | |
| geraete | Geräte & Laufwerke | System | App: Devices.cs | Anzeige | entfällt | nein | — | |
| handy | Handy verbinden | System | App: W7.cs | Verbindung | entfällt | nein | — | |
| ressourcen | Speicher & Leistung | System | App: TaskManager.cs, DiskMapPage.cs | Anzeige | entfällt | nein | — | |
| verbund | Geräteverbund | System | App: W7.cs | Verbindung | entfällt | nein | — | |
| appcenter | Programme verwalten | System | App: AppCenter.cs | Verwaltung | entfällt | nein | — | |
| apps | Apps | System | App: W1Apps.cs (AppsView), Sys11.cs | Starter | entfällt | nein | — | |
| hinzufuegen | Hinzufügen | System | App: AddHub.cs | Installieren | entfällt | nein | — | |
| prog-pflege | Pflegen | System | App: Sys11.cs | Wartung | entfällt | nein | — | |
| components | Zusatzprogramme | System | App: axaml.cs (ComponentsView) | Installieren | entfällt | nein | — | |
| fortschritt | Fortschritt | System | App: axaml.cs (ProgressView) | Anzeige | entfällt | nein | — | |
| hardware | Hardware & Leistung | System | App: Hardware.cs | Anzeige | entfällt | nein | — | |
| qual-leistung | Leistung | System | App: Sys13.cs | Messung/Anzeige | entfällt | nein | — | |
| system | System & Sicherheit | System | App: axaml.cs (SystemView) | Anzeige | entfällt | nein | — | |
| systemcheck | Systemcheck | System | App: Setup.cs | Prüfung | entfällt | nein | — | |
| settings | Einstellungen | System | App: Look.cs (SettingsView), Einstellungen.cs; Core: UserSettings.cs | Einstellungen sofort | entfällt | nein | — | |
| lizenz | Konto, Lizenz & Vollversion | System | App: Lizenz.cs; Core: Licensing/Licensing.cs | Lizenzdatei | entfällt | nein | — | |
| personen | Personen | System | App: Lock.cs | Profile | entfällt | nein | — | |
| bedien-sehen | Sehen | System | App: Sys12.cs | Bedienhilfen | entfällt | nein | — | |
| updates | Trendo-Updates | System | App: Updates.cs | Aktualisieren | entfällt | nein | — | |
| modus | Betriebsmodus | System | App: W7.cs | Einstellung | entfällt | nein | — | |
| downloads | Downloads | System | App: W1Web.cs (DownloadsView), DownloadManager.cs | Download-Warteschlange | entfällt | nein | — | |
| netz-pruefen | Sicher prüfen | System | App: Sys03.cs | Prüfen/Laden/Browser; Download-Sortieren | entfällt | Sortieren: `_lastUndo` (1 Schritt) | — | |
| forensik | Sicherheits-Werkzeuge & Beweise | System | App: Forensik.cs; Core: W3/Forensics.cs | Werkzeuge; Beweis-Fälle sofort (nicht atomar) | entfällt | nein | — | |

## 6. Zusammenfassung der Erhebung (vor T-0708; Stand nach T-0716: alle zwölf E1-Programme angeschlossen, E2 erledigt – eine Notsicherung; E3 (T-0715) und E4 (T-0716) erledigt; nächste Etappe E5)

Anzahl je Etappe (86 Programme):

| Etappe | Anzahl |
|---|---|
| E1 – Dokument ohne Autosave (dringend) | 12 |
| E2 – Büro mit eigenem Autosave / sofortigem Speichern | 11 |
| E3 – Kreativ/Medien | 1 |
| E4 – 3D/Spiele/Technik/Entwickeln | 6 |
| E5 – KI & Wissen | 5 |
| — – kein Dokument, Hülle nicht nötig | 51 |

Programme mit bearbeitbarem Dokument OHNE jedes Autosave (= E1):

1. brief – Briefe schreiben (Brief-Assistent; Akten selbst speichern sofort)
2. post – E-Mail „Schreiben“-Formular
3. alltag-start – wegen Reiter „Editor“ (Seite `editor`, Helfer.cs)
4. pdf – Trendo PDF (Seiten ordnen, Formularwerte)
5. musik-studio – Trendo Musik (Liedtext/Beschreibung, Notenrolle)
6. spiele – Spiele-Werkstatt (Level-Gitter, Werte)
7. roboter – Roboter-Werkstatt (Bahnpunkte nur im Speicher) – **mit T-0720 entfernt**
8. recherche – Notizfeld
9. ki-wissen – Wiki-Seiten-Editor
10. ki-vorlagen – Vorlagen-Editor
11. ki-skills – Skill-Editor
12. nachbau – Beschreibung im sauberen Nachbau

Nebenbefunde (Stand vor T-0708; seit T-0714 atomar: Adressbuch, Verkaufen, Vorhaben, Brief-JSON, Briefköpfe; seit T-0711: Recherche-Notizen, Wissen, KI-Vorlagen, Spiele-Werkstatt): nicht atomar schreiben u. a. Adressbuch (bestätigt), Verkaufen (IdeaList, Geschäftsideen), Vorhaben (Markdown-Listen), Brief-JSON, Briefköpfe, Recherche, Wissen, KI-Vorlagen, Baukasten (PageBuilder), Spiele-Werkstatt, Forensik-Fälle, Projekt-JSON. Ungeprüft: Musik-DAW/Spuren-Dateien, Web Design Studio, Tiefe des AvalonEdit-Rückgängig im Code-Editor, ob 3D-Druck eine Druckplatte im Speicher bearbeitet.
