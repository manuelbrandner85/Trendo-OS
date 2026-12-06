# T-0821c Daten sichern – Auftrag

Freigabe: 79 neue Studios (09.11.2026), Ersatz (04.12.2026), „Mach“ nach Release 0.9.138 (06.12.2026); Etappe „System“ (Ziel 0.9.139), Paket-Brief 0821, Paket c. Zweig `claude/T-0821c-system` von `957c0ea26`. Nicht nach main, kein Merge, kein Release.

**Ziel:** zwei neue Studios mit echtem Kern, Speichern und Laden, Fremdformat, KI-Aktion ins Dokument und Belegen:

| Id | Programm | Schlüssel | Kern |
|---|---|---|---|
| STUDIO-FILESYNC-01 | Dateien synchronisieren | `abgleich-programm` | `src/Trendo.Core/Sys/Sichern/Abgleich.cs` |
| STUDIO-BACKUP-01 | Sicherung & Wiederherstellen | `datensicherung-programm` | `src/Trendo.Core/Sys/Sichern/Sicherung.cs`, `Tresor.cs` |

Gemeinsam: `src/Trendo.Core/Sys/Sichern/Gemeinsam.cs` (Papierkorb-Schnittstelle, Filter, sichere Pfade, Zeit mit Zone, Protokollprüfung).

## Inhalt laut Brief
- Dateien synchronisieren: Ordnerpaare vergleichen (neu, geändert, gelöscht, Konflikt), Spiegeln oder zweiseitig (Vorbild FreeFileSync/SyncToy); Vorschau, Ausführen nach Ja; Gelöschtes in den Papierkorb oder einen Versionsordner; Filter, Protokoll, Profile; Wiederholung nur als Erinnerung in Trendo.
- Sicherung & Wiederherstellen, abgegrenzt gegen „Daten schützen“ (CORE-11, restic): Aufträge (Quellen, Ziel, Versionen, Aufbewahrung); ZIP oder Ordner mit Prüfsummen-Manifest; Prüfen; Zurückspielen einzelner Dateien oder ganzer Stände nach Ja, nie über Vorhandenes ohne Rückfrage; Verschlüsselung nur mit .NET AES-GCM, Passwort nie gespeichert; ehrlich: kein Systemabbild, keine Bare-Metal-Wiederherstellung.

## Abnahme je Studio
1. Fachkern mit Speichern und Laden
2. Fremdformat-Weg mit Prüfung (ZIP mit tar.exe und 7-Zip, CSV mit fremdem Parser)
3. KI-Aktion mit echtem Lauf (Rohlog `reports/T-0821c/echtlauf/`)
4. DeadButton grün
5. Bilder unter `reports/T-0821c/bilder/`, jedes angesehen
6. gezielte Tests grün, je Studio ein Test, der vorher rot war (`reports/T-0821c/rot/`)

## Grenzen
- Lesen frei; jede Änderung am System über Plan → Vorschau → Ja, mit Rückweg (Papierkorb/Versionsordner). Kinderprofile und Nicht-Verwalter ändern nichts (Rechte-Kern).
- Tests berühren nie das echte System (Ersatz-Papierkorb, eigene Temp-Ordner `t0821c-…`).
- Claude nur über das Abo. Gemeinsame Listen nur am Listenende.

Bericht: `tasks/T-0821c-system.bericht.md`.
