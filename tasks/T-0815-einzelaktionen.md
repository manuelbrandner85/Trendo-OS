# T-0815: Die 30 offenen Einzelaktionen der Zustimmung Ende-zu-Ende prüfen

**Ziel:** Jede Aktion, die nach T-0814 in der Bestandstabelle noch als OFFEN stand, ist einzeln über den echten Claude-Weg geprüft (Brücke → Zustimmungskarte → Nein/Ja); die Karte nennt, was konkret betroffen ist.
**Branch:** claude/T-0815-einzelaktionen
**Dateien/Bereich:** `src/Trendo.Core/W2/ClaudePlatte.cs` (Muster, Vorfrage-Liste), Kartenziele (`PlatteZiel`/`PlatteVorfrage`) in den betroffenen Seiten, neue Tests `tests/Trendo.App.Tests/T0815EinzelaktionenUiTests.cs` und `tests/Trendo.Core.Tests/T0815EinzelaktionenTests.cs`, Tabelle in `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs`, `reports/T-0815/`.
**Fertig, wenn:**
- [x] jede der 30 OFFEN-Aktionen hat einen Ende-zu-Ende-Test (Nein: Platte byte-gleich, Karte weg; Ja: genau die angekündigte Änderung; Karte nennt das Ziel) oder ist als „für Claude nicht erreichbar“ nachgewiesen
- [x] erste Klicks, die nur eine Rückfrage öffnen, zeigen keine eigene Karte
- [x] `ClaudeActions.Muster`: `*` nur Kennungen aus `[A-Za-z0-9_-]`, Mutationstest mit fremden Namen
- [x] Wächter „keine Aktion OFFEN“ mit Mutationsprüfung; `reports/T-0815/bestand.md`
- [x] jede geschlossene Lücke mit einem Test, der auf dem alten Code rot war
- [x] gezielte Läufe aus dem Brief grün (kein Volltest), Zahlen im Bericht
**Nicht tun:** keinen zweiten Zustimmungsweg bauen; Fokus-Verhalten (KiStepGuarded, KiWatchFocus, KiGiveBackFocus) nicht ändern; keine Tests löschen oder schwächen; nichts nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0815-einzelaktionen.bericht.md`.
