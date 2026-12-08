# Vorbild-Analyse Spiele-Server & Bestenlisten: Nakama, LootLocker (Clean-Room)

Stand 08.12.2026. Nur öffentliche Beschreibungen gelesen, kein fremder Code, keine fremden Grafiken.

- Programme: „Spiele-Server & Bestenlisten“

| Vorbild | Was es ausmacht | Für Trendo |
|---|---|---|
| Nakama | Bestenlisten mit Richtung, Wertung (bester, letzter, Summe) und Rücksetzplan; Speicher je Spieler mit Versionsnummer; Räume über Echtzeit-Sockets; Listen, die nur der Server beschreibt | Richtung, Wertung, heute/Woche/immer, Spielstände mit Nummer, Räume; statt Serverlogik unterschriebene Läufe und Grenzwerte |
| LootLocker | Anmeldung ohne Konto, Spielernamen, schnelle Einbindung ins Spiel | nur ein Spielname, fertige Anbindung für Browser und Godot |

Eigene Entscheidungen: ein einziges .NET-Projekt ohne Fremdpakete und ohne Datenbankserver, Start nur auf diesem PC, keine E-Mail- und IP-Adressen in den Daten, Löschen entfernt auch aus der Datei.

Quellen (08.12.2026): heroiclabs.com/docs/nakama/concepts/leaderboards, lootlocker.com.
