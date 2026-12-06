# Sicherung & Wiederherstellen – Umsetzungsstand

Studio: Sicherung & Wiederherstellen (STUDIO-BACKUP-01) · Bereich: System & Sicherheit · Seite: `datensicherung-programm` · Stand: 0.9.139

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| DS-01 | Sicherungsaufträge mit Name, mehreren Quellen, Ziel und Format | Implementiert | `T0821cSichern_Ui` |
| DS-02 | Stand als ZIP oder Ordner mit Inhaltsliste (Größe, Zeit UTC, SHA-256) | Implementiert | `T0821c_Sichern` |
| DS-03 | Stand ohne Trendo lesbar (Explorer, tar.exe, 7-Zip) | Implementiert | `T0821c_Fremd` |
| DS-04 | Verschlüsselung AES-256-GCM mit Passwort, das nie gespeichert wird; verschlüsselt erst, wenn „Passwort wiederholen“ übereinstimmt (T-0821k W4) | Implementiert | `T0821c_Sichern, T0821cSichern_Ui` |
| DS-05 | Prüfen eines Stands gegen die Inhaltsliste (verändert, fehlt) | Implementiert | `T0821c_Sichern` |
| DS-06 | Stand öffnen, Inhalt durchsuchen, einzelne Dateien oder alles wählen | Implementiert | `T0821cSichern_Ui` |
| DS-07 | Zurückspielen in den Originalort oder einen anderen Ordner; Vorhandenes übersprungen, „ersetzen“ legt die heutige Fassung in den Papierkorb | Implementiert | `T0821c_Sichern, T0821cSichern_Ui` |
| DS-08 | Fremde Inhaltslisten: „..“, Laufwerk, Datenstrom, Gerätename nie zurückgespielt; Zurückspielen nur innerhalb des gewählten Ordners, keine Verknüpfung (Junction) auf dem Weg; Ziel, das einen Systemordner oder das Profil enthält, gesperrt | Implementiert | `T0821c_Sichern, T0821c_Lehre` |
| DS-09 | Aufbewahrung: letzte N, je Tag, je Monat (Ortszeit, Zeitumstellung); neuester bleibt | Implementiert | `T0821c_Sichern` |
| DS-10 | Alte Stände aufräumen nach Vorschau, in den Papierkorb; ohne Papierkorb nur mit ausdrücklichem Ja endgültig | Implementiert | `T0821c_Sichern` |
| DS-11 | Belegte Dateien in „nicht gesichert“; Ziel in der Quelle abgelehnt; zu wenig Platz bricht vor dem Schreiben ab | Implementiert | `T0821c_Sichern` |
| DS-12 | Stände aus einem fremden Ort öffnen; unfertige „.partial“ zählen nie | Implementiert | `T0821c_Sichern` |
| DS-13 | Protokoll und Inhaltsliste als CSV (entschärft); Erinnerung „alle N Tage“ nur in Trendo | Implementiert | `T0821c_Sichern` |
| DS-14 | Nur Erwachsene sichern, spielen zurück und räumen auf; Kinderprofil prüft und öffnet – nur in freigegebenen Ordnern | Implementiert | `T0821c_Sichern, T0821cSichern_Ui` |
| DS-15 | KI legt einen Auftrag an (nur bekannte Ordner, ohne Ziel und Verschlüsselung); Sichern, Zurückspielen und Aufräumen löst die KI nie aus – Zustimmungskarte, danach lehnt der Knopf während des KI-Schritts ab | Implementiert | `T0821cSichern_Ui` |

0 von 15 Funktionen getestet.
