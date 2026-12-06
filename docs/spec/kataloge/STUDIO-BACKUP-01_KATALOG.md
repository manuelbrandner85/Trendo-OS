# STUDIO-BACKUP-01 – Sicherung & Wiederherstellen: Funktionskatalog

Funktionen nach den Vorbildern (Duplicati, Veeam Agent Free, Macrium Reflect, Kopia, restic – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/sicherung-duplicati-veeam.md`), Stand 06.12.2026.
Abgrenzung: „Daten schützen“ (CORE-11) sichert entdoppelt mit restic; hier entstehen vollständige Stände als ZIP oder Ordner mit Prüfsummen-Liste.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821c_Sichern = Kern, T0821cSichern_Ui = Oberfläche, T0821c_Fremd = Prüfung mit tar.exe und 7-Zip).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| DS-01 | Sicherungsaufträge mit Name, mehreren Quellen, Ziel und Format | Duplicati | umgesetzt | Auftrag anlegen, Quelle und Ziel wählen, gespeichert und wieder geladen | T0821cSichern_Ui |
| DS-02 | Stand als ZIP oder Ordner mit Inhaltsliste (Größe, Zeit UTC, SHA-256) | Kopia, Macrium | umgesetzt | Inhaltsliste nennt jede Datei mit richtiger SHA-256 | T0821c_Sichern |
| DS-03 | Stand ohne Trendo lesbar (Explorer, tar.exe, 7-Zip) | – | umgesetzt | 7-Zip „t“ ohne Fehler, entpackte Dateien gleich der Inhaltsliste | T0821c_Fremd |
| DS-04 | Verschlüsselung AES-256-GCM mit Passwort, das nie gespeichert wird | Duplicati, Kopia | umgesetzt | kein Klartext im Stand, falsches Passwort klar gemeldet | T0821c_Sichern, T0821cSichern_Ui |
| DS-05 | Prüfen eines Stands gegen die Inhaltsliste (verändert, fehlt) | Macrium, restic check | umgesetzt | veränderte und gelöschte Datei werden gemeldet | T0821c_Sichern |
| DS-06 | Stand öffnen, Inhalt durchsuchen, einzelne Dateien oder alles wählen | Veeam Agent | umgesetzt | Suche findet die Datei, Auswahl zeigt den Plan | T0821cSichern_Ui |
| DS-07 | Zurückspielen in den Originalort oder einen anderen Ordner; Vorhandenes übersprungen, „ersetzen“ legt die heutige Fassung in den Papierkorb | Veeam Agent | umgesetzt | ohne „ersetzen“ bleibt die vorhandene Datei unverändert | T0821c_Sichern, T0821cSichern_Ui |
| DS-08 | Fremde Inhaltslisten: „..“, Laufwerk, Datenstrom, Gerätename nie zurückgespielt; Zurückspielen nur innerhalb des gewählten Ordners, keine Verknüpfung (Junction) auf dem Weg; Ziel, das einen Systemordner oder das Profil enthält, gesperrt | – | umgesetzt | böse Einträge stehen in „ungültig“; Junction nach dem Planen und Zeile außerhalb schreiben nichts | T0821c_Sichern, T0821c_Lehre |
| DS-09 | Aufbewahrung: letzte N, je Tag, je Monat (Ortszeit, Zeitumstellung); neuester bleibt | restic forget, Duplicati | umgesetzt | ein Jahr durchgerechnet ergibt die erwartete Zahl Stände | T0821c_Sichern |
| DS-10 | Alte Stände aufräumen nach Vorschau, in den Papierkorb; ohne Papierkorb nur mit ausdrücklichem Ja endgültig | restic dry-run | umgesetzt | ohne zweites Ja bleibt der Stand liegen | T0821c_Sichern |
| DS-11 | Belegte Dateien in „nicht gesichert“; Ziel in der Quelle abgelehnt; zu wenig Platz bricht vor dem Schreiben ab | Veeam Agent | umgesetzt | Stand unvollständig mit Dateiliste; kein Stand bei zu wenig Platz | T0821c_Sichern |
| DS-12 | Stände aus einem fremden Ort öffnen; unfertige „.partial“ zählen nie | – | umgesetzt | „.partial“ erscheint nicht in der Liste | T0821c_Sichern |
| DS-13 | Protokoll und Inhaltsliste als CSV (entschärft); Erinnerung „alle N Tage“ nur in Trendo | Duplicati | umgesetzt | CSV ohne Formel, fällig nach N Tagen | T0821c_Sichern |
| DS-14 | Nur Erwachsene sichern, spielen zurück und räumen auf; Kinderprofil prüft und öffnet – nur in freigegebenen Ordnern | – | umgesetzt | Kinderprofil: Aufruf abgelehnt („rbac.denied“), kein Stand geschrieben; fremder Ordner abgelehnt | T0821c_Sichern, T0821cSichern_Ui |
| DS-15 | KI legt einen Auftrag an (nur bekannte Ordner, ohne Ziel und Verschlüsselung); Sichern, Zurückspielen und Aufräumen löst die KI nie aus – Zustimmungskarte, danach lehnt der Knopf während des KI-Schritts ab | – | umgesetzt | Vorschau ändert nichts, Ja legt genau einen Auftrag an; Claude-Klick: Platte byte-gleich, „ki.denied“ | T0821cSichern_Ui |
