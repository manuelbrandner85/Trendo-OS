# Vorbild-Analyse Sicherung & Wiederherstellen: Duplicati, Veeam Agent, Macrium Reflect, Kopia, restic (Clean-Room)

- Programme: „Sicherung & Wiederherstellen“
- Vorbilder: Duplicati (MIT, nur angesehen), Veeam Agent for Microsoft Windows Free (proprietär), Macrium Reflect (proprietär), Kopia (Apache-2.0, nur angesehen), restic (BSD-2-Clause, in Trendo schon über „Daten schützen“ eingebunden). Nur Funktionsumfang und Bedienung aus Doku und Produktseiten – kein Code, keine Grafiken, keine Texte übernommen.
- Quellen (abgerufen 06.12.2026): docs.duplicati.com/getting-started/set-up-a-backup-in-the-ui · veeam.com/products/free/microsoft-windows.html · kopia.io/docs/features/ · restic.readthedocs.io/en/stable/060_forget.html
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Sys/Sichern/Sicherung.cs`, `Tresor.cs`), ZIP über `System.IO.Compression`, Verschlüsselung AES-256-GCM aus .NET (`System.Security.Cryptography.AesGcm`), Schlüssel aus dem Passwort per PBKDF2-SHA256. Haupt-Vorbild: Duplicati für den Auftrags-Assistenten (Name, Quellen, Ziel, Zeitplan, Aufbewahrung), Veeam Agent für „Datei-Wiederherstellung“. Stand 06.12.2026.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| Duplicati | Auftrag in fünf Schritten (Allgemein mit Passphrase, Quelle mit Filter, Ziel, Zeitplan, Aufbewahrung „smart“) | Doku |
| Veeam Agent Free | Datei-, Ordner-, Volume- und Abbildsicherung, Datei-Wiederherstellung, Wiederherstellungsmedium | Produktseite |
| Macrium Reflect | Abbild und Datei-Sicherung, Prüfen eines Stands | Produktseite |
| Kopia | Snapshots, Verschlüsselung AES-256 oder ChaCha20, Aufbewahrung über Richtlinien, einzelne Dateien zurück | Doku |
| restic | Aufbewahrung keep-last/daily/monthly …, Vorschau „dry-run“, Prüfen mit `check` | Doku |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Sicherungsaufträge mit Name, mehreren Quellen, Ziel und Format (ZIP oder Ordner)
- ✓ Stand mit Inhaltsliste (Größe, Änderungszeit UTC, SHA-256 je Datei) – lesbar ohne Trendo (Explorer, tar, 7-Zip)
- ✓ Verschlüsselung AES-256-GCM mit Passwort, das nie gespeichert wird; falsches Passwort und veränderte Daten werden erkannt
- ✓ Prüfen eines Stands gegen die Inhaltsliste (verändert, fehlt)
- ✓ Stand öffnen und durchsuchen; einzelne Dateien oder alles zurückspielen – in den Originalort oder einen anderen Ordner
- ✓ Vorhandene Dateien standardmäßig übersprungen; „ersetzen“ legt die heutige Fassung vorher in den Papierkorb
- ✓ Aufbewahrung: letzte N, je Tag, je Monat (Ortszeit, über die Zeitumstellung); neuester Stand bleibt; Aufräumen in den Papierkorb
- ✓ Belegte Dateien in „nicht gesichert“, Ziel in der Quelle abgelehnt, zu wenig Platz bricht vor dem Schreiben ab
- ✓ Stände aus einem fremden Ort öffnen; unfertige Stände („.partial“) zählen nie
- ✓ Erinnerung „alle N Tage“ nur in Trendo (keine Windows-Aufgabe)
- ✓ Protokoll und Inhaltsliste als CSV (entschärft)
- ✓ KI legt einen Auftrag an (nur bekannte Ordner, ohne Ziel und ohne Verschlüsselung; Vorschau, „Ja, behalten“, ein Rückgängig-Schritt)
- ◐ Zeitplan: nur Erinnerung, kein automatischer Lauf im Hintergrund (Auftrag: keine Windows-Aufgabe)
- ✗ Entdoppelung und inkrementelle Stände (dafür gibt es „Daten schützen“ mit restic), Cloud-Ziele
- ✗ Systemabbild und Bare-Metal-Wiederherstellung – ehrlich im Programm genannt, Hinweis auf das Windows-„Wiederherstellungslaufwerk“

## Abgrenzung zu „Daten schützen“ (CORE-11)
„Daten schützen“ sichert entdoppelt und verschlüsselt mit restic (Werkzeug nötig). „Sicherung & Wiederherstellen“ legt vollständige Stände als ZIP oder Ordner mit Prüfsummen-Liste an, die auch ohne Trendo lesbar sind, und bietet Zurückspielen einzelner Dateien mit Vorschau. Keine Funktion von „Daten schützen“ wurde entfernt oder verdoppelt.

## Bedienkonzept (wie Duplicati / Veeam Agent)
Links die Aufträge, in der Mitte der gewählte Auftrag: Quellen mit „Ordner hinzufügen“, Ziel mit „Ordner …“, Format, Verschlüsselung mit Passwortfeld. Eine goldene Hauptaktion „Jetzt sichern“. Darunter die Stände mit „Prüfen“, „Öffnen“ und Prüfbericht; geöffnet zeigt eine durchsuchbare Dateiliste die Auswahl, „Zurückspielen …“ zeigt den Plan (neu, übersprungen, ersetzt) und fragt „Ja, zurückspielen“. „Alte Stände aufräumen …“ zeigt die Liste nach der Aufbewahrungsregel vor dem Ja.

## Nächste Schritte
1. Inkrementelle Stände (nur geänderte Dateien, Verweis auf den Vorgänger)
2. Gestaffelte Aufbewahrung „je Woche“ und „je Jahr“
3. Sicherung beim Anstecken eines bestimmten Laufwerks anbieten (nur Erinnerung)
