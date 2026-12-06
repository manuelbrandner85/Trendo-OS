# Sicherung & Wiederherstellen – Funktionsmatrix

Studio: Sicherung & Wiederherstellen (STUDIO-BACKUP-01) · Bereich: System & Sicherheit · Seite: `datensicherung-programm` · Stand: 0.9.139

Quelle: `docs/spec/kataloge/STUDIO-BACKUP-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| DS-01 | Sicherungsaufträge mit Name, mehreren Quellen, Ziel und Format | Vorhanden | umgesetzt |
| DS-02 | Stand als ZIP oder Ordner mit Inhaltsliste (Größe, Zeit UTC, SHA-256) | Vorhanden | umgesetzt |
| DS-03 | Stand ohne Trendo lesbar (Explorer, tar.exe, 7-Zip) | Vorhanden | umgesetzt |
| DS-04 | Verschlüsselung AES-256-GCM mit Passwort, das nie gespeichert wird; verschlüsselt erst, wenn „Passwort wiederholen“ übereinstimmt (T-0821k W4) | Vorhanden | umgesetzt |
| DS-05 | Prüfen eines Stands gegen die Inhaltsliste (verändert, fehlt) | Vorhanden | umgesetzt |
| DS-06 | Stand öffnen, Inhalt durchsuchen, einzelne Dateien oder alles wählen | Vorhanden | umgesetzt |
| DS-07 | Zurückspielen in den Originalort oder einen anderen Ordner; Vorhandenes übersprungen, „ersetzen“ legt die heutige Fassung in den Papierkorb | Vorhanden | umgesetzt |
| DS-08 | Fremde Inhaltslisten: „..“, Laufwerk, Datenstrom, Gerätename nie zurückgespielt; Zurückspielen nur innerhalb des gewählten Ordners, keine Verknüpfung (Junction) auf dem Weg; Ziel, das einen Systemordner oder das Profil enthält, gesperrt | Vorhanden | umgesetzt |
| DS-09 | Aufbewahrung: letzte N, je Tag, je Monat (Ortszeit, Zeitumstellung); neuester bleibt | Vorhanden | umgesetzt |
| DS-10 | Alte Stände aufräumen nach Vorschau, in den Papierkorb; ohne Papierkorb nur mit ausdrücklichem Ja endgültig | Vorhanden | umgesetzt |
| DS-11 | Belegte Dateien in „nicht gesichert“; Ziel in der Quelle abgelehnt; zu wenig Platz bricht vor dem Schreiben ab | Vorhanden | umgesetzt |
| DS-12 | Stände aus einem fremden Ort öffnen; unfertige „.partial“ zählen nie | Vorhanden | umgesetzt |
| DS-13 | Protokoll und Inhaltsliste als CSV (entschärft); Erinnerung „alle N Tage“ nur in Trendo | Vorhanden | umgesetzt |
| DS-14 | Nur Erwachsene sichern, spielen zurück und räumen auf; Kinderprofil prüft und öffnet – nur in freigegebenen Ordnern | Vorhanden | umgesetzt |
| DS-15 | KI legt einen Auftrag an (nur bekannte Ordner, ohne Ziel und Verschlüsselung); Sichern, Zurückspielen und Aufräumen löst die KI nie aus – Zustimmungskarte, danach lehnt der Knopf während des KI-Schritts ab | Vorhanden | umgesetzt |

## Werkzeuge der Oberfläche
- Jetzt sichern (Sichern)
- Neuesten Stand prüfen (Sichern)
- Stand öffnen … (Stände)
- Alte Stände aufräumen … (Stände)
- Neuer Auftrag (Aufträge)
- Auftrag aus der Liste (Aufträge)
- Protokoll (CSV) (Exportieren)
- Inhaltsliste des geöffneten Stands (CSV) (Exportieren)
