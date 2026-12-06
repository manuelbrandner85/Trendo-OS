# Autostart aufräumen – Funktionsmatrix

Studio: Autostart aufräumen (STUDIO-AUTOSTART-01) · Bereich: System & Sicherheit · Seite: `autostart-programm` · Stand: 0.9.139 (Stand ca18bce)

Quelle: `docs/spec/kataloge/STUDIO-AUTOSTART-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| AS-01 | Einlesen: Run und RunOnce (Benutzer, alle Benutzer, 32-Bit), Autostart-Ordner (eigener und alle), geplante Aufgaben, automatisch startende Dienste – nur lesen | Vorhanden | umgesetzt |
| AS-02 | Herausgeber und Signatur je Datei (eingebettet oder Katalog), Datei fehlt; Bewertung bekannt / unbekannt / fehlt, fehlende zuerst | Vorhanden | umgesetzt |
| AS-03 | Filter: Alle, Zu prüfen, Änderbar, Ohne Microsoft | Vorhanden | umgesetzt |
| AS-04 | Ausschalten und Einschalten nur für eigene Einträge (Run des Benutzers, eigener Autostart-Ordner) – wie der Task-Manager über „StartupApproved“, ohne Einträge zu löschen | Vorhanden | umgesetzt |
| AS-05 | Plan → Vorschau → Ja; vor jeder Änderung eine Sicherung (im Dokument und als Datei), „Wiederherstellen“ stellt den alten Wert | Vorhanden | umgesetzt |
| AS-06 | Nach der Änderung nachlesen – übernimmt Windows sie nicht, gibt es einen klaren Fehler, die Sicherung bleibt | Vorhanden | umgesetzt |
| AS-07 | Fremde Einträge (alle Benutzer, Aufgaben, Dienste): ehrlicher Hinweis und der Windows-Weg (Einstellungen, Aufgabenplanung, Dienste) – kein stilles Hochstufen | Vorhanden | umgesetzt |
| AS-08 | Liste als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) | Vorhanden | umgesetzt |
| AS-09 | Vergleich mit gespeichertem Stand – eigene CSV oder CSV von Autoruns (Entry, Launch String, Image Path): neu, weg, geändert | Vorhanden | umgesetzt |
| AS-10 | KI erklärt einen Eintrag als Notiz (Vorschau, „Ja, behalten“, Rückgängig); Befehle und Links abgelehnt, geschaltet wird nichts | Vorhanden | umgesetzt |
| AS-11 | Kinderprofil und Nicht-Verwalter: nur ansehen, Protokoll rbac.denied | Vorhanden | umgesetzt |
| AS-12 | Speichern und Laden der Liste mit Notizen und Sicherungen | Vorhanden | umgesetzt |
| AS-13 | Startauswirkung messen (Zeit beim Anmelden) | Noch zu entwickeln | fehlt |
| AS-14 | Prüfsumme an einen Online-Virenscanner schicken | Noch zu entwickeln | bewusst nicht (keine Daten ins Internet ohne eigenes Ja) |

## Werkzeuge der Oberfläche
- Einlesen (Lesen)
- Plan ausführen … (Ändern)
- Mit Stand vergleichen … (Vergleich)
- Autostart-Liste (CSV) (Exportieren)
